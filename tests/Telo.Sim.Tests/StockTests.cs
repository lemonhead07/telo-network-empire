using Telo.Sim.Content;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>CAL1: things arrive with the world year, shelves run out and fill again, the post brings parcels, and it all saves.</summary>
public class StockTests
{
    private static int NextMonday(int day) { while (Clock.Weekday(day) != DayOfWeek.Monday) day++; return day; }

    [Fact]
    public void Things_arrive_with_the_year_sell_out_and_come_back_on_Monday_or_when_Sol_rings()
    {
        var sim = TestContent.NewGame();
        var s = sim.State; var c = sim.Content;
        s.Cash = 10_000;
        // not made yet: the fax is a 1986 thing, and orders for it don't come before then either
        var fax = Stock.Item(c, "prod-fax")!;
        Assert.False(Stock.Sold(s, c, fax));
        Assert.False(OrderRules.OnSale(s, c.Products["prod-fax"], c));
        s.WorldYear = 1986;
        Assert.True(Stock.Sold(s, c, fax));
        s.WorldYear = 1983;

        // a shelf of extension kits: buy them all; the last one sends Sol to the phone
        var ext = Stock.Item(c, "prod-extension")!;
        s.Day = NextMonday(s.Day) + 1;   // a Tuesday
        int full = Stock.Count(s, c, ext);
        Assert.Equal(ext.Stock, full);
        for (int i = 0; i < full; i++) Assert.True(Stock.Buy(s, c, ext.Id));
        Assert.Equal(full, Stock.Have(s, ext.Id));
        Assert.Equal(0, Stock.Count(s, c, ext));
        Assert.False(Stock.Buy(s, c, ext.Id));
        Assert.StartsWith("sold out until", Stock.CantBuy(s, c, ext));
        // he rang for more: four days on, or the Monday, whichever is first
        int back = Stock.RestockDay(s, ext);
        Assert.Equal(Math.Min(s.Day + Stock.SolOrdersDays, NextMonday(s.Day + 1)), back);
        while (s.Day < back - 1) { sim.AdvanceDay(); Assert.Equal(0, Stock.Count(s, c, ext)); }
        sim.AdvanceDay();
        Assert.Equal(ext.Stock, Stock.Count(s, c, ext));

        // the town buys its own telephones off his shelf: over a fortnight some go, and Monday fills it again
        var phones = Stock.Item(c, "cat-rotary")!;
        Assert.Contains("the town buys", Stock.CantBuy(s, c, phones));
        int least = phones.Stock;
        for (int d = 0; d < 14; d++) { sim.AdvanceDay(); least = Math.Min(least, Stock.Count(s, c, phones)); }
        Assert.True(least < phones.Stock, "the town never bought a telephone");

        // gone: once the year passes it, what's left is the last; Monday brings no more
        s.WorldYear = phones.Goes;
        s.Shelf[phones.Id] = 1;
        s.Day = NextMonday(s.Day + 1) - 1;
        sim.AdvanceDay();
        Assert.True(Stock.Count(s, c, phones) <= 1);
    }

    [Fact]
    public void An_order_is_fitted_from_its_box_and_the_post_brings_one_to_the_step()
    {
        var sim = TestContent.NewGame();
        var s = sim.State; var c = sim.Content;
        s.Cash = 10_000; s.WorldYear = 1986;
        var fax = c.Products["prod-fax"];
        Assert.False(Stock.HaveFor(s, c, fax));
        var parcel = Stock.Post(s, c, fax.Id, 2)!;
        Assert.Equal(10_000 - 2 * Stock.Item(c, fax.Id)!.Price, s.Cash);
        Assert.Equal(2, Stock.Coming(s, fax.Id));
        while (s.Day < parcel.Day) { Assert.Empty(Stock.OnStep(s)); sim.AdvanceDay(); }
        Assert.Single(Stock.OnStep(s));
        Assert.Equal(2, Stock.TakeIn(s));
        Assert.True(Stock.HaveFor(s, c, fax));
        Assert.Empty(s.Parcels);
    }

    [Fact]
    public void Shelves_parcels_and_the_magazine_survive_a_save()
    {
        var sim = TestContent.NewGame();
        var s = sim.State; var c = sim.Content;
        s.Cash = 10_000;
        Assert.True(Stock.Buy(s, c, "prod-bell"));
        s.WorldYear = 1986;
        Stock.Post(s, c, "prod-fax");
        Stock.Magazine(s, c);
        Assert.Contains("prod-fax", s.Magazine!.New);   // news since 1983's things
        var back = SaveCodec.FromJson(SaveCodec.ToJson(s), c);
        Assert.Equal(s.Shelf, back.Shelf);
        Assert.Equal(1, back.Boxes["prod-bell"]);
        Assert.Equal("prod-fax", Assert.Single(back.Parcels).ItemId);
        Assert.Equal(s.Magazine.New, back.Magazine!.New);
        Assert.Equal(s.Known.Count, back.Known.Count);
    }
}
