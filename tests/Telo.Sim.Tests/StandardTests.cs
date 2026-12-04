using Telo.Sim.Content;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>The standard and the house (IN1, D76): what a house needs, what skipping it costs and when, the spare pair.</summary>
public class StandardTests
{
    private static InstallJob Bare(HouseNeed house)
    {
        var j = InstallJob.Generate(5, "c1", "Ada", faultPermille: 0, house: house);
        while (j.NextStep is { } step) Assert.True(j.Do(step));
        return j;
    }

    [Fact]
    public void A_sheltered_house_done_to_the_bone_is_fine_and_an_exposed_wet_one_is_not_until_the_points_are_done()
    {
        Assert.Empty(Bare(HouseNeed.None).Evaluate().Defects);

        var wet = Bare(HouseNeed.Exposed | HouseNeed.Wet);
        var o = wet.Evaluate();
        Assert.Equal(3, o.Defects.Count);                                     // clips, drip loop, seal
        Assert.All(Enumerable.Range(0, 3), i => Assert.Equal(DefectKind.Weather, o.KindOf(i)));
        Assert.True(o.OnePairOnly);

        int before = wet.ElapsedMinutes;
        foreach (var id in new[] { "clips", "drip", "seal", "spare" }) Assert.True(wet.DoStandard(InstallJob.StandardIndex(id)));
        Assert.False(wet.DoStandard(InstallJob.StandardIndex("clips")));      // once is enough
        Assert.True(wet.ElapsedMinutes > before);
        var done = wet.Evaluate();
        Assert.Empty(done.Defects);
        Assert.False(done.OnePairOnly);
        Assert.Equal(wet.PlannedMinutes, InstallJob.Generate(5, "c1", "Ada", 0, house: HouseNeed.Exposed | HouseNeed.Wet).PlannedMinutes);

        // a point can't be done before its stage is begun
        var fresh = InstallJob.Generate(5, "c1", "Ada", 0, house: HouseNeed.Busy);
        Assert.False(fresh.DoStandard(InstallJob.StandardIndex("staples")));
    }

    [Fact]
    public void The_same_lot_always_needs_the_same_things_and_some_houses_need_nothing()
    {
        var lots = Enumerable.Range(0, 200).Select(i => $"lot-{i}").ToList();
        Assert.Equal(lots.Select(l => InstallJob.HouseNeeds(42, l)), lots.Select(l => InstallJob.HouseNeeds(42, l)));
        var needs = lots.Select(l => InstallJob.HouseNeeds(42, l)).ToList();
        Assert.Contains(HouseNeed.None, needs);
        Assert.All(needs, n => Assert.InRange(System.Numerics.BitOperations.PopCount((uint)n), 0, 2));
    }

    [Fact]
    public void A_storm_finds_the_weathers_mistakes_and_leaves_wear_and_hidden_faults_to_their_own_time()
    {
        var sim = TestContent.NewGame(42); var s = sim.State;
        var gen = new Telo.Sim.Planet.PlanetGen(1983);
        for (int i = 0; i < 60 && Onboarding.Current(s, sim.Content) != OnboardingStep.Free; i++) sim.GodNextStage(gen);
        while (s.ActIndex < 1) sim.GodNextAct();
        s.Defects.Clear(); s.Faults.Clear();
        var cust = s.Customers.First(x => x.Live && x.Installed);
        foreach (var kind in new[] { DefectKind.Weather, DefectKind.Wear, DefectKind.Hidden })
            s.Defects.Add(new LatentDefect { Id = s.NewId("defect"), Kind = kind, Source = "install", CustomerId = cust.Id, SurfaceDay = s.Day + 400, Text = kind.ToString() });
        s.Day = StormRules.Days(s.Seed).First(x => x > s.Day) + 1;
        StormRules.Night(s, sim.Content);
        Assert.Equal(s.Day, s.Defects.Single(d => d.Kind == DefectKind.Weather).SurfaceDay);
        Assert.All(s.Defects.Where(d => d.Kind != DefectKind.Weather), d => Assert.True(d.SurfaceDay > s.Day));
    }

    [Fact]
    public void Without_the_spare_pair_an_extension_starts_up_the_ladder_at_the_box_and_then_it_is_wired()
    {
        var sim = TestContent.NewGame(); var s = sim.State; var c = sim.Content;
        var cust = sim.TakeEnquiry()!;
        cust.Installed = true;
        var ext = c.Products.Values.First(p => p.Sockets > 0);
        var order = new Order { Id = "o1", CustomerId = cust.Id, ProductId = ext.Id };
        s.Orders.Add(order);
        Assert.DoesNotContain(OrderRules.NewTask(c, order, s).Steps, st => st.Verb == OrderRules.SpareVerb);
        cust.OnePairOnly = true;
        Assert.Equal(OrderRules.SpareVerb, OrderRules.NewTask(c, order, s).Steps[0].Verb);
        Assert.True(OrderRules.Complete(s, c, new Core.DetRng(1), "o1", bodged: false));
        Assert.False(cust.OnePairOnly);
    }

    [Fact]
    public void A_save_from_before_the_standard_loads_and_its_defects_are_the_weathers()
    {
        var sim = TestContent.NewGame();
        var cust = sim.TakeEnquiry()!;
        var job = sim.NewInstallJob(cust.Id)!;
        job.Do(InstallStep.DropWire);
        sim.RecordInstall(job);
        sim.State.Defects.Add(new LatentDefect { Id = "d1", Source = "install", CustomerId = cust.Id, SurfaceDay = 9999, Text = "old" });
        var node = System.Text.Json.Nodes.JsonNode.Parse(SaveCodec.ToJson(sim.State))!.AsObject();
        node["version"] = 29;
        foreach (var d in node["defects"]!.AsArray()) d!.AsObject().Remove("kind");
        foreach (var i in node["installs"]!.AsObject()) i.Value!.AsObject().Remove("standard");
        var s = SaveCodec.FromJson(node.ToJsonString(), sim.Content);
        Assert.Equal(GameState.CurrentVersion, s.Version);
        Assert.Equal(DefectKind.Weather, s.Defects.Single().Kind);
        var again = new Simulation(sim.Content, s).NewInstallJob(cust.Id)!;
        Assert.Equal(1, again.Progress(InstallStep.DropWire));
    }
}
