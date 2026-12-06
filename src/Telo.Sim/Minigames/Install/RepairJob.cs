using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Minigames.Install;

/// <summary>
/// A repair at the house (HO4, `POLISH.md` §1: doing something is doing something). Lift their handset: dead. Follow the line
/// out from the socket (the socket, the skirting cable, the junction box, the lead-in), checking each part until you find the
/// one that's wrong; redo it; listen again. The fault is finished only when the part that was wrong is redone and the line
/// tested. Checking the parts in order is the trade; redoing the wrong part costs its minutes and fixes nothing.
/// Pure and not saved: a repair half-done when the game is saved starts again at the handset.
/// </summary>
public sealed class RepairJob
{
    /// <summary>The line from the socket out to the street: the order a repairer follows it.</summary>
    public static readonly IReadOnlyList<InstallStep> Line = new[] { InstallStep.Socket, InstallStep.Cable, InstallStep.JunctionBox, InstallStep.DropWire };
    public const int CheckMinutes = 4;
    public const Tools Needs = Tools.Toolbox;

    public string FaultId { get; }
    public string CustomerId { get; }
    public string CustomerName { get; }
    /// <summary>Where the fault is. The player finds it by checking; the sim knows.</summary>
    public InstallStep At { get; }
    public int ElapsedMinutes { get; private set; }
    /// <summary>Minutes of it the clock has already been moved on by (<c>Simulation.RepairWorked</c>).</summary>
    public int Clocked { get; set; }
    /// <summary>The handset lifted once: the line is dead, now follow it.</summary>
    public bool Heard { get; private set; }
    public bool Found => _checked.Contains(At);
    public bool Redone { get; private set; }
    /// <summary>Redone and listened to: dial tone. The fault can be closed.</summary>
    public bool Fixed { get; private set; }
    private readonly HashSet<InstallStep> _checked = new();
    private readonly HashSet<InstallStep> _redone = new();

    public RepairJob(string faultId, string customerId, string customerName, InstallStep at)
    {
        FaultId = faultId; CustomerId = customerId; CustomerName = customerName; At = at;
    }

    /// <summary>Where a fault lies on the line: where it was skimped (v33), else as its source suggests, else from its id.</summary>
    public static InstallStep StageOf(Fault f) => f.Stage ?? f.Source switch
    {
        StormRules.Source => InstallStep.DropWire,
        "order" or TownRules.SolSource => InstallStep.Socket,
        "frame" or "wet-pair" => InstallStep.JunctionBox,
        _ => Line[(int)(DetRng.Derive(0, f.Id) % (ulong)Line.Count)],
    };

    /// <summary>Minutes to redo a part: the install's own minutes for it.</summary>
    public static int RedoMinutes(InstallStep step) => InstallJob.Def(step).Clicks * InstallJob.Def(step).MinutesPerClick;

    /// <summary>Minutes a careful repairer takes for a fault here: listen, check outward to it, redo it, listen.</summary>
    public static int PlannedMinutes(InstallStep at) =>
        2 * InstallJob.TestMinutes + CheckMinutes * (Line.ToList().IndexOf(at) + 1) + RedoMinutes(at);

    public bool Checked(InstallStep step) => _checked.Contains(step);
    public bool WasRedone(InstallStep step) => _redone.Contains(step);

    /// <summary>Lift the handset and listen: dial tone only once the right part is redone (then the repair is fixed).</summary>
    public bool Listen()
    {
        ElapsedMinutes += InstallJob.TestMinutes;
        Heard = true;
        if (Redone) Fixed = true;
        return Redone;
    }

    /// <summary>Check one part of the line (open it up, look, meter it): true if the fault is here. Once is enough.</summary>
    public bool? Check(InstallStep step, Tools onSite = Tools.All)
    {
        if (!Line.Contains(step) || !Heard || _checked.Contains(step) || (onSite & Needs) != Needs) return null;
        ElapsedMinutes += CheckMinutes;
        _checked.Add(step);
        return step == At;
    }

    /// <summary>Redo a part: its minutes either way; only the part that was wrong fixes the line. The toolbox has the clips,
    /// the staples and a length of wire for it.</summary>
    public bool Redo(InstallStep step, Tools onSite = Tools.All)
    {
        if (!Line.Contains(step) || _redone.Contains(step) || (onSite & Needs) != Needs) return false;
        ElapsedMinutes += RedoMinutes(step);
        _redone.Add(step);
        if (step == At) Redone = true;
        return true;
    }
}
