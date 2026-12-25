using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Net;
using Telo.Sim.Tree;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>
/// FIN1: what has to be true of the content for a new game to reach Exchange 0, read straight off the data (acts, projects,
/// Almanac pages, announcements, the plot, products). It walks the game's own gates act by act, the way the rules open them
/// (ActRules, ProjectRules.Locked, AlmanacRules.RefreshStatuses), and lists every way the road can break: a name that points
/// at nothing, a loop, a thing that needs something only a later act gives, an act exit that can't be met with what that act
/// opens, a gate the world never announces in time. Empty list = the road is whole. It proves the shape, not the pace or the
/// money: the bot's playthrough (FinishTests) covers those.
/// </summary>
public static class ProgressionAudit
{
    /// <summary>
    /// The first act in which each milestone measure can rise. Checked against the rules' own unlock tests in FinishTests, so a
    /// rule that moves its act shows up here.
    /// </summary>
    public static int FirstAct(ConditionKind k) => k switch
    {
        ConditionKind.SpectrumWon => 6,          // SpectrumAuctionRules.IsUnlocked
        ConditionKind.AlarmStormCleared => 7,    // AlarmStormRules.IsUnlocked
        ConditionKind.PlatformChoices => 7,      // PlatformRules.IsUnlocked
        _ => 0,
    };

    public static List<string> Problems(ContentDb c)
    {
        var bad = new List<string>();
        var projects = c.Projects.ToDictionary(p => p.Id);
        int last = c.Acts.Count - 1;

        // ---- acts are 0..n-1 in order
        for (int i = 0; i < c.Acts.Count; i++)
            if (c.Acts[i].Index != i) bad.Add($"act {c.Acts[i].Id}: index {c.Acts[i].Index} at position {i}");

        // ---- names point at something
        foreach (var p in c.Projects)
        {
            foreach (var r in p.RequiresProjects) if (!projects.ContainsKey(r)) bad.Add($"{p.Id}: needs unknown project {r}");
            if (p.RequiresEntry is { } e && !c.Almanac.ContainsKey(e)) bad.Add($"{p.Id}: needs unknown Almanac page {e}");
            foreach (var x in p.Requires) if (x.Kind == ConditionKind.Built && (x.Id is null || !projects.ContainsKey(x.Id))) bad.Add($"{p.Id}: needs unknown build {x.Id}");
            if (p.Act < 0 || p.Act > last) bad.Add($"{p.Id}: act {p.Act} doesn't exist");
            if (p.Upgrades is { } u && !projects.ContainsKey(u)) bad.Add($"{p.Id}: upgrades unknown project {u}");
        }
        foreach (var e in c.Almanac.Values)
        {
            foreach (var r in e.Requires) if (!c.Almanac.ContainsKey(r)) bad.Add($"{e.Id}: needs unknown page {r}");
            if (!c.Announcements.ContainsKey(e.Announcement)) bad.Add($"{e.Id}: unknown announcement {e.Announcement}");
            if (e.Act < 0 || e.Act > last) bad.Add($"{e.Id}: act {e.Act} doesn't exist");
        }
        foreach (var pr in c.Products.Values)
            if (pr.RequiresEntry is { } e && !c.Almanac.ContainsKey(e)) bad.Add($"product {pr.Id}: needs unknown page {e}");
        foreach (var a in c.Acts)
        {
            if (a.GateAnnouncement is { } g && !c.Announcements.ContainsKey(g)) bad.Add($"{a.Id}: unknown gate announcement {g}");
            foreach (var x in a.ExitMilestone) if (x.Kind == ConditionKind.Built && (x.Id is null || !projects.ContainsKey(x.Id))) bad.Add($"{a.Id}: exit needs unknown build {x.Id}");
        }
        foreach (var ch in c.Plot)
            foreach (var x in ch.DoneWhen) if (x.Kind == ConditionKind.Built && (x.Id is null || !projects.ContainsKey(x.Id))) bad.Add($"plot {ch.Id}: needs unknown build {x.Id}");
        if (bad.Count > 0) return bad;   // the rest walks the graph, which needs every name to resolve

        // ---- no loops
        foreach (var cyc in Cycles(c.Projects.Select(p => p.Id), id => projects[id].RequiresProjects
                     .Concat(projects[id].Requires.Where(x => x.Kind == ConditionKind.Built).Select(x => x.Id!))))
            bad.Add($"projects loop: {string.Join(" -> ", cyc)}");
        foreach (var cyc in Cycles(c.Almanac.Keys, id => c.Almanac[id].Requires))
            bad.Add($"Almanac pages loop: {string.Join(" -> ", cyc)}");

        // ---- nothing needs what only a later act gives
        foreach (var p in c.Projects)
        {
            foreach (var r in p.RequiresProjects.Concat(p.Requires.Where(x => x.Kind == ConditionKind.Built).Select(x => x.Id!)))
                if (projects[r].Act > p.Act) bad.Add($"{p.Id} (act {p.Act}) needs {r}, which is act {projects[r].Act}");
            if (p.RequiresEntry is { } e && c.Almanac[e].Act > p.Act) bad.Add($"{p.Id} (act {p.Act}) needs page {e}, which opens in act {c.Almanac[e].Act}");
            foreach (var x in p.Requires) if (FirstAct(x.Kind) > p.Act) bad.Add($"{p.Id} (act {p.Act}) needs {x.Kind}, which only counts from act {FirstAct(x.Kind)}");
            // an optional upgrade gates nothing (DP6, NET1)
            if (!ProjectRules.IsOptionalId(p.Id))
                foreach (var r in p.RequiresProjects.Where(ProjectRules.IsOptionalId)) bad.Add($"{p.Id} needs optional {r}: an upgrade must gate nothing");
        }
        foreach (var e in c.Almanac.Values)
            foreach (var r in e.Requires)
                if (c.Almanac[r].Act > e.Act) bad.Add($"page {e.Id} (act {e.Act}) needs page {r}, which opens in act {c.Almanac[r].Act}");

        // ---- walk the acts: what each act opens, and whether its exit can be met with that
        var built = new HashSet<string>();
        var pages = new HashSet<string>();
        for (int i = 0; i <= last; i++)
        {
            var act = c.Acts[i];
            // pages readable by now (act reached and every page it needs recallable), recalled as the player would
            bool grew;
            do
            {
                grew = false;
                foreach (var e in c.Almanac.Values)
                    if (!pages.Contains(e.Id) && e.Act <= i && e.Requires.All(pages.Contains)) { pages.Add(e.Id); grew = true; }
                // projects that open by now: act reached, every build and page they need in hand, every measure counting
                foreach (var p in c.Projects)
                    if (!built.Contains(p.Id) && p.Act <= i && p.RequiresProjects.All(built.Contains)
                        && (p.RequiresEntry is null || pages.Contains(p.RequiresEntry))
                        && p.Requires.All(x => x.Kind == ConditionKind.Built ? built.Contains(x.Id!) : FirstAct(x.Kind) <= i))
                    { built.Add(p.Id); grew = true; }
            } while (grew);

            foreach (var p in c.Projects.Where(p => p.Act == i && !built.Contains(p.Id)))
                bad.Add($"{p.Id} (act {i}) can't be built in its act: {Why(p, built, pages, c)}");

            if (i == last) break;
            foreach (var x in act.ExitMilestone)
            {
                if (FirstAct(x.Kind) > i) bad.Add($"{act.Id} exit needs {x.Kind}, which only counts from act {FirstAct(x.Kind)}");
                if (x.Kind == ConditionKind.Built && !built.Contains(x.Id!)) bad.Add($"{act.Id} exit needs {x.Id}, which can't be built by then");
                if (x.Kind == ConditionKind.Built && ProjectRules.IsOptionalId(x.Id!)) bad.Add($"{act.Id} exit needs optional {x.Id}");
                if (x.Kind == ConditionKind.ProjectsDone)
                {
                    int can = built.Count(id => !ProjectRules.IsOptionalId(id));
                    if (can < x.Value) bad.Add($"{act.Id} exit needs {x.Value} projects done, but only {can} can be built by then");
                }
            }
            // the next act's gate: announced by the world before this act's year runs out, or opened early by a page this act can read
            var next = c.Acts[i + 1];
            if (next.GateAnnouncement is { } g)
            {
                var year = int.Parse(c.Announcements[g].Date[..4]);
                var (_, to) = TreeView.Years(act.Years);
                bool page = c.Almanac.Values.Any(e => e.Announcement == g && pages.Contains(e.Id));
                if (year > Math.Max(to - 1, TreeView.Years(act.Years).From) && !page)
                    bad.Add($"{next.Id}'s gate {g} ({c.Announcements[g].Date}) comes after {act.Id}'s years ({act.Years}) and no page this act reads opens it early");
            }
        }

        // ---- the end: the finale's builds are on the road and every required build is reached
        foreach (var id in new[] { FinaleRules.SolarSafeProjectId, FinaleRules.ExchangeZeroProjectId })
            if (!projects.TryGetValue(id, out var fp)) bad.Add($"finale project {id} missing");
            else if (fp.Act != last) bad.Add($"finale project {id} is act {fp.Act}, not the last act {last}");
        foreach (var p in c.Projects.Where(p => !built.Contains(p.Id)))
            bad.Add($"{p.Id} is never reachable");
        // Exchange 0 waits for the Blackout (ProjectRules.Locked), which only Solar-Storm Safe Mode's build starts (FinaleRules.DailyTick)
        if (projects.ContainsKey(FinaleRules.ExchangeZeroProjectId) && !Needs(FinaleRules.ExchangeZeroProjectId, FinaleRules.SolarSafeProjectId, projects))
            bad.Add($"{FinaleRules.ExchangeZeroProjectId} must need {FinaleRules.SolarSafeProjectId}: the Blackout it waits for starts when that is built");
        // the depot needs a member of staff who does work (StaffRules.CanLeaseDepot): the first act whose exit asks for staff has
        // made sure of one, so a project that needs the depot belongs to a later act
        int staffBy = c.Acts.FirstOrDefault(a => a.ExitMilestone.Any(x => x.Kind == ConditionKind.Staff))?.Index ?? int.MaxValue - 1;
        foreach (var p in c.Projects.Where(p => p.RequiresDepot && p.Act <= staffBy))
            bad.Add($"{p.Id} (act {p.Act}) needs the depot, but staff aren't sure until act {staffBy + 1}");
        return bad;
    }

    private static bool Needs(string id, string target, Dictionary<string, ProjectDef> projects) =>
        projects[id].RequiresProjects.Any(r => r == target || Needs(r, target, projects));

    private static string Why(ProjectDef p, HashSet<string> built, HashSet<string> pages, ContentDb c)
    {
        var why = new List<string>();
        why.AddRange(p.RequiresProjects.Where(r => !built.Contains(r)).Select(r => $"needs {r}"));
        if (p.RequiresEntry is { } e && !pages.Contains(e)) why.Add($"needs page {e}");
        why.AddRange(p.Requires.Where(x => x.Kind == ConditionKind.Built && !built.Contains(x.Id!)).Select(x => $"needs {x.Id}"));
        return why.Count == 0 ? "a measure that doesn't count yet" : string.Join(", ", why);
    }

    /// <summary>Every loop in a "needs" graph, each as the path round it.</summary>
    private static List<List<string>> Cycles(IEnumerable<string> nodes, Func<string, IEnumerable<string>> needs)
    {
        var found = new List<List<string>>();
        var state = new Dictionary<string, int>();   // 1 on the path, 2 done
        var path = new List<string>();
        void Visit(string n)
        {
            state[n] = 1; path.Add(n);
            foreach (var m in needs(n))
            {
                if (state.GetValueOrDefault(m) == 1) found.Add(path.Skip(path.IndexOf(m)).Append(m).ToList());
                else if (state.GetValueOrDefault(m) == 0) Visit(m);
            }
            path.RemoveAt(path.Count - 1); state[n] = 2;
        }
        foreach (var n in nodes) if (state.GetValueOrDefault(n) == 0) Visit(n);
        return found;
    }
}
