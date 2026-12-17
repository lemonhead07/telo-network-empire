using Telo.Sim.Content;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public enum DifficultyMode
{
    Easy,
    Standard,
    Hard,
    Sandbox,
}

/// <summary>
/// Pure simulation rules for FRONT1 (Difficulty Modes, Era Selector &amp; God Mode Playtest Assist):
/// - Easy / Cosy: 2x faster holds, +25% payouts, -25% bills, $500 start, half faults, no fuel drain, no sleep penalty.
/// - Standard (1983): default balanced telecom sim (100% identical to baseline; zero effect on ScriptPlayerTests).
/// - Hard / Real Trade: slower deliberate holds, -12% payouts, +20% bills, $150 start, faster fuel drain &amp; stricter margins.
/// - Sandbox / God Mode: instant ~0.15s quick-tap holds, $5,000 start, zero breakdowns, unlimited kit &amp; no shop hours.
/// </summary>
public static class DifficultyRules
{
    public static readonly DifficultyMode[] AllModes =
    {
        DifficultyMode.Easy,
        DifficultyMode.Standard,
        DifficultyMode.Hard,
        DifficultyMode.Sandbox,
    };

    public static DifficultyMode Next(DifficultyMode current) => current switch
    {
        DifficultyMode.Easy     => DifficultyMode.Standard,
        DifficultyMode.Standard => DifficultyMode.Hard,
        DifficultyMode.Hard     => DifficultyMode.Sandbox,
        _                       => DifficultyMode.Easy,
    };

    public static string Name(DifficultyMode mode) => mode switch
    {
        DifficultyMode.Easy     => "Easy (Cosy)",
        DifficultyMode.Standard => "Standard (1983)",
        DifficultyMode.Hard     => "Hard (Real Trade)",
        DifficultyMode.Sandbox  => "God Mode (Sandbox)",
        _                       => "Standard (1983)",
    };

    public static string Summary(DifficultyMode mode) => mode switch
    {
        DifficultyMode.Easy =>
            "2x faster holds · $750 start · +25% revenue & -25% bills · half faults · no fuel drain.",
        DifficultyMode.Standard =>
            "Authentic 1983 telecom pace · $400 start · standard bills, fuel, storms & trade timing.",
        DifficultyMode.Hard =>
            "Tight trade margins · $250 start · -12% revenue & +20% bills · faster fuel drain · slower holds.",
        DifficultyMode.Sandbox =>
            "Instant-tap quick work · $5,000 start · zero breakdowns · shops always open · kit everywhere.",
        _ => "",
    };

    public static bool IsGod(GameState s) => s.GodAssist || s.Difficulty == DifficultyMode.Sandbox;

    public static float HoldScale(GameState s)
    {
        if (IsGod(s)) return 0.08f;
        return s.Difficulty switch
        {
            DifficultyMode.Easy => 0.50f,
            DifficultyMode.Hard => 1.20f,
            _                   => 1.00f,
        };
    }

    public static long PayoutPermille(GameState s) => s.Difficulty switch
    {
        DifficultyMode.Easy    => 1250,
        DifficultyMode.Hard    => 880,
        DifficultyMode.Sandbox => 1800,
        _                      => 1000,
    };

    public static long BillPermille(GameState s) => s.Difficulty switch
    {
        DifficultyMode.Easy    => 750,
        DifficultyMode.Hard    => 1200,
        DifficultyMode.Sandbox => 250,
        _                      => 1000,
    };

    public static float FuelDrainScale(GameState s)
    {
        if (IsGod(s) || s.Difficulty == DifficultyMode.Easy) return 0f;
        return s.Difficulty == DifficultyMode.Hard ? 1.35f : 1.0f;
    }

    public static long StartingCash(DifficultyMode mode) => mode switch
    {
        DifficultyMode.Easy    => 750,
        DifficultyMode.Hard    => 250,
        DifficultyMode.Sandbox => 5000,
        _                      => 400,
    };

    /// <summary>Whether a latent defect should surface today (Standard/Hard always surface; Easy suppresses ~50%; God suppresses all).</summary>
    public static bool ShouldSurfaceDefect(GameState s, string defectId)
    {
        if (IsGod(s)) return false;
        if (s.Difficulty == DifficultyMode.Easy)
        {
            uint h = 2166136261u;
            foreach (char ch in defectId) h = (h ^ ch) * 16777619u;
            return (h & 1u) == 0u;
        }
        return true;
    }

    /// <summary>Apply a chosen difficulty mode onto a fresh Day 0 game.</summary>
    public static void ApplyNewGameMode(GameState s, DifficultyMode mode)
    {
        s.Difficulty = mode;
        s.GodAssist = mode == DifficultyMode.Sandbox;
        if (s.LiveSubscribers == 0 && s.ProjectsDone.Count == 0)
            s.Cash = StartingCash(mode);
        if (s.GodAssist)
            s.Modems = Math.Max(s.Modems, 5);
    }

    /// <summary>One-click playtest boost from the Esc Pause Handset.</summary>
    public static string GodBoost(GameState s)
    {
        s.Cash += 2000;
        s.ArchiveMilli += 25_000;
        return $"God Boost: +$2,000 cash (now ${s.Cash}) and +25 Archive (now {s.Archive}).";
    }

    /// <summary>One-click repair &amp; resupply from the Esc Pause Handset.</summary>
    public static string GodClearTrouble(GameState s)
    {
        int fixedFaults = s.Faults.Count + (s.StreetFault is not null ? 1 : 0);
        s.Faults.Clear();
        s.StreetFault = null;
        s.SleepDebt = 0;
        s.Gear ??= new();
        s.Gear.Fuel = 100f;
        s.Modems = Math.Max(s.Modems, 6);
        return $"God Resupply: cleared {fixedFaults} open fault(s), topped van fuel to 100%, cleared fatigue, stocked {s.Modems} modems.";
    }

    public static string EraLabel(int actIndex, ContentDb c)
    {
        if (actIndex < 0 || actIndex >= c.Acts.Count) return $"Act {actIndex}";
        var a = c.Acts[actIndex];
        return $"Act {a.Index}: {a.Years} — {a.Name}";
    }
}
