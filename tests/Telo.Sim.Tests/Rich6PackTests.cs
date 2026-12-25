using Telo.Sim.Core;
using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

public class Rich6PackTests
{
    [Fact]
    public void CertificationRules_Gating_Bonuses_NoOpWhenUnearned_AndChronicle()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var c = sim.Content;
        s.Cash = 2000;
        s.ActIndex = 0;

        // Strictly no-op when unearned
        Assert.Equal(1.0, CertificationRules.SteadyWindowMultiplier(s));
        Assert.Equal(0L, CertificationRules.FiveStarJobBonus(s));
        Assert.Equal(1.0, CertificationRules.FaultHoldMultiplier(s));
        Assert.Equal(0L, CertificationRules.StormPitBounty(s));
        Assert.Equal(1.0, CertificationRules.ContractRetainerMultiplier(s));
        Assert.Equal(1.0, CertificationRules.DcColoMultiplier(s));
        Assert.Null(CertificationRules.NextEligible(s));

        // Act 0 blocks Act 1 certificate
        Assert.False(CertificationRules.Enrol(s, CertificationRules.CopperId).Ok);

        // Act 1 unlocks Copper certificate, deducts cash, emits Milestone & boosts 5-star/steady window
        s.ActIndex = 1;
        Assert.Equal(CertificationRules.CopperId, CertificationRules.NextEligible(s)?.Id);
        var copper = CertificationRules.Enrol(s, CertificationRules.CopperId);
        Assert.True(copper.Ok, copper.Message);
        Assert.Equal(1935, s.Cash);
        Assert.Equal(1.15, CertificationRules.SteadyWindowMultiplier(s));
        Assert.Equal(8L, CertificationRules.FiveStarJobBonus(s));
        Assert.Contains(s.Log, e => e.Kind == EventKind.Milestone && e.RefId == CertificationRules.CopperId);

        // Duplicate refused
        Assert.False(CertificationRules.Enrol(s, CertificationRules.CopperId).Ok);

        // Act 5 unlocks remaining certificates and verifies bonuses on ContractRules & DataCentreOps
        s.ActIndex = 5;
        s.Contracts.Completed.Add("con-bakery-order"); // $24/mo
        Assert.Equal(24L, ContractRules.MonthlyRevenue(s));
        s.ColoRacks = 1; // $180/mo
        Assert.Equal(180L, DataCentreOps.MonthlyRevenue(s));

        Assert.True(CertificationRules.Enrol(s, CertificationRules.FaultId).Ok);
        Assert.Equal(0.80, CertificationRules.FaultHoldMultiplier(s));
        Assert.Equal(15L, CertificationRules.StormPitBounty(s));

        Assert.True(CertificationRules.Enrol(s, CertificationRules.FibreId).Ok);
        Assert.Equal(26L, ContractRules.MonthlyRevenue(s)); // floor(24 * 1.10) = 26

        Assert.True(CertificationRules.Enrol(s, CertificationRules.CoreId).Ok);
        Assert.Equal(194L, DataCentreOps.MonthlyRevenue(s)); // floor(180 * 1.08) = 194
        Assert.Equal(4, CertificationRules.EarnedCount(s));

        // God Mode waives cost cleanly on a fresh state
        var godState = new GameState { ActIndex = 0, Cash = 0, GodAssist = true };
        Assert.True(CertificationRules.Enrol(godState, CertificationRules.CoreId).Ok);
        Assert.Equal(0, godState.Cash);
        Assert.True(CertificationRules.Has(godState, CertificationRules.CoreId));

        // Halden Chronicle mentions recent / Chartered certificate
        var issue = ChronicleRules.CurrentIssue(s, c);
        Assert.Contains(issue.WireItems, w => w.Contains("GUILD:"));
    }

    [Fact]
    public void FaxOrderRules_Gating_FuelTopUp_Cooldown_AndGodMode()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var c = sim.Content;
        s.Cash = 500;
        s.ActIndex = 1;

        // Gated below Act 2
        var locked = FaxOrderRules.Quote(s, c);
        Assert.False(locked.Available);
        Assert.False(FaxOrderRules.OrderRestock(s, c).Ok);

        // Act 2 with 1 modem and low fuel tops up to 3 modems + 50% fuel
        s.ActIndex = 2;
        s.Modems = 1;
        s.Gear.Fuel = 30f;
        var q = FaxOrderRules.Quote(s, c);
        Assert.True(q.Available);
        Assert.Equal(2, q.ModemsToAdd);
        Assert.True(q.TopUpFuel);
        Assert.Equal(2 * q.UnitPrice + FaxOrderRules.FuelTopUpCost + FaxOrderRules.CourierFee, q.TotalCost);

        var res = FaxOrderRules.OrderRestock(s, c);
        Assert.True(res.Ok, res.Message);
        Assert.Equal(3, s.Modems);
        Assert.Equal(80f, s.Gear.Fuel);
        Assert.Equal(500 - q.TotalCost, s.Cash);
        Assert.Equal(1, s.FaxOrders.TotalOrders);

        // Cooldown blocks a second order on the same day
        Assert.False(FaxOrderRules.Quote(s, c).Available);
        Assert.False(FaxOrderRules.OrderRestock(s, c).Ok);

        // Next day allows ordering a +2 spare modem pack even when already stocked
        s.Day++;
        var q2 = FaxOrderRules.Quote(s, c);
        Assert.True(q2.Available);
        Assert.Equal(FaxOrderRules.SparePackSize, q2.ModemsToAdd);
        Assert.False(q2.TopUpFuel);

        // God Mode bypasses cooldown, act gate, and cost
        s.GodAssist = true;
        s.Cash = 0;
        s.Day--;
        var resGod = FaxOrderRules.OrderRestock(s, c);
        Assert.True(resGod.Ok, resGod.Message);
        Assert.Equal(5, s.Modems);
        Assert.Equal(0, s.Cash);
    }

    [Fact]
    public void SaveCodec_V59ToV60Migration_AndRoundTrip()
    {
        var s = new GameState { Seed = 1983, ActIndex = 3, Cash = 900 };
        s.Certifications.Earned.Add(CertificationRules.CopperId);
        s.Certifications.AwardedDay[CertificationRules.CopperId] = s.Day;
        s.FaxOrders.TotalOrders = 2;
        s.FaxOrders.LastOrderDay = s.Day;

        string json = SaveCodec.ToJson(s);
        var loaded = SaveCodec.FromJson(json);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.True(CertificationRules.Has(loaded, CertificationRules.CopperId));
        Assert.Equal(2, loaded.FaxOrders.TotalOrders);
        Assert.Equal(s.Day, loaded.FaxOrders.LastOrderDay);

        // Older v59 save migrates cleanly
        var migrated = SaveCodec.FromJson(json.Replace($"\"version\": {GameState.CurrentVersion}", "\"version\": 59"));
        Assert.Equal(GameState.CurrentVersion, migrated.Version);
        Assert.NotNull(migrated.Certifications);
        Assert.NotNull(migrated.FaxOrders);
    }
}
