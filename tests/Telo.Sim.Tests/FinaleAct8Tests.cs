using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>
/// FULL4 Act 8 Complete — Intelligent Infrastructure, 2034 Blackout Finale &amp; Exchange 0 Epilogue tests (v63).
/// </summary>
public class FinaleAct8Tests
{
    private static Simulation Act8Sim(ulong seed = 1983)
    {
        var sim = Simulation.NewGame(TestContent.Db, seed);
        var s = sim.State;
        s.ActIndex = 8;
        s.WorldYear = 2022;
        s.Cash = 250_000;
        s.HasDepot = true;
        s.MessagesWaiting = 0;
        s.JobsDone = 1;
        s.Customers.Add(new Customer { Id = "c-1", Name = "Dot Brennan", Archetype = "tech-inexperienced", LotId = "lot-n1", MonthlyFee = 18, Live = true, Installed = true, SocketFitted = true });
        foreach (var p in TestContent.Db.Projects.Where(p => p.Act < 8 && !ProjectRules.IsOptional(p)))
        {
            ProjectRules.Finish(s, TestContent.Db, p);
            if (p.Reward.Region > 0) s.RegionSigned[p.Id] = p.Reward.Region;
        }
        SwitchRules.LandAlreadyBuilt(s, TestContent.Db);
        s.Ledger["prem-adeyemi-farm"] = new PromiseRecord { Status = PromiseStatus.Served };
        SpectrumAuctionRules.EnsureOpen(s);
        SpectrumAuctionRules.StateOf(s, "band-900").Status = SpectrumBlockStatus.WonByPlayer;
        // Upgrade work ladders so we can verify 2034 Blackout drops them to manual rung 0 and restores them cleanly
        foreach (var w in TestContent.Db.Work.Keys)
            s.WorkStage[w] = TestContent.Db.Work[w].Stages.Count - 1;
        return sim;
    }

    [Fact]
    public void Acts_0_To_7_Remain_Completely_Unaffected_By_Act8_Finale_Rules()
    {
        var sim = Simulation.NewGame(TestContent.Db, 1983);
        var s = sim.State;
        for (int act = 0; act <= 7; act++)
        {
            s.ActIndex = act;
            FinaleRules.DailyTick(s, TestContent.Db);
            Assert.False(FinaleRules.IsUnlocked(s));
            Assert.False(FinaleRules.IsBlackoutActive(s));
            Assert.Equal(0, FinaleRules.MonthlyRevenue(s));
            Assert.Equal(0, FinaleRules.MonthlyCost(s));
            Assert.Equal(0, FinaleRules.BonusSubscribers(s));
            Assert.False(FinaleRules.TriggerBlackout(s).Ok);
            Assert.False(OrbitRules.EnableSolarShield(s).Ok);
        }
    }

    [Fact]
    public void Orbital_Solar_Shield_Protects_Constellation_While_Unshielded_Enters_Safe_Mode()
    {
        // Case A: Shielded constellation rides out the 2034 CME and stays earning revenue post-blackout
        var simA = Act8Sim(7);
        var sA = simA.State;
        Assert.True(OrbitRules.BuildGroundDish(sA).Ok);
        Assert.True(OrbitRules.LaunchSatellite(sA).Ok);
        Assert.True(OrbitRules.LaunchSatellite(sA).Ok);
        Assert.True(OrbitRules.EnableSolarShield(sA).Ok);
        Assert.True(sA.Orbit.SolarShieldActive);

        Assert.True(FinaleRules.TriggerBlackout(sA).Ok);
        Assert.False(sA.Orbit.SatellitesInSafeMode);
        Assert.Equal(0, OrbitRules.MonthlyRevenue(sA)); // paused only while terrestrial grid is blacked out

        // Complete all 3 blackout steps -> earns ShieldedOrbitBonus on top of RecoveryGrant
        long before = sA.Cash;
        Assert.True(FinaleRules.CompleteBlackoutStep(sA, TestContent.Db, BlackoutStep.RoomSwitchboard).Ok);
        Assert.True(FinaleRules.CompleteBlackoutStep(sA, TestContent.Db, BlackoutStep.StreetCopper).Ok);
        Assert.True(FinaleRules.CompleteBlackoutStep(sA, TestContent.Db, BlackoutStep.HaldenBlackStart).Ok);
        long expected = FinaleRules.SwitchboardStepReward + FinaleRules.CopperStepReward + FinaleRules.HaldenStepReward
                      + FinaleRules.RecoveryGrant + FinaleRules.ShieldedOrbitBonus;
        Assert.Equal(before + expected, sA.Cash);
        Assert.Equal(2 * OrbitRules.MonthlyRevenuePerSatellite, OrbitRules.MonthlyRevenue(sA));

        // Case B: Unshielded satellite trips into Safe Mode on storm hit, pausing revenue until recovered
        var simB = Act8Sim(42);
        var sB = simB.State;
        Assert.True(OrbitRules.BuildGroundDish(sB).Ok);
        Assert.True(OrbitRules.LaunchSatellite(sB).Ok);
        Assert.True(FinaleRules.TriggerBlackout(sB).Ok);
        Assert.True(sB.Orbit.SatellitesInSafeMode);
        Assert.Equal(0, OrbitRules.MonthlyRevenue(sB));
        Assert.True(OrbitRules.RecoverFromSafeMode(sB).Ok);
        Assert.False(sB.Orbit.SatellitesInSafeMode);
    }

    [Fact]
    public void Blackout_2034_Drops_All_Automation_To_Manual_Rung0_And_Restores_Cleanly_After_3_Craft_Steps()
    {
        var sim = Act8Sim(1983);
        var s = sim.State;
        var c = TestContent.Db;

        // Before Blackout: every upgraded work kind is above manual stage 0
        var workIds = c.Work.Keys.Where(id => c.Work[id].Stages.Count > 1).ToList();
        Assert.NotEmpty(workIds);
        foreach (var id in workIds)
            Assert.NotEqual(WorkMode.Manual, WorkRules.Current(s, c, id).Mode);

        // Exchange 0 is locked before Blackout is overcome
        var ex0 = c.Project(FinaleRules.ExchangeZeroProjectId)!;
        Assert.NotNull(ProjectRules.Locked(s, c, ex0));

        // Finish Act 8 pre-blackout chain -> Solar-Storm Safe Mode triggers the 2034 Blackout automatically
        ProjectRules.Finish(s, c, c.Project(FinaleRules.Port5GProjectId)!);
        ProjectRules.Finish(s, c, c.Project(FinaleRules.SensorMeshProjectId)!);
        ProjectRules.Finish(s, c, c.Project(FinaleRules.SolarSafeProjectId)!);

        Assert.True(FinaleRules.IsBlackoutActive(s));
        Assert.True(s.WorldYear >= 2034);

        // Every work ladder dropped cleanly back to manual 1983 rung 0 without erasing WorkStage
        foreach (var id in workIds)
        {
            Assert.Equal(c.Work[id].Stages[0], WorkRules.Current(s, c, id));
            Assert.True(s.WorkStage[id] > 0);
        }
        Assert.Equal(30, WorkRules.UnpaidPermille(s, c));
        Assert.StartsWith(Guidance.BlackoutPrefix, Guidance.Next(s, c).Text);
        Assert.Contains("2034 SOLAR SUPERSTORM", ChronicleRules.CurrentIssue(s, c).LeadHeadline);

        // Complete the 3 hands-on craft steps -> automation snaps right back, Archive granted for Exchange 0
        Assert.True(FinaleRules.CompleteBlackoutStep(s, c, BlackoutStep.RoomSwitchboard).Ok);
        Assert.False(FinaleRules.CompleteBlackoutStep(s, c, BlackoutStep.RoomSwitchboard).Ok); // no double credit
        Assert.Equal(1, FinaleRules.BlackoutStepsDone(s));
        Assert.True(FinaleRules.CompleteBlackoutStep(s, c, BlackoutStep.StreetCopper).Ok);
        Assert.Equal(2, FinaleRules.BlackoutStepsDone(s));
        Assert.True(FinaleRules.CompleteBlackoutStep(s, c, BlackoutStep.HaldenBlackStart).Ok);

        Assert.Equal(BlackoutPhase.Resolved, s.Finale.Blackout);
        Assert.False(FinaleRules.IsBlackoutActive(s));
        Assert.True(s.WorldYear >= 2035);
        Assert.True(s.Archive >= 100);
        Assert.Equal(EntryStatus.Readable, s.Entries[FinaleRules.ExchangeZeroAlmanacId]);

        foreach (var id in workIds)
            Assert.NotEqual(WorkMode.Manual, WorkRules.Current(s, c, id).Mode);

        // Exchange 0 is now unlocked!
        Assert.Null(ProjectRules.Locked(s, c, ex0));
    }

    [Fact]
    public void Exchange_Zero_Reveal_And_Epilogue_Read_Real_Lifetime_State_And_Open_Sandbox()
    {
        var sim = Act8Sim(1983);
        var s = sim.State;
        var c = TestContent.Db;

        // Make distinct Act 7 choices and orbital/sensor progress to confirm Epilogue reads them faithfully
        Assert.True(PlatformRules.DecidePrivacy(s, PrivacyStance.ProtectCustomers).Ok);
        Assert.True(PlatformRules.CompleteRegulatorVisit(s).Ok);
        Assert.True(PlatformRules.DecideNezFork(s, NezForkChoice.ContestNadir).Ok);
        Assert.True(OrbitRules.BuildGroundDish(s).Ok);
        Assert.True(OrbitRules.LaunchSatellite(s).Ok);
        Assert.True(OrbitRules.EnableSolarShield(s).Ok);

        ProjectRules.Finish(s, c, c.Project(FinaleRules.Port5GProjectId)!);
        ProjectRules.Finish(s, c, c.Project(FinaleRules.SensorMeshProjectId)!);
        Assert.True(FinaleRules.ServiceSensorMesh(s).Ok);
        ProjectRules.Finish(s, c, c.Project(FinaleRules.SolarSafeProjectId)!);

        Assert.True(FinaleRules.CompleteBlackoutStep(s, c, BlackoutStep.RoomSwitchboard).Ok);
        Assert.True(FinaleRules.CompleteBlackoutStep(s, c, BlackoutStep.StreetCopper).Ok);
        Assert.True(FinaleRules.CompleteBlackoutStep(s, c, BlackoutStep.HaldenBlackStart).Ok);

        // Cannot open Exchange 0 before finishing its work order
        Assert.False(FinaleRules.OpenExchangeZero(s, c).Ok);

        ProjectRules.Finish(s, c, c.Project(FinaleRules.ExchangeZeroProjectId)!);
        Assert.StartsWith(Guidance.FinalePrefix, Guidance.Next(s, c).Text);

        var open = FinaleRules.OpenExchangeZero(s, c);
        Assert.True(open.Ok);
        Assert.Contains(FinaleRules.LidNote, open.Message);
        Assert.True(s.Finale.ExchangeZeroOpened);
        Assert.True(s.Finale.SandboxActive);
        Assert.Equal(EntryStatus.Recalled, s.Entries[FinaleRules.ExchangeZeroAlmanacId]);

        var report = FinaleRules.BuildEpilogue(s, c);
        Assert.Contains("1983", report.SpanText);
        Assert.Contains("2035", report.SpanText);
        Assert.Contains("ZERO-LOGS CHARTER", report.PrivacyVerdict);
        Assert.Contains("CONTESTED NADIR", report.NezVerdict);
        Assert.Contains(FinaleRules.LidNote, report.RevealQuote);
        Assert.Contains("OPEN SANDBOX ACTIVE", report.SandboxLine);
        Assert.Equal(1, report.SatellitesLaunched);
        Assert.True(report.OrbitShielded);
        Assert.True(report.ProjectsDone >= 10);
        Assert.Contains("EXCHANGE 0 OPENED", ChronicleRules.CurrentIssue(s, c).LeadHeadline);
        Assert.Contains("Open Sandbox", Guidance.Quiet(s, c));
    }

    [Fact]
    public void Save_V63_RoundTrips_Finale_And_Migrates_Cleanly_From_V60_To_V63()
    {
        var sim = Act8Sim(77);
        var s = sim.State;
        var c = TestContent.Db;
        Assert.True(OrbitRules.BuildGroundDish(s).Ok);
        Assert.True(OrbitRules.EnableSolarShield(s).Ok);
        Assert.True(FinaleRules.TriggerBlackout(s).Ok);
        Assert.True(FinaleRules.CompleteBlackoutStep(s, c, BlackoutStep.RoomSwitchboard).Ok);

        string json = SaveCodec.ToJson(s);
        var loaded = SaveCodec.FromJson(json, c);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(63, loaded.Version);
        Assert.Equal(BlackoutPhase.Active, loaded.Finale.Blackout);
        Assert.True(loaded.Finale.StepRoomSwitchboard);
        Assert.False(loaded.Finale.StepStreetCopper);
        Assert.True(loaded.Orbit.SolarShieldActive);

        // Migrate a v60 save (pre-FULL2/FULL3/FULL4) cleanly all the way to v63
        string v60Json = """{"version":60,"seed":1983,"rngState":1983,"day":400,"actIndex":2,"cash":2500}""";
        var migrated = SaveCodec.FromJson(v60Json, c);
        Assert.Equal(GameState.CurrentVersion, migrated.Version);
        Assert.NotNull(migrated.Spectrum);
        Assert.NotNull(migrated.Platform);
        Assert.NotNull(migrated.AlarmStorm);
        Assert.NotNull(migrated.Finale);
        Assert.NotNull(migrated.Orbit);
        Assert.Equal(BlackoutPhase.Dormant, migrated.Finale.Blackout);
    }
}
