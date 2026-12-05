using Telo.Sim.Act;
using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Planet;
using Telo.Sim.Plan;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>
/// The job the clock is following (D63, saved v21). Set when a house install or a job on the rug starts; each step done moves
/// the clock to <see cref="Start"/> + <see cref="Done"/>/<see cref="Total"/> × <see cref="Planned"/>, so a slow hand costs nothing.
/// </summary>
public sealed class OnJob
{
    /// <summary>The ticket key: install:, order: or job: (see <see cref="Work.StaffRules.Tickets"/>).</summary>
    public required string Key { get; set; }
    public required string LotId { get; set; }
    public string Title { get; set; } = "";
    public int Day { get; set; }
    /// <summary>When the job began, in minutes since 06:00. Picked up again part done, it is where it would have begun.</summary>
    public int Start { get; set; }
    public int Planned { get; set; }
    public int Done { get; set; }
    public int Total { get; set; }
    public int End => Start + Planned;
}

/// <summary>
/// What the game sees around the player, for the clock (D63): how far they have gone from the job on the clock (0 within
/// <see cref="DayClock.JobRadiusM"/> of it, 1 at its settlement's edge), whether they have left its settlement, whether they are
/// at home (in the room, not at a desk thing), at the desk, Board terminal or switchboard, or holding E on something.
/// The default is somewhere in the world with nothing special going on.
/// </summary>
public readonly record struct DayContext(double Away = 0, bool Left = false, bool AtHome = false, bool AtDesk = false, bool Working = false);

/// <summary>
/// The day runs on the timesheet (D63): the clock follows jobs, not real seconds. On a job it moves with your progress; walk
/// away and it runs faster the further you go, and past the job's settlement the job is called off for today. Between planned
/// jobs it runs so a direct trip arrives on time; with nothing on it cruises; at home with nothing due it speeds up until
/// something needs you. Sleep and the ferry are still the only jumps. Pure: the game and the script player both ask it.
/// </summary>
public static class DayClock
{
    // game minutes per real second (Claude's numbers, D63: tune in the playtest). The cruise is today's eight-minute day
    // (960 waking minutes in 480 s): TIME1 measured 1 a second at 35 real hours to Act 6, most of it standing about
    public const double Cruise = 2, HomeSpeedUp = 4 * Cruise;
    /// <summary>Walked off a job: the clock runs at the cruise near it, rising to this at its settlement's edge (then it's called off).</summary>
    public const double AwayMax = 6;
    /// <summary>Between planned jobs: the rate the timesheet lays its travel at (<see cref="Places.MinutesPerSecond"/>), so going straight there is on time.</summary>
    public const double Travel = Places.MinutesPerSecond;
    /// <summary>Within this of the job you're still at it (the van at the kerb, the garden); beyond it the clock starts to run.</summary>
    public const double JobRadiusM = 40;
    /// <summary>The settlement's edge is this far past its flattened ground (<see cref="Site.RadiusM"/>).</summary>
    public const double EdgeMarginM = 20;
    /// <summary>The timesheet's allowance before each job, besides travel: gather the kit, wire the last one in at the switchboard.</summary>
    public const int GatherMinutes = 15;
    /// <summary>Real seconds a held step takes per game minute (an eight-minute day), and the shortest and longest hold.</summary>
    public const double HoldPerMinute = 0.5, HoldMin = 0.8, HoldMax = 6;
    /// <summary>Real seconds to find the next work point and get the crosshair on it, per step (the script player's meter).</summary>
    public const double AimSeconds = 1;

    /// <summary>How long holding E on a step of this many game minutes takes, in real seconds (tired hands are slower).</summary>
    public static double HoldSeconds(GameState s, double minutes, double perMinute = HoldPerMinute) =>
        Math.Clamp(minutes * perMinute, HoldMin, HoldMax) * SleepRules.WorkTimePermille(s) / 1000.0;

    /// <summary>
    /// Game minutes per real second, here and now. <paramref name="pace"/> is the player's day length (D65: 1 for the
    /// eight-minute day, ½ for sixteen): it slows everything the clock does by itself except the speed-up at home, since
    /// waiting at home for something to happen is nobody's idea of a longer day.
    /// </summary>
    public static double Rate(GameState s, ContentDb c, DayContext at, double pace = 1)
    {
        if (at.Working) return 0;   // holding E: the step's own minutes pass when it's done
        if (s.OnJob is { } job && job.Day == s.Day)
            return (Cruise + (AwayMax - Cruise) * Math.Clamp(at.Away, 0, 1)) * pace;
        if (SpeedingUp(s, at)) return HomeSpeedUp;
        return (Due(s) is not null ? Travel : Cruise) * pace;
    }

    /// <summary>
    /// At home with nothing to do before the next thing (D63): the clock races by itself (the wall clock and the sky show it,
    /// TIME2). Not on a job, not at the desk, Board terminal or switchboard, no message waiting, and not yet time to set off.
    /// </summary>
    public static bool SpeedingUp(GameState s, DayContext at)
    {
        // (it races on past bedtime too, towards falling asleep where you stand: stopping it at bedtime shifts the script
        // player's path past its act limits, so that waits for the playtest: IDEAS)
        if (at.Working || !at.AtHome || at.AtDesk || s.MessagesWaiting > 0 || Net.EveningBoard.Ringing(s)) return false;   // the bell holds it too (EV1)
        if (s.OnJob is { } job && job.Day == s.Day) return false;
        return Due(s) is not { } next || s.Minute < next.Leave;
    }

    /// <summary>The game minutes <paramref name="realSeconds"/> of living move the clock by (fractional: the caller keeps the remainder).</summary>
    public static double MinutesFor(GameState s, ContentDb c, double realSeconds, DayContext at, double pace = 1)
    {
        double m = Rate(s, c, at, pace) * Math.Max(0, realSeconds);
        // at the job the clock creeps, but never past the step in hand: being slow costs nothing
        if (s.OnJob is { } j && j.Day == s.Day && at.Away <= 0) m = Math.Min(m, Math.Max(0, Mark(j, j.Done + 1) - s.Minute));
        return m;
    }

    /// <summary>Where the clock should be when <paramref name="steps"/> of the job's steps are done.</summary>
    public static int Mark(OnJob j, int steps) => j.Start + (int)Math.Round((double)Math.Clamp(steps, 0, j.Total) * j.Planned / Math.Max(1, j.Total));

    /// <summary>The context at a point on the planet (a direction, as <see cref="Places.Dir"/> gives): how far from the job on the clock.</summary>
    public static DayContext Where(GameState s, ContentDb c, PlanetGen gen, V3 at, bool atHome = false, bool atDesk = false, bool working = false)
    {
        if (s.OnJob is not { } j || !c.Lots.TryGetValue(j.LotId, out var lot)) return new(0, false, atHome, atDesk, working);
        double d = gen.SurfaceDistance(at, Places.Dir(gen, c, j.LotId));
        if (gen.SiteById(lot.Site) is not { } site) return new(d > JobRadiusM ? 1 : 0, false, atHome, atDesk, working);
        double edge = site.RadiusM + EdgeMarginM, out_ = gen.SurfaceDistance(at, site.Dir);
        bool left = out_ > edge;
        // 0 at the job's own ground, rising to 1 at the edge whichever way you walk
        double past = Math.Max(0, d - JobRadiusM), toEdge = Math.Max(0, edge - out_);
        return new(left ? 1 : past <= 0 ? 0 : past / (past + toEdge), left, atHome, atDesk, working);
    }

    // ---- the job on the clock --------------------------------------------------------------------
    /// <summary>A job starts (or is picked up again with <paramref name="done"/> of its steps already done): the clock follows it from now.</summary>
    public static OnJob Begin(GameState s, string key, string lotId, string title, int planned, int done, int total)
    {
        total = Math.Max(1, total);
        var j = new OnJob { Key = key, LotId = lotId, Title = title, Day = s.Day, Planned = Math.Max(0, planned), Total = total, Done = Math.Clamp(done, 0, total) };
        j.Start = s.Minute - Mark(j, j.Done);   // Start is still 0 here: back by the minutes the steps already done stood for
        s.OnJob = j;
        // a booked window: work has started inside it, so they've had their visit
        if (AppointmentRules.For(s, key) is { Status: AppointmentStatus.Confirmed, Begun: null } a && a.Day == s.Day && s.Minute >= a.Start - AppointmentRules.EarlyMinutes && s.Minute < a.End)
            a.Begun = s.Minute;
        return j;
    }

    /// <summary>
    /// Called off for today (D63): you walked off past its settlement, went to bed, or started another job with this one half
    /// done. The customer is let down like a missed booking; the work done stays, and the ticket is back on the rail.
    /// Returns the job called off (null when none was on).
    /// </summary>
    public static OnJob? CallOff(GameState s, ContentDb c)
    {
        if (s.OnJob is not { } j) return null;
        s.OnJob = null;
        s.Appointments.RemoveAll(a => a.TicketKey == j.Key);
        AppointmentRules.LetDown(s, c, j.LotId);
        var who = c.Lots.TryGetValue(j.LotId, out var lot) ? Telo.Sim.Town.PeopleRules.NameOf(lot) : "The customer";
        s.Emit(EventKind.Defect, $"{who} gave up on today's visit: you left the job half done ({j.Title}). The work you did is still there.", j.LotId);
        return j;
    }

    /// <summary>Walked this far off a job (of the way to its settlement's edge, <see cref="DayContext.Away"/>), PIP warns you (TIME2).</summary>
    public const double WarnAway = 0.3;

    /// <summary>Should PIP warn that you're leaving the job half done? (The game says it once each time you walk off.)</summary>
    public static bool Leaving(GameState s, DayContext at) => s.OnJob is { } j && j.Day == s.Day && j.Done < j.Total && (at.Left || at.Away >= WarnAway);

    /// <summary>Is this ticket still open? (Cheap: no ticket list.)</summary>
    public static bool Open(GameState s, string key)
    {
        int i = key.IndexOf(':');
        string kind = i < 0 ? key : key[..i], id = i < 0 ? "" : key[(i + 1)..];
        return kind switch
        {
            "install" => s.Customers.Any(x => x.Id == id && x.Live && !x.SocketFitted),
            "order" => s.Orders.Any(o => o.Id == id),
            "job" => s.Jobs.Any(o => o.Id == id),
            "repair" => s.Faults.Any(f => f.Id == id),
            _ => false,
        };
    }

    /// <summary>
    /// The next planned job still to come today, and when to set off for it from home: the first open slot on today's timesheet
    /// or confirmed window not yet worked. Null when nothing is due.
    /// </summary>
    public static (int Start, int Leave)? Due(GameState s)
    {
        (int, int)? best = null;
        if (s.Plans.FirstOrDefault(p => p.Day == s.Day && p.Who == "player") is { } plan)
            foreach (var slot in plan.Slots)
                if (slot.Start >= s.Minute && Open(s, slot.TicketKey) && (best is null || slot.Start < best.Value.Item1))
                    best = (slot.Start, slot.Start - slot.TravelMinutes - GatherMinutes);
        foreach (var a in s.Appointments)
            if (a.Day == s.Day && a.Status == AppointmentStatus.Confirmed && a.Begun is null && a.End > s.Minute && Open(s, a.TicketKey)
                && (best is null || a.Start < best.Value.Item1))
                best = (a.Start, a.Start - GatherMinutes - (s.Plans.FirstOrDefault(p => p.Day == s.Day && p.Who == "player")?.Slots.FirstOrDefault(x => x.TicketKey == a.TicketKey)?.TravelMinutes ?? 0));
        return best;
    }
}
