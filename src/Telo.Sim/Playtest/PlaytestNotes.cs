using System.Globalization;
using System.Text;

namespace Telo.Sim.Playtest;

/// <summary>
/// PT2, the playtest notebook: turns one evening of play into a page the next session can fix from (P5, Q11, Q14).
/// The owner presses F8 when something feels off, and a mark goes down with where they were, what they were looking at and
/// what the game was asking for. Without being asked it also notes when each act and each day began (real time spent on
/// them is the pace question) and any slow patch (frames under <see cref="SlowFps"/> for <see cref="SlowHoldSeconds"/> s).
/// Pure text: the game shell (game/scripts/Playtest.cs) supplies the real clock, takes the picture and writes the page.
/// Nothing here is saved with the game or changes a rule.
/// </summary>
public sealed class PlaytestNotes
{
    /// <summary>One moment of play, as the shell sees it.</summary>
    /// <param name="RealSeconds">Real seconds since the notebook opened (the shell's clock; the sim has none).</param>
    public sealed record Moment(
        double RealSeconds, int Act, string ActName, int Day, string Date, string Time,
        long Cash, int Subs, string Where, string LookingAt, string Next, double Fps);

    public const double SlowFps = 20, SlowHoldSeconds = 3, SlowGapSeconds = 60;

    public int Marks { get; private set; }
    public int SlowPatches { get; private set; }

    private readonly List<(int Act, string Name, double At)> _acts = new();
    private readonly List<(int Day, double At)> _days = new();
    private double _slowSince = -1, _lastSlowAt = double.NegativeInfinity;
    private bool _started;

    /// <summary>The top of the page: what was played on, so a fix can be tried on the same settings.</summary>
    public static string Header(string startedAt, string version, string machine, string graphics, int dayMinutes, string difficulty, string start) =>
        "# TELO playtest notes\n\n" +
        $"*Started {startedAt} · {version} · {machine} · graphics {graphics} · {dayMinutes}-minute day · {difficulty} · {start}*\n\n" +
        "Press **F8** whenever something feels clunky, confusing, slow, ugly or great. Each mark below has a picture beside this page.\n" +
        "Afterwards, write a few words under any mark (or just tell Claude \"mark 3: couldn't find the door\") and send this folder over.\n\n" +
        "## What happened\n\n";

    /// <summary>Called every frame or so. Returns lines for the page (an act or day began, a slow patch), or "" when nothing did.</summary>
    public string Watch(Moment m)
    {
        var sb = new StringBuilder();
        if (!_started)
        {
            _started = true;
            _acts.Add((m.Act, m.ActName, m.RealSeconds));
            _days.Add((m.Day, m.RealSeconds));
            sb.Append($"- `{Clock(m.RealSeconds)}` started in Act {m.Act}: {m.ActName}, {m.Date} {m.Time}\n");
        }
        else
        {
            if (m.Act != _acts[^1].Act)
            {
                var (_, prevName, prevAt) = _acts[^1];
                _acts.Add((m.Act, m.ActName, m.RealSeconds));
                sb.Append($"- `{Clock(m.RealSeconds)}` **reached Act {m.Act}: {m.ActName}** ({prevName} took {Minutes(m.RealSeconds - prevAt)} here)\n");
            }
            if (m.Day != _days[^1].Day)
            {
                double took = m.RealSeconds - _days[^1].At;
                _days.Add((m.Day, m.RealSeconds));
                sb.Append($"- `{Clock(m.RealSeconds)}` day {m.Day} began, {m.Date} (the last day took {Minutes(took)})\n");
            }
        }

        if (m.Fps > 0 && m.Fps < SlowFps)
        {
            if (_slowSince < 0) _slowSince = m.RealSeconds;
            else if (m.RealSeconds - _slowSince >= SlowHoldSeconds && m.RealSeconds - _lastSlowAt >= SlowGapSeconds)
            {
                _lastSlowAt = m.RealSeconds;
                SlowPatches++;
                sb.Append($"- `{Clock(m.RealSeconds)}` slow patch: {m.Fps:0} fps for {SlowHoldSeconds:0}+ s at {Or(m.Where, "somewhere")}" +
                          (m.LookingAt.Length > 0 ? $", looking at \"{m.LookingAt}\"" : "") + "\n");
            }
        }
        else _slowSince = -1;
        return sb.ToString();
    }

    /// <summary>F8: a numbered mark with everything the next session needs to find the spot again.</summary>
    public string Mark(Moment m, string picture)
    {
        Marks++;
        return $"\n### Mark {Marks} · `{Clock(m.RealSeconds)}`\n\n" +
               $"- **Game:** {m.Date} {m.Time} · Act {m.Act}: {m.ActName} · ${m.Cash.ToString("N0", CultureInfo.InvariantCulture)} · {m.Subs} subs\n" +
               $"- **Where:** {Or(m.Where, "(not known)")}\n" +
               $"- **Looking at:** {Or(m.LookingAt, "(nothing under the crosshair)")}\n" +
               $"- **The game wanted:** {Or(m.Next, "(nothing shown)")}\n" +
               $"- **Speed:** {m.Fps:0} fps\n" +
               $"- **Picture:** [{picture}]({picture})\n" +
               "- **What felt off:** \n\n";
    }

    /// <summary>The bottom of the page, written on quitting: how long each act and day took for real.</summary>
    public string Summary(double realSeconds)
    {
        var sb = new StringBuilder("\n## Summary\n\n");
        sb.Append($"- **Played:** {Minutes(realSeconds)} · **marks:** {Marks} · **slow patches:** {SlowPatches}\n");
        if (_acts.Count > 0)
        {
            sb.Append("\n| Act | Real time here |\n|---|---|\n");
            for (int i = 0; i < _acts.Count; i++)
            {
                double end = i + 1 < _acts.Count ? _acts[i + 1].At : realSeconds;
                sb.Append($"| {_acts[i].Act}: {_acts[i].Name}{(i + 1 < _acts.Count ? "" : " (still going)")} | {Minutes(end - _acts[i].At)} |\n");
            }
        }
        // whole days only: the first and last are cut short by starting and quitting
        var whole = new List<double>();
        for (int i = 1; i + 1 < _days.Count; i++) whole.Add(_days[i + 1].At - _days[i].At);
        if (whole.Count > 0)
            sb.Append($"\n- **Days:** {whole.Count} whole day{(whole.Count == 1 ? "" : "s")}, {Minutes(whole.Average())} each on average " +
                      $"(shortest {Minutes(whole.Min())}, longest {Minutes(whole.Max())})\n");
        else if (_days.Count > 1) sb.Append($"\n- **Days:** {_days.Count - 1} new day{(_days.Count == 2 ? "" : "s")} began (none from start to end, so no average yet)\n");
        return sb.ToString();
    }

    /// <summary>h:mm:ss into the session.</summary>
    public static string Clock(double s)
    {
        int t = (int)Math.Max(0, s);
        return $"{t / 3600}:{t / 60 % 60:00}:{t % 60:00}";
    }

    /// <summary>"7.5 min", or "1 h 05 min" past the hour.</summary>
    public static string Minutes(double s)
    {
        double m = Math.Max(0, s) / 60;
        if (m < 60) return $"{m.ToString(m < 10 ? "0.0" : "0", CultureInfo.InvariantCulture)} min";
        int whole = (int)Math.Round(m);
        return $"{whole / 60} h {whole % 60:00} min";
    }

    private static string Or(string s, string fallback) => string.IsNullOrWhiteSpace(s) ? fallback : s.Replace('\n', ' ').Trim();
}
