using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>FIT1: lines have readings, kit has a spec, and the wrong fit shows later (a slow line, or a callback).</summary>
public class FitTests
{
    private static (Simulation sim, Customer cust) On(string lotId)
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var cust = new Customer { Id = s.NewId("cust"), Name = "Test", Archetype = "family", LotId = lotId };
        s.Customers.Add(cust);
        return (sim, cust);
    }

    private static Order Ordered(Simulation sim, Customer cust, string productId)
    {
        var s = sim.State;
        var o = new Order { Id = s.NewId("order"), CustomerId = cust.Id, ProductId = productId, PlacedDay = s.Day };
        s.Orders.Add(o);
        s.Boxes[productId] = 1;   // the box is in the van
        return o;
    }

    [Fact]
    public void A_fast_modem_on_a_pair_gained_line_connects_slow_and_nothing_comes_back()
    {
        var (sim, cust) = On("lot-kx-s5");   // the last house on Kettle Cross shares the pair gain unit
        var s = sim.State; var c = sim.Content;
        var r = LineReadings.For(s, c, cust)!;
        Assert.True(r.PairGain);
        Assert.True(r.LengthM > c.Cable("cable-kx")!.LengthM);
        Assert.Equal((int)Math.Round(r.LengthM / 1000 * 280), r.LoopOhms);   // 0.4 mm: 280 ohms a kilometre of pair
        var misfits = LineReadings.Check(r, Stock.Item(c, "prod-14k")!);
        Assert.Contains(misfits, m => m.Word == "noPairGain" && m.Effect == FitEffect.Slow);

        int before = cust.Satisfaction;
        s.Defects.Clear();
        var o = Ordered(sim, cust, "prod-14k");
        Assert.True(sim.CompleteOrder(o.Id, bodged: false));
        Assert.Contains(s.Log, e => e.Text.Contains("connects slow") && e.Text.Contains("pair gain"));
        Assert.True(cust.Satisfaction < before);                                        // slow, not pleased
        Assert.DoesNotContain(s.Defects, d => d.Source == LineReadings.FitSource && misfits.All(m => m.Effect == FitEffect.Slow));
    }

    [Fact]
    public void Broadband_through_a_loading_coil_wont_sync_until_the_pair_is_deloaded()
    {
        var (sim, cust) = On("lot-hm-n1");   // Highmoor is a loaded cable
        var s = sim.State; var c = sim.Content;
        var box = Stock.Item(c, "prod-broadband")!;
        Assert.True(LineReadings.For(s, c, cust)!.Coil);
        Assert.Contains(LineReadings.Check(LineReadings.For(s, c, cust)!, box), m => m.Word == "noLoadCoil" && m.Effect == FitEffect.NoSync);

        // fitted anyway: a callback within days, and the repair takes the coil out
        s.Defects.Clear();
        var o = Ordered(sim, cust, "prod-broadband");
        Assert.True(sim.CompleteOrder(o.Id, bodged: false));
        var d = Assert.Single(s.Defects, d => d.Source == LineReadings.FitSource);
        Assert.True(d.SurfaceDay <= s.Day + 3);
        Assert.Contains("won't sync", d.Text);
        s.Faults.Add(new Fault { Id = "f1", CustomerId = cust.Id, Text = d.Text, Source = d.Source, OpenedDay = s.Day });
        LineReadings.Mended(s, c, "f1");
        Assert.False(LineReadings.For(s, c, cust)!.Coil);

        // the other way: de-load the pair at the pit before fitting
        var (sim2, next) = On("lot-hm-s1");
        Assert.True(LineReadings.Deload(sim2.State, sim2.Content, next));
        Assert.DoesNotContain(LineReadings.Check(LineReadings.For(sim2.State, sim2.Content, next)!, box), m => m.Word == "noLoadCoil");
        var back = SaveCodec.FromJson(SaveCodec.ToJson(sim2.State), sim2.Content);
        Assert.False(LineReadings.For(back, sim2.Content, back.Customers.First(x => x.Id == next.Id))!.Coil);
    }

    [Fact]
    public void Too_many_bells_on_one_line_and_none_of_them_ring()
    {
        var (sim, cust) = On("lot-n1");
        var s = sim.State; var c = sim.Content;
        cust.Products.AddRange(new[] { "prod-extension", "prod-bell" });   // the phone, an extension and the outdoor bell: 3
        Assert.DoesNotContain(LineReadings.CheckOrder(s, c, cust, c.Products["prod-answerphone"]), m => m.Effect == FitEffect.NoRing);   // 4 rings
        cust.Products.Add("prod-answerphone");
        Assert.Contains(LineReadings.CheckOrder(s, c, cust, c.Products["prod-fax"]), m => m.Effect == FitEffect.NoRing);           // 5 doesn't
    }
}
