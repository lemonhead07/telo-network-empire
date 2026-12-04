using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Town;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Sim.Act;

/// <summary>What an action's real seconds served (DP2). Travel, fetching kit and waiting on a step count toward the job they lead to.</summary>
public enum Purpose { Projects, Installs, Orders, Repairs, OddJobs, Machine, Board, Desk, Home, Other }

/// <summary>
/// The interest meter (DP2, `DEPTH.md` R1, R8, §5): fed every action the script player (or the autoplay) takes, with the line it
/// was following and the real seconds it cost, it says per act where the hours went, how many days were quiet, how many real
/// choices a day had, and the longest stretch with nothing new in it. A developer's tool: it decides nothing and fails nothing.
/// Pure: the caller passes the act and day, and (only when a job starts) how many sensible things there were to do.
/// </summary>
public sealed class Interest
{
    /// <summary>One act's tally.</summary>
    public sealed class ActTally
    {
        public int Act;
        public double Seconds;
        public readonly double[] By = new double[Enum.GetValues<Purpose>().Length];
        /// <summary>Days the act spanned; days the "what next" line said "Quiet day"; days with a real choice.</summary>
        public readonly HashSet<int> Days = new(), QuietDays = new(), ChoiceDays = new();
        /// <summary>Real seconds of work (anything but home and bed) on each day.</summary>
        public readonly Dictionary<int, double> WorkSeconds = new();
        /// <summary>Days with under a minute of work: home, bed, and at most a look at the answering machine.</summary>
        public int IdleDays => Days.Count(d => WorkSeconds.GetValueOrDefault(d) < IdleUnderSeconds);
        /// <summary>Jobs started with at least one other sensible thing open (R1).</summary>
        public int Choices;
        /// <summary>The longest stretch of real seconds with nothing new, the day it began, and what filled most of it.</summary>
        public double Dullest; public int DullestFrom; public Purpose DullestMostly;
        public double Share(Purpose p) => Seconds <= 0 ? 0 : By[(int)p] / Seconds;
    }

    /// <summary>A day with less work than this is idle.</summary>
    public const double IdleUnderSeconds = 60;
    /// <summary>A stretch of real time longer than this with nothing new is flagged (R8: something new about every ten minutes).</summary>
    public const double DullFlagSeconds = 15 * 60;

    private readonly SortedDictionary<int, ActTally> _acts = new();
    private readonly HashSet<string> _seen = new();
    private double _pending, _pendingToday;  // travel, fetching and waits not yet known to serve anything
    private int _pendingAct = -1;
    private Purpose _bench = Purpose.OddJobs, _last = Purpose.Home;
    private double _stretch; private int _stretchFrom = -1;
    private int _lastDay = -1, _lastAct; private bool _lastQuiet;
    private readonly double[] _stretchBy = new double[Enum.GetValues<Purpose>().Length];

    public IReadOnlyCollection<ActTally> Acts => _acts.Values;

    /// <summary>
    /// One action: its id, the line it followed (<see cref="Bot.Choose"/>'s why), the real seconds it took, and the act and day it
    /// was taken in. <paramref name="options"/> counts the sensible things open now (<see cref="Options"/>); asked only when a job starts.
    /// </summary>
    public void Record(string id, string why, double seconds, int act, int day, Func<int>? options = null)
    {
        var t = Tally(act);
        // a quiet night's sleep runs on until something needs you (Simulation.RestUntilNeeded): the days it skips were quiet too
        for (int d = _lastDay + 1; _lastQuiet && d < day; d++) { Tally(_lastAct).Days.Add(d); Tally(_lastAct).QuietDays.Add(d); }
        t.Days.Add(day);
        _lastQuiet = why.StartsWith("Quiet day");
        if (_lastQuiet) t.QuietDays.Add(day);
        _lastDay = day; _lastAct = act;
        seconds = Math.Max(0, seconds);
        t.Seconds += seconds;

        var purpose = Of(id, why);
        if (purpose is null)
        {
            // on the way to something: counted once we know what (an act change in between leaves it with the act it was spent in)
            if (_pendingAct != act && _pending > 0) Credit(Tally(_pendingAct), _last);
            _pending += seconds; _pendingAct = act;
            Stretch(day, seconds, _last);
        }
        else
        {
            var p = purpose.Value;
            _pendingToday = _pendingAct == act ? _pending : 0;   // the trip to a job is part of that day's work
            if (_pending > 0) Credit(Tally(_pendingAct), p);
            t.By[(int)p] += seconds;
            if (p is not (Purpose.Home or Purpose.Other)) t.WorkSeconds[day] = t.WorkSeconds.GetValueOrDefault(day) + seconds + _pendingToday;
            // a job begun with something else open: a real choice was made (R1)
            if (Starts(id, why) && options is not null && options() >= 2) { t.Choices++; t.ChoiceDays.Add(day); }
            _last = p;
            Stretch(day, seconds, p);
        }
        if (IsNew(id, why, act)) EndStretch(t);
    }

    /// <summary>Close the last stretch (call once the run is over).</summary>
    public void Finish(int act)
    {
        if (_pending > 0) Credit(Tally(_pendingAct), _last);
        EndStretch(Tally(act));
    }

    private ActTally Tally(int act)
    {
        if (!_acts.TryGetValue(act, out var t)) _acts[act] = t = new ActTally { Act = act };
        return t;
    }

    private void Credit(ActTally t, Purpose p) { t.By[(int)p] += _pending; _pending = 0; }

    private void Stretch(int day, double seconds, Purpose p)
    {
        if (_stretchFrom < 0) _stretchFrom = day;
        _stretch += seconds;
        _stretchBy[(int)p] += seconds;
    }

    private void EndStretch(ActTally t)
    {
        if (_stretch > t.Dullest)
        {
            t.Dullest = _stretch; t.DullestFrom = _stretchFrom;
            t.DullestMostly = (Purpose)Array.IndexOf(_stretchBy, _stretchBy.Max());
        }
        _stretch = 0; _stretchFrom = -1;
        Array.Clear(_stretchBy);
    }

    /// <summary>
    /// What an action served, from its id (and, for a wait, the line): null for a trip, fetching kit or a wait on a step, which
    /// serve whatever comes next. A bench step serves whatever started the bench (an odd job or a catalogue order).
    /// </summary>
    public Purpose? Of(string id, string why)
    {
        string head = id.Split(':')[0];
        switch (head)
        {
            case "go" or "take" or "put" or "stow": return null;
            case "wait": return why.Contains("wait at home") || why.StartsWith("bedtime") || why.StartsWith("Quiet day") ? Purpose.Home : null;
            case "oddjob": return _bench = Purpose.OddJobs;
            case "order": return _bench = Purpose.Orders;
            case "bench": return _bench;
            case "project" or "yard" or "pole" or "lease": return Purpose.Projects;
            case "switch": return id.StartsWith("switch:land:") || id.StartsWith("switch:testpairs:") ? Purpose.Projects : Purpose.Installs;
            case "install" or "socket" or "knock": return Purpose.Installs;
            case "buy": return id == "buy:card" ? Purpose.Board : Purpose.Installs;
            case "repair": return Purpose.Repairs;
            case "messages": return Purpose.Machine;
            case "evening" or "card" or "board": return Purpose.Board;
            case "invest" or "ticket" or "recall" or "ads" or "plan": return Purpose.Desk;
            case "sleep" or "phone": return Purpose.Home;
            default: return Purpose.Other;
        }
    }

    /// <summary>The first action of a job: where the player chose this over whatever else was open.</summary>
    private static bool Starts(string id, string why) =>
        id.StartsWith("oddjob:") || id.StartsWith("order:") || id.StartsWith("repair:") || id.StartsWith("socket:") || id.StartsWith("knock:")
        || id.StartsWith("yard:buy:") || id.StartsWith("invest:") || id.StartsWith("nez:") || id.StartsWith("recall:") || id == "lease" || id == "pole:plant"
        || id.StartsWith("install:") && id.Split(':').Length == 2 || id == "project:do" && why.Contains("to start)");

    /// <summary>Something the player hasn't met before: a place, a verb, a page, a project, a product, a household's first fault, an act.</summary>
    private bool IsNew(string id, string why, int act)
    {
        bool any = _seen.Add($"act:{act}");
        var parts = id.Split(':');
        if (parts[0] == "go" && parts.Length > 1) any |= _seen.Add($"place:{parts[1]}");
        else any |= _seen.Add("verb:" + string.Join(":", parts.Where(x => !x.Any(char.IsDigit) && !x.Contains('-'))));
        if (parts[0] == "recall" && parts.Length > 1) any |= _seen.Add($"page:{parts[1]}");
        foreach (var (prefix, end) in new[] { ("Project: ", ':'), ("Order: fit ", '('), ("Fault on ", '.') })
            if (why.StartsWith(prefix) && why.IndexOf(end, prefix.Length) is var e and > 0)
                any |= _seen.Add($"{prefix}{why[prefix.Length..e]}");
        return any;
    }

    /// <summary>
    /// The sensible things open right now (R1's "real choice" is two or more): each job nobody holds that can be done, the next
    /// project if it can go on today, an affordable hire, a page to recall, a door to knock on.
    /// </summary>
    public static int Options(GameState s, ContentDb c)
    {
        int n = StaffRules.Tickets(s, c).Count(t => t.AssignedTo is null && StaffRules.Waits(s, c, t) is null);
        if (ProjectRules.Next(s, c) is { } p && (ProjectRules.Started(s, p.Id) ? ProjectRules.ProgressOf(s, p.Id).WaitUntil <= s.Day : ProjectRules.CanAffordStart(s, c, p) || s.Parts.ContainsKey(p.Id))) n++;
        if (c.Work.Keys.Any(w => WorkRules.CanUpgrade(s, c, w) == UpgradeResult.Ok)) n++;
        if (ActRules.EarlyStartEntry(s, c) is { } page && s.Archive >= page.ArchiveCost) n++;
        if (Onboarding.CanKnock(s, c) && TownRules.Prospects(s, c).Any(l => s.Day >= TownRules.HouseholdOf(s, l.Id).RetryDay)) n++;
        return n;
    }

    // ---- the report ---------------------------------------------------------------------------------
    private static readonly (Purpose P, string Name)[] Columns =
    {
        (Purpose.Projects, "projects"), (Purpose.Installs, "lines"), (Purpose.Orders, "orders"), (Purpose.Repairs, "repairs"),
        (Purpose.OddJobs, "odd jobs"), (Purpose.Machine, "machine"), (Purpose.Board, "board"), (Purpose.Desk, "desk"), (Purpose.Home, "home"), (Purpose.Other, "other"),
    };

    /// <summary>One line per act, for the script player's output and the autoplay's INTEREST lines.</summary>
    public IEnumerable<string> Lines()
    {
        foreach (var t in _acts.Values.Where(x => x.Seconds >= 60))   // the act just reached when the run stops has no hours yet
        {
            string shares = string.Join(" ", Columns.Where(x => t.By[(int)x.P] > 0).Select(x => $"{x.Name} {t.Share(x.P) * 100:0}%"));
            int days = Math.Max(1, t.Days.Count);
            yield return $"act {t.Act}: {t.Seconds / 3600:0.0} h | {shares} | {t.Days.Count} days: quiet {t.QuietDays.Count}, idle {t.IdleDays} | {t.Choices / (double)days:0.0} choices a day, {t.Days.Count - t.ChoiceDays.Count} days without | "
                         + $"dullest {t.Dullest / 60:0} min from {new Core.GameDate(t.DullestFrom)} ({Columns.First(x => x.P == t.DullestMostly).Name}){(t.Dullest > DullFlagSeconds ? " FLAG" : "")}";
        }
    }
}
