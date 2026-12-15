using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class TopologyTests
{
    [Fact]
    public void Cut_on_single_homed_site_darkens_it_while_dual_homed_site_stays_up()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        TopologyRules.EnsureBoard(s);

        // Valley & Eastgate form a triangle with Core -> both are dual-homed!
        Assert.True(TopologyRules.IsDualHomed(s, "valley"));
        Assert.True(TopologyRules.IsDualHomed(s, "eastgate"));
        // Millbrook only has millbrook <-> core -> single-homed!
        Assert.False(TopologyRules.IsDualHomed(s, "millbrook"));

        // Cutting eastgate <-> core leaves Eastgate UP via valley!
        TopologyRules.CutString(s, "link-eastgate-core", "plough");
        Assert.True(TopologyRules.IsReachable(s, "eastgate"));

        // Cutting millbrook <-> core DARKENS Millbrook!
        TopologyRules.CutString(s, "link-millbrook-core", "storm");
        Assert.False(TopologyRules.IsReachable(s, "millbrook"));
        Assert.Contains("millbrook", TopologyRules.DarkPins(s));

        // Repair & add a second ring string (millbrook <-> eastgate) -> now Millbrook is dual-homed and survives a cut!
        TopologyRules.RepairCut(s, "link-eastgate-core");
        TopologyRules.RepairCut(s, "link-millbrook-core");
        var wo = TopologyRules.PlanString(s, "millbrook", "eastgate", LinkKind.Fibre);
        Assert.NotNull(wo);
        // Planned (pencil grey) string does NOT provide live resilience yet
        Assert.False(TopologyRules.IsDualHomed(s, "millbrook"));
        // Build & light it -> now Millbrook is dual-homed and stays up if millbrook <-> core is cut!
        Assert.True(TopologyRules.BuildString(s, wo!.StringId, autoLight: true));
        Assert.True(TopologyRules.IsDualHomed(s, "millbrook"));
        TopologyRules.CutString(s, "link-millbrook-core", "storm again");
        Assert.True(TopologyRules.IsReachable(s, "millbrook"));
    }

    [Fact]
    public void Planning_a_string_prints_work_order_and_ocean_rule_enforced_and_saves_v43()
    {
        var sim = TestContent.NewGame(7);
        var s = sim.State;
        TopologyRules.EnsureBoard(s);

        // Farland across the sea refuses copper/fibre, accepts Ocean cable
        Assert.Null(TopologyRules.PlanString(s, "farland", "core", LinkKind.Fibre));
        var ocean = TopologyRules.PlanString(s, "farland", "core", LinkKind.Ocean);
        Assert.NotNull(ocean);
        Assert.Contains(s.Topology.WorkOrders, w => w.Id == ocean!.Id && !w.Done);

        // Save v43 round-trip preserves topology strings and work orders
        var json = SaveCodec.ToJson(s);
        var loaded = SaveCodec.FromJson(json, sim.Content);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Contains(loaded.Topology.Strings, x => x.Id == ocean!.StringId && x.Stage == StringStage.Planned);
        Assert.Contains(loaded.Topology.WorkOrders, w => w.Id == ocean!.Id);
    }

    [Fact]
    public void Shared_duct_cut_takes_out_both_strings_at_once()
    {
        var sim = TestContent.NewGame(42);
        var s = sim.State;
        TopologyRules.EnsureBoard(s);
        var w1 = TopologyRules.PlanString(s, "cold", "core", LinkKind.Fibre, proposedByMoss: true, sharedDuctId: "duct-west")!;
        var w2 = TopologyRules.PlanString(s, "cold", "eastgate", LinkKind.Fibre, proposedByMoss: true, sharedDuctId: "duct-west")!;
        TopologyRules.BuildString(s, w1.StringId, autoLight: true);
        TopologyRules.BuildString(s, w2.StringId, autoLight: true);

        var cut = TopologyRules.CutString(s, w1.StringId, "digger under West Road");
        Assert.Contains(w1.StringId, cut);
        Assert.Contains(w2.StringId, cut);
    }
}
