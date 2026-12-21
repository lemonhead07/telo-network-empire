using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Net;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Work;

public enum TicketKind { Install, Order, Repair, OddJob }

/// <summary>A piece of work on a slip of paper. Derived from the state every time: a ticket exists while its job does.</summary>
public sealed record Ticket(string Key, TicketKind Kind, string Title, string? LotId, int WaitingDays, string? AssignedTo);

/// <summary>
/// People and paper. Every job is a ticket. A member of staff only works on tickets they have been handed:
/// in person, by you, each morning, until you lease a depot where they collect their own. Until then they are paid
/// by the job; with a depot, by the week. They work eight till five, Monday to Friday, on the kinds of job they do.
/// Their mistakes look fine today and surface weeks later.
/// </summary>
public static class StaffRules
{
    public const int MinutesPerJob = 240;
    public const long DepotDeposit = 150, DepotRentPerMonth = 60;

    public static List<Ticket> Tickets(GameState s, ContentDb c)
    {
        var list = new List<Ticket>();
        string? Who(string key) => s.Assigned.GetValueOrDefault(key);
        foreach (var f in s.Faults)
            if (s.Customers.FirstOrDefault(x => x.Id == f.CustomerId) is { } cust)
                list.Add(new Ticket($"repair:{f.Id}", TicketKind.Repair, $"Fault at {Town.PeopleRules.WhereAt(c, cust)}", cust.LotId, s.Day - f.OpenedDay, Who($"repair:{f.Id}")));
        foreach (var cust in s.Customers.Where(x => x.Live && !x.Installed))
            list.Add(new Ticket($"install:{cust.Id}", TicketKind.Install, $"Connect {Town.PeopleRules.Named(c, cust)}", cust.LotId, s.Day - cust.JoinedDay, Who($"install:{cust.Id}")));
        foreach (var o in s.Orders)
            if (s.Customers.FirstOrDefault(x => x.Id == o.CustomerId) is { } buyer && c.Products.TryGetValue(o.ProductId, out var p))
                list.Add(new Ticket($"order:{o.Id}", TicketKind.Order, $"{p.Name} for {Town.PeopleRules.Named(c, buyer)}", buyer.LotId, s.Day - o.PlacedDay, Who($"order:{o.Id}")));
        foreach (var j in s.Jobs)
            list.Add(new Ticket($"job:{j.Id}", TicketKind.OddJob, $"{j.Title} (${j.Pay})", j.LotId, 0, Who($"job:{j.Id}")));
        return list;
    }

    public static StaffMember? Member(GameState s, string id) => s.StaffMembers.FirstOrDefault(m => m.Id == id);
    public static int Queue(GameState s, ContentDb c, StaffMember m) => Tickets(s, c).Count(t => t.AssignedTo == m.Id);

    /// <summary>Can this person be handed this ticket? Only the kinds of work they do, and only a day's worth at a time.</summary>
    public static bool CanTake(GameState s, ContentDb c, StaffMember m, Ticket t) =>
        t.AssignedTo is null && m.Does.Contains(t.Kind) && Queue(s, c, m) < Math.Min(m.JobsPerDay, BookingRules.MaxCap) && Waits(s, c, t) is null;

    /// <summary>
    /// Why nobody can do this ticket yet, whoever holds it: a connection with no room on the full frame, or on a cable nobody has
    /// landed. It stays on the rail until that changes (DP1 found staff holding two such tickets for ever, with work they could do waiting).
    /// </summary>
    public static string? Waits(GameState s, ContentDb c, Ticket t)
    {
        if (t.Kind != TicketKind.Install || s.Customers.FirstOrDefault(x => $"install:{x.Id}" == t.Key) is not { } cust) return null;
        if (!cust.SocketFitted && CapacityRules.PillarBlocked(s, c, cust) is { } full) return full;
        if (!cust.SocketFitted) return null;
        if (SwitchRules.Pos(s, cust.Id) is null && SwitchRules.Full(s) && !SwitchRules.OffBoard(c, cust)) return "the switchboard is full";
        if (!SwitchRules.CableLanded(s, c, cust)) return $"the {SwitchRules.PairOf(s, c, cust)?.Cable.Name} cable isn't landed on the frame yet";
        return null;
    }

    public static bool Assign(GameState s, ContentDb c, string ticketKey, string staffId)
    {
        if (Member(s, staffId) is not { } m || Tickets(s, c).FirstOrDefault(t => t.Key == ticketKey) is not { } t || !CanTake(s, c, m, t)) return false;
        s.Assigned[ticketKey] = staffId;
        return true;
    }

    /// <summary>Called as the clock moves: each person finishes a job at the end of every four hours of their working day.</summary>
    public static void Clocked(GameState s, ContentDb c, DetRng rng)
    {
        if (!Clock.IsWorkingDay(s.Day)) return;
        int due = (int)Math.Floor((Clock.Hour(s) - Clock.WorkStartsHour) * 60 / MinutesPerJob);
        foreach (var m in s.StaffMembers)
            while (m.JobsToday < Math.Min(m.JobsPerDay, due) && Work(s, c, rng, m)) { }
    }

    /// <summary>The day is over: anything handed out and not yet done gets done (so sleeping early never loses work), then a new day's sheet.</summary>
    public static void EndOfDay(GameState s, ContentDb c, DetRng rng, int dayEnded)
    {
        foreach (var key in s.Assigned.Keys.Except(Tickets(s, c).Select(t => t.Key)).ToList()) s.Assigned.Remove(key);
        foreach (var m in s.StaffMembers)
        {
            if (Clock.IsWorkingDay(dayEnded))
            {
                while (m.JobsToday < m.JobsPerDay && Work(s, c, rng, m)) { }
                // SB5: with a depot (or Act 2+), idle staff can advance a pending cable landing step or wet-pair change!
                if (m.JobsToday < m.JobsPerDay && (s.HasDepot || s.ActIndex >= 2) && m.Does.Contains(TicketKind.Install))
                    FrameChore(s, c, rng, m);
            }
            m.JobsToday = 0;
        }
        // with a depot, people collect their own tickets in the morning: oldest first
        if (s.HasDepot && Clock.IsWorkingDay(s.Day))
            foreach (var m in s.StaffMembers)
                foreach (var t in Tickets(s, c).OrderByDescending(t => t.WaitingDays).ToList())
                    if (CanTake(s, c, m, t)) s.Assigned[t.Key] = m.Id;
        if (Clock.Weekday(s.Day) == DayOfWeek.Friday) PayDay(s, c);
    }

    /// <summary>Do the first ticket in this person's hand that can be done. Returns false if there is nothing they can do right now.</summary>
    private static bool Work(GameState s, ContentDb c, DetRng rng, StaffMember m)
    {
        foreach (var t in Tickets(s, c).Where(x => x.AssignedTo == m.Id).ToList())
            if (Work(s, c, rng, m, t)) return true;
        return false;
    }

    /// <summary>SB5: Idle technicians can land one pending cable step, test pairs, or move a waiting line off a known wet pair.</summary>
    private static bool FrameChore(GameState s, ContentDb c, DetRng rng, StaffMember m)
    {
        // 1. Move a waiting subscriber off a known wet pair to a clean spare pair
        foreach (var pos in SwitchRules.Pending(s))
        {
            var cust = SwitchRules.Who(s, pos);
            if (cust is null || SwitchRules.PairOf(s, c, cust) is not { } at) continue;
            if (!SwitchRules.KnownWet(s, at.Cable, at.Pair)) continue;
            if (SwitchRules.PairChange(s, c, cust.Id))
            {
                m.JobsToday++; m.JobsThisWeek++;
                s.Emit(EventKind.Work, $"{m.Name} moved {cust.Name} off wet pair {at.Cable.Code} {at.Pair} onto a clean spare.", cust.Id);
                return true;
            }
        }
        // 2. Advance a coiled/mounted/dressed cable one landing step
        var unlanded = SwitchRules.ToLand(s, c).FirstOrDefault();
        if (unlanded is not null && SwitchRules.LandStep(s, c, unlanded.Id))
        {
            m.JobsToday++; m.JobsThisWeek++;
            var stage = SwitchRules.Stage(s, unlanded);
            s.Emit(EventKind.Work, $"{m.Name} worked the {unlanded.Name} cable tail on the frame (now {stage}).", unlanded.Id);
            return true;
        }
        // 3. Test pairs on a newly punched cable (accurate staff only; own derived dice so main sim RNG stays untouched)
        var untested = c.Cables.FirstOrDefault(k => SwitchRules.Stage(s, k) == LandStage.Punched);
        var choreRng = new DetRng(DetRng.Derive(s.Seed, $"sb5-chore:{m.Id}:{s.Day}"));
        if (untested is not null && choreRng.ChancePermille(m.AccuracyPermille) && SwitchRules.TestPairs(s, c, untested.Id))
        {
            m.JobsToday++; m.JobsThisWeek++;
            s.Emit(EventKind.Work, $"{m.Name} tested every pair on the {untested.Name} cable.", untested.Id);
            return true;
        }
        return false;
    }

    private static bool Work(GameState s, ContentDb c, DetRng rng, StaffMember m, Ticket t)
    {
        if (t.Kind == TicketKind.Repair) return Repair(s, c, rng, m, t);
        if (t.Kind != TicketKind.Install || s.Customers.FirstOrDefault(x => $"install:{x.Id}" == t.Key) is not { } cust) { s.Assigned.Remove(t.Key); return false; }
        if (!cust.SocketFitted)
        {
            if (CapacityRules.PillarBlocked(s, c, cust) is { } blocked)
            {
                if (s.Day % 7 == 0 && m.JobsToday == 0) s.Emit(EventKind.Defect, $"{m.Name} cannot connect {Town.PeopleRules.Named(c, cust)}: {blocked}.");
                s.Assigned.Remove(t.Key);
                return false;
            }
            if (s.Modems <= 0)
            {
                if (s.Day % 7 == 0 && m.JobsToday == 0) s.Emit(EventKind.Defect, $"{m.Name} has a ticket and no modem to fit. Sol's Electronics sells them.");
                return false;
            }
            CapacityRules.RecordAssignment(s, c, cust);
            s.Modems--; cust.SocketFitted = true;
            s.Installs.Remove(cust.Id);
        }
        // no room on the frame (across the water is wired at the cable end, EA3b), or a cable nobody's landed (SB2; staff land
        // cables in SB5): it goes back on the rail, and they get on with the next one in their hand
        if (Waits(s, c, t) is { } why)
        {
            if (s.Day % 7 == 0 && m.JobsToday == 0) s.Emit(EventKind.Defect, $"{m.Name} cannot connect {Town.PeopleRules.Named(c, cust)}: {why}.");
            s.Assigned.Remove(t.Key);
            return false;
        }
        bool sloppy = !rng.ChancePermille(CrewMoraleRules.EffectiveAccuracyPermille(s, m));
        SwitchRules.AutoWire(s, c, cust, sloppy);
        s.Assigned.Remove(t.Key);
        m.JobsToday++; m.JobsThisWeek++; s.TechInstalls++;
        CrewMoraleRules.RecordJobDone(s, m.Id);
        if (CrewMoraleRules.HasTreatThisWeek(s))
            cust.Satisfaction = Math.Min(100, cust.Satisfaction + 3);
        if (sloppy)
            s.Defects.Add(new LatentDefect { Id = s.NewId("defect"), SurfaceDay = s.Day + rng.Range(7, 41), Source = "technician", CustomerId = cust.Id, Text = $"an install {m.Name.Split(' ')[0]} swore was tested" });
        JobSheets.SignStaff(s, c, cust, m);   // IN3: their sheet goes on the spike too
        if (s.TechInstalls == 1) s.Emit(EventKind.Milestone, $"{m.Name} connected {Town.PeopleRules.Named(c, cust)} while you were doing something else. Nobody needed you. It is a strange feeling.", cust.Id);
        return true;
    }

    /// <summary>
    /// A house fault mended by the lineman (DP5): the line is good again today, and one time in seven (their accuracy) it only
    /// looks it, and comes back in a few weeks.
    /// </summary>
    private static bool Repair(GameState s, ContentDb c, DetRng rng, StaffMember m, Ticket t)
    {
        var fault = s.Faults.FirstOrDefault(f => $"repair:{f.Id}" == t.Key);
        s.Assigned.Remove(t.Key);
        if (fault is null) return false;
        Net.LineReadings.Mended(s, c, fault.Id);
        s.Faults.Remove(fault);
        s.FaultsFixed++;
        m.JobsToday++; m.JobsThisWeek++;
        var cust = s.Customers.FirstOrDefault(x => x.Id == fault.CustomerId);
        if (cust is not null) cust.Satisfaction = Math.Min(100, cust.Satisfaction + (CrewMoraleRules.HasTreatThisWeek(s) ? 13 : 10));
        CrewMoraleRules.RecordJobDone(s, m.Id);
        if (!rng.ChancePermille(CrewMoraleRules.EffectiveAccuracyPermille(s, m)) && cust is not null)
            s.Defects.Add(new LatentDefect { Id = s.NewId("defect"), SurfaceDay = s.Day + rng.Range(7, 41), Source = "lineman", CustomerId = cust.Id, Text = $"the fault {m.Name.Split(' ')[0]} said was mended" });
        return true;
    }

    /// <summary>What this person is owed this Friday: by the job until there is a depot, by the week after.</summary>
    public static long Owed(GameState s, StaffMember m) => m.Does.Count == 0 || s.HasDepot ? m.WeeklyWage : m.PieceRate * m.JobsThisWeek;
    public static long OwedThisWeek(GameState s) => s.StaffMembers.Sum(m => Owed(s, m));

    private static void PayDay(GameState s, ContentDb c)
    {
        if (s.StaffMembers.Count == 0) return;
        long total = OwedThisWeek(s);
        string lines = string.Join(", ", s.StaffMembers.Select(m => $"{m.Name.Split(' ')[0]} ${Owed(s, m)}" + (m.Does.Count > 0 && !s.HasDepot ? $" ({m.JobsThisWeek} job{(m.JobsThisWeek == 1 ? "" : "s")})" : "")));
        s.Cash -= total;
        foreach (var m in s.StaffMembers) m.JobsThisWeek = 0;
        s.Emit(EventKind.Money, $"Pay day: {lines}. Cash ${s.Cash}.");
    }

    public static bool CanLeaseDepot(GameState s) => !s.HasDepot && s.StaffMembers.Any(m => m.Does.Count > 0) && s.Cash >= DepotDeposit;

    /// <summary>1 Main Street. Staff turn up there, take their own tickets and are paid by the week.</summary>
    public static bool LeaseDepot(GameState s)
    {
        if (!CanLeaseDepot(s)) return false;
        s.Cash -= DepotDeposit; s.HasDepot = true;
        s.Emit(EventKind.Milestone, $"You sign the lease on 1 Main Street: ${DepotDeposit} down, ${DepotRentPerMonth} a month. Your staff collect their tickets there from tomorrow, and are paid by the week.");
        return true;
    }

    /// <summary>The week ahead as it would be written on a wall calendar.</summary>
    public static List<(int Day, string Note)> WeekAhead(GameState s, ContentDb c, int days = 8)
    {
        var list = new List<(int, string)>();
        for (int d = s.Day; d < s.Day + days; d++)
        {
            var notes = new List<string>();
            if (Clock.Weekday(d) == DayOfWeek.Friday && s.StaffMembers.Count > 0)
                notes.Add(d == s.Day ? "PAY DAY (paid this morning)" : $"PAY DAY: ${(d - s.Day < 7 ? OwedThisWeek(s) : 0)} so far");
            if (new GameDate(d).IsFirstOfMonth) notes.Add($"bills in, rent ${Simulation.RentPerMonth + (s.HasDepot ? DepotRentPerMonth : 0)} out");
            if (Clock.Weekday(d) == DayOfWeek.Sunday) notes.Add("Sol's shut");
            if (Clock.IsWeekend(d) && s.StaffMembers.Count > 0) notes.Add("staff off");
            list.Add((d, string.Join("; ", notes)));
        }
        return list;
    }
}
