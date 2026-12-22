using Telo.Sim.Net;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public sealed class Wall2Tests
{
    [Fact]
    public void PinBoard_Syncs_With_NetPlan_And_Produces_Terminal_Readouts()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var c = sim.Content;

        // Day 1: terminal readouts work cleanly & respect PROG1 fog-of-discovery
        var planLines = TopologyRules.NetPlanTerminalLines(s, c);
        Assert.NotEmpty(planLines);
        Assert.Contains("NET PLAN:", planLines[0]);

        var wallLines = TopologyRules.MemoryWallTerminalLines(s, c);
        Assert.NotEmpty(wallLines);
        Assert.Contains("ACT 0", wallLines[0]);
        Assert.Contains(wallLines, l => l.Contains("SEALED"));

        // Advance to Act 5 -> Halden Pin Board syncs live telemetry from NetPlan
        s.ActIndex = 5;
        s.RegionSigned["main"] = 42;
        s.Faults.Add(new Fault { Id = "f-w2", CustomerId = "c-1", Text = "Noisy trunk" });

        var (subs, cables, faults, _, totalPins) = TopologyRules.SyncFromNetPlan(s, c);
        Assert.True(subs >= 42);
        Assert.True(cables >= 1);
        Assert.Equal(1, faults);
        Assert.True(totalPins >= 5);

        var act5Plan = TopologyRules.NetPlanTerminalLines(s, c);
        Assert.Contains(act5Plan, l => l.Contains("1 FAULT(S) OPEN!"));
    }
}
