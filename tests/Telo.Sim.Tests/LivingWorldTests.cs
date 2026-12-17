using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public sealed class LivingWorldTests
{
    [Fact]
    public void Route42_bus_and_daily_noticeboard_errands_work_and_persist_v50()
    {
        var s = new GameState { Seed = 1983, Cash = 100, Day = 12, ActIndex = 1, Minute = 9 * 60 };
        s.Customers.Add(new Customer { Id = "c1", Name = "Dot", Archetype = "pensioner", MonthlyFee = 20, Satisfaction = 72 });

        // Act 1 unlocks town, eastgate, wrenfold, kettle (not highmoor/millbrook yet)
        Assert.Equal(4, LivingWorldRules.UnlockedStops(s).Count);
        Assert.False(LivingWorldRules.TakeBus(s, "town", "millbrook").Ok);

        var (busOk, mins, _) = LivingWorldRules.TakeBus(s, "town", "wrenfold");
        Assert.True(busOk);
        Assert.True(mins >= 10);
        Assert.Equal(98, s.Cash);
        Assert.Equal(1, s.Living.BusRides);

        // Daily noticeboard errand accept & complete
        var today = LivingWorldRules.ErrandForDay(s);
        Assert.True(today.MinAct <= s.ActIndex);
        Assert.True(LivingWorldRules.AcceptErrand(s).Ok);
        Assert.Equal(today.Id, LivingWorldRules.ActiveErrand(s)?.Id);

        long cashBefore = s.Cash;
        var (doneOk, _) = LivingWorldRules.CompleteErrand(s, today.Id);
        Assert.True(doneOk);
        Assert.Equal(cashBefore + today.Reward, s.Cash);
        Assert.True(LivingWorldRules.ErrandDoneToday(s));
        Assert.Equal(1, s.Living.ErrandsCompleted);
        Assert.False(LivingWorldRules.AcceptErrand(s).Ok); // already done today

        // Collectible Walkman tape expands CycleTape pool
        GearRules.Buy(s, "gear.walkman");
        Assert.Equal(3, GearRules.AvailableTapes(s).Count);
        Assert.True(LivingWorldRules.CollectTape(s, "tape.copper-rain").Ok);
        Assert.False(LivingWorldRules.CollectTape(s, "tape.copper-rain").Ok);
        Assert.Equal(4, GearRules.AvailableTapes(s).Count);
        Assert.Contains("Copper & Rain", GearRules.AvailableTapes(s));

        // Save/load v50 round-trip
        var loaded = SaveCodec.FromJson(SaveCodec.ToJson(s));
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(1, loaded.Living.BusRides);
        Assert.Equal(1, loaded.Living.ErrandsCompleted);
        Assert.Contains("tape.copper-rain", loaded.Living.TapesFound);
    }

    [Fact]
    public void Saturday_market_opens_only_on_saturdays_and_pays_bargain()
    {
        // Day 0 = 1 Jan 1983 (Saturday!)
        var sat = new GameState { Seed = 1983, Cash = 50, Day = 0 };
        var sun = new GameState { Seed = 1983, Cash = 50, Day = 1 };

        Assert.True(LivingWorldRules.IsMarketDay(sat));
        Assert.False(LivingWorldRules.IsMarketDay(sun));
        Assert.False(LivingWorldRules.BuyMarketBundle(sun).Ok);
        Assert.False(LivingWorldRules.BuyMarketScone(sun).Ok);

        Assert.True(LivingWorldRules.BuyMarketBundle(sat).Ok);
        Assert.False(LivingWorldRules.BuyMarketBundle(sat).Ok); // once per Saturday
        Assert.True(LivingWorldRules.BuyMarketScone(sat).Ok);
        Assert.True(FitnessRules.HasPumpToday(sat));
    }

    [Fact]
    public void Crew_overtime_surge_cuts_waits_and_runs_double_shift_overnight()
    {
        var sim = TestContent.NewGame(1983);
        var content = sim.Content;
        var s = sim.State;
        s.Cash = 1000; s.Day = 20; s.ActIndex = 2;
        // Pick an Act 1 multi-step line-crew project
        var proj = content.Projects.First(p => p.Act == 1 && CrewRules.CrewKindOf(p) == CrewRules.LineCrewWork && p.Steps.Count >= 3);
        s.ProjectsDone.Add(content.Projects.First(p => p.Act == 1 && p.Id != proj.Id && CrewRules.CrewKindOf(p) == CrewRules.LineCrewWork).Id);
        s.WorkStage[CrewRules.LineCrewWork] = 1; // hire line crew
        s.Projects[proj.Id] = new ProjectProgress { Step = 0, Click = 0, WaitUntil = 22 };
        Assert.True(CrewRules.HandOver(s, content, proj.Id));

        var (ok, _) = CrewRules.PayOvertime(s, content, proj.Id);
        Assert.True(ok);
        Assert.Equal(1000 - CrewRules.OvertimeCost, s.Cash);
        Assert.True(s.Projects[proj.Id].WaitUntil <= 21); // wait halved from 2 days to 1

        // Advance day to 21 and run CrewRules.Night: overtime pushes 2 steps overnight!
        s.Day = 21;
        var rng = new DetRng(42);
        int steps = CrewRules.Night(s, content, rng);
        Assert.True(steps >= 2 || ProjectRules.Done(s, proj.Id));
        Assert.DoesNotContain(proj.Id, s.Living.OvertimeProjects);
    }
}
