using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>Persistent state for RICH6 Trade Guild Certificates (v60).</summary>
public sealed class CertificationState
{
    public HashSet<string> Earned { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> AwardedDay { get; set; } = new(StringComparer.Ordinal);
    public int TotalEarned => Earned.Count;
}

public sealed record CertDef(
    string Id,
    string Title,
    string ShortTitle,
    int MinAct,
    long Cost,
    string PerkSummary,
    string Blurb);

/// <summary>
/// Pure simulation rules for Trade Guild Certificates (RICH6, saves v60).
/// Four progressive qualifications sat at the HQ Guild Board or Millbrook Trade Counter.
/// Strictly opt-in: every bonus helper returns exact no-op (1.0 / 0L) when unearned,
/// so ScriptPlayerTests and Simulation._rng are untouched.
/// </summary>
public static class CertificationRules
{
    public const string CopperId = "cert-copper";
    public const string FaultId = "cert-fault";
    public const string FibreId = "cert-fibre";
    public const string CoreId = "cert-core";

    public static readonly IReadOnlyList<CertDef> All = new CertDef[]
    {
        new(CopperId,
            "City & Guilds Linecraft",
            "Linecraft",
            MinAct: 1,
            Cost: 65,
            PerkSummary: "+15% steady-hand screw window & +$8 on 5★ job sheets",
            Blurb: "Lead-in drip loops, tensioning clamps, and crisp socket terminations."),
        new(FaultId,
            "TDR & Cable Fault Diagnostics",
            "Fault Diag",
            MinAct: 2,
            Cost: 120,
            PerkSummary: "-20% street-fault hold time & +$15 storm-pit bounty",
            Blurb: "Bridge meggers, sectionalising pits, and wet-sleeve recovery in a gale."),
        new(FibreId,
            "Optical Fibre Splicing & OTDR",
            "Fibre OTDR",
            MinAct: 4,
            Cost: 220,
            PerkSummary: "+10% monthly commercial contract retainers",
            Blurb: "Fusion arcs, cleaver maintenance, and leased-line SLA hand-off tests."),
        new(CoreId,
            "Chartered Network Engineer",
            "Chartered",
            MinAct: 5,
            Cost: 350,
            PerkSummary: "+8% Data Centre colocation revenue & Chronicle honour",
            Blurb: "Full-scale switching hall resilience, standby power, and county charter."),
    };

    public static CertDef? ById(string id) => All.FirstOrDefault(c => c.Id == id);

    public static bool Has(GameState s, string id) => s.Certifications?.Earned.Contains(id) == true;

    public static int EarnedCount(GameState s) => s.Certifications?.Earned.Count ?? 0;

    /// <summary>Next unearned certificate unlocked at the player's current act (null if none yet or all earned).</summary>
    public static CertDef? NextEligible(GameState s) =>
        All.FirstOrDefault(c => !Has(s, c.Id) && (s.ActIndex >= c.MinAct || DifficultyRules.IsGod(s)));

    public static (bool Ok, string Reason) CanEnrol(GameState s, string id)
    {
        var def = ById(id);
        if (def is null) return (false, "Unknown certificate.");
        if (Has(s, id)) return (false, $"Already hold {def.Title}.");
        if (s.ActIndex < def.MinAct && !DifficultyRules.IsGod(s))
            return (false, $"{def.Title} opens in Act {def.MinAct}.");
        long cost = DifficultyRules.IsGod(s) ? 0 : def.Cost;
        if (s.Cash < cost)
            return (false, $"Need ${cost} exam fee for {def.Title}.");
        return (true, "");
    }

    public static (bool Ok, string Message) Enrol(GameState s, string id)
    {
        var (ok, reason) = CanEnrol(s, id);
        if (!ok) return (false, reason);

        var def = ById(id)!;
        s.Certifications ??= new();
        long cost = DifficultyRules.IsGod(s) ? 0 : def.Cost;
        s.Cash -= cost;
        s.Certifications.Earned.Add(def.Id);
        s.Certifications.AwardedDay[def.Id] = s.Day;

        string msg = cost == 0
            ? $"Awarded {def.Title} (exam waived)! Perk: {def.PerkSummary}."
            : $"Passed {def.Title} (${cost})! Perk: {def.PerkSummary}.";
        s.Emit(EventKind.Milestone, $"TRADE GUILD: {def.Title} diploma awarded! {def.PerkSummary}.", def.Id);
        return (true, msg);
    }

    public static CertDef? RecentlyEarned(GameState s, int withinDays = 14)
    {
        if (s.Certifications is null || s.Certifications.Earned.Count == 0) return null;
        return All
            .Where(c => s.Certifications.AwardedDay.TryGetValue(c.Id, out int day) && s.Day - day >= 0 && s.Day - day <= withinDays)
            .OrderByDescending(c => s.Certifications.AwardedDay[c.Id])
            .FirstOrDefault();
    }

    public static double SteadyWindowMultiplier(GameState s) => Has(s, CopperId) ? 1.15 : 1.0;
    public static long FiveStarJobBonus(GameState s) => Has(s, CopperId) ? 8L : 0L;
    public static double FaultHoldMultiplier(GameState s) => Has(s, FaultId) ? 0.80 : 1.0;
    public static long StormPitBounty(GameState s) => Has(s, FaultId) ? 15L : 0L;
    public static double ContractRetainerMultiplier(GameState s) => Has(s, FibreId) ? 1.10 : 1.0;
    public static double DcColoMultiplier(GameState s) => Has(s, CoreId) ? 1.08 : 1.0;
}
