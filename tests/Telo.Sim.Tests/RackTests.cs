using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class RackTests
{
    [Fact]
    public void Link_is_up_only_when_patched_cleanly_and_powered_at_both_ends()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;

        var core = RackRules.EnsureRack(s, "rack-core", "halden", "CORE", 42);
        var corePanel = RackRules.MountBox(core, "c-odf", RackBoxKind.FibreTray, 38, "ODF", 4, new[] { "MILLBROOK" }, new[] { "link-millbrook" })!;
        var coreRouter = RackRules.MountBox(core, "c-rtr", RackBoxKind.Router, 32, "CORE RTR", 4, new[] { "MILLBROOK" }, new[] { "link-millbrook" })!;
        RackRules.ConnectPower(core, coreRouter.Id, false);
        RackRules.ConnectPower(core, coreRouter.Id, true);

        var remote = RackRules.EnsureRack(s, "rack-millbrook", "millbrook", "MILLBROOK", 12);
        var remPanel = RackRules.MountBox(remote, "m-odf", RackBoxKind.FibreTray, 10, "ODF", 4, new[] { "CORE" }, new[] { "link-millbrook" })!;
        var remRouter = RackRules.MountBox(remote, "m-rtr", RackBoxKind.Router, 6, "MB RTR", 4, new[] { "CORE" }, new[] { "link-millbrook" })!;
        RackRules.ConnectPower(remote, remRouter.Id, false);
        RackRules.ConnectPower(remote, remRouter.Id, true);

        // Neither end patched -> down
        Assert.False(RackRules.IsLinkUp(s, "link-millbrook", core.Id, remote.Id));

        // Patch Core end without cleaning fibre first -> dirty fibre (amber), still down
        var leadA = RackRules.Patch(core, corePanel.Id, 0, coreRouter.Id, 0, LeadKind.Fibre, dressed: true)!;
        Assert.True(leadA.DirtyFibre);
        Assert.Equal(LampState.Amber, RackRules.PortLamp(core, corePanel, 0));

        // Clean Core fibre port -> Core end green, but remote not patched yet -> link still down
        RackRules.CleanPort(core, corePanel.Id, 0);
        Assert.Equal(LampState.Green, RackRules.PortLamp(core, corePanel, 0));
        Assert.False(RackRules.IsLinkUp(s, "link-millbrook", core.Id, remote.Id));

        // Clean & patch Remote end -> BOTH ends patched & powered -> link is UP!
        RackRules.CleanPort(remote, remPanel.Id, 0);
        RackRules.Patch(remote, remPanel.Id, 0, remRouter.Id, 0, LeadKind.Fibre, dressed: true);
        Assert.True(RackRules.IsLinkUp(s, "link-millbrook", core.Id, remote.Id));

        // Power down remote rack -> link goes DOWN!
        remote.Powered = false;
        Assert.False(RackRules.IsLinkUp(s, "link-millbrook", core.Id, remote.Id));
    }

    [Fact]
    public void Single_fed_box_goes_dark_in_generator_test_while_dual_fed_stays_up()
    {
        var sim = TestContent.NewGame(1983);
        var core = RackRules.EnsureCoreRack(sim.State);

        var rtrA = core.Boxes.First(b => b.Id == "box-router-a");
        var sw = core.Boxes.First(b => b.Id == "box-switch");
        Assert.True(rtrA.PowerA && rtrA.PowerB);
        Assert.True(sw.PowerA && !sw.PowerB);

        // Normal mains: both boxes powered
        Assert.True(RackRules.IsBoxPowered(core, rtrA));
        Assert.True(RackRules.IsBoxPowered(core, sw));

        // Pull mains for Sunday generator test: single-fed switch goes dark, dual-fed router stays lit!
        var dark = RackRules.RunGeneratorTest(core, true);
        Assert.Contains(sw.Id, dark);
        Assert.DoesNotContain(rtrA.Id, dark);
        Assert.False(RackRules.IsBoxPowered(core, sw));
        Assert.True(RackRules.IsBoxPowered(core, rtrA));

        // Plug Power B into the switch -> stays lit on generator test!
        RackRules.ConnectPower(core, sw.Id, feedB: true);
        Assert.True(RackRules.IsBoxPowered(core, sw));
        Assert.Empty(RackRules.RunGeneratorTest(core, true));
    }

    [Fact]
    public void Undressed_leads_add_spaghetti_and_heat_until_dressed_and_roundtrip_in_v42_save()
    {
        var sim = TestContent.NewGame(42);
        var core = RackRules.EnsureCoreRack(sim.State);
        int beforeSpaghetti = RackRules.SpaghettiCount(core);
        int beforeTemp = RackRules.RackTempC(core);
        Assert.True(beforeSpaghetti >= 1);

        foreach (var l in core.Leads.Where(x => !x.Dressed).ToList())
            RackRules.DressLead(core, l.Id);
        Assert.Equal(0, RackRules.SpaghettiCount(core));
        Assert.True(RackRules.RackTempC(core) < beforeTemp);

        var json = SaveCodec.ToJson(sim.State);
        var loaded = SaveCodec.FromJson(json, sim.Content);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.True(loaded.Racks.ContainsKey(RackRules.CoreRackId));
        Assert.Equal(core.Boxes.Count, loaded.Racks[RackRules.CoreRackId].Boxes.Count);
    }
}
