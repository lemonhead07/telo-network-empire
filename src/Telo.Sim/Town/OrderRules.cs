using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Minigames.OddJob;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>
/// The catalogue: things an existing subscriber can order besides the line itself (see content/products.json).
/// Each order is a short hands-on visit with its own steps and kit, pays a price today and sometimes a little more
/// every month, and some change how that household uses the Board. New pages in the Almanac add new things to sell.
/// </summary>
public static class OrderRules
{
    public const int ExpiresAfterDays = 10;

    /// <summary>
    /// On sale in your world: its act, page and project, and (CAL1) its box made by now. A step on the modem ladder ignores the
    /// year: it arrives when its page or project does (DP3).
    /// </summary>
    public static bool OnSale(GameState s, ProductDef p, ContentDb? c = null) =>
        OnSaleNow(s, p) && (c is null || Upgrades.OnLadder(p) || Stock.Box(c, p) is not { } box || Stock.Arrived(s, box));

    /// <summary>Its act, page and project allow it (the year aside).</summary>
    public static bool OnSaleNow(GameState s, ProductDef p) =>
        s.ActIndex >= p.RequiresAct && (p.RequiresEntry is null || s.Entries.GetValueOrDefault(p.RequiresEntry) is EntryStatus.Recalled or EntryStatus.Drifting)
        && (p.RequiresProject is null || s.ProjectsDone.Contains(p.RequiresProject));

    /// <summary>What this customer could still be sold by a call out of the blue. Steps on the modem ladder come in waves instead (<see cref="Upgrades"/>).</summary>
    public static IEnumerable<ProductDef> Sellable(GameState s, ContentDb c, Customer cust) =>
        c.Products.Values.Where(p => !Upgrades.OnLadder(p) && OnSale(s, p, c) && !cust.Products.Contains(p.Id) && (p.Archetypes.Count == 0 || p.Archetypes.Contains(cust.Archetype))
                                     && (p.Group is null || !cust.Products.Any(h => c.Products.TryGetValue(h, out var hp) && hp.Group == p.Group))
                                     && (!p.RingerLoad || Net.LineReadings.For(s, c, cust) is { Ren: >= Net.LineReadings.MaxRen })).OrderBy(p => p.Id, StringComparer.Ordinal);

    public static Order? OrderAt(GameState s, string lotId) =>
        TownRules.CustomerAt(s, lotId) is { } cust ? s.Orders.FirstOrDefault(o => o.CustomerId == cust.Id) : null;

    /// <summary>
    /// A subscriber rings to order something. Only people whose line is live, who live somewhere you can go indoors, and who aren't
    /// already waiting. Not from the far towns (EA3a): nobody drives an hour and a half for a $30 extension, so they buy their extras
    /// in their own high street, as they get their odd jobs done by their own handymen.
    /// </summary>
    /// <summary>Your subscribers who could ring to order something: a house in reach, nothing on order, something they don't have yet.</summary>
    public static IEnumerable<Customer> Buyers(GameState s, ContentDb c) =>
        s.Customers.Where(x => x.Live && x.Installed && x.LotId is not null && c.Lots.TryGetValue(x.LotId, out var lot) && lot.Kind == LotKind.House && !TownRules.FarTowns.Contains(lot.Site)
                               && s.Orders.All(o => o.CustomerId != x.Id) && s.Calls.All(o => o.CustomerId != x.Id) && Sellable(s, c, x).Any()).OrderBy(x => x.Id, StringComparer.Ordinal);

    public static Order? Offer(GameState s, ContentDb c, DetRng rng)
    {
        var buyers = Buyers(s, c).ToList();
        if (buyers.Count == 0) return null;
        var cust = buyers[rng.Next(buyers.Count)];
        var wants = Sellable(s, c, cust).ToList();
        var product = wants[rng.Next(wants.Count)];
        var order = new Order { Id = s.NewId("order"), CustomerId = cust.Id, ProductId = product.Id, PlacedDay = s.Day };
        s.Orders.Add(order);
        s.Emit(EventKind.Info, $"{cust.Name} rings: \"{product.Pitch}\" {product.Name}, ${product.Price}.", cust.LotId);
        return order;
    }

    /// <summary>
    /// Play the oldest upgrade call on the answering machine (DP3): it goes on the rail as an order, its ten days counted from
    /// now. A house two steps behind says so. Null when there is none.
    /// </summary>
    public static Order? Hear(GameState s, ContentDb c)
    {
        if (s.Calls.Count == 0) return null;
        var call = s.Calls[0];
        s.Calls.RemoveAt(0);
        if (s.Customers.FirstOrDefault(x => x.Id == call.CustomerId) is not { Live: true } cust || !c.Products.TryGetValue(call.ProductId, out var p)) return null;
        call.PlacedDay = s.Day;
        s.Orders.Add(call);
        string pitch = Upgrades.Restless(s, c, cust) && p.RestlessPitch.Length > 0 ? p.RestlessPitch : p.Pitch;
        s.Emit(EventKind.Info, $"{cust.Name} rings: \"{pitch}\" {p.Name}, ${p.Price}.", cust.LotId);
        return call;
    }

    /// <param name="s">The game, for a step done on every socket (DP3): the house's main socket and one for each extension or second line.</param>
    public static OddJobTask NewTask(ContentDb c, Order order, GameState? s = null)
    {
        var p = c.Products[order.ProductId];
        var cust = s?.Customers.FirstOrDefault(x => x.Id == order.CustomerId);
        int sockets = Sockets(c, cust);
        var steps = p.Steps.Select(st => new OddStepDef(st.Verb, st.PerSocket ? st.Clicks * sockets : st.Clicks,
            st.PerSocket ? st.Minutes * sockets : st.Minutes, st.Needs.Aggregate(Tools.None, (a, b) => a | b))).ToList();
        // IN1: only the pair in use was wired at the box, so a new socket starts up the ladder at the junction box
        if (p.Sockets > 0 && cust is { OnePairOnly: true }) steps.Insert(0, new OddStepDef(SpareVerb, 1, SpareMinutes, Tools.Ladder | Tools.Toolbox));
        return new OddJobTask(order.Id, p.Name, 1, steps);
    }

    /// <summary>The visit to the junction box an extension or second line needs where the spare pair wasn't wired (IN1).</summary>
    public const string SpareVerb = "Up the ladder to the junction box: wire the spare pair";
    public const int SpareMinutes = 15;

    /// <summary>Phone sockets in the house: the main one, and one for each extension or second line fitted.</summary>
    public static int Sockets(ContentDb c, Customer? cust) =>
        1 + (cust?.Products.Sum(id => c.Products.TryGetValue(id, out var p) ? p.Sockets : 0) ?? 0);

    /// <summary>Fitted and handed over. A bodge is paid for today and comes back as a fault.</summary>
    public static bool Complete(GameState s, ContentDb c, DetRng rng, string orderId, bool bodged)
    {
        var order = s.Orders.FirstOrDefault(o => o.Id == orderId);
        if (order is null || s.Customers.FirstOrDefault(x => x.Id == order.CustomerId) is not { } cust) return false;
        var p = c.Products[order.ProductId];
        var misfits = Net.LineReadings.CheckOrder(s, c, cust, p);   // FIT1: the box's spec against the line, before it goes on
        bool portFull = Net.CapacityRules.WouldOverflowPort(s, c, p);   // NET1: exchange port bank full
        s.Orders.Remove(order);
        // the box was paid for at Sol's or by post (CAL1); a product with no box in the catalogue (a bare test) is Sol's bill, as before
        long cost = Stock.Box(c, p) is null ? Upgrades.Cost(s, p) : 0;
        Stock.Use(s, c, p);
        s.Cash += p.Price - cost;
        // a step on the modem ladder replaces the one below: its monthly extra instead of the old one's
        long more = p.MonthlyExtra - (Upgrades.OnLadder(p) ? Upgrades.Kit(c, cust)?.MonthlyExtra ?? 0 : 0);
        bool restless = Upgrades.OnLadder(p) && Upgrades.Restless(s, c, cust);
        cust.MonthlyFee += more;
        cust.Products.Add(p.Id);
        if (p.Sockets > 0) cust.OnePairOnly = false;   // the spare pair is wired now (IN1)
        s.OrdersDone++;
        if (bodged)
            s.Defects.Add(new LatentDefect { Id = s.NewId("defect"), SurfaceDay = s.Day + rng.Range(5, 30), Source = "order", CustomerId = cust.Id, Text = p.BodgeDefect });
        else cust.Satisfaction = Math.Min(100, Math.Max(cust.Satisfaction + (misfits.Count > 0 || portFull ? -5 : 5), restless ? Upgrades.RestoredTo : 0));
        // a wrong fit shows later (FIT1): a slow line is only slow; a line that drops, won't sync or won't ring is a callback
        if (misfits.FirstOrDefault(m => m.Effect != Net.FitEffect.Slow) is { } worst && !bodged)
            s.Defects.Add(new LatentDefect
            {
                Id = s.NewId("defect"), Kind = DefectKind.Hidden, Source = Net.LineReadings.FitSource, CustomerId = cust.Id,
                SurfaceDay = s.Day + (worst.Effect == Net.FitEffect.Drops ? rng.Range(5, 20) : rng.Range(1, 4)),
                Text = $"{Telo.Sim.Core.Words.Mid(p.Name)} {Effect(worst.Effect)}: {worst.Why}",
            });
        long margin = p.Price - cost;
        string paid = Stock.Box(c, p) is null ? (margin >= 0 ? $"${margin} after Sol's bill" : $"${-margin} out of pocket after Sol's bill") : $"${p.Price} for the job";
        var slows = misfits.Where(m => m.Effect == Net.FitEffect.Slow).Select(m => m.Why).ToList();
        string slow = slows.Count > 0 ? $" It connects slow: {string.Join(" and ", slows)}." : "";
        string portMsg = portFull && Net.CapacityRules.PortFor(p) is { } pk ? $" No free {Net.CapacityRules.Specs[pk].Name} port at the exchange: fit a {Net.CapacityRules.Specs[pk].CardName}." : "";
        s.Emit(EventKind.Money, $"{p.Name} fitted at {PeopleRules.WhereAt(c, cust)}: {paid}{(more > 0 ? $", and ${more} more a month" : "")}.{slow}{portMsg}", cust.LotId);
        return true;
    }

    private static string Effect(Net.FitEffect e) => e switch
    {
        Net.FitEffect.Drops => "keeps dropping out",
        Net.FitEffect.NoSync => "won't sync",
        Net.FitEffect.NoRing => "and the phones don't ring",
        _ => "is slow",
    };

    public static void Tick(GameState s, ContentDb c)
    {
        foreach (var o in s.Orders.Where(o => s.Day - o.PlacedDay > ExpiresAfterDays).ToList())
        {
            s.Orders.Remove(o);
            if (s.Customers.FirstOrDefault(x => x.Id == o.CustomerId) is not { } cust) continue;
            cust.Satisfaction = Math.Max(0, cust.Satisfaction - 3);
            var p = c.Products[o.ProductId];
            s.Emit(EventKind.Info, Upgrades.OnLadder(p)
                ? $"{cust.Name} gave up waiting for their {Telo.Sim.Core.Words.Mid(p.Name)}. They'll ring again, and they won't be pleased."
                : $"{cust.Name} stopped waiting and got their {Telo.Sim.Core.Words.Mid(p.Name)} from the national phone monopoly.", cust.LotId);
        }
    }
}
