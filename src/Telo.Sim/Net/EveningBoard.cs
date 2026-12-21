using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Sim.Net;

/// <summary>Who minds the Board of an evening (EV1, work kind <c>answer</c>).</summary>
public enum Minder
{
    /// <summary>You, at the switchboard with the cords.</summary>
    You,
    /// <summary>Grace Okafor, at the work stage's accuracy: now and then a cord stays in after a call.</summary>
    Grace,
    /// <summary>Nobody by hand: the first hour, or the hunt group. The evening is worked out overnight (<see cref="BoardRules.Evening"/>).</summary>
    Auto,
}

/// <summary>What a subscriber's port lamp on the switchboard shows tonight.</summary>
public enum Lamp { Off, Ringing, Through, HungUp }

/// <summary>What happened when a cord went into a port.</summary>
public enum PlugResult { Through, Quiet, CordIn, NoLine }

/// <summary>One caller tonight: when they ring, how long they talk, and how it went.</summary>
public sealed class EveningCall
{
    public required string CustomerId { get; set; }
    /// <summary>Minute of the day (since 06:00) of the first ring.</summary>
    public int RangAt { get; set; }
    /// <summary>Minutes on the line once through.</summary>
    public int Length { get; set; }
    /// <summary>Ringing since this minute (-1: not ringing now).</summary>
    public int RingingSince { get; set; } = -1;
    public bool Redialled { get; set; }
    /// <summary>The minute of the second try, once the first rang out.</summary>
    public int Redial { get; set; } = -1;
    /// <summary>The line whose cord went into their port (-1: none yet).</summary>
    public int Line { get; set; } = -1;
    public int ThroughAt { get; set; } = -1;
    public int HungUpAt { get; set; } = -1;
    /// <summary>A line was free while this ring sounded (so nobody answering, not the engaged tone, is what lost it).</summary>
    public bool LineFree { get; set; }
    /// <summary>Grace has looked along the cords for a dead one during this ring (once a ring).</summary>
    public bool Looked { get; set; }
    /// <summary>At least one of their rings went unanswered with a line free.</summary>
    public bool Missed { get; set; }
    public bool GaveUp { get; set; }
    public bool CutOff { get; set; }
}

/// <summary>Tonight at the Board as it is lived (saved, v22), and the cords, which stay where they were left.</summary>
public sealed class EveningState
{
    /// <summary>The day tonight's calls are for (-1: none yet).</summary>
    public int Day { get; set; } = -1;
    /// <summary>The last minute worked through.</summary>
    public int Upto { get; set; }
    public Minder Minder { get; set; } = Minder.Auto;
    /// <summary>You went to bed at this minute: by hand, calls after it don't count against you (the overnight rules play them).</summary>
    public int BedAt { get; set; } = -1;
    public List<EveningCall> Calls { get; set; } = new();
    /// <summary>Line (0 is the first line in) → the customer whose port its cord is in. A cord stays in until pulled, overnight too.</summary>
    public Dictionary<int, string> Cords { get; set; } = new();
    public int Rings { get; set; }
    /// <summary>Rings that ran out with every line's cord in: the engaged tone.</summary>
    public int EngagedRings { get; set; }
    public int Through { get; set; }
}

/// <summary>
/// The evening at the board (EV1, D66): from six to eleven a subscriber ringing the Board lights their port's lamp; you take a
/// free line's cord and plug it into their port and they're through; when they hang up the lamp flickers and you pull the cord.
/// Nobody answers and they ring ten minutes, try once more half an hour after they first rang, then give up (−2 satisfaction,
/// never progress). A cord left in a port keeps its line busy until someone pulls it. By hand from the end of the first hour;
/// then Grace Okafor minds it (at her stage's accuracy: a miss is a cord left in after the call, which she mostly spots the next
/// time a lamp lights with no cord free); then the hunt group answers
/// by itself and the evening is worked out overnight again. Pure and seeded: the callers are <see cref="BoardRules.Arrivals"/>.
/// </summary>
public static class EveningBoard
{
    public const string WorkId = "answer";
    /// <summary>18:00 and 23:00 as minutes of the sim's day (it starts at 06:00).</summary>
    public const int Start = (BoardRules.FirstHour - Clock.DayStartsAtHour) * 60, End = Start + BoardRules.Slots * 30;
    public const int RingMinutes = 10, RedialAfter = 30;
    /// <summary>Game minutes a plug or a pull takes at the board (the bot's meter).</summary>
    public const int PlugMinutes = 1;

    public static Minder Who(GameState s, ContentDb c)
    {
        if (!c.Work.ContainsKey(WorkId) || !Onboarding.Reached(s, c, OnboardingStep.Free)) return Minder.Auto;
        return WorkRules.Current(s, c, WorkId).Mode switch { WorkMode.Manual => Minder.You, WorkMode.Delegated => Minder.Grace, _ => Minder.Auto };
    }

    /// <summary>Tonight's record, once the evening has begun (null by day, and when nobody minds the board by hand).</summary>
    public static EveningState? Tonight(GameState s) => s.Evening is { } e && e.Day == s.Day && e.Minder != Minder.Auto ? e : null;

    public static int Lines(GameState s) => BoardRules.Home(s).LinesIn;
    public static bool CordIn(GameState s, int line) => s.Evening.Cords.ContainsKey(line);
    public static int FreeLine(GameState s) => Enumerable.Range(0, Lines(s)).FirstOrDefault(l => !CordIn(s, l), -1);

    /// <summary>The line whose cord is in this subscriber's port (-1: none).</summary>
    public static int LineIn(GameState s, string customerId) =>
        s.Evening.Cords.Where(kv => kv.Value == customerId).Select(kv => kv.Key).DefaultIfEmpty(-1).Min();

    /// <summary>The call on this line now (through, not hung up), if any.</summary>
    public static EveningCall? OnLine(GameState s, int line) =>
        Tonight(s)?.Calls.FirstOrDefault(x => x.Line == line && x.ThroughAt >= 0 && x.HungUpAt < 0);

    /// <summary>Somebody is ringing the Board now and it's yours to answer.</summary>
    public static bool Ringing(GameState s) => Tonight(s) is { Minder: Minder.You, BedAt: < 0 } e && e.Calls.Any(x => x.RingingSince >= 0);

    /// <summary>A caller is ringing and there is something you can do: a free cord, or one in a port with nobody on it to pull.</summary>
    public static bool CanPutThrough(GameState s) => Ringing(s) && (FreeLine(s) >= 0 || s.Evening.Cords.Keys.Any(l => OnLine(s, l) is null));

    /// <summary>
    /// An evening that's yours to answer and not over: from half past five (the evening about to begin) while anyone is ringing
    /// or still to ring tonight. The bot minds the board through it (<c>evening:mind</c>) rather than going to bed early.
    /// </summary>
    public static bool CallsToCome(GameState s, ContentDb c)
    {
        if (Who(s, c) != Minder.You || s.Minute < Start - 30 || s.Minute >= End) return false;
        if (Tonight(s) is not { } e) return s.Evening.Day != s.Day;   // not begun yet
        return e.BedAt < 0 && e.Calls.Any(x => !x.GaveUp && x.ThroughAt < 0 && (x.RingingSince >= 0 || x.RangAt > s.Minute || x.Redialled && x.Redial > s.Minute));
    }

    public static IEnumerable<EveningCall> RingingNow(GameState s) => Tonight(s)?.Calls.Where(x => x.RingingSince >= 0) ?? Enumerable.Empty<EveningCall>();

    public static Lamp LampOf(GameState s, string customerId)
    {
        if (Tonight(s) is not { } e || e.Calls.FirstOrDefault(x => x.CustomerId == customerId) is not { } call) return Lamp.Off;
        if (call.RingingSince >= 0) return Lamp.Ringing;
        if (call.ThroughAt >= 0 && call.HungUpAt < 0) return Lamp.Through;
        if (call.HungUpAt >= 0 && call.Line >= 0 && e.Cords.TryGetValue(call.Line, out var who) && who == customerId) return Lamp.HungUp;
        return Lamp.Off;
    }

    // ---- the clock moves: tonight is lived minute by minute ----------------------------------------
    /// <summary>
    /// The clock has moved from <paramref name="from"/> to <see cref="GameState.Minute"/> (the same day): ring, ring out,
    /// redial, hang up, and Grace's hands. Called from <see cref="Simulation.AdvanceMinutes"/>, so a wait, a held job or a
    /// trip lives the evening too.
    /// </summary>
    public static void Advance(GameState s, ContentDb c, int from)
    {
        var e = s.Evening;
        if (e.Day != s.Day)
        {
            if (s.Minute < Start) return;
            var first = Who(s, c);
            if (first == Minder.Auto) return;
            // begun mid-evening (the first hour just ended, an old save loaded): the calls already past don't count
            Begin(s, c, s.Day, first, Math.Max(Start, from + 1));
        }
        else if (e.Minder != Minder.Auto) e.Minder = Who(s, c);   // Grace hired tonight takes over now; the hunt group, the same
        if (e.Minder == Minder.Auto || e.Minder == Minder.You && e.BedAt >= 0) return;
        Run(s, c, e, Math.Min(s.Minute, SleepRules.Collapse));
    }

    /// <summary>Gone to bed: by hand, the rest of tonight is the overnight rules' (going to bed must never cost anything).</summary>
    public static void Bed(GameState s)
    {
        if (Tonight(s) is { Minder: Minder.You, BedAt: < 0 } e) e.BedAt = Math.Max(Start, e.Upto + 1);
    }

    private static void Begin(GameState s, ContentDb c, int day, Minder who, int from)
    {
        var e = s.Evening;
        e.Day = day; e.Minder = who; e.BedAt = -1; e.Upto = from - 1;
        e.Calls.Clear(); e.Rings = e.EngagedRings = e.Through = 0;
        foreach (var (id, slot, len) in BoardRules.Arrivals(s, day, BoardRules.Home(s), c))
        {
            var r = new DetRng(DetRng.Derive(s.Seed, $"ring:{day}:{id}"));
            int at = Start + slot * 30 + r.Range(0, 25);
            if (at < from) continue;
            e.Calls.Add(new EveningCall { CustomerId = id, RangAt = at, Length = Math.Max(10, len * 30 - r.Range(0, 10)) });
        }
        e.Calls.Sort((a, b) => a.RangAt != b.RangAt ? a.RangAt.CompareTo(b.RangAt) : string.CompareOrdinal(a.CustomerId, b.CustomerId));
        // Grace starts the evening by pulling the cords she finds in (most of them: a forgotten one stays forgotten)
        if (who == Minder.Grace)
            foreach (var line in e.Cords.Keys.OrderBy(l => l).ToList())
                if (Chance(s, c, $"tidy:{day}:{line}")) e.Cords.Remove(line);
    }

    private static bool Chance(GameState s, ContentDb c, string key) =>
        new DetRng(DetRng.Derive(s.Seed, key)).ChancePermille(WorkRules.Current(s, c, WorkId).AccuracyPermille);

    private static void Run(GameState s, ContentDb c, EveningState e, int to)
    {
        for (int m = e.Upto + 1; m <= to; m++)
        {
            foreach (var call in e.Calls)
            {
                // a call ends: the lamp flickers and the cord stays in until it's pulled (Grace pulls it, mostly)
                if (call.ThroughAt >= 0 && call.HungUpAt < 0 && m >= call.ThroughAt + call.Length)
                {
                    call.HungUpAt = m;
                    if (e.Minder == Minder.Grace && Chance(s, c, $"grace:{e.Day}:{call.CustomerId}")) e.Cords.Remove(call.Line);
                }
                if (call.ThroughAt < 0 && !call.GaveUp && call.RingingSince < 0 && (m == call.RangAt || call.Redialled && m == call.Redial))
                {
                    call.RingingSince = m; call.LineFree = call.Looked = false; e.Rings++;
                }
                if (call.RingingSince < 0) continue;
                if (m - call.RingingSince >= RingMinutes)
                {
                    // rang out: once more half an hour after they first tried (if that's still the evening), then they give up
                    call.RingingSince = -1;
                    if (call.LineFree) call.Missed = true; else e.EngagedRings++;
                    if (!call.Redialled && call.RangAt + RedialAfter < End) { call.Redialled = true; call.Redial = call.RangAt + RedialAfter; }
                    else call.GaveUp = true;
                    continue;
                }
                int free = FreeLine(s);
                if (free >= 0) call.LineFree = true;
                // a lamp lit and no cord free: Grace looks along the cords for one left in after a call (mostly she spots it)
                if (e.Minder == Minder.Grace && free < 0 && !call.Looked)
                {
                    call.Looked = true;
                    if (e.Cords.Keys.Where(l => l < Lines(s) && OnLine(s, l) is null).OrderBy(l => l).FirstOrDefault(-1) is var dead and >= 0
                        && Chance(s, c, $"look:{e.Day}:{call.CustomerId}:{(call.Redialled ? 2 : 1)}"))
                    {
                        e.Cords.Remove(dead);
                        free = dead;
                    }
                }
                if (e.Minder == Minder.Grace && free >= 0 && LineIn(s, call.CustomerId) < 0) Connect(e, call, free, m);
            }
            e.Upto = m;
        }
    }

    private static void Connect(EveningState e, EveningCall call, int line, int m)
    {
        e.Cords[line] = call.CustomerId;
        call.Line = line; call.ThroughAt = m; call.RingingSince = -1;
        e.Through++;
    }

    // ---- your hands: a cord in, a cord out --------------------------------------------------------
    /// <summary>
    /// Plug line <paramref name="line"/>'s cord into <paramref name="customerId"/>'s port. If they're ringing they're through;
    /// if not, the cord sits in a quiet port and keeps its line busy until it's pulled.
    /// </summary>
    public static PlugResult Answer(GameState s, int line, string customerId)
    {
        if (line < 0 || line >= Lines(s)) return PlugResult.NoLine;
        if (CordIn(s, line) || LineIn(s, customerId) >= 0) return PlugResult.CordIn;   // one cord to a port
        if (Tonight(s) is { } e && e.Calls.FirstOrDefault(x => x.CustomerId == customerId && x.RingingSince >= 0) is { } call)
        {
            Connect(e, call, line, s.Minute);
            return PlugResult.Through;
        }
        s.Evening.Cords[line] = customerId;
        return PlugResult.Quiet;
    }

    /// <summary>Pull line <paramref name="line"/>'s cord. Pulled mid-call, the caller is cut off. Returns whose port it was in.</summary>
    public static string? Pull(GameState s, int line)
    {
        var call = OnLine(s, line);
        if (!s.Evening.Cords.Remove(line, out var id)) return null;
        if (call is not null) { call.HungUpAt = s.Minute; call.CutOff = true; }
        return id;
    }

    /// <summary>
    /// The bot's way through a ringing board (the script player, <c>evening:answer</c>): pull every cord with nobody on it,
    /// then a free cord into each ringing port. Returns the callers put through.
    /// </summary>
    public static int PutThrough(GameState s)
    {
        foreach (var line in s.Evening.Cords.Keys.Where(l => OnLine(s, l) is null).ToList()) Pull(s, line);
        int n = 0;
        foreach (var call in RingingNow(s).ToList())
            if (FreeLine(s) is var free && free >= 0 && Answer(s, free, call.CustomerId) == PlugResult.Through) n++;
        return n;
    }

    // ---- the night: how the evening went -----------------------------------------------------------
    /// <summary>
    /// How evening <paramref name="day"/> went, as it was lived at the board; null when nobody minded it by hand (asleep with
    /// the board yours, or the hunt group), which the overnight rules work out. Grace minds a slept-through evening all the same.
    /// </summary>
    public static EveningReport? Report(GameState s, ContentDb c, int day)
    {
        var e = s.Evening;
        if (e.Day != day && Who(s, c) == Minder.Grace) Begin(s, c, day, Minder.Grace, Start);
        if (e.Day != day || e.Minder == Minder.Auto) return null;
        if (e.Minder == Minder.Grace) Run(s, c, e, SleepRules.Collapse);   // she minds it to the end, whenever you went to bed
        if (e.Minder == Minder.You && e.BedAt < 0) e.BedAt = Math.Max(Start, e.Upto + 1);
        var ex = BoardRules.Home(s);
        var r = new EveningReport { Day = day, LinesIn = ex.LinesIn, InUse = new int[BoardRules.Slots], Through = e.Through, Engaged = e.EngagedRings };
        var late = new HashSet<string>();
        foreach (var call in e.Calls)
        {
            if (e.Minder == Minder.You && call.RangAt >= e.BedAt) { late.Add(call.CustomerId); continue; }
            r.Attempts += call.Redialled && (e.Minder != Minder.You || call.Redial < e.BedAt) ? 2 : 1;
            if (call.GaveUp) (call.Missed ? r.Missed : r.GaveUp).Add(call.CustomerId);
            if (call.CutOff) r.CutOff.Add(call.CustomerId);
            if (call.ThroughAt < 0) continue;
            for (int t = 0; t < BoardRules.Slots; t++)
            {
                int from = Start + t * 30;
                if (call.ThroughAt < from + 30 && (call.HungUpAt < 0 || call.HungUpAt > from)) r.InUse[t]++;
            }
        }
        // after bedtime the overnight rules play the rest of the night: only the engaged tone counts, never an unanswered ring
        if (late.Count > 0)
        {
            var night = BoardRules.Evening(s, day, ex, c);
            foreach (var id in night.GaveUp.Where(late.Contains)) { r.GaveUp.Add(id); r.Engaged += 2; }
            r.Attempts += late.Count;
        }
        for (int t = 0; t < BoardRules.Slots; t++)
            if (r.InUse[t] > r.Peak) { r.Peak = r.InUse[t]; r.BusiestSlot = t; }
        return r;
    }

    // ---- words for PIP's phone -----------------------------------------------------------------------
    /// <summary>
    /// The morning text's line for a cord left in overnight (from EV1's IDEAS line): it keeps its line busy tonight until
    /// someone pulls it, and until now only the board itself showed it. Null when every cord is out or nobody minds by hand.
    /// </summary>
    public static string? Forgotten(GameState s, ContentDb c)
    {
        if (Who(s, c) == Minder.Auto || s.Evening.Cords.Count == 0) return null;
        var (line, id) = s.Evening.Cords.OrderBy(kv => kv.Key).First();
        string who = Who(s, c) == Minder.Grace ? "Grace left" : "You left";
        return s.Evening.Cords.Count == 1
            ? $"{who} line {line + 1}'s cord in {Whose(s, id)} port last night: that line's busy till it's pulled."
            : $"{who} {s.Evening.Cords.Count} cords in last night: those lines are busy till they're pulled.";
    }

    public static string RingingText(GameState s, string customerId) => $"Ringing the Board: {Name(s, customerId)}.";
    public static string GaveUpText(GameState s, EveningCall call) =>
        call.Missed ? $"{Name(s, call.CustomerId)} gave up on the Board. Nobody answered." : $"{Name(s, call.CustomerId)} gave up on the Board: every line was busy.";

    /// <summary>RICH3 ("Number Please"): a warm, wry one-line snippet when putting an evening caller through on a cord.</summary>
    public static string CallSnippet(GameState s, ContentDb c, string customerId)
    {
        var cust = s.Customers.FirstOrDefault(x => x.Id == customerId);
        string caller = cust?.Name ?? "Someone";
        string other = "the village shop";
        if (cust?.LotId is { } lotId)
        {
            var friendId = Town.Ties.Of(s, c, lotId).FirstOrDefault();
            if (friendId is not null && c.Lots.TryGetValue(friendId, out var fLot) && !string.IsNullOrWhiteSpace(fLot.Resident))
                other = fLot.Resident;
        }
        var rng = new DetRng(DetRng.Derive(s.Seed, $"gossip:{s.Day}:{customerId}"));
        string[] topics =
        {
            "comparing sponge tins before Saturday market",
            "asking if the Route 42 bus ran early today",
            "debating whether the ridge gale's coming tonight",
            "trading jumper-wire gossip about the new teal van",
            "checking if Barnaby pinched a pie off the Drover's Arms step",
            "wondering who left the speaking clock three seconds fast",
        };
        return $"\"Number, please\" — {caller} through to {other} ({topics[rng.Range(0, topics.Length)]}).";
    }

    private static string Name(GameState s, string id) => s.Customers.FirstOrDefault(x => x.Id == id)?.Name ?? "Someone";
    private static string Whose(GameState s, string id) => s.Customers.FirstOrDefault(x => x.Id == id) is { } c ? Town.PeopleRules.Whose(null, c) : "someone's";
}
