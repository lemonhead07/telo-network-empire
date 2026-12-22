using Telo.Sim.Core;
using Telo.Sim.Planet;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Net;

/// <summary>Persistent state for RICH3 Act 6 Live Mobile Network &amp; Phone Shop (v57).</summary>
public sealed class MobileState
{
    public HashSet<string> CommissionedMasts { get; set; } = new(StringComparer.Ordinal);
    public bool PhoneShopOpen { get; set; }
    public int MobileSubscribers { get; set; }
    public int HandoverFixes { get; set; }
    public string? DriftedMastId { get; set; }
}

/// <summary>
/// Pure simulation rules for the Act 6 Mobile Network (RICH3, builds on EA2d MastCoverage, saves v57):
/// - Strictly opt-in &amp; Act 6+ only: returns $0 monthly revenue when no masts are commissioned,
///   keeping ScriptPlayerTests and the Act 6 $300k cash ceiling completely untouched!
/// - Commissioning hilltop masts calculates real terrain LOS coverage via MastCoverage.CoveredSites.
/// - Opening the Main Street Mobile Phone Shop multiplies subscriber signups (+40%) and unlocks retail revenue.
/// </summary>
public static class MobileRules
{
    public const long MastCommissionCost = 350;
    public const long PhoneShopCost = 600;
    public const long MonthlyRevenuePerMast = 45;
    public const long MonthlyRevenuePerShopSub = 2;
    public const int SubsPerCoveredSite = 18;
    public const long HandoverFixBonus = 55;

    public static bool IsUnlocked(GameState s) => s.ActIndex >= 6;

    public static bool IsCommissioned(GameState s, string mastId) =>
        s.Mobile?.CommissionedMasts.Contains(mastId) == true;

    public static void RecalcSubscribers(GameState s, PlanetGen gen)
    {
        s.Mobile ??= new();
        if (s.Mobile.CommissionedMasts.Count == 0)
        {
            s.Mobile.MobileSubscribers = 0;
            return;
        }
        var active = MastCoverage.FindHilltops(gen)
            .Where(m => s.Mobile.CommissionedMasts.Contains(m.Id))
            .ToList();
        var covered = MastCoverage.CoveredSites(gen, active);
        int raw = covered.Count * SubsPerCoveredSite;
        s.Mobile.MobileSubscribers = s.Mobile.PhoneShopOpen ? (raw * 14) / 10 : raw;
    }

    public static (bool Ok, string Message) CommissionMast(GameState s, PlanetGen gen, string mastId)
    {
        s.Mobile ??= new();
        if (!IsUnlocked(s))
            return (false, "Hilltop mobile masts open in Act 6 (The Mobile Era).");
        if (IsCommissioned(s, mastId))
            return (false, "This mast is already live on TELO Mobile.");

        var mast = MastCoverage.FindHilltops(gen).FirstOrDefault(m => m.Id == mastId);
        if (mast is null)
            return (false, "Unknown mast site.");

        long cost = DifficultyRules.IsGod(s) ? 0 : MastCommissionCost;
        if (s.Cash < cost)
            return (false, $"Need ${cost} to commission {mast.Name}.");

        s.Cash -= cost;
        s.Mobile.CommissionedMasts.Add(mast.Id);
        RecalcSubscribers(s, gen);

        s.Emit(EventKind.Milestone,
            $"Commissioned {mast.Name} (${cost})! {s.Mobile.CommissionedMasts.Count}/5 masts live · {s.Mobile.MobileSubscribers} mobile subscribers.",
            mast.Id);
        return (true, $"{mast.Name} is LIVE! ({s.Mobile.MobileSubscribers} mobile subs in LOS)");
    }

    public static (bool Ok, string Message) OpenPhoneShop(GameState s, PlanetGen gen)
    {
        s.Mobile ??= new();
        if (!IsUnlocked(s))
            return (false, "The Main Street Mobile Phone Shop opens in Act 6.");
        if (s.Mobile.PhoneShopOpen)
            return (false, "TELO Mobile Shop is already open for business.");

        long cost = DifficultyRules.IsGod(s) ? 0 : PhoneShopCost;
        if (s.Cash < cost)
            return (false, $"Need ${cost} to fit out the TELO Mobile Shop.");

        s.Cash -= cost;
        s.Mobile.PhoneShopOpen = true;
        RecalcSubscribers(s, gen);

        s.Emit(EventKind.Milestone,
            $"Opened the Main Street TELO Mobile Shop (${cost})! Mobile signups jumped 40% ({s.Mobile.MobileSubscribers} subs).",
            "shop.phone-shop");
        return (true, $"TELO Mobile Shop OPEN! +40% mobile signups ({s.Mobile.MobileSubscribers} subs).");
    }

    public static (bool Ok, string Message) TuneDriftedMast(GameState s, string mastId)
    {
        s.Mobile ??= new();
        if (s.Mobile.DriftedMastId != mastId)
            return (false, "Sector antennas aligned cleanly — no handover drift.");

        s.Mobile.DriftedMastId = null;
        s.Mobile.HandoverFixes++;
        s.Cash += HandoverFixBonus;
        s.Emit(EventKind.Work, $"Re-tuned mobile handover sector on {mastId} (+${HandoverFixBonus} SLA bonus).", mastId);
        return (true, $"Handover tuned! +${HandoverFixBonus} bonus.");
    }

    public static long MonthlyRevenue(GameState s)
    {
        if (s.Mobile is null || s.Mobile.CommissionedMasts.Count == 0) return 0;
        long baseRev = s.Mobile.CommissionedMasts.Count * MonthlyRevenuePerMast;
        long shopRev = s.Mobile.PhoneShopOpen ? s.Mobile.MobileSubscribers * MonthlyRevenuePerShopSub : 0;
        return baseRev + shopRev;
    }
}
