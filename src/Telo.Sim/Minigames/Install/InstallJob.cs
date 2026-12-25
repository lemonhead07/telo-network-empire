using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Minigames.Install;

public enum InstallStep { DropWire, JunctionBox, Socket, Cable, Modem, Test }

/// <summary>One stage of a house install. A stage is several small actions ("clicks"), each costing minutes.</summary>
public sealed record InstallStepDef(
    InstallStep Step, string Title, string Verb, int Clicks, int MinutesPerClick, bool Outside, Tools Needs,
    string SlipDefect, string FaultDefect);

/// <summary>What a house is like, so what the standard is for here (IN1, D76): 0-2 of these per house, from the seed, each with a tell on the house.</summary>
[Flags]
public enum HouseNeed
{
    None = 0,
    /// <summary>On the weather side: a bent TV aerial. The lead-in wants its extra clips.</summary>
    Exposed = 1,
    /// <summary>A leaky gutter, a stain down the wall by the entry. A drip loop and the box's seal.</summary>
    Wet = 2,
    /// <summary>Crumbling render: the box wants wall plugs.</summary>
    Render = 4,
    /// <summary>A trike or a dog's bowl inside: staples every foot and the socket's second screw.</summary>
    Busy = 8,
}

/// <summary>
/// A point the standard asks for beyond what the stage must have (IN1). Optional: done, it costs <see cref="Minutes"/>; skipped
/// where the house <see cref="Need"/>s it, it leaves <see cref="Defect"/> (of its <see cref="Kind"/>); skipped where it
/// doesn't, the time is saved. The spare pair needs no house: skipped, the next extension or second line starts at the box.
/// </summary>
public sealed record StandardPoint(string Id, InstallStep Stage, string Verb, int Minutes, Tools Needs, HouseNeed Need, DefectKind Kind, string Defect);

/// <summary>How a termination went in (IN2): let go as the screw seats, too early (loose) or too late (the wire nicked).</summary>
public enum Seat { Seated, Loose, Nicked }

public sealed record InstallTestResult(bool DialTone, InstallStep? FaultAt);

/// <summary>
/// A twist (D31): something about this particular house that adds one action at the start of one stage, so installs stop
/// feeling identical. Bodging that stage leaves the twist's own trouble behind as well.
/// </summary>
public sealed record InstallTwist(string Id, InstallStep Stage, string Title, string Verb, int Minutes, Tools Needs, string Defect);

public sealed record InstallOutcome(
    string CustomerId, bool Complete, bool Tested, int ElapsedMinutes, int OvertimeMinutes, bool Delegated, IReadOnlyList<string> Defects,
    IReadOnlyList<DefectKind>? Kinds = null, bool OnePairOnly = false, Seen? Seen = null, IReadOnlyList<InstallStep>? Stages = null)
{
    public bool Perfect => Complete && Defects.Count == 0;
    /// <summary>What kind each defect is (a storm brings out only the weather's).</summary>
    public DefectKind KindOf(int i) => Kinds is { } k && i < k.Count ? k[i] : DefectKind.Hidden;
}

/// <summary>
/// THE INSTALL (customer's house, Act 0–1). Bring the line from the eave to the main socket, by hand, in order:
/// clip the lead-in down the wall, fit the junction box, mount the socket, staple the cable along the skirting,
/// plug in the modem, then listen for dial tone.
///  • the standard (IN1, D76): each stage has points it must have and points the standard asks for (more clips, a drip
///    loop, the box's seal and wall plugs, the socket's second screw, staples along the skirting). The house shows which
///    it really needs (a bent aerial, a stained gutter, crumbling render, a trike in the hall): skip a needed one and it
///    breaks later; skip one it doesn't need and the time is saved. There is no rush key.
///  • some houses hide a fault (a clip that didn't bite, a damp terminal). Only the dial-tone test finds it;
///    skipping the test leaves it in the wall.
/// Soft clock: going over never fails, it only costs that customer's patience.
/// </summary>
public sealed class InstallJob
{
    public const int SoftClockMinutes = 90, TestMinutes = 4;

    public static readonly IReadOnlyList<InstallStepDef> Steps = new[]
    {
        new InstallStepDef(InstallStep.DropWire, "Lead-in", "Clip the lead-in", 3, 8, true, Tools.CableDrum,
            "a lead-in held up by one clip and optimism", "a wall clip that never bit into the brick"),
        new InstallStepDef(InstallStep.JunctionBox, "Junction box", "Fit the junction box", 2, 6, true, Tools.Toolbox,
            "a junction box with no lid, in the rain", "a damp terminal in the junction box"),
        new InstallStepDef(InstallStep.Socket, "Main socket", "Screw on the main socket", 2, 5, false, Tools.Toolbox,
            "a main socket hanging by one screw", ""),
        new InstallStepDef(InstallStep.Cable, "Skirting cable", "Staple the cable to the skirting", 3, 5, false, Tools.CableDrum | Tools.Toolbox,
            "a cable left loose across the carpet, found by the vacuum cleaner", "a staple driven straight through the cable"),
        new InstallStepDef(InstallStep.Modem, "Modem", "Plug in the modem", 1, 3, false, Tools.ModemBox, "", ""),
        new InstallStepDef(InstallStep.Test, "Dial tone", "Listen for dial tone", 1, TestMinutes, false, Tools.None, "", ""),
    };

    /// <summary>The standard, in the order a careful installer does it. Ids are saved: never rename one.</summary>
    public static readonly IReadOnlyList<StandardPoint> Standard = new[]
    {
        new StandardPoint("clips", InstallStep.DropWire, "Two more clips down the wall", 4, Tools.Toolbox, HouseNeed.Exposed, DefectKind.Weather,
            "a lead-in the wind worked loose between its clips"),
        new StandardPoint("drip", InstallStep.DropWire, "A drip loop in the lead-in", 3, Tools.CableDrum, HouseNeed.Wet, DefectKind.Weather,
            "rain running down the lead-in into the junction box"),
        new StandardPoint("seal", InstallStep.JunctionBox, "Seal the junction box", 3, Tools.Toolbox, HouseNeed.Wet, DefectKind.Weather,
            "a junction box with a tide mark inside"),
        new StandardPoint("plugs", InstallStep.JunctionBox, "Wall plugs for the box", 4, Tools.Toolbox, HouseNeed.Render, DefectKind.Wear,
            "a junction box pulling out of the crumbling render"),
        new StandardPoint("spare", InstallStep.JunctionBox, "Wire the spare pair too", 3, Tools.Toolbox, HouseNeed.None, DefectKind.Wear, ""),
        new StandardPoint("screw", InstallStep.Socket, "The socket's second screw", 2, Tools.Toolbox, HouseNeed.Busy, DefectKind.Wear,
            "a main socket hanging by one screw (the trike found it)"),
        new StandardPoint("staples", InstallStep.Cable, "Staples every foot along the skirting", 4, Tools.Toolbox, HouseNeed.Busy, DefectKind.Wear,
            "a cable along the skirting pulled loose and chewed"),
    };

    // ---- the terminations (IN2): a steady hand --------------------------------------------------------------
    /// <summary>
    /// Where in the hold the screw seats (thousandths of the whole hold): let go here. The hold runs on past it to 1000,
    /// which is a wire nicked under the screw. Shift+E halves the hold, so the same share is half the time.
    /// </summary>
    public const int SeatAt = 750;

    /// <summary>Either side of the seat, in thousandths of the hold, that still counts: tiredness narrows it; "steady hands: generous" doubles it.</summary>
    public static int Window(Tiredness tired, bool generous, double certBonus = 1.0) => (int)Math.Round((tired switch
    {
        Tiredness.Rested => 75, Tiredness.Tired => 55, Tiredness.Exhausted => 40, _ => 25,
    }) * (generous ? 2 : 1) * certBonus);

    /// <summary>The judgement, pure: the same release, the same tiredness, the same result.</summary>
    public static Seat Judge(int releasePermille, Tiredness tired, bool generous = false, double certBonus = 1.0)
    {
        int w = Window(tired, generous, certBonus);
        return releasePermille < SeatAt - w ? Seat.Loose : releasePermille > SeatAt + w ? Seat.Nicked : Seat.Seated;
    }

    /// <summary>The stages whose first action is a termination: the pair screwed down in the junction box and behind the main socket.</summary>
    public static bool Terminates(InstallStep step) => step is InstallStep.JunctionBox or InstallStep.Socket;
    /// <summary>The next action on this stage is its termination (its first own action, after any twist).</summary>
    public bool TerminationNext(InstallStep step) => Terminates(step) && Progress(step) == TwistOffset(step) && CanDo(step);
    public Seat SeatOf(InstallStep step) => _seats[(int)step];

    private static string SeatDefect(InstallStep step, Seat seat) => (step, seat) switch
    {
        (InstallStep.JunctionBox, Seat.Loose) => "a pair screwed down loose in the junction box: it crackles when the wind blows",
        (InstallStep.JunctionBox, _) => "a wire nicked under a terminal screw in the junction box",
        (_, Seat.Loose) => "a loose termination behind the main socket: the line drops when a door slams",
        _ => "a nicked wire behind the main socket",
    };

    /// <summary>
    /// The termination done by hand (IN2): one action like <see cref="Do"/>, judged by where in the hold E was let go.
    /// <paramref name="fast"/> (Shift+E) takes half the minutes. A loose one passes the dial-tone test today; a nicked one doesn't.
    /// </summary>
    public bool Terminate(InstallStep step, int releasePermille, Tiredness tired, bool fast = false, bool generous = false, Tools onSite = Tools.All, double certBonus = 1.0)
    {
        if (!TerminationNext(step)) return false;
        int minutes = MinutesFor(step);
        if (!Do(step, onSite)) return false;
        if (fast) ElapsedMinutes -= minutes / 2;
        _seats[(int)step] = Judge(releasePermille, tired, generous, certBonus);
        return true;
    }

    /// <summary>
    /// What a house needs, from the seed and its lot (0-2 of the four, about a third with none): the same house always needs
    /// the same, whoever installs it and whenever.
    /// </summary>
    public static HouseNeed HouseNeeds(ulong seed, string lotId)
    {
        var rng = new DetRng(DetRng.Derive(seed, $"house:{lotId}"));
        int n = rng.Range(0, 100) switch { < 30 => 0, < 75 => 1, _ => 2 };
        var all = new List<HouseNeed> { HouseNeed.Exposed, HouseNeed.Wet, HouseNeed.Render, HouseNeed.Busy };
        var needs = HouseNeed.None;
        for (int i = 0; i < n; i++) { int k = rng.Range(0, all.Count); needs |= all[k]; all.RemoveAt(k); }
        return needs;
    }

    private static readonly InstallStep[] FaultCandidates = { InstallStep.DropWire, InstallStep.JunctionBox, InstallStep.Cable };

    public const int TwistPermille = 333;
    public static readonly IReadOnlyList<InstallTwist> Twists = new[]
    {
        new InstallTwist("ivy", InstallStep.DropWire, "Ivy up the wall", "Cut back the ivy", 8, Tools.Toolbox, "ivy growing back through the lead-in's clips"),
        new InstallTwist("dog", InstallStep.DropWire, "A dog in the garden", "Make friends with the dog", 5, Tools.None, "a dog that now goes for your van on sight"),
        new InstallTwist("old-box", InstallStep.JunctionBox, "An old NezTel box", "Take the old NezTel box off the wall", 6, Tools.Toolbox, "the old NezTel box left live behind yours"),
        new InstallTwist("wasps", InstallStep.JunctionBox, "A wasps' nest", "Move the wasps' nest from behind the junction box", 10, Tools.Toolbox, "a junction box the wasps moved back into"),
        new InstallTwist("kitchen", InstallStep.Socket, "Socket by the kettle", "Find a spot away from the kettle for the socket", 6, Tools.Toolbox, "a socket over the kettle, steaming"),
        new InstallTwist("wallpaper", InstallStep.Cable, "New wallpaper", "Ease the skirting off without marking the new wallpaper", 6, Tools.Toolbox, "a cable tacked over the new wallpaper (they noticed)"),
    };

    public string CustomerId { get; }
    public string CustomerName { get; }
    /// <summary>This house's twist, or null for a plain install.</summary>
    public InstallTwist? Twist { get; }
    private readonly int[] _progress = new int[Steps.Count];
    private readonly bool[] _rushed = new bool[Steps.Count];
    private readonly bool[] _standard = new bool[Standard.Count];
    private readonly Seat[] _seats = new Seat[Steps.Count];
    private InstallStep? _fault;
    /// <summary>What this house needs of the standard (its tells show it).</summary>
    public HouseNeed House { get; }

    public int ElapsedMinutes { get; private set; }
    /// <summary>The last dial-tone test passed and nothing has been touched since.</summary>
    public bool Tested { get; private set; }
    /// <summary>A stage the test showed to be bad and that still needs redoing.</summary>
    public InstallStep? KnownFault { get; private set; }

    private InstallJob(string customerId, string customerName, InstallStep? fault, InstallTwist? twist = null, HouseNeed house = HouseNeed.None)
    {
        CustomerId = customerId; CustomerName = customerName; _fault = fault; Twist = twist; House = house;
    }

    /// <summary>Same seed, same job: the same hidden fault and the same twist. <paramref name="twists"/> is off for a new player's first install.</summary>
    public static InstallJob Generate(ulong seed, string customerId, string customerName, int faultPermille = 350, bool twists = false, HouseNeed house = HouseNeed.None)
    {
        var rng = new DetRng(seed);
        InstallStep? fault = rng.ChancePermille(faultPermille) ? FaultCandidates[rng.Next(FaultCandidates.Length)] : null;
        var trng = new DetRng(DetRng.Derive(seed, "twist"));   // its own stream, so twists never change which jobs have faults
        InstallTwist? twist = twists && trng.ChancePermille(TwistPermille) ? Twists[trng.Next(Twists.Count)] : null;
        return new InstallJob(customerId, customerName, fault, twist, house);
    }

    /// <summary>Clicks this stage takes here: one more where the twist is.</summary>
    public int Clicks(InstallStep step) => Def(step).Clicks + (Twist?.Stage == step ? 1 : 0);
    /// <summary>Is the next action on this stage the twist?</summary>
    public bool TwistNext(InstallStep step) => Twist?.Stage == step && _progress[(int)step] == 0;
    /// <summary>How many of this stage's clicks come before its ordinary work (the twist, if it's here).</summary>
    public int TwistOffset(InstallStep step) => Twist?.Stage == step ? 1 : 0;
    public string VerbFor(InstallStep step) => TwistNext(step) ? Twist!.Verb : Def(step).Verb;
    public int MinutesFor(InstallStep step) => TwistNext(step) ? Twist!.Minutes : Def(step).MinutesPerClick;

    // ---- saving a job in the middle --------------------------------------------------------------
    public InstallProgress Snapshot() => new()
    {
        Progress = (int[])_progress.Clone(), Rushed = (bool[])_rushed.Clone(), Standard = (bool[])_standard.Clone(), Seats = _seats.Select(x => (int)x).ToArray(), ElapsedMinutes = ElapsedMinutes, Tested = Tested,
        FaultFixed = _fault is null, KnownFault = KnownFault is { } k ? (int)k : -1,
    };

    /// <summary>Put a freshly generated job back to where a save left it. A snapshot from a different shape of job is ignored.</summary>
    public InstallJob Restore(InstallProgress p)
    {
        if (p.Progress.Length != _progress.Length || p.Rushed.Length != _rushed.Length) return this;
        p.Progress.CopyTo(_progress, 0); p.Rushed.CopyTo(_rushed, 0);
        if (p.Standard.Length == _standard.Length) p.Standard.CopyTo(_standard, 0);   // a job saved before the standard (v29) has none done
        if (p.Seats.Length == _seats.Length) for (int i = 0; i < _seats.Length; i++) _seats[i] = (Seat)p.Seats[i];   // before IN2 (v30): all seated
        ElapsedMinutes = p.ElapsedMinutes; Tested = p.Tested;
        if (p.FaultFixed) _fault = null;
        KnownFault = p.KnownFault >= 0 && p.KnownFault < Steps.Count ? (InstallStep)p.KnownFault : null;
        return this;
    }

    // ---- what the player can see -------------------------------------------------------------
    public static InstallStepDef Def(InstallStep step) => Steps[(int)step];
    public int Progress(InstallStep step) => _progress[(int)step];
    public bool IsDone(InstallStep step) => step == InstallStep.Test ? Tested : _progress[(int)step] >= Clicks(step);
    /// <summary>The stage went in wrong (a tired slip): it hangs crooked, and it will fail.</summary>
    public bool IsRushed(InstallStep step) => _rushed[(int)step];

    // ---- the standard (IN1) ----------------------------------------------------------------------
    public static int StandardIndex(string id) => Standard.ToList().FindIndex(p => p.Id == id);
    public bool StandardDone(int i) => _standard[i];
    /// <summary>Does this house need the point (the spare pair is never needed, only wise)?</summary>
    public bool Needs(StandardPoint p) => p.Need != HouseNeed.None && (House & p.Need) != 0;
    /// <summary>A point can be done once its stage is begun, until the job is signed off.</summary>
    public bool StandardOpen(int i) => !_standard[i] && Progress(Standard[i].Stage) > 0;
    public bool DoStandard(int i, Tools onSite = Tools.All)
    {
        if (i < 0 || i >= Standard.Count || !StandardOpen(i) || (Standard[i].Needs & ~onSite) != Tools.None) return false;
        ElapsedMinutes += Standard[i].Minutes;
        _standard[i] = true;
        return true;
    }
    /// <summary>Only the pair in use was wired at the box.</summary>
    public bool OnePairOnly => !_standard[StandardIndex("spare")];
    public bool OverClock => ElapsedMinutes > SoftClockMinutes;
    /// <summary>The job's own minutes, done properly (the clock follows these, Town/DayClock): every click, the twist, the test.</summary>
    public int PlannedMinutes => Steps.Where(d => d.Step != InstallStep.Test).Sum(d => d.Clicks * d.MinutesPerClick) + (Twist?.Minutes ?? 0) + TestMinutes
        + Standard.Where(p => Needs(p)).Sum(p => p.Minutes);
    /// <summary>Steps (clicks) done of <see cref="StepsTotal"/>: every click on every stage, then the test.</summary>
    public int StepsDone => Steps.Where(d => d.Step != InstallStep.Test).Sum(d => Math.Min(_progress[(int)d.Step], Clicks(d.Step))) + (Tested ? 1 : 0);
    public int StepsTotal => Steps.Where(d => d.Step != InstallStep.Test).Sum(d => Clicks(d.Step)) + 1;
    /// <summary>Everything physical is in. The job can be signed off (tested or not).</summary>
    public bool CanFinish => Steps.All(d => d.Step == InstallStep.Test || IsDone(d.Step));

    /// <summary>The stage to work on now; null when only the (optional) test is left.</summary>
    public InstallStep? NextStep => Steps.Where(d => d.Step != InstallStep.Test && !IsDone(d.Step)).Select(d => (InstallStep?)d.Step).FirstOrDefault();

    public bool CanDo(InstallStep step) => step == InstallStep.Test ? CanFinish : NextStep == step;

    // ---- verbs --------------------------------------------------------------------------------
    /// <summary>What has to be on site for the next action on this stage. The top clip of the lead-in is up a ladder.</summary>
    public Tools Needs(InstallStep step) =>
        TwistNext(step) ? Twist!.Needs
        : Def(step).Needs | (step == InstallStep.DropWire && Progress(step) == TwistOffset(step) ? Tools.Ladder : Tools.None);

    public Tools Missing(InstallStep step, Tools onSite) => Needs(step) & ~onSite;

    /// <summary>One careful action on a stage. Returns false if it isn't this stage's turn or the kit isn't there.</summary>
    public bool Do(InstallStep step, Tools onSite = Tools.All)
    {
        if (step == InstallStep.Test) return CanFinish && Test().DialTone;
        if (!CanDo(step) || Missing(step, onSite) != Tools.None) return false;
        if (TerminationNext(step)) _seats[(int)step] = Seat.Seated;   // a careful hand lets go as it seats (Terminate judges the player's)
        ElapsedMinutes += MinutesFor(step);
        _progress[(int)step]++;
        Tested = false;
        if (IsDone(step) && KnownFault == step) { KnownFault = null; _fault = null; } // redone properly
        return true;
    }

    /// <summary>A tired hand: the stage was done carefully but went in wrong all the same. It counts like a bodge, and nobody knows yet.</summary>
    public void Slip(InstallStep step)
    {
        if (step != InstallStep.Test && IsDone(step)) _rushed[(int)step] = true;
    }

    /// <summary>Lift the handset. Finds a hidden fault (that stage then needs one more careful action). Never finds a bodge.</summary>
    public InstallTestResult Test()
    {
        if (!CanFinish) return new InstallTestResult(false, null);
        ElapsedMinutes += TestMinutes;
        if (_fault is { } f)
        {
            KnownFault = f;
            _progress[(int)f] = Clicks(f) - 1;
            _rushed[(int)f] = false;
            Tested = false;
            return new InstallTestResult(false, f);
        }
        // a nicked wire: no dial tone from there, so the termination is done again (a loose one still passes today)
        if (Steps.FirstOrDefault(d => _seats[(int)d.Step] == Seat.Nicked) is { } nick)
        {
            KnownFault = nick.Step;
            _progress[(int)nick.Step] = TwistOffset(nick.Step);
            Tested = false;
            return new InstallTestResult(false, nick.Step);
        }
        Tested = true;
        return new InstallTestResult(true, null);
    }

    // ---- result -------------------------------------------------------------------------------
    public InstallOutcome Evaluate()
    {
        // a slip and a fault left in the wall are hidden (a storm doesn't find them); a needed point skipped is the weather's or wear's
        var defects = new List<(string Text, DefectKind Kind, InstallStep Stage)>();   // HO4: and where on the line each is
        defects.AddRange(Steps.Where(d => _rushed[(int)d.Step]).Select(d => (d.SlipDefect, DefectKind.Hidden, d.Step)));
        if (_fault is { } f) defects.Add((Def(f).FaultDefect, DefectKind.Hidden, f));
        defects.AddRange(Steps.Where(d => _seats[(int)d.Step] != Seat.Seated).Select(d => (SeatDefect(d.Step, _seats[(int)d.Step]), DefectKind.Hidden, d.Step)));
        var skipped = new List<(string, int)>();   // IN3: what the customer can see was skipped, and its defect
        for (int i = 0; i < Standard.Count; i++)
            if (!_standard[i] && Needs(Standard[i]))
            {
                if (JobSheets.Visible.Contains(Standard[i].Id)) skipped.Add((Standard[i].Id, defects.Count));
                defects.Add((Standard[i].Defect, Standard[i].Kind, Standard[i].Stage));
            }
        int over = Math.Max(0, ElapsedMinutes - SoftClockMinutes);
        return new InstallOutcome(CustomerId, CanFinish, Tested, ElapsedMinutes, over, false,
            defects.Select(d => d.Text).ToList(), defects.Select(d => d.Kind).ToList(), OnePairOnly, new Seen(skipped, Tested, over),
            defects.Select(d => d.Stage).ToList());
    }

    /// <summary>A technician does it instead (80–90% right). Mistakes look fine today and surface later.</summary>
    public InstallOutcome Delegate(ulong seed, int accuracyPermille)
    {
        var rng = new DetRng(seed);
        var defects = rng.ChancePermille(accuracyPermille) ? new List<string>() : new List<string> { "a socket the technician swore was tested" };
        return new InstallOutcome(CustomerId, true, true, 0, 0, true, defects);
    }
}
