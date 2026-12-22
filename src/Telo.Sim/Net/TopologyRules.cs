using Telo.Sim.Build;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public enum LinkKind { Copper, Microwave, Fibre, Ocean }
public enum StringStage { Planned, Built, Lit }
public enum PinKind { Core, Exchange, Cabinet, Hosting, Landing }

public sealed class TopoPin
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public PinKind Kind { get; set; }
    /// <summary>Board-space coordinates matching dc.pinboard.glb site-* empties.</summary>
    public float X { get; set; }
    public float Y { get; set; }
    public bool Built { get; set; } = true;
}

public sealed class TopoString
{
    public required string Id { get; set; }
    public required string FromPin { get; set; }
    public required string ToPin { get; set; }
    public LinkKind Kind { get; set; }
    public StringStage Stage { get; set; } = StringStage.Planned;
    public int Capacity { get; set; } = 120;
    public bool Cut { get; set; }
    public string CutReason { get; set; } = "";
    /// <summary>True when proposed by Moss Achebe (DC7): awaits player approval or scrap.</summary>
    public bool ProposedByMoss { get; set; }
    /// <summary>True if shares a duct with another string (Moss's "cheap route" risk in DC7).</summary>
    public string? SharedDuctId { get; set; }
}

public sealed class WorkOrder
{
    public required string Id { get; set; }
    public required string StringId { get; set; }
    public required string Title { get; set; }
    public long Cost { get; set; }
    public int Days { get; set; }
    public bool Done { get; set; }
    public bool Urgent { get; set; }
}

public sealed class TopologyState
{
    public List<TopoPin> Pins { get; set; } = new();
    public List<TopoString> Strings { get; set; } = new();
    public List<WorkOrder> WorkOrders { get; set; } = new();
    public bool BigSwitchThrown { get; set; }
}

/// <summary>
/// Pure simulation rules for Halden's Planning Room Pin Board (DC4, DATA_CENTRE_DESIGN.md §3).
/// Pins represent built network sites; strings represent physical links (copper/microwave/fibre/ocean)
/// moving Planned -> Built -> Lit. Dual-homing is exact 2-edge-connectivity to the brass Core pin:
/// cutting any single string darkens a single-homed site while leaving every dual-homed site up.
/// Planning a string prints a work order on the clip rail; building it turns it from pencil grey to colour;
/// patching at the racks lights its fairy-light bulbs.
/// </summary>
public static class TopologyRules
{
    public const string CorePinId = "core";

    public static int CapacityOf(LinkKind kind) => kind switch
    {
        LinkKind.Copper => 60,
        LinkKind.Microwave => 140,
        LinkKind.Fibre => 400,
        LinkKind.Ocean => 600,
        _ => 100,
    };

    public static long CostOf(LinkKind kind, double boardDist) => kind switch
    {
        LinkKind.Copper => (long)Math.Round(350 + boardDist * 400),
        LinkKind.Microwave => (long)Math.Round(600 + boardDist * 250),
        LinkKind.Fibre => (long)Math.Round(850 + boardDist * 900),
        LinkKind.Ocean => (long)Math.Round(1800 + boardDist * 1400),
        _ => 500,
    };

    public static int DaysOf(LinkKind kind) => kind switch
    {
        LinkKind.Copper => 2,
        LinkKind.Microwave => 2,
        LinkKind.Fibre => 4,
        LinkKind.Ocean => 6,
        _ => 3,
    };

    /// <summary>Ensure the cork board holds the planet's network pins and baseline Act 0–4 links.</summary>
    public static TopologyState EnsureBoard(GameState s)
    {
        var t = s.Topology;
        if (t.Pins.Count == 0)
        {
            t.Pins.AddRange(new[]
            {
                new TopoPin { Id = "core",      Name = "Halden Core",   Kind = PinKind.Core,     X =  0.00f, Y =  0.00f, Built = true },
                new TopoPin { Id = "valley",    Name = "1 Main Street", Kind = PinKind.Exchange, X = -0.55f, Y =  0.30f, Built = true },
                new TopoPin { Id = "eastgate",  Name = "Eastgate Cab",  Kind = PinKind.Cabinet,  X = -0.25f, Y =  0.45f, Built = true },
                new TopoPin { Id = "cold",      Name = "Cold Store",    Kind = PinKind.Hosting,  X = -0.75f, Y =  0.05f, Built = true },
                new TopoPin { Id = "millbrook", Name = "Millbrook Hut", Kind = PinKind.Exchange, X =  0.40f, Y =  0.40f, Built = true },
                new TopoPin { Id = "kestrel",   Name = "Kestrel Point", Kind = PinKind.Landing,  X =  0.15f, Y = -0.20f, Built = true },
                new TopoPin { Id = "farland",   Name = "Farland Exch",  Kind = PinKind.Exchange, X =  0.75f, Y = -0.42f, Built = true },
            });
        }
        if (t.Strings.Count == 0)
        {
            // Baseline star/tree topology built in Acts 0-4 (single-homed sites blink until you plan & build rings!)
            t.Strings.AddRange(new[]
            {
                new TopoString { Id = "link-valley-core",    FromPin = "valley",    ToPin = "core",     Kind = LinkKind.Fibre,     Stage = StringStage.Lit,   Capacity = CapacityOf(LinkKind.Fibre) },
                new TopoString { Id = "link-eastgate-core",  FromPin = "eastgate",  ToPin = "core",     Kind = LinkKind.Fibre,     Stage = StringStage.Lit,   Capacity = CapacityOf(LinkKind.Fibre) },
                new TopoString { Id = "link-eastgate-valley",FromPin = "eastgate",  ToPin = "valley",   Kind = LinkKind.Copper,    Stage = StringStage.Lit,   Capacity = CapacityOf(LinkKind.Copper) },
                new TopoString { Id = "link-cold-valley",    FromPin = "cold",      ToPin = "valley",   Kind = LinkKind.Copper,    Stage = StringStage.Lit,   Capacity = CapacityOf(LinkKind.Copper) },
                new TopoString { Id = "link-millbrook-core", FromPin = "millbrook", ToPin = "core",     Kind = LinkKind.Microwave, Stage = StringStage.Lit,   Capacity = CapacityOf(LinkKind.Microwave) },
                new TopoString { Id = "link-kestrel-core",   FromPin = "kestrel",   ToPin = "core",     Kind = LinkKind.Fibre,     Stage = StringStage.Lit,   Capacity = CapacityOf(LinkKind.Fibre) },
                new TopoString { Id = "link-farland-kestrel",FromPin = "farland",   ToPin = "kestrel",  Kind = LinkKind.Ocean,     Stage = StringStage.Lit,   Capacity = CapacityOf(LinkKind.Ocean) },
            });
        }
        return t;
    }

    public static TopoPin? Pin(GameState s, string pinId) => EnsureBoard(s).Pins.FirstOrDefault(p => p.Id == pinId);

    /// <summary>Plan a new string between two pins: adds a pencil-grey Planned string and prints a work order on the clip rail.</summary>
    public static WorkOrder? PlanString(GameState s, string fromPinId, string toPinId, LinkKind kind, bool proposedByMoss = false, string? sharedDuctId = null)
    {
        var t = EnsureBoard(s);
        if (fromPinId == toPinId) return null;
        var a = Pin(s, fromPinId); var b = Pin(s, toPinId);
        if (a is null || b is null) return null;
        // Farland is across the sea: only Ocean cable can reach it
        if ((fromPinId == "farland" || toPinId == "farland") && kind != LinkKind.Ocean) return null;

        string id = $"link-{fromPinId}-{toPinId}-{t.Strings.Count + 1}";
        double dist = Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        var str = new TopoString
        {
            Id = id, FromPin = fromPinId, ToPin = toPinId, Kind = kind,
            Stage = StringStage.Planned, Capacity = CapacityOf(kind),
            ProposedByMoss = proposedByMoss, SharedDuctId = sharedDuctId,
        };
        t.Strings.Add(str);

        var wo = new WorkOrder
        {
            Id = s.NewId("wo"),
            StringId = id,
            Title = $"{kind} link: {a.Name} ↔ {b.Name}",
            Cost = CostOf(kind, dist),
            Days = DaysOf(kind),
        };
        t.WorkOrders.Add(wo);
        s.Emit(EventKind.Info, $"Pinned work order: {wo.Title} (${wo.Cost}, {wo.Days}d).", wo.Id);
        return wo;
    }

    /// <summary>Field build finished: turns a Planned string from pencil grey to its colour (dark until patched/lit).</summary>
    public static bool BuildString(GameState s, string stringId, bool autoLight = false)
    {
        var t = EnsureBoard(s);
        var str = t.Strings.FirstOrDefault(x => x.Id == stringId);
        if (str is null || str.Stage != StringStage.Planned) return false;
        str.Stage = autoLight ? StringStage.Lit : StringStage.Built;
        str.ProposedByMoss = false;
        foreach (var wo in t.WorkOrders.Where(w => w.StringId == stringId)) wo.Done = true;
        return true;
    }

    /// <summary>Patch & light a Built string (or reconcile against racks if both endpoints have racks modelled).</summary>
    public static bool LightString(GameState s, string stringId)
    {
        var t = EnsureBoard(s);
        var str = t.Strings.FirstOrDefault(x => x.Id == stringId);
        if (str is null || str.Stage == StringStage.Planned || str.Cut) return false;
        str.Stage = StringStage.Lit;
        return true;
    }

    /// <summary>A digger, plough, storm, or anchor cuts a string (and any string sharing its duct, DC7!). Goes dark immediately.</summary>
    public static List<string> CutString(GameState s, string stringId, string reason = "digger hit cable")
    {
        var t = EnsureBoard(s);
        var target = t.Strings.FirstOrDefault(x => x.Id == stringId);
        if (target is null) return new();

        var cutIds = new List<string>();
        foreach (var str in t.Strings)
        {
            if (str.Id == stringId || (target.SharedDuctId is not null && str.SharedDuctId == target.SharedDuctId))
            {
                str.Cut = true;
                str.CutReason = reason;
                cutIds.Add(str.Id);
            }
        }
        s.Emit(EventKind.Defect, $"Cable cut ({reason}): {string.Join(", ", cutIds)}.", stringId);
        return cutIds;
    }

    /// <summary>Splice a cut string back together: restores its Lit state.</summary>
    public static bool RepairCut(GameState s, string stringId)
    {
        var t = EnsureBoard(s);
        var str = t.Strings.FirstOrDefault(x => x.Id == stringId);
        if (str is null || !str.Cut) return false;
        str.Cut = false;
        str.CutReason = "";
        if (str.Stage == StringStage.Built) str.Stage = StringStage.Lit;
        return true;
    }

    /// <summary>True if <paramref name="pinId"/> can reach the Core pin over Lit, uncut strings (optionally ignoring one excluded string).</summary>
    public static bool IsReachable(GameState s, string pinId, string? excludeStringId = null)
    {
        var t = EnsureBoard(s);
        if (pinId == CorePinId) return true;
        var visited = new HashSet<string>(StringComparer.Ordinal) { CorePinId };
        var queue = new Queue<string>();
        queue.Enqueue(CorePinId);
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            foreach (var str in t.Strings)
            {
                if (str.Id == excludeStringId || str.Stage != StringStage.Lit || str.Cut) continue;
                string? next = str.FromPin == cur ? str.ToPin : str.ToPin == cur ? str.FromPin : null;
                if (next is null || !visited.Add(next)) continue;
                if (next == pinId) return true;
                queue.Enqueue(next);
            }
        }
        return false;
    }

    /// <summary>
    /// Exact 2-edge-connectivity check: <paramref name="pinId"/> is dual-homed if it is reachable from Core now
    /// AND stays reachable even if ANY single lit string on the board is cut!
    /// </summary>
    public static bool IsDualHomed(GameState s, string pinId)
    {
        if (pinId == CorePinId) return true;
        if (!IsReachable(s, pinId)) return false;
        var t = EnsureBoard(s);
        foreach (var str in t.Strings.Where(x => x.Stage == StringStage.Lit && !x.Cut))
            if (!IsReachable(s, pinId, excludeStringId: str.Id)) return false;
        return true;
    }

    /// <summary>Every built non-core pin is reachable AND dual-homed (ready to throw the Big Switch!).</summary>
    public static bool AllDualHomed(GameState s)
    {
        var t = EnsureBoard(s);
        return t.Pins.Where(p => p.Built && p.Id != CorePinId).All(p => IsDualHomed(s, p.Id));
    }

    /// <summary>List of pins currently darkened (unreachable from Core).</summary>
    public static List<string> DarkPins(GameState s) =>
        EnsureBoard(s).Pins.Where(p => p.Built && p.Id != CorePinId && !IsReachable(s, p.Id)).Select(p => p.Id).ToList();

    /// <summary>
    /// WALL2: Sync the DC4 Pin Board pins live against the real built network (<see cref="NetPlan"/>)
    /// and return concise live telemetry (live subscribers, cables arrived, open faults, and dark pins).
    /// Keeps existing DC4 pin topology &amp; strings intact while reflecting real Act 0-5 construction.
    /// </summary>
    public static (int LiveSubs, int CablesArrived, int OpenFaults, int DualHomed, int TotalPins) SyncFromNetPlan(GameState s, Content.ContentDb c)
    {
        var t = EnsureBoard(s);
        var plan = NetPlan.Lay(s, c);

        // Mark Halden pins built based on real completed projects/acts when not already built.
        bool HasProject(string id) => s.ProjectsDone.Contains(id);
        foreach (var pin in t.Pins)
        {
            if (pin.Id == "eastgate" && (HasProject("proj-eastgate") || s.ActIndex >= 1)) pin.Built = true;
            if (pin.Id == "cold" && (HasProject("proj-cold-store") || s.ActIndex >= 2)) pin.Built = true;
            if (pin.Id == "millbrook" && (HasProject("proj-millbrook") || s.ActIndex >= 3)) pin.Built = true;
            if (pin.Id == "kestrel" && (HasProject("proj-kestrel") || HasProject("proj-ocean-cable") || s.ActIndex >= 3)) pin.Built = true;
            if (pin.Id == "farland" && (HasProject("proj-ocean-cable") || s.ActIndex >= 4)) pin.Built = true;
        }

        // Reflect open street/line faults in a non-destructive read-only note; never overwrite player-cut strings.
        int cablesArrived = plan.Nodes.Count(n => n.Kind == PlanKind.Cable);
        int openFaults = s.Faults.Count + (s.StreetFault is not null ? 1 : 0);
        int dualHomed = t.Pins.Count(p => p.Built && p.Id != CorePinId && IsDualHomed(s, p.Id));
        int totalPins = t.Pins.Count(p => p.Built && p.Id != CorePinId);
        return (s.TotalSubscribers, cablesArrived, openFaults, dualHomed, totalPins);
    }

    /// <summary>WALL2: Compact 40-column green-text terminal readout of the live Line Plan (<see cref="NetPlan"/>).</summary>
    public static List<string> NetPlanTerminalLines(GameState s, Content.ContentDb c)
    {
        var plan = NetPlan.Lay(s, c);
        var lines = new List<string>
        {
            $"NET PLAN: {s.TotalSubscribers} SUBS  {plan.Nodes.Count(n => n.Kind == PlanKind.Cable)} CABLES",
        };
        int faultCount = s.Faults.Count + (s.StreetFault is not null ? 1 : 0);
        lines.Add(faultCount > 0 ? $"ALERTS: {faultCount} FAULT(S) OPEN!" : "ALERTS: ALL TRUNKS CLEAN");

        foreach (var k in c.Cables)
        {
            if (!SwitchRules.Arrived(s, k)) continue;
            var st = SwitchRules.Stage(s, k);
            int used = CapacityRules.UsedPairs(s, c, k);
            int cap = CapacityRules.PairCapacity(s, k);
            int pct = cap > 0 ? used * 100 / cap : 0;
            string flag = st < LandStage.Punched ? "UNLANDED"
                : st == LandStage.Punched ? "UNTESTED"
                : pct >= 100 ? "FULL!"
                : pct >= 85 ? "LOW!"
                : "OK";
            string code = k.Code.Length > 4 ? k.Code[..4] : k.Code.PadRight(4);
            lines.Add($"{code} {used,2}/{cap,-2} ({pct,3}%) {flag}");
        }

        var far = plan.Nodes.Where(n => n.Kind == PlanKind.Place && n.Ink != PlanInk.Struck).Take(4);
        foreach (var node in far)
        {
            string st = node.Ink == PlanInk.Ink ? "LIVE" : "WORK";
            string lbl = node.Label.Length > 26 ? node.Label[..25] + "~" : node.Label;
            lines.Add($"[{st}] {lbl}");
        }
        return lines;
    }

    /// <summary>WALL2: Compact 40-column green-text terminal readout of the Memory Wall (<see cref="Tree.TreeView"/>), respecting PROG1 fog.</summary>
    public static List<string> MemoryWallTerminalLines(GameState s, Content.ContentDb c)
    {
        var wall = Tree.TreeView.Lay(s, c);
        int maxAct = Town.StoryGuideRules.RevealedMaxAct(s);
        var lines = new List<string>
        {
            $"ERA: ACT {s.ActIndex} ({c.ActAt(s.ActIndex).Years})  {s.Archive} ARCH",
        };
        int doneProj = wall.Cards.Count(k => k.Kind == Tree.CardKind.Project && k.State == Tree.CardState.Done);
        int openProj = wall.Cards.Count(k => k.Kind == Tree.CardKind.Project && k.State == Tree.CardState.Open);
        int donePages = wall.Cards.Count(k => k.Kind == Tree.CardKind.Page && k.State == Tree.CardState.Done);
        lines.Add($"PROJ {doneProj} DONE/{openProj} OPEN  PAGES {donePages}");

        foreach (var k in wall.Cards.Where(k => k.Kind is Tree.CardKind.Project or Tree.CardKind.Page && k.State == Tree.CardState.Open).Take(6))
        {
            string mark = k.Kind == Tree.CardKind.Project ? "PRJ" : "ALM";
            string title = k.Title.Length > 24 ? k.Title[..23] + "~" : k.Title;
            lines.Add($"[{mark}] {title} {k.Note}");
        }

        int sealedCards = wall.Cards.Count(k => k.State == Tree.CardState.Ahead && k.Act > maxAct);
        if (sealedCards > 0)
            lines.Add($"... {sealedCards} FUTURE CARD(S) SEALED");
        return lines;
    }
}
