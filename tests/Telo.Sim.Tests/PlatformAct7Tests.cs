using Telo.Sim.Build;
using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>
/// FULL3 (Act 7 Complete — The Platform, 2015–20):
/// Verifies Halden NOC Alarm Storm root-cause diagnosis &amp; false-clear penalty, Data Privacy dilemma
/// (Protect vs Monetise) + Regulator clipboard inspection + Chronicle coverage, NezTel merger vs contest-Nadir fork,
/// Solar DC / Edge CDN ops, clean Act 7 -> Act 8 advance, zero Acts 0-6 bleed, and v62 save round-trip / v61 migration.
/// </summary>
public class PlatformAct7Tests
{
    private static Simulation Act7Sim(ulong seed = 1983, long cash = 120_000)
    {
        var sim = TestContent.NewGame(seed);
        var s = sim.State;
        while (s.ActIndex < 7) sim.GodNextAct();
        foreach (var p in sim.Content.Projects.Where(p => p.Act < 7 && !ProjectRules.IsOptional(p)))
        {
            ProjectRules.Finish(s, sim.Content, p);
            if (p.Reward.Region > 0) s.RegionSigned[p.Id] = p.Reward.Region;
        }
        s.Cash = cash;
        return sim;
    }

    [Fact]
    public void StrictlyInactiveInActs0To6()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        Assert.False(PlatformRules.IsUnlocked(s));
        Assert.False(AlarmStormRules.IsUnlocked(s));
        Assert.False(AlarmStormRules.TriggerStorm(s, force: true));
        Assert.False(PlatformRules.DecidePrivacy(s, PrivacyStance.ProtectCustomers).Ok);
        Assert.False(PlatformRules.DecideNezFork(s, NezForkChoice.ContestNadir).Ok);
        PlatformRules.DailyTick(s);
        AlarmStormRules.DailyTick(s);
        Assert.Equal(0, PlatformRules.MonthlyRevenue(s));
        Assert.Equal(0, PlatformRules.MonthlyCost(s));
        Assert.Equal(0, PlatformRules.BonusSubscribers(s));
        Assert.Null(s.AlarmStorm.ActiveStorm);
    }

    [Fact]
    public void AlarmStorm_CascadesAcross42URack_FalseClearPenalises_RootIsolationClearsAndPaysBonus()
    {
        var sim = Act7Sim();
        var s = sim.State;

        Assert.True(AlarmStormRules.TriggerStorm(s, force: true, scenarioId: "bgp-flap"));
        Assert.True(AlarmStormRules.HasActiveStorm(s));
        var st = s.AlarmStorm.ActiveStorm!;
        Assert.Equal("box-router-a", st.RootBoxId);
        Assert.True(AlarmStormRules.IsBoxAlarmed(s, "box-router-a"));
        Assert.True(AlarmStormRules.IsBoxAlarmed(s, "box-switch"));
        Assert.Contains("ALARM STORM", ChronicleRules.CurrentIssue(s, sim.Content).LeadHeadline);

        // Inspecting a symptom box points upstream without clearing the storm
        var sym = AlarmStormRules.InspectBox(s, "box-switch");
        Assert.True(sym.Ok);
        Assert.False(sym.IsRoot);
        Assert.True(AlarmStormRules.IsBoxClearedSymptom(s, "box-switch"));

        // Wrong isolation on symptom box incurs bounce penalty and increments FalseClears (never blocks progress)
        long cashBefore = s.Cash;
        var wrong = AlarmStormRules.IsolateAndClear(s, "box-switch");
        Assert.False(wrong.Ok);
        Assert.False(wrong.Cleared);
        Assert.Equal(1, st.FalseClears);
        Assert.Equal(cashBefore - AlarmStormRules.FalseResetPenalty, s.Cash);
        Assert.True(AlarmStormRules.HasActiveStorm(s));

        // Inspect root box -> confirms ROOT CAUSE, then isolate clears entire storm and pays sloppy bonus
        var rootInspect = AlarmStormRules.InspectBox(s, "box-router-a");
        Assert.True(rootInspect.Ok);
        Assert.True(rootInspect.IsRoot);
        Assert.True(AlarmStormRules.IsBoxRootConfirmed(s, "box-router-a"));

        long beforeClear = s.Cash;
        var clear = AlarmStormRules.IsolateAndClear(s, "box-router-a");
        Assert.True(clear.Ok);
        Assert.True(clear.Cleared);
        Assert.False(AlarmStormRules.HasActiveStorm(s));
        Assert.Equal(1, s.AlarmStorm.StormsCleared);
        Assert.Equal(0, s.AlarmStorm.CleanClears);
        Assert.Equal(beforeClear + AlarmStormRules.SloppyClearBonus, s.Cash);

        // A second storm cleared cleanly with 0 false resets awards full CleanClearBonus
        Assert.True(AlarmStormRules.TriggerStorm(s, force: true, scenarioId: "optic-dirty"));
        long beforeClean = s.Cash;
        Assert.True(AlarmStormRules.IsolateAndClear(s, "box-fibre").Cleared);
        Assert.Equal(2, s.AlarmStorm.StormsCleared);
        Assert.Equal(1, s.AlarmStorm.CleanClears);
        Assert.Equal(beforeClean + AlarmStormRules.CleanClearBonus, s.Cash);
    }

    [Fact]
    public void PrivacyDilemma_ProtectVsMonetise_TriggersRegulatorVisitAndChronicleHeadlines()
    {
        // Path A: Protect Customers (Zero-Logs Charter)
        var simA = Act7Sim(seed: 1983, cash: 50_000);
        var sA = simA.State;
        int subsBefore = sA.TotalSubscribers;
        var resA = PlatformRules.DecidePrivacy(sA, PrivacyStance.ProtectCustomers);
        Assert.True(resA.Ok);
        Assert.Equal(PrivacyStance.ProtectCustomers, sA.Platform.Privacy);
        Assert.Equal(50_000 - PlatformRules.ProtectSetupCost, sA.Cash);
        Assert.Equal(subsBefore + PlatformRules.ProtectBonusSubs, sA.TotalSubscribers);
        Assert.True(sA.Platform.RegulatorVisitPending);
        Assert.Contains("ZERO-LOGS", ChronicleRules.CurrentIssue(sA, simA.Content).LeadHeadline);

        long beforeRegA = sA.Cash;
        var regA = PlatformRules.CompleteRegulatorVisit(sA);
        Assert.True(regA.Ok);
        Assert.False(sA.Platform.RegulatorVisitPending);
        Assert.True(sA.Platform.RegulatorVisited);
        Assert.Equal(beforeRegA + PlatformRules.ProtectRegulatorGrant, sA.Cash);

        // Path B: Monetise Telemetry -> immediate bonus + monthly rev, but Regulator compliance fine
        var simB = Act7Sim(seed: 1983, cash: 50_000);
        var sB = simB.State;
        var resB = PlatformRules.DecidePrivacy(sB, PrivacyStance.MonetiseTelemetry);
        Assert.True(resB.Ok);
        Assert.Equal(50_000 + PlatformRules.MonetiseSigningBonus, sB.Cash);
        Assert.Equal(PlatformRules.MonetiseMonthlyRevenue, PlatformRules.MonthlyRevenue(sB));
        Assert.Contains("TELEMETRY", ChronicleRules.CurrentIssue(sB, simB.Content).LeadHeadline);

        long beforeRegB = sB.Cash;
        var regB = PlatformRules.CompleteRegulatorVisit(sB);
        Assert.True(regB.Ok);
        Assert.Equal(beforeRegB - PlatformRules.MonetiseRegulatorFine, sB.Cash);
    }

    [Fact]
    public void NezFork_ContestNadirVsMerge_AndSolarDcEdgeCdnOps_AdvanceCleanlyToAct8()
    {
        var sim = Act7Sim(seed: 1983, cash: 150_000);
        var s = sim.State;
        var c = sim.Content;

        // Build all three Act 7 projects
        foreach (var pid in new[] { PlatformRules.SolarDcProjectId, PlatformRules.EdgeCdnProjectId, PlatformRules.Ring100GProjectId })
        {
            var proj = c.Project(pid);
            Assert.NotNull(proj);
            ProjectRules.Finish(s, c, proj!);
            if (proj!.Reward.Region > 0) s.RegionSigned[proj.Id] = proj.Reward.Region;
        }

        // Physical site maintenance bonuses work cleanly
        Assert.True(PlatformRules.TuneSolarDc(s).Ok);
        Assert.False(PlatformRules.TuneSolarDc(s).Ok); // idempotent
        Assert.True(PlatformRules.ServiceEdgeCdn(s).Ok);
        Assert.False(PlatformRules.CanServiceEdgeCdn(s)); // weekly cooldown

        // Still blocked from Act 8 until Alarm Storm + Privacy + NezFork + ann-5g gate are met
        s.FiredAnnouncements.Add("ann-5g");
        Assert.False(ActRules.TryAdvance(s, c));
        Assert.Equal(7, s.ActIndex);

        // Resolve Alarm Storm + both strategic decisions
        Assert.True(AlarmStormRules.TriggerStorm(s, force: true, scenarioId: "broadcast-storm"));
        Assert.True(AlarmStormRules.IsolateAndClear(s, "box-switch").Cleared);
        Assert.True(PlatformRules.DecidePrivacy(s, PrivacyStance.ProtectCustomers).Ok);
        Assert.True(PlatformRules.DecideNezFork(s, NezForkChoice.ContestNadir).Ok);
        Assert.Equal(2, PlatformRules.ChoicesMadeCount(s));
        Assert.True(s.TotalSubscribers >= 50_000, $"Expected >=50k subs, got {s.TotalSubscribers}");

        // Clean advance from Act 7 (The Platform) -> Act 8 (Intelligent Infrastructure)
        Assert.True(ActRules.TryAdvance(s, c));
        Assert.Equal(8, s.ActIndex);
        Assert.Equal("act7-intelligent", c.ActAt(s.ActIndex).Id);
    }

    [Fact]
    public void SaveV62_RoundTrip_And_V61Migration()
    {
        var sim = Act7Sim();
        var s = sim.State;
        Assert.True(AlarmStormRules.TriggerStorm(s, force: true, scenarioId: "standby-split"));
        AlarmStormRules.InspectBox(s, "box-router-b");
        PlatformRules.DecidePrivacy(s, PrivacyStance.MonetiseTelemetry);
        PlatformRules.DecideNezFork(s, NezForkChoice.MergeWithNezTel);

        string json = SaveCodec.ToJson(s);
        var loaded = SaveCodec.FromJson(json, sim.Content);
        Assert.True(GameState.CurrentVersion >= 62);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(PrivacyStance.MonetiseTelemetry, loaded.Platform.Privacy);
        Assert.Equal(NezForkChoice.MergeWithNezTel, loaded.Platform.NezFork);
        Assert.NotNull(loaded.AlarmStorm.ActiveStorm);
        Assert.Equal("standby-split", loaded.AlarmStorm.ActiveStorm!.ScenarioId);
        Assert.Contains("box-router-b", loaded.AlarmStorm.ActiveStorm.CheckedBoxes);

        // Migrate v61 save forward cleanly
        string v61Json = json.Replace($"\"version\": {GameState.CurrentVersion}", "\"version\": 61");
        var migrated = SaveCodec.FromJson(v61Json, sim.Content);
        Assert.Equal(GameState.CurrentVersion, migrated.Version);
        Assert.NotNull(migrated.Platform);
        Assert.NotNull(migrated.AlarmStorm);
    }
}
