using Telo.Sim.Core;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>GROW1 (D78): empty plots grow stage-by-stage when a town is well served, never in Act 0, and round-trip in saves.</summary>
public sealed class GrowthTests
{
    private static Simulation SeededSim(ulong seed = 1983)
    {
        var sim = TestContent.NewGame(seed);
        sim.State.Customers.Add(new Customer
        {
            Id = "cust-1", Name = "Dot Brennan", Archetype = "family", LotId = "lot-n1", Live = true, Installed = true, SocketFitted = true,
            MonthlyFee = 18, Satisfaction = 85,
        });
        return sim;
    }

    [Fact]
    public void Act0_NeverGrowsPlots_AndUnbuiltPlotsAreNotProspects()
    {
        var sim = SeededSim();
        Assert.Equal(0, sim.State.ActIndex);
        var rng = new DetRng(1983);
        for (int i = 0; i < 60; i++)
        {
            sim.State.Day++;
            Growth.Tick(sim.State, sim.Content, rng);
        }
        Assert.All(sim.Content.Lots.Values.Where(l => l.Plot),
            l => Assert.Equal(PlotStage.Empty, Growth.StageOf(sim.State, l.Id)));
        Assert.DoesNotContain(TownRules.Prospects(sim.State, sim.Content), l => l.Plot);
    }

    [Fact]
    public void QualifyingTown_AdvancesPlotsToMovedIn_AndBecomesProspect()
    {
        var sim = SeededSim();
        sim.State.ActIndex = 1;
        var rng = new DetRng(1983);
        for (int i = 0; i < 90; i++)
        {
            sim.State.Day++;
            Growth.Tick(sim.State, sim.Content, rng);
        }
        Assert.Equal(PlotStage.MovedIn, Growth.StageOf(sim.State, "lot-plot-ms1"));
        Assert.Equal(PlotStage.MovedIn, Growth.StageOf(sim.State, "lot-plot-ms2"));
        // Act 2 plots stay empty in Act 1
        Assert.Equal(PlotStage.Empty, Growth.StageOf(sim.State, "lot-plot-cl1"));
        Assert.Contains(TownRules.Prospects(sim.State, sim.Content), l => l.Id == "lot-plot-ms1");
    }

    [Fact]
    public void OpenFault_StallsTownGrowth()
    {
        var sim = SeededSim();
        sim.State.ActIndex = 1;
        sim.State.Faults.Add(new Fault { Id = "f-1", CustomerId = "cust-1", Text = "Line noise", OpenedDay = sim.State.Day });
        Assert.False(Growth.TownQualifies(sim.State, sim.Content, "town-start"));
        var rng = new DetRng(1983);
        for (int i = 0; i < 40; i++)
        {
            sim.State.Day++;
            Growth.Tick(sim.State, sim.Content, rng);
        }
        Assert.Equal(PlotStage.Empty, Growth.StageOf(sim.State, "lot-plot-ms1"));
    }

    [Fact]
    public void SaveMigrationAndRoundTrip_PreservesPlots()
    {
        var sim = SeededSim();
        sim.State.Plots["lot-plot-ms1"] = new PlotState { Stage = PlotStage.Frame, StageDay = 42, StartedAct = 1 };
        var json = SaveCodec.ToJson(sim.State);
        var loaded = SaveCodec.FromJson(json, sim.Content);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(PlotStage.Frame, Growth.StageOf(loaded, "lot-plot-ms1"));
        Assert.Equal(42, loaded.Plots["lot-plot-ms1"].StageDay);
    }
}
