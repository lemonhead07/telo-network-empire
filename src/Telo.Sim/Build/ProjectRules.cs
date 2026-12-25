using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Net;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Build;

/// <summary>
/// Projects (game/content/projects.json): things built in the world, step by step with kit from the van, that open the next part
/// of the game: a lane, a village cabinet, the modem bank, a leased line, a whole town. Every project is gated (its act, earlier
/// projects, an Almanac page, the depot, how big you are) so the game flows from one to the next, in list order.
/// Its parts are bought at the Yard and brought to the site before it can start (EA2b, see YardRules).
/// NOTE: rebuilt in the cloud session on 2026-11-16 from its call sites and ProjectTests, because the original file was never
/// committed. If the original turns up, prefer it.
/// </summary>
public static class ProjectRules
{
    public static bool Done(GameState s, string id) => s.ProjectsDone.Contains(id);
    /// <summary>DP6: an optional town upgrade's id begins with this; it never counts as a project done for an act (ActRules).</summary>
    public const string UpgradePrefix = "proj-up-";
    /// <summary>NET1: an optional cable augmentation project's id begins with this; it never gates an act.</summary>
    public const string AugmentPrefix = "proj-aug-";
    public static bool IsOptional(ProjectDef p) => p.Upgrades is not null || p.Augments is not null;
    public static bool IsOptionalId(string id) => id.StartsWith(UpgradePrefix, StringComparison.Ordinal) || id.StartsWith(AugmentPrefix, StringComparison.Ordinal);
    public static bool Started(GameState s, string id) => s.Projects.ContainsKey(id);
    public static ProjectProgress ProgressOf(GameState s, string id) => s.Projects.TryGetValue(id, out var p) ? p : new ProjectProgress();

    /// <summary>The step to do next, or null when the project is built.</summary>
    public static ProjectStepDef? Step(GameState s, ProjectDef p)
    {
        if (Done(s, p.Id) || p.Steps.Count == 0) return null;
        int i = ProgressOf(s, p.Id).Step;
        return i < p.Steps.Count ? p.Steps[i] : null;
    }

    /// <summary>Why this project can't be started yet, in words; null when it can (or it's already under way).</summary>
    public static string? Locked(GameState s, ContentDb c, ProjectDef p)
    {
        if (Done(s, p.Id)) return "already built";
        if (Started(s, p.Id)) return null;
        if (s.ActIndex < p.Act) return $"not until Act {p.Act}";
        if (p.Id == Net.FinaleRules.ExchangeZeroProjectId && s.Finale?.Blackout != Net.BlackoutPhase.Resolved)
            return "waits until the 2034 Blackout is overcome";
        foreach (var r in p.RequiresProjects)
            if (!Done(s, r)) return $"needs {c.Project(r)?.Name ?? r} first";
        if (p.RequiresEntry is { } e && s.Entries.GetValueOrDefault(e) is not (EntryStatus.Recalled or EntryStatus.Drifting))
            return $"needs the Almanac page \"{(c.Almanac.TryGetValue(e, out var a) ? a.Title : e)}\"";
        if (p.RequiresDepot && !s.HasDepot) return "needs the depot at 1 Main Street";
        foreach (var cond in p.Requires)
            if (!ActRules.Met(s, cond))
                return cond.Kind == ConditionKind.Built ? $"needs {c.Project(cond.Id ?? "")?.Name ?? cond.Id} first"
                    : $"needs {Words(cond.Kind)} {cond.Value} (you have {ActRules.Measure(s, cond.Kind)})";
        return null;
    }

    public static bool Available(GameState s, ContentDb c, ProjectDef p) => !Done(s, p.Id) && Locked(s, c, p) is null;

    /// <summary>The next thing to build: the first project, in order, that is under way or open.</summary>
    public static ProjectDef? Next(GameState s, ContentDb c) =>
        c.Projects.FirstOrDefault(p => !IsOptional(p) && !Done(s, p.Id) && (Started(s, p.Id) || Available(s, c, p)));   // optional town upgrades & cable augmentations are never the next build (DP6, NET1)

    /// <summary>The next project in its act that waits only on something you can do yourself (recall a page, lease the depot).</summary>
    public static ProjectDef? Waiting(GameState s, ContentDb c) =>
        c.Projects.FirstOrDefault(p => !IsOptional(p) && !Done(s, p.Id) && !Started(s, p.Id) && s.ActIndex >= p.Act
            && p.RequiresProjects.All(r => Done(s, r)) && p.Requires.All(x => ActRules.Met(s, x))
            && ((p.RequiresEntry is { } e && s.Entries.GetValueOrDefault(e) is not (EntryStatus.Recalled or EntryStatus.Drifting)) || (p.RequiresDepot && !s.HasDepot)));

    /// <summary>The Almanac page to recall next for a waiting project: its own page if readable, else the first readable page it depends on.</summary>
    public static AlmanacEntryDef? PageToRecall(GameState s, ContentDb c, ProjectDef p) =>
        p.RequiresEntry is { } e ? Readable(s, c, e, 0) : null;

    private static AlmanacEntryDef? Readable(GameState s, ContentDb c, string id, int depth)
    {
        if (depth > 12 || !c.Almanac.TryGetValue(id, out var entry)) return null;
        var status = s.Entries.GetValueOrDefault(id);
        if (status is EntryStatus.Recalled or EntryStatus.Drifting) return null;
        if (status == EntryStatus.Readable) return entry;
        foreach (var r in entry.Requires)
            if (Readable(s, c, r, depth + 1) is { } page) return page;
        return null;
    }

    /// <summary>What stops the next action on this project right now, with this kit to hand. Null when it can be done.</summary>
    public static string? Blocked(GameState s, ContentDb c, ProjectDef p, Tools onSite)
    {
        if (Locked(s, c, p) is { } locked) return locked;
        if (Step(s, p) is not { } st) return "already built";
        // EA2b: nothing starts until its parts are on site (bought at the Yard, then carried or trucked)
        if (!Started(s, p.Id)) return YardRules.NotOnSite(s, c, p, onSite);
        var prog = ProgressOf(s, p.Id);
        if (prog.WaitUntil > s.Day) return $"{(st.WaitText.Length > 0 ? st.WaitText : "waiting")} until {s.DateOf(prog.WaitUntil)}";
        var missing = NeedsOf(st) & ~onSite;
        return missing == Tools.None ? null : $"bring the {Act.Actions.Names(missing)} from the van";
    }

    /// <summary>How often a connection made in a hurry goes on the wrong terminal (HO2), in thousandths.</summary>
    public const int CrossPermille = 400;

    /// <summary>The step under way can be done in a hurry: a connect step, and not while putting a crossed pair right (that's done carefully).</summary>
    public static bool CanHurry(GameState s, ProjectDef p) =>
        Started(s, p.Id) && Step(s, p) is { Kind: StepKind.Connect } && ProgressOf(s, p.Id).Back is null;

    /// <summary>
    /// The game minutes the next action takes: unloading to start, else the step's own; a hurried connection takes half
    /// (and may go on the wrong terminal). The caller passes them (the game's <c>Worked</c>, the bot's pace).
    /// </summary>
    public static int Minutes(GameState s, ProjectDef p, bool hurry = false)
    {
        if (!Started(s, p.Id)) return YardRules.UnloadMinutes;
        if (Step(s, p) is not { } st) return 0;
        return hurry && CanHurry(s, p) ? Math.Max(1, (st.Minutes + 1) / 2) : st.Minutes;
    }

    /// <summary>
    /// A street box's two sides (HO3, THE_FRAME.md §6.5 option B): the main cable's pairs (the exchange side) and the street's.
    /// <see cref="To"/>[k − 1] is the exchange pair street pair k is jumpered to: the next free, dry one, because some of the
    /// main cable's pairs already serve other streets (<see cref="Taken"/>) and some test wet (<see cref="Wet"/>, red-tagged).
    /// </summary>
    public sealed record BoxPlan(int Pairs, IReadOnlyList<int> To, IReadOnlyList<int> Taken, IReadOnlyList<int> Wet);

    /// <summary>The project's connect steps are cross-connects in a street box (the pillar's and cabinets' models).</summary>
    public static bool InBox(ProjectDef p) =>
        p.Model is "site.street-cabinet" or "site.dslam-cabinet" && p.Steps.Any(x => x.Kind == StepKind.Connect);

    /// <summary>
    /// Which exchange pair each street pair goes to in this project's box: the same for a seed and a project every time
    /// (derived, never saved). Null for a project that isn't wired in a box.
    /// </summary>
    public static BoxPlan? Box(GameState s, ProjectDef p)
    {
        if (!InBox(p)) return null;
        int street = p.Steps.Where(x => x.Kind == StepKind.Connect).Max(x => x.Clicks);
        var rng = new DetRng(DetRng.Derive(s.Seed, "box:" + p.Id));
        int pairs = Math.Max(10, street + 5);
        var order = Enumerable.Range(1, pairs).ToList();
        rng.Shuffle(order);
        var taken = order.Take(2 + rng.Next(2)).OrderBy(x => x).ToList();
        var wet = order.Skip(taken.Count).Take(1 + rng.Next(2)).OrderBy(x => x).ToList();
        var to = Enumerable.Range(1, pairs).Where(x => !taken.Contains(x) && !wet.Contains(x)).Take(street).ToList();
        return new BoxPlan(pairs, to, taken, wet);
    }

    /// <summary>Putting a crossed pair right: back at the connect step after a test found it, before the test again.</summary>
    public static bool Revisiting(GameState s, ProjectDef p) => Started(s, p.Id) && ProgressOf(s, p.Id).Back is not null;

    /// <summary>The tag of the end the next connect click puts on (pair 1, 2 …), or the crossed one being put right.</summary>
    public static int PairTag(GameState s, ProjectDef p)
    {
        var prog = ProgressOf(s, p.Id);
        return prog.Back is not null ? prog.CrossedPair : prog.Click + 1;
    }

    /// <summary>
    /// One action on the project. The first unloads its parts at the site (or, for paperwork, pays to start) and starts it;
    /// after that each one does one click of the current step, moves on, and finishes it.
    /// HO2: <paramref name="crosses"/> (a hurried connection that went wrong, decided by <c>Simulation.ProjectStep</c>'s dice)
    /// puts this end on the wrong terminal. Nobody knows: the step goes on as if it were right, until the project's next test
    /// step finds it and sends you back to that one end, then to the test again. Time lost, never progress.
    /// </summary>
    public static bool Do(GameState s, ContentDb c, ProjectDef p, Tools onSite, bool crosses = false)
    {
        if (Blocked(s, c, p, onSite) is not null) return false;
        if (!Started(s, p.Id))
        {
            if (!YardRules.NeedsParts(p)) s.Cash -= p.Cost;   // the parts were paid for at the Yard
            YardRules.Unload(s, p);
            var fresh = new ProjectProgress();
            s.Projects[p.Id] = fresh;
            if (p.Steps[0].WaitDays > 0) fresh.WaitUntil = s.Day + p.Steps[0].WaitDays;   // the form is in; now the wait
            return true;
        }
        var prog = s.Projects[p.Id];
        var st = p.Steps[prog.Step];
        if (crosses && CanHurry(s, p) && prog.Crossed is null) { prog.Crossed = prog.Step; prog.CrossedPair = prog.Click + 1; }
        if (++prog.Click < st.Clicks) return true;
        // the crossed end is on its own terminal again: straight back to the test that found it
        if (prog.Back is { } back) { prog.Step = back; prog.Click = 0; prog.Back = null; return true; }
        // a test reads what was connected before it: a crossed pair sends you back to that one end (the test is done again after)
        if (st.Kind == StepKind.Test && prog.Crossed is { } bad && bad < prog.Step)
        {
            prog.Back = prog.Step;
            prog.Step = bad;
            prog.Click = p.Steps[bad].Clicks - 1;
            prog.Crossed = null;
            s.Emit(EventKind.Defect, $"{p.Name}: the test set reads pair {prog.CrossedPair} crossed. One end went on the wrong terminal; back to it.", p.Id);
            return true;
        }
        prog.Step++; prog.Click = 0;
        if (prog.Step >= p.Steps.Count) { Finish(s, c, p); return true; }
        if (p.Steps[prog.Step].WaitDays > 0) prog.WaitUntil = s.Day + p.Steps[prog.Step].WaitDays;
        return true;
    }

    /// <summary>The project is built: its reward applies. (Paying for it is <see cref="Do"/>'s job.)</summary>
    public static void Finish(GameState s, ContentDb c, ProjectDef p)
    {
        if (!s.ProjectsDone.Add(p.Id)) return;
        s.Projects.Remove(p.Id);
        s.Parts.Remove(p.Id);
        if (p.Reward.LinesIn > 0) BoardRules.Home(s).LinesIn += p.Reward.LinesIn;
        s.Switch.ExtraPanels += p.Reward.Panels;
        if (p.Reward.Region > 0) s.RegionSigned.TryAdd(p.Id, 0);
        if (p.Augments is not null) SwitchRules.SeatWaiting(s, c);   // NET1: augmented copper opens pairs for anyone waiting
        s.Emit(EventKind.Milestone, p.DoneText.Length > 0 ? p.DoneText : $"{p.Name}: built.", p.Id);
        if (p.Id == Net.FinaleRules.SolarSafeProjectId && s.ActIndex >= 8 && (s.Finale?.Blackout ?? Net.BlackoutPhase.Dormant) == Net.BlackoutPhase.Dormant)
            Net.FinaleRules.TriggerBlackout(s);
        Act.WorldYear.Refresh(s, c);   // the year moves on with the act's builds (YR1)
    }

    /// <summary>Each day, the towns your projects opened sign up, over about three weeks.</summary>
    public static void Day(GameState s, ContentDb c)
    {
        foreach (var p in c.Projects.Where(p => p.Reward.Region > 0 && Done(s, p.Id)))
        {
            int signed = s.RegionSigned.GetValueOrDefault(p.Id);
            if (signed >= p.Reward.Region || Town.StormRules.IsDown(s, p.Id)) continue;   // cut off by a storm: nobody signs up (DP5)
            if (Town.OldTowns.Restless(s, c, p) || Nez.NezMoves.Taking(s, p.Id)) continue;   // NezTel's cheaper there and you held your price (DP4)   // two steps behind: nobody comes back while NezTel has broadband there (DP6)
            // the first signing takes about three weeks; lines lost after that come back slowly, by word of mouth (two months)
            bool back = s.RegionFull.Contains(p.Id);
            s.RegionSigned[p.Id] = Math.Min(p.Reward.Region, signed + Math.Max(1, back ? p.Reward.Region / 60 : (p.Reward.Region + 20) / 21));
            if (s.RegionSigned[p.Id] >= p.Reward.Region && s.RegionFull.Add(p.Id) && p.Reward.RegionName.Length > 0)
                s.Emit(EventKind.Milestone, $"{p.Reward.RegionName}: all {p.Reward.Region} signed up.", p.Id);
        }
    }

    /// <summary>What built projects bring in each month: a service on every line, flat income, and the towns they opened.</summary>
    public static long MonthlyRevenue(GameState s, ContentDb c) =>
        c.Projects.Where(p => Done(s, p.Id)).Sum(p =>
            p.Reward.PerSubscriber * s.LiveSubscribers + p.Reward.MonthlyRevenue
            + s.RegionSigned.GetValueOrDefault(p.Id) * (p.Reward.RegionFee + Town.OldTowns.FeeRise(s, c, p) - Nez.NezMoves.FeeCut(s, p.Id)) * (30 - Math.Min(30, s.DownDays.GetValueOrDefault(p.Id))) / 30);   // a day cut off is a day unpaid (DP5)

    /// <summary>What built projects cost each month, except bills another built project has ended (your own link replaces the lease).</summary>
    public static long MonthlyCost(GameState s, ContentDb c)
    {
        return FixedBills(s, c)
             + c.Projects.Where(p => Done(s, p.Id)).Sum(p => s.RegionSigned.GetValueOrDefault(p.Id) * p.Reward.RegionCost);
    }

    /// <summary>
    /// What to keep back when starting a project: a month of the bills you already pay, plus the new one this project adds,
    /// so building never leaves you unable to pay rent (EA2e).
    /// </summary>
    public static long Reserve(GameState s, ContentDb c, ProjectDef p) =>
        FixedBills(s, c) + World.Simulation.RentPerMonth + (s.HasDepot ? Work.StaffRules.DepotRentPerMonth : 0) + Work.WorkRules.MonthlyUpkeep(s, c) + p.Reward.MonthlyCost;

    /// <summary>Bills built projects run up whatever their towns pay (power, leases, upkeep); a town's own running cost is covered by its fees.</summary>
    private static long FixedBills(GameState s, ContentDb c)
    {
        var cancelled = c.Projects.Where(p => Done(s, p.Id) && p.Reward.Cancels is not null).Select(p => p.Reward.Cancels!).ToHashSet();
        return c.Projects.Where(p => Done(s, p.Id) && !cancelled.Contains(p.Id)).Sum(p => p.Reward.MonthlyCost);
    }

    /// <summary>What the first action at the site is called: unload the crate, check the lorry's delivery, or pay and start.</summary>
    public static string StartVerb(ProjectDef p) => p.Parts switch
    {
        PartsBy.Van => "Unload the parts crate and start",
        PartsBy.Lorry => "Check the lorry's delivery against the order and start",
        _ => p.Cost > 0 ? $"Pay ${p.Cost} and start" : "Open the work order and start",
    };

    /// <summary>The next action's words: starting it, or the current step.</summary>
    public static string? NextVerb(GameState s, ProjectDef p) =>
        Step(s, p) is not { } st ? null
        : !Started(s, p.Id) ? StartVerb(p)
        : Revisiting(s, p) ? $"Put pair {ProgressOf(s, p.Id).CrossedPair} on its own terminal (the test found it crossed)"
        : $"{st.Verb} ({ProgressOf(s, p.Id).Click + 1} of {st.Clicks})";

    /// <summary>The kind of work the next action is (unloading to start counts as carrying the crate in).</summary>
    public static StepKind KindNow(GameState s, ProjectDef p) =>
        !Started(s, p.Id) ? StepKind.Carry : Step(s, p)?.Kind ?? StepKind.Fasten;

    /// <summary>Built by decree (god keys, skipped autoplay jobs, act starts): pays for the parts if nobody has yet.</summary>
    public static void GodBuild(GameState s, ContentDb c, ProjectDef p)
    {
        if (Done(s, p.Id)) return;
        if (!Started(s, p.Id) && !YardRules.Bought(s, p.Id)) s.Cash -= p.Cost;
        Finish(s, c, p);
    }

    /// <summary>Enough cash to start this project and still pay next month's bills.</summary>
    public static bool CanAffordStart(GameState s, ContentDb c, ProjectDef p) => s.Cash >= p.Cost + Reserve(s, c, p);

    /// <summary>The kit a step needs on site, as flags.</summary>
    public static Tools NeedsOf(ProjectStepDef st) =>
        st.Needs.Aggregate(Tools.None, (t, n) => t | (Enum.TryParse<Tools>(n, true, out var x) ? x : Tools.None));

    private static string Words(ConditionKind k) => k switch
    {
        ConditionKind.Subscribers => "subscribers",
        ConditionKind.LedgerServed => "Last Mile homes connected",
        ConditionKind.ProjectsDone => "projects built",
        ConditionKind.Staff => "staff",
        ConditionKind.Cash => "cash",
        _ => k.ToString().ToLowerInvariant(),
    };
}
