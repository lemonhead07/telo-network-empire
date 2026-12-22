using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Net;

/// <summary>What testing each way at a pit says about where the wet joint is.</summary>
public enum JointSide
{
    /// <summary>The frame side reads good, the street side wet: the joint is further out.</summary>
    Further,
    /// <summary>The frame side reads wet: the joint is back towards the exchange.</summary>
    Nearer,
    /// <summary>The sleeve is full of water: this is the joint.</summary>
    Here,
}

/// <summary>
/// FX1 (`THE_CALENDAR.md` §6, `JOB_CHAINS.md` §3.2): faults on shared cable. Now and then, from Act 2, rain gets into the joint
/// in a pit at one of a cable's terminals and every home from that terminal out goes dead. The trade finds it in four moves:
/// test one of the dead pairs at the frame (the needle says wet; the loop resistance to the water ÷ the cable's ohms per km is
/// how far, the trade's sum); sectionalise: lift a pit's lid on that cable and test each way (the side that reads wet is the
/// side the joint is on); re-make the joint (toolbox); test it again each way to prove it. Failure costs time: a pit opened in
/// the wrong place still says which way to go. Distances are derived from the cable's plan and its houses, never saved; the
/// fault itself is <see cref="GameState.StreetFault"/> (v38).
/// </summary>
public static class StreetFaults
{
    /// <summary>The first act a joint can take water (Act 0 is the demo and Act 1 the first streets: they stay steady).</summary>
    public const int FromAct = 2;
    /// <summary>A morning's chance (permille) of a wet joint, when one can happen (about one every five or six weeks).</summary>
    public const int ChancePermille = 25;
    /// <summary>Days after one is fixed before the next can happen.</summary>
    public const int GapDays = 21;
    /// <summary>Satisfaction a dead home loses each day (a bad line loses 2).</summary>
    public const int DeadDayCost = 3;
    /// <summary>A joint takes out at least this many homes, or it waits for a busier cable.</summary>
    public const int MinDead = 2;
    public const int TestMinutes = 5, OpenMinutes = 20, RemakeMinutes = 30, ProveMinutes = 10;

    // ---- the sum -----------------------------------------------------------------------------------------------------
    /// <summary>Metres from the frame to the pit of this terminal: the cable's run to its first house, then the walk along the street to the first house it serves.</summary>
    public static double PitM(ContentDb c, CableDef k, int terminal)
    {
        int i = terminal * NetPlan.PerTerminal;
        if (k.Lots.Count == 0 || i >= k.Lots.Count) return FarM(c, k);
        return k.LengthM + LineReadings.AlongStreet(c, k, k.Lots[i]);
    }

    /// <summary>Metres from the frame to the far end of the cable: its farthest house (the houses are listed in pair order, not by distance).</summary>
    public static double FarM(ContentDb c, CableDef k) =>
        k.Lots.Count == 0 ? k.LengthM : k.LengthM + k.Lots.Max(id => LineReadings.AlongStreet(c, k, id));

    /// <summary>The cable's terminals (four pairs each), so its pits.</summary>
    public static int Terminals(CableDef k) => (k.Lots.Count + NetPlan.PerTerminal - 1) / NetPlan.PerTerminal;

    /// <summary>The houses a joint at this terminal takes out: the ones it serves and every house further out on the cable.</summary>
    public static IReadOnlyList<string> BelowJoint(CableDef k, int terminal) =>
        k.Lots.Skip(terminal * NetPlan.PerTerminal).ToList();

    /// <summary>The loop resistance a test set reads over this many metres of the cable (the same sum as <see cref="LineReadings"/>), to the nearest ohm.</summary>
    public static int OhmsAt(CableDef k, double metres) => (int)Math.Round(metres / 1000 * k.OhmsPerKm);

    /// <summary>The distance the trade's sum gives: loop resistance ÷ ohms per km.</summary>
    public static double MetresFromOhms(CableDef k, double ohms) => k.OhmsPerKm <= 0 ? 0 : ohms / k.OhmsPerKm * 1000;

    /// <summary>Testing each way at pit <paramref name="opened"/> when the wet joint is in pit <paramref name="joint"/>.</summary>
    public static JointSide Sectionalise(int joint, int opened) => opened == joint ? JointSide.Here : opened < joint ? JointSide.Further : JointSide.Nearer;

    /// <summary>A pit's name, as the line plan and the job card say it: the cable's code and the pairs its terminal serves ("CL 5–8").</summary>
    public static string PitName(CableDef k, int t) => $"{k.Code} {t * NetPlan.PerTerminal + 1}–{Math.Min((t + 1) * NetPlan.PerTerminal, k.Lots.Count)}";

    // ---- the fault -----------------------------------------------------------------------------------------------------
    public static StreetFault? Open(GameState s) => s.StreetFault;
    public static CableDef? CableOf(GameState s, ContentDb c) => s.StreetFault is { } f ? c.Cable(f.CableId) : null;

    /// <summary>The homes the wet joint has taken out: live lines on that cable from its terminal out.</summary>
    public static List<Customer> Dead(GameState s, ContentDb c)
    {
        if (s.StreetFault is not { } f || c.Cable(f.CableId) is not { } k) return new();
        return DeadIf(s, c, k, f.Terminal);
    }

    private static List<Customer> DeadIf(GameState s, ContentDb c, CableDef k, int t)
    {
        var below = BelowJoint(k, t).ToHashSet();
        return s.Customers.Where(x => x.Live && x.Installed && x.LotId is { } l && below.Contains(l) && SwitchRules.PairOf(s, c, x)?.Cable.Id == k.Id).ToList();
    }

    public static bool IsDead(GameState s, ContentDb c, Customer? cust) =>
        cust is not null && s.StreetFault is not null && Dead(s, c).Any(x => x.Id == cust.Id);

    /// <summary>Has a joint taken water this morning? Seeded on its own dice (<c>wetjoint:{day}</c>), never on the morning after a storm.</summary>
    public static void Morning(GameState s, ContentDb c)
    {
        if (s.StreetFault is not null || s.ActIndex < FromAct || !Onboarding.Reached(s, c, OnboardingStep.Free)) return;
        if (s.StreetFaultClosedDay > 0 && s.Day - s.StreetFaultClosedDay < GapDays) return;
        if (StormRules.StormOn(s, c, s.Day - 1)) return;   // the storm's own morning is busy enough (DP5)
        var rng = new DetRng(DetRng.Derive(s.Seed, $"wetjoint:{s.Day}"));
        if (!rng.ChancePermille(ChancePermille)) return;
        var joints = SwitchRules.Landed(s, c)
            .SelectMany(k => Enumerable.Range(0, Terminals(k)).Select(t => (k, t)))
            .Where(j => DeadIf(s, c, j.k, j.t).Count >= MinDead).ToList();
        if (joints.Count == 0) return;
        var (cable, term) = joints[rng.Range(0, joints.Count)];
        // RICH1: pick fault signature from an isolated derived RNG so existing morning rng sequence stays unchanged
        var kindRng = new DetRng(DetRng.Derive(s.Seed, $"sfkind:{s.Day}:{cable.Id}"));
        var kind = (StreetFaultKind)kindRng.Range(0, 4);
        s.StreetFault = new StreetFault { CableId = cable.Id, Terminal = term, Day = s.Day, Kind = kind };
        int n = Dead(s, c).Count;
        s.Emit(EventKind.Defect, $"{Cap(Count(n))} homes on the {cable.Name} cable went dead overnight. Somebody rang from the phone box: looks like a {KindTitle(kind)} in a pit.", cable.Id);
    }

    public static string KindCode(StreetFaultKind k) => k switch
    {
        StreetFaultKind.OpenCircuit => "dis",
        StreetFaultKind.ShortCircuit => "short",
        StreetFaultKind.EarthLeak => "earth",
        _ => "wet",
    };

    public static string KindTitle(StreetFaultKind k) => k switch
    {
        StreetFaultKind.OpenCircuit => "open circuit (dis)",
        StreetFaultKind.ShortCircuit => "dead short",
        StreetFaultKind.EarthLeak => "earth leak",
        _ => "wet joint",
    };

    public static string RemakeVerb(StreetFaultKind k) => k switch
    {
        StreetFaultKind.OpenCircuit => "Splice the broken pair",
        StreetFaultKind.ShortCircuit => "Separate & insulate the short",
        StreetFaultKind.EarthLeak => "Dry & re-bond the earth screen",
        _ => "Re-make the wet joint",
    };

    /// <summary>A day dead is remembered by everyone on it.</summary>
    public static void Day(GameState s, ContentDb c)
    {
        var dead = Dead(s, c);
        // everyone on it has gone (to NezTel, or moved): nobody's waiting on the joint, so it waits for the next dry spell
        if (s.StreetFault is not null && dead.Count == 0) { s.StreetFault = null; s.StreetFaultClosedDay = s.Day; return; }
        foreach (var x in dead) x.Satisfaction = Math.Max(0, x.Satisfaction - DeadDayCost);
    }

    // ---- the procedure -------------------------------------------------------------------------------------------------
    /// <summary>The loop resistance the test set reads from the frame to the water, and the distance the sum gives (to the tenth of a km, as the needle reads).</summary>
    public static (int Ohms, double Km)? Reading(GameState s, ContentDb c)
    {
        if (s.StreetFault is not { } f || c.Cable(f.CableId) is not { } k) return null;
        int ohms = OhmsAt(k, PitM(c, k, f.Terminal));
        return (ohms, Math.Round(MetresFromOhms(k, ohms) / 100) / 10);
    }

    public static string Km(double km) => km.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The needle on a dead pair, in the trade's words, with the sum (plus exact TDR metre echo if owned).</summary>
    public static string Words(GameState s, ContentDb c)
    {
        if (s.StreetFault is not { } f || CableOf(s, c) is not { } k || Reading(s, c) is not { } r) return "";
        string sig = f.Kind switch
        {
            StreetFaultKind.OpenCircuit => $"DIS (open): infinite loop on leg A. Capacitance kick ≈ {Km(r.Km)} km out",
            StreetFaultKind.ShortCircuit => $"SHORT: 2 Ω across A/B. {r.Ohms} Ω loop ÷ {k.OhmsPerKm} Ω/km = {Km(r.Km)} km out",
            StreetFaultKind.EarthLeak => $"EARTH LEAK: A-leg 0.8 MΩ to sheath. {r.Ohms} Ω ÷ {k.OhmsPerKm} Ω/km = {Km(r.Km)} km out",
            _ => $"WET: insulation 0.3 MΩ. {r.Ohms} Ω loop to the water ÷ {k.OhmsPerKm} Ω/km = {Km(r.Km)} km out",
        };
        if (GearRules.Has(s, "gear.tdr"))
        {
            double metres = PitM(c, k, f.Terminal);
            sig += $"  |  TDR echo: {metres:0} m ±2 m — pit {PitName(k, f.Terminal)}";
        }
        return sig;
    }

    /// <summary>Clip the test set on a dead pair at the frame: the reading goes on the job card.</summary>
    public static bool TestAtFrame(GameState s)
    {
        if (s.StreetFault is not { Tested: false } f) return false;
        f.Tested = true;
        return true;
    }

    /// <summary>Lift the lid of the pit at this cable's terminal and test each way (null: no fault on this cable, it reads dry).</summary>
    public static JointSide? OpenPit(GameState s, string cableId, int t)
    {
        if (s.StreetFault is not { } f || f.CableId != cableId) return null;
        if (!f.Opened.Contains(t)) f.Opened.Add(t);
        return Sectionalise(f.Terminal, t);
    }

    /// <summary>What testing each way at this pit said, once it was opened (null: not opened, or no fault on its cable).</summary>
    public static JointSide? Said(GameState s, string cableId, int t) =>
        s.StreetFault is { } f && f.CableId == cableId && f.Opened.Contains(t) ? Sectionalise(f.Terminal, t) : null;

    public static bool Found(GameState s) => s.StreetFault is { } f && f.Opened.Contains(f.Terminal);

    /// <summary>Why the joint can't be re-made here yet (null: it can).</summary>
    public static string? RemakeBlocked(GameState s, Tools onSite) =>
        !Found(s) ? "find the wet joint first" : (onSite & Tools.Toolbox) == 0 ? "bring the toolbox" : null;

    /// <summary>Cut the wet sleeve off, dry and re-make the joint, a new sleeve on.</summary>
    public static bool Remake(GameState s, Tools onSite)
    {
        if (RemakeBlocked(s, onSite) is not null || s.StreetFault is not { Remade: false } f) return false;
        f.Remade = true;
        return true;
    }

    /// <summary>Test the re-made joint each way: both read good, the street comes back on.</summary>
    public static bool Prove(GameState s, ContentDb c)
    {
        if (s.StreetFault is not { Remade: true }) return false;
        s.StreetFault = null;
        s.StreetFaultClosedDay = s.Day;
        s.StreetFaultsFixed++;
        return true;
    }

    /// <summary>
    /// The pit the trade opens next: of the pits the tests so far haven't ruled out, the one nearest the frame reading (untested:
    /// the middle one). Opening it halves where the joint can be, so even a guess finds it in a few lifts.
    /// </summary>
    public static int? NextPit(GameState s, ContentDb c)
    {
        if (s.StreetFault is not { } f || c.Cable(f.CableId) is not { } k) return null;
        if (Found(s)) return f.Terminal;
        var left = Enumerable.Range(0, Terminals(k)).Where(t => !f.Opened.Contains(t)
            && f.Opened.All(o => Sectionalise(f.Terminal, o) == JointSide.Further ? t > o : t < o)).ToList();
        if (left.Count == 0) return null;
        if (!f.Tested || Reading(s, c) is not { } r) return left[left.Count / 2];
        // the needle reads to a tenth of a kilometre: the pits it can't tell apart are halved from the middle, as any of them could be it
        var near = left.Where(t => Math.Abs(PitM(c, k, t) / 1000 - r.Km) <= 0.05 + 1e-9).ToList();
        return near.Count > 0 ? near[near.Count / 2] : left.OrderBy(t => Math.Abs(PitM(c, k, t) / 1000 - r.Km)).ThenBy(t => t).First();
    }

    /// <summary>What a pit's lid and its test each way say, in the trade's words (for the phone and the job card).</summary>
    public static string SideWords(JointSide side, StreetFaultKind kind = StreetFaultKind.WetJoint) => side switch
    {
        JointSide.Further => $"frame side reads good, street side reads {KindCode(kind)}: it's further out",
        JointSide.Nearer => $"frame side reads {KindCode(kind)}: it's back towards the exchange",
        _ => kind switch
        {
            StreetFaultKind.OpenCircuit => "the copper leg snapped clean inside the sleeve: this is it",
            StreetFaultKind.ShortCircuit => "crushed pair shorted bare across A and B: this is it",
            StreetFaultKind.EarthLeak => "corroded braid leaking to the wet earth screen: this is it",
            _ => "the joint's sleeve is full of water: this is it",
        },
    };

    private static readonly string[] Small = { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" };
    private static string Cap(string w) => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w[1..];
    public static string Count(int n) => n >= 0 && n < Small.Length ? Small[n] : n.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
