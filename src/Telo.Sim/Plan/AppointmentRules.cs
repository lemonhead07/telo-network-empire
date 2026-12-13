using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Sim.Plan;

public enum AppointmentStatus { Asked, Confirmed }

/// <summary>A time a customer has agreed to be in for a job (saved, v13).</summary>
public sealed class Appointment
{
    public required string TicketKey { get; set; }
    public required string LotId { get; set; }
    public string Title { get; set; } = "";
    public int Day { get; set; }
    /// <summary>The window they'll be in, in minutes since 06:00.</summary>
    public int Start { get; set; }
    public int End { get; set; }
    public AppointmentStatus Status { get; set; }
    /// <summary>When work started inside the window, and when the job was finished. Null until then.</summary>
    public int? Begun { get; set; }
    public int? Done { get; set; }
}

/// <summary>
/// Appointments: jobs on your terms instead of on call. Plan tomorrow on the timesheet in the evening and every job on it
/// asks its customer for a two-hour window. They ring back overnight: by morning it's confirmed, or (if they can't get off
/// work) moved to the evening. Inside a confirmed window they are home, whatever their usual hours. Turn up and the job
/// can be done; don't, and they waited in for nothing and remember it. Dropping in on whoever happens to be home still works.
/// </summary>
public static class AppointmentRules
{
    public const int Window = 120, EarlyMinutes = 30, MissedSatisfaction = 6;
    public const int TimeOffPermille = 700;              // a household out at work takes the morning off for you, mostly
    public const int EveningStart = 11 * 60 + 30;        // 17:30, when the out-at-work households are back

    // ---- the visit ----------------------------------------------------------------------------------
    // A booked job is on the clock like any other (Town/DayClock, D63): the window says when they'll be in, the job's own
    // minutes how long it takes. Time no longer measures speed, so the tip is for care: a booked job done with no bodges.
    public const int BonusPay = 15, BonusSatisfaction = 3;

    /// <summary>A job is finished (signed off, handed back, fixed): a booked visit is over, and tipped if nothing was bodged.</summary>
    public static void Finished(GameState s, ContentDb c, string ticketKey, bool clean)
    {
        if (For(s, ticketKey) is not { Status: AppointmentStatus.Confirmed, Done: null } a || a.Day != s.Day) return;
        // on time: started inside the window (Town/DayClock.Begin marks it), or a quick job at the door done inside it
        bool onTime = a.Begun is not null || (s.Minute >= a.Start - EarlyMinutes && s.Minute < a.End);
        a.Begun ??= s.Minute;
        a.Done = s.Minute;
        if (!clean || !onTime) return;
        s.Cash += BonusPay;
        if (s.Customers.FirstOrDefault(x => x.Live && x.LotId == a.LotId) is { } cust) cust.Satisfaction = Math.Min(100, cust.Satisfaction + BonusSatisfaction);
        s.Emit(EventKind.Money, $"A tidy job: {(c.Lots.TryGetValue(a.LotId, out var l) ? Telo.Sim.Town.PeopleRules.NameOf(l) : "they")} tipped you ${BonusPay}.", a.LotId);
    }

    /// <summary>Let down: they waited in for nothing, or watched you walk off half done (<see cref="Town.DayClock.CallOff"/>).</summary>
    public static void LetDown(GameState s, ContentDb c, string lotId)
    {
        if (s.Customers.FirstOrDefault(x => x.Live && x.LotId == lotId) is { } cust) cust.Satisfaction = Math.Max(0, cust.Satisfaction - MissedSatisfaction);
        TownRules.HouseholdOf(s, lotId).Goodwill = Math.Max(0, TownRules.HouseholdOf(s, lotId).Goodwill - 50);
    }

    /// <summary>A confirmed window covering this minute (or starting within half an hour) at this house today.</summary>
    public static Appointment? Booked(GameState s, string lotId) =>
        s.Appointments.FirstOrDefault(a => a.Status == AppointmentStatus.Confirmed && a.LotId == lotId && a.Day == s.Day
                                           && s.Minute >= a.Start - EarlyMinutes && s.Minute < a.End);

    public static IEnumerable<Appointment> Today(GameState s) =>
        s.Appointments.Where(a => a.Day == s.Day && a.Status == AppointmentStatus.Confirmed && a.Done is null
                                  && (a.Begun is not null || HouseWorkLeft(s, a.TicketKey))).OrderBy(a => a.Start);

    public static Appointment? For(GameState s, string ticketKey) => s.Appointments.FirstOrDefault(a => a.TicketKey == ticketKey);

    /// <summary>Is there still work to do at the house for this ticket? A connection whose socket is in only has the switchboard left, back home.</summary>
    public static bool HouseWorkLeft(GameState s, string ticketKey) =>
        !ticketKey.StartsWith("install:") || s.Customers.FirstOrDefault(x => $"install:{x.Id}" == ticketKey) is not { SocketFitted: true };

    /// <summary>Is being out at work the only reason they wouldn't be in then? Then they can be asked to be in.</summary>
    public static bool CouldBeIn(GameState s, ContentDb c, LotDef lot, int day, int minute)
    {
        int d = s.Day, mn = s.Minute;
        s.Day = day; s.Minute = minute;
        try { return lot.Kind is LotKind.House or LotKind.Farm && HomeRules.OutAtWork(s, c, lot) && !HomeRules.Asleep(s, c, lot); }
        finally { s.Day = d; s.Minute = mn; }
    }

    /// <summary>After a future day's sheet is laid out: ask for a window for every house job on it, and drop the ones taken off.</summary>
    public static void Sync(GameState s, ContentDb c, DayPlan plan, IReadOnlyDictionary<string, Ticket> tickets)
    {
        if (plan.Day <= s.Day || plan.Who != "player") return;
        var keep = new HashSet<string>();
        foreach (var slot in plan.Slots)
        {
            if (!tickets.TryGetValue(slot.TicketKey, out var t) || t.LotId is null || !c.Lots.TryGetValue(t.LotId, out var lot)
                || lot.Kind is not (LotKind.House or LotKind.Farm) || !HouseWorkLeft(s, slot.TicketKey)) continue;
            keep.Add(slot.TicketKey);
            int start = slot.Start / 30 * 30;   // on the half hour
            var a = For(s, slot.TicketKey);
            if (a is not null && a.Day == plan.Day && Math.Abs(a.Start - start) < 60) { slot.Booking = Label(a); continue; }
            s.Appointments.RemoveAll(x => x.TicketKey == slot.TicketKey);
            a = new Appointment { TicketKey = slot.TicketKey, LotId = t.LotId, Title = t.Title, Day = plan.Day, Start = start, End = start + Window, Status = AppointmentStatus.Asked };
            s.Appointments.Add(a);
            slot.Booking = Label(a);
        }
        s.Appointments.RemoveAll(a => a.Day == plan.Day && !keep.Contains(a.TicketKey));
    }

    public static string Label(Appointment a) => a.Status == AppointmentStatus.Confirmed
        ? $"booked {PlanRules.Clock(a.Start)}-{PlanRules.Clock(a.End)}" : "asked them to be in";

    /// <summary>
    /// Overnight, before the new day starts (call after the day has advanced): yesterday's windows nobody turned up for are
    /// remembered, and today's requests are answered.
    /// </summary>
    internal static void Overnight(GameState s, ContentDb c, DetRng rng)
    {
        var open = StaffRules.Tickets(s, c).Select(t => t.Key).ToHashSet();
        foreach (var a in s.Appointments.Where(a => a.Day < s.Day).ToList())
        {
            s.Appointments.Remove(a);
            if (a.Status != AppointmentStatus.Confirmed || a.Begun is not null || !open.Contains(a.TicketKey) || !HouseWorkLeft(s, a.TicketKey)) continue;   // came, done, or never agreed
            var who = c.Lots.TryGetValue(a.LotId, out var l) ? Telo.Sim.Town.PeopleRules.NameOf(l) : "A customer";
            LetDown(s, c, a.LotId);
            s.Emit(EventKind.Defect, $"{who} stayed in {PlanRules.Clock(a.Start)}-{PlanRules.Clock(a.End)} yesterday and nobody came.", a.LotId);
        }
        s.Appointments.RemoveAll(a => !open.Contains(a.TicketKey) || a.Done is not null);   // the job was done, or done another way
        foreach (var a in s.Appointments.Where(a => a.Status == AppointmentStatus.Asked && a.Day == s.Day))
        {
            var lot = c.Lots.GetValueOrDefault(a.LotId);
            if (lot is not null && CouldBeIn(s, c, lot, a.Day, a.Start) && !rng.ChancePermille(TimeOffPermille))
            {
                a.Start = EveningStart; a.End = EveningStart + Window;
                s.Emit(EventKind.Info, $"{Telo.Sim.Town.PeopleRules.NameOf(lot)} can't get the time off work. They'll be in {PlanRules.Clock(a.Start)}-{PlanRules.Clock(a.End)} instead.", a.LotId);
            }
            a.Status = AppointmentStatus.Confirmed;
        }
    }
}
