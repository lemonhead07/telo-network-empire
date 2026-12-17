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
    public const long OvertimeCost = 75;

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
    public static bool TakeBack(GameState s, string projectId)
    {
        s.Living.OvertimeProjects.Remove(projectId);
        return s.DelegatedProjects.Remove(projectId);
    }

    /// <summary>Why overtime surge cannot be paid on this project right now; null when available.</summary>
    public static string? CanPayOvertime(GameState s, ContentDb c, string projectId)
    {
        if (!IsDelegated(s, projectId)) return "hand the project to a crew first";
        if (ProjectRules.Done(s, projectId) || c.Project(projectId) is null) return "already built";
        if (s.Living.OvertimeProjects.Contains(projectId)) return "overtime already booked for tonight";
        if (s.Cash < OvertimeCost) return $"need ${OvertimeCost} for overtime pay";
        return null;
    }

    /// <summary>
    /// Pay crew overtime ($75): halves any active wait days (at least 1 day sooner) and schedules a double shift
    /// tonight (2 steps instead of 1). Trade-off: the rushed second step runs at lower accuracy (-14% permille),
    /// raising latent defect risk.
    /// </summary>
    public static (bool Ok, string Message) PayOvertime(GameState s, ContentDb c, string projectId)
    {
        if (c.Project(projectId) is not { } p) return (false, "Unknown project.");
        if (CanPayOvertime(s, c, projectId) is { } why) return (false, $"Overtime unavailable: {why}.");

        s.Cash -= OvertimeCost;
        s.Living.OvertimeProjects.Add(projectId);
        var prog = ProjectRules.ProgressOf(s, projectId);
        if (prog.WaitUntil > s.Day)
        {
            int rem = prog.WaitUntil - s.Day;
            prog.WaitUntil = s.Day + Math.Max(0, rem / 2);
            if (rem == 1) prog.WaitUntil = s.Day;
        }
        s.Emit(EventKind.Work, $"Paid ${OvertimeCost} overtime to {CrewName(s, c, p)} on {p.Name} — double shift tonight (higher rush risk).", p.Id);
        return (true, $"Paid ${OvertimeCost} overtime! {CrewName(s, c, p)} will pull a double shift on {p.Name} tonight.");
    }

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
            if (ProjectRules.Step(s, p) is null) { s.DelegatedProjects.Remove(id); continue; }

            var stage = WorkRules.Current(s, c, kind);
            bool overtime = s.Living.OvertimeProjects.Remove(id);
            int shifts = overtime ? 2 : 1;
            for (int shift = 0; shift < shifts; shift++)
            {
                if (prog.WaitUntil > s.Day) break;
                if (ProjectRules.Step(s, p) is not { } curStep) { s.DelegatedProjects.Remove(id); break; }

                int acc = shift == 0 ? stage.AccuracyPermille : Math.Max(600, stage.AccuracyPermille - 140);
                bool right = rng.ChancePermille(acc);
                if (!right) PlantDefect(s, c, rng, p, curStep, kind);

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
                    break;
                }
                else if (p.Steps[prog.Step].WaitDays > 0)
                {
                    int wait = p.Steps[prog.Step].WaitDays;
                    if (overtime && shift == 0 && wait > 1) wait = Math.Max(1, wait / 2);
                    prog.WaitUntil = s.Day + wait;
                    break;
                }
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
