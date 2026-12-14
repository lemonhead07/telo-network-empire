using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>Construction stages of a building plot (GROW1, D78, docs/THE_WORLD_GROWS.md).</summary>
public enum PlotStage
{
    Empty = 0,
    Pegged = 1,
    Footings = 2,
    Frame = 3,
    Roofed = 4,
    Sold = 5,
    MovedIn = 6,
}

/// <summary>Saved progress of one building plot (v40).</summary>
public sealed class PlotState
{
    public PlotStage Stage { get; set; } = PlotStage.Empty;
    public int StageDay { get; set; }
    public int StartedAct { get; set; }
}

/// <summary>
/// Towns grow (GROW1, D78): empty plots along streets move through visible build stages
/// (pegged → footings → frame → roofed → sold → moved in) while their town is well served
/// (no open faults, good satisfaction, kit not falling behind). Once moved in, the new family
/// becomes an ordinary household wanting a phone line. Never runs in Act 0 (the demo is untouched).
/// </summary>
public static class Growth
{
    /// <summary>Brake on cash and pacing: at most this many plots may start per town per act.</summary>
    public const int MaxPerTownPerAct = 2;

    /// <summary>Minimum days spent in each active build stage before the crew moves to the next.</summary>
    public const int DaysPerStage = 4;

    /// <summary>Minimum average satisfaction on a site for its plots to grow.</summary>
    public const double MinSatisfaction = 55.0;

    public static PlotStage StageOf(GameState s, string lotId) =>
        s.Plots.TryGetValue(lotId, out var p) ? p.Stage : PlotStage.Empty;

    /// <summary>True when a lot is an established building or a plot whose family has moved in.</summary>
    public static bool IsReady(GameState s, LotDef lot) =>
        !lot.Plot || StageOf(s, lot.Id) == PlotStage.MovedIn;

    /// <summary>True when a plot's act or project gate has been met (never before Act 1).</summary>
    public static bool GateMet(GameState s, ContentDb c, LotDef lot)
    {
        if (s.ActIndex < 1) return false;
        if (lot.NeedsProject is { } np && !s.ProjectsDone.Contains(np)) return false;
        if (string.IsNullOrEmpty(lot.After)) return true;
        if (c.Acts.FirstOrDefault(a => a.Id == lot.After) is { } act) return s.ActIndex >= act.Index;
        return s.ProjectsDone.Contains(lot.After);
    }

    /// <summary>True when a settlement is served well enough to attract new building.</summary>
    public static bool TownQualifies(GameState s, ContentDb c, string site)
    {
        if (s.ActIndex < 1) return false;
        // Any open household fault on this site stalls growth until mended
        if (s.Faults.Any(f => s.Customers.FirstOrDefault(x => x.Id == f.CustomerId) is { LotId: { } lid }
            && c.Lots.TryGetValue(lid, out var l) && l.Site == site))
            return false;
        // Any open street wet-joint fault on this site stalls growth
        if (s.StreetFault is { } sf && c.Cable(sf.CableId) is { } k
            && k.Lots.Any(lid => c.Lots.TryGetValue(lid, out var l) && l.Site == site))
            return false;
        // Needs live customers on this site with healthy average satisfaction
        var live = s.Customers.Where(x => x.Live && x.Installed && x.LotId is { } lid
            && c.Lots.TryGetValue(lid, out var l) && l.Site == site).ToList();
        if (live.Count == 0) return false;
        return live.Average(x => x.Satisfaction) >= MinSatisfaction;
    }

    /// <summary>Daily growth tick: advances eligible plots one stage at a time, deterministically from the seed.</summary>
    public static void Tick(GameState s, ContentDb c, DetRng rng)
    {
        if (s.ActIndex < 1) return;
        foreach (var lot in c.Lots.Values.Where(l => l.Plot).OrderBy(l => l.Id, StringComparer.Ordinal))
        {
            if (!s.Plots.TryGetValue(lot.Id, out var st))
                st = s.Plots[lot.Id] = new PlotState { Stage = PlotStage.Empty, StageDay = s.Day };
            if (st.Stage == PlotStage.MovedIn) continue;
            if (!GateMet(s, c, lot)) continue;
            if (!TownQualifies(s, c, lot.Site)) continue;

            if (st.Stage == PlotStage.Empty)
            {
                // Cap new starts per site per act so growth stays steady and within economy bands
                int startedThisAct = s.Plots.Count(kv =>
                    kv.Value.Stage > PlotStage.Empty && kv.Value.StartedAct == s.ActIndex
                    && c.Lots.TryGetValue(kv.Key, out var ol) && ol.Site == lot.Site);
                if (startedThisAct >= MaxPerTownPerAct) continue;
                if (rng.Next(3) != 0) continue;
                st.Stage = PlotStage.Pegged;
                st.StageDay = s.Day;
                st.StartedAct = s.ActIndex;
                continue;
            }

            int wait = DaysPerStage + rng.Next(3);
            if (s.Day - st.StageDay < wait) continue;
            st.Stage = (PlotStage)((int)st.Stage + 1);
            st.StageDay = s.Day;
            if (st.Stage == PlotStage.MovedIn)
            {
                s.Emit(EventKind.Info, $"{lot.Resident} have moved into the new house ({lot.Id}). They'll want a phone line.", lot.Id);
            }
        }
    }
}
