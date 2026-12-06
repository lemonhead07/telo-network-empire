using Telo.Sim.Build;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>Storm days (DP5, D74): storms from the seed, the weak things break first, a town cut off and mended, a storm morning saved.</summary>
public class StormTests
{
    /// <summary>The town wired and the round learned, moved on to <paramref name="act"/>, with the region projects before it built.</summary>
    private static Simulation Town(int act, ulong seed = 42)
    {
        var sim = TestContent.NewGame(seed);
        var s = sim.State; var c = sim.Content;
        var gen = new Telo.Sim.Planet.PlanetGen(1983);
        for (int i = 0; i < 60 && Onboarding.Current(s, c) != OnboardingStep.Free; i++) sim.GodNextStage(gen);
        for (int i = 0; i < 12 && TownRules.Prospects(s, c).Any(); i++) sim.GodNextStage(gen);
        while (s.ActIndex < act) sim.GodNextAct();
        foreach (var p in c.Projects.Where(p => p.Act < act && p.Reward.Region > 0)) { ProjectRules.GodBuild(s, c, p); s.RegionSigned[p.Id] = p.Reward.Region; }
        s.Faults.Clear(); s.Orders.Clear(); s.Jobs.Clear(); s.Defects.Clear(); s.Calls.Clear();
        return sim;
    }

    /// <summary>Put the day on the eve of the next storm (the day whose night it is).</summary>
    private static int ToStormDay(GameState s)
    {
        int d = StormRules.Days(s.Seed).First(x => x > s.Day);
        s.Day = d; s.Minute = 18 * 60;
        return d;
    }

    [Fact]
    public void The_same_seed_has_the_same_storms_and_breaks_the_same_things()
    {
        Assert.Equal(StormRules.Days(42), StormRules.Days(42));
        Assert.NotEqual(StormRules.Days(42).Take(5), StormRules.Days(7).Take(5));
        var gaps = StormRules.Days(42).Zip(StormRules.Days(42).Skip(1), (a, b) => b - a).Take(20).ToList();
        Assert.All(gaps, g => Assert.InRange(g, StormRules.GapMin, StormRules.GapMax));   // a few an act, never two in a week

        List<string> Broke()
        {
            var sim = Town(3); var s = sim.State;
            var all = new List<string>();
            for (int i = 0; i < 6; i++)   // six storms in a row, each night on its own dice
            {
                ToStormDay(s);
                Assert.True(StormRules.Tonight(s, sim.Content));
                Assert.NotNull(StormRules.Forecast(s, sim.Content));
                s.Day++;
                all.AddRange(StormRules.Night(s, sim.Content).Select(x => $"{s.Day}:{x}"));
            }
            return all;
        }
        var first = Broke();
        Assert.Equal(first, Broke());
        Assert.NotEmpty(first);
    }

    [Fact]
    public void A_hurried_joint_breaks_before_a_careful_one()
    {
        var sim = Town(1); var s = sim.State; var c = sim.Content;
        var homes = s.Customers.Where(x => x.Live && x.Installed && x.LotId is not null).OrderBy(x => x.Id, StringComparer.Ordinal).ToList();
        Assert.True(homes.Count >= 8);
        // half the town wired in a hurry: a mistake each, weeks from showing
        var hurried = homes.Where((_, i) => i % 2 == 0).ToList();
        foreach (var h in hurried)
            s.Defects.Add(new LatentDefect { Id = s.NewId("defect"), SurfaceDay = s.Day + 400, Source = "install", CustomerId = h.Id, Text = "a lead-in clipped in a hurry" });
        ToStormDay(s);
        sim.AdvanceDay();   // the storm's night
        var broken = s.Faults.Select(f => f.CustomerId).ToHashSet();
        Assert.All(hurried, h => Assert.Contains(h.Id, broken));                                 // every hurried joint, the first night
        int careful = homes.Except(hurried).Count(h => broken.Contains(h.Id));
        Assert.True(careful * 4 < hurried.Count, $"{careful} careful lines broke, against {hurried.Count} hurried");
        Assert.Contains(StormRules.MorningAfter(s, c) ?? "", s.Texts.Last().Body);           // the morning's list, by importance
    }

    [Fact]
    public void A_town_cut_off_loses_lines_until_its_site_is_mended_then_they_come_back()
    {
        var sim = Town(3); var s = sim.State; var c = sim.Content;
        var p = c.Project("proj-millbrook")!;
        long paying = ProjectRules.MonthlyRevenue(s, c);
        s.Down[p.Id] = new SiteDown { Day = s.Day, Damage = "a tree came down across the cable route" };
        for (int d = 0; d < 5; d++) StormRules.Day(s, c);
        ProjectRules.Day(s, c);
        int left = s.RegionSigned[p.Id];
        Assert.True(left < p.Reward.Region, "nobody went to NezTel");
        Assert.True(ProjectRules.MonthlyRevenue(s, c) < paying);                              // a day cut off is a day unpaid
        Assert.Contains("Storm damage", Guidance.Next(s, c).Text);

        // mended at the site: test, find it and make it good, test
        Assert.NotNull(StormRules.Blocked(s, p, Tools.None));                                  // the toolbox
        int clicks = StormRules.RepairDef(p).Steps.Sum(x => x.Clicks);
        for (int i = 0; i < clicks; i++) Assert.True(StormRules.Do(s, c, p, Tools.Toolbox));
        Assert.False(StormRules.IsDown(s, p.Id));
        Assert.Null(StormRules.Step(s, p));
        Assert.Contains(s.Log, e => e.Text.Contains("Millbrook is back on"));
        // the town signs up again (word of mouth), and pays again from the next month
        for (int d = 0; d < 30; d++) ProjectRules.Day(s, c);
        Assert.Equal(p.Reward.Region, s.RegionSigned[p.Id]);
    }

    [Fact]
    public void A_save_on_a_storm_morning_loads()
    {
        var sim = Town(3); var s = sim.State; var c = sim.Content;
        var p = c.Project("proj-millbrook")!;
        ToStormDay(s);
        sim.AdvanceDay();
        s.Down.TryAdd(p.Id, new SiteDown { Day = s.Day, Damage = "the cable pit flooded to the lid" });
        StormRules.Do(s, c, p, Tools.Toolbox);
        var loaded = SaveCodec.FromJson(SaveCodec.ToJson(s), c);
        Assert.Equal(s.Down.Keys, loaded.Down.Keys);
        Assert.Equal(s.Down[p.Id].Prog.Step, loaded.Down[p.Id].Prog.Step);
        Assert.Equal(s.Faults.Count, loaded.Faults.Count);
        Assert.Equal(s.StormsSeen, loaded.StormsSeen);

        // and a save from before the storms loads with none down
        var node = System.Text.Json.Nodes.JsonNode.Parse(SaveCodec.ToJson(s))!.AsObject();
        node["version"] = 26;
        node.Remove("down"); node.Remove("downDays"); node.Remove("stormsSeen");
        var old = SaveCodec.FromJson(node.ToJsonString(), c);
        Assert.Equal(GameState.CurrentVersion, old.Version);
        Assert.Empty(old.Down);
    }
}
