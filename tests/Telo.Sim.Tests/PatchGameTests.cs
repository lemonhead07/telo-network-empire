using Telo.Sim.Minigames.Patch;
using Telo.Sim.Net;
using Xunit;

namespace Telo.Sim.Tests;

public class PatchGameTests
{
    [Fact]
    public void Generate_is_deterministic_and_produces_crossed_ports()
    {
        var a = PatchGame.Generate(1983, leads: 6);
        var b = PatchGame.Generate(1983, leads: 6);
        Assert.Equal(a.Slots.Count, b.Slots.Count);
        Assert.True(a.CrossedCount >= 2);
        for (int i = 0; i < a.Slots.Count; i++)
            Assert.Equal(a.Slots[i].ActualSite, b.Slots[i].ActualSite);
    }

    [Fact]
    public void Player_tests_and_swaps_crossed_leads_cleanly_with_zero_defects()
    {
        var g = PatchGame.Generate(42, leads: 6);
        Assert.False(g.AllUp);

        // Test every crossed port to read who is actually on the far end, then swap into place
        for (int i = 0; i < g.Slots.Count; i++)
        {
            var msg = g.TestPlug(i);
            Assert.NotEmpty(msg);
            if (g.Slots[i].ActualSite != g.Slots[i].ExpectedSite)
            {
                int target = g.Slots.FindIndex(s => s.ActualSite == g.Slots[i].ExpectedSite);
                Assert.True(g.Swap(i, target));
            }
        }

        var outcome = g.Evaluate();
        Assert.True(outcome.Complete);
        Assert.Empty(outcome.Defects);
        Assert.False(outcome.Delegated);
    }

    [Fact]
    public void Chaos_relabel_bodge_completes_quickly_and_leaves_latent_defect()
    {
        var g = PatchGame.Generate(7, leads: 6);
        foreach (var s in g.Slots.Where(x => x.State == PatchPortState.Crossed).ToList())
            Assert.True(g.RelabelBodge(s.PortIndex));

        var outcome = g.Evaluate();
        Assert.True(outcome.Complete);
        Assert.NotEmpty(outcome.Defects);
        Assert.Equal(0, outcome.OvertimeMinutes);
    }

    [Fact]
    public void Crew_patched_rack_can_come_up_crossed_and_delegate_leaves_occasional_defects()
    {
        // Crew patching a real RackState at 850 permille across seeds produces two-tone crossed lamps
        int totalCrossed = 0;
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var sim = TestContent.NewGame(seed);
            var r = RackRules.EnsureRack(sim.State, "rack-test", "halden", "TEST", 42);
            string[] links = { "l1", "l2", "l3", "l4", "l5", "l6" };
            var panel = RackRules.MountBox(r, "p", RackBoxKind.PatchPanel, 30, "PANEL", 4, links, links)!;
            var router = RackRules.MountBox(r, "r", RackBoxKind.Router, 24, "ROUTER", 4, links, links)!;
            router.PowerA = router.PowerB = true;
            totalCrossed += PatchGame.CrewPatchRack(r, panel.Id, router.Id, seed, accuracyPermille: 850);
            if (totalCrossed > 0)
            {
                bool hasTwoTone = Enumerable.Range(0, 6).Any(i => RackRules.PortLamp(r, router, i) == LampState.TwoTone);
                Assert.True(hasTwoTone);
                break;
            }
        }
        Assert.True(totalCrossed > 0);

        // Delegating PatchGame across seeds produces at least one latent defect at 85% accuracy
        int delegatedDefects = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var g = PatchGame.Generate(seed, leads: 8, fromCrew: true);
            var o = g.Delegate(seed + 100, accuracyPermille: 850);
            Assert.True(o.Complete);
            Assert.True(o.Delegated);
            delegatedDefects += o.Defects.Count;
        }
        Assert.True(delegatedDefects > 0);
    }
}
