using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Sim.Build;

/// <summary>
/// Hand projects to crews (EA4, AGES.md "Handed to" column). After you build your first project of a kind yourself, you can
/// hire a specialist crew (Line crew, Rigger, or DC build team in <c>work.json</c>) and hand started projects of that kind
/// over to them. They finish one step overnight (slower than you) at 85–88% accuracy; mistakes stay hidden and surface weeks
/// later as real faults on customers' lines. Flagship builds (Act 0, migration night, peering, lighting the board) remain
/// only-you jobs.
/// </summary>
public static class CrewRules
{
    public const string LineCrewWork = "linecrew";
    public const string RiggerWork = "rigger";
    public const string DcTeamWork = "dcteam";

    private static readonly HashSet<string> OnlyYou = new(StringComparer.Ordinal)
    {
        "proj-migration", "proj-peering", "proj-dc-lit",
    };

    /// <summary>Which crew work kind handles this project, or null for flagship "only you" projects.</summary>
    public static string? CrewKindOf(ProjectDef p)
    {
        if (p.Act <= 0 || OnlyYou.Contains(p.Id)) return null;
        if (p.Site == "halden" || p.Id.StartsWith("proj-home-", StringComparison.Ordinal)) return DcTeamWork;
        if (p.Model is "site.dish-mast" or "site.exchange-hut" or "site.dslam-cabinet" or "site.street-cabinet"
            || p.Steps.Any(st => st.Kind == StepKind.Climb))
            return RiggerWork;
        return LineCrewWork;
    }

    /// <summary>Have you built at least one project of this crew's kind yourself?</summary>
    public static bool HasBuiltKind(GameState s, ContentDb c, string crewWorkId) =>
        s.ProjectsDone.Any(id => c.Project(id) is { } p && CrewKindOf(p) == crewWorkId);

    /// <summary>Has this crew been hired (stage 1+ in work.json)?</summary>
    public static bool Hired(GameState s, ContentDb c, string crewWorkId) =>
        c.Work.ContainsKey(crewWorkId) && WorkRules.Current(s, c, crewWorkId).Mode != WorkMode.Manual;

    /// <summary>Plain-English crew name for prompts and logs.</summary>
    public static string CrewName(ContentDb c, string crewWorkId)
    {
        if (c.Work.TryGetValue(crewWorkId, out var w) && w.Stages.Count > 1 && w.Stages[1].Hire is { } h)
            return h.Name;
        return crewWorkId switch { RiggerWork => "the riggers", DcTeamWork => "the DC team", _ => "the line crew" };
    }

    public static string CrewName(GameState s, ContentDb c, ProjectDef p) =>
        CrewKindOf(p) is { } kind ? CrewName(c, kind) : "the crew";

    /// <summary>Is this project currently handed over to a crew?</summary>
    public static bool IsDelegated(GameState s, string projectId) => s.DelegatedProjects.Contains(projectId);

    /// <summary>Why this project cannot be handed to a crew right now; null when it can.</summary>
    public static string? CanHandOver(GameState s, ContentDb c, ProjectDef p)
    {
        if (ProjectRules.Done(s, p.Id)) return "already built";
        if (CrewKindOf(p) is not { } kind) return "flagship build — only you";
        if (IsDelegated(s, p.Id)) return "already handed to the crew";
        if (!ProjectRules.Started(s, p.Id)) return "unload the parts at the site first";
        if (!HasBuiltKind(s, c, kind)) return "build one of these yourself first";
        if (!Hired(s, c, kind)) return $"hire {CrewName(c, kind)} in your notebook first";
        return null;
    }

    /// <summary>Hand a started project over to its specialist crew.</summary>
    public static bool HandOver(GameState s, ContentDb c, string projectId)
    {
        if (c.Project(projectId) is not { } p || CanHandOver(s, c, p) is not null) return false;
        s.DelegatedProjects.Add(projectId);
        var kind = CrewKindOf(p)!;
        s.Emit(EventKind.Work, $"Handed {p.Name} to {CrewName(c, kind)}. They'll work a step a night.", p.Id);
        return true;
    }

    /// <summary>Take a handed-over project back to finish by hand.</summary>
    public static bool TakeBack(GameState s, string projectId) => s.DelegatedProjects.Remove(projectId);

    /// <summary>
    /// Overnight crew progress (called once per morning in <see cref="Simulation.AdvanceDay"/>).
    /// Each delegated project advances one step (if not waiting on concrete/permits). Accuracy is 85–88%;
    /// any mistake plants a <see cref="LatentDefect"/> that surfaces weeks later as a real customer fault.
    /// Returns the number of project steps completed overnight.
    /// </summary>
    public static int Night(GameState s, ContentDb c, DetRng rng)
    {
        int stepsDone = 0;
        foreach (var id in s.DelegatedProjects.OrderBy(x => x, StringComparer.Ordinal).ToList())
        {
            if (ProjectRules.Done(s, id) || !ProjectRules.Started(s, id) || c.Project(id) is not { } p)
            {
                s.DelegatedProjects.Remove(id);
                continue;
            }
            if (CrewKindOf(p) is not { } kind || !Hired(s, c, kind))
            {
                s.DelegatedProjects.Remove(id);
                continue;
            }
            var prog = ProjectRules.ProgressOf(s, id);
            if (prog.WaitUntil > s.Day) continue;
            if (ProjectRules.Step(s, p) is not { } st) { s.DelegatedProjects.Remove(id); continue; }

            var stage = WorkRules.Current(s, c, kind);
            bool right = rng.ChancePermille(stage.AccuracyPermille);
            if (!right) PlantDefect(s, c, rng, p, st, kind);

            // Advance one whole step overnight (slower than player doing all steps in an afternoon)
            prog.Step++;
            prog.Click = 0;
            prog.Crossed = null;
            prog.Back = null;
            stepsDone++;

            if (prog.Step >= p.Steps.Count)
            {
                s.DelegatedProjects.Remove(id);
                ProjectRules.Finish(s, c, p);
                s.Emit(EventKind.Work, $"{CrewName(c, kind)} finished {p.Name} overnight.", p.Id);
            }
            else if (p.Steps[prog.Step].WaitDays > 0)
            {
                prog.WaitUntil = s.Day + p.Steps[prog.Step].WaitDays;
            }
        }
        return stepsDone;
    }

    private static void PlantDefect(GameState s, ContentDb c, DetRng rng, ProjectDef p, ProjectStepDef st, string kind)
    {
        // Prefer a live customer in the same site, otherwise any live installed customer with a real lot
        var siteCusts = s.Customers.Where(x => x.Live && x.LotId is not null && c.Lots.TryGetValue(x.LotId, out var l) && l.Site == p.Site)
            .OrderBy(x => x.Id, StringComparer.Ordinal).ToList();
        var pool = siteCusts.Count > 0 ? siteCusts
            : s.Customers.Where(x => x.Live && x.LotId is not null).OrderBy(x => x.Id, StringComparer.Ordinal).ToList();
        var target = pool.Count > 0 ? pool[rng.Next(pool.Count)] : null;
        string crew = CrewName(c, kind);
        s.Defects.Add(new LatentDefect
        {
            Id = s.NewId("defect"),
            Kind = kind == DcTeamWork ? DefectKind.Hidden : DefectKind.Weather,
            SurfaceDay = s.Day + rng.Range(7, 35),
            Source = kind,
            CustomerId = target?.Id,
            Text = $"{crew} shortcut on {p.Name} ({st.Verb.ToLowerInvariant()})",
        });
    }
}
