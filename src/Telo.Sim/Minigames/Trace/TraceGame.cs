using Telo.Sim.Core;
using Telo.Sim.Net;
using Telo.Sim.World;

namespace Telo.Sim.Minigames.Trace;

/// <summary>The seven link fault causes from DATA_CENTRE_DESIGN.md §5b.</summary>
public enum TraceCause
{
    LooseLead,
    DirtyFibre,
    BadLead,
    CrossedPatch,
    DeadModule,
    SingleFedPower,
    FieldCut,
}

public enum TraceFix
{
    // Proper fixes (zero latent defects)
    Reseat,
    CleanFibre,
    SwapSpareLead,
    Repatch,
    ReplaceModule,
    PlugPowerB,
    SpliceFieldCut,

    // Chaos bodges (works today, plants latent defect later; none for SingleFedPower)
    TapeInPlace,
    BlowOnIt,
    SwapBinLead,
    Relabel,
    BorrowCustomerModule,
    TempBinBagJoint,
}

public sealed record LoopbackResult(LampState Lamp, bool LocalPass, string Hint);

public sealed record TraceOutcome(
    bool Resolved,
    TraceCause Cause,
    int Minutes,
    int SatisfactionCost,
    long PartsCost,
    IReadOnlyList<string> Defects,
    bool Delegated,
    bool PagedPlayer);

/// <summary>
/// Follow the Lights minigame (DC6, DATA_CENTRE_DESIGN.md §5b).
/// A string on the Pin Board has gone dark. Walk to the rack, read the port lamps (steady green, amber flicker,
/// two-tone crossed, off), use the loopback test plug to halve where the break is ("this side or the far side?"),
/// and apply either the proper fix or a chaos bodge (works today, surfaces as a defect later). Dual-homed sites
/// lose far less satisfaction while dark than single-homed sites — the payoff for planning rings in DC4.
/// </summary>
public sealed class TraceGame
{
    public ulong Seed { get; }
    public string SiteId { get; }
    public string StringId { get; }
    public bool DualHomed { get; }
    public TraceCause Cause { get; }
    public bool FaultAtFarEnd { get; }
    public int ElapsedMinutes { get; private set; }
    public long PartsCost { get; private set; }
    public bool Resolved { get; private set; }
    public bool TestedCore { get; private set; }
    public bool TestedFar { get; private set; }
    public bool CleanedOnce { get; private set; }
    private readonly List<string> _defects = new();

    private TraceGame(ulong seed, string siteId, string stringId, bool dualHomed, TraceCause cause, bool farEnd)
    {
        Seed = seed;
        SiteId = siteId;
        StringId = stringId;
        DualHomed = dualHomed;
        Cause = cause;
        FaultAtFarEnd = farEnd;
    }

    /// <summary>Generate a deterministic link-fault trace ticket (optionally forcing a specific cause for events/tests).</summary>
    public static TraceGame Generate(ulong seed, string siteId, string stringId, bool dualHomed, TraceCause? forceCause = null)
    {
        var rng = new DetRng(DetRng.Derive(seed, $"trace:{siteId}:{stringId}"));
        var cause = forceCause ?? (TraceCause)rng.Next(7);
        bool farEnd = cause is not (TraceCause.SingleFedPower or TraceCause.FieldCut) && rng.ChancePermille(400);
        return new TraceGame(seed, siteId, stringId, dualHomed, cause, farEnd);
    }

    /// <summary>True for the easy causes the Night Shift NOC can fix themselves overnight (DC7).</summary>
    public static bool IsEasyForNightShift(TraceCause c) => c is TraceCause.LooseLead or TraceCause.DirtyFibre or TraceCause.BadLead;

    /// <summary>What the port lamp shows at the Core rack or the far-site rack before fixing.</summary>
    public LampState LampAt(bool coreEnd)
    {
        if (Resolved) return LampState.Green;
        if (Cause == TraceCause.FieldCut) return LampState.Green;   // every rack lamp is green; far end hears nothing!
        bool here = coreEnd ? !FaultAtFarEnd : FaultAtFarEnd;
        if (!here) return LampState.Off;
        return Cause switch
        {
            TraceCause.LooseLead => LampState.Off,
            TraceCause.DirtyFibre => LampState.Amber,
            TraceCause.BadLead => LampState.Amber,
            TraceCause.CrossedPatch => LampState.TwoTone,
            TraceCause.DeadModule => LampState.Off,
            TraceCause.SingleFedPower => LampState.Off,
            _ => LampState.Green,
        };
    }

    /// <summary>Plug the loopback test plug in at the Core end or the far site end to narrow down the fault.</summary>
    public LoopbackResult LoopbackTest(bool coreEnd)
    {
        ElapsedMinutes += coreEnd ? 2 : 12;   // driving to the far site takes time
        if (coreEnd) TestedCore = true; else TestedFar = true;
        var lamp = LampAt(coreEnd);

        if (Resolved) return new(LampState.Green, true, "Loopback green — link is healthy.");
        bool here = coreEnd ? !FaultAtFarEnd : FaultAtFarEnd;
        if (Cause == TraceCause.FieldCut)
            return new(LampState.Green, true, "This rack passes loopback green, yet the far end hears nothing — cut in the field!");
        if (Cause == TraceCause.DeadModule && here)
            return new(LampState.Off, false, "Loopback FAILED right inside the box — dead module.");
        if (Cause == TraceCause.SingleFedPower && here)
            return new(LampState.Off, false, "Box is completely dark after the generator test — single-fed power (no B lead).");
        if (!here)
            return new(lamp, true, "This end tests clean — fault is at the far end.");

        return Cause switch
        {
            TraceCause.LooseLead => new(lamp, false, "Port dark and the patch lead sits proud of the socket."),
            TraceCause.DirtyFibre => new(lamp, false, "Amber flicker on the fibre adapter — try the yellow cleaning pen."),
            TraceCause.BadLead => new(lamp, false, CleanedOnce ? "Still amber after cleaning — the patch lead itself is bad." : "Amber flicker on the lead."),
            TraceCause.CrossedPatch => new(lamp, false, "Slow two-tone lamp — hearing the wrong site on the other end."),
            _ => new(lamp, false, "Fault on this end."),
        };
    }

    /// <summary>Attempt a fix or chaos bodge. Wrong fixes cost minutes without failing; right fixes resolve the ticket.</summary>
    public bool Apply(TraceFix fix)
    {
        if (Resolved) return false;
        if (fix == TraceFix.CleanFibre) CleanedOnce = true;

        // Proper fixes (0 defects)
        if (IsProperFix(Cause, fix))
        {
            ElapsedMinutes += fix switch
            {
                TraceFix.SpliceFieldCut => 25,
                TraceFix.ReplaceModule => 12,
                TraceFix.Repatch => 6,
                _ => 4,
            };
            if (fix == TraceFix.ReplaceModule) PartsCost += 80;
            Resolved = true;
            return true;
        }

        // Chaos bodges (fast now, latent defect later; SingleFedPower has NO bodge)
        if (BodgeDefect(Cause, fix) is { } defect)
        {
            ElapsedMinutes += 2;
            _defects.Add(defect);
            Resolved = true;
            return true;
        }

        // Wrong tool/attempt: costs a little time, never a fail screen
        ElapsedMinutes += 3;
        return false;
    }

    public static bool IsProperFix(TraceCause cause, TraceFix fix) => (cause, fix) switch
    {
        (TraceCause.LooseLead, TraceFix.Reseat) => true,
        (TraceCause.DirtyFibre, TraceFix.CleanFibre) => true,
        (TraceCause.BadLead, TraceFix.SwapSpareLead) => true,
        (TraceCause.CrossedPatch, TraceFix.Repatch) => true,
        (TraceCause.DeadModule, TraceFix.ReplaceModule) => true,
        (TraceCause.SingleFedPower, TraceFix.PlugPowerB) => true,
        (TraceCause.FieldCut, TraceFix.SpliceFieldCut) => true,
        _ => false,
    };

    public static string? BodgeDefect(TraceCause cause, TraceFix fix) => (cause, fix) switch
    {
        (TraceCause.LooseLead, TraceFix.TapeInPlace) => "taped loose rack lead works free again",
        (TraceCause.DirtyFibre, TraceFix.BlowOnIt) => "breathed-on fibre end hazes over again",
        (TraceCause.BadLead, TraceFix.SwapBinLead) => "bin-salvaged patch lead fails under load",
        (TraceCause.CrossedPatch, TraceFix.Relabel) => "re-labelled crossed rack port misleads next visit",
        (TraceCause.DeadModule, TraceFix.BorrowCustomerModule) => "borrowed customer switch module kills their line next week",
        (TraceCause.FieldCut, TraceFix.TempBinBagJoint) => "temporary bin-bag splice floods in the next rain",
        _ => null,
    };

    /// <summary>Satisfaction lost while this string is dark. Dual-homed sites reroute traffic and lose far less!</summary>
    public static int SatisfactionCostOf(bool dualHomed, int elapsedMinutes)
    {
        int hours = Math.Max(1, (elapsedMinutes + 29) / 30);
        return dualHomed ? Math.Min(4, hours) : Math.Min(35, hours * 6);
    }

    public TraceOutcome Evaluate() => new(
        Resolved, Cause, ElapsedMinutes, SatisfactionCostOf(DualHomed, ElapsedMinutes),
        PartsCost, _defects.ToList(), Delegated: false, PagedPlayer: false);

    /// <summary>
    /// Delegate to Dana Wilke / Night Shift NOC (DC7). If <paramref name="nightShiftOnly"/> is true, the night shift
    /// fixes easy causes (loose lead, dirty fibre, bad lead) and pages you for hard ones (field cut, dead module, power, crossed).
    /// </summary>
    public TraceOutcome Delegate(ulong seed, int accuracyPermille = 850, bool nightShiftOnly = false)
    {
        if (nightShiftOnly && !IsEasyForNightShift(Cause))
        {
            return new(false, Cause, ElapsedMinutes + 10, SatisfactionCostOf(DualHomed, ElapsedMinutes + 10),
                0, Array.Empty<string>(), Delegated: true, PagedPlayer: true);
        }
        var rng = new DetRng(DetRng.Derive(seed, $"trace-delegate:{SiteId}:{StringId}"));
        ElapsedMinutes += Cause == TraceCause.FieldCut ? 35 : 15;
        if (Cause == TraceCause.DeadModule) PartsCost += 80;
        if (!rng.ChancePermille(accuracyPermille))
            _defects.Add($"staff trace repair on {SiteId} ({Cause}) left a loose end");
        Resolved = true;
        return new(true, Cause, ElapsedMinutes, SatisfactionCostOf(DualHomed, ElapsedMinutes),
            PartsCost, _defects.ToList(), Delegated: true, PagedPlayer: false);
    }
}
