using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public enum MarketKind
{
    Normal = 0,
    CopperSurplus = 1,
    SalvageDrop = 2,
    CommercialRush = 3,
    CountyFair = 4,
}

public sealed record MarketBulletin(MarketKind Kind, string Headline, string EffectText);

/// <summary>Persistent state for RICH2 Weekly Trade Bulletins &amp; Manufacturer Warranty Credits (v56).</summary>
public sealed class MarketEventState
{
    /// <summary>Acts for which the optional recalled-batch warranty credit has already been claimed.</summary>
    public HashSet<int> WarrantyClaimedActs { get; set; } = new();
    public int WarrantyTotalClaimed { get; set; }
}

/// <summary>
/// Pure deterministic weekly trade bulletins &amp; warranty batch credits (RICH2, saves v56):
/// - Rotates a positive trade bulletin each week in Act 1+ (Normal in Act 0 so demo stays steady).
/// - Completely opt-in / positive bonuses (zero disruption to ScriptPlayerTests).
/// - From Act 2+, players can inspect/return one recalled spare-parts batch per Act from their stock shelf
///   for an instant manufacturer warranty credit ($45 + act * 15).
/// </summary>
public static class MarketEventsRules
{
    public static int Week(GameState s) => s.Day / 7;

    public static MarketBulletin Current(GameState s)
    {
        if (s.ActIndex < 1)
            return new(MarketKind.Normal, "STEADY TRADE WEEK", "Standard supplier pricing across the valley.");

        var rng = new DetRng(DetRng.Derive(s.Seed, $"market:{Week(s)}"));
        var kind = (MarketKind)rng.Range(0, 5);
        return kind switch
        {
            MarketKind.CopperSurplus => new(kind, "COPPER & GEAR SURPLUS", "20% off Sol's & Dunn's personal/fleet/room gear this week!"),
            MarketKind.SalvageDrop => new(kind, "AUCTION SALVAGE DROP", "+1 bonus broken salvage unit when buying bench stock!"),
            MarketKind.CommercialRush => new(kind, "COMMERCIAL ORDER RUSH", "+15% bonus payout on daily noticeboard errands!"),
            MarketKind.CountyFair => new(kind, "VALLEY COUNTY FAIR", "+15% bonus pavement pitch chance with town neighbours!"),
            _ => new(MarketKind.Normal, "STEADY TRADE WEEK", "Standard supplier pricing across the valley."),
        };
    }

    public static int GearDiscountPct(GameState s) =>
        Current(s).Kind == MarketKind.CopperSurplus ? 20 : 0;

    public static long AdjustedGearPrice(GameState s, long basePrice)
    {
        int disc = GearDiscountPct(s);
        return disc > 0 ? Math.Max(1, (basePrice * (100 - disc) + 50) / 100) : basePrice;
    }

    public static int BonusSalvageUnits(GameState s) =>
        Current(s).Kind == MarketKind.SalvageDrop ? 1 : 0;

    public static int PayoutBonusPct(GameState s) =>
        Current(s).Kind == MarketKind.CommercialRush ? 15 : 0;

    public static int PitchBonusPct(GameState s) =>
        Current(s).Kind == MarketKind.CountyFair ? 15 : 0;

    public static bool HasPendingWarranty(GameState s)
    {
        s.MarketEvents ??= new();
        return s.ActIndex >= 2 && !s.MarketEvents.WarrantyClaimedActs.Contains(s.ActIndex);
    }

    public static long WarrantyCreditAmount(GameState s) => 45 + s.ActIndex * 15L;

    public static (bool Ok, string Message) ClaimWarrantyBatch(GameState s)
    {
        s.MarketEvents ??= new();
        if (s.ActIndex < 2)
            return (false, "Supplier warranty batch credits begin in Act 2.");
        if (!HasPendingWarranty(s))
            return (false, "All recalled spare batches for this act have already been credited.");

        long credit = WarrantyCreditAmount(s);
        s.MarketEvents.WarrantyClaimedActs.Add(s.ActIndex);
        s.MarketEvents.WarrantyTotalClaimed++;
        s.Cash += credit;
        s.Emit(EventKind.Money,
            $"Warranty batch return approved by Brannock & Hale: +${credit} credit for Act {s.ActIndex} socket batch.",
            $"warranty-{s.ActIndex}");
        return (true, $"Claimed supplier warranty batch credit: +${credit}!");
    }
}
