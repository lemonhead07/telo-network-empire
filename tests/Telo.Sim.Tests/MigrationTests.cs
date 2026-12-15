using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class MigrationTests
{
    [Fact]
    public void Migration_night_completes_cleanly_before_0500_deadline()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var m = MigrationRules.EnsureStarted(s);
        Assert.Equal(6, m.Servers.Count);

        foreach (var srv in m.Servers)
        {
            Assert.True(MigrationRules.CarryServer(s, srv.Id));
            Assert.True(MigrationRules.FastenServer(s, srv.Id));
            Assert.True(MigrationRules.PowerServer(s, srv.Id, false));
            Assert.True(MigrationRules.PowerServer(s, srv.Id, true));
            Assert.True(MigrationRules.PatchServer(s, srv.Id));
        }
        int lit = MigrationRules.BringUpServers(s);
        Assert.Equal(6, lit);
        Assert.True(m.Completed);
        Assert.True(m.ElapsedMinutes <= m.WindowMinutes);
        Assert.All(m.Servers, x => Assert.False(x.Late));
    }

    [Fact]
    public void Migration_overtime_marks_late_servers_with_soft_clock_and_no_fail_screen()
    {
        var sim = TestContent.NewGame(42);
        var s = sim.State;
        var m = MigrationRules.EnsureStarted(s);
        m.ElapsedMinutes = m.WindowMinutes + 15;   // past 05:00
        foreach (var srv in m.Servers)
        {
            MigrationRules.CarryServer(s, srv.Id);
            MigrationRules.FastenServer(s, srv.Id, rush: true);
            MigrationRules.PowerServer(s, srv.Id, false);
            MigrationRules.PatchServer(s, srv.Id);
        }
        MigrationRules.BringUpServers(s);
        Assert.True(m.Completed);
        Assert.All(m.Servers, x => Assert.True(x.Late));
        Assert.Contains(s.Defects, d => d.Source == "migration");
    }

    [Fact]
    public void Finale_requires_dual_homing_clean_rack_and_dual_power_then_throws_big_switch()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        TopologyRules.EnsureBoard(s);
        var core = RackRules.EnsureCoreRack(s);

        // Initially not ready (single-homed pins + single-fed Hall Access Switch)
        var r0 = MigrationRules.CheckFinale(s);
        Assert.False(r0.Ready);
        Assert.False(r0.AllPinsDualHomed);
        Assert.False(r0.GeneratorTestPassed);
        Assert.Contains("box-switch", r0.DarkBoxes);
        Assert.False(MigrationRules.ThrowFinaleBigSwitch(s));

        // Dual-home all pins + plug Power B into Hall Access Switch
        foreach (var (a, b, k) in new[] { ("cold", "core", LinkKind.Fibre), ("millbrook", "eastgate", LinkKind.Fibre), ("kestrel", "millbrook", LinkKind.Fibre), ("farland", "core", LinkKind.Ocean) })
        {
            var wo = TopologyRules.PlanString(s, a, b, k);
            if (wo is not null) TopologyRules.BuildString(s, wo.StringId, autoLight: true);
        }
        RackRules.ConnectPower(core, "box-switch", feedB: true);

        var r1 = MigrationRules.CheckFinale(s);
        Assert.True(r1.Ready);
        Assert.True(MigrationRules.ThrowFinaleBigSwitch(s));
        Assert.True(s.Topology.BigSwitchThrown);
    }

    [Fact]
    public void DC0_depot_12u_rack_and_v45_save_roundtrip()
    {
        var sim = TestContent.NewGame(7);
        var r = RackRules.EnsureDepotRack(sim.State);
        Assert.Equal(12, r.Units);
        Assert.Equal(3, r.Boxes.Count);
        MigrationRules.EnsureStarted(sim.State);
        MigrationRules.CarryServer(sim.State, "srv-sol");

        var loaded = SaveCodec.FromJson(SaveCodec.ToJson(sim.State), sim.Content);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.True(loaded.Migration.Started);
        Assert.True(loaded.Migration.Servers.First(x => x.Id == "srv-sol").Carried);
        Assert.True(loaded.Racks.ContainsKey(RackRules.DepotRackId));
    }
}
