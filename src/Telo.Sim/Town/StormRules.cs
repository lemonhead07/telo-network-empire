using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>
/// Storm days (DP5, D74; `DEPTH.md` R8, R4, R10). A few storms an act from Act 1, on days drawn from the seed alone (never the
/// game's dice), so the same seed has the same storms whatever you do. The radio warns of one that morning and again in the evening
/// (<see cref="Forecast"/>); that night the weak things break first (<see cref="Night"/>):
/// <list type="bullet">
/// <item>work done in a hurry or bodged: every latent defect still hidden surfaces now, weeks early;</item>
/// <item>lines two steps behind on the modem ladder (DP3): the old modem takes the surge, one in four;</item>
/// <item>anything else: a branch on a lead-in, now and then;</item>
/// <item>from Act 3, a link a project built (a town's exchange or cable): the town is cut off (<see cref="GameState.Down"/>), its
/// lines don't pay and some go to NezTel each day until you fix it at the site (<see cref="RepairDef"/>, test, find it, test).</item>
/// </list>
/// The morning after, PIP's text lists what's down by importance (<see cref="MorningAfter"/>); you choose the order. Then quiet.
/// </summary>
public static class StormRules
{
    /// <summary>The first storm comes this many days into the game at the earliest (the first hour has none), then one every <see cref="GapMin"/>–<see cref="GapMax"/> days.</summary>
    public const int FirstAfter = 30, GapMin = 28, GapMax = 42;
    /// <summary>Storms start once this act is reached (Act 1: the first village is on the line).</summary>
    public const int FromAct = 1;
    /// <summary>From this act a storm can cut a whole town off (the links projects built).</summary>
    public const int LinksFromAct = 3;
    /// <summary>A line two steps behind loses its modem to the surge with this chance (thousandths).</summary>
    public const int OldKitPermille = 250;
    /// <summary>Any other line: a branch on the lead-in (thousandths).</summary>
    public const int BranchPermille = 30;
    /// <summary>A storm from Act 3 takes one town's link down with this chance (thousandths).</summary>
    public const int LinkPermille = 600;
    /// <summary>A town cut off loses this share of its signed lines to NezTel each day (thousandths; at least one).</summary>
    public const int LostPerDayPermille = 15;
    public const string Source = "storm";

    private static readonly string[] Branches =
    {
        "a branch came down across the lead-in", "the wind wrenched the lead-in off its hook", "water got into the junction box on the wall",
        "a gum limb took the lead-in and half the gutter",
    };
    private static readonly string[] Damages =
    {
        "a tree came down across the cable route", "lightning went in through the exchange earth and out through the rack",
        "the cable pit flooded to the lid", "the wind took the cable off two poles and laid it in a paddock",
    };

    /// <summary>The storm days of a game with this seed, from the start (game days), as far as anyone will play.</summary>
    public static IReadOnlyList<int> Days(ulong seed)
    {
        var rng = new DetRng(DetRng.Derive(seed, "storms"));
        var days = new List<int>();
        int d = Simulation.StartDate.Day + FirstAfter + rng.Range(0, 15);
        while (d < Simulation.StartDate.Day + 40 * 365) { days.Add(d); d += rng.Range(GapMin, GapMax + 1); }
        return days;
    }

    private static readonly Dictionary<ulong, HashSet<int>> Cache = new();
    private static HashSet<int> Set(ulong seed)
    {
        lock (Cache)
        {
            if (!Cache.TryGetValue(seed, out var set)) Cache[seed] = set = Days(seed).ToHashSet();
            return set;
        }
    }

    /// <summary>A storm tonight (the night after <paramref name="day"/>), once storms have begun (Act 1, past the first hour).</summary>
    public static bool StormOn(GameState s, ContentDb c, int day) =>
        Set(s.Seed).Contains(day) && s.ActIndex >= FromAct && Onboarding.Reached(s, c, OnboardingStep.Free);

    /// <summary>Tonight is a storm (today's forecast).</summary>
    public static bool Tonight(GameState s, ContentDb c) => StormOn(s, c, s.Day);

    /// <summary>The next storm day from today, for the calendar and the tests (null: none in sight).</summary>
    public static int? Next(GameState s) => Set(s.Seed).Where(d => d >= s.Day).DefaultIfEmpty(-1).Min() is var d and >= 0 ? d : null;

    /// <summary>The radio's forecast on a storm day, for the morning text and the evening's radio. Null on any other day.</summary>
    public static string? Forecast(GameState s, ContentDb c)
    {
        if (!Tonight(s, c)) return null;
        int old = Upgrades.Homes(s, c).Count(x => Upgrades.Behind(s, c, x) >= Upgrades.RestlessBehind);
        return "The radio says a storm tonight: gales and rain from the west after dark." + (old > 0
            ? $" Weak joints go first, and the {old} line{(old == 1 ? "" : "s")} two modems behind."
            : " Weak joints go first.");
    }

    /// <summary>
    /// Last night's storm, at the turn of the day (before the defects surface). Returns what broke, for the tests.
    /// Its dice are its own, seeded by the day and the household, so the same seed breaks the same things.
    /// </summary>
    public static List<string> Night(GameState s, ContentDb c)
    {
        var broke = new List<string>();
        int night = s.Day - 1;
        if (!StormOn(s, c, night)) return broke;
        // the weak things first: every mistake the weather finds on a live line comes out tonight (IN1: not wear, not a hidden fault)
        foreach (var d in s.Defects.Where(d => d.Kind == DefectKind.Weather && d.SurfaceDay > s.Day && s.Customers.Any(x => x.Id == d.CustomerId && x.Live && x.Installed)))
        {
            d.SurfaceDay = s.Day;
            broke.Add(d.CustomerId!);
        }
        bool Roll(string what, int permille) => new DetRng(DetRng.Derive(s.Seed, $"storm:{night}:{what}")).ChancePermille(permille);
        foreach (var cust in s.Customers.Where(x => x.Live && x.Installed && x.LotId is not null).OrderBy(x => x.Id, StringComparer.Ordinal).ToList())
        {
            if (broke.Contains(cust.Id) || s.Faults.Any(f => f.CustomerId == cust.Id)) continue;
            bool old = Upgrades.Behind(s, c, cust) >= Upgrades.RestlessBehind;
            string? text = old && Roll($"old:{cust.LotId}", OldKitPermille) ? $"the storm put a surge down the line and {Upgrades.KitName(c, cust)} didn't survive it"
                : Roll($"branch:{cust.LotId}", BranchPermille) ? Branches[new DetRng(DetRng.Derive(s.Seed, $"storm:{night}:what:{cust.LotId}")).Range(0, Branches.Length)]
                : null;
            if (text is null) continue;
            cust.Satisfaction = Math.Max(0, cust.Satisfaction - 10);   // as any fault that surfaces
            s.Faults.Add(new Fault { Id = s.NewId("fault"), CustomerId = cust.Id, Text = text, Source = Source, OpenedDay = s.Day });
            broke.Add(cust.Id);
        }
        // from Act 3, a town's link
        if (s.ActIndex >= LinksFromAct && Roll("link", LinkPermille)
            && Links(s, c).Where(p => !s.Down.ContainsKey(p.Id)).ToList() is { Count: > 0 } up)
        {
            var p = up[new DetRng(DetRng.Derive(s.Seed, $"storm:{night}:which")).Range(0, up.Count)];
            s.Down[p.Id] = new SiteDown { Day = s.Day, Damage = Damages[new DetRng(DetRng.Derive(s.Seed, $"storm:{night}:damage")).Range(0, Damages.Length)] };
            s.Emit(EventKind.Defect, $"{p.Reward.RegionName} is cut off: at {p.Name}, {s.Down[p.Id].Damage}. Its lines are dead until you fix it there, and NezTel's man is already knocking.", p.Id);
            broke.Add(p.Id);
        }
        s.StormsSeen++;
        return broke;
    }

    /// <summary>The links a storm can take down: built projects that brought a whole town onto your network.</summary>
    public static IEnumerable<ProjectDef> Links(GameState s, ContentDb c) =>
        c.Projects.Where(p => p.Reward.Region > 0 && ProjectRules.Done(s, p.Id));

    /// <summary>Every morning: a town cut off loses a share of its lines to NezTel.</summary>
    public static void Day(GameState s, ContentDb c)
    {
        foreach (var id in s.Down.Keys.ToList())
        {
            s.DownDays[id] = s.DownDays.GetValueOrDefault(id) + 1;
            int signed = s.RegionSigned.GetValueOrDefault(id);
            if (signed <= 0) continue;
            int lost = Math.Max(1, signed * LostPerDayPermille / 1000);
            s.RegionSigned[id] = Math.Max(0, signed - lost);
            s.Down[id].Lost += Math.Min(lost, signed);
        }
    }

    /// <summary>Down tonight: its lines don't pay, don't sign up, and slip away to NezTel.</summary>
    public static bool IsDown(GameState s, string projectId) => s.Down.ContainsKey(projectId);

    /// <summary>How much it matters: a town cut off, then the surgery, the pub and the school, the shop, the farm, then homes.</summary>
    public static int Rank(ContentDb c, Customer cust) =>
        cust.LotId is { } l && c.Lots.TryGetValue(l, out var lot) ? lot.Business ? 1 : lot.Kind == LotKind.Shop ? 2 : lot.Kind == LotKind.Farm ? 3 : 4 : 5;

    /// <summary>The faults in the order they matter (then the oldest first): the "what next" line and the morning list.</summary>
    public static IEnumerable<Fault> ByImportance(GameState s, ContentDb c) =>
        s.Faults.Select(f => (f, cust: s.Customers.FirstOrDefault(x => x.Id == f.CustomerId)))
            .OrderBy(x => x.cust is null ? 9 : Rank(c, x.cust)).ThenBy(x => x.f.OpenedDay).Select(x => x.f);

    /// <summary>PIP's morning list after a storm: what's down, by importance. Null on any other morning.</summary>
    public static string? MorningAfter(GameState s, ContentDb c)
    {
        if (!StormOn(s, c, s.Day - 1)) return null;
        var towns = s.Down.Where(kv => kv.Value.Day == s.Day).Select(kv => c.Project(kv.Key)).OfType<ProjectDef>().Select(p => $"{p.Reward.RegionName} is cut off ({p.Name})").ToList();
        var lines = ByImportance(s, c).Where(f => f.OpenedDay == s.Day)
            .Select(f => s.Customers.FirstOrDefault(x => x.Id == f.CustomerId)?.Name).OfType<string>().ToList();
        if (towns.Count == 0 && lines.Count == 0) return "The storm blew itself out and nothing of ours came down. Lucky, or good work.";
        string list = string.Join("; ", towns.Concat(lines.Take(6).Select(n => n + "'s line")));
        int more = lines.Count - 6;
        return $"After the storm: {list}{(more > 0 ? $", and {more} more" : "")}. Which first is up to you.";
    }

    // ---- the repair at a site that's down --------------------------------------------------------

    /// <summary>
    /// The repair at a site the storm took down, in the project shape (the verbs play it as they play a strange job's part): test
    /// the incoming pairs (dead), find the damage and make it good, test again. Its id is "storm:" and the project's.
    /// </summary>
    public static ProjectDef RepairDef(ProjectDef p) => new()
    {
        Id = $"{Source}:{p.Id}", Name = $"Storm damage at {p.Name}", Model = "site.storm-pit", Act = p.Act, Site = p.Site, East = p.East + 5, South = p.South + 2, Parts = PartsBy.None,
        Steps = new()
        {
            new() { Verb = "Clip the test set on the incoming pairs", Kind = StepKind.Test, Minutes = 10, Needs = new() { "toolbox" }, Reads = "bad: nothing from the far end" },
            new() { Verb = "Find the storm damage and make it good", Kind = StepKind.Fasten, Clicks = 3, Minutes = 20, Needs = new() { "toolbox" } },
            new() { Verb = "Test the pairs again", Kind = StepKind.Test, Minutes = 10, Needs = new() { "toolbox" }, Reads = "good: dial tone from the far end" },
        },
    };

    /// <summary>The project a repair id ("storm:proj-millbrook") is for.</summary>
    public static ProjectDef? Of(ContentDb c, string repairId) =>
        repairId.StartsWith(Source + ":") ? c.Project(repairId[(Source.Length + 1)..]) : null;

    /// <summary>The step under way at a site that's down (null when it's up).</summary>
    public static ProjectStepDef? Step(GameState s, ProjectDef p) =>
        s.Down.TryGetValue(p.Id, out var down) && RepairDef(p) is var r && down.Prog.Step < r.Steps.Count ? r.Steps[down.Prog.Step] : null;

    public static string? Blocked(GameState s, ProjectDef p, Tools onSite)
    {
        if (Step(s, p) is not { } st) return "nothing to mend";
        var missing = ProjectRules.NeedsOf(st) & ~onSite;
        return missing == Tools.None ? null : $"bring the {Act.Actions.Names(missing)} from the van";
    }

    /// <summary>One click of the repair. The last puts the town back on: its lines pay again, and those that left come back slowly.</summary>
    public static bool Do(GameState s, ContentDb c, ProjectDef p, Tools onSite)
    {
        if (Blocked(s, p, onSite) is not null) return false;
        var down = s.Down[p.Id];
        var st = Step(s, p)!;
        if (++down.Prog.Click < st.Clicks) return true;
        down.Prog.Click = 0;
        if (++down.Prog.Step < RepairDef(p).Steps.Count) return true;
        s.Down.Remove(p.Id);
        s.FaultsFixed++;
        long bounty = CertificationRules.StormPitBounty(s);
        if (bounty > 0) s.Cash += bounty;
        string bonusNote = bounty > 0 ? $" (+${bounty} Fault Diag callout bounty)" : "";
        s.Emit(EventKind.Milestone, $"{p.Reward.RegionName} is back on{bonusNote}. " + (down.Lost > 0
            ? $"{down.Lost} of its lines went to NezTel while it was down; word of mouth may bring them back, slowly."
            : "Nobody had time to leave."), p.Id);
        return true;
    }
}
