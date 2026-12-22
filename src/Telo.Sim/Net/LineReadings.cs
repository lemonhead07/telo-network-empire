using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Net;

/// <summary>What a line reads on the test set (FIT1): its length, cable and loop resistance, and what's on it.</summary>
public sealed record LineReading(
    string Pair, double LengthM, CableDef Cable, int LoopOhms, bool Wet, bool Coil, bool BridgeTap, bool PairGain, int Ren)
{
    /// <summary>Insulation in megohms: a dry pair reads high, a wet one low.</summary>
    public double InsulationMOhm => Wet ? 0.3 : 50;
    public string Km => (LengthM / 1000).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>How a wrong fit shows: the line is slow, it drops out now and then, it won't sync at all, or the phones don't ring.</summary>
public enum FitEffect { Slow, Drops, NoSync, NoRing }

/// <summary>One way a box doesn't suit a line: the box's word, what happens, and why in the trade's words.</summary>
public sealed record Misfit(string Word, FitEffect Effect, string Why);

/// <summary>
/// Lines have readings, kit has a spec (FIT1, D79, `THE_CALENDAR.md` §4). Every line's reading is derived from what's built,
/// never saved: its length (the cable's run from the frame plus the house's way along the street), its cable (gauge and kind
/// from cables.json, so the loop resistance), and what's on it: a loading coil (a loaded cable, until the pair is de-loaded at
/// the pit), a bridge tap left from the party line (seeded on old paper cables), a pair gain unit (the last houses on a cable
/// short of pairs), a wet joint (SB2's wet pairs), and the ringer load of its phones. Each box in the catalogue says what it
/// needs (<see cref="CatalogueItemDef.Fits"/>); <see cref="Check"/> compares the two. A wrong fit is never a refusal: the job
/// is done and the line is slow, or a callback comes later (a latent defect), and a repair clears what it can.
/// </summary>
public static class LineReadings
{
    /// <summary>Bells on one line before none of them ring (the line's own phone counts one).</summary>
    public const int MaxRen = 4;
    /// <summary>A day's chance (permille) that an old paper pair still has a party line's bridge tap on it.</summary>
    public const int BridgeTapPermille = 200;
    /// <summary>Cutting a loading coil out of one pair and jointing it through, at the pit.</summary>
    public const int DeloadMinutes = 25;

    public static string Key(CableDef k, int pair) => SwitchRules.PairKey(k, pair);

    /// <summary>The customer's line as the test set reads it, or null for a line not on one of our cables (another exchange's).</summary>
    public static LineReading? For(GameState s, ContentDb c, Customer? cust, IEnumerable<string>? extraProducts = null)
    {
        if (SwitchRules.PairOf(s, c, cust) is not { } at || cust?.LotId is not { } lotId) return null;
        var k = at.Cable;
        string key = Key(k, at.Pair);
        double length = k.LengthM + AlongStreet(c, k, lotId);
        int idx = k.Lots.IndexOf(lotId);
        bool moved = s.Switch.PairMoves.ContainsKey(cust.Id);
        bool cleared = s.Cleared.Contains(key);
        bool wet = !cleared && SwitchRules.IsWet(s, k, at.Pair);
        bool coil = k.Loaded && !s.Deloaded.Contains(key);
        bool tap = !cleared && HasBridgeTap(s.Seed, k, at.Pair);
        bool gain = CapacityRules.IsOnPairGain(s, c, k, cust);
        int ren = 1 + cust.Products.Concat(extraProducts ?? Array.Empty<string>()).Sum(id => c.Catalogue.GetValueOrDefault(id)?.Ren ?? 0);
        return new LineReading(key, length, k, (int)Math.Round(length / 1000 * k.OhmsPerKm), wet, coil, tap, gain, ren);
    }

    /// <summary>The house's way along its street from the cable's first house: the walk between them, round the corners.</summary>
    public static double AlongStreet(ContentDb c, CableDef k, string lotId)
    {
        if (k.Lots.Count == 0 || !c.Lots.TryGetValue(lotId, out var lot) || !c.Lots.TryGetValue(k.Lots[0], out var first)) return 0;
        if (first.Site != lot.Site) return Math.Abs(lot.East) + Math.Abs(lot.South);
        return Math.Abs(lot.East - first.East) + Math.Abs(lot.South - first.South);
    }

    /// <summary>An old paper cable's pair may still carry the party line's bridge tap (seeded per pair; Main Street's were cleared long ago).</summary>
    public static bool HasBridgeTap(ulong seed, CableDef k, int pair) =>
        k.Kind == "paper" && k.Project is not null && new DetRng(DetRng.Derive(seed, $"tap:{k.Id}:{pair}")).ChancePermille(BridgeTapPermille);

    /// <summary>What's wrong with fitting this box to this line (empty: it suits it).</summary>
    public static List<Misfit> Check(LineReading r, CatalogueItemDef box)
    {
        var bad = new List<Misfit>();
        foreach (var w in box.Fits)
        {
            if (Under(w) is { } maxM && r.LengthM > maxM)
                bad.Add(new(w, FitEffect.Slow, $"the line's {r.Km} km and it wants under {(maxM / 1000).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}"));
            switch (w)
            {
                case "noPairGain" when r.PairGain: bad.Add(new(w, FitEffect.Slow, "the line's on a pair gain unit")); break;
                case "dry" when r.Wet: bad.Add(new(w, FitEffect.Drops, "the pair's wet: it drops out when it rains")); break;
                case "noBridgeTap" when r.BridgeTap:
                    bad.Add(new(w, box.Fits.Contains("noLoadCoil") ? FitEffect.NoSync : FitEffect.Drops, "a bridge tap from the old party line is still on the pair")); break;
                case "noLoadCoil" when r.Coil: bad.Add(new(w, FitEffect.NoSync, "a loading coil in the pit: it won't sync through one")); break;
                case "quiet" when r.Wet || r.BridgeTap: bad.Add(new(w, FitEffect.Drops, r.Wet ? "the pair crackles: it's wet" : "a bridge tap makes the line noisy")); break;
            }
        }
        if (box.Ren > 0 && r.Ren > MaxRen) bad.Add(new("ren", FitEffect.NoRing, $"{r.Ren} bells on one line: none of them ring"));
        return bad;
    }

    /// <summary>"under2500m" → 2500, "under3km" → 3000; anything else null.</summary>
    public static double? Under(string word)
    {
        if (!word.StartsWith("under")) return null;
        string n = word[5..];
        if (n.EndsWith("km") && double.TryParse(n[..^2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var km)) return km * 1000;
        if (n.EndsWith("m") && double.TryParse(n[..^1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var m)) return m;
        return null;
    }

    /// <summary>The fit of an order's box on its customer's line, counting the box's own bells (empty: it suits, or there's no reading).</summary>
    public static List<Misfit> CheckOrder(GameState s, ContentDb c, Customer cust, ProductDef p) =>
        Stock.Box(c, p) is { } box && For(s, c, cust, new[] { p.Id }) is { } r ? Check(r, box) : new();

    /// <summary>A loaded pair in use whose coil is still in: the pit's next pair to cut (an order waiting on it first).</summary>
    public static Customer? NextToDeload(GameState s, ContentDb c, CableDef k)
    {
        if (!k.Loaded) return null;
        var on = s.Customers.Where(x => x.Live && For(s, c, x) is { Coil: true } r && r.Cable.Id == k.Id).ToList();
        return on.FirstOrDefault(x => s.Orders.Any(o => o.CustomerId == x.Id && c.Products.TryGetValue(o.ProductId, out var p) && Stock.Box(c, p) is { } b && b.Fits.Contains("noLoadCoil")))
               ?? on.FirstOrDefault();
    }

    /// <summary>An order waiting on a box that won't sync through a coil, for a line that has one: de-load it first.</summary>
    public static Customer? WantsDeload(GameState s, ContentDb c) =>
        s.Orders.Where(o => c.Products.TryGetValue(o.ProductId, out var p) && Stock.Box(c, p) is { } b && b.Fits.Contains("noLoadCoil"))
            .Select(o => s.Customers.FirstOrDefault(x => x.Id == o.CustomerId)).FirstOrDefault(x => x is not null && For(s, c, x) is { Coil: true });

    /// <summary>Cut the coil out of the customer's pair at its pit and joint it through: the line reads unloaded from now on.</summary>
    public static bool Deload(GameState s, ContentDb c, Customer cust)
    {
        if (For(s, c, cust) is not { Coil: true } r) return false;
        s.Deloaded.Add(r.Pair);
        return true;
    }

    /// <summary>A repair at the house clears what it can on the pair: the bridge tap cut off, the wet joint remade, a coil taken out.</summary>
    public static void Clear(GameState s, ContentDb c, Customer cust)
    {
        if (For(s, c, cust) is not { } r) return;
        if ((r.Wet || r.BridgeTap) && !s.Cleared.Contains(r.Pair)) s.Cleared.Add(r.Pair);
        if (r.Coil) s.Deloaded.Add(r.Pair);
    }

    /// <summary>A wrong fit's fault, mended: the technician cleared the pair while there (call before the fault is closed).</summary>
    public static void Mended(GameState s, ContentDb c, string faultId)
    {
        if (s.Faults.FirstOrDefault(f => f.Id == faultId) is { Source: FitSource } f && s.Customers.FirstOrDefault(x => x.Id == f.CustomerId) is { } cust)
            Clear(s, c, cust);
    }
    /// <summary>The source of a defect from a wrong fit.</summary>
    public const string FitSource = "fit";

    /// <summary>The cable's tag on the frame: what it is and its ohms a kilometre.</summary>
    public static string Tag(CableDef k) =>
        $"{k.Code} {k.Gauge.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture)} mm {k.Kind} {k.OhmsPerKm} Ω/km{(k.Loaded ? " LOADED" : "")}";

    /// <summary>The test set's reading in words, as it shows on the meter.</summary>
    public static string Words(LineReading r)
    {
        var on = new List<string>();
        if (r.Coil) on.Add("a loading coil");
        if (r.BridgeTap) on.Add("a bridge tap");
        if (r.PairGain) on.Add("pair gain");
        if (r.Wet) on.Add("wet");
        return $"{r.Km} km, {r.LoopOhms} Ω loop, {(r.Wet ? "insulation LOW" : "insulation good")}{(on.Count > 0 ? ": " + string.Join(", ", on) : ", clean")}; {r.Ren} REN";
    }

    /// <summary>RICH1: Portable butt-in test set readout when clipped onto a live subscriber's lead-in/socket in the street.</summary>
    public static string FieldTestReport(GameState s, ContentDb c, string lotId)
    {
        var cust = TownRules.CustomerAt(s, lotId);
        if (cust is null || !cust.Live) return "Test set: no live TELO pair terminated here.";
        if (For(s, c, cust) is not { } r) return $"Test set ({cust.Name}): remote exchange line — loop OK.";

        string line = $"TEST [{r.Cable.Code} {r.Pair}]: {Words(r)}";
        if (s.StreetFault is { } sf && sf.CableId == r.Cable.Id && StreetFaults.IsDead(s, c, cust))
        {
            double distM = StreetFaults.PitM(c, r.Cable, sf.Terminal);
            string pit = StreetFaults.PitName(r.Cable, sf.Terminal);
            line += GearRules.Has(s, "gear.tdr")
                ? $"\nFAULT: {StreetFaults.KindTitle(sf.Kind)} — TDR echo {distM:0} m ±2 m ({pit})"
                : $"\nFAULT: {StreetFaults.KindTitle(sf.Kind)} on street cable ({StreetFaults.KindCode(sf.Kind)})";
        }
        else if (TownRules.FaultAt(s, lotId) is { } hf)
        {
            line += $"\nHOUSE FAULT: {hf.Text}";
        }
        return line;
    }
}
