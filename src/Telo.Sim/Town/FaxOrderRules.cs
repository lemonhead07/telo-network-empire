using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>Persistent state for RICH6 Desk Fax Remote Courier Orders (v60).</summary>
public sealed class FaxOrderState
{
    public int TotalOrders { get; set; }
    public int LastOrderDay { get; set; } = -1;
}

public sealed record FaxQuote(
    bool Available,
    string Reason,
    int ModemsToAdd,
    bool TopUpFuel,
    long UnitPrice,
    long CourierFee,
    long TotalCost);

/// <summary>
/// Pure simulation rules for ordering van restocks remotely by 1985 Thermal Desk Fax (RICH6, saves v60).
/// Opens at Act 2+ (or God Mode), once per day (unless God Mode), charging current-era modem trade price
/// plus optional $8 jerrycan fuel top-up and $12 courier dispatch fee.
/// </summary>
public static class FaxOrderRules
{
    public const int MinAct = 2;
    public const int TargetModems = 3;
    public const int SparePackSize = 2;
    public const long FallbackModemPrice = 35;
    public const long FuelTopUpCost = 8;
    public const long CourierFee = 12;

    public static FaxQuote Quote(GameState s, ContentDb c)
    {
        bool god = DifficultyRules.IsGod(s);
        if (s.ActIndex < MinAct && !god)
            return new FaxQuote(false, $"Courier fax desk opens in Act {MinAct}.", 0, false, 0, CourierFee, 0);

        s.FaxOrders ??= new();
        if (!god && s.FaxOrders.LastOrderDay == s.Day)
            return new FaxQuote(false, "Already dispatched a fax courier today — try again tomorrow.", 0, false, 0, CourierFee, 0);

        int modemsNeeded = s.Modems < TargetModems ? TargetModems - s.Modems : SparePackSize;
        bool needFuel = s.Gear is not null && s.Gear.Fuel < 50f;
        long unitPrice = Stock.Item(c, Stock.ModemId) is { } item ? Stock.Price(s, c, item) : FallbackModemPrice;
        long total = god ? 0 : modemsNeeded * unitPrice + (needFuel ? FuelTopUpCost : 0) + CourierFee;

        return new FaxQuote(true, "", modemsNeeded, needFuel, unitPrice, god ? 0 : CourierFee, total);
    }

    public static (bool Ok, string Message) OrderRestock(GameState s, ContentDb c)
    {
        var q = Quote(s, c);
        if (!q.Available) return (false, q.Reason);
        if (s.Cash < q.TotalCost)
            return (false, $"Need ${q.TotalCost} for fax courier (+{q.ModemsToAdd} modems{(q.TopUpFuel ? " + fuel" : "")}).");

        s.FaxOrders ??= new();
        s.Cash -= q.TotalCost;
        s.Modems += q.ModemsToAdd;
        if (q.TopUpFuel && s.Gear is not null)
            s.Gear.Fuel = MathF.Min(100f, s.Gear.Fuel + 50f);
        s.FaxOrders.TotalOrders++;
        s.FaxOrders.LastOrderDay = s.Day;

        string fuelNote = q.TopUpFuel ? " + 50% jerrycan fuel" : "";
        string msg = q.TotalCost == 0
            ? $"Fax courier dispatched (free): +{q.ModemsToAdd} modems{fuelNote} loaded on the van."
            : $"Fax courier dispatched (${q.TotalCost}): +{q.ModemsToAdd} modems{fuelNote} (incl. ${q.CourierFee} courier).";
        s.Emit(EventKind.Info, msg, "fax-courier");
        return (true, msg);
    }
}
