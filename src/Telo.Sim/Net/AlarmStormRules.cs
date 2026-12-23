using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public sealed record AlarmStormScenario(
    string Id,
    string Title,
    string RootBoxId,
    string[] SymptomBoxIds,
    string[] Clues,
    string ResolutionText);

public sealed class ActiveAlarmStorm
{
    public string Id { get; set; } = "";
    public string ScenarioId { get; set; } = "";
    public string Title { get; set; } = "";
    public string RootBoxId { get; set; } = "";
    public List<string> SymptomBoxIds { get; set; } = new();
    public List<string> Clues { get; set; } = new();
    public List<string> CheckedBoxes { get; set; } = new();
    public int StartedDay { get; set; }
    public int FalseClears { get; set; }
    public int Severity { get; set; } = 2;
}

/// <summary>Persistent state for FULL3 Act 7 Halden NOC Alarm Storm minigame (saves v62).</summary>
public sealed class AlarmStormState
{
    public ActiveAlarmStorm? ActiveStorm { get; set; }
    public int StormsCleared { get; set; }
    public int CleanClears { get; set; }
    public int LastStormDay { get; set; } = -1;
    public int LastPenaltyDay { get; set; } = -1;
    public string LastClearedSummary { get; set; } = "";
}

/// <summary>
/// Pure deterministic simulation rules for Act 7 Halden NOC Alarm Storm root-cause diagnosis (FULL3, saves v62):
/// - Strictly Act 7+ only: zero side-effects, zero RNG touches, zero fines in Acts 0–6.
/// - One real hardware/routing root cause on Halden's 42U Core Rack (<see cref="RackRules.EnsureCoreRack"/>) triggers
///   cascading red alarms across 3–4 downstream rack boxes.
/// - Inspecting any alarmed box narrows the trace (symptoms point upstream; root confirms ROOT CAUSE).
/// - Isolating/clearing the root box resolves the entire storm and awards an SLA bonus; resetting a symptom box
///   costs a small bounce fee and satisfaction hit without blocking progress.
/// </summary>
public static class AlarmStormRules
{
    public const long CleanClearBonus = 900;
    public const long SloppyClearBonus = 450;
    public const long FalseResetPenalty = 120;
    public const long OvernightSlaFine = 180;
    public const int StormCooldownDays = 14;

    public static readonly IReadOnlyList<AlarmStormScenario> Scenarios = new AlarmStormScenario[]
    {
        new("bgp-flap", "BGP Route Flap Cascade", "box-router-a",
            new[] { "box-fibre", "box-switch", "box-router-b" },
            new[]
            {
                "NOC SYSLOG: 412 prefix withdrawals/sec originating on primary peering session.",
                "EDGE CDN: Upstream next-hop oscillating — downstream switch & ODF flooding red.",
                "TIP: Check active primary routing plane before bouncing downstream shelves.",
            },
            "Pinned flapping BGP peer & drained dirty route table on Core Router A — cascade cleared."),
        new("optic-dirty", "100G Transponder Attenuation", "box-fibre",
            new[] { "box-router-a", "box-router-b", "box-patch" },
            new[]
            {
                "OPTICAL MON: Rx power -29.4 dBm on Bay Ring trunk; CRC errors flooding both routers.",
                "CORE ROUTERS: Both A and B reporting simultaneous carrier-loss alarms from patch wall.",
                "TIP: Trace the light back to the top Meet-Me fibre shelf.",
            },
            "Cleaned scorched 100G optic ferrule & reseated trunk cassette on Meet-Me Fibre ODF — Rx back to -4.1 dBm."),
        new("broadcast-storm", "L2 Switching Broadcast Storm", "box-switch",
            new[] { "box-patch", "box-router-a", "box-fibre" },
            new[]
            {
                "HALL TELEMETRY: Spanning-tree TCN counter climbing 900/min across colo customer cages.",
                "NOC DESK: Edge cabinet test plug left looped back onto local access fabric.",
                "TIP: Isolate the access layer box saturating the hall uplinks.",
            },
            "Tripped storm-control & isolated looped colo port on Hall Access Switch — hall CPU dropped from 99% to 11%."),
        new("standby-split", "Active/Standby Split-Brain", "box-router-b",
            new[] { "box-router-a", "box-switch", "box-fibre" },
            new[]
            {
                "VRRP ALERT: Duplicate gateway MAC advertised across Eastgate & Glasspan rings.",
                "CORE ROUTER A: Keepalive heartbeat missing — spare chassis claiming MASTER simultaneously.",
                "TIP: Fence the rogue backup router before primary sessions drop.",
            },
            "Fenced split-brain standby state & resynced heartbeat on Core Router B — gateway traffic converged."),
        new("oob-crosstalk", "Telemetry Patch Crosstalk", "box-patch",
            new[] { "box-switch", "box-router-a", "box-router-b" },
            new[]
            {
                "BMS / NOC: Phantom 68°C thermal alerts firing on boxes whose intakes feel ice cold.",
                "HALL CHECK: Copper management bus shorted by a stray jumper knocking OOB pins.",
                "TIP: Trace management alarms back to the copper patch bay.",
            },
            "Cleared shorted management jumper on Copper Patch Panel — 28 phantom rack alarms vanished at once."),
    };

    public static bool IsUnlocked(GameState s) => s.ActIndex >= 7;

    public static bool HasActiveStorm(GameState s) => s.AlarmStorm?.ActiveStorm is not null;

    public static AlarmStormScenario? ScenarioOf(string scenarioId) =>
        Scenarios.FirstOrDefault(x => x.Id == scenarioId);

    public static bool IsBoxAlarmed(GameState s, string boxId)
    {
        if (s.AlarmStorm?.ActiveStorm is not { } st) return false;
        return st.RootBoxId == boxId || st.SymptomBoxIds.Contains(boxId);
    }

    public static bool IsBoxRootConfirmed(GameState s, string boxId)
    {
        if (s.AlarmStorm?.ActiveStorm is not { } st) return false;
        return st.RootBoxId == boxId && st.CheckedBoxes.Contains(boxId);
    }

    public static bool IsBoxClearedSymptom(GameState s, string boxId)
    {
        if (s.AlarmStorm?.ActiveStorm is not { } st) return false;
        return st.RootBoxId != boxId && st.CheckedBoxes.Contains(boxId);
    }

    public static string BoxLabel(GameState s, string boxId)
    {
        var rack = RackRules.EnsureCoreRack(s);
        return rack.Boxes.FirstOrDefault(b => b.Id == boxId)?.Label ?? boxId;
    }

    /// <summary>Trigger an Alarm Storm on Halden's 42U Core Rack. Pure &amp; deterministic via DetRng.</summary>
    public static bool TriggerStorm(GameState s, bool force = false, string? scenarioId = null)
    {
        if (!IsUnlocked(s)) return false;
        s.AlarmStorm ??= new();
        if (s.AlarmStorm.ActiveStorm is not null) return false;
        if (!force && s.AlarmStorm.LastStormDay >= 0 && s.Day - s.AlarmStorm.LastStormDay < StormCooldownDays)
            return false;

        RackRules.EnsureCoreRack(s);
        var rng = new DetRng(DetRng.Derive(s.Seed, $"alarm-storm:{s.Day}:{s.AlarmStorm.StormsCleared}"));
        var sc = scenarioId is not null
            ? Scenarios.FirstOrDefault(x => x.Id == scenarioId) ?? Scenarios[0]
            : Scenarios[rng.Range(0, Scenarios.Count)];

        int sev = s.Platform?.NezFork == NezForkChoice.ContestNadir ? 3 : 2;
        s.AlarmStorm.ActiveStorm = new ActiveAlarmStorm
        {
            Id = s.NewId("storm-noc"),
            ScenarioId = sc.Id,
            Title = sc.Title,
            RootBoxId = sc.RootBoxId,
            SymptomBoxIds = sc.SymptomBoxIds.ToList(),
            Clues = sc.Clues.ToList(),
            CheckedBoxes = new(),
            StartedDay = s.Day,
            FalseClears = 0,
            Severity = sev,
        };
        s.AlarmStorm.LastStormDay = s.Day;
        s.Emit(EventKind.Defect,
            $"ALARM STORM AT HALDEN: {sc.Title}! {sc.SymptomBoxIds.Length + 1} shelves flashing red on the 42U Core Rack — trace the root cause before SLA credits bleed.",
            sc.Id);
        return true;
    }

    /// <summary>Probe/inspect a rack shelf during an active Alarm Storm to distinguish root cause from cascade symptoms.</summary>
    public static (bool Ok, bool IsRoot, string Message) InspectBox(GameState s, string boxId)
    {
        if (s.AlarmStorm?.ActiveStorm is not { } st)
            return (false, false, "Halden's 42U Core Rack is quiet — no active Alarm Storm.");

        if (!st.CheckedBoxes.Contains(boxId))
            st.CheckedBoxes.Add(boxId);

        string label = BoxLabel(s, boxId);
        if (boxId == st.RootBoxId)
        {
            return (true, true,
                $"ROOT CAUSE CONFIRMED on {label}! Press [R] on {label} to isolate & clear the entire {st.Title}.");
        }

        if (st.SymptomBoxIds.Contains(boxId))
        {
            string rootHint = BoxLabel(s, st.RootBoxId);
            return (true, false,
                $"{label} is only a cascade symptom — alarms are flooding downstream from {rootHint}.");
        }

        return (true, false, $"{label} reads nominal — focus on the red-flashing alarmed shelves.");
    }

    /// <summary>Attempt to isolate &amp; clear the root cause on <paramref name="boxId"/>.</summary>
    public static (bool Ok, bool Cleared, string Message) IsolateAndClear(GameState s, string boxId)
    {
        if (s.AlarmStorm?.ActiveStorm is not { } st)
            return (false, false, "No active Alarm Storm on Halden's Core Rack.");

        string label = BoxLabel(s, boxId);
        if (boxId != st.RootBoxId)
        {
            st.FalseClears++;
            long penalty = Town.DifficultyRules.IsGod(s) ? 0 : FalseResetPenalty;
            s.Cash = Math.Max(0, s.Cash - penalty);
            foreach (var c in s.Customers.Where(c => c.Live).Take(8))
                c.Satisfaction = Math.Max(20, c.Satisfaction - 2);
            string hint = BoxLabel(s, st.RootBoxId);
            return (false, false,
                $"Wrong shelf! Bouncing {label} only reset a symptom (-${penalty} SLA hit). Trace upstream toward {hint}!");
        }

        var sc = ScenarioOf(st.ScenarioId);
        bool clean = st.FalseClears == 0;
        long bonus = clean ? CleanClearBonus : SloppyClearBonus;
        s.Cash += bonus;
        s.AlarmStorm.StormsCleared++;
        if (clean) s.AlarmStorm.CleanClears++;
        s.AlarmStorm.LastClearedSummary = sc?.ResolutionText ?? $"Cleared {st.Title} on {label}.";
        s.AlarmStorm.ActiveStorm = null;

        s.Emit(EventKind.Milestone,
            $"ALARM STORM CLEARED ({st.Title}): {s.AlarmStorm.LastClearedSummary} (+${bonus} SLA uptime bonus{(clean ? ", spotless trace!" : "")}).",
            st.ScenarioId);
        return (true, true, $"{s.AlarmStorm.LastClearedSummary} (+${bonus} SLA bonus)");
    }

    /// <summary>Daily tick called from Simulation.AdvanceDay(). Strictly a no-op in Acts 0–6.</summary>
    public static void DailyTick(GameState s)
    {
        if (!IsUnlocked(s)) return;
        s.AlarmStorm ??= new();

        if (s.AlarmStorm.ActiveStorm is { } active)
        {
            if (s.Day > active.StartedDay && s.AlarmStorm.LastPenaltyDay != s.Day)
            {
                s.AlarmStorm.LastPenaltyDay = s.Day;
                long fine = Town.DifficultyRules.IsGod(s) ? 0 : OvernightSlaFine;
                if (fine > 0)
                {
                    s.Cash = Math.Max(0, s.Cash - fine);
                    s.Emit(EventKind.Defect,
                        $"Unresolved Halden Alarm Storm ({active.Title}) bled -${fine} in overnight SLA credits.",
                        active.ScenarioId);
                }
            }
            return;
        }

        // First Alarm Storm fires promptly once the player has reached Act 7 (after 2 days, or immediately after proj-solar-dc)
        bool firstDue = s.AlarmStorm.StormsCleared == 0
            && (s.ProjectsDone.Contains("proj-solar-dc") || s.AlarmStorm.LastStormDay < 0);
        if (firstDue && s.Day % 2 == 0)
        {
            TriggerStorm(s, force: true);
            return;
        }

        // Periodic follow-up storms during Act 7+
        if (s.AlarmStorm.LastStormDay >= 0 && s.Day - s.AlarmStorm.LastStormDay >= StormCooldownDays)
        {
            var rng = new DetRng(DetRng.Derive(s.Seed, $"alarm-chance:{s.Day}"));
            int chance = s.Platform?.NezFork == NezForkChoice.ContestNadir ? 320 : 220;
            if (rng.ChancePermille(chance))
                TriggerStorm(s, force: false);
        }
    }
}
