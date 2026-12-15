using Telo.Sim.Core;
using Telo.Sim.Minigames.Trace;
using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Work;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class DataCentreOpsTests
{
    [Fact]
    public void DC7_Dana_patches_rack_overnight_with_occasional_crossed_lead_and_Moss_plans_shared_duct()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        s.ActIndex = 5;
        s.Cash = 50000;

        // Hire Dana, Moss, and Night Shift via work.json (all have newProblem!)
        Assert.Equal(UpgradeResult.Ok, WorkRules.Upgrade(s, sim.Content, DataCentreOps.DanaWork));
        Assert.Equal(UpgradeResult.Ok, WorkRules.Upgrade(s, sim.Content, DataCentreOps.MossWork));
        Assert.Equal(UpgradeResult.Ok, WorkRules.Upgrade(s, sim.Content, DataCentreOps.NocWork));

        // Dana patches a rack overnight (~1 in 8 leads crossed across seeds)
        int crossed = 0;
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var r = new RackState { Id = $"r-{seed}", Units = 42 };
            string[] links = { "a", "b", "c", "d", "e", "f", "g", "h" };
            var p = RackRules.MountBox(r, "p", RackBoxKind.PatchPanel, 30, "P", 4, links, links)!;
            var rtr = RackRules.MountBox(r, "r", RackBoxKind.Router, 24, "R", 4, links, links)!;
            rtr.PowerA = rtr.PowerB = true;
            crossed += DataCentreOps.DanaOvernight(s, r, p.Id, rtr.Id, seed, accuracyPermille: 875);
        }
        Assert.True(crossed > 0);

        // Moss proposes a pencil string for a single-homed site sharing a road duct -> approve or scrap works
        TopologyRules.EnsureBoard(s);
        var wo = DataCentreOps.MossPlan(s);
        Assert.NotNull(wo);
        var prop = s.Topology.Strings.First(x => x.Id == wo!.StringId);
        Assert.True(prop.ProposedByMoss);
        Assert.NotNull(prop.SharedDuctId);
        Assert.True(DataCentreOps.ApproveMoss(s, prop.Id));
        Assert.Equal(StringStage.Lit, prop.Stage);
    }

    [Fact]
    public void DC7_Night_shift_silences_a_real_fault_until_morning()
    {
        var sim = TestContent.NewGame(42);
        var fault = TraceGame.Generate(42, "millbrook", "link-millbrook-core", dualHomed: false, forceCause: TraceCause.LooseLead);
        var res = DataCentreOps.NightShiftHandle(sim.State, fault, seed: 42, forceSilence: true);
        Assert.False(res.Resolved);
        Assert.False(res.PagedPlayer);
        Assert.NotEmpty(res.Defects);
        Assert.Equal(1, sim.State.DcOps.OvernightSilencedCount);
        Assert.Contains("link-millbrook-core", sim.State.DcOps.SilencedOvernight);
    }

    [Fact]
    public void DC8_Cross_connects_pay_monthly_and_heavy_colo_needs_second_generator_and_saves_v44()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        s.Cash = 10000;
        RackRules.EnsureCoreRack(s);

        long baseBilled = Simulation.MonthBilled(s, sim.Content);
        // Patch two Meet-Me Room cross-connects ($30/mo each = +$60/mo)
        DataCentreOps.AddCrossConnect(s, "Harbour Press", "Eastgate Bank");
        DataCentreOps.AddCrossConnect(s, "Kestrel Shipping", "Farland Ferry");
        Assert.Equal(baseBilled + 60, Simulation.MonthBilled(s, sim.Content));

        // Add 8 colo racks -> pushes load over 18 kW single generator limit!
        for (int i = 0; i < 8; i++) DataCentreOps.InstallColo(s, $"Colo Co {i + 1}");
        Assert.True(DataCentreOps.PlantLoadKw(s) > DataCentreOps.BaseGeneratorKw);
        Assert.True(DataCentreOps.NeedsSecondGenerator(s));
        Assert.Equal(baseBilled + 60 + 8 * DataCentreOps.ColoMonthlyFee, Simulation.MonthBilled(s, sim.Content));

        // Commission second standby generator -> capacity doubles to 36 kW, overload cleared!
        Assert.True(DataCentreOps.InstallSecondGenerator(s));
        Assert.False(DataCentreOps.NeedsSecondGenerator(s));

        // Remote hands pays cash
        var rng = new DetRng(7);
        var rh = DataCentreOps.SpawnRemoteHands(s, rng);
        long cashBefore = s.Cash;
        Assert.True(DataCentreOps.CompleteRemoteHands(s, rh.Id, rush: false, rng));
        Assert.Equal(cashBefore + rh.Pay, s.Cash);

        // Save v44 round-trip preserves cross-connects, colo, and 2nd generator
        var json = SaveCodec.ToJson(s);
        var loaded = SaveCodec.FromJson(json, sim.Content);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(2, loaded.DcOps.CrossConnects.Count);
        Assert.True(loaded.DcOps.HasSecondGenerator);
        Assert.Equal(8, loaded.ColoRacks);
    }
}
