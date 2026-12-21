using Telo.Sim.Content;
using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

public class Rich4PackTests
{
    private static ContentDb Load() => TestContent.NewGame(1983).Content;

    [Fact]
    public void OrbitRules_Unlock_GroundDish_ThreeLaunches_MonthlyRevenue_AndSaveV58()
    {
        var c = Load();
        var s = new GameState { Seed = 104, ActIndex = 5, Cash = 10000 };

        // Locked in Act 5 and returns $0 monthly revenue
        Assert.False(OrbitRules.IsUnlocked(s));
        Assert.Equal(0, OrbitRules.MonthlyRevenue(s));
        Assert.False(OrbitRules.BuildGroundDish(s).Ok);

        // Unlocked via Act 6 with 3 commissioned masts
        s.ActIndex = 6;
        s.Mobile.CommissionedMasts.Add("m1");
        s.Mobile.CommissionedMasts.Add("m2");
        Assert.False(OrbitRules.IsUnlocked(s));
        s.Mobile.CommissionedMasts.Add("m3");
        Assert.True(OrbitRules.IsUnlocked(s));

        // Cannot launch before building ground dish
        Assert.False(OrbitRules.LaunchSatellite(s).Ok);
        var dish = OrbitRules.BuildGroundDish(s);
        Assert.True(dish.Ok, dish.Message);
        Assert.True(s.Orbit.GroundDishBuilt);
        Assert.Equal(10000 - OrbitRules.GroundDishCost, s.Cash);

        // Launch all 3 satellites
        for (int i = 1; i <= OrbitRules.MaxSatellites; i++)
        {
            var res = OrbitRules.LaunchSatellite(s);
            Assert.True(res.Ok, res.Message);
            Assert.Equal(i, s.Orbit.SatellitesLaunched);
            Assert.Equal(i * OrbitRules.SubsPerSatellite, s.Orbit.OrbitSubscribers);
            Assert.Equal(i * OrbitRules.MonthlyRevenuePerSatellite, OrbitRules.MonthlyRevenue(s));
        }

        // Fourth launch refused cleanly
        Assert.False(OrbitRules.LaunchSatellite(s).Ok);
        Assert.Equal(3 * OrbitRules.MonthlyRevenuePerSatellite, OrbitRules.MonthlyRevenue(s));

        // Round-trip save v58
        string json = SaveCodec.ToJson(s);
        var loaded = SaveCodec.FromJson(json);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.True(loaded.Orbit.GroundDishBuilt);
        Assert.Equal(3, loaded.Orbit.SatellitesLaunched);
        Assert.Equal(360, loaded.Orbit.OrbitSubscribers);

        // Older v57 save migrates cleanly
        var oldJson = json.Replace($"\"Version\": {GameState.CurrentVersion}", "\"Version\": 57");
        var migrated = SaveCodec.FromJson(oldJson);
        Assert.Equal(GameState.CurrentVersion, migrated.Version);
        Assert.NotNull(migrated.Orbit);
        Assert.True(c.Acts.Count >= 8);
    }

    [Fact]
    public void MilestoneRules_EvaluatesProgressCleanlyAcrossActs()
    {
        var c = Load();
        var s = new GameState { Seed = 105, ActIndex = 0, Cash = 500 };

        var initial = MilestoneRules.Evaluate(s, c);
        Assert.Equal(MilestoneRules.Total, initial.Count);
        Assert.Equal(0, initial.Count(m => m.Earned));

        // Light up several milestones across finance, civic, mobile, quests & orbit
        s.Customers.Add(new Customer { Id = "c1", Name = "A", LotId = "l1", Archetype = "home", Live = true, Installed = true });
        s.StaffMembers.Add(new StaffMember { Id = "st1", Name = "Pat" });
        s.Finance.LoansRepaid = 1;
        s.Finance.AdPaidWeek = 0;
        s.TownInvest.Owned.Add("invest.planters");
        s.TownInvest.Owned.Add("invest.shortcuts");
        s.Contracts.Completed.Add("con-a");
        s.Contracts.Completed.Add("con-b");
        s.StreetFaultsFixed = 3;
        s.FaultsFixed = 2;
        foreach (var q in c.Quests.Take(10))
            s.Quests[q.Id] = new QuestState { Stage = QuestStage.Done, Choice = "direct" };
        s.Migration.Completed = true;
        s.Mobile.CommissionedMasts.UnionWith(new[] { "m1", "m2", "m3" });
        s.Orbit.SatellitesLaunched = 1;

        var after = MilestoneRules.Evaluate(s, c);
        Assert.Equal(11, after.Count(m => m.Earned));
        Assert.False(after.Single(m => m.Id == "twenty-five").Earned);
        Assert.True(after.Single(m => m.Id == "orbital").Earned);
    }
}
