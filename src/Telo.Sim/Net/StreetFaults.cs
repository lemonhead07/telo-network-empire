using Telo.Sim.Content;

namespace Telo.Sim.Net;

/// <summary>
/// FX1 (`THE_CALENDAR.md` §6, `JOB_CHAINS.md` §3.2): faults on shared cable. A wet joint in the pit at a terminal takes out
/// the street below it: every house on that cable from the terminal outwards. The trade finds it in three moves. Test at the
/// frame: the loop resistance to the joint, divided by the cable's ohms per km, is the distance (the trade's sum). Sectionalise
/// at the pillar: test the far side the same way. The two add up to the whole run, so the side that reads wrong is the fault.
/// Pure and derived: distances come from the cable's plan and its houses, never saved. Nothing here yet opens a fault in the
/// game (FX2 does); the rules are pinned now so the test set and the pillar read the same numbers.
/// </summary>
public static class StreetFaults
{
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

    /// <summary>The houses a joint at this terminal takes out: the ones it serves and every house further out on the cable.</summary>
    public static IReadOnlyList<string> BelowJoint(CableDef k, int terminal) =>
        k.Lots.Skip(terminal * NetPlan.PerTerminal).ToList();

    /// <summary>The loop resistance a test set reads over this many metres of the cable (the same sum as <see cref="LineReadings"/>).</summary>
    public static double OhmsAt(CableDef k, double metres) => metres / 1000 * k.OhmsPerKm;

    /// <summary>The distance the trade's sum gives: loop resistance ÷ ohms per km.</summary>
    public static double MetresFromOhms(CableDef k, double ohms) => k.OhmsPerKm <= 0 ? 0 : ohms / k.OhmsPerKm * 1000;

    /// <summary>
    /// Sectionalising at a joint's pit (FX1): the frame test locates the joint (<see cref="Near"/>), the pillar reads the far
    /// side (<see cref="Far"/>). Near and far add up to the cable's whole run, <see cref="FarM"/>, to within float rounding.
    /// </summary>
    public static (double Near, double Far) Sectionalise(ContentDb c, CableDef k, int terminal)
    {
        double pit = PitM(c, k, terminal);
        double near = MetresFromOhms(k, OhmsAt(k, pit));
        double far = MetresFromOhms(k, OhmsAt(k, FarM(c, k) - pit));
        return (near, far);
    }
}
