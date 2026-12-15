using Telo.Sim.Core;
using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class UpdatePackTests
{
    [Fact]
    public void SB4_steel_frame_cutover_swings_bays_fixes_dark_lines_and_earns_plywood_keepsake()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var lines = new[] { ("c1", "cab-ms"), ("c2", "cab-ms"), ("c3", "cab-cl"), ("c4", "cab-cl") };
        CutoverRules.Start(s, lines);

        // Pre-jumper 3 of 4 lines (skip c4 on purpose so it stays dark after swing!)
        Assert.True(CutoverRules.PreJumper(s, "c1"));
        Assert.True(CutoverRules.PreJumper(s, "c2"));
        Assert.True(CutoverRules.PreJumper(s, "c3"));

        var rng = new DetRng(1983);
        CutoverRules.SwingBay(s, "cab-ms", rng);
        int darkCl = CutoverRules.SwingBay(s, "cab-cl", rng);
        Assert.True(darkCl >= 1);   // un-pre-jumpered c4 is guaranteed dark!
        Assert.False(s.FrameCutover.Completed);

        foreach (var dark in s.FrameCutover.Lines.Where(l => l.DarkAfterSwing).ToList())
            Assert.True(CutoverRules.FixDarkLine(s, dark.CustomerId));

        Assert.True(s.FrameCutover.Completed);
        Assert.True(s.FrameCutover.PlywoodKeepsakeEarned);
    }

    [Fact]
    public void BH1_erlang_b_sizes_trunks_accurately_for_grade_of_service()
    {
        // Classic Erlang-B sanity checks: more trunks strictly lowers blocking; tighter GoS needs more trunks
        double b4 = BusyHourRules.ErlangB(4, 3.0);
        double b8 = BusyHourRules.ErlangB(8, 3.0);
        Assert.True(b8 < b4 && b8 < 0.02);

        int trunks10 = BusyHourRules.SizeTrunks(5.0, BusyHourRules.TargetBlocking(GradeOfService.Budget10Pct));
        int trunks5 = BusyHourRules.SizeTrunks(5.0, BusyHourRules.TargetBlocking(GradeOfService.Standard5Pct));
        int trunks1 = BusyHourRules.SizeTrunks(5.0, BusyHourRules.TargetBlocking(GradeOfService.Tight1Pct));
        Assert.True(trunks10 <= trunks5 && trunks5 <= trunks1);

        var sim = TestContent.NewGame(42);
        for (int i = 0; i < 40; i++)
            sim.State.Customers.Add(new Customer { Id = $"c{i}", Name = $"P{i}", Archetype = "family", Live = true, Installed = true });
        var rep = BusyHourRules.Evaluate(sim.State, GradeOfService.Standard5Pct);
        Assert.True(rep.PeakErlangs > 4.0);
        Assert.True(rep.RecommendedTrunks > rep.CurrentTrunks);
    }

    [Fact]
    public void RC1_delegated_writes_drift_and_records_audit_walk_clears_them_and_saves_v46()
    {
        var sim = TestContent.NewGame(7);
        var s = sim.State;
        var rng = new DetRng(7);
        for (int i = 1; i <= 20; i++)
            RecordsAudit.RecordStaffWrite(s, $"cust-{i}", actualPair: i, accuracyPermille: 850, rng);

        Assert.True(RecordsAudit.OpenDriftCount(s) > 0);
        var first = s.RecordDrifts.First(d => !d.Audited);
        Assert.NotEqual(first.ActualPair, RecordsAudit.RecordedPairOf(s, first.CustomerId, first.ActualPair));

        // Round-trip v46 save before auditing
        var loaded = SaveCodec.FromJson(SaveCodec.ToJson(s), sim.Content);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(RecordsAudit.OpenDriftCount(s), RecordsAudit.OpenDriftCount(loaded));

        // Audit walk fixes every drifted record
        int audited = RecordsAudit.AuditAll(loaded);
        Assert.Equal(RecordsAudit.OpenDriftCount(s), audited);
        Assert.Equal(0, RecordsAudit.OpenDriftCount(loaded));
        Assert.Equal(first.ActualPair, RecordsAudit.RecordedPairOf(loaded, first.CustomerId, first.ActualPair));
    }
}
