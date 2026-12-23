using Telo.Sim.Almanac;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public enum BlackoutPhase { Dormant = 0, Active = 1, Resolved = 2 }

public enum BlackoutStep { RoomSwitchboard = 0, StreetCopper = 1, HaldenBlackStart = 2 }

/// <summary>Persistent state for FULL4 Act 8 Intelligent Infrastructure, 2034 Blackout Finale &amp; Exchange 0 (v63).</summary>
public sealed class FinaleState
{
    public BlackoutPhase Blackout { get; set; } = BlackoutPhase.Dormant;
    public int BlackoutStartedDay { get; set; } = -1;
    public int BlackoutResolvedDay { get; set; } = -1;
    public bool StepRoomSwitchboard { get; set; }
    public bool StepStreetCopper { get; set; }
    public bool StepHaldenBlackStart { get; set; }
    public bool ExchangeZeroOpened { get; set; }
    public int ExchangeZeroOpenedDay { get; set; } = -1;
    public bool EpilogueRead { get; set; }
    public bool SandboxActive { get; set; }
    public bool Act8Briefed { get; set; }
    public bool SensorMeshCalibrated { get; set; }
    public int SensorMeshLastServiceDay { get; set; } = -1;
}

/// <summary>Pure derived lifetime dossier displayed in-hand upon opening Exchange 0 (FULL4).</summary>
public sealed record EpilogueReport(
    string SpanText,
    int DaysPlayed,
    long Cash,
    int TotalSubscribers,
    int LiveSubscribers,
    int ProjectsDone,
    int MilestonesEarned,
    int MilestonesTotal,
    int QuestsDone,
    int QuestsTotal,
    int CertificationsEarned,
    int CertificationsTotal,
    int SatellitesLaunched,
    bool OrbitShielded,
    int AlarmStormsCleared,
    int BlackoutDaysTaken,
    int LoansRepaid,
    int WondersDiscovered,
    float VanOdometerKm,
    string PrivacyVerdict,
    string NezVerdict,
    string RevealQuote,
    string SandboxLine);

/// <summary>
/// Pure simulation rules for Act 8 Complete — Intelligent Infrastructure &amp; 2034 Blackout Finale (FULL4, saves v63):
/// - Strictly no-op in Acts 0–7 (zero drift on ScriptPlayerTests, cash bands, or earlier saves).
/// - 2034 Blackout Crisis: when Solar-Storm Safe Mode finishes (or triggered in tests), geomagnetic surge drops
///   all earned automation (WorkRules.Current) back to manual 1983 rung 0 until the player completes 3 hands-on
///   craft restorations: 1983 Room Switchboard manual patch, Main St Copper Backup jumper, and Halden 42U Core cold start.
/// - Resolving the Blackout restores every automation upgrade untouched, awards recovery commendation + 100 Archive,
///   and unlocks PIP's final Almanac page &amp; Exchange 0 behind 1 Main Street.
/// - Opening Exchange 0 reveals the 1983 handwritten lid note ("START HERE, DON'T FORGET THE DRIP LOOP" — you are Nez),
///   generates the personalised Epilogue dossier reading real lifetime state, and opens endless sandbox play.
/// </summary>
public static class FinaleRules
{
    public const string Port5GProjectId = "proj-port-5g";
    public const string SensorMeshProjectId = "proj-sensor-mesh";
    public const string SolarSafeProjectId = "proj-solar-safe";
    public const string ExchangeZeroProjectId = "proj-exchange-zero";
    public const string ExchangeZeroAlmanacId = "alm-exchange0";

    public const long SwitchboardStepReward = 600;
    public const long CopperStepReward = 600;
    public const long HaldenStepReward = 800;
    public const long RecoveryGrant = 3_000;
    public const long ShieldedOrbitBonus = 1_800;
    public const long SensorServiceBonus = 520;
    public const int SensorServiceCooldownDays = 10;
    public const long SensorMonthlyRevenue = 350;
    public const long PostBlackoutMonthlyBonus = 500;
    public const int PostBlackoutBonusSubs = 2_500;
    public const int ExchangeZeroBonusSubs = 1_000;

    public const string LidNote = "START HERE, DON'T FORGET THE DRIP LOOP.";

    public static bool IsUnlocked(GameState s) => s.ActIndex >= 8;

    public static bool IsBlackoutActive(GameState s) =>
        s.ActIndex >= 8 && s.Finale?.Blackout == BlackoutPhase.Active;

    public static int BlackoutStepsDone(GameState s)
    {
        var f = s.Finale;
        if (f is null) return 0;
        return (f.StepRoomSwitchboard ? 1 : 0)
             + (f.StepStreetCopper ? 1 : 0)
             + (f.StepHaldenBlackStart ? 1 : 0);
    }

    public static bool IsStepDone(GameState s, BlackoutStep step)
    {
        var f = s.Finale;
        if (f is null) return false;
        return step switch
        {
            BlackoutStep.RoomSwitchboard => f.StepRoomSwitchboard,
            BlackoutStep.StreetCopper => f.StepStreetCopper,
            BlackoutStep.HaldenBlackStart => f.StepHaldenBlackStart,
            _ => false,
        };
    }

    public static BlackoutStep? NextBlackoutStep(GameState s)
    {
        if (!IsBlackoutActive(s)) return null;
        var f = s.Finale!;
        if (!f.StepRoomSwitchboard) return BlackoutStep.RoomSwitchboard;
        if (!f.StepStreetCopper) return BlackoutStep.StreetCopper;
        if (!f.StepHaldenBlackStart) return BlackoutStep.HaldenBlackStart;
        return null;
    }

    public static string StepTitle(BlackoutStep step) => step switch
    {
        BlackoutStep.RoomSwitchboard => "1983 Switchboard Manual Patch (1 Main Street room)",
        BlackoutStep.StreetCopper => "Main Street Bare-Copper Backup Jumper (outside HQ)",
        BlackoutStep.HaldenBlackStart => "Halden 42U Core Cold Black-Start (Halden Hall)",
        _ => "Manual Recovery",
    };

    public static void DailyTick(GameState s, ContentDb c)
    {
        if (!IsUnlocked(s)) return;
        s.Finale ??= new();

        if (!s.Finale.Act8Briefed)
        {
            s.Finale.Act8Briefed = true;
            s.Emit(EventKind.Milestone,
                "ACT 8 — INTELLIGENT INFRASTRUCTURE (2020–35): Deploy Port Private 5G at Farland, City Sensor Mesh on Main Street, and Solar-Storm Safe Mode at Halden.",
                "act8-start");
        }

        // Automatically trigger the 2034 Geomagnetic Blackout once Solar-Storm Safe Mode is built.
        if (s.Finale.Blackout == BlackoutPhase.Dormant && ProjectRules.Done(s, SolarSafeProjectId))
        {
            TriggerBlackout(s, force: false);
        }

        // Keep PIP's final Exchange 0 page readable once the Blackout is survived.
        if (s.Finale.Blackout == BlackoutPhase.Resolved
            && c.Almanac.ContainsKey(ExchangeZeroAlmanacId)
            && s.Entries.GetValueOrDefault(ExchangeZeroAlmanacId) == EntryStatus.Sealed)
        {
            AlmanacRules.RefreshStatuses(s, c);
        }
    }

    /// <summary>Starts the 2034 Blackout crisis, dropping all automation to manual 1983 craft until the 3 manual steps finish.</summary>
    public static (bool Ok, string Message) TriggerBlackout(GameState s, bool force = false)
    {
        if (!IsUnlocked(s)) return (false, "The 2034 Blackout occurs in Act 8.");
        s.Finale ??= new();
        if (s.Finale.Blackout == BlackoutPhase.Active)
            return (false, "The 2034 Geomagnetic Blackout is already underway.");
        if (s.Finale.Blackout == BlackoutPhase.Resolved && !force)
            return (false, "The 2034 Blackout has already been overcome.");

        s.Finale.Blackout = BlackoutPhase.Active;
        s.Finale.BlackoutStartedDay = s.Day;
        s.Finale.BlackoutResolvedDay = -1;
        s.Finale.StepRoomSwitchboard = false;
        s.Finale.StepStreetCopper = false;
        s.Finale.StepHaldenBlackStart = false;
        s.WorldYear = Math.Max(s.WorldYear, 2034);

        string orbitNote = OrbitRules.OnSolarStormHit(s);

        s.Emit(EventKind.Defect,
            $"2034 GEOMAGNETIC BLACKOUT! Coronal mass ejection knocked every automated console offline — all work dropped back to manual 1983 craft. Restore: 1) Room Switchboard manual patch, 2) Main St Copper Backup, 3) Halden 42U Core Black-Start! {orbitNote}",
            "blackout-2034");
        return (true, $"2034 BLACKOUT ACTIVE! All automation offline — manual 1983 craft required. {orbitNote}");
    }

    /// <summary>Completes one of the three physical hands-on 2034 Blackout restoration steps.</summary>
    public static (bool Ok, string Message) CompleteBlackoutStep(GameState s, ContentDb c, BlackoutStep step)
    {
        if (!IsBlackoutActive(s))
            return (false, "No active geomagnetic blackout right now.");
        s.Finale ??= new();
        if (IsStepDone(s, step))
            return (false, $"{StepTitle(step)} is already restored.");

        long reward;
        string stepMsg;
        switch (step)
        {
            case BlackoutStep.RoomSwitchboard:
                s.Finale.StepRoomSwitchboard = true;
                reward = SwitchboardStepReward;
                stepMsg = "1983 timber switchboard patched by hand! Hospital & borough emergency ring tones live again (+$600).";
                break;
            case BlackoutStep.StreetCopper:
                s.Finale.StepStreetCopper = true;
                reward = CopperStepReward;
                stepMsg = "Main Street bare-copper backup ring jumpered clean! Analog voice traffic flowing down the valley (+$600).";
                break;
            case BlackoutStep.HaldenBlackStart:
                s.Finale.StepHaldenBlackStart = true;
                reward = HaldenStepReward;
                stepMsg = "Halden 42U Core cold-started off manual breakers! National backbone optical lock restored (+$800).";
                break;
            default:
                return (false, "Unknown blackout recovery step.");
        }

        s.Cash += reward;
        s.Emit(EventKind.Milestone, $"2034 BLACKOUT ({BlackoutStepsDone(s)}/3): {stepMsg}", $"blackout-step-{step}");

        if (BlackoutStepsDone(s) < 3)
            return (true, $"Restored {BlackoutStepsDone(s)}/3: {stepMsg}");

        // All 3 hands-on steps done -> Blackout resolved, automation snaps back cleanly!
        s.Finale.Blackout = BlackoutPhase.Resolved;
        s.Finale.BlackoutResolvedDay = s.Day;
        s.WorldYear = Math.Max(s.WorldYear, 2035);

        bool shielded = s.Orbit?.SolarShieldActive == true;
        long totalGrant = RecoveryGrant + (shielded ? ShieldedOrbitBonus : 0);
        s.Cash += totalGrant;
        s.ArchiveMilli += 100_000; // Guarantees PIP's final Almanac page ("Exchange 0") can be recalled immediately.

        if (s.Orbit?.SatellitesInSafeMode == true)
            OrbitRules.RecoverFromSafeMode(s);

        AlmanacRules.RefreshStatuses(s, c);

        string shieldLine = shielded ? $" (+${ShieldedOrbitBonus:N0} Shielded Constellation bonus)" : "";
        string doneMsg = $"ALL LIGHTS BACK ON! Automation restored across the valley (+${totalGrant:N0}{shieldLine}, +100 Archive). PIP's last Almanac page ('Exchange 0') is readable — inspect the weathered 1983 junction box beside 1 Main Street!";
        s.Emit(EventKind.Milestone, doneMsg, "blackout-resolved");
        return (true, doneMsg);
    }

    public static bool CanOpenExchangeZero(GameState s) =>
        IsUnlocked(s)
        && s.Finale?.Blackout == BlackoutPhase.Resolved
        && ProjectRules.Done(s, ExchangeZeroProjectId);

    /// <summary>Opens the weathered 1983 Exchange 0 pedestal, reveals you are Nez, and enters open sandbox mode.</summary>
    public static (bool Ok, string Message) OpenExchangeZero(GameState s, ContentDb c)
    {
        if (!IsUnlocked(s))
            return (false, "Exchange 0 belongs to Act 8.");
        s.Finale ??= new();
        if (s.Finale.Blackout != BlackoutPhase.Resolved)
            return (false, "Survive and clear the 2034 Blackout before opening Exchange 0.");
        if (!ProjectRules.Done(s, ExchangeZeroProjectId))
            return (false, "Complete the Exchange 0 work order beside 1 Main Street first.");

        if (s.Finale.ExchangeZeroOpened)
        {
            s.Finale.EpilogueRead = true;
            return (true, $"Inside the 1983 lid: \"{LidNote}\" — Epilogue dossier open (Open Sandbox active).");
        }

        // Recall PIP's final page if still readable and Archive permits (Blackout resolution granted +100 Archive).
        if (c.Almanac.TryGetValue(ExchangeZeroAlmanacId, out var alm)
            && s.Entries.GetValueOrDefault(ExchangeZeroAlmanacId) == EntryStatus.Readable
            && s.Archive >= alm.ArchiveCost)
        {
            AlmanacRules.Recall(s, c, ExchangeZeroAlmanacId);
        }

        s.Finale.ExchangeZeroOpened = true;
        s.Finale.ExchangeZeroOpenedDay = s.Day;
        s.Finale.EpilogueRead = true;
        s.Finale.SandboxActive = true;
        s.WorldYear = Math.Max(s.WorldYear, 2035);

        string reveal = $"EXCHANGE 0 OPENED — Inside the 1983 cast-iron lid, in your own pencil handwriting: \"{LidNote}\" You were Nez all along — the engineer who sent PIP back so someone would build it with care. Open Sandbox unlocked!";
        s.Emit(EventKind.Milestone, reveal, "exchange-zero-reveal");
        return (true, reveal);
    }

    public static bool CanServiceSensorMesh(GameState s) =>
        IsUnlocked(s)
        && !IsBlackoutActive(s)
        && ProjectRules.Done(s, SensorMeshProjectId)
        && (s.Finale is null || s.Finale.SensorMeshLastServiceDay < 0 || s.Day - s.Finale.SensorMeshLastServiceDay >= SensorServiceCooldownDays);

    public static (bool Ok, string Message) ServiceSensorMesh(GameState s)
    {
        if (!IsUnlocked(s) || !ProjectRules.Done(s, SensorMeshProjectId))
            return (false, "Build the City Sensor Mesh on Main Street first.");
        if (IsBlackoutActive(s))
            return (false, "Sensors are offline during the 2034 Blackout — restore manual power first!");
        if (!CanServiceSensorMesh(s))
            return (false, "City Sensor Mesh telemetry bus is already calibrated and healthy.");

        s.Finale ??= new();
        s.Finale.SensorMeshCalibrated = true;
        s.Finale.SensorMeshLastServiceDay = s.Day;
        s.Cash += SensorServiceBonus;
        s.Emit(EventKind.Milestone, $"Calibrated Main Street 5G & weather sensor collar (+${SensorServiceBonus} smart-grid SLA bonus).", "sensor-mesh-service");
        return (true, $"City Sensor Mesh calibrated (+${SensorServiceBonus} bonus, +${SensorMonthlyRevenue}/mo telemetry).");
    }

    public static long MonthlyRevenue(GameState s)
    {
        if (!IsUnlocked(s) || s.Finale is null) return 0;
        if (IsBlackoutActive(s)) return 0;
        long rev = 0;
        if (s.Finale.SensorMeshCalibrated) rev += SensorMonthlyRevenue;
        if (s.Finale.Blackout == BlackoutPhase.Resolved) rev += PostBlackoutMonthlyBonus;
        return rev;
    }

    public static long MonthlyCost(GameState s) => 0;

    public static int BonusSubscribers(GameState s)
    {
        if (!IsUnlocked(s) || s.Finale is null) return 0;
        int subs = 0;
        if (s.Finale.Blackout == BlackoutPhase.Resolved) subs += PostBlackoutBonusSubs;
        if (s.Finale.ExchangeZeroOpened) subs += ExchangeZeroBonusSubs;
        return subs;
    }

    /// <summary>Builds the personalised end-of-campaign Epilogue dossier from real lifetime GameState.</summary>
    public static EpilogueReport BuildEpilogue(GameState s, ContentDb c)
    {
        int endYear = Math.Max(2035, s.WorldYear);
        int days = Math.Max(1, s.Day - Simulation.StartDate.Day);
        int milestones = MilestoneRules.EarnedCount(s, c);
        int questsDone = s.Quests.Values.Count(q => q.Stage == QuestStage.Done);
        int certs = CertificationRules.EarnedCount(s);
        int sats = s.Orbit?.SatellitesLaunched ?? 0;
        bool shielded = s.Orbit?.SolarShieldActive == true;
        int alarms = s.AlarmStorm?.StormsCleared ?? 0;
        int blackoutDays = s.Finale is { BlackoutStartedDay: >= 0, BlackoutResolvedDay: >= 0 }
            ? Math.Max(0, s.Finale.BlackoutResolvedDay - s.Finale.BlackoutStartedDay)
            : 0;
        int loansRepaid = s.Finance?.LoansRepaid ?? 0;
        int wonders = s.Explore?.Discovered.Count ?? 0;
        float vanKm = s.Gear?.OdometerKm ?? 0f;

        string privacyVerdict = (s.Platform?.Privacy ?? PrivacyStance.Undecided) switch
        {
            PrivacyStance.ProtectCustomers => "ZERO-LOGS CHARTER — You burned the telemetry broker's folder; the valley still trusts its lines.",
            PrivacyStance.MonetiseTelemetry => "TELEMETRY BROKERAGE — Lucrative, audited by the Regulator, remembered in every Chronicle archive.",
            _ => "PRIVACY UNDECIDED — Left the broker's folder unopened on 1 Main Street.",
        };

        string nezVerdict = (s.Platform?.NezFork ?? NezForkChoice.Undecided) switch
        {
            NezForkChoice.ContestNadir => "CONTESTED NADIR — You tore up NezTel's merger fax and proved a one-room exchange could beat a monopoly.",
            NezForkChoice.MergeWithNezTel => "JOINT NATIONAL PLATFORM — You folded NezTel into TELO and turned an old rivalry into one sovereign backbone.",
            _ => "INDEPENDENT VALLEY CARRIER — Kept your own counsel from first copper pair to 5G mesh.",
        };

        string revealQuote = $"Inside the 1983 cast-iron lid, in your own pencil handwriting:\n\"{LidNote}\"\nYou were Nez — the engineer who sent PIP back so someone would wire it with care.";
        string sandboxLine = s.Finale?.SandboxActive == true
            ? "OPEN SANDBOX ACTIVE — The 1983–2035 arc is complete, and the whole valley remains yours to run."
            : "Finish the Exchange 0 work order beside 1 Main Street to open endless sandbox play.";

        return new EpilogueReport(
            SpanText: $"1983 – {endYear}",
            DaysPlayed: days,
            Cash: s.Cash,
            TotalSubscribers: s.TotalSubscribers,
            LiveSubscribers: s.LiveSubscribers,
            ProjectsDone: s.ProjectsDone.Count,
            MilestonesEarned: milestones,
            MilestonesTotal: MilestoneRules.Total,
            QuestsDone: questsDone,
            QuestsTotal: c.Quests.Count,
            CertificationsEarned: certs,
            CertificationsTotal: CertificationRules.All.Count,
            SatellitesLaunched: sats,
            OrbitShielded: shielded,
            AlarmStormsCleared: alarms,
            BlackoutDaysTaken: blackoutDays,
            LoansRepaid: loansRepaid,
            WondersDiscovered: wonders,
            VanOdometerKm: vanKm,
            PrivacyVerdict: privacyVerdict,
            NezVerdict: nezVerdict,
            RevealQuote: revealQuote,
            SandboxLine: sandboxLine);
    }
}
