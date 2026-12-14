using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>
/// The catalogue and its shops (CAL1, D79, `docs/THE_CALENDAR.md` §3, §5). About ninety dated things (catalogue.json) arrive
/// with the world year and go when they stop being made. Sol's has a shelf of each thing he sells: a few boxes, filled again on
/// Monday mornings, and when one sells out he orders it in (back in <see cref="SolOrdersDays"/> days). The town buys its own
/// telephones and gadgets off the same shelves, so you see them run down. The trade catalogue on your desk sells by post: you
/// pay when you order, the parcel is on your step days later. What you buy goes in the van (<see cref="GameState.Boxes"/>; the
/// line's modem stays <see cref="GameState.Modems"/>), and a customer's order is fitted from its box. On the first of each
/// month the trade magazine lands on the mat with what's new.
/// Scarcity comes four ways here: not arrived yet, sold out until the shelf is filled, on order, and gone.
/// </summary>
public static class Stock
{
    /// <summary>The line's modem: one goes into every new customer's house.</summary>
    public const string ModemId = "kit-modem";
    /// <summary>A shelf Sol sells out of is back this many days later (he rings his supplier), or on Monday if that's sooner.</summary>
    public const int SolOrdersDays = 4;
    /// <summary>Taking a box off the shelf and paying at the counter.</summary>
    public const int BuyMinutes = 3;
    /// <summary>A day's chance (permille) that the town buys one of a thing on Sol's shelf.</summary>
    public const int TownBuysPermille = 220;

    public static CatalogueItemDef? Item(ContentDb c, string id) => c.Catalogue.GetValueOrDefault(id);
    /// <summary>The box an order is fitted from: the catalogue item with its product's id (none in a bare test setup).</summary>
    public static CatalogueItemDef? Box(ContentDb c, ProductDef p) => c.Catalogue.GetValueOrDefault(p.Id);

    public static bool Arrived(GameState s, CatalogueItemDef i) => s.WorldYear >= i.Arrives;
    /// <summary>No longer made: what's left on a shelf is the last of it.</summary>
    public static bool Gone(GameState s, CatalogueItemDef i) => i.Goes > 0 && s.WorldYear >= i.Goes;

    /// <summary>
    /// Someone sells it to you now. A step on the modem ladder is in the shops the day it arrives in your world (DP3: its page or
    /// project), whatever the year; anything else from its year. Never what's for the town.
    /// </summary>
    public static bool Sold(GameState s, ContentDb c, CatalogueItemDef i) =>
        i.Store is not null && !i.Town && (c.Products.TryGetValue(i.Id, out var p) && Upgrades.OnLadder(p) ? OrderRules.OnSaleNow(s, p) : Arrived(s, i));

    /// <summary>On a shelf you can see (Sol's, the Yard): sold to you or to the town, arrived, and not gone with the shelf empty.</summary>
    public static bool OnShelf(GameState s, ContentDb c, CatalogueItemDef i) =>
        i.Store is Store.Sols or Store.Yard && (i.Town ? Arrived(s, i) : Sold(s, c, i)) && (!Gone(s, i) || Count(s, c, i) > 0);

    /// <summary>Boxes on its shelf now. A shelf nobody has bought from since it was filled is full.</summary>
    public static int Count(GameState s, ContentDb c, CatalogueItemDef i) =>
        i.Store is not (Store.Sols or Store.Yard) || !(i.Town ? Arrived(s, i) : Sold(s, c, i)) ? 0
        : s.Shelf.TryGetValue(i.Id, out var n) ? n : Gone(s, i) ? 0 : i.Stock;

    /// <summary>Today's price: a step on the modem ladder is dear the day it arrives and cheaper every few weeks (DP3).</summary>
    public static long Price(GameState s, ContentDb c, CatalogueItemDef i) =>
        c.Products.TryGetValue(i.Id, out var p) && Upgrades.OnLadder(p) ? Upgrades.Cost(s, p) : i.Price;

    /// <summary>Boxes of it in the van.</summary>
    public static int Have(GameState s, string id) => id == ModemId ? s.Modems : s.Boxes.GetValueOrDefault(id);
    /// <summary>The order's box is in the van (an order with no box in the catalogue needs none).</summary>
    public static bool HaveFor(GameState s, ContentDb c, ProductDef p) => Box(c, p) is not { } b || Have(s, b.Id) > 0;

    /// <summary>Parcels on their way, of this item.</summary>
    public static int Coming(GameState s, string id) => s.Parcels.Where(x => x.ItemId == id && x.Day > s.Day).Sum(x => x.Count);
    /// <summary>Parcels on your step, waiting to be brought in.</summary>
    public static IEnumerable<Parcel> OnStep(GameState s) => s.Parcels.Where(x => x.Day <= s.Day);

    /// <summary>Orders waiting for this box that you have no box for yet, after what's in the van and what's in the post.</summary>
    public static int Wanted(GameState s, ContentDb c, string id) =>
        Math.Max(0, s.Orders.Count(o => o.ProductId == id) - Have(s, id) - Coming(s, id) - OnStep(s).Where(x => x.ItemId == id).Sum(x => x.Count));

    /// <summary>When the shelf is filled again: Monday, or sooner when Sol has rung for more.</summary>
    public static int RestockDay(GameState s, CatalogueItemDef i)
    {
        int d = s.Day + 1;
        while (Clock.Weekday(d) != DayOfWeek.Monday) d++;
        return s.SolOrdered.TryGetValue(i.Id, out var back) ? Math.Min(back, d) : d;
    }

    /// <summary>Why you can't take one off the shelf now (null: you can). Opening hours are the door's business.</summary>
    public static string? CantBuy(GameState s, ContentDb c, CatalogueItemDef i)
    {
        if (i.Town) return "the town buys these; nobody's asked you to fit one";
        if (!Sold(s, c, i)) return Arrived(s, i) ? "not sold here yet" : $"not made until {i.Arrives}";
        if (i.Store is Store.Post) return "it comes by post: order it from the trade catalogue on your desk";
        if (Count(s, c, i) <= 0) return $"sold out until {Clock.Weekday(RestockDay(s, i))}";
        long price = Price(s, c, i);
        return s.Cash < price ? $"${price}; you have ${s.Cash}" : null;
    }

    /// <summary>Take one off the shelf and pay at the counter: it goes in the van. A shelf left empty, Sol orders more of.</summary>
    public static bool Buy(GameState s, ContentDb c, string id)
    {
        if (Item(c, id) is not { } i || CantBuy(s, c, i) is not null) return false;
        s.Cash -= Price(s, c, i);
        Take(s, c, i);
        if (id == ModemId) s.Modems++;
        else s.Boxes[id] = s.Boxes.GetValueOrDefault(id) + 1;
        return true;
    }

    private static void Take(GameState s, ContentDb c, CatalogueItemDef i)
    {
        int left = Count(s, c, i) - 1;
        s.Shelf[i.Id] = left;
        if (left == 0 && !Gone(s, i)) s.SolOrdered[i.Id] = s.Day + SolOrdersDays;
    }

    /// <summary>Why the trade catalogue won't take an order for it (null: it will).</summary>
    public static string? CantPost(GameState s, ContentDb c, CatalogueItemDef i, int count)
    {
        if (i.Store is not Store.Post || !Sold(s, c, i)) return "not in this year's catalogue";
        if (Gone(s, i)) return "no longer made";
        long price = Price(s, c, i) * count;
        return s.Cash < price ? $"${price}; you have ${s.Cash}" : null;
    }

    /// <summary>Fill in the order form and post it: paid now, a parcel on your step in its lead days (never on a Sunday).</summary>
    public static Parcel? Post(GameState s, ContentDb c, string id, int count = 1)
    {
        if (count < 1 || Item(c, id) is not { } i || CantPost(s, c, i, count) is not null) return null;
        s.Cash -= Price(s, c, i) * count;
        int day = s.Day + i.LeadDays;
        while (Clock.Weekday(day) == DayOfWeek.Sunday) day++;
        var parcel = new Parcel { ItemId = id, Count = count, Day = day };
        s.Parcels.Add(parcel);
        return parcel;
    }

    /// <summary>Bring in what's on the step: into the van. Returns how many boxes.</summary>
    public static int TakeIn(GameState s)
    {
        int n = 0;
        foreach (var p in OnStep(s).ToList())
        {
            s.Parcels.Remove(p);
            if (p.ItemId == ModemId) s.Modems += p.Count;
            else s.Boxes[p.ItemId] = s.Boxes.GetValueOrDefault(p.ItemId) + p.Count;
            n += p.Count;
        }
        return n;
    }

    /// <summary>The order is fitted: its box comes out of the van.</summary>
    public static void Use(GameState s, ContentDb c, ProductDef p)
    {
        if (Box(c, p) is not { } b || Have(s, b.Id) <= 0) return;
        if (b.Id == ModemId) s.Modems--;
        else if (--s.Boxes[b.Id] == 0) s.Boxes.Remove(b.Id);
    }

    /// <summary>
    /// Each morning: Monday fills Sol's shelves (not with what's no longer made), a shelf he rang for comes in, the last boxes
    /// of something just gone stay, the town buys a few things, and on the first of the month the trade magazine lands.
    /// </summary>
    public static void Morning(GameState s, ContentDb c)
    {
        if (c.Catalogue.Count == 0) return;
        bool monday = Clock.Weekday(s.Day) == DayOfWeek.Monday;
        foreach (var i in c.Catalogue.Values.Where(i => i.Store is Store.Sols or Store.Yard))
        {
            if (Gone(s, i)) { if (!s.Shelf.ContainsKey(i.Id) && Arrived(s, i)) s.Shelf[i.Id] = 0; s.SolOrdered.Remove(i.Id); continue; }
            bool back = s.SolOrdered.TryGetValue(i.Id, out var d) && d <= s.Day;
            if (monday || back) { s.Shelf.Remove(i.Id); s.SolOrdered.Remove(i.Id); }
        }
        if (Clock.Weekday(s.Day) != DayOfWeek.Sunday)
            foreach (var i in c.Catalogue.Values.Where(i => i.Town && OnShelf(s, c, i) && Count(s, c, i) > 0).OrderBy(i => i.Id, StringComparer.Ordinal))
                if (new DetRng(DetRng.Derive(s.Seed, $"shelf:{i.Id}:{s.Day}")).ChancePermille(TownBuysPermille)) Take(s, c, i);
        if (new GameDate(s.Day).IsFirstOfMonth) Magazine(s, c);
    }

    /// <summary>
    /// The trade magazine for this month: what has come into the world since the last issue, and what's going this year. Read
    /// or not, it lies on the mat until next month's.
    /// </summary>
    public static void Magazine(GameState s, ContentDb c)
    {
        var fresh = c.Catalogue.Values.Where(i => Arrived(s, i) && !s.Known.Contains(i.Id)).OrderBy(i => i.Arrives).ThenBy(i => i.Id, StringComparer.Ordinal).ToList();
        foreach (var i in fresh) s.Known.Add(i.Id);
        s.Magazine = new Issue
        {
            Day = s.Day, Year = s.WorldYear, Number = (s.Magazine?.Number ?? 0) + 1, New = fresh.Select(i => i.Id).ToList(),
            Going = c.Catalogue.Values.Where(i => i.Goes == s.WorldYear + 1 && Arrived(s, i)).Select(i => i.Id).OrderBy(x => x, StringComparer.Ordinal).ToList(),
        };
    }

    /// <summary>What a new game already knows: everything made in its first year (the first issue brings only what's new since).</summary>
    public static void Start(GameState s, ContentDb c)
    {
        s.Known.Clear();
        s.Known.AddRange(c.Catalogue.Values.Where(i => Arrived(s, i)).Select(i => i.Id).OrderBy(x => x, StringComparer.Ordinal));
    }
}
