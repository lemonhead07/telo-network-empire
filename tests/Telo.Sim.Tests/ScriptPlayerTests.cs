using Telo.Sim.Content;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Act;
using Telo.Sim.Ledger;
using Telo.Sim.Planet;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>
/// The spine's proof: a player made of rules plays today's game from the first message to the farm line, choosing one action
/// at a time from the same list the player has. No god keys, no direct state edits.
/// </summary>
public class ScriptPlayerTests
{
    private readonly Xunit.Abstractions.ITestOutputHelper _out;
    public ScriptPlayerTests(Xunit.Abstractions.ITestOutputHelper output) => _out = output;

    /// <summary>D42's pace (the goal), and the spread the unchanged game shows across seeds (the test's limit). See the pace check.</summary>
    private const double GoalActHours = 8, GoalRunHours = 30, MaxActHours = 12, MaxRunHours = 36;
    /// <summary>
    /// The floor: no shortcut skips the work. D42's is 20 h. OJ1 (2026-12-04) took the late game's odd jobs out, which left
    /// 17.4 h on this seed (15.2-17.4 on 1983, 7 and 42), as D74 planned (DEPTH.md §5, Q23: shorter and honest, never padded).
    /// DP3's upgrade visits brought it back to 21.3 h (19.3-21.3 on the three seeds), so the floor is 20 h again; DP5 and DP6
    /// put the rest of the late game's work back.
    /// </summary>
    private const double MinRunHours = 20;

    private static (Simulation Sim, ActorState Me, PlanetGen Gen) NewGame()
    {
        var sim = Simulation.NewGame(TestContent.Db, 1983);
        return (sim, sim.Actor(), TestContent.Planet(1983));
    }

    private static bool FarmServed(Simulation sim) =>
        sim.Content.Premises.Values.Where(p => p.PoleLine is not null).All(p => LedgerRules.StatusOf(sim.State, p.Id) == PromiseStatus.Served);

    [Fact]
    public void The_bot_plays_from_the_first_message_to_the_farm_line()
    {
        var (sim, me, gen) = NewGame();
        var log = new List<string>();
        var money = new SortedDictionary<int, string>();
        var chapters = new List<int> { Plot.Index(sim.State, sim.Content) };
        var taken = Bot.Play(sim, me, gen, () => FarmServed(sim) || sim.State.Day > Simulation.StartDate.Day + 1100, 120000,
            (id, why) => { log.Add($"{sim.State.Date} {Clock.Text(sim.State)} {id}  ({why})"); if (Plot.Index(sim.State, sim.Content) != chapters[^1]) chapters.Add(Plot.Index(sim.State, sim.Content)); if (sim.State.Day % 45 == 0 && !money.ContainsKey(sim.State.Day)) money[sim.State.Day] = $"{sim.State.Date}: ${sim.State.Cash} subs={sim.State.LiveSubscribers} staff={sim.State.StaffMembers.Count} act={sim.State.ActIndex} mailbill={sim.State.MailBillCents}"; });

        Assert.True(FarmServed(sim), $"farm line not built. at={me.Place} van={me.VanAt} holding={me.Holding} kit={string.Join(",", me.Kit.Select(k => k.Key + "@" + k.Value))} lines={string.Join(",", sim.State.Lines.Select(l => l.Key + ":" + l.Value.Planted + "/" + l.Value.Strung))}\nacts: {string.Join(" | ", Actions.For(sim, me, gen).Where(x => !x.Id.StartsWith("go:lot")).Select(x => x.Id + (x.Ready ? "" : "[" + x.Blocked + "]")))}\nmoney:\n{string.Join("\n", money.Values)}\nLast actions:\n" + string.Join("\n", log.TakeLast(6)));
        Assert.Equal(OnboardingStep.Free, Onboarding.Current(sim.State, sim.Content));
        Assert.Contains(taken, id => id == "messages");
        Assert.Contains(taken, id => id.StartsWith("install:do:"));
        Assert.Contains(taken, id => id == "switch:throw");
        Assert.Contains(taken, id => id.StartsWith("knock:"));
        Assert.Contains(taken, id => id == "pole:plant");
        Assert.True(sim.State.LiveSubscribers >= 4);
        // one plot line, no overlap: every chapter, in order, never going back, at least as far as the one after the farm line
        Assert.Equal(Enumerable.Range(0, chapters.Count), chapters);
        Assert.True(chapters[^1] > sim.Content.Plot.ToList().FindIndex(ch => ch.Id == "ch-farm"));
    }

    /// <summary>One run from the first message to Act 6 on a sim seed (the planet is always the game's one world).</summary>
    private sealed record Run(Simulation Sim, ActorState Me, PlanetGen Gen, List<string> Acts, List<double> Hours, List<string> Log,
                              Dictionary<string, double> Tally, Interest Meter, List<string> LateOddJobs);

    private static Run PlayToAct6(ulong seed)
    {
        var sim = Simulation.NewGame(TestContent.Db, seed);
        var me = sim.Actor();
        var gen = TestContent.Planet(1983);
        var s = sim.State;
        var log = new List<string>();
        var acts = new List<string>();
        var late = new List<string>();
        double lastReal = 0;
        double Hours() => sim.RealSeconds / 3600;
        var hours = new List<double>();                 // real hours of play when each act began
        var tally = new Dictionary<string, double>();   // where the real seconds went, by the line being followed
        var meter = new Interest();                     // DP2: the same seconds by purpose, quiet days, choices, the dullest stretch
        Bot.Play(sim, me, gen, () => s.ActIndex >= 6 || s.Day > Simulation.StartDate.Day + 365 * 30, 500000,
            (id, why) =>
            {
                // TIME1 (D63): the meter counts real seconds of work and travel (Simulation.RealSeconds), not clock minutes
                double d = sim.RealSeconds - lastReal;
                lastReal = sim.RealSeconds;
                var k = $"act{s.ActIndex} {id.Split(':')[0]} | " + System.Text.RegularExpressions.Regex.Replace(why, @"[0-9$,]+", "#");
                tally[k[..Math.Min(k.Length, 90)]] = tally.GetValueOrDefault(k[..Math.Min(k.Length, 90)]) + d;
                meter.Record(id, why, d, s.ActIndex, s.Day, () => Interest.Options(s, sim.Content));
                if (s.ActIndex >= 3 && id.StartsWith("oddjob:")) late.Add($"{s.Date} {id} ({why})");
                log.Add($"{s.Date} {Clock.Text(s)} {id}  ({why})");
                if (acts.Count == 0 || !acts[^1].StartsWith($"act {s.ActIndex}:"))
                {
                    hours.Add(Hours());
                    acts.Add($"act {s.ActIndex}: {s.Date} subs={s.TotalSubscribers} cash={s.Cash} projects={s.ProjectsDone.Count} realHours={Hours():0.0} lastMonth={s.RevenueLastMonth}");
                }
            });
        meter.Finish(s.ActIndex);
        return new Run(sim, me, gen, acts, hours, log, tally, meter, late);
    }

    /// <summary>
    /// Early access is Acts 0 to 5: the bot plays from the first message to the lit board at the end of The Core (Act 5, D46) by
    /// choosing actions, no cheats, so every step is reachable from the one before (nothing gated behind something that never comes).
    /// DP2: it prints the interest meter's table per act. TELO_SEEDS=1983,7,42 plays those sim seeds too, by hand (the check stays
    /// one seed, so it stays fast): each must reach Act 6 with no odd job from Act 3 (OJ1); their pace and money are printed only.
    /// </summary>
    [Fact]
    public void The_bot_plays_from_the_first_message_through_act_5()
    {
        var run = PlayToAct6(1983);
        var (sim, me, gen, acts, hours, log) = (run.Sim, run.Me, run.Gen, run.Acts, run.Hours, run.Log);
        var s = sim.State;
        _out.WriteLine(string.Join("\n", acts));
        if (Environment.GetEnvironmentVariable("TELO_BOTLOG") is { } path) File.WriteAllLines(path, log);   // the whole run, for reading
        foreach (var kv in run.Tally.OrderByDescending(k => k.Value).Take(15)) _out.WriteLine($"  {kv.Value / 3600:0.0}h  {kv.Key}");
        _out.WriteLine("INTEREST seed 1983");
        foreach (var line in run.Meter.Lines()) _out.WriteLine($"INTEREST {line}");
        Assert.True(s.ActIndex >= 6,
            $"stuck in act {s.ActIndex} on {s.Date}: subs={s.TotalSubscribers} cash={s.Cash} archive={s.Archive} projects={string.Join(",", s.ProjectsDone)}\n" +
            $"next: {Guidance.Next(s, sim.Content).Text}\n" + string.Join("\n", acts) + "\nLast actions:\n" + string.Join("\n", log.TakeLast(12)));
        // FX1: the street's faults are found and fixed by the procedure (the frame, the pits, the joint, the proof), no step done for it
        _out.WriteLine($"STREET FAULTS fixed: {s.StreetFaultsFixed}, pits lifted: {log.Count(l => l.Contains(" fault:open:"))}");
        Assert.True(s.StreetFaultsFixed >= 1, "no street fault found and fixed on the way to Act 6");
        // EA2e/EA2f: the pace (D42). The goal for a perfect player: no act drags past 8 real hours and the whole run stays in
        // 20-30, with no shortcut skipping the work (the floor). Acts 1-2 fill with hand work in Wrenfold, Kettle Cross and Highmoor.
        // EV1 (2026-11-30) measured the unchanged game on six seeds: 29.4 h on this one, 32-36 h on the other five, single acts
        // up to 11.2 h. One seed can't hold the goal (any early change sends the bot down another path), so the goal is reported
        // and the test fails only past that measured spread: an act over 12 h, or the run over 36 h (OWNER_QUESTIONS Q14).
        for (int i = 1; i < hours.Count; i++)
        {
            Assert.True(hours[i] - hours[i - 1] <= MaxActHours, $"act {i - 1} took {hours[i] - hours[i - 1]:0.0} real hours\n" + string.Join("\n", acts));
            if (hours[i] - hours[i - 1] > GoalActHours) _out.WriteLine($"PACE: act {i - 1} took {hours[i] - hours[i - 1]:0.0} real hours (goal {GoalActHours})");
        }
        Assert.InRange(hours[^1], MinRunHours, MaxRunHours);
        if (hours[^1] > GoalRunHours) _out.WriteLine($"PACE: {hours[^1]:0.0} real hours to act 6 (goal 20-{GoalRunHours})");
        // EA1: money stays tight enough to matter (bands in DECISIONS.md D41), and a year into mobile (Act 6) it hasn't run away.
        // Acts 3 and 4 begin the day the last project is paid for, so their floor is "not in debt" rather than savings.
        // DC1: The Core's buildings soak up what Act 4 leaves; Act 6 begins just after paying for the lit board.
        foreach (var line in acts)
        {
            int act = int.Parse(line[4..line.IndexOf(':')]);
            long cash = long.Parse(line[(line.IndexOf("cash=") + 5)..].Split(' ')[0]);
            Assert.InRange(cash, Bands[act].Lo, Bands[act].Hi);
        }
        // through the acts' own work, not around it: The Core is built, every data-centre project in it
        Assert.All(sim.Content.Projects.Where(p => p.Act == 5 && p.Id != "proj-peering"), p => Assert.Contains(p.Id, s.ProjectsDone));
        int act6 = s.Day;
        // a year, ending on the last day of a month (CAL1, 2026-12-07): the window used to end wherever 365 days fell, so a start
        // three days later took one more month's revenue (about $31k) and read $300.6k against $269k on the same game
        int end = act6 + 365;
        while (!new Core.GameDate(end + 1).IsFirstOfMonth) end--;
        Bot.Play(sim, me, gen, () => s.Day >= end, 200000);
        _out.WriteLine($"a year into act 6: {s.Date} subs={s.TotalSubscribers} cash={s.Cash}");
        Assert.InRange(s.Cash, 0, 300_000);
        Assert.Contains("proj-first-mast", s.ProjectsDone.Concat(s.Projects.Keys).Append(Telo.Sim.Build.ProjectRules.Next(s, sim.Content)?.Id ?? ""));

        // DP2: more seeds by hand (TELO_SEEDS=1983,7,42): the table for each, and the rules that hold on every seed
        var late = run.LateOddJobs.Select(x => $"seed 1983: {x}").ToList();
        foreach (var extra in (Environment.GetEnvironmentVariable("TELO_SEEDS") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(ulong.Parse).Where(x => x != 1983))
        {
            var other = PlayToAct6(extra);
            _out.WriteLine($"INTEREST seed {extra}: {other.Hours[^1]:0.0} h to act 6, street faults fixed {other.Sim.State.StreetFaultsFixed}");
            _out.WriteLine(string.Join("\n", other.Acts));
            foreach (var line in other.Meter.Lines()) _out.WriteLine($"INTEREST {line}");
            foreach (var line in other.Acts)
            {
                int act = int.Parse(line[4..line.IndexOf(':')]);
                long cash = long.Parse(line[(line.IndexOf("cash=") + 5)..].Split(' ')[0]);
                if (cash < Bands[act].Lo || cash > Bands[act].Hi) _out.WriteLine($"BANDS: seed {extra} act {act} began with ${cash} (band {Bands[act].Lo}-{Bands[act].Hi})");
            }
            Assert.True(other.Sim.State.ActIndex >= 6, $"seed {extra} stuck in act {other.Sim.State.ActIndex}: {Guidance.Next(other.Sim.State, other.Sim.Content).Text}\n" + string.Join("\n", other.Log.TakeLast(12)));
            late.AddRange(other.LateOddJobs.Select(x => $"seed {extra}: {x}"));
        }
        // OJ1: from Act 3 the town's odd jobs go to Sol's counter, and the bot never takes one
        Assert.True(late.Count == 0, $"{late.Count} odd jobs from Act 3:\n" + string.Join("\n", late.Take(5)));
    }

    /// <summary>
    /// D41's money bands: cash on the day each act begins (Acts 0-6). Act 4's floor was $500 from OJ1 to DP3 (2026-12-04): the
    /// late odd jobs had been about $2,800 of Act 3's income. DP3's upgrade visits brought the money back ($2,945 on this seed).
    /// </summary>
    private static readonly (long Lo, long Hi)[] Bands = { (0, long.MaxValue), (300, 3_000), (500, 6_000), (0, 20_000), (500, 25_000), (8_000, 80_000), (1_500, 60_000) };

    [Fact]
    public void The_same_seed_plays_the_same_game_and_actors_survive_a_save()
    {
        string Run()
        {
            var (sim, me, gen) = NewGame();
            var ids = Bot.Play(sim, me, gen, () => sim.State.LiveSubscribers >= 2, 4000);
            return string.Join(",", ids) + $"|{sim.State.Cash}|{sim.State.Day}|{me.Place}";
        }
        Assert.Equal(Run(), Run());

        var (s2, a2, g2) = NewGame();
        Bot.Play(s2, a2, g2, () => s2.State.Customers.Count > 0 && a2.Place != Places.Room, 500);
        var back = SaveCodec.FromJson(SaveCodec.ToJson(s2.State), TestContent.Db);
        Assert.Equal(a2.Place, back.Actors["player"].Place);
        Assert.Equal(a2.VanAt, back.Actors["player"].VanAt);
    }
}

public class PhoneTests
{
    [Fact]
    public void One_text_in_each_morning_and_the_night_text_ends_the_day()
    {
        var sim = Simulation.NewGame(TestContent.Db, 7);
        Assert.Single(sim.State.Texts);
        Assert.Equal(sim.Content.Plot[0].Text, sim.State.Texts[0].Body);
        int day = sim.State.Day;
        Telo.Sim.Phone.PhoneRules.SendNight(sim);
        Assert.Equal(day + 1, sim.State.Day);
        Assert.Equal(2, sim.State.Texts.Count(t => !t.Out));       // the next morning's text came in
        sim.AdvanceDay();
        Assert.Equal(3, sim.State.Texts.Count(t => !t.Out));
        Assert.Single(sim.State.Texts, t => t.Out);
    }
}

public class PlannerTests
{
    private readonly Xunit.Abstractions.ITestOutputHelper _out;
    public PlannerTests(Xunit.Abstractions.ITestOutputHelper output) => _out = output;

    [Fact]
    public void A_day_is_what_fits_with_travel_between_and_grey_where_nobody_is_home()
    {
        var sim = Simulation.NewGame(TestContent.Db, 11);
        var gen = TestContent.Planet(11);
        var s = sim.State;
        s.Modems = 20;
        sim.AddCustomer("Ada Firth", "family", 30); sim.AddCustomer("Bo Wren", "family", 30);   // past the first hour: people keep hours now
        for (int i = 0; i < 12; i++) { s.MessagesWaiting = 1; sim.TakeEnquiry(); }
        for (int i = 0; i < 6; i++) sim.OfferJob();
        int tomorrow = s.Day + 1;
        while (Clock.IsWeekend(tomorrow)) tomorrow++;
        var plan = Telo.Sim.Plan.PlanRules.AutoPlan(s, sim.Content, gen, tomorrow);

        Assert.NotEmpty(plan.Slots);
        int end = Telo.Sim.Plan.PlanRules.DayStarts;
        foreach (var slot in plan.Slots)
        {
            Assert.True(slot.Start >= end + slot.TravelMinutes - 1, "slots overlap or skip the travel");
            Assert.Null(slot.Grey);
            end = slot.Start + slot.Minutes;
        }
        Assert.True(end <= Telo.Sim.Plan.PlanRules.DayEnds);
        _out.WriteLine($"Jobs that fit in one day, alone: {plan.Slots.Count} " +
                       string.Join(", ", plan.Slots.Select(x => $"{Telo.Sim.Plan.PlanRules.Clock(x.Start)} {x.Title} ({x.Minutes}m, {x.TravelMinutes}m travel)")));

        // a family that's out at work: pinned for eleven on a weekday, it shows grey
        var away = Telo.Sim.Work.StaffRules.Tickets(s, sim.Content).FirstOrDefault(t => t.LotId is { } l && sim.Content.Lots[l].Archetype == "family");
        if (away is not null)
        {
            var sheet = Telo.Sim.Plan.PlanRules.PlanFor(s, tomorrow);
            sheet.Slots.Clear();
            sheet.Slots.Add(new Telo.Sim.Plan.PlanSlot { TicketKey = away.Key });
            Telo.Sim.Plan.PlanRules.Lay(s, sim.Content, gen, sheet);
            sheet.Slots[0].Start = 5 * 60;   // 11:00
            Assert.NotNull(Telo.Sim.Plan.PlanRules.AwayAt(s, sim.Content, sim.Content.Lots[away.LotId!], tomorrow, 5 * 60));
        }
    }
}

public class AssemblyTests
{
    private static readonly string[] Verbs = { "Undo", "Test", "Replace", "Do", "Fit" };

    [Fact]
    public void Every_assembly_makes_a_job_of_five_steps_or_fewer_and_the_same_job_has_the_same_fault()
    {
        foreach (var a in TestContent.Db.Assemblies.Values)
            for (ulong seed = 1; seed < 40; seed++)
            {
                var (steps, fault) = Telo.Sim.Minigames.Assembly.AssemblyRules.Steps(a, seed);
                Assert.InRange(steps.Count, 2, 5);
                Assert.All(steps, st => Assert.Contains(Verbs, v => st.Verb.StartsWith(v)));
                Assert.Equal(fault, Telo.Sim.Minigames.Assembly.AssemblyRules.Steps(a, seed).Fault);
                if (a.Mode == "repair") Assert.True(fault!.CanFail);
            }
        // different jobs find different faults (the radio has three things that can go)
        var radio = TestContent.Db.Assemblies["asm-radio"];
        var faults = Enumerable.Range(1, 30).Select(i => Telo.Sim.Minigames.Assembly.AssemblyRules.Steps(radio, (ulong)i).Fault!.Id).Distinct().Count();
        Assert.True(faults >= 2);
    }
}

public class NezTests
{
    [Fact]
    public void Nez_notices_competes_then_takes_a_house_a_week_but_never_the_last_house_on_the_road()
    {
        var sim = Simulation.NewGame(TestContent.Db, 21);
        var s = sim.State;
        Assert.Equal(Telo.Sim.Nez.NezStage.Background, Telo.Sim.Nez.NezRules.Stage(s));
        for (int i = 0; i < 10; i++) sim.AddCustomer($"Sub {i}", "family", 30);
        while (s.Day % 7 != 6) sim.AdvanceDay();
        sim.AdvanceDay();
        Assert.True(s.NezNoticed);
        Assert.Empty(s.NezLots);                                       // noticed, not yet taking houses
        for (int i = 0; i < 6; i++) sim.AddCustomer($"More {i}", "family", 30);
        // a line that stays down keeps your service short of a nine better than NezTel's, so nobody switches back
        // and Nez's own pace is what's measured here (switching is ServiceTests' job)
        s.Faults.Add(new Fault { Id = "fault-test", CustomerId = s.Customers[0].Id, Text = "a crackle", OpenedDay = s.Day });
        Assert.Equal(Telo.Sim.Nez.NezStage.Territory, Telo.Sim.Nez.NezRules.Stage(s));
        sim.AdvanceDays(7);
        Assert.Single(s.NezLots);                                      // slow: one a week
        sim.AdvanceDays(7 * 30);
        Assert.All(s.NezLots, id => Assert.Null(sim.Content.Lots[id].Premise));   // never a Promise Ledger home
        Assert.All(s.NezLots, id => Assert.Equal(LotKind.House, sim.Content.Lots[id].Kind));
        var taken = s.NezLots.First();
        Assert.Equal(KnockResult.AlreadySigned, sim.Knock(taken));
        Assert.DoesNotContain(TownRules.Prospects(s, sim.Content), l => l.Id == taken);
        Assert.True(Telo.Sim.Nez.NezRules.InstallPar > InstallJob.Steps.Sum(d => d.Clicks * d.MinutesPerClick));
        var back = Telo.Sim.Save.SaveCodec.FromJson(Telo.Sim.Save.SaveCodec.ToJson(s), sim.Content);
        Assert.Equal(s.NezLots, back.NezLots);
    }
}

public class BookingTests
{
    private static Simulation PastFirstHour(ulong seed)
    {
        var sim = Simulation.NewGame(TestContent.Db, seed);
        sim.AddCustomer("Ada Firth", "family", 30); sim.AddCustomer("Bo Wren", "family", 30);
        return sim;
    }

    [Fact]
    public void A_day_holds_three_jobs_and_a_long_wait_goes_to_NezTel()
    {
        var sim = PastFirstHour(5);
        var s = sim.State;
        for (int i = 0; i < BookingRules.PlayerCap; i++) { Assert.True(BookingRules.CanStartJob(s, sim.Content)); BookingRules.CountJob(s); }
        Assert.False(BookingRules.CanStartJob(s, sim.Content));          // the fourth waits
        sim.AdvanceDay();
        Assert.True(BookingRules.CanStartJob(s, sim.Content));           // a new day

        s.MessagesWaiting = 1; s.Modems = 0;
        var waiting = sim.TakeEnquiry()!;
        sim.AdvanceDays(BookingRules.GiveUpDays + 2);
        Assert.False(waiting.Live);
        Assert.Contains(waiting.LotId!, s.NezLots);
    }

    [Fact]
    public void Ads_bring_more_bookings_and_cost_money_every_week()
    {
        int Bookings(int ads, out long cash)
        {
            var sim = PastFirstHour(9);
            Assert.True(BookingRules.SetAds(sim.State, sim.Content, ads));
            int got = 0;
            for (int d = 0; d < 56; d++) { int before = sim.State.MessagesWaiting; sim.AdvanceDay(); got += Math.Max(0, sim.State.MessagesWaiting - before); sim.State.MessagesWaiting = 0; }
            cash = sim.State.Cash;
            return got;
        }
        int none = Bookings(0, out long cashNone), leaflets = Bookings(1, out long cashAds);
        Assert.True(leaflets > none, $"leaflets {leaflets} vs none {none}");
        Assert.True(cashAds < cashNone);
        Assert.False(BookingRules.SetAds(PastFirstHour(9).State, TestContent.Db, 3));   // radio isn't for sale yet
    }
}
