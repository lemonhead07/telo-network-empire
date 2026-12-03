using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public enum ThrowResult { Live, Dead, Crossed }

/// <summary>
/// THE FRAME (the switchboard, SB1, D71, docs/THE_FRAME.md): street cables land on strips on one side, the Board's numbers sit on
/// modules of eight on the other, and a jumper joins a customer's pair to their number. Where they live decides the pair (their
/// lot's place on its cable, cables.json); when they joined decides the number. It is one persistent object, not a puzzle per
/// visit: every wire stays where it was put, by you or by anyone else.
///  • twists belong to things, seeded per thing: a house with NezTel's old lead-in has no pair written on its card (sweep the
///    strip with the tone probe), and a module can have a dead number (test it; a spare circuit, or mend it)
///  • every live wire is somebody's telephone: pull it or plug over it and they go dead
///  • chaos: a hurried jumper, straight across the face. Works today, latent defect later
///  • staff jumpers can be loose; you can see them, and re-seat them before they become faults
///  • the frame holds only so many numbers until another module is fitted
/// A customer's position keeps the old names: <see cref="BoardPosition.AssignedPort"/> is their number,
/// <see cref="BoardPosition.TagRead"/> says their pair is written on the card, <see cref="BoardPosition.Jumper"/> is the number
/// their pair is jumpered to.
/// </summary>
public static class SwitchRules
{
    public const int Spares = 2, BaseStage = 3;
    /// <summary>Four panels (32) in town; each village wired in by a project brings one more (EA2f), and so does Millbrook (EA3a).</summary>
    public static int MaxStage(BoardState b) => BaseStage + b.ExtraPanels;
    public const long PanelPrice = 120;

    /// <summary>Eight subscribers a panel; up to four panels (32) before the next act's equipment takes over.</summary>
    public static int Size(BoardState b) => 8 * (b.Stage + 1);
    /// <summary>The two spare ports keep the same numbers however big the board grows, so a wire on one never has to move.</summary>
    // past the biggest board, so a wire on a spare never has to move (saves before v16 used 16, before v18 40). With Millbrook
    // (EA3a) the biggest board is exactly 64 (ports 0-63): one more panel anywhere means moving the spares again, with a save
    // migration like v18's. ContentDb.Validate refuses content whose panels would run into them.
    public const int SpareBase = 64;
    public static IEnumerable<int> SparePorts => Enumerable.Range(SpareBase, Spares);
    /// <summary>Every port on the board: one per subscriber terminal, then the spares.</summary>
    /// <summary>A number as the frame and the card write it: "9", or "S1" for a spare circuit.</summary>
    public static string NumberName(int port) => port >= SpareBase ? $"S{port - SpareBase + 1}" : $"{port + 1}";
    public static List<int> PortList(BoardState b) => Enumerable.Range(0, Size(b)).Concat(SparePorts).ToList();
    public static bool IsSpare(BoardState b, int port) => port >= SpareBase;
    public static bool Full(GameState s) => s.Switch.Positions.Count >= Size(s.Switch);
    public static BoardPosition? Pos(GameState s, string customerId) => s.Switch.Positions.FirstOrDefault(p => p.CustomerId == customerId);
    public static Customer? Who(GameState s, BoardPosition p) => s.Customers.FirstOrDefault(c => c.Id == p.CustomerId);
    public static bool IsLive(GameState s, BoardPosition p) => Who(s, p) is { Live: true, Installed: true };
    /// <summary>Terminals whose subscriber is waiting to be switched on.</summary>
    public static List<BoardPosition> Pending(GameState s) => s.Switch.Positions.Where(p => Who(s, p) is { Live: true, Installed: false }).ToList();
    /// <summary>Subscribers whose house is wired but who have no terminal because the board is full.</summary>
    public static List<Customer> Unseated(GameState s) => s.Customers.Where(c => c.Live && !c.Installed && c.SocketFitted && Pos(s, c.Id) is null).ToList();

    /// <summary>Give a subscriber a number (the first free one) and a card. Their pair comes from their lot (<see cref="PairOf"/>).</summary>
    public static bool Seat(GameState s, Customer cust)
    {
        var b = s.Switch;
        if (Pos(s, cust.Id) is not null) return true;
        if (Full(s)) return false;
        var taken = b.Positions.Select(p => p.AssignedPort).ToHashSet();
        int port = Enumerable.Range(0, Size(b)).First(i => !taken.Contains(i));
        bool twists = b.Positions.Count >= 2;   // the first two are plain
        b.Positions.Add(new BoardPosition { CustomerId = cust.Id, AssignedPort = port, TagRead = !(twists && OldLeadIn(s.Seed, cust.LotId ?? cust.Id)) });
        return true;
    }

    /// <summary>A customer's cable and pair on the frame (from their lot), or null.</summary>
    public static (CableDef Cable, int Pair)? PairOf(ContentDb c, Customer? cust) => cust is null ? null : c.PairOf(cust.LotId);
    /// <summary>Whose pair this is, among the customers with a number on the frame.</summary>
    public static BoardPosition? OnPair(GameState s, ContentDb c, string cableId, int pair) =>
        s.Switch.Positions.FirstOrDefault(p => PairOf(c, Who(s, p)) is { } at && at.Cable.Id == cableId && at.Pair == pair);
    /// <summary>The cables on the frame now: from the start, or once their project is built.</summary>
    public static IEnumerable<CableDef> Landed(GameState s, ContentDb c) => c.Cables.Where(k => k.Project is null || s.ProjectsDone.Contains(k.Project));

    /// <summary>The house still has NezTel's old lead-in, so nobody wrote down its pair (about one in three).</summary>
    public static bool OldLeadIn(ulong seed, string lotId) => new DetRng(DetRng.Derive(seed, $"oldline:{lotId}")).ChancePermille(300);

    /// <summary>A module's dead number, if it has one (most do): seeded per module, never No. 1 or 2.</summary>
    public static int? DeadNumber(ulong seed, int module)
    {
        var rng = new DetRng(DetRng.Derive(seed, $"module:{module}"));
        if (!rng.ChancePermille(600)) return null;
        int lo = module == 0 ? 2 : 0;
        return module * 8 + rng.Range(lo, 8);
    }

    /// <summary>A module goes on the frame: its dead number, if any, is dead from now on (until tested and mended).</summary>
    public static void FitModule(GameState s, int module)
    {
        if (DeadNumber(s.Seed, module) is int d && !s.Switch.FaultyPorts.Contains(d)) s.Switch.FaultyPorts.Add(d);
    }

    /// <summary>Mending a dead number takes this long at the frame.</summary>
    public const int MendMinutes = 30;

    /// <summary>Mend a dead number: it's good from now on.</summary>
    public static bool Mend(GameState s, int port)
    {
        if (!s.Switch.FaultyPorts.Remove(port)) return false;
        if (!s.Switch.TestedPorts.Contains(port)) s.Switch.TestedPorts.Add(port);
        return true;
    }

    public static void SeatWaiting(GameState s) { foreach (var c in Unseated(s)) Seat(s, c); }

    /// <summary>The tone probe found their pair on the strip: it's written on the card.</summary>
    public static bool FindPair(GameState s, string customerId)
    {
        if (Pos(s, customerId) is not { TagRead: false } p) return false;
        p.TagRead = true;
        return true;
    }

    /// <summary>How far (in pairs) the probe is from the singing pair of someone waiting whose pair isn't known, on this cable; null if nobody's.</summary>
    public static int? ProbeDistance(GameState s, ContentDb c, string cableId, int pair) =>
        Pending(s).Where(p => !p.TagRead).Select(p => PairOf(c, Who(s, p))).Where(x => x is { } at && at.Cable.Id == cableId)
            .Select(x => (int?)Math.Abs(x!.Value.Pair - pair)).Min();

    /// <summary>Hold the test set to a port. True if it is good.</summary>
    public static bool TestPort(GameState s, int port)
    {
        if (!s.Switch.TestedPorts.Contains(port)) s.Switch.TestedPorts.Add(port);
        return !s.Switch.FaultyPorts.Contains(port);
    }

    public static bool? KnownGood(GameState s, int port) => s.Switch.TestedPorts.Contains(port) ? !s.Switch.FaultyPorts.Contains(port) : null;
    public static BoardPosition? OnPort(GameState s, int port) => s.Switch.Positions.FirstOrDefault(p => p.Jumper == port);

    /// <summary>Run a jumper from a subscriber's terminal to a port. A port takes one wire: whoever was on it is pulled.</summary>
    /// <returns>The id of a live subscriber cut off by this, if any.</returns>
    public static string? Jumper(GameState s, string customerId, int port)
    {
        if (Pos(s, customerId) is not { } p || !PortList(s.Switch).Contains(port)) return null;
        string? cut = Unplug(s, p);
        if (OnPort(s, port) is { } other) cut = Unplug(s, other) ?? cut;
        p.Jumper = port;
        return cut;
    }

    /// <summary>Pull a subscriber's jumper out. If their line was live, it isn't now, and they know who did it.</summary>
    public static string? Pull(GameState s, string customerId) => Pos(s, customerId) is { } p ? Unplug(s, p) : null;

    private static string? Unplug(GameState s, BoardPosition p)
    {
        if (p.Jumper < 0) return null;
        p.Jumper = -1; p.HotWired = false; p.Loose = false;
        if (Who(s, p) is not { Live: true, Installed: true } cust) return null;
        cust.Installed = false;
        cust.Satisfaction = Math.Max(0, cust.Satisfaction - 15);
        s.Emit(EventKind.Defect, $"You pulled {cust.Name}'s jumper. They have no dial tone and know exactly who did it.", cust.Id);
        return cust.Id;
    }

    /// <summary>
    /// Chaos option: a hurried jumper, straight across the face to <paramref name="port"/> (their own number if not given; no rings,
    /// nothing tested). Half the time; if it comes up live it's a latent defect, a wire somebody's sleeve will catch.
    /// </summary>
    public static bool HotWire(GameState s, string customerId, int port = -1)
    {
        if (Pos(s, customerId) is not { } p || IsLive(s, p)) return false;
        if (port < 0) port = p.AssignedPort;
        Jumper(s, customerId, port);
        p.HotWired = true;
        return true;
    }

    /// <summary>Push a loose jumper home before it becomes somebody's fault.</summary>
    public static bool Reseat(GameState s, string customerId)
    {
        if (Pos(s, customerId) is not { Loose: true } p) return false;
        p.Loose = false;
        s.Defects.RemoveAll(d => d.CustomerId == customerId && d.Source == "technician");
        return true;
    }

    /// <summary>Throw the test switch: every waiting subscriber with a jumper is tried.</summary>
    public static List<(string CustomerId, ThrowResult Result)> Throw(GameState s, ContentDb c, DetRng rng)
    {
        var b = s.Switch;
        var results = new List<(string, ThrowResult)>();
        bool clean = true;
        foreach (var p in Pending(s).Where(p => p.Jumper >= 0))
        {
            var cust = Who(s, p)!;
            bool assignedBad = b.FaultyPorts.Contains(p.AssignedPort);
            ThrowResult r =
                p.Jumper == p.AssignedPort ? (assignedBad ? ThrowResult.Dead : ThrowResult.Live)
                : IsSpare(b, p.Jumper) ? (assignedBad ? ThrowResult.Live : ThrowResult.Dead)
                : b.Positions.Any(o => o != p && o.AssignedPort == p.Jumper) ? ThrowResult.Crossed
                : ThrowResult.Dead;
            results.Add((cust.Id, r));
            switch (r)
            {
                case ThrowResult.Live:
                    if (p.EverLive) cust.Installed = true; else Simulation.GoLive(s, c, cust);
                    p.EverLive = true;
                    if (p.HotWired)
                    {
                        clean = false;
                        s.Defects.Add(new LatentDefect { Id = s.NewId("defect"), SurfaceDay = s.Day + rng.Range(10, 45), Source = "frame", CustomerId = cust.Id, Text = "a jumper you hurried straight across the frame" });
                    }
                    break;
                case ThrowResult.Dead:
                    clean = false;
                    cust.Satisfaction = Math.Max(0, cust.Satisfaction - 5);
                    break;
                case ThrowResult.Crossed:
                    clean = false;
                    cust.Satisfaction = Math.Max(0, cust.Satisfaction - 30);
                    s.Emit(EventKind.Defect, $"Crossed lines: {cust.Name} can hear a stranger's calls. Privacy incident logged.", cust.Id);
                    break;
            }
        }
        if (clean && results.Count >= 3) s.Emit(EventKind.Milestone, "Every line live, first time. The switchboard is a thing of beauty.");
        return results;
    }

    // ---- lines that never reach this board (EA3b) ------------------------------------------------------
    /// <summary>
    /// Sites across the sea whose lines come home on the ocean cable. Their pairs are jumpered in the cable's hut on the beach
    /// as the install is signed off, so they go live there and take no port on your switchboard (which is full by then anyway).
    /// </summary>
    public static readonly IReadOnlySet<string> OverTheWater = new HashSet<string> { "farland" };

    /// <summary>Is this subscriber's line wired at the cable's beach end instead of on your switchboard?</summary>
    public static bool OffBoard(ContentDb c, Customer cust) =>
        cust.LotId is { } id && c.Lots.TryGetValue(id, out var lot) && OverTheWater.Contains(lot.Site);

    /// <summary>Somebody else wires a subscriber in (staff, or a decree): terminal, right port, switched on. A sloppy job leaves a loose jumper you can see.</summary>
    public static bool AutoWire(GameState s, ContentDb c, Customer cust, bool sloppy)
    {
        if (OffBoard(c, cust)) { if (!cust.Installed) Simulation.GoLive(s, c, cust); return true; }   // live at the cable's end
        if (!Seat(s, cust)) return false;
        var b = s.Switch; var p = Pos(s, cust.Id)!;
        int port = p.AssignedPort;
        if (b.FaultyPorts.Contains(port))
        {
            int spare = SparePorts.FirstOrDefault(i => OnPort(s, i) is null, -1);
            if (spare >= 0) port = spare; else b.FaultyPorts.Remove(port);   // no spare left: they mend the port instead
        }
        if (OnPort(s, port) is { } other && other != p) Unplug(s, other);
        p.Jumper = port; p.TagRead = true; p.HotWired = false; p.Loose = sloppy;
        if (!cust.Installed) { if (p.EverLive) cust.Installed = true; else Simulation.GoLive(s, c, cust); }
        p.EverLive = true;
        return true;
    }

    public static bool CanAddPanel(GameState s) => s.Switch.Stage < MaxStage(s.Switch) && s.Cash >= PanelPrice;

    /// <summary>Fit another module of eight numbers: room for more subscribers.</summary>
    public static bool AddPanel(GameState s)
    {
        if (!CanAddPanel(s)) return false;
        s.Cash -= PanelPrice; s.Switch.Stage++;
        FitModule(s, s.Switch.Stage);
        SeatWaiting(s);
        s.Emit(EventKind.Money, $"Another module on the frame: ${PanelPrice}. Numbers up to {Size(s.Switch)}.");
        return true;
    }

    /// <summary>Daily: people who have left give their terminal back; anyone waiting for one gets it.</summary>
    public static void Tidy(GameState s)
    {
        s.Switch.Positions.RemoveAll(p => Who(s, p) is not { Live: true });
        SeatWaiting(s);
    }

    /// <summary>For saves from before the switchboard was an object: everyone already connected is wired as they should be.</summary>
    public static void Rebuild(GameState s, ContentDb? c)
    {
        foreach (var cust in s.Customers.Where(x => x.Live && x.LotId is not null && x.SocketFitted).OrderBy(x => x.JoinedDay))
        {
            if (Full(s) && s.Switch.Stage < MaxStage(s.Switch)) s.Switch.Stage++;
            if (!Seat(s, cust) || !cust.Installed) continue;
            var p = Pos(s, cust.Id)!;
            s.Switch.FaultyPorts.Remove(p.AssignedPort);
            p.Jumper = p.AssignedPort; p.TagRead = true; p.EverLive = true;
        }
    }
}
