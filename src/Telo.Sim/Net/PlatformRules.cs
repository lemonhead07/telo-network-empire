using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public enum PrivacyStance { Undecided = 0, ProtectCustomers = 1, MonetiseTelemetry = 2 }

public enum NezForkChoice { Undecided = 0, ContestNadir = 1, MergeWithNezTel = 2 }

/// <summary>Persistent state for FULL3 Act 7 — The Platform (2015–20, saves v62).</summary>
public sealed class PlatformState
{
    public PrivacyStance Privacy { get; set; } = PrivacyStance.Undecided;
    public int PrivacyDay { get; set; } = -1;
    public bool RegulatorVisitPending { get; set; }
    public bool RegulatorVisited { get; set; }
    public string RegulatorNote { get; set; } = "";

    public NezForkChoice NezFork { get; set; } = NezForkChoice.Undecided;
    public int NezForkDay { get; set; } = -1;

    /// <summary>Hands-on wp-cool / wp-power chiller tuning completed on Glasspan Solar DC.</summary>
    public bool SolarDcTuned { get; set; }
    /// <summary>Hands-on wp-rack / wp-fibre vent &amp; splice services completed on Town Edge CDN.</summary>
    public int EdgeCdnServiced { get; set; }
    public int LastEdgeServiceDay { get; set; } = -99;

    /// <summary>Bonus platform subscribers gained from Act 7 strategic choices.</summary>
    public int PlatformSubscribers { get; set; }
    public bool OpeningBriefSent { get; set; }
}

/// <summary>
/// Pure deterministic simulation rules for Act 7 — The Platform (FULL3, saves v62):
/// - Strictly Act 7+ only: returns $0 revenue, $0 cost, 0 bonus subscribers, and performs zero mutations in Acts 0–6.
/// - Data Privacy Dilemma (desk folder HeldPaper): Protect Customers (Zero-Logs Charter) vs Monetise Telemetry (Broker Deal),
///   triggering a Communications Regulator clipboard inspection visit and Halden Chronicle front-page coverage.
/// - NezTel Strategic Fork (desk merger fax HeldPaper): Contest Nadir head-to-head vs Merge into a Joint National Platform.
/// - Hands-on operational maintenance on Glasspan Solar Modular DC (site.solar-dc) and Town Edge CDN (site.edge-cdn).
/// </summary>
public static class PlatformRules
{
    public const string SolarDcProjectId = "proj-solar-dc";
    public const string EdgeCdnProjectId = "proj-edge-cdn";
    public const string Ring100GProjectId = "proj-100g-ring";

    public const long ProtectSetupCost = 4_000;
    public const int ProtectBonusSubs = 3_500;
    public const long ProtectRegulatorGrant = 800;

    public const long MonetiseSigningBonus = 12_000;
    public const long MonetiseMonthlyRevenue = 3_200;
    public const long MonetiseRegulatorFine = 3_500;

    public const long ContestNadirEntryCost = 5_000;
    public const int ContestNadirSubs = 5_000;
    public const long ContestNadirMonthlyRevenue = 2_800;

    public const long MergeSettlementBonus = 25_000;
    public const int MergeSubs = 6_500;
    public const long MergeMonthlyRevenue = 4_500;
    public const long MergeMonthlyOverhead = 1_800;

    public const long SolarTuneRebate = 450;
    public const long SolarTuneMonthlySavings = 650;
    public const long EdgeServiceBonus = 220;
    public const int EdgeServiceCooldownDays = 7;

    public static bool IsUnlocked(GameState s) => s.ActIndex >= 7;

    public static int ChoicesMadeCount(GameState s)
    {
        if (s.Platform is null) return 0;
        int n = 0;
        if (s.Platform.Privacy != PrivacyStance.Undecided) n++;
        if (s.Platform.NezFork != NezForkChoice.Undecided) n++;
        return n;
    }

    public static int BonusSubscribers(GameState s) =>
        IsUnlocked(s) ? Math.Max(0, s.Platform?.PlatformSubscribers ?? 0) : 0;

    public static (bool Ok, string Message) DecidePrivacy(GameState s, PrivacyStance choice)
    {
        if (!IsUnlocked(s))
            return (false, "Data Privacy policy decisions arrive in Act 7 (The Platform).");
        if (choice == PrivacyStance.Undecided)
            return (false, "Choose whether to protect subscriber logs or sign the brokerage contract.");
        s.Platform ??= new();
        if (s.Platform.Privacy != PrivacyStance.Undecided)
            return (false, $"Your Data Privacy charter is already signed ({PrivacyLabel(s.Platform.Privacy)}).");

        if (choice == PrivacyStance.ProtectCustomers)
        {
            long cost = DifficultyRules.IsGod(s) ? 0 : ProtectSetupCost;
            if (s.Cash < cost)
                return (false, $"Need ${cost:N0} to audit and seal the Zero-Logs Privacy Charter.");
            s.Cash -= cost;
            s.Platform.Privacy = PrivacyStance.ProtectCustomers;
            s.Platform.PrivacyDay = s.Day;
            s.Platform.PlatformSubscribers += ProtectBonusSubs;
            s.Platform.RegulatorVisitPending = true;
            s.Platform.RegulatorNote = "Regulator inspector scheduled to sign your Zero-Logs commendation outside HQ.";
            foreach (var c in s.Customers.Where(c => c.Live))
                c.Satisfaction = Math.Min(100, c.Satisfaction + 12);
            s.Emit(EventKind.Milestone,
                $"DATA PRIVACY: You burned the data-broker folder and published TELO's Zero-Logs Charter (-${cost:N0}, +{ProtectBonusSubs:N0} subscribers, +12 valley trust). The Regulator is sending an inspector to sign the commendation.",
                "privacy-protect");
            return (true, $"Zero-Logs Charter published! +{ProtectBonusSubs:N0} subscribers & glowing valley trust.");
        }
        else
        {
            s.Cash += MonetiseSigningBonus;
            s.Platform.Privacy = PrivacyStance.MonetiseTelemetry;
            s.Platform.PrivacyDay = s.Day;
            s.Platform.RegulatorVisitPending = true;
            s.Platform.RegulatorNote = "Regulator inspector dispatched outside HQ with a compliance audit clipboard.";
            foreach (var c in s.Customers.Where(c => c.Live))
                c.Satisfaction = Math.Max(15, c.Satisfaction - 8);
            s.Emit(EventKind.Milestone,
                $"DATA PRIVACY: Signed the subscriber telemetry brokerage agreement (+${MonetiseSigningBonus:N0}, +${MonetiseMonthlyRevenue:N0}/mo). Halden Chronicle is already asking questions — a Regulator inspector is waiting outside HQ.",
                "privacy-monetise");
            return (true, $"Telemetry brokerage signed (+${MonetiseSigningBonus:N0}, +${MonetiseMonthlyRevenue:N0}/mo). Expect the Regulator outside.");
        }
    }

    public static (bool Ok, string Message) CompleteRegulatorVisit(GameState s)
    {
        if (!IsUnlocked(s))
            return (false, "No Regulator inspection scheduled yet.");
        s.Platform ??= new();
        if (!s.Platform.RegulatorVisitPending)
            return (false, s.Platform.RegulatorVisited ? "The Communications Regulator has already signed off your inspection." : "Decide the Data Privacy folder on your desk first.");

        s.Platform.RegulatorVisitPending = false;
        s.Platform.RegulatorVisited = true;

        if (s.Platform.Privacy == PrivacyStance.ProtectCustomers)
        {
            s.Cash += ProtectRegulatorGrant;
            s.Platform.RegulatorNote = $"Commended on {s.Date}: \"Best-in-class subscriber privacy safeguards.\"";
            s.Emit(EventKind.Milestone,
                $"REGULATOR INSPECTION: Clipboard stamped COMMENDED! Public Digital Trust grant awarded (+${ProtectRegulatorGrant:N0}).",
                "regulator-pass");
            return (true, $"Regulator stamped COMMENDED! +${ProtectRegulatorGrant:N0} Digital Trust grant.");
        }

        long fine = DifficultyRules.IsGod(s) ? 0 : MonetiseRegulatorFine;
        s.Cash -= fine;
        s.Platform.RegulatorNote = $"Audited & fined ${fine:N0} on {s.Date}: \"Unconsented metadata resale noted on public register.\"";
        s.Emit(EventKind.Defect,
            $"REGULATOR AUDIT: Inspector logged a public compliance warning and assessed a -${fine:N0} penalty over telemetry resale.",
            "regulator-fine");
        return (true, $"Compliance audit signed (-${fine:N0} penalty). Halden Chronicle has the story.");
    }

    public static (bool Ok, string Message) DecideNezFork(GameState s, NezForkChoice choice)
    {
        if (!IsUnlocked(s))
            return (false, "NezTel's national merger fax arrives in Act 7 (The Platform).");
        if (choice == NezForkChoice.Undecided)
            return (false, "Decide whether to contest Nadir head-to-head or countersign NezTel's merger fax.");
        s.Platform ??= new();
        if (s.Platform.NezFork != NezForkChoice.Undecided)
            return (false, $"Your reply to NezTel is already sent ({NezForkLabel(s.Platform.NezFork)}).");

        if (choice == NezForkChoice.ContestNadir)
        {
            long cost = DifficultyRules.IsGod(s) ? 0 : ContestNadirEntryCost;
            if (s.Cash < cost)
                return (false, $"Need ${cost:N0} to establish independent peering in Nadir.");
            s.Cash -= cost;
            s.Platform.NezFork = NezForkChoice.ContestNadir;
            s.Platform.NezForkDay = s.Day;
            s.Platform.PlatformSubscribers += ContestNadirSubs;
            foreach (var c in s.Customers.Where(c => c.Live))
                c.Satisfaction = Math.Min(100, c.Satisfaction + 6);
            s.Emit(EventKind.Milestone,
                $"NEZTEL FORK: You tore up Nez's merger fax and lit your own peering cage in Nadir (-${cost:N0}, +{ContestNadirSubs:N0} subscribers, +${ContestNadirMonthlyRevenue:N0}/mo). A single fax came back: \"Stubborn. Just like I remember.\"",
                "nez-contest");
            return (true, $"Refused NezTel's merger — Nadir peering live (+{ContestNadirSubs:N0} subs, +${ContestNadirMonthlyRevenue:N0}/mo)!");
        }
        else
        {
            s.Cash += MergeSettlementBonus;
            s.Platform.NezFork = NezForkChoice.MergeWithNezTel;
            s.Platform.NezForkDay = s.Day;
            s.Platform.PlatformSubscribers += MergeSubs;
            foreach (var c in s.Customers.Where(c => c.Live))
                c.Satisfaction = Math.Max(20, c.Satisfaction - 6);
            s.Emit(EventKind.Milestone,
                $"NEZTEL FORK: Countersigned the Joint National Platform Charter (+${MergeSettlementBonus:N0}, +{MergeSubs:N0} subscribers, +${MergeMonthlyRevenue:N0}/mo). At the foot of the return fax, in pencil handwriting identical to PIP's Almanac: \"We always end up at the same desk.\"",
                "nez-merge");
            return (true, $"Joint National Platform signed (+${MergeSettlementBonus:N0}, +{MergeSubs:N0} subs). Nez's handwriting looks eerily familiar...");
        }
    }

    public static (bool Ok, string Message) TuneSolarDc(GameState s)
    {
        if (!IsUnlocked(s) || !s.ProjectsDone.Contains(SolarDcProjectId))
            return (false, "Build the Glasspan Solar Modular DC project first.");
        s.Platform ??= new();
        if (s.Platform.SolarDcTuned)
            return (false, "Glasspan Solar DC chillers & inverters are already peak-tuned (-$650/mo power).");

        s.Platform.SolarDcTuned = true;
        s.Cash += SolarTuneRebate;
        s.Emit(EventKind.Milestone,
            $"Glasspan Solar DC evaporative chillers & PV inverters peak-tuned (+${SolarTuneRebate} grid rebate, -${SolarTuneMonthlySavings}/mo power savings).",
            "solar-dc-tuned");
        return (true, $"Solar DC chillers balanced! +${SolarTuneRebate} rebate & -${SolarTuneMonthlySavings}/mo power draw.");
    }

    public static bool CanServiceEdgeCdn(GameState s) =>
        IsUnlocked(s) && s.ProjectsDone.Contains(EdgeCdnProjectId)
        && s.Day - (s.Platform?.LastEdgeServiceDay ?? -99) >= EdgeServiceCooldownDays;

    public static (bool Ok, string Message) ServiceEdgeCdn(GameState s)
    {
        if (!IsUnlocked(s) || !s.ProjectsDone.Contains(EdgeCdnProjectId))
            return (false, "Build the Town Edge CDN Cabinet project first.");
        s.Platform ??= new();
        if (!CanServiceEdgeCdn(s))
            return (false, "Edge CDN vents and yellow fibre splice tray are clean — check back next week.");

        s.Platform.EdgeCdnServiced++;
        s.Platform.LastEdgeServiceDay = s.Day;
        s.Cash += EdgeServiceBonus;
        s.Emit(EventKind.Info,
            $"Cleared autumn leaves from Town Edge CDN vents & verified optic splice tray (+${EdgeServiceBonus} cache SLA bonus).",
            "edge-cdn-service");
        return (true, $"Edge CDN vents cleared & optics verified (+${EdgeServiceBonus} SLA bonus; {s.Platform.EdgeCdnServiced} clean sweeps).");
    }

    public static long MonthlyRevenue(GameState s)
    {
        if (!IsUnlocked(s) || s.Platform is null) return 0;
        long rev = 0;
        if (s.Platform.Privacy == PrivacyStance.MonetiseTelemetry) rev += MonetiseMonthlyRevenue;
        if (s.Platform.NezFork == NezForkChoice.ContestNadir) rev += ContestNadirMonthlyRevenue;
        else if (s.Platform.NezFork == NezForkChoice.MergeWithNezTel) rev += MergeMonthlyRevenue;
        return rev;
    }

    public static long MonthlyCost(GameState s)
    {
        if (!IsUnlocked(s) || s.Platform is null) return 0;
        long cost = 0;
        if (s.Platform.NezFork == NezForkChoice.MergeWithNezTel) cost += MergeMonthlyOverhead;
        if (s.Platform.SolarDcTuned) cost -= SolarTuneMonthlySavings;
        return Math.Max(0, cost);
    }

    public static void DailyTick(GameState s)
    {
        if (!IsUnlocked(s)) return;
        s.Platform ??= new();
        if (!s.Platform.OpeningBriefSent)
        {
            s.Platform.OpeningBriefSent = true;
            s.Emit(EventKind.Milestone,
                "ACT 7 — THE PLATFORM: A Confidential Data Privacy folder and a NezTel Merger Fax just landed on your HQ desk. Build Glasspan Solar DC, Town Edge CDN & the 100G Live Ring, and watch Halden's 42U rack for Alarm Storms.",
                "act7-brief");
        }
    }

    public static string PrivacyLabel(PrivacyStance p) => p switch
    {
        PrivacyStance.ProtectCustomers => "Zero-Logs Charter (Protected)",
        PrivacyStance.MonetiseTelemetry => "Telemetry Brokerage (Monetised)",
        _ => "Undecided",
    };

    public static string NezForkLabel(NezForkChoice f) => f switch
    {
        NezForkChoice.ContestNadir => "Independent (Contested Nadir)",
        NezForkChoice.MergeWithNezTel => "Joint National Platform (Merged)",
        _ => "Undecided",
    };
}
