using Telo.Sim.Minigames.Trace;
using Telo.Sim.Net;
using Xunit;

namespace Telo.Sim.Tests;

public class TraceGameTests
{
    [Fact]
    public void Generate_is_deterministic_across_runs()
    {
        var a = TraceGame.Generate(1983, "millbrook", "link-millbrook-core", dualHomed: false);
        var b = TraceGame.Generate(1983, "millbrook", "link-millbrook-core", dualHomed: false);
        Assert.Equal(a.Cause, b.Cause);
        Assert.Equal(a.FaultAtFarEnd, b.FaultAtFarEnd);
        Assert.Equal(a.LampAt(true), b.LampAt(true));
    }

    [Fact]
    public void All_seven_causes_resolve_cleanly_with_proper_fixes_and_zero_defects()
    {
        var pairs = new (TraceCause Cause, TraceFix Proper)[]
        {
            (TraceCause.LooseLead, TraceFix.Reseat),
            (TraceCause.DirtyFibre, TraceFix.CleanFibre),
            (TraceCause.BadLead, TraceFix.SwapSpareLead),
            (TraceCause.CrossedPatch, TraceFix.Repatch),
            (TraceCause.DeadModule, TraceFix.ReplaceModule),
            (TraceCause.SingleFedPower, TraceFix.PlugPowerB),
            (TraceCause.FieldCut, TraceFix.SpliceFieldCut),
        };
        foreach (var (cause, proper) in pairs)
        {
            var g = TraceGame.Generate(42, "eastgate", "link-eastgate-core", dualHomed: true, forceCause: cause);
            var lb = g.LoopbackTest(coreEnd: true);
            Assert.NotEmpty(lb.Hint);
            Assert.True(g.Apply(proper));
            var o = g.Evaluate();
            Assert.True(o.Resolved);
            Assert.Empty(o.Defects);
            Assert.Equal(LampState.Green, g.LampAt(true));
        }
    }

    [Fact]
    public void Chaos_bodges_resolve_with_latent_defect_and_single_fed_refuses_bodge()
    {
        var bodges = new (TraceCause Cause, TraceFix Bodge)[]
        {
            (TraceCause.LooseLead, TraceFix.TapeInPlace),
            (TraceCause.DirtyFibre, TraceFix.BlowOnIt),
            (TraceCause.BadLead, TraceFix.SwapBinLead),
            (TraceCause.CrossedPatch, TraceFix.Relabel),
            (TraceCause.DeadModule, TraceFix.BorrowCustomerModule),
            (TraceCause.FieldCut, TraceFix.TempBinBagJoint),
        };
        foreach (var (cause, bodge) in bodges)
        {
            var g = TraceGame.Generate(7, "millbrook", "link-millbrook-core", dualHomed: false, forceCause: cause);
            Assert.True(g.Apply(bodge));
            var o = g.Evaluate();
            Assert.True(o.Resolved);
            Assert.Single(o.Defects);
        }

        // SingleFedPower has NO bodge ("this is the lesson")
        var pwr = TraceGame.Generate(7, "valley", "link-valley-core", dualHomed: true, forceCause: TraceCause.SingleFedPower);
        Assert.False(pwr.Apply(TraceFix.TapeInPlace));
        Assert.False(pwr.Resolved);
        Assert.True(pwr.Apply(TraceFix.PlugPowerB));
        Assert.True(pwr.Resolved);
    }

    [Fact]
    public void Dual_homed_site_fault_costs_less_satisfaction_than_single_homed()
    {
        var single = TraceGame.Generate(1983, "millbrook", "link-millbrook-core", dualHomed: false, forceCause: TraceCause.FieldCut);
        var dual = TraceGame.Generate(1983, "eastgate", "link-eastgate-core", dualHomed: true, forceCause: TraceCause.FieldCut);

        single.LoopbackTest(coreEnd: true); single.Apply(TraceFix.SpliceFieldCut);
        dual.LoopbackTest(coreEnd: true); dual.Apply(TraceFix.SpliceFieldCut);

        var sOut = single.Evaluate();
        var dOut = dual.Evaluate();
        Assert.True(dOut.SatisfactionCost < sOut.SatisfactionCost,
            $"Expected dual-homed cost ({dOut.SatisfactionCost}) < single-homed cost ({sOut.SatisfactionCost})");
    }

    [Fact]
    public void Night_shift_delegation_handles_easy_causes_and_pages_for_hard_causes()
    {
        var easy = TraceGame.Generate(1983, "valley", "link-valley-core", dualHomed: true, forceCause: TraceCause.DirtyFibre);
        var easyOut = easy.Delegate(1983, accuracyPermille: 850, nightShiftOnly: true);
        Assert.True(easyOut.Resolved);
        Assert.False(easyOut.PagedPlayer);

        var hard = TraceGame.Generate(1983, "farland", "link-farland-kestrel", dualHomed: false, forceCause: TraceCause.FieldCut);
        var hardOut = hard.Delegate(1983, accuracyPermille: 850, nightShiftOnly: true);
        Assert.False(hardOut.Resolved);
        Assert.True(hardOut.PagedPlayer);
    }
}
