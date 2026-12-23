using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Net;

/// <summary>Persistent state for RICH4 Act 7 Orbital Launch Complex &amp; Satellites (v58).</summary>
public sealed class OrbitState
{
    public bool GroundDishBuilt { get; set; }
    public int SatellitesLaunched { get; set; }
    public int OrbitSubscribers { get; set; }
    public int LastLaunchDay { get; set; } = -1;
    /// <summary>FULL4 (v63): Act 8 Solar-Storm Safe Mode orbital Faraday shielding active.</summary>
    public bool SolarShieldActive { get; set; }
    public int SolarShieldDay { get; set; } = -1;
    /// <summary>FULL4 (v63): Unshielded satellites enter safe mode during the 2034 solar storm until re-enabled.</summary>
    public bool SatellitesInSafeMode { get; set; }
}

/// <summary>
/// Pure simulation rules for Act 7–8 Orbital Launches &amp; Solar-Storm Shielding (RICH4 v58 + FULL4 v63):
/// - Strictly opt-in &amp; late-game: returns $0 monthly revenue when no satellites are launched,
///   keeping ScriptPlayerTests and the Act 6 $300k cash ceiling completely untouched!
/// - Unlocks in Act 7, OR in Act 6 once 3+ hilltop mobile masts are commissioned.
/// </summary>
public static class OrbitRules
{
    public const int MaxSatellites = 3;
    public const long GroundDishCost = 800;
    public const long LaunchCost = 1200;
    public const long SolarShieldCost = 1500;
    public const int SubsPerSatellite = 120;
    public const long MonthlyRevenuePerSatellite = 180;

    public static readonly string[] SatelliteNames =
    {
        "TELO-1 Coastal Relay",
        "TELO-2 Polar Mirror",
        "TELO-3 Global Mesh",
    };

    public static bool IsUnlocked(GameState s) =>
        s.ActIndex >= 7 || (s.ActIndex >= 6 && (s.Mobile?.CommissionedMasts.Count ?? 0) >= 3);

    public static string NextSatelliteName(GameState s)
    {
        int n = s.Orbit?.SatellitesLaunched ?? 0;
        return n >= 0 && n < SatelliteNames.Length ? SatelliteNames[n] : "";
    }

    public static (bool Ok, string Message) BuildGroundDish(GameState s)
    {
        s.Orbit ??= new();
        if (!IsUnlocked(s))
            return (false, "Halden Orbital Complex unlocks in Act 7 (or Act 6 with 3+ live mobile masts).");
        if (s.Orbit.GroundDishBuilt)
            return (false, "The ground tracking dish is already aligned and online.");

        long cost = DifficultyRules.IsGod(s) ? 0 : GroundDishCost;
        if (s.Cash < cost)
            return (false, $"Need ${cost} to erect and align the ground tracking dish.");

        s.Cash -= cost;
        s.Orbit.GroundDishBuilt = true;
        s.Emit(EventKind.Milestone, $"Ground station dish online at Halden Flats (${cost}) — cleared for orbital launch!", "space.ground-dish");
        return (true, "Ground dish online! Pad is cleared for launch.");
    }

    public static (bool Ok, string Message) LaunchSatellite(GameState s)
    {
        s.Orbit ??= new();
        if (!IsUnlocked(s))
            return (false, "Halden Orbital Complex unlocks in Act 7 (or Act 6 with 3+ live mobile masts).");
        if (!s.Orbit.GroundDishBuilt)
            return (false, "Commission the ground tracking dish first before launching.");
        if (s.Orbit.SatellitesLaunched >= MaxSatellites)
            return (false, "All three TELO orbital relays are already in constellation.");

        long cost = DifficultyRules.IsGod(s) ? 0 : LaunchCost;
        if (s.Cash < cost)
            return (false, $"Need ${cost} to fuel and launch {NextSatelliteName(s)}.");

        string name = NextSatelliteName(s);
        s.Cash -= cost;
        s.Orbit.SatellitesLaunched++;
        s.Orbit.OrbitSubscribers = s.Orbit.SatellitesLaunched * SubsPerSatellite;
        s.Orbit.LastLaunchDay = s.Day;

        s.Emit(EventKind.Milestone,
            $"LIFTOFF! {name} reached orbit ({s.Orbit.SatellitesLaunched}/{MaxSatellites} relays · {s.Orbit.OrbitSubscribers} global subs).",
            "space.rocket");
        return (true, $"LIFTOFF! {name} is in orbit (+${MonthlyRevenuePerSatellite}/mo relay revenue).");
    }

    /// <summary>FULL4 (Act 8): Upload Faraday safe-mode shielding firmware from the Ground Tracking Dish before the 2034 solar storm.</summary>
    public static (bool Ok, string Message) EnableSolarShield(GameState s)
    {
        s.Orbit ??= new();
        if (s.ActIndex < 8)
            return (false, "Orbital Solar-Storm Safe Mode shielding unlocks in Act 8.");
        if (!s.Orbit.GroundDishBuilt)
            return (false, "Commission the Ground Tracking Dish first to beam shielding commands.");
        if (s.Orbit.SolarShieldActive)
            return (false, "Orbital Solar-Storm Safe Mode shielding is already armed.");

        long cost = DifficultyRules.IsGod(s) ? 0 : SolarShieldCost;
        if (s.Cash < cost)
            return (false, $"Need ${cost} to upload orbital Faraday safe-mode firmware.");

        s.Cash -= cost;
        s.Orbit.SolarShieldActive = true;
        s.Orbit.SolarShieldDay = s.Day;
        s.Orbit.SatellitesInSafeMode = false;
        s.Emit(EventKind.Milestone,
            $"Orbital Solar-Storm Safe Mode armed from Halden Ground Dish (${cost}) — constellation hardened against geomagnetic surges!",
            "orbit-solar-shield");
        return (true, "Orbital Solar-Storm Safe Mode armed! Constellation ready for geomagnetic surge.");
    }

    /// <summary>Called when the 2034 solar superstorm hits: shielded relays stay up; unshielded ones enter safe mode.</summary>
    public static string OnSolarStormHit(GameState s)
    {
        s.Orbit ??= new();
        if (s.Orbit.SatellitesLaunched <= 0)
            return "No satellites in orbit to shelter.";
        if (s.Orbit.SolarShieldActive)
            return $"All {s.Orbit.SatellitesLaunched} TELO satellites rode out the CME behind Faraday safe-mode shields!";

        s.Orbit.SatellitesInSafeMode = true;
        return $"{s.Orbit.SatellitesLaunched} unshielded satellite(s) tripped into Safe Mode — re-align at the Ground Tracking Dish after recovery.";
    }

    public static (bool Ok, string Message) RecoverFromSafeMode(GameState s)
    {
        s.Orbit ??= new();
        if (!s.Orbit.SatellitesInSafeMode)
            return (false, "All satellites are already out of safe mode.");
        s.Orbit.SatellitesInSafeMode = false;
        s.Emit(EventKind.Milestone, "Constellation telemetry re-locked at Halden Ground Dish — orbital relays back in full service.", "orbit-recover");
        return (true, "Orbital relays recovered from Safe Mode and streaming again!");
    }

    public static long MonthlyRevenue(GameState s)
    {
        if (s.Orbit is null || s.Orbit.SatellitesLaunched <= 0) return 0;
        if (s.Orbit.SatellitesInSafeMode || FinaleRules.IsBlackoutActive(s)) return 0;
        return s.Orbit.SatellitesLaunched * MonthlyRevenuePerSatellite;
    }
}
