using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public sealed class WorldPackTests
{
    [Fact]
    public void Gym_workouts_snacks_and_local_mile_progression()
    {
        var s = new GameState { Seed = 1983, Cash = 200, Day = 10 };

        // Drop-in set costs $3 and grants permanent XP + Morning Pump
        var (ok1, _) = FitnessRules.DoSet(s, WorkoutStation.Treadmill);
        Assert.True(ok1);
        Assert.Equal(197, s.Cash);
        Assert.Equal(12, s.Fitness.CardioXp);
        Assert.True(FitnessRules.HasPumpToday(s));
        Assert.True(FitnessRules.SprintMultiplier(s) > 1.07f);

        // Buying membership makes future sets free; max 2 sets/day
        var (okMem, _) = FitnessRules.BuyMembership(s);
        Assert.True(okMem);
        var (ok2, _) = FitnessRules.DoSet(s, WorkoutStation.Barbell);
        Assert.True(ok2);
        Assert.Equal(172, s.Cash); // 197 - 25 membership, 0 for set 2
        Assert.Equal(12, s.Fitness.StrengthXp);

        var (ok3, _) = FitnessRules.DoSet(s, WorkoutStation.Pullup);
        Assert.False(ok3); // capped at 2 sets/day

        // Tea & pie snack boosts sprint too
        var (okSnack, _) = FitnessRules.BuyTeaOrPie(s, "Betty's Tea & Pies");
        Assert.True(okSnack);
        Assert.True(FitnessRules.HasSnackToday(s));

        // Beating Lenny's 28.0s Local Mile record sets BeatLenny
        var (newBest, beatNow, _) = FitnessRules.RecordLocalMile(s, 25.4f);
        Assert.True(newBest);
        Assert.True(beatNow);
        Assert.True(FitnessRules.BeatLenny(s));
    }

    [Fact]
    public void Street_life_investments_and_v48_save_roundtrip()
    {
        var s = new GameState { Seed = 1983, Cash = 500, Day = 15, ActIndex = 2 };
        s.Customers.Add(new Customer { Id = "c1", Name = "Dot", Archetype = "pensioner", MonthlyFee = 20, Satisfaction = 70 });

        // Ringing phone box once per day
        Assert.True(StreetLifeRules.IsPhoneBoxRinging(s));
        var (okPhone, _) = StreetLifeRules.AnswerPhoneBox(s);
        Assert.True(okPhone);
        Assert.False(StreetLifeRules.IsPhoneBoxRinging(s));

        // Salvage crate + loose cabinet + pub dog + scenic bench
        Assert.True(StreetLifeRules.CollectSalvageCrate(s, "crate-1").Ok);
        Assert.False(StreetLifeRules.CollectSalvageCrate(s, "crate-1").Ok);
        Assert.True(StreetLifeRules.LatchLooseCabinet(s, "cab-1").Ok);
        Assert.True(StreetLifeRules.PatPubDog(s).Ok);
        Assert.True(StreetLifeRules.RestAtBench(s, "bench-1", "Eastgate Ridge").Ok);

        // Town investment spawns permanent civic upgrade & boosts satisfaction
        var (okInv, _) = TownInvestRules.Fund(s, "invest.bandstand");
        Assert.True(okInv);
        Assert.True(TownInvestRules.Has(s, "invest.bandstand"));
        Assert.True(s.Customers[0].Satisfaction > 70);

        // Save/load round-trip preserves v48 state cleanly
        string json = SaveCodec.ToJson(s);
        var loaded = SaveCodec.FromJson(json);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.True(TownInvestRules.Has(loaded, "invest.bandstand"));
        Assert.Contains("crate-1", loaded.StreetLife.CollectedCrates);
        Assert.Contains("cab-1", loaded.StreetLife.LatchedCabinets);
        Assert.Equal(1, loaded.StreetLife.DogPats);
    }

    [Fact]
    public void Explore_wonders_specialist_fleet_and_v49_save_roundtrip()
    {
        var s = new GameState { Seed = 1983, Cash = 1500, Day = 30, ActIndex = 2 };

        var (isNew, _) = ExploreRules.Discover(s, "wonder.stone-circle");
        Assert.True(isNew);
        Assert.False(ExploreRules.Discover(s, "wonder.stone-circle").IsNew);
        Assert.Equal(4, s.Fitness.CardioXp);

        Assert.True(ExploreRules.GarageTuneUp(s).Ok);
        Assert.True(ExploreRules.VanSpeedMultiplier(s) > 1.15f);

        Assert.True(ExploreRules.BuyFleet(s, "fleet.hillrig").Ok);
        Assert.True(ExploreRules.BuyFleet(s, "fleet.workboat").Ok);
        Assert.True(ExploreRules.BuyFleet(s, "fleet.buckettruck").Ok);
        Assert.True(ExploreRules.OffRoadBonus(s) > 1.2f);
        Assert.True(ExploreRules.FleetHoldMultiplier(s) < 0.85f);

        Assert.True(ExploreRules.WatchCinema(s).Ok);
        Assert.True(ExploreRules.ReadLibraryManual(s).Ok);

        var loaded = SaveCodec.FromJson(SaveCodec.ToJson(s));
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.True(ExploreRules.HasWonder(loaded, "wonder.stone-circle"));
        Assert.True(ExploreRules.HasFleet(loaded, "fleet.workboat"));
    }
}
