using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>Old kit, houses (DP3, D72, D74): the modem ladder's waves, restless houses, prices that fall, and older saves.</summary>
public class UpgradeTests
{
    /// <summary>The town wired, the round learned, the 2400 and the 14.4k recalled.</summary>
    private static Simulation Town(ulong seed = 42)
    {
        var sim = TestContent.NewGame(seed);
        var s = sim.State; var c = sim.Content;
        var gen = new Telo.Sim.Planet.PlanetGen(1983);
        for (int i = 0; i < 60 && Onboarding.Current(s, c) != OnboardingStep.Free; i++) sim.GodNextStage(gen);
        for (int i = 0; i < 12 && TownRules.Prospects(s, c).Any(); i++) sim.GodNextStage(gen);
        s.Faults.Clear(); s.Orders.Clear(); s.Jobs.Clear(); s.Defects.Clear();
        return sim;
    }

    /// <summary>Morning after morning of the wave alone: every call played and fitted the same day. Returns who rang, by day.</summary>
    private static List<string> Wave(Simulation sim, int days)
    {
        var s = sim.State; var c = sim.Content;
        var rang = new List<string>();
        for (int d = 0; d < days; d++)
        {
            s.Day++;
            Upgrades.Day(s, c);
            while (OrderRules.Hear(s, c) is { } order)
            {
                rang.Add($"{s.Day}:{s.Customers.First(x => x.Id == order.CustomerId).LotId}");
                Assert.True(sim.CompleteOrder(order.Id, bodged: false));
            }
        }
        return rang;
    }

    [Fact]
    public void A_step_comes_as_a_wave_the_keen_first_and_the_same_seed_gives_the_same_wave()
    {
        var sim = Town(); var s = sim.State; var c = sim.Content;
        s.Entries["alm-2400"] = EntryStatus.Recalled;
        var first = Wave(sim, 150);
        var again = Town(); again.State.Entries["alm-2400"] = EntryStatus.Recalled;
        Assert.Equal(first, Wave(again, 150));                                   // its own dice: the same seed, the same calls

        var homes = Upgrades.Homes(s, c).ToList();
        var p = c.Products["prod-fastmodem"];
        Assert.Equal(s.Day - 150 + 1, s.Arrived["prod-fastmodem"]);              // arrived the first morning it was on sale
        Assert.True(first.Count >= homes.Count * 8 / 10, $"only {first.Count} of {homes.Count} houses took the 2400 in 150 days");
        // the ones who ask first ring first; word of mouth brings the rest
        bool Keen(string call) => p.Archetypes.Contains(s.Customers.First(x => x.LotId == call.Split(':')[1]).Archetype);
        int keenEarly = first.Take(first.Count / 4).Count(Keen), keenLate = first.Skip(first.Count * 3 / 4).Count(Keen);
        Assert.True(keenEarly > keenLate, $"keen callers: {keenEarly} in the first quarter, {keenLate} in the last");
        Assert.Contains(first.Skip(first.Count / 2), x => !Keen(x));
    }

    [Fact]
    public void A_house_two_steps_behind_grows_restless_and_an_upgrade_visit_puts_it_right()
    {
        var sim = Town(); var s = sim.State; var c = sim.Content;
        s.Entries["alm-2400"] = EntryStatus.Recalled; s.Entries["alm-14k"] = EntryStatus.Recalled;
        Upgrades.Day(s, c);
        s.Calls.Clear(); s.MessagesWaiting = 0;
        var homes = Upgrades.Homes(s, c).ToList();
        var (stays, upgraded) = (homes[0], homes[1]);
        Assert.Equal(2, Upgrades.Behind(s, c, stays));
        Assert.False(Upgrades.Restless(s, c, stays));                           // the news takes a month to get round
        s.Day += Upgrades.RestlessAfterDays;
        Assert.True(Upgrades.Restless(s, c, stays));
        Assert.Equal("on the first modem, two behind", Upgrades.Standing(s, c, stays));

        stays.Satisfaction = upgraded.Satisfaction = 60;
        Upgrades.Week(s, c);
        Assert.Equal(60 - Upgrades.RestlessWeekly, stays.Satisfaction);
        // an upgrade visit: straight to the newest step, back to contented, and no more slipping
        var order = new Order { Id = s.NewId("order"), CustomerId = upgraded.Id, ProductId = "prod-14k", PlacedDay = s.Day };
        s.Calls.Add(order);
        Assert.Same(order, OrderRules.Hear(s, c));
        long fee = upgraded.MonthlyFee;
        Assert.True(sim.CompleteOrder(order.Id, bodged: false));
        Assert.Equal(fee + c.Products["prod-14k"].MonthlyExtra, upgraded.MonthlyFee);
        Assert.False(Upgrades.Restless(s, c, upgraded));
        Assert.True(upgraded.Satisfaction >= Upgrades.RestoredTo);
        int was = upgraded.Satisfaction;

        // left alone, the other one slips week by week and goes to NezTel
        for (int w = 0; w < 10 && stays.Live; w++) Upgrades.Week(s, c);
        Assert.False(stays.Live);
        Assert.Contains(stays.LotId!, s.NezLots);
        Assert.Contains(s.Log, e => e.Text.Contains($"{stays.Name} went to NezTel"));
        Assert.Equal(was, upgraded.Satisfaction);
    }

    [Fact]
    public void Kit_is_dear_the_day_it_arrives_and_cheaper_every_few_weeks_after()
    {
        var sim = Town(); var s = sim.State; var c = sim.Content;
        var p = c.Products["prod-broadband"];
        var f = p.PriceFalls!;
        Assert.Equal(p.Cost, Upgrades.Cost(s, p));                               // not arrived: the list price
        s.Arrived[p.Id] = s.Day;
        Assert.True(Upgrades.Cost(s, p) > p.Price);                              // the first broadband boxes lose money
        s.Day += f.EveryDays - 1;
        Assert.Equal(p.Cost, Upgrades.Cost(s, p));
        Assert.Equal(1, Upgrades.NextFall(s, p));
        s.Day++;
        Assert.Equal(p.Cost * (1000 - f.Permille) / 1000, Upgrades.Cost(s, p));
        s.Day += f.EveryDays * 40;
        Assert.Equal(f.Floor, Upgrades.Cost(s, p));
        Assert.Null(Upgrades.NextFall(s, p));

        // what the visit makes is today's margin
        s.ProjectsDone.Add("proj-dslam");
        var cust = Upgrades.Homes(s, c).First();
        var order = new Order { Id = s.NewId("order"), CustomerId = cust.Id, ProductId = p.Id, PlacedDay = s.Day };
        s.Orders.Add(order);
        long cash = s.Cash = 10_000;
        Assert.True(Stock.Post(s, c, p.Id) is not null);   // the broadband box comes by post (CAL1), at today's price
        s.Day += Stock.Item(c, p.Id)!.LeadDays + 1;
        Stock.TakeIn(s);
        Assert.True(sim.CompleteOrder(order.Id, bodged: false));
        Assert.Equal(cash + p.Price - f.Floor, s.Cash);
    }

    [Fact]
    public void A_save_from_before_the_ladder_loads_and_its_steps_arrive_the_next_morning()
    {
        var sim = Town();
        sim.State.Entries["alm-2400"] = EntryStatus.Recalled;
        var node = System.Text.Json.Nodes.JsonNode.Parse(SaveCodec.ToJson(sim.State))!.AsObject();
        node["version"] = 25;
        node.Remove("calls"); node.Remove("arrived");
        var s = SaveCodec.FromJson(node.ToJsonString(), sim.Content);
        Assert.Equal(GameState.CurrentVersion, s.Version);
        Assert.Empty(s.Calls);
        Assert.Empty(s.Arrived);
        var loaded = new Simulation(sim.Content, s);
        loaded.AdvanceDay();
        Assert.Equal(s.Day, s.Arrived["prod-fastmodem"]);
    }
}
