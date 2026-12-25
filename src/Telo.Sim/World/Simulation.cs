using Telo.Sim.Almanac;
using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Ledger;
using Telo.Sim.Build;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Minigames.OddJob;
using Telo.Sim.Net;
using Telo.Sim.Planet;
using Telo.Sim.Town;
using Telo.Sim.Work;

namespace Telo.Sim.World;

/// <summary>Facade the presentation layer talks to. All mutation goes through here or the *Rules classes.</summary>
public sealed class Simulation
{
    public ContentDb Content { get; }
    public GameState State { get; }
    /// <summary>House installs under way, by lot. Derived: restored from <see cref="GameState.Installs"/> when restarted.</summary>
    public Dictionary<string, InstallJob> Installs { get; } = new();
    /// <summary>Odd jobs and orders on the rug, by lot. Not saved: a half-done one is simply started again.</summary>
    public Dictionary<string, Act.Bench> Benches { get; } = new();
    /// <summary>Real seconds of play lived through <see cref="Live"/> and the work (the script player's meter). Not saved.</summary>
    public double RealSeconds { get; private set; }
    /// <summary>The part of a game minute lived but not yet on the clock (the game's sky reads it). Not saved.</summary>
    public double MinuteFraction { get => _minuteFrac; set => _minuteFrac = Math.Clamp(value, 0, 0.999); }
    private double _minuteFrac;
    /// <summary>
    /// How fast the clock runs by itself, against the eight-minute day (D65, the player's day length in Settings: 8 minutes is 1,
    /// 12 is ⅔, 16 is ½). A run-time option the game sets, never saved; the script player and the tests keep 1.
    /// </summary>
    public double ClockPace { get; set; } = 1;
    /// <summary>A job on the clock was called off (D63): walked off past its settlement, slept on, or left for another. The words are PIP's, for the phone.</summary>
    public event Action<string>? CalledOff;

    /// <summary>The actor with this id, created where the player starts if new.</summary>
    public Act.ActorState Actor(string id = "player")
    {
        if (!State.Actors.TryGetValue(id, out var a)) State.Actors[id] = a = new Act.ActorState { Id = id };
        return a;
    }
    private readonly DetRng _rng;

    public static readonly GameDate StartDate = GameDate.From(1983, 1, 3);
    public const long StartingCash = 400;
    public const long RentPerMonth = 120;
    /// <summary>A new line pays for its modem (sold at cost) and its first month, the day it goes live.</summary>
    public static long ConnectionFee(Customer c) => TownRules.ModemPrice + c.MonthlyFee;

    public Simulation(ContentDb content, GameState state)
    {
        Content = content;
        State = state;
        _rng = new DetRng(state.RngState);
        Act.WorldYear.Refresh(State, Content);   // derived from progress, so a load catches up (YR1)
        AlmanacRules.RefreshStatuses(State, Content, quiet: State.Entries.Count == 0); // derived state is recomputed, never trusted from disk
    }

    public static Simulation NewGame(ContentDb content, ulong seed)
    {
        var s = new GameState { Seed = seed, RngState = seed, Day = StartDate.Day, Cash = StartingCash, MessagesWaiting = 1 };
        foreach (var w in content.Work.Keys) s.WorkStage[w] = 0;
        s.Emit(EventKind.Info, "PIP: \"…signal. Low battery. Year reads 1983. That can't be right.\"");
        Net.SwitchRules.FitModule(s, 0);   // the frame's first module (SB1)
        Stock.Start(s, content);            // what 1983 already makes (CAL1): the first magazine brings only what's new
        var sim = new Simulation(content, s);
        Phone.PhoneRules.Morning(s, content);   // the first text: the first chapter
        return sim; // no odd jobs yet: a new player meets one thing at a time (see Town/Onboarding)
    }

    public void AdvanceDays(int days) { for (int i = 0; i < days; i++) AdvanceDay(); }

    public void AdvanceDay()
    {
        var s = State;
        s.Day++;
        Act.WorldYear.Day(s, Content);   // the year follows the acts' progress (YR1); New Year's Day adds one
        AlmanacRules.Tick(s, Content);
        LedgerRules.Tick(s, Content);
        BoardRules.ApplyEvening(s, Content, s.Day - 1);   // last night at the Board
        BoardService.EndOfDay(s, s.Day - 1);
        BoardService.CoSysopDay(s, Content);
        if (s.Day % 7 == 0) { BoardService.Week(s, Content, _rng); Nez.NezRules.Week(s, Content); BookingRules.Week(s); }
        TownRules.Tick(s, Content, _rng);
        Growth.Tick(s, Content, _rng);        // GROW1: empty building plots advance stage by stage when their town is served well
        OrderRules.Tick(s, Content);
        Stock.Morning(s, Content);            // shelves filled on Mondays, the town's shopping, the magazine on the 1st (CAL1)
        SwitchRules.Tidy(s, Content);
        SwitchRules.FrameDailyTick(s, Content, _rng);   // SB5: cable exhaustion alerts & frame twists (mouse nest / blown lamp)
        StaffRules.EndOfDay(s, Content, _rng, s.Day - 1);
        StormRules.Night(s, Content);         // last night's storm (DP5): the weak things break first, a town may be cut off
        StormRules.Day(s, Content);           // a town cut off loses lines to NezTel
        Net.StreetFaults.Morning(s, Content); // a wet joint in a pit takes out the street below it (FX1; its own dice)
        Net.StreetFaults.Day(s, Content);     // a day dead is remembered
        SurfaceDefects();
        DriftSatisfaction();
        // Word of mouth: happy subscribers bring enquiries.
        BookingRules.Day(s, Content, _rng);   // word of mouth and ads bring bookings; long waits go to NezTel
        ServiceRules.Day(s, Content, _rng);   // service in nines, people leaving NezTel, VIP bookings
        Upgrades.Day(s, Content);             // the modem ladder: a step arrives, its wave of calls (DP3; its own dice)
        if (s.Day % 7 == 0 && Onboarding.Reached(s, Content, OnboardingStep.Free)) Upgrades.Week(s, Content);   // two steps behind: restless
        OldTowns.Day(s, Content);             // a town two steps behind: leafleted, and losing lines each week (DP6)
        Nez.NezMoves.Day(s, Content);         // NezTel answers back: the pole fee, the price cut, the loyalty offer (DP4)
        Build.CrewRules.Night(s, Content, _rng);   // EA4: hired crews finish one step overnight on handed-over projects (85-88% accuracy)
        Net.DataCentreOps.Night(s, Content, _rng); // DC7/DC8: Moss plans pencil strings, Dana clears remote hands
        Build.ProjectRules.Day(s, Content);        // towns your projects opened sign up
        Net.SpectrumAuctionRules.DailyTick(s);     // FULL2: Act 6 live Spectrum Auction rounds & NezTel faxed counter-bids (no-op in Acts 0-5)
        Net.MobileRules.DailyTick(s);              // FULL2: Act 6 RF interference hunts & handover drift (no-op in Acts 0-5)
        Net.PlatformRules.DailyTick(s);            // FULL3: Act 7 Platform briefing & state (no-op in Acts 0-6)
        Net.AlarmStormRules.DailyTick(s);          // FULL3: Act 7 Halden NOC Alarm Storms (no-op in Acts 0-6)
        Net.FinaleRules.DailyTick(s, Content);     // FULL4: Act 8 2034 Blackout Finale & Exchange 0 (no-op in Acts 0-7)
        if (s.Date.IsFirstOfMonth) MonthEnd();
        while (ActRules.TryAdvance(s, Content)) { AlmanacRules.RefreshStatuses(s, Content); Act.WorldYear.Refresh(s, Content); }
        TownRules.HandOver(s, Content, Benches.Values.Where(b => b.Kind != "order").Select(b => b.RefId));   // from Act 3 odd jobs go to Sol's (OJ1)
        Plan.AppointmentRules.Overnight(s, Content, _rng);   // missed windows remembered; today's requests answered
        QuestRules.Day(s, Content);   // a strange job on the machine or at a door (QU1: seeded from the seed, not the dice)
        Phone.PhoneRules.Morning(s, Content);   // one text in, every morning
        s.RngState = _rng.State;
    }

    /// <summary>What the month's billing brings in: every connected line, built projects, DC8 colo + cross-connects, and commercial SLAs.</summary>
    public static long MonthBilled(GameState s, ContentDb c)
    {
        long raw = s.Customers.Where(x => x.Live && x.Installed).Sum(x => x.MonthlyFee)
                 + Build.ProjectRules.MonthlyRevenue(s, c)
                 + Net.DataCentreOps.MonthlyRevenue(s)
                 + Town.ContractRules.MonthlyRevenue(s)
                 + Net.MobileRules.MonthlyRevenue(s)
                 + Net.OrbitRules.MonthlyRevenue(s)
                 + Net.PlatformRules.MonthlyRevenue(s)
                 + Net.FinaleRules.MonthlyRevenue(s);
        return raw * Town.DifficultyRules.PayoutPermille(s) / 1000;
    }

    /// <summary>The late payers: the share of the customers' bills that never comes in, by how billing is done (<see cref="WorkRules.UnpaidPermille"/>).</summary>
    public static long MonthUnpaid(GameState s, ContentDb c) =>
        s.Customers.Where(x => x.Live && x.Installed).Sum(x => x.MonthlyFee) * WorkRules.UnpaidPermille(s, c) / 1000;

    /// <summary>The month's bills, but for the Board's mail bill (it adds up a few pence at a time as the month goes).</summary>
    public static long MonthBills(GameState s, ContentDb c)
    {
        long raw = Build.ProjectRules.MonthlyCost(s, c) + RentPerMonth + (s.HasDepot ? StaffRules.DepotRentPerMonth : 0)
                 + WorkRules.MonthlyUpkeep(s, c) + BoardRules.MonthlyRental(s) + Net.CapacityRules.MonthlyPortUpkeep(s)
                 + Nez.NezMoves.Bills(s) + Net.DataCentreOps.MonthlyPowerBill(s)
                 + Net.MobileRules.MonthlyCost(s)
                 + Net.PlatformRules.MonthlyCost(s)
                 + Net.FinaleRules.MonthlyCost(s);
        return raw * Town.DifficultyRules.BillPermille(s) / 1000;
    }

    private void MonthEnd()
    {
        var s = State;
        long revenue = MonthBilled(s, Content);
        long costs = MonthBills(s, Content) + BoardService.TakeMonthlyBill(s);
        long unpaid = MonthUnpaid(s, Content);
        s.RevenueLastMonth = revenue;
        s.DownDays.Clear();   // DP5: billed, so the days cut off are counted
        s.RevenueThisMonth = 0;
        s.Cash += revenue - unpaid - costs;
        s.Emit(EventKind.Money, unpaid > 0
            ? $"Month closed: billed ${revenue}, ${unpaid} of it never came in, paid ${costs}. Cash ${s.Cash}."
            : $"Month closed: billed ${revenue}, paid ${costs}. Cash ${s.Cash}.");
        if (s.EngagedThisMonth > 0) s.Emit(EventKind.Defect, $"The tally sheet for the month: {s.EngagedThisMonth} engaged tones on {BoardRules.Home(s).LinesIn} lines.");
        s.EngagedThisMonth = 0;
        Nez.NezMoves.Month(s, Content);   // DP4: the pole fee comes off once you beat NezTel by a nine
        Town.FinanceRules.ApplyMonthEnd(s);   // RICH1: bank loan instalment (no-op when no loan is active)
        if (s.Cash < 0) s.Emit(EventKind.Money, "The bank has written. In red ink, which feels personal.");
    }

    private void SurfaceDefects()
    {
        var s = State;
        foreach (var d in s.Defects.Where(d => d.SurfaceDay <= s.Day).ToList())
        {
            s.Defects.Remove(d);
            if (!Town.DifficultyRules.ShouldSurfaceDefect(s, d.Id)) continue;
            var cust = s.Customers.FirstOrDefault(c => c.Id == d.CustomerId);
            if (cust is { Live: true, LotId: not null })
            {
                // A fault at a real address stays broken until someone drives out and fixes it.
                cust.Satisfaction = Math.Max(0, cust.Satisfaction - 10);
                s.Faults.Add(new Fault { Id = s.NewId("fault"), CustomerId = cust.Id, Text = d.Text, Source = d.Source, OpenedDay = s.Day, Stage = d.Stage });
                s.Emit(EventKind.Defect, $"Fault on {PeopleRules.Whose(Content, cust)} line — {d.Text}. It stays broken until you go and fix it.", d.Id);
                continue;
            }
            if (cust is not null) cust.Satisfaction = Math.Max(0, cust.Satisfaction - 25);
            s.Emit(EventKind.Defect, cust is null ? $"Fault: {d.Text}" : $"Fault on {PeopleRules.Whose(Content, cust)} line — {d.Text}", d.Id);
        }
    }

    /// <summary>
    /// Move the clock. Time passes only as the player lives it: nothing jumps it forward except sleep.
    /// Staff finish their tickets as their working day goes by; at six in the morning a new day begins.
    /// </summary>
    public void AdvanceMinutes(int minutes)
    {
        while (minutes > 0)
        {
            // nobody lives the small hours: at two you fall asleep where you stand (see Town/SleepRules)
            int limit = State.Minute < SleepRules.Collapse ? SleepRules.Collapse : Clock.MinutesPerDay;
            int step = Math.Min(minutes, limit - State.Minute);
            int before = State.Minute;
            State.Minute += step; minutes -= step;
            EveningBoard.Advance(State, Content, before);   // tonight at the Board is lived minute by minute (EV1)
            if (State.Minute >= SleepRules.Collapse && State.Minute < Clock.MinutesPerDay) { PassOut(); break; }
            if (State.Minute >= Clock.MinutesPerDay) { State.Minute = 0; AdvanceDay(); }
            else StaffRules.Clocked(State, Content, _rng);
        }
        State.RngState = _rng.State;
    }

    // ---- the day runs on the timesheet (D63, Town/DayClock) ----------------------------------------
    /// <summary>
    /// Live some real seconds: the clock moves as <see cref="DayClock"/> says for where you are. Walking off past the job's
    /// settlement calls it off. The game calls this every frame; the script player for every action.
    /// </summary>
    public void Live(double realSeconds, DayContext at)
    {
        if (realSeconds <= 0) return;
        RealSeconds += realSeconds;
        if (at.Left && State.OnJob is not null) CallOff();
        _minuteFrac += DayClock.MinutesFor(State, Content, realSeconds, at, ClockPace);
        int whole = (int)_minuteFrac;
        if (whole > 0) { _minuteFrac -= whole; AdvanceMinutes(whole); }
    }

    /// <summary>Count real seconds spent on something whose minutes the rules move the clock by themselves (a held step).</summary>
    public void Spent(double realSeconds) => RealSeconds += Math.Max(0, realSeconds);

    /// <summary>
    /// A one-hold job is done (a pole, a project step, the line card, a repair or odd job at the door, the Yard's counter): its
    /// own minutes pass at once (D63, TIME2). While E was held the clock waited (<see cref="DayContext.Working"/>). The bot's
    /// <see cref="Act.Pace.Work"/> and the game both come here.
    /// </summary>
    public void Worked(int minutes) { if (minutes > 0) AdvanceMinutes(minutes); }

    private void CallOff()
    {
        if (DayClock.CallOff(State, Content) is { } job) CalledOff?.Invoke(Phone.PhoneRules.CalledOff(State, Content, job));
    }

    /// <summary>The house install at this lot starts, or is picked up again: the clock follows it (D63).</summary>
    public void StartJob(string lotId, InstallJob job)
    {
        Installs[lotId] = job;
        OnTheClock($"install:{job.CustomerId}", lotId, $"connecting {job.CustomerName}", job.PlannedMinutes, job.StepsDone, job.StepsTotal);
    }

    /// <summary>An odd job or an order is set out on the rug at this lot: the clock follows it (D63).</summary>
    public void StartJob(string lotId, Act.Bench bench)
    {
        Benches[lotId] = bench;
        var t = bench.Task;
        OnTheClock(bench.Kind == "order" ? $"order:{bench.RefId}" : $"job:{bench.RefId}", lotId, Telo.Sim.Core.Words.Mid(t.Title), t.PlannedMinutes, t.StepsDone, t.StepsTotal);
    }

    private void OnTheClock(string key, string lotId, string title, int planned, int done, int total)
    {
        if (State.OnJob is { } on && on.Key == key && on.Day == State.Day) return;   // back to it: still on the clock
        if (State.OnJob is not null) CallOff();                                    // walked off one job to start another
        DayClock.Begin(State, key, lotId, title, planned, done, total);
    }

    /// <summary>A step of the job at this lot is done: the clock moves to where the job's progress says (never back).</summary>
    public void JobStep(string lotId)
    {
        if (State.OnJob is not { } j || j.LotId != lotId) return;
        int done = Installs.TryGetValue(lotId, out var job) ? job.StepsDone : Benches.TryGetValue(lotId, out var b) ? b.Task.StepsDone : j.Done;
        j.Done = Math.Max(j.Done, Math.Min(done, j.Total));
        int to = DayClock.Mark(j, j.Done);
        if (to > State.Minute) AdvanceMinutes(to - State.Minute);
    }

    /// <summary>
    /// A job is finished (signed off, handed back, fixed): if it was on the clock, the clock is at its end; a booked visit is over,
    /// with a tip when nothing was bodged.
    /// </summary>
    public void FinishJob(string ticketKey, bool clean)
    {
        if (State.OnJob is { } j && j.Key == ticketKey)
        {
            State.OnJob = null;
            if (j.Day == State.Day && j.End > State.Minute) AdvanceMinutes(j.End - State.Minute);
        }
        Plan.AppointmentRules.Finished(State, Content, ticketKey, clean);
    }

    /// <summary>Repairs under way at houses (HO4), by lot. Not saved: a half-done repair starts again at the handset.</summary>
    public Dictionary<string, RepairJob> Repairs { get; } = new();

    /// <summary>Let in to mend a fault (HO4): the repair at this house, on the clock.</summary>
    public RepairJob? StartRepair(string lotId, string faultId, bool clock = true)
    {
        if (State.Faults.FirstOrDefault(f => f.Id == faultId) is not { } fault || State.Customers.FirstOrDefault(c => c.Id == fault.CustomerId) is not { } cust) return null;
        if (!Repairs.TryGetValue(lotId, out var job) || job.FaultId != faultId)
            Repairs[lotId] = job = new RepairJob(fault.Id, cust.Id, cust.Name, RepairJob.StageOf(fault));
        if (clock) OnTheClock($"repair:{faultId}", lotId, $"mending {PeopleRules.Whose(Content, cust)} line", RepairJob.PlannedMinutes(job.At), 0, 1);
        return job;
    }

    /// <summary>The clock catches up with the repair at this lot: every check and redo takes its minutes, wrong ones too.</summary>
    public void RepairWorked(string lotId)
    {
        if (!Repairs.TryGetValue(lotId, out var job) || job.ElapsedMinutes <= job.Clocked) return;
        Worked(job.ElapsedMinutes - job.Clocked);
        job.Clocked = job.ElapsedMinutes;
    }

    /// <summary>The repair listened to and fixed: the fault closes (<see cref="Repair"/>). False until the part that was wrong is redone and tested.</summary>
    public bool FinishRepair(string lotId, Tools onSite)
    {
        if (!Repairs.TryGetValue(lotId, out var job) || !job.Fixed) return false;
        Repairs.Remove(lotId);
        return Repair(job.FaultId, onSite);
    }

    /// <summary>A repair done the way the trade does it, all at once (the bot, `Actions`): listen, check outward from the socket
    /// to the part that's wrong, redo it, listen, close the fault. The minutes are the action's (<see cref="RepairJob.PlannedMinutes"/>).</summary>
    public bool RepairByTheBook(string lotId, string faultId, Tools onSite)
    {
        if ((onSite & RepairJob.Needs) != RepairJob.Needs || StartRepair(lotId, faultId, clock: false) is not { } job) return false;
        job.Listen();
        foreach (var step in RepairJob.Line) if (job.Check(step, onSite) == true) break;
        if (!job.Redo(job.At, onSite)) { Repairs.Remove(lotId); return false; }
        job.Listen();
        return FinishRepair(lotId, onSite);
    }

    /// <summary>Fix a surfaced fault (<see cref="TownRules.Repair"/>), and finish the visit. The player's own way is a
    /// <see cref="RepairJob"/> at the house (<see cref="FinishRepair"/>); this is the closing of it, and the bot's whole repair.</summary>
    public bool Repair(string faultId, Tools onSite)
    {
        if ((onSite & TownRules.RepairNeeds) == TownRules.RepairNeeds) Net.LineReadings.Mended(State, Content, faultId);
        if (!TownRules.Repair(State, faultId, onSite)) return false;
        FinishJob($"repair:{faultId}", clean: true);
        return true;
    }

    /// <summary>An odd job done and paid (<see cref="TownRules.CompleteJob"/>), and the visit finished.</summary>
    public OddJob? CompleteJob(string jobId, bool bodged = false)
    {
        var job = TownRules.CompleteJob(State, Content, jobId, bodged);
        if (job is not null) FinishJob($"job:{jobId}", clean: !bodged);
        return job;
    }

    // ---- strange jobs (QU1, Town/QuestRules) ------------------------------------------------------
    /// <summary>Take on a strange job: its message heard on the machine, or its giver at the door.</summary>
    public bool TakeQuest(string id) => QuestRules.Take(State, Content, id);
    /// <summary>Hear the part's person out.</summary>
    public bool QuestHear(string id) => QuestRules.Hear(State, Content, id);
    /// <summary>Answer the part's question.</summary>
    public bool QuestChoose(string id, string option) => QuestRules.Choose(State, Content, id, option);
    /// <summary>One click of a strange job's step outdoors; the caller passes its minutes (judged before the work moves on).</summary>
    public bool QuestStep(string id, Tools onSite) => QuestRules.Do(State, Content, id, onSite);
    /// <summary>One click of mending a site the storm took down (DP5, StormRules.RepairDef).</summary>
    public bool StormStep(string projectId, Tools onSite) => Content.Project(projectId) is { } p && StormRules.Do(State, Content, p, onSite);
    /// <summary>An indoors part handed back on the rug: the visit is over (the clock was on it as a job).</summary>
    public bool QuestBenchDone(string id)
    {
        if (!QuestRules.BenchDone(State, Content, id)) return false;
        FinishJob($"job:{id}", clean: true);
        return true;
    }
    /// <summary>Write the job up in the notebook: it's done, and ends as your answer decided.</summary>
    public Content.QuestEndingDef? QuestWriteUp(string id) => QuestRules.WriteUp(State, Content, id);

    /// <summary>Every morning begins in bed. The presentation puts the player there when this fires (true: they collapsed and were brought home).</summary>
    public event Action<bool>? Morning;

    /// <summary>Go to bed: you wake after a night's sleep (six at the earliest, nine at the latest), owing whatever the night didn't give you.</summary>
    public void Sleep() => Sleep(collapsed: false);
    /// <summary>Tonight's dream is dreamt (DR1): it won't play again, and the morning text says so. Call before <see cref="Sleep()"/>.</summary>
    public void Dreamt(DreamDef dream) => Town.DreamRules.Dreamt(State, dream);

    private void Sleep(bool collapsed)
    {
        CallOff();   // gone to bed with a job half done: called off for today (D63)
        EveningBoard.Bed(State);   // by hand, the rest of tonight is the overnight rules' (EV1)
        _minuteFrac = 0;
        int wake = SleepRules.Sleep(State, collapsed);
        AdvanceDay();
        State.Minute = wake;
        var lvl = SleepRules.Level(State);
        if (collapsed) State.Emit(EventKind.Info, "You woke up in your own bed with your boots on. PIP: \"You fell asleep standing up. I got you home. Don't do that.\"");
        else if (lvl >= Tiredness.Exhausted) State.Emit(EventKind.Info, $"PIP: \"{State.SleepDebt / 60} hours of sleep short. Your hands will shake. Early night tonight.\"");
        Morning?.Invoke(collapsed);
    }

    private void PassOut() => Sleep(collapsed: true);

    /// <summary>
    /// Where a person's hand lets go of a termination (IN2), for the bot and staff: aiming at the seat, off by up to
    /// <see cref="HandSpread"/> thousandths either way. Rested it always seats; tired, the window narrows and some miss.
    /// </summary>
    public int SteadyHand()
    {
        int release = InstallJob.SeatAt + _rng.Range(-HandSpread, HandSpread + 1);
        State.RngState = _rng.State;
        return release;
    }
    public const int HandSpread = 60;

    /// <summary>A line goes live: the customer starts paying, beginning with a connection fee in your hand today.</summary>
    private void GoLive(Customer c) => GoLive(State, Content, c);

    internal static void GoLive(GameState s, ContentDb content, Customer c)
    {
        c.Installed = true;
        // once there is a sysop's terminal, a new caller has to be let in (by you, or by your co-sysop)
        c.HasAccount = !BoardService.TerminalOpen(s) || BoardService.Delegated(s, content);
        long fee = ConnectionFee(c);
        s.Cash += fee;
        if (s.LiveSubscribers == 1) s.Emit(EventKind.Milestone, $"First customer: {c.Name}. A dial tone, a modem shriek, a thank-you, and ${fee} for the connection.", c.Id);
        else s.Emit(EventKind.Money, $"{PeopleRules.Cap(PeopleRules.Whose(content, c))} line is live. ${fee} connection fee, then ${c.MonthlyFee} a month.", c.Id);
    }

    /// <summary>Sleep through the quiet: days pass until something needs the player (a message, a fault, a job, the monthly bill). Returns days slept.</summary>
    public int RestUntilNeeded(int maxDays = 30)
    {
        int n = 0;
        do { Sleep(); n++; }
        while (n < maxDays && Guidance.IsQuiet(State, Content) && !State.Date.IsFirstOfMonth);
        return n;
    }

    /// <summary>A subscriber rings to order something from the catalogue (used by the phone, and by checks).</summary>
    public Order? OfferOrder()
    {
        var order = OrderRules.Offer(State, Content, _rng);
        State.RngState = _rng.State;
        return order;
    }

    public bool CompleteOrder(string orderId, bool bodged)
    {
        bool ok = OrderRules.Complete(State, Content, _rng, orderId, bodged);
        State.RngState = _rng.State;
        if (ok) FinishJob($"order:{orderId}", clean: !bodged);
        return ok;
    }

    /// <summary>The job as its assembly says (parts, fasteners, one seeded fault), or the general repair when there is no assembly for it.</summary>
    public OddJobTask? NewOddJobTask(string jobId) => OddJobTask.For(State, Content, jobId);

    // ---- god keys: skip ahead to see later stages (testing and impatient owners) ----------------
    public string GodCash(long amount) { State.Cash += amount; return $"+${amount}."; }

    /// <summary>Finish whatever the game is currently asking for, by decree.</summary>
    public string GodNextStage(PlanetGen? gen)
    {
        var s = State; var c = Content;
        Customer? SignNext() => TownRules.Prospects(s, c).FirstOrDefault() is { } lot ? TownRules.SignUp(s, lot) : null;
        void Connect(Customer cust)
        {
            if (!cust.SocketFitted) { s.Modems++; TownRules.FitSocket(s, cust.Id, c); }
            if (SwitchRules.Pos(s, cust.Id) is null && SwitchRules.Full(s) && !SwitchRules.OffBoard(c, cust)) { s.Cash = Math.Max(s.Cash, SwitchRules.PanelPrice); SwitchRules.AddPanel(s); }
            SwitchRules.AutoWire(s, c, cust, sloppy: false, decree: true);
            cust.HasAccount = true;
        }
        string done;
        switch (Onboarding.Current(s, c))
        {
            case OnboardingStep.Enquiry:
                s.MessagesWaiting = Math.Max(1, s.MessagesWaiting);
                done = TakeEnquiry() is { } first ? $"{first.Name} signed up." : "Nobody left to sign."; break;
            case OnboardingStep.Install:
                foreach (var cust in s.Customers.Where(x => x.Live && !x.SocketFitted).ToList()) { s.Modems++; TownRules.FitSocket(s, cust.Id, c); }
                done = "House installs done."; break;
            case OnboardingStep.Frame:
                foreach (var cust in s.Customers.Where(x => x.Live && !x.Installed).ToList()) Connect(cust);
                done = "Lines wired and live."; break;
            case OnboardingStep.OddJob:
                if (s.Jobs.Count == 0) TownRules.OfferJob(s, c, _rng);
                done = s.Jobs.FirstOrDefault() is { } job && TownRules.CompleteJob(s, c, job.Id) is not null ? "Odd job done." : "No odd job to do."; break;
            case OnboardingStep.Knock:
                done = SignNext() is { } knocked ? $"{knocked.Name} said yes on the doorstep." : "Nobody left to ask."; break;
            default:
                foreach (var cust in s.Customers.Where(x => x.Live && !x.Installed).ToList()) Connect(cust);
                if (s.Staff == 0)
                {
                    while (s.LiveSubscribers < (WorkRules.Next(s, c, "install")?.RequiresSubscribers ?? 0) && SignNext() is { } extra) Connect(extra);
                    s.Cash = Math.Max(s.Cash, WorkRules.Next(s, c, "install")?.Cost ?? 0);
                    done = WorkRules.Upgrade(s, c, "install") == UpgradeResult.Ok ? "Technician hired." : "Could not hire.";
                }
                else if (gen is not null && c.Premises.Values.FirstOrDefault(p => p.PoleLine is not null && !LineRules.Complete(s, gen, p)) is { } far)
                {
                    int n = LineRules.PoleSites(gen, far).Count;
                    s.Cash += n * far.PoleLine!.PoleCost;
                    for (int i = 0; i < n; i++) LineRules.Plant(s, gen, far, Tools.All);
                    for (int i = 0; i < n; i++) LineRules.String(s, c, gen, far, Tools.All);
                    done = $"Pole line to {far.Name} built.";
                }
                else if (TownRules.Prospects(s, c).Any())
                {
                    while (SignNext() is { } rest) Connect(rest);
                    done = "The whole town is connected.";
                }
                else if (c.Work.ContainsKey(BoardService.WorkId) && !BoardService.Delegated(s, c) && WorkRules.Next(s, c, BoardService.WorkId) is { } coSysop)
                {
                    s.Cash = Math.Max(s.Cash, coSysop.Cost);
                    done = WorkRules.Upgrade(s, c, BoardService.WorkId) == UpgradeResult.Ok ? "Tobi is co-sysop." : GodNextAct();
                }
                else done = GodNextAct();
                foreach (var cust in BoardService.Waiting(s)) cust.HasAccount = true;
                break;
        }
        s.RngState = _rng.State;
        return done;
    }

    /// <summary>Jump to the next act (age), whatever the calendar and the milestones say.</summary>
    /// <summary>
    /// Finish one job ticket by decree, as if it had been done properly: a connection fitted and wired in, a fault fixed,
    /// an order fitted, an odd job done. For sampled auto runs (most jobs skipped, one in a few played in full). Null if
    /// there is no such open ticket.
    /// </summary>
    public string? GodFinishTicket(string key)
    {
        var s = State; var c = Content;
        if (Work.StaffRules.Tickets(s, c).FirstOrDefault(t => t.Key == key) is not { } t) return null;
        var id = key[(key.IndexOf(':') + 1)..];
        switch (t.Kind)
        {
            case Work.TicketKind.Install when s.Customers.FirstOrDefault(x => x.Id == id) is { } cust:
                if (!cust.SocketFitted) { s.Modems++; TownRules.FitSocket(s, cust.Id, c); s.Installs.Remove(cust.Id); if (cust.VipDay is not null) ServiceRules.VipWon(s, c, cust); }
                if (SwitchRules.Pos(s, cust.Id) is null && SwitchRules.Full(s) && !SwitchRules.OffBoard(c, cust)) { s.Cash = Math.Max(s.Cash, SwitchRules.PanelPrice); SwitchRules.AddPanel(s); }
                SwitchRules.AutoWire(s, c, cust, sloppy: false, decree: true);
                cust.HasAccount = true;
                break;
            case Work.TicketKind.Repair: Net.LineReadings.Mended(s, c, id); TownRules.Repair(s, id, Tools.All); break;
            case Work.TicketKind.Order: CompleteOrder(id, false); break;
            case Work.TicketKind.OddJob: TownRules.CompleteJob(s, c, id); break;
        }
        State.RngState = _rng.State;
        return t.Title;
    }

    public string GodNextAct()
    {
        var s = State;
        if (s.ActIndex + 1 >= Content.Acts.Count) return "This is the last act.";
        var next = Content.Acts[s.ActIndex + 1];
        if (next.GateAnnouncement is { } g) s.FiredAnnouncements.Add(g);
        s.ActIndex++;
        s.Emit(EventKind.ActChanged, $"Act {next.Index}: {next.Name}. {next.BusinessModel}. What holds you back now: {next.BindingConstraint}.", next.Id);
        AlmanacRules.RefreshStatuses(s, Content);
        return $"Act {next.Index}: {next.Name} ({next.Years}).";
    }

    private void DriftSatisfaction()
    {
        foreach (var f in State.Faults.ToList())
        {
            var c = State.Customers.FirstOrDefault(x => x.Id == f.CustomerId);
            if (c is null || !c.Live) { State.Faults.Remove(f); continue; }
            c.Satisfaction = Math.Max(0, c.Satisfaction - Work.WorkRules.FaultDayCost(State, Content, f)); // every day on a bad line is remembered (less, once someone answers: support)
        }
        foreach (var c in State.Customers.Where(c => c.Live))
        {
            if (c.Satisfaction < 70 && _rng.ChancePermille(200)) c.Satisfaction++;
            if (c.Satisfaction < 20 && _rng.ChancePermille(100))
            {
                c.Live = false;
                State.Orders.RemoveAll(o => o.CustomerId == c.Id);
                State.Calls.RemoveAll(o => o.CustomerId == c.Id);
                State.Installs.Remove(c.Id);
                if (c.LotId is { } lot) State.NezLots.Add(lot);
                State.Emit(EventKind.Info, $"{c.Name} cancelled. The letter is polite, which is worse.", c.Id);
            }
        }
    }

    public Customer AddCustomer(string name, string archetype, long monthlyFee, bool installed = true)
    {
        var c = new Customer { Id = State.NewId("cust"), Name = name, Archetype = archetype, MonthlyFee = monthlyFee, JoinedDay = State.Day, Installed = installed };
        State.Customers.Add(c);
        if (installed && State.LiveSubscribers == 1) State.Emit(EventKind.Milestone, $"First customer: {name}.", c.Id);
        return c;
    }

    // Placeholder name pool until customers are generated from town data.
    private static readonly string[] First = { "Ada", "Bernard", "Chidi", "Dot", "Eamon", "Fatima", "Gus", "Hilde", "Ines", "Jory", "Kofi", "Lorna", "Marek", "Nell", "Oswin", "Priya", "Quentin", "Rosa", "Sol", "Tamsin" };
    private static readonly string[] Last = { "Hale", "Okafor", "Brennan", "Vasquez", "Lindqvist", "Moss", "Achebe", "Pike", "Duarte", "Kowalski", "Reyes", "Thorne" };
    private static readonly (string Archetype, long Fee)[] Archetypes =
        { ("curious", 8), ("student", 6), ("family", 10), ("gamer", 12), ("small-business", 25), ("price-sensitive", 5), ("reliability-sensitive", 15), ("tech-inexperienced", 9) };

    /// <summary>
    /// A message on the answering machine: word of mouth has reached a neighbour and they want a line.
    /// If everyone in reach has already signed, it is someone with an odd job instead (returns null).
    /// </summary>
    public Customer? TakeEnquiry()
    {
        if (State.MessagesWaiting > 0) State.MessagesWaiting--;
        if (OrderRules.Hear(State, Content) is not null) return null;   // an upgrade call (DP3): the oldest is played first
        Customer? c = null;
        var prospects = TownRules.Prospects(State, Content).ToList();
        // once the round is learned, some calls are existing subscribers wanting something from the catalogue
        bool free = Onboarding.Reached(State, Content, OnboardingStep.Free);
        if (free && (prospects.Count == 0 || _rng.ChancePermille(400)) && OrderRules.Offer(State, Content, _rng) is not null) { }
        else if (prospects.Count > 0)
        {
            var who = Ties.PickProspect(State, Content, prospects, _rng);   // word of mouth runs along ties (DP1)
            c = TownRules.SignUp(State, who, Ties.HeardFrom(State, Content, who.Id));
        }
        else if (Content.Lots.Count == 0)
        {
            var (arch, fee) = Archetypes[_rng.Next(Archetypes.Length)];
            c = AddCustomer($"{First[_rng.Next(First.Length)]} {Last[_rng.Next(Last.Length)]}", arch, fee, installed: false);
        }
        else if (TownRules.OfferJob(State, Content, _rng) is { } job)
            State.Emit(EventKind.Info, $"Message: \"{job.Title}\" — ${job.Pay} if you can come by.", job.LotId);
        State.RngState = _rng.State;
        return c;
    }

    /// <summary>Someone rings with an odd job (used when the phone has nothing better, and by checks).</summary>
    public OddJob? OfferJob()
    {
        var job = TownRules.OfferJob(State, Content, _rng);
        State.RngState = _rng.State;
        return job;
    }

    public KnockResult Knock(string lotId)
    {
        var r = TownRules.Knock(State, Content, _rng, lotId);
        State.RngState = _rng.State;
        return r;
    }

    // ---- the install at the customer's house ---------------------------------------------------
    /// <summary>Start (or restart) the house install for a signed customer. Needs a modem in stock. Same customer, same house, same hidden fault.</summary>
    public InstallJob? NewInstallJob(string customerId)
    {
        var cust = State.Customers.FirstOrDefault(c => c.Id == customerId && c.Live);
        if (cust is null || cust.SocketFitted || State.Modems <= 0) return null;
        // twists (ivy, wasps, an old box...) once the first-hour installs are behind you: the first one you ever do is plain
        bool twists = Onboarding.Reached(State, Content, OnboardingStep.Free);
        var house = cust.LotId is { } lot ? HouseOf(lot) : HouseNeed.None;
        var job = InstallJob.Generate(DetRng.Derive(State.Seed, $"install:{cust.Id}"), cust.Id, cust.Name, twists: twists, house: house);
        return State.Installs.TryGetValue(cust.Id, out var saved) ? job.Restore(saved) : job;
    }

    /// <summary>
    /// What this house needs of the standard (IN1), shown by its tells (a bent aerial, a stained wall, cracked render, a trike):
    /// nothing in the first hour, when every house is a plain one, then what the seed says.
    /// </summary>
    public HouseNeed HouseOf(string lotId) =>
        Onboarding.Reached(State, Content, OnboardingStep.Free) ? InstallJob.HouseNeeds(State.Seed, lotId) : HouseNeed.None;

    /// <summary>Remember how far a house install has got, so a save in the middle of it comes back to the same step.</summary>
    public void RecordInstall(InstallJob job)
    {
        if (State.Customers.Any(c => c.Id == job.CustomerId && c.Live && !c.SocketFitted)) State.Installs[job.CustomerId] = job.Snapshot();
        if (Installs.FirstOrDefault(x => x.Value == job).Key is { } lot) JobStep(lot);
    }

    /// <summary>The sheet the last install you signed off was given (IN3), for the house to show; null in the first hour.</summary>
    public JobSheet? LastSheet { get; private set; }

    /// <summary>Back at the house to put right what the sheet complained of (IN3).</summary>
    public bool CallBack(string sheetId, Tools onSite)
    {
        if (!JobSheets.CallBack(State, sheetId, onSite)) return false;
        FinishJob($"callback:{sheetId}", clean: true);
        return true;
    }

    /// <summary>Sign off a house install: the modem leaves stock, the socket is in, and any bodges go into the wall as latent defects.</summary>
    public bool ApplyInstallOutcome(InstallOutcome o)
    {
        var s = State;
        LastSheet = null;
        if (!o.Complete || !TownRules.FitSocket(s, o.CustomerId, Content)) return false;
        // mistakes compound: every extra bodge on the same line brings all of them to the surface sooner
        var ids = new List<string>();
        for (int i = 0; i < o.Defects.Count; i++)
        {
            ids.Add(s.NewId("defect"));
            s.Defects.Add(new LatentDefect { Id = ids[^1], SurfaceDay = s.Day + Math.Max(3, _rng.Range(10, 45) / o.Defects.Count), Source = "install", CustomerId = o.CustomerId, Text = o.Defects[i], Kind = o.KindOf(i),
                Stage = o.Stages is { } st && i < st.Count ? st[i] : null });
        }
        if (s.Customers.FirstOrDefault(c => c.Id == o.CustomerId) is { } wired) wired.OnePairOnly = o.OnePairOnly;   // IN1: the spare pair, or not
        if (o.OvertimeMinutes > 0 && s.Customers.FirstOrDefault(c => c.Id == o.CustomerId) is { } cust)
            cust.Satisfaction = Math.Clamp(cust.Satisfaction - Math.Min(5, 1 + o.OvertimeMinutes / 30), 0, 100);
        if (s.Customers.FirstOrDefault(c => c.Id == o.CustomerId) is { } signed)
        {
            ServiceRules.InstallSignedOff(s, Content, signed, o.Tested, o.Defects.Count);
            if (o.Seen is { } seen) LastSheet = JobSheets.SignYours(s, Content, signed, seen, ids);   // IN3: they look it over and sign
        }
        s.RngState = _rng.State;
        if (!o.Delegated) FinishJob($"install:{o.CustomerId}", clean: o.Defects.Count == 0);
        return true;
    }

    /// <summary>Throw the switchboard's test switch: every waiting subscriber with a jumper is tried, and the good ones go live.</summary>
    /// <summary>
    /// One action on a project (HO2). In a hurry (a connect step only) it takes half the minutes and the end may go on the
    /// wrong terminal: the dice are thrown only then, so careful play draws nothing from the seed.
    /// </summary>
    public bool ProjectStep(ProjectDef p, Tools onSite, bool hurry = false)
    {
        bool crosses = false;
        if (hurry && ProjectRules.CanHurry(State, p))
        {
            crosses = _rng.ChancePermille(ProjectRules.CrossPermille);
            State.RngState = _rng.State;
        }
        return ProjectRules.Do(State, Content, p, onSite, crosses);
    }

    public List<(string CustomerId, ThrowResult Result)> ThrowSwitch()
    {
        var s = State;
        var results = SwitchRules.Throw(s, Content, _rng);
        // the first line is live: now, and only now, the neighbours start asking for odd jobs
        if (Onboarding.Current(s, Content) == OnboardingStep.OddJob && s.Jobs.Count == 0) TownRules.OfferJob(s, Content, _rng);
        s.RngState = _rng.State;
        return results;
    }
}
