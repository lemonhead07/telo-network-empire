using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Act;

/// <summary>
/// The world year (YR1, D79, `docs/THE_CALENDAR.md` §1). The clock covers about a year of days across early access, while
/// the acts are labelled 1983 to 2010, so the year follows progress: each act spans its years (`acts.json`), and the year
/// moves through them as the act's projects are built, up to the year before the next act's first (that year arrives with
/// the act). Days, weekdays and months stay the clock's; only the year shown, and what the world has announced, follow this.
/// It never goes backwards: <see cref="GameState.WorldYear"/> keeps the year reached, and New Year's Day adds one.
/// </summary>
public static class WorldYear
{
    /// <summary>Where this act's built projects put the year (town upgrades don't count: they open nothing, DP6).</summary>
    public static int FromProgress(GameState s, ContentDb c)
    {
        var act = c.ActAt(s.ActIndex);
        var (from, to) = Tree.TreeView.Years(act.Years);
        var mine = c.Projects.Where(p => p.Act == act.Index && !p.Id.StartsWith(Build.ProjectRules.UpgradePrefix, StringComparison.Ordinal)).ToList();
        if (mine.Count == 0 || to <= from) return from;
        int done = mine.Count(p => s.ProjectsDone.Contains(p.Id));
        return Math.Min(to - 1, from + done * (to - from) / mine.Count);
    }

    /// <summary>Catch the year up with progress (after a project, an act, a load). Cheap; call it whenever.</summary>
    public static void Refresh(GameState s, ContentDb c) => s.WorldYear = Math.Max(Math.Max(s.WorldYear, Simulation.StartDate.Year), FromProgress(s, c));

    /// <summary>The morning's tick: New Year's Day moves the year on by one, then progress may move it further.</summary>
    public static void Day(GameState s, ContentDb c)
    {
        var d = new GameDate(s.Day).ToDate();
        if (d.Month == 1 && d.Day == 1) s.WorldYear++;
        Refresh(s, c);
    }

    /// <summary>Today in the world: the clock's day and month in the world year.</summary>
    public static DateOnly Today(GameState s) => Shifted(s, s.Day);

    private static DateOnly Shifted(GameState s, int day)
    {
        var d = new GameDate(day).ToDate();
        return d.AddYears(s.WorldYear - new GameDate(s.Day).ToDate().Year);
    }

    /// <summary>Days from the world's today to a date in it (negative once it's passed).</summary>
    public static int DaysUntil(GameState s, DateOnly date) => date.DayNumber - Today(s).DayNumber;
}
