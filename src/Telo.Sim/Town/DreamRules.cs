using Telo.Sim.Content;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>
/// Dreams (DR1, D75, docs/DREAMS.md): the first sleep of each act dreams that act's work finished and one glimpse of what's
/// next; the night the board is lit has one of its own. Each plays once per save, and never an older one: a dream skipped
/// (dreams off in Settings, or an act passed in one sleep) is gone. The game plays it; the sim only says which, and keeps
/// what was dreamt. The script player never dreams.
/// </summary>
public static class DreamRules
{
    /// <summary>The dream for tonight, or null. A project's dream (built, not yet dreamt) comes first; else the current act's.</summary>
    public static DreamDef? Tonight(GameState s, ContentDb c)
    {
        foreach (var d in c.Dreams)
            if (c.Project(d.When) is not null && Build.ProjectRules.Done(s, d.When) && !s.Dreamt.Contains(d.Id)) return d;
        var act = c.ActAt(s.ActIndex).Id;
        return c.Dreams.FirstOrDefault(d => d.When == act && !s.Dreamt.Contains(d.Id));
    }

    /// <summary>The dream is dreamt tonight: it won't play again, and PIP has a word about it in the morning.</summary>
    public static void Dreamt(GameState s, DreamDef d)
    {
        s.Dreamt.Add(d.Id);
        s.DreamMorning = d.Morning;
    }

    /// <summary>The dreams an older save is past (v34): every act's up to and including its own, and those after what it has built.</summary>
    public static IEnumerable<DreamDef> Past(GameState s, ContentDb c) => c.Dreams.Where(d =>
        c.Acts.FirstOrDefault(a => a.Id == d.When) is { } act ? act.Index <= s.ActIndex : Build.ProjectRules.Done(s, d.When));
}
