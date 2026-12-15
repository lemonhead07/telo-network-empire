using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class GearRulesTests
{
    [Fact]
    public void PersonalGearAndDailyRitualsModifyMovementCarryAndWorkHolds()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        s.Cash = 500;

        // Baseline defaults untouched
        Assert.Equal(1f, GearRules.WalkMultiplier(s, inStorm: false));
        Assert.Equal(0.60f, GearRules.CarryPace(s));
        Assert.Equal(1f, GearRules.HoldDurationScale(s));
        Assert.True(GearRules.WalkMultiplier(s, inStorm: true) < 1f);

        Assert.True(GearRules.Buy(s, "gear.boots").Ok);
        Assert.True(GearRules.Buy(s, "gear.shoes").Ok);
        Assert.True(GearRules.Buy(s, "gear.mac").Ok);
        Assert.True(GearRules.Buy(s, "gear.belt").Ok);
        Assert.True(GearRules.Buy(s, "room.coffee").Ok);
        Assert.True(GearRules.Buy(s, "room.cat").Ok);

        // Waterproof mac shields storm slowdown
        Assert.Equal(GearRules.WalkMultiplier(s, false), GearRules.WalkMultiplier(s, true));
        Assert.True(GearRules.SprintMultiplier(s) > 1.30f);
        Assert.Equal(0.80f, GearRules.CarryPace(s), 2);

        // Daily coffee + cat pat boost sprint and work hold speed once per day
        Assert.True(GearRules.BrewCoffee(s).Ok);
        Assert.False(GearRules.BrewCoffee(s).Ok);
        Assert.True(GearRules.PatCat(s).Ok);
        Assert.True(GearRules.HoldDurationScale(s) < 0.75f);
        Assert.True(GearRules.SprintMultiplier(s) > 1.44f);
    }

    [Fact]
    public void WorkbenchSalvageLoopTurnsBrokenUnitsIntoModemsOrProfit()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        s.ActIndex = 1;
        s.Cash = 300;
        int startModems = s.Modems;

        Assert.False(GearRules.BuySalvage(s).Ok);
        Assert.True(GearRules.Buy(s, "room.workbench").Ok);
        Assert.True(GearRules.Buy(s, "room.stockshelf").Ok); // cuts salvage $12 -> $10

        long cashBefore = s.Cash;
        Assert.True(GearRules.BuySalvage(s).Ok);
        Assert.True(GearRules.BuySalvage(s).Ok);
        Assert.Equal(cashBefore - 20, s.Cash);
        Assert.Equal(2, s.Gear.SalvageQueue);

        // Keep one as spare modem, sell the second for $32
        Assert.True(GearRules.RefurbishSalvage(s, keepAsModem: true).Ok);
        Assert.Equal(startModems + 1, s.Modems);
        long beforeSell = s.Cash;
        Assert.True(GearRules.RefurbishSalvage(s, keepAsModem: false).Ok);
        Assert.Equal(beforeSell + GearRules.SalvageSellPrice, s.Cash);
        Assert.Equal(2, s.Gear.RefurbishedTotal);
    }

    [Fact]
    public void FleetUpgradesFuelAndSaveRoundTripPreserveGearState()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        s.ActIndex = 2;
        s.Cash = 800;

        Assert.Equal(11f, GearRules.VanOffRoadSpeed(s));
        Assert.True(GearRules.Buy(s, "fleet.bike").Ok);
        Assert.True(GearRules.Buy(s, "van.tyres").Ok);
        Assert.True(GearRules.Buy(s, "van.shelving").Ok);
        Assert.True(GearRules.Buy(s, "van.livery").Ok);
        Assert.Equal(18.5f, GearRules.VanOffRoadSpeed(s));
        Assert.Equal(44f, GearRules.VanClimbAngleDeg(s));
        Assert.Equal(2, GearRules.VanExtraCarrySlots(s));

        // Fuel drains gently and limps at 8 m/s when empty, refuels for $8
        GearRules.ConsumeFuel(s, 20000f);
        Assert.Equal(0f, s.Gear.Fuel);
        Assert.Equal(8f, GearRules.VanFuelSpeedCap(s));
        Assert.True(GearRules.Refuel(s).Ok);
        Assert.Equal(100f, s.Gear.Fuel);

        // Save v47 round-trip
        var json = SaveCodec.ToJson(s);
        var loaded = SaveCodec.FromJson(json, sim.Content);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.True(GearRules.Has(loaded, "fleet.bike"));
        Assert.True(GearRules.Has(loaded, "van.livery"));
        Assert.Equal(100f, loaded.Gear.Fuel);
    }
}
