using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class DifficultyTests
{
    [Fact]
    public void Difficulty_Modes_Scale_Holds_Cash_Bills_Fuel_And_Faults_Cleanly()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;

        // Standard matches exact baseline (zero change to ScriptPlayerTests)
        Assert.Equal(DifficultyMode.Standard, s.Difficulty);
        Assert.Equal(1.0f, DifficultyRules.HoldScale(s));
        Assert.Equal(1000, DifficultyRules.PayoutPermille(s));
        Assert.Equal(1000, DifficultyRules.BillPermille(s));
        Assert.Equal(1.0f, DifficultyRules.FuelDrainScale(s));
        long standardBills = Simulation.MonthBills(s, sim.Content);

        // Easy mode speeds up holds 2x, gives $750 start, trims bills 25%, disables fuel drain
        DifficultyRules.ApplyNewGameMode(s, DifficultyMode.Easy);
        Assert.Equal(750, s.Cash);
        Assert.Equal(0.50f, DifficultyRules.HoldScale(s));
        long easyBills = Simulation.MonthBills(s, sim.Content);
        Assert.Equal(standardBills * 750 / 1000, easyBills);
        s.Gear.Fuel = 100f;
        GearRules.ConsumeFuel(s, 360f);
        Assert.Equal(100f, s.Gear.Fuel);

        // Hard mode tightens margins and drains fuel faster
        DifficultyRules.ApplyNewGameMode(s, DifficultyMode.Hard);
        Assert.Equal(250, s.Cash);
        Assert.Equal(1.20f, DifficultyRules.HoldScale(s));
        Assert.True(Simulation.MonthBills(s, sim.Content) > standardBills);
        GearRules.ConsumeFuel(s, 180f);
        Assert.True(s.Gear.Fuel < 99f);

        // Sandbox / God Mode: instant holds, $5k start, suppresses random breakdowns & provides playtest boosts
        DifficultyRules.ApplyNewGameMode(s, DifficultyMode.Sandbox);
        Assert.True(DifficultyRules.IsGod(s));
        Assert.Equal(5000, s.Cash);
        Assert.True(DifficultyRules.HoldScale(s) <= 0.10f);
        Assert.False(DifficultyRules.ShouldSurfaceDefect(s, "d-1"));

        DifficultyRules.GodBoost(s);
        Assert.Equal(7000, s.Cash);
        Assert.True(s.Archive >= 25);

        s.Faults.Add(new Fault { Id = "f-1", CustomerId = "c-1", Text = "Test" });
        s.Gear.Fuel = 20f;
        DifficultyRules.GodClearTrouble(s);
        Assert.Empty(s.Faults);
        Assert.Equal(100f, s.Gear.Fuel);
    }

    [Fact]
    public void Difficulty_And_GodAssist_RoundTrip_Through_SaveCodec_v53()
    {
        var sim = TestContent.NewGame(42);
        DifficultyRules.ApplyNewGameMode(sim.State, DifficultyMode.Easy);
        sim.State.GodAssist = true;

        var loaded = SaveCodec.FromJson(SaveCodec.ToJson(sim.State));
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(DifficultyMode.Easy, loaded.Difficulty);
        Assert.True(loaded.GodAssist);
    }
}
