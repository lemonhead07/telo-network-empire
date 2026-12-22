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
}

/// <summary>
/// Pure simulation rules for Act 7 Orbital Launches (RICH4, saves v58):
/// - Strictly opt-in &amp; late-game: returns $0 monthly revenue when no satellites are launched,
///   keeping ScriptPlayerTests and the Act 6 $300k cash ceiling completely untouched!
/// - Unlocks in Act 7, OR in Act 6 once 3+ hilltop mobile masts are commissioned.
/// </summary>
public static class OrbitRules
{
    public const int MaxSatellites = 3;
    public const long GroundDishCost = 800;
    public const long LaunchCost = 1200;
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

    public static long MonthlyRevenue(GameState s)
    {
        if (s.Orbit is null || s.Orbit.SatellitesLaunched <= 0) return 0;
        return s.Orbit.SatellitesLaunched * MonthlyRevenuePerSatellite;
    }
}
