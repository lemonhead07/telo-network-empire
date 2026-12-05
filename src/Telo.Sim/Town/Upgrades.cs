using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>
/// Old kit, houses (DP3, D72, D74; `DEPTH.md` R4, R6, R7). A line's modem climbs a ladder: the first modem (fitted with the
/// line), the 2400, the 14.4k, broadband (products with a <see cref="ProductDef.Generation"/>). A step arrives in your world when
/// its page is recalled or its project built, never by the year (early access spans about thirteen months of game time):
/// <list type="bullet">
/// <item>its calls come as a wave (<see cref="WaveDef"/>): the ones who ask first, then word of mouth along DP1's ties;</item>
/// <item>its kit is dear the day it arrives and cheaper every few weeks (<see cref="PriceFallDef"/>): early costs margin;</item>
/// <item>a house two steps behind grows restless: it rings about it, slips each week, and at the weekly check below
/// <see cref="LeavesUnder"/> it goes to NezTel: late costs customers.</item>
/// </list>
/// Pure, and its dice are its own (seeded per household and day), so the same seed gives the same waves whatever else happens.
/// </summary>
public static class Upgrades
{
    /// <summary>Steps behind the newest before a house grows restless (one behind is fine).</summary>
    public const int RestlessBehind = 2;
    /// <summary>Satisfaction a restless house loses each week.</summary>
    public const int RestlessWeekly = 3;
    /// <summary>At the weekly check a restless house below this goes to NezTel.</summary>
    public const int LeavesUnder = 40;
    /// <summary>Two behind counts once the newest step has been out this long: the news takes a month to get round.</summary>
    public const int RestlessAfterDays = 28;
    /// <summary>A restless house rings about it with this chance a day, on top of its wave.</summary>
    public const int RestlessRingPermille = 40;
    /// <summary>An upgrade visit to a restless house brings it back to at least this.</summary>
    public const int RestoredTo = 70;

    public static bool OnLadder(ProductDef p) => p.Generation > 0;

    /// <summary>The household's step: its newest ladder product, or 0 (the first modem, fitted with the line).</summary>
    public static int Step(ContentDb c, Customer cust) =>
        cust.Products.Select(id => c.Products.TryGetValue(id, out var p) ? p.Generation : 0).DefaultIfEmpty(0).Max();

    /// <summary>The ladder product the household has now (null: the first modem).</summary>
    public static ProductDef? Kit(ContentDb c, Customer cust) =>
        cust.Products.Select(id => c.Products.GetValueOrDefault(id)).OfType<ProductDef>().Where(OnLadder).MaxBy(p => p.Generation);

    /// <summary>The newest step on sale in your world, or null before the 2400 arrives.</summary>
    public static ProductDef? Newest(GameState s, ContentDb c) =>
        c.Products.Values.Where(p => OnLadder(p) && OrderRules.OnSale(s, p)).MaxBy(p => p.Generation);

    public static int Behind(GameState s, ContentDb c, Customer cust) => Math.Max(0, (Newest(s, c)?.Generation ?? 0) - Step(c, cust));

    /// <summary>Two steps behind, with the newest out a month: they ring about it, and slip each week until you upgrade them.</summary>
    public static bool Restless(GameState s, ContentDb c, Customer cust) =>
        Behind(s, c, cust) >= RestlessBehind && Newest(s, c) is { } top && s.Arrived.TryGetValue(top.Id, out int day) && s.Day - day >= RestlessAfterDays;

    /// <summary>Who is on the ladder: your live lines in houses you can reach (the far towns buy their kit in their own high street).</summary>
    public static IEnumerable<Customer> Homes(GameState s, ContentDb c) =>
        s.Customers.Where(x => x.Live && x.Installed && x.LotId is { } l && c.Lots.TryGetValue(l, out var lot) && lot.Kind == LotKind.House && !TownRules.FarTowns.Contains(lot.Site))
            .OrderBy(x => x.Id, StringComparer.Ordinal);

    /// <summary>What Sol charges you for it today (R7): its first day's cost, less a share every few weeks since it arrived, down to its floor.</summary>
    public static long Cost(GameState s, ProductDef p)
    {
        if (p.PriceFalls is not { } f || !s.Arrived.TryGetValue(p.Id, out int day)) return p.Cost;
        long cost = p.Cost;
        for (int i = 0, falls = Math.Max(0, s.Day - day) / f.EveryDays; i < falls && cost > f.Floor; i++)
            cost = Math.Max(f.Floor, cost * (1000 - f.Permille) / 1000);
        return cost;
    }

    /// <summary>Days until Sol's price next comes down, or null when it won't (no falls, or at its floor).</summary>
    public static int? NextFall(GameState s, ProductDef p)
    {
        if (p.PriceFalls is not { } f || !s.Arrived.TryGetValue(p.Id, out int day) || Cost(s, p) <= f.Floor) return null;
        return f.EveryDays - Math.Max(0, s.Day - day) % f.EveryDays;
    }

    /// <summary>Waiting on the answering machine or on the rail already: no second call.</summary>
    private static bool Pending(GameState s, Customer cust) => s.Orders.Any(o => o.CustomerId == cust.Id) || s.Calls.Any(o => o.CustomerId == cust.Id);

    /// <summary>
    /// Every morning: note any step that arrived, then the day's calls. A house that hasn't got the newest step rings with its
    /// wave's chance (the ones who ask first, then word of mouth: the share of the people it rings who have it), and a restless
    /// one more often. A call waits on the answering machine (<see cref="GameState.Calls"/>) until it is played.
    /// </summary>
    public static void Day(GameState s, ContentDb c)
    {
        foreach (var p in c.Products.Values.Where(p => OnLadder(p) && OrderRules.OnSale(s, p)).OrderBy(p => p.Generation))
            s.Arrived.TryAdd(p.Id, s.Day);
        if (Newest(s, c) is not { Wave: { } wave } top || !Onboarding.Reached(s, c, OnboardingStep.Free)) return;
        var homes = Homes(s, c).ToList();
        var upToDate = homes.Where(h => Step(c, h) >= top.Generation).Select(h => h.LotId!).ToHashSet();
        foreach (var cust in homes)
        {
            if (Step(c, cust) >= top.Generation || Pending(s, cust)) continue;
            // word of mouth: half from the people they ring (DP1's ties), half from the town at large, so it reaches everyone in the end
            var ties = Ties.Of(s, c, cust.LotId!);
            int town = 1000 * upToDate.Count / homes.Count, near = ties.Count == 0 ? town : 1000 * ties.Count(upToDate.Contains) / ties.Count;
            int chance = (top.Archetypes.Contains(cust.Archetype) ? wave.Ads : 0)
                         + wave.WordOfMouth * (town + near) / 2000
                         + (Restless(s, c, cust) ? RestlessRingPermille : 0);
            if (chance <= 0 || !new DetRng(DetRng.Derive(s.Seed, $"wave:{top.Id}:{cust.LotId}:{s.Day}")).ChancePermille(chance)) continue;
            s.Calls.Add(new Order { Id = s.NewId("order"), CustomerId = cust.Id, ProductId = top.Id, PlacedDay = s.Day });
            s.MessagesWaiting++;
        }
    }

    /// <summary>
    /// The weekly check: a restless house slips, and one that has slipped too far goes to NezTel, whose man had the new kit in
    /// his van. Returns who left.
    /// </summary>
    public static List<Customer> Week(GameState s, ContentDb c)
    {
        var left = new List<Customer>();
        if (Newest(s, c) is not { } top) return left;
        foreach (var cust in Homes(s, c).Where(x => Restless(s, c, x)).ToList())
        {
            cust.Satisfaction = Math.Max(0, cust.Satisfaction - RestlessWeekly);
            if (cust.Satisfaction >= LeavesUnder) continue;
            cust.Live = false;
            s.Orders.RemoveAll(o => o.CustomerId == cust.Id);
            s.Calls.RemoveAll(o => o.CustomerId == cust.Id);
            if (cust.LotId is { } lot) s.NezLots.Add(lot);
            s.Emit(EventKind.Defect, $"{cust.Name} went to NezTel: still on {KitName(c, cust)} with {ShortOf(top)} out, and NezTel's man had it in his van.", cust.LotId);
            left.Add(cust);
        }
        return left;
    }

    /// <summary>"the first modem", "a 2400 fast modem".</summary>
    public static string KitName(ContentDb c, Customer cust) => Kit(c, cust) is { } p ? ShortOf(p) : "the first modem";

    /// <summary>"a 2400", "broadband".</summary>
    public static string ShortOf(ProductDef p) => p.Short.Length > 0 ? p.Short : Telo.Sim.Core.Words.Mid(p.Name);

    /// <summary>How the household stands on the ladder, for the walker's line: "on a 2400, two behind". Empty before the 2400 arrives.</summary>
    public static string Standing(GameState s, ContentDb c, Customer cust)
    {
        if (Newest(s, c) is null) return "";
        string on = $"on {KitName(c, cust)}";
        return Behind(s, c, cust) switch { 0 => $"{on}, the newest", 1 => $"{on}, one behind", 2 => $"{on}, two behind", int n => $"{on}, {n} behind" };
    }

    /// <summary>
    /// Sol's price card in his window (DP3, prop shop.price-card): what he charges you today for each step on sale, newest first,
    /// and when the newest comes down next. Null before the 2400 arrives.
    /// </summary>
    public static string? PriceCard(GameState s, ContentDb c)
    {
        var steps = c.Products.Values.Where(p => OnLadder(p) && OrderRules.OnSale(s, p)).OrderByDescending(p => p.Generation).ToList();
        if (steps.Count == 0) return null;
        string lines = string.Join("\n", steps.Select(p => $"{p.Name}  ${Cost(s, p)}"));
        return NextFall(s, steps[0]) is { } days ? $"{lines}\n{(days <= 1 ? "less tomorrow" : days < 7 ? $"less in {days} days" : "less soon")}" : lines;
    }

    /// <summary>The morning a step arrives, a word that its wave is coming (PIP, once a step). Null on any other morning.</summary>
    public static string? Arriving(GameState s, ContentDb c)
    {
        if (Newest(s, c) is not { } top || s.Arrived.GetValueOrDefault(top.Id, -1) != s.Day || !Onboarding.Reached(s, c, OnboardingStep.Free)) return null;
        int behind = Homes(s, c).Count(x => Behind(s, c, x) >= RestlessBehind);
        return $"New at Sol's: {ShortOf(top)}, ${Cost(s, top)} to us and dear with it; it comes down every few weeks. The keen ones will ring first, then their friends."
               + (behind > 0 ? $" {behind} of our houses are two behind now: give them a month and they'll be less patient." : "");
    }
}
