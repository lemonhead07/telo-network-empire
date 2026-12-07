using Telo.Sim.Net;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>JOB1: install types are data; an order is fitted by its type's steps; who rings for what.</summary>
public class InstallTypeTests
{
    [Fact]
    public void An_order_is_fitted_by_its_install_types_steps_with_a_step_on_every_socket()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State; var c = sim.Content;
        foreach (var p in c.Products.Values.Where(p => p.Install is not null))
            Assert.Equal(c.Installs[p.Install!].Steps.Select(x => x.Verb), p.Steps.Select(x => x.Verb));
        var cust = new Customer { Id = s.NewId("cust"), Name = "The Plough", Archetype = "small-business", LotId = "lot-eg-n1", Products = { "prod-extension" } };
        s.Customers.Add(cust);
        var order = new Order { Id = s.NewId("order"), CustomerId = cust.Id, ProductId = "svc-key", PlacedDay = s.Day };
        var task = OrderRules.NewTask(c, order, s);
        Assert.Equal(2, task.Steps.First(x => x.Verb.StartsWith("Land each line")).Clicks);   // two sockets: two lines landed
    }

    [Fact]
    public void A_business_rings_for_one_business_line_and_the_booster_only_when_the_bells_are_full()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State; var c = sim.Content;
        s.WorldYear = 1990;
        var pub = new Customer { Id = s.NewId("cust"), Name = "The Plough", Archetype = "small-business", LotId = "lot-eg-n1" };
        s.Customers.Add(pub);
        Assert.Contains(OrderRules.Sellable(s, c, pub), p => p.Id == "svc-alarm");
        pub.Products.Add("svc-key");
        Assert.DoesNotContain(OrderRules.Sellable(s, c, pub), p => p.Group == "business-line");
        Assert.DoesNotContain(OrderRules.Sellable(s, c, pub), p => p.Id == "cat-ringerbooster");   // two bells: they ring
        pub.Products.AddRange(new[] { "prod-extension", "prod-bell", "prod-answerphone" });
        Assert.True(LineReadings.For(s, c, pub)!.Ren >= LineReadings.MaxRen);
        Assert.Contains(OrderRules.Sellable(s, c, pub), p => p.Id == "cat-ringerbooster");
        pub.Products.Add("cat-ringerbooster");
        Assert.DoesNotContain(LineReadings.CheckOrder(s, c, pub, c.Products["prod-fax"]), m => m.Effect == FitEffect.NoRing);   // the booster takes the load
    }
}
