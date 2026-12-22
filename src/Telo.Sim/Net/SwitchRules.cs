using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Town;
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
///  • the frame holds only so many numbers until another module is fitted (bought at Sol's, carried in, fitted: SB2)
///  • a cable a project brings is landed by hand (SB2): strip mounted, tail dressed in, pairs punched down, then tested (or
///    not: a wet pair nobody tested comes up dead at a customer's TEST). A wet pair: a spare pair, or punch it anyway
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
    public static bool Seat(GameState s, Customer cust, ContentDb? c = null)
    {
        var b = s.Switch;
        if (Pos(s, cust.Id) is not null) return true;
        if (c is not null && !CapacityRules.CanConnect(s, c, cust)) return false;
        if (Full(s)) return false;
        if (c is not null) CapacityRules.RecordAssignment(s, c, cust);
        var taken = b.Positions.Select(p => p.AssignedPort).ToHashSet();
        int port = Enumerable.Range(0, Size(b)).First(i => !taken.Contains(i));
        bool twists = b.Positions.Count >= 2;   // the first two are plain
        b.Positions.Add(new BoardPosition { CustomerId = cust.Id, AssignedPort = port, TagRead = !(twists && OldLeadIn(s.Seed, cust.LotId ?? cust.Id)) });
        return true;
    }

    /// <summary>A customer's cable and pair on the frame: their lot's (cables.json), or the spare pair they were moved to off a wet one.</summary>
    public static (CableDef Cable, int Pair)? PairOf(GameState s, ContentDb c, Customer? cust)
    {
        if (cust is null || c.PairOf(cust.LotId) is not { } home) return null;
        return s.Switch.PairMoves.TryGetValue(cust.Id, out int moved) ? (home.Cable, moved) : home;
    }
    /// <summary>Whose pair this is, among the customers with a number on the frame.</summary>
    public static BoardPosition? OnPair(GameState s, ContentDb c, string cableId, int pair) =>
        s.Switch.Positions.FirstOrDefault(p => PairOf(s, c, Who(s, p)) is { } at && at.Cable.Id == cableId && at.Pair == pair);
    /// <summary>A hurried jumper whose street end went on this pair, though it isn't its customer's (SB2).</summary>
    public static BoardPosition? StrayOn(GameState s, ContentDb c, string cableId, int pair) =>
        s.Switch.Positions.FirstOrDefault(p => p.Jumper >= 0 && p.JumperPair == pair && PairOf(s, c, Who(s, p)) is { } at && at.Cable.Id == cableId && at.Pair != pair);
    /// <summary>The pair a customer's jumper is actually punched on (their own, unless a hurried one went astray).</summary>
    public static int StreetEnd(GameState s, ContentDb c, BoardPosition p) =>
        p.JumperPair >= 0 ? p.JumperPair : PairOf(s, c, Who(s, p))?.Pair ?? -1;

    // ---- cables: arriving, landing, testing (SB2) -----------------------------------------------------
    /// <summary>The cable's tail is at the frame: from the start, or once its project is built.</summary>
    public static bool Arrived(GameState s, CableDef k) => k.Project is null || s.ProjectsDone.Contains(k.Project);
    /// <summary>How far a cable is landed, or null before it arrives. Main Street was landed and tested before the game began.</summary>
    public static LandStage? Stage(GameState s, CableDef k) =>
        !Arrived(s, k) ? null : k.Project is null ? LandStage.Tested : s.Switch.Landing.GetValueOrDefault(k.Id, LandStage.Coiled);
    public static bool IsLanded(GameState s, CableDef k) => Stage(s, k) >= LandStage.Punched;
    /// <summary>The cables on the frame now, their pairs punched down and ready for jumpers.</summary>
    public static IEnumerable<CableDef> Landed(GameState s, ContentDb c) => c.Cables.Where(k => IsLanded(s, k));
    /// <summary>Cables whose tail is at the frame and not yet landed.</summary>
    public static IEnumerable<CableDef> ToLand(GameState s, ContentDb c) => c.Cables.Where(k => Stage(s, k) is < LandStage.Punched);
    /// <summary>Is this customer's cable landed (so a jumper can go on their pair)?</summary>
    public static bool CableLanded(GameState s, ContentDb c, Customer? cust) => PairOf(s, c, cust) is not { } at || IsLanded(s, at.Cable);

    /// <summary>Minutes for the next landing step: mounting the strips, dressing the tail in, punching every pair down, testing them.</summary>
    public static int LandMinutes(CableDef k, LandStage now) => now switch
    {
        LandStage.Coiled => 10 * k.Strips,
        LandStage.Mounted => 10,
        LandStage.Dressed => k.Pairs * 2,
        _ => TestPairsMinutes,
    };
    public const int TestPairsMinutes = 15;

    /// <summary>The next step of landing a cable: mount its strips, dress its tail in, punch its pairs down. Punched, it's landed.</summary>
    public static bool LandStep(GameState s, ContentDb c, string cableId)
    {
        if (c.Cable(cableId) is not { } k || Stage(s, k) is not { } now || now >= LandStage.Punched) return false;
        s.Switch.Landing[k.Id] = now + 1;
        if (now + 1 == LandStage.Punched)
        {
            SeatWaiting(s);
            s.Emit(EventKind.Milestone, $"The {k.Name} cable is landed on the frame: {k.Pairs} pairs punched down and ready for jumpers. Nobody has tested them.");
        }
        return true;
    }

    /// <summary>The insulation tester along a landed cable's strips: its wet pairs get red tags.</summary>
    public static bool TestPairs(GameState s, ContentDb c, string cableId)
    {
        if (c.Cable(cableId) is not { } k || Stage(s, k) != LandStage.Punched) return false;
        s.Switch.Landing[k.Id] = LandStage.Tested;
        foreach (int pair in WetPairs(s.Seed, k)) MarkWet(s, k, pair);
        return true;
    }

    /// <summary>By decree (god keys, staff tickets finished by hand, old saves): the cable is landed and tested.</summary>
    public static void LandNow(GameState s, ContentDb c, CableDef k)
    {
        if (k.Project is null || Stage(s, k) is not { } now || now == LandStage.Tested) return;
        s.Switch.Landing[k.Id] = LandStage.Tested;
        foreach (int pair in WetPairs(s.Seed, k)) MarkWet(s, k, pair);
    }

    /// <summary>v25: a save from before cables were landed by hand has every built one landed and tested.</summary>
    public static void LandAlreadyBuilt(GameState s, ContentDb c)
    {
        foreach (var k in c.Cables.Where(k => k.Project is not null && Arrived(s, k))) LandNow(s, c, k);
    }

    /// <summary>A cable's wet pairs (water in the old joints): one to three, seeded per cable. Main Street's are dry.</summary>
    public static List<int> WetPairs(ulong seed, CableDef k)
    {
        var wet = new List<int>();
        if (k.Project is null) return wet;
        var rng = new DetRng(DetRng.Derive(seed, $"wet:{k.Id}"));
        int n = rng.Range(1, 4);
        while (wet.Count < n) { int pair = rng.Range(1, k.Pairs + 1); if (!wet.Contains(pair)) wet.Add(pair); }
        return wet;
    }
    public static bool IsWet(GameState s, CableDef k, int pair) => WetPairs(s.Seed, k).Contains(pair);
    public static string PairKey(CableDef k, int pair) => $"{k.Code}:{pair}";
    public static bool KnownWet(GameState s, CableDef k, int pair) => s.Switch.WetKnown.Contains(PairKey(k, pair));
    private static void MarkWet(GameState s, CableDef k, int pair) { if (!KnownWet(s, k, pair)) s.Switch.WetKnown.Add(PairKey(k, pair)); }

    /// <summary>A cable's first spare pair: past every home's own pair, not moved onto already, not known to be wet.</summary>
    public static int SparePair(GameState s, ContentDb c, CableDef k)
    {
        var used = s.Switch.PairMoves.Where(m => c.PairOf(s.Customers.FirstOrDefault(x => x.Id == m.Key)?.LotId)?.Cable.Id == k.Id).Select(m => m.Value).ToHashSet();
        for (int pair = k.Lots.Count + 1; pair <= k.Pairs; pair++)
            if (!used.Contains(pair) && !KnownWet(s, k, pair)) return pair;
        return -1;
    }

    /// <summary>Moving a customer off a wet pair takes this long: the card rewritten, the spare walked out to their pole terminal.</summary>
    public const int PairChangeMinutes = 30;

    /// <summary>Move a waiting customer off their red-tagged pair onto a spare one on the same cable. Their jumper, if any, comes off.</summary>
    public static bool PairChange(GameState s, ContentDb c, string customerId)
    {
        if (Pos(s, customerId) is not { } p || IsLive(s, p) || PairOf(s, c, Who(s, p)) is not { } at || !KnownWet(s, at.Cable, at.Pair)) return false;
        int spare = SparePair(s, c, at.Cable);
        if (spare < 0) return false;
        Unplug(s, p);
        s.Switch.PairMoves[customerId] = spare;
        p.TagRead = true;
        return true;
    }

    // ---- modules (SB2): bought at Sol's, carried in, fitted ------------------------------------------
    public const Tools ModuleNeeds = Tools.ModuleBox;
    public const int ModuleFitMinutes = 20;
    /// <summary>Another module can be bought: there's room on the frame for it, counting the ones in boxes.</summary>
    public static bool CanBuyModule(GameState s) => s.Switch.Stage + s.Switch.ModuleBoxes < MaxStage(s.Switch);
    public static bool BuyModule(GameState s)
    {
        if (!CanBuyModule(s) || s.Cash < PanelPrice) return false;
        s.Cash -= PanelPrice; s.Switch.ModuleBoxes++;
        s.Emit(EventKind.Money, $"Bought a module of eight numbers for ${PanelPrice}. It's on the van: carry it in and fit it on the frame.");
        return true;
    }
    /// <summary>Fit a bought module in the next chalk outline: eight more numbers (its dead one, if any, among them).</summary>
    public static bool FitModuleBox(GameState s, Tools onSite)
    {
        if (s.Switch.ModuleBoxes <= 0 || (onSite & ModuleNeeds) != ModuleNeeds || s.Switch.Stage >= MaxStage(s.Switch)) return false;
        s.Switch.ModuleBoxes--; s.Switch.Stage++;
        FitModule(s, s.Switch.Stage);
        SeatWaiting(s);
        return true;
    }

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

    public static void SeatWaiting(GameState s, ContentDb? c = null) { foreach (var cu in Unseated(s)) Seat(s, cu, c); }

    /// <summary>The tone probe found their pair on the strip: it's written on the card.</summary>
    public static bool FindPair(GameState s, string customerId)
    {
        if (Pos(s, customerId) is not { TagRead: false } p) return false;
        p.TagRead = true;
        return true;
    }

    /// <summary>How far (in pairs) the probe is from the singing pair of someone waiting whose pair isn't known, on this cable; null if nobody's.</summary>
    public static int? ProbeDistance(GameState s, ContentDb c, string cableId, int pair) =>
        Pending(s).Where(p => !p.TagRead).Select(p => PairOf(s, c, Who(s, p))).Where(x => x is { } at && at.Cable.Id == cableId)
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
        p.Jumper = port; p.JumperPair = -1;
        return cut;
    }

    /// <summary>Pull a subscriber's jumper out. If their line was live, it isn't now, and they know who did it.</summary>
    public static string? Pull(GameState s, string customerId) => Pos(s, customerId) is { } p ? Unplug(s, p) : null;

    private static string? Unplug(GameState s, BoardPosition p)
    {
        if (p.Jumper < 0) return null;
        p.Jumper = -1; p.JumperPair = -1; p.HotWired = false; p.Loose = false;
        if (Who(s, p) is not { Live: true, Installed: true } cust) return null;
        cust.Installed = false;
        cust.Satisfaction = Math.Max(0, cust.Satisfaction - 15);
        s.Emit(EventKind.Defect, $"You pulled {Town.PeopleRules.Whose(null, cust)} jumper. They have no dial tone and know exactly who did it.", cust.Id);
        return cust.Id;
    }

    /// <summary>
    /// Chaos option: a hurried jumper, straight across the face to <paramref name="port"/> (their own number if not given; no rings,
    /// nothing tested). Half the time; one in five lands on the pair beside theirs (SB2: the throw says crossed, or dead); if it
    /// comes up live it's a latent defect, a wire somebody's sleeve will catch.
    /// </summary>
    public static bool HotWire(GameState s, string customerId, int port = -1, ContentDb? c = null)
    {
        if (Pos(s, customerId) is not { } p || IsLive(s, p)) return false;
        if (port < 0) port = p.AssignedPort;
        Jumper(s, customerId, port);
        p.HotWired = true;
        if (c is not null && PairOf(s, c, Who(s, p)) is { } at)
        {
            var rng = new DetRng(DetRng.Derive(s.Seed, $"hurry:{customerId}:{s.Day}:{s.Minute}"));
            if (rng.ChancePermille(HurryMissPermille))
            {
                int beside = at.Pair + (rng.Range(0, 2) == 0 ? -1 : 1);
                if (beside < 1 || beside > at.Cable.Pairs) beside = at.Pair - (beside - at.Pair);
                p.JumperPair = beside;
            }
        }
        return true;
    }
    /// <summary>How often a hurried jumper lands on the pair beside its own (SB2).</summary>
    public const int HurryMissPermille = 200;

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
            var at = PairOf(s, c, cust);
            ThrowResult r =
                // the street end first: a hurried jumper on the pair beside theirs is on somebody else's line, or on nobody's
                p.JumperPair >= 0 && at is { } a0 && p.JumperPair != a0.Pair ? (OnPair(s, c, a0.Cable.Id, p.JumperPair) is not null ? ThrowResult.Crossed : ThrowResult.Dead)
                : p.Jumper == p.AssignedPort ? (assignedBad ? ThrowResult.Dead : ThrowResult.Live)
                : IsSpare(b, p.Jumper) ? (assignedBad ? ThrowResult.Live : ThrowResult.Dead)
                : b.Positions.Any(o => o != p && o.AssignedPort == p.Jumper) ? ThrowResult.Crossed
                : ThrowResult.Dead;
            // a wet pair: nobody tested it, so it's dead at TEST and gets its red tag now; known, and punched anyway, it works today
            bool wetAnyway = false;
            if (r == ThrowResult.Live && at is { } aw && IsWet(s, aw.Cable, aw.Pair))
            {
                if (KnownWet(s, aw.Cable, aw.Pair)) wetAnyway = true;
                else
                {
                    r = ThrowResult.Dead;
                    MarkWet(s, aw.Cable, aw.Pair);
                    s.Emit(EventKind.Defect, $"{Town.PeopleRules.Cap(Town.PeopleRules.Whose(c, cust))} line is dead at TEST: {aw.Cable.Code} {aw.Pair} is wet. Move them to a spare pair, or punch it anyway.", cust.Id);
                }
            }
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
                    if (wetAnyway)
                    {
                        clean = false;
                        s.Defects.Add(new LatentDefect { Id = s.NewId("defect"), SurfaceDay = s.Day + rng.Range(5, 30), Source = "wet-pair", CustomerId = cust.Id, Text = "a wet pair you punched anyway: it crackles when it rains" });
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

    /// <summary>The most lines the frame can ever hold, once every project's panels are fitted.</summary>
    public static int MaxCapacity(ContentDb c) => 8 * (BaseStage + 1 + c.Projects.Sum(p => p.Reward.Panels));

    /// <summary>True once every port the frame can ever hold is already spoken for by a live mainland customer.</summary>
    public static bool AtHardCap(GameState s, ContentDb c) =>
        s.Customers.Count(x => x.Live && !OffBoard(c, x)) >= MaxCapacity(c);

    /// <summary>Is this subscriber's line wired at the cable's beach end instead of on your switchboard?</summary>
    public static bool OffBoard(ContentDb c, Customer cust) =>
        cust.LotId is { } id && c.Lots.TryGetValue(id, out var lot) && OverTheWater.Contains(lot.Site);

    /// <summary>
    /// Somebody else wires a subscriber in (staff, or a decree): terminal, right port, switched on. A sloppy job leaves a loose
    /// jumper you can see. Staff can't jumper a pair on a cable nobody has landed (SB5 lets them land it); a decree lands it.
    /// A wet pair: staff find it and move the customer to a spare pair if there is one.
    /// </summary>
    public static bool AutoWire(GameState s, ContentDb c, Customer cust, bool sloppy, bool decree = false)
    {
        if (OffBoard(c, cust)) { if (!cust.Installed) Simulation.GoLive(s, c, cust); return true; }   // live at the cable's end
        if (PairOf(s, c, cust) is { } home && !IsLanded(s, home.Cable)) { if (!decree) return false; LandNow(s, c, home.Cable); }
        if (!decree && !CapacityRules.CanConnect(s, c, cust)) return false;
        if (!Seat(s, cust, decree ? null : c)) return false;
        var b = s.Switch; var p = Pos(s, cust.Id)!;
        if (PairOf(s, c, cust) is { } at && IsWet(s, at.Cable, at.Pair))
        {
            MarkWet(s, at.Cable, at.Pair);
            int spare = SparePair(s, c, at.Cable);
            if (spare >= 0) { Unplug(s, p); b.PairMoves[cust.Id] = spare; }
        }
        int port = p.AssignedPort;
        if (b.FaultyPorts.Contains(port))
        {
            int spare = SparePorts.FirstOrDefault(i => OnPort(s, i) is null, -1);
            if (spare >= 0) port = spare; else b.FaultyPorts.Remove(port);   // no spare left: they mend the port instead
        }
        if (OnPort(s, port) is { } other && other != p) Unplug(s, other);
        p.Jumper = port; p.JumperPair = -1; p.TagRead = true; p.HotWired = false; p.Loose = sloppy;
        if (!cust.Installed) { if (p.EverLive) cust.Installed = true; else Simulation.GoLive(s, c, cust); }
        p.EverLive = true;
        return true;
    }

    public static bool CanAddPanel(GameState s) => s.Switch.Stage < MaxStage(s.Switch) && s.Cash >= PanelPrice;

    /// <summary>By decree (god keys, staff): buy and fit another module of eight numbers at once. The player buys one at Sol's (<see cref="BuyModule"/>).</summary>
    public static bool AddPanel(GameState s)
    {
        if (!CanAddPanel(s)) return false;
        s.Cash -= PanelPrice; s.Switch.Stage++;
        FitModule(s, s.Switch.Stage);
        SeatWaiting(s);
        s.Emit(EventKind.Money, $"Another module on the frame: ${PanelPrice}. Numbers up to {Size(s.Switch)}.");
        return true;
    }

    public const long ScrapCopperValue = 3;
    public const int MaxDeadJumpers = 12;

    /// <summary>SB5: Pull a dead jumper left by a churned customer to tidy the frame (+$3 scrap copper).</summary>
    public static bool RecoverDeadJumper(GameState s, string deadId)
    {
        s.Switch.DeadJumpers ??= new();
        int idx = s.Switch.DeadJumpers.FindIndex(d => d.Id == deadId);
        if (idx < 0) return false;
        s.Switch.DeadJumpers.RemoveAt(idx);
        s.Cash += ScrapCopperValue;
        return true;
    }

    /// <summary>SB5: Clear a mouse nest from the jumper trough before it causes a crackling fault.</summary>
    public static bool ClearMouseNest(GameState s)
    {
        if (!s.Switch.MouseNest) return false;
        s.Switch.MouseNest = false;
        s.Defects.RemoveAll(d => d.Source == "mouse-nest");
        return true;
    }

    /// <summary>SB5: Replace a blown indicator lamp on a live port.</summary>
    public static bool ReplaceLamp(GameState s, int port)
    {
        if (s.Switch.BlownLampPort != port) return false;
        s.Switch.BlownLampPort = -1;
        return true;
    }

    /// <summary>
    /// SB5: Daily frame maintenance check — emits one-time cable capacity exhaustion alerts (85% / 100%)
    /// and periodically triggers a seeded frame twist (mouse nest or blown lamp) from Act 1 onward.
    /// </summary>
    public static void FrameDailyTick(GameState s, ContentDb c, DetRng rng)
    {
        s.Switch.ExhaustionAlerts ??= new();
        s.Switch.DeadJumpers ??= new();

        // 1. Cable capacity exhaustion alerts (routed straight to IW4 Thermal Fax)
        foreach (var k in c.Cables)
        {
            if (!IsLanded(s, k)) continue;
            int used = CapacityRules.UsedPairs(s, c, k);
            int cap = CapacityRules.PairCapacity(s, k);
            if (cap <= 0) continue;
            int pct = used * 100 / cap;

            string key85 = $"{k.Id}:85", key100 = $"{k.Id}:100";
            if (pct < 80)
            {
                s.Switch.ExhaustionAlerts.Remove(key85);
                s.Switch.ExhaustionAlerts.Remove(key100);
            }
            else if (pct >= 100 && !s.Switch.ExhaustionAlerts.Contains(key100))
            {
                s.Switch.ExhaustionAlerts.Add(key100);
                s.Emit(EventKind.Defect, $"{k.Name} pillar is FULL ({used}/{cap} pairs)! Fit a pair gain unit or augment the cable.", k.Id);
            }
            else if (pct >= 85 && !s.Switch.ExhaustionAlerts.Contains(key85))
            {
                s.Switch.ExhaustionAlerts.Add(key85);
                s.Emit(EventKind.Defect, $"{k.Name} cable is nearing capacity ({used}/{cap} pairs, {pct}% full). Plan relief soon.", k.Id);
            }
        }

        // 2. Seeded frame twists (Act 1+, never during God Mode / Sandbox; own derived dice so main sim RNG stays untouched)
        if (s.ActIndex < 1 || Town.DifficultyRules.IsGod(s)) return;
        if (s.Day <= 0 || s.Day % 21 != 0) return;
        var twistRng = new DetRng(DetRng.Derive(s.Seed, $"sb5-twist:{s.Day}"));

        var livePositions = s.Switch.Positions.Where(p => p.Jumper >= 0 && IsLive(s, p)).ToList();
        if (!s.Switch.MouseNest && twistRng.ChancePermille(450))
        {
            s.Switch.MouseNest = true;
            s.Emit(EventKind.Defect, "Something rustled in the frame's jumper trough: a mouse nest of paper scraps. Clear it before it chews a pair.");
            if (livePositions.Count > 0)
            {
                var victim = livePositions[twistRng.Range(0, livePositions.Count)];
                s.Defects.Add(new LatentDefect
                {
                    Id = s.NewId("defect"),
                    SurfaceDay = s.Day + twistRng.Range(7, 20),
                    Source = "mouse-nest",
                    CustomerId = victim.CustomerId,
                    Text = "chewed insulation from the mouse nest in the frame trough",
                });
            }
        }
        else if (s.Switch.BlownLampPort < 0 && livePositions.Count > 0 && twistRng.ChancePermille(500))
        {
            var victim = livePositions[twistRng.Range(0, livePositions.Count)];
            s.Switch.BlownLampPort = victim.Jumper;
            s.Emit(EventKind.Defect, $"The indicator lamp on No. {NumberName(victim.Jumper)} has blown dark. Swap the bulb on the frame.");
        }
    }

    /// <summary>SB5: Compact 40-column green-text terminal readout of the frame's live state, twists &amp; dead jumpers.</summary>
    public static List<string> FrameTerminalLines(GameState s, ContentDb c)
    {
        s.Switch.DeadJumpers ??= new();
        int live = s.Switch.Positions.Count(p => IsLive(s, p));
        int cap = Size(s.Switch);
        string eraHdr = s.ActIndex >= 3 ? "DIGITAL SWITCH PANEL" : "TERMINAL FRAME CARDS";
        var lines = new List<string>
        {
            $"{eraHdr}: {live}/{cap} PORTS",
            $"DEAD JUMPERS: {s.Switch.DeadJumpers.Count}  FAULTY: {s.Switch.FaultyPorts.Count}",
        };
        if (s.Switch.MouseNest) lines.Add("!! TWIST: MOUSE NEST IN TROUGH");
        if (s.Switch.BlownLampPort >= 0) lines.Add($"!! TWIST: LAMP BLOWN ON NO. {NumberName(s.Switch.BlownLampPort)}");
        foreach (var d in s.Switch.DeadJumpers.Take(3))
        {
            string nm = d.CustomerName.Length > 14 ? d.CustomerName[..14] : d.CustomerName;
            lines.Add($"DEAD #{NumberName(d.Port)} {d.CableCode} {d.Pair} ({nm})");
        }
        var pending = ToLand(s, c).ToList();
        if (pending.Count > 0) lines.Add($"UNLANDED: {pending.Count} CABLE(S) WAITING");
        var unseated = Unseated(s);
        if (unseated.Count > 0) lines.Add($"UNSEATED: {unseated.Count} HOME(S) WAITING");
        if (s.Switch.DeadJumpers.Count == 0 && !s.Switch.MouseNest && s.Switch.BlownLampPort < 0 && pending.Count == 0)
            lines.Add("FRAME STATUS: TIDY & ALL LAMPS OK");
        return lines;
    }

    /// <summary>Daily: people who have left give their terminal back (leaving a recoverable dead jumper on the frame, SB5); anyone waiting gets it.</summary>
    public static void Tidy(GameState s, ContentDb? c = null)
    {
        s.Switch.DeadJumpers ??= new();
        var live = s.Customers.Where(x => x.Live).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var gone in s.Switch.Positions.Where(p => !live.Contains(p.CustomerId) && p.Jumper >= 0).ToList())
        {
            if (s.Switch.DeadJumpers.Count >= MaxDeadJumpers) continue;
            var cust = s.Customers.FirstOrDefault(x => x.Id == gone.CustomerId);
            var pairInfo = c is not null ? PairOf(s, c, cust) : null;
            s.Switch.DeadJumpers.Add(new DeadJumper
            {
                Id = s.NewId("dead"),
                Port = gone.Jumper,
                CableCode = pairInfo?.Cable.Code ?? "MS",
                Pair = pairInfo?.Pair ?? 0,
                CustomerName = cust?.Name ?? "Former sub",
                RemovedDay = s.Day,
            });
        }
        s.Switch.Positions.RemoveAll(p => !live.Contains(p.CustomerId));
        foreach (var id in s.Switch.PairMoves.Keys.Where(id => !live.Contains(id)).ToList()) s.Switch.PairMoves.Remove(id);
        s.PairGainCustomers.RemoveWhere(id => !live.Contains(id));
        foreach (var line in s.Evening.Cords.Where(kv => !live.Contains(kv.Value)).Select(kv => kv.Key).ToList()) s.Evening.Cords.Remove(line);
        SeatWaiting(s, c);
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
