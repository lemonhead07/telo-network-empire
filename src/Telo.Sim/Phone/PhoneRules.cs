using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Ledger;
using Telo.Sim.Plan;
using Telo.Sim.Town;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Sim.Phone;

/// <summary>One text on PIP's phone. Saved (v9).</summary>
public sealed class TextMessage
{
    public int Day { get; set; }
    public string From { get; set; } = "PIP";
    public string Body { get; set; } = "";
    /// <summary>Sent by the player (the night text), rather than received.</summary>
    public bool Out { get; set; }
}

/// <summary>
/// The phone is PIP (D34, N4): one text in each morning, one out each night. Sending the night text ends the day.
/// The morning text opens a new chapter when one has started; otherwise it is yesterday in one line.
/// It is for reading only: every decision is still made by moving a thing.
/// </summary>
public static class PhoneRules
{
    public const int Keep = 40;

    public static void Morning(GameState s, ContentDb c)
    {
        if (s.Texts.Any(t => t.Day == s.Day && !t.Out)) return;   // one a day
        string body;
        if (c.Plot.Count > 0 && Plot.Current(s, c) is { } ch && s.ChapterTexted != ch.Id && ch.Text.Length > 0)
        {
            body = ch.Text;
            s.ChapterTexted = ch.Id;
        }
        else body = Yesterday(s);
        if (s.DreamMorning is { } dream) { body = dream + " " + body; s.DreamMorning = null; }   // last night's dream (DR1)
        if (Today(s, c) is { } today) body += " " + today;
        if (WaitOver(s, c) is { } over) body += " " + over;
        if (Town.Upgrades.Arriving(s, c) is { } wave) body += " " + wave;   // a step on the modem ladder arrived (DP3)
        if (Town.StormRules.MorningAfter(s, c) is { } after) body += " " + after;   // last night's storm, by importance (DP5)
        if (Town.StormRules.Forecast(s, c) is { } storm) body += " " + storm;       // one tonight: the day to get ready
        if (Net.EveningBoard.Forgotten(s, c) is { } cord) body += " " + cord;      // a cord left in overnight (EV1)
        Add(s, new TextMessage { Day = s.Day, Body = body });
    }

    /// <summary>
    /// The day ahead, when there's more than a day in it (owner, 2026-11-26): with the driving between them, a day holds
    /// about two jobs, so a pole line or a project goes up over several days around them. Null on an ordinary day,
    /// and in the first hour (one thing at a time).
    /// </summary>
    public static string? Today(GameState s, ContentDb c)
    {
        if (!Onboarding.PhoneRings(s, c)) return null;
        // the day's one or two jobs and their times (TIME2): the timesheet filled the night before, and confirmed bookings
        var lead = Planned(s, s.Day) is { Count: > 0 } today
            ? "Today: " + string.Join(", then ", today.Select(x => $"{PlanRules.Clock(x.Start)} {x.Title}")) + "."
            : null;
        return lead is null ? Busy(s, c) : Busy(s, c) is { } busy ? lead + " " + busy : lead;
    }

    /// <summary>A project's wait ended this morning (HO2, the wait verb): the word that it's over. Null otherwise.</summary>
    public static string? WaitOver(GameState s, ContentDb c)
    {
        var over = s.Projects.Where(kv => kv.Value.WaitUntil == s.Day)
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => c.Project(kv.Key)).OfType<ProjectDef>()
            .Where(p => ProjectRules.Step(s, p) is { Kind: StepKind.Wait }).Select(p => p.Name).ToList();
        return over.Count == 0 ? null : $"The wait is over: {string.Join(" and ", over)} can go on.";
    }

    /// <summary>The player's jobs planned for this day, in order: the timesheet's slots (not the greyed ones) and confirmed bookings.</summary>
    public static List<(int Start, string Title)> Planned(GameState s, int day)
    {
        var list = new List<(int Start, string Title, string Key)>();
        if (s.Plans.FirstOrDefault(p => p.Day == day && p.Who == "player") is { } plan)
            foreach (var slot in plan.Slots.Where(x => x.Grey is null && DayClock.Open(s, x.TicketKey)))
                list.Add((slot.Start, slot.Title, slot.TicketKey));
        foreach (var a in s.Appointments.Where(a => a.Day == day && a.Status == AppointmentStatus.Confirmed && a.Done is null && (day > s.Day || a.End > s.Minute)
                                                && DayClock.Open(s, a.TicketKey) && list.All(x => x.Key != a.TicketKey)))
            list.Add((a.Start, a.Title, a.TicketKey));
        return list.OrderBy(x => x.Start).Select(x => (x.Start, x.Title)).ToList();
    }

    // ---- the day on the timesheet, said on the phone (TIME2, D63) ---------------------------------------
    /// <summary>Walking off a job half done (<see cref="DayClock.Leaving"/>): what PIP says, once each time.</summary>
    public static string Leaving(GameState s, ContentDb c) => s.OnJob is { } j
        ? $"You're leaving {Possessive(Who(c, j.LotId))} half done ({j.Done} of {j.Total}). Much further and today's visit is off."
        : "";

    /// <summary>A job called off (<see cref="DayClock.CallOff"/>): what PIP says.</summary>
    public static string CalledOff(GameState s, ContentDb c, OnJob j) =>
        $"{Who(c, j.LotId)} gave up on today's visit: you left it half done. The work you did stays, and the ticket's back on the rail.";

    /// <summary>
    /// Today's jobs are done (TIME2): nothing planned or booked is left today and nothing is on the clock, after a day with
    /// work in it (the timesheet's jobs done, or the day's three).
    /// </summary>
    public static bool DayDone(GameState s, ContentDb c)
    {
        if (!Onboarding.PhoneRings(s, c) || s.OnJob is not null || DayClock.Due(s) is not null || s.Installs.Count > 0) return false;
        if (BookingRules.JobsToday(s) >= BookingRules.PlayerCap) return true;
        var plan = s.Plans.FirstOrDefault(p => p.Day == s.Day && p.Who == "player");
        return BookingRules.JobsToday(s) > 0 && plan is { Slots.Count: > 0 } && Planned(s, s.Day).Count == 0;
    }

    /// <summary>What PIP says when <see cref="DayDone"/> first holds today.</summary>
    public static string DoneForToday(GameState s, ContentDb c) =>
        "That's today's jobs done. " + (Next(s) is { } next ? $"Next up: {next}. " : "") +
        (PlanRules.Next(s) is null && s.Plans.All(p => p.Day != s.Day + 1 || p.Slots.Count == 0) ? "Fill tomorrow's timesheet, then the bed sleeps you through to it." : "The bed sleeps you through to it whenever you like.");

    /// <summary>The next planned job after today, for the bed and the phone: "Tue 09:10 connecting Rosa Vasquez". Null when nothing is planned.</summary>
    public static string? Next(GameState s)
    {
        for (int day = s.Day + 1; day <= s.Day + 7; day++)
            if (Planned(s, day) is { Count: > 0 } jobs)
                return $"{new Core.GameDate(day).ToDate().ToString("ddd", System.Globalization.CultureInfo.InvariantCulture)} {PlanRules.Clock(jobs[0].Start)} {jobs[0].Title}";
        return null;
    }

    private static string Who(ContentDb c, string lotId) => c.Lots.TryGetValue(lotId, out var lot) ? lot.Resident.Split(" (")[0] : "The customer";
    private static string Possessive(string who) => who.EndsWith('s') ? who + "'" : who + "'s";

    /// <summary>A heavy day: more jobs waiting than a day holds (owner, 2026-11-26). Null otherwise.</summary>
    private static string? Busy(GameState s, ContentDb c)
    {
        // the player's own jobs: bookings, orders and faults nobody has been handed (odd jobs on offer are optional)
        int jobs = StaffRules.Tickets(s, c).Count(t => t.AssignedTo is null && t.Kind != TicketKind.OddJob);
        var building = new List<string>();
        foreach (var (id, line) in s.Lines.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            if (line.Planted > 0 && c.Premises.TryGetValue(id, out var p) && p.PoleLine is not null && LedgerRules.StatusOf(s, id) != PromiseStatus.Served)
                building.Add($"the pole line to {p.Name} ({line.Planted} pole{(line.Planted == 1 ? "" : "s")} up)");
        foreach (var (id, prog) in s.Projects.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            if (!ProjectRules.Done(s, id) && c.Project(id) is { } pd)
                building.Add($"{pd.Name} (step {Math.Min(prog.Step + 1, pd.Steps.Count)} of {pd.Steps.Count})");
        string rest = s.StaffMembers.Any(m => m.Does.Count > 0) ? "hand some over, or the rest keeps till tomorrow" : "the rest keeps till tomorrow";
        if (jobs >= 2 && building.Count > 0)
            return $"Today: {jobs} jobs waiting, and {string.Join(" and ", building)}. Two jobs and the driving is a full day: " +
                   $"{(building.Count == 1 ? "that goes" : "those go")} up over a few days between jobs, and nothing you've put up comes down.";
        if (jobs >= 3) return $"Today: {jobs} jobs waiting. Two and the driving is a full day: {rest}.";
        return null;
    }

    /// <summary>The night text: the player signs the day off. Ends the day (the caller saves).</summary>
    public static void SendNight(Simulation sim, string body = "Done for today.")
    {
        Add(sim.State, new TextMessage { Day = sim.State.Day, Body = body, Out = true, From = "you" });
        sim.Sleep();
    }

    public static IEnumerable<TextMessage> Recent(GameState s, int n) => s.Texts.TakeLast(n);

    private static string Yesterday(GameState s)
    {
        var bits = new List<string> { $"${s.Cash} in the tin", $"{s.LiveSubscribers} on the network" };
        if (s.LastEvening is { } eve) bits.Add(eve.Engaged > 0 ? $"{eve.Engaged} engaged tones last night" : "nobody got the engaged tone");
        if (s.Faults.Count > 0) bits.Add($"{s.Faults.Count} fault{(s.Faults.Count == 1 ? "" : "s")} waiting");
        return string.Join(". ", bits) + ".";
    }

    private static void Add(GameState s, TextMessage t)
    {
        s.Texts.Add(t);
        if (s.Texts.Count > Keep) s.Texts.RemoveRange(0, s.Texts.Count - Keep);
    }
}
