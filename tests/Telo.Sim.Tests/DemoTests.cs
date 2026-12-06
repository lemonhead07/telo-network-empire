using Telo.Sim.Build;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>DEMO1: the demo stops at Act 0 however long it runs; the same save in the full game goes on into Act 1.</summary>
public class DemoTests
{
    [Fact]
    public void The_demo_never_passes_act_0_and_its_save_carries_on_in_the_full_game()
    {
        var sim = Simulation.NewGame(TestContent.Db, 1983);
        var s = sim.State; var c = sim.Content;
        s.ActCap = 0;
        // Act 0's work done (two paying, its project built) and the world past Act 1's announcement
        s.RegionSigned["test"] = 2;
        ProjectRules.Finish(s, c, c.Projects.First(p => p.Act == 0 && p.Upgrades is null));
        if (c.Acts[1].GateAnnouncement is { } g) s.FiredAnnouncements.Add(g);
        Assert.True(s.AtActCap(c));
        for (int d = 0; d < 400; d++) sim.AdvanceDay();
        Assert.Equal(0, s.ActIndex);
        Assert.Null(ActRules.EarlyStartEntry(s, c));            // nothing offers to start Act 1 early either
        Assert.Equal(Guidance.DemoDoneText, Guidance.Quiet(s, c));

        // the cap is never saved: the same save loaded by the full game carries straight on
        var full = new Simulation(c, SaveCodec.FromJson(SaveCodec.ToJson(s), c));
        Assert.Null(full.State.ActCap);
        full.AdvanceDay();
        Assert.True(full.State.ActIndex >= 1);
    }
}
