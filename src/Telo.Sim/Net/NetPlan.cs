using Telo.Sim.Act;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Ledger;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public enum PlanKind { Frame, Cable, Terminal, Home, Place, Note }

/// <summary>
/// How a mark is drawn. <see cref="Ink"/>: yours and in the ground. <see cref="Pencil"/>: under way, or signed and waiting.
/// <see cref="Faint"/>: there, but not yours (a home on NezTel's line, or with no phone). <see cref="Struck"/>: given up.
/// </summary>
public enum PlanInk { Ink, Pencil, Faint, Struck }

/// <summary>
/// One mark on the line plan, at (<see cref="X"/>, <see cref="Y"/>) as fractions of the sheet from the top left. A cable is its
/// row, from X to <see cref="X2"/>. A home sits <see cref="Above"/> its row or below it. <see cref="Notes"/> are written
/// beside it (the modem bank at the frame, the hall at Halden). <see cref="Port"/> is the number on the frame (-1: none),
/// <see cref="Pair"/> the pair on its cable (0: none). <see cref="Far"/>: its label is written a line further out, clear of its
/// neighbour's.
/// </summary>
public sealed record PlanNode(string Id, PlanKind Kind, double X, double Y, string Label, PlanInk Ink, string Colour = "",
    double X2 = 0, bool Above = false, IReadOnlyList<string>? Notes = null, bool Fault = false, int Port = -1, int Pair = 0, bool Far = false);

/// <summary>A line on the plan. <see cref="Colour"/> is a cable's band ("" for the medium's own); <see cref="Elbow"/>: down, then across (a feed along the duct).</summary>
public sealed record PlanLink(string From, string To, LinkMedium Medium, PlanInk Ink, string Colour = "", bool Elbow = false, string? Owner = null);

/// <param name="Ties">Who rings whom (DP1): pencil threads between two homes on the sheet, at least one of them yours.</param>
public sealed record PlanSheet(IReadOnlyList<PlanNode> Nodes, IReadOnlyList<PlanLink> Links, IReadOnlyList<(string A, string B)>? Ties = null)
{
    public PlanNode? Node(string id) => Nodes.FirstOrDefault(n => n.Id == id);
    /// <summary>The red pins: homes with a reported fault.</summary>
    public IEnumerable<PlanNode> Pins => Nodes.Where(n => n.Fault);
}

/// <summary>
/// The line plan (MAP1, D70, <c>THE_WALL.md</c>): your network as it really is, drawn on the sheet beside the switchboard.
/// Worked out from content and state every time, never saved. Where a mark sits comes from content alone (each cable's row
/// and each project's <c>plan</c> hint), so nothing moves as you play; what is drawn, and in what ink, comes from state.
/// Every cable on the frame is a row of the homes on it in pair order, a terminal every four pairs, a lead-in from it to
/// every home that is yours; projects are drawn where their hint puts them, joined by a line of their medium.
/// </summary>
public static class NetPlan
{
    /// <summary>Pairs a terminal serves.</summary>
    public const int PerTerminal = 4;
    /// <summary>How far a home is drawn above or below its row, and a farm past its end.</summary>
    public const double HomeOff = 0.04, FarmOff = 0.075;

    public static PlanSheet Lay(GameState s, ContentDb c)
    {
        var nodes = new List<PlanNode>();
        var links = new List<PlanLink>();
        var faultLots = FaultLots(s, c);
        var onNotes = new Dictionary<string, List<string>>();

        // projects written beside another mark (the modem bank at the frame, the hall at Halden)
        foreach (var p in c.Projects)
            if (p.Plan is { On: { } on } && Ink(s, c, p) is { } ink && ink != PlanInk.Struck)
                (onNotes.TryGetValue(on, out var l) ? l : onNotes[on] = new()).Add(LabelOf(p) + (ink == PlanInk.Pencil ? " (under way)" : ""));
        // a town left on dial-up when broadband came (DP6): pencilled beside it until its upgrade is under way
        foreach (var t in Town.OldTowns.RestlessTowns(s, c))
            if (Town.OldTowns.UpgradeOf(c, t) is not { } up || Ink(s, c, up) is null)
                (onNotes.TryGetValue(t.Id, out var l) ? l : onNotes[t.Id] = new()).Add("dial-up: losing lines");
        // exchange ports by kind (NET1): shown beside the frame once unlocked
        foreach (var pn in CapacityRules.FramePortNotes(s, c))
            (onNotes.TryGetValue("frame", out var l) ? l : onNotes["frame"] = new()).Add(pn);
        // cable pair fill and augmentation / pair-gain state (NET1)
        foreach (var k in c.Cables)
            if (SwitchRules.Arrived(s, k) && CapacityRules.CableNote(s, c, k) is { } cn)
                (onNotes.TryGetValue(k.Id, out var l) ? l : onNotes[k.Id] = new()).Add(cn);
        IReadOnlyList<string> NotesOf(string id) => onNotes.TryGetValue(id, out var l) ? l : Array.Empty<string>();

        nodes.Add(new PlanNode("frame", PlanKind.Frame, 0.05, 0.105, "your frame", PlanInk.Ink, Notes: NotesOf("frame"), Port: -1));

        // the places projects built
        foreach (var p in c.Projects)
        {
            if (p.Plan is not { At.Count: 2 } h || Ink(s, c, p) is not { } ink) continue;
            nodes.Add(new PlanNode(p.Id, PlanKind.Place, h.At[0], h.At[1], LabelOf(p), ink, Notes: NotesOf(p.Id)));
        }

        // the cables on the frame: each a row of its homes in pair order, a terminal every four pairs
        foreach (var k in c.Cables)
        {
            if (!SwitchRules.Arrived(s, k) || k.Plan.Count != 3) continue;
            double x0 = k.Plan[0], y = k.Plan[1], x1 = k.Plan[2];
            var cableTags = new List<string>(NotesOf(k.Id));
            if (k.Loaded) cableTags.Add("COIL");
            if (s.PairGainUnits.GetValueOrDefault(k.Id) > 0) cableTags.Add("PG");
            bool sfHere = s.StreetFault is { } sf && sf.CableId == k.Id;
            if (sfHere) cableTags.Add(StreetFaults.KindCode(s.StreetFault!.Kind).ToUpperInvariant());
            nodes.Add(new PlanNode(k.Id, PlanKind.Cable, x0, y, k.Code, SwitchRules.IsLanded(s, k) ? PlanInk.Ink : PlanInk.Pencil, k.Colour, X2: x1, Notes: cableTags, Fault: sfHere));
            string feed = k.Via ?? "frame";
            if (k.Via is { } via && c.Project(via)?.Plan?.From is null) Add(links, new PlanLink("frame", via, LinkMedium.Copper, PlanInk.Ink, k.Colour, Elbow: true));
            Add(links, new PlanLink(feed, k.Id, LinkMedium.Copper, PlanInk.Ink, k.Colour, Elbow: true));

            var row = k.Lots.Where(l => c.Lots.TryGetValue(l, out var d) && d.Kind != LotKind.Farm).ToList();
            double step = row.Count > 1 ? (x1 - x0 - 0.03) / (row.Count - 1) : 0;
            var x = new Dictionary<string, double>();
            for (int i = 0; i < row.Count; i++) x[row[i]] = x0 + 0.03 + i * step;
            for (int t = 0; t * PerTerminal < k.Lots.Count; t++)
            {
                var served = k.Lots.Skip(t * PerTerminal).Take(PerTerminal).Where(x.ContainsKey).ToList();
                double tx = served.Count > 0 ? served.Average(l => x[l]) : x1;
                nodes.Add(new PlanNode(TerminalId(k, t), PlanKind.Terminal, tx, y, TerminalName(k, t), PlanInk.Ink, k.Colour));
            }
            for (int i = 0; i < k.Lots.Count; i++)
            {
                if (!c.Lots.TryGetValue(k.Lots[i], out var lot)) continue;
                bool farm = lot.Kind == LotKind.Farm;
                double hx = farm ? x1 + FarmOff : x[lot.Id];
                int slot = row.IndexOf(lot.Id);
                bool above = !farm && slot % 2 == 0, far = !farm && slot / 2 % 2 == 1;
                double hy = farm ? y : y + (above ? -HomeOff : HomeOff);
                var (ink, cust) = HomeInk(s, c, lot);
                var pos = cust is null ? null : SwitchRules.Pos(s, cust.Id);
                int pair = SwitchRules.PairOf(s, c, cust) is { } at ? at.Pair : i + 1;
                nodes.Add(new PlanNode(lot.Id, PlanKind.Home, hx, hy, ShortName(lot.Resident) + (pos is null ? "" : " " + SwitchRules.NumberName(pos.AssignedPort)),
                    ink, k.Colour, Above: above, Fault: faultLots.Contains(lot.Id), Port: pos?.AssignedPort ?? -1, Pair: pair, Far: far));
                if (farm)
                {
                    // a farm's line is a pole line off the cable's end, built by hand (LineRules)
                    var line = lot.Premise is { } pid ? LineRules.ProgressOf(s, pid) : new LineProgress();
                    if (ink == PlanInk.Ink || line.Planted > 0)
                        links.Add(new PlanLink(TerminalId(k, i / PerTerminal), lot.Id, LinkMedium.PoleCable, ink == PlanInk.Ink ? PlanInk.Ink : PlanInk.Pencil, k.Colour));
                }
                else if (ink == PlanInk.Ink || cust is { SocketFitted: true })
                    links.Add(new PlanLink(TerminalId(k, i / PerTerminal), lot.Id, LinkMedium.Copper, ink, k.Colour));
            }
        }

        // homes on no cable (over the water): a row under the place whose project brings them
        foreach (var group in c.Lots.Values.Where(l => c.PairOf(l.Id) is null && l.NeedsProject is not null && l.Kind is LotKind.House or LotKind.Shop)
                     .GroupBy(l => l.NeedsProject!))
        {
            if (nodes.FirstOrDefault(n => n.Id == group.Key) is not { Ink: not PlanInk.Pencil } at) continue;
            var lots = group.OrderBy(l => l.Id, StringComparer.Ordinal).ToList();
            for (int i = 0; i < lots.Count; i++)
            {
                var (ink, cust) = HomeInk(s, c, lots[i]);
                var pos = cust is null ? null : SwitchRules.Pos(s, cust.Id);
                nodes.Add(new PlanNode(lots[i].Id, PlanKind.Home, at.X - 0.09 + i * 0.036, at.Y + 0.085 + (i % 2) * 0.03, ShortName(lots[i].Resident),
                    ink, Above: false, Fault: faultLots.Contains(lots[i].Id), Port: pos?.AssignedPort ?? -1));
                if (ink == PlanInk.Ink || cust is { SocketFitted: true }) links.Add(new PlanLink(at.Id, lots[i].Id, LinkMedium.Copper, ink));
            }
        }

        // what each project's line runs from
        var drawn = nodes.Select(n => n.Id).ToHashSet();
        foreach (var p in c.Projects)
        {
            if (p.Plan is not { From: { } from } h || Ink(s, c, p) is not { } ink) continue;
            string to = h.At.Count == 2 ? p.Id : h.On ?? p.Id;
            // from the frame it runs down the duct beside the cables, like they do
            if (drawn.Contains(from) && drawn.Contains(to)) links.Add(new PlanLink(from, to, h.Medium, ink, Elbow: from == "frame", Owner: h.Owner));
        }

        // the Last Mile promises served with no home on a cable: a list in the corner, by arrangement
        int n = 0;
        foreach (var (pid, rec) in s.Ledger.OrderBy(kv => kv.Value.DueDay).ThenBy(kv => kv.Key, StringComparer.Ordinal))
        {
            if (rec.Status != PromiseStatus.Served || !c.Premises.TryGetValue(pid, out var prem) || c.Lots.Values.Any(l => l.Premise == pid)) continue;
            nodes.Add(new PlanNode(NoteId(pid), PlanKind.Note, 0.53, 0.80 + 0.03 * n++, prem.Name, PlanInk.Ink,
                Fault: s.Customers.Any(cu => cu.PremiseId == pid && faultLots.Contains(cu.Id))));
        }
        // who rings whom: a thread from each of your homes to everyone it rings, and from everyone who rings one of yours
        var homes = nodes.Where(n => n.Kind == PlanKind.Home).ToDictionary(n => n.Id);
        var ties = new SortedSet<(string, string)>(Comparer<(string, string)>.Create((a, b) =>
        {
            int cmp = string.CompareOrdinal(a.Item1, b.Item1);
            return cmp != 0 ? cmp : string.CompareOrdinal(a.Item2, b.Item2);
        }));
        foreach (var h in homes.Values)
            foreach (var other in Town.Ties.Of(s, c, h.Id))
                if (homes.TryGetValue(other, out var o) && (h.Ink == PlanInk.Ink || o.Ink == PlanInk.Ink))
                    ties.Add(string.CompareOrdinal(h.Id, other) < 0 ? (h.Id, other) : (other, h.Id));
        return new PlanSheet(nodes, links, ties.ToList());
    }

    /// <summary>A built project is ink, one under way pencil, one given up for another struck through; null: not drawn yet.</summary>
    private static PlanInk? Ink(GameState s, ContentDb c, ProjectDef p)
    {
        if (ProjectRules.Done(s, p.Id))
            return c.Projects.Any(o => o.Reward.Cancels == p.Id && ProjectRules.Done(s, o.Id)) ? PlanInk.Struck : PlanInk.Ink;
        return ProjectRules.Started(s, p.Id) ? PlanInk.Pencil : null;
    }

    /// <summary>A home's ink and its customer: yours and wired (ink), signed and waiting (pencil), anyone else's or nobody's (faint).</summary>
    private static (PlanInk, Customer?) HomeInk(GameState s, ContentDb c, LotDef lot)
    {
        var cust = s.Customers.LastOrDefault(x => x.Live && (x.LotId == lot.Id || (lot.Premise is not null && x.PremiseId == lot.Premise)));
        if (cust is null) return (PlanInk.Faint, null);
        return (cust.SocketFitted && cust.Installed ? PlanInk.Ink : PlanInk.Pencil, cust);
    }

    /// <summary>Lots (and, for a home on no lot, customer ids) with a reported fault, a strange job's included.</summary>
    private static HashSet<string> FaultLots(GameState s, ContentDb c)
    {
        var set = new HashSet<string>();
        foreach (var f in OpenFaults(s))
            if (s.Customers.FirstOrDefault(x => x.Id == f.CustomerId) is { } cu)
            {
                set.Add(cu.Id);
                if (cu.LotId is { } l) set.Add(l);
                else if (cu.PremiseId is { } pid) foreach (var lot in c.Lots.Values.Where(x => x.Premise == pid)) set.Add(lot.Id);
            }
        // a street fault (FX1): every home the wet joint took out gets its pin
        foreach (var cu in StreetFaults.Dead(s, c)) { set.Add(cu.Id); if (cu.LotId is { } l) set.Add(l); }
        return set;
    }

    private static IEnumerable<Fault> OpenFaults(GameState s) => s.Faults.Concat(s.Quests.Values.Select(q => q.Fault).OfType<Fault>());

    private static void Add(List<PlanLink> links, PlanLink l) { if (!links.Any(o => o.From == l.From && o.To == l.To)) links.Add(l); }
    private static string LabelOf(ProjectDef p) => p.Plan?.Label ?? p.Word ?? p.Name;
    public static string TerminalId(CableDef k, int t) => $"{k.Id}/t{t}";
    private static string TerminalName(CableDef k, int t) => $"{k.Code} {t * PerTerminal + 1}–{Math.Min((t + 1) * PerTerminal, k.Lots.Count)}";
    private static string NoteId(string premiseId) => $"ledger/{premiseId}";

    /// <summary>"Dot Brennan" → "Brennan"; "The Feeneys" → "Feeneys"; "The Anchor & Gull (pub)" → "Anchor".</summary>
    public static string ShortName(string resident)
    {
        var name = resident.Split('(')[0].Trim();
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return resident;
        return words[0] == "The" && words.Length > 1 ? words[1] : words[^1];
    }

    // ---- PIP's phone: whose line you're looking at ------------------------------------------------------

    /// <summary>What PIP's phone says about the mark under the crosshair.</summary>
    public static string Line(GameState s, ContentDb c, PlanNode n)
    {
        switch (n.Kind)
        {
            case PlanKind.Frame:
            {
                int landed = SwitchRules.Landed(s, c).Count();
                string also = n.Notes is { Count: > 0 } ns ? $" Beside it: {string.Join(", ", ns)}." : "";
                return $"Your frame at 1 Main Street: {s.Switch.Positions.Count} numbers given out, {landed} cable{(landed == 1 ? "" : "s")} landed.{also}";
            }
            case PlanKind.Cable:
            {
                var k = c.Cable(n.Id)!;
                int used = s.Switch.Positions.Count(p => SwitchRules.PairOf(s, c, SwitchRules.Who(s, p)) is { } at && at.Cable.Id == k.Id);
                string landed = SwitchRules.IsLanded(s, k) ? "" : " Its tail is coiled at the frame, not landed yet.";
                string note = k.Note.Length > 0 ? " " + k.Note : "";
                string also = n.Notes is { Count: > 0 } ns ? $" On it: {string.Join(", ", ns)}." : "";
                return $"The {k.Name} cable ({k.Code}), {k.Pairs} pairs, {used} of them yours.{landed}{note}{also}";
            }
            case PlanKind.Terminal:
            {
                var (k, t) = TerminalOf(c, n.Id);
                var lots = k.Lots.Skip(t * PerTerminal).Take(PerTerminal).ToList();
                int yours = lots.Count(l => c.Lots.TryGetValue(l, out var d) && HomeInk(s, c, d).Item1 == PlanInk.Ink);
                return $"Terminal {n.Label} on {k.Name}, up a pole: lead-ins to {yours} of its {lots.Count} homes are yours.";
            }
            case PlanKind.Home:
                return HomeLine(s, c, n);
            case PlanKind.Place:
            {
                var p = c.Project(n.Id)!;
                string state = n.Ink switch
                {
                    PlanInk.Pencil => $"under way, step {ProjectRules.ProgressOf(s, p.Id).Step + 1} of {p.Steps.Count}",
                    PlanInk.Struck => $"given up for {c.Projects.First(o => o.Reward.Cancels == p.Id && ProjectRules.Done(s, o.Id)).Name}",
                    _ => p.Plan?.Owner is { } owner ? $"{owner}'s, rented at ${p.Reward.MonthlyCost} a month" : "yours",
                };
                string region = p.Reward.Region > 0 && n.Ink == PlanInk.Ink
                    ? $" {p.Reward.RegionName}: {s.RegionSigned.GetValueOrDefault(p.Id)} of {p.Reward.Region} lines signed." : "";
                string also = n.Notes is { Count: > 0 } ns ? $" Here too: {string.Join(", ", ns)}." : "";
                return $"{p.Name}: {state}.{region}{also}";
            }
            default:
            {
                string pid = n.Id["ledger/".Length..];
                var prem = c.Premises[pid];
                int day = s.Ledger.TryGetValue(pid, out var rec) ? rec.DueDay : s.Day;
                return $"{prem.Name}: connected {s.DateOf(day)}, by arrangement (the Ledger).{(n.Fault ? " A fault is reported on it." : "")}";
            }
        }
    }

    private static string HomeLine(GameState s, ContentDb c, PlanNode n)
    {
        var lot = c.Lots[n.Id];
        var (ink, cust) = HomeInk(s, c, lot);
        string who = lot.Resident;
        var on = c.PairOf(lot.Id);
        string where = on is { } a ? $", {a.Cable.Name}" : "";
        string fault = "";
        if (cust is not null && OpenFaults(s).FirstOrDefault(f => f.CustomerId == cust.Id) is { } f)
            fault = $" Fault reported {s.DateOf(f.OpenedDay)}: {f.Text.TrimEnd('.')}.";

        if (lot.Kind == LotKind.Farm)
        {
            var line = lot.Premise is { } pid ? LineRules.ProgressOf(s, pid) : new LineProgress();
            if (ink == PlanInk.Ink) return $"{who}: on your own pole line off the end of {on?.Cable.Name ?? "the cable"}, yours since {s.DateOf(cust!.JoinedDay)}.{fault}";
            return line.Planted > 0 ? $"{who}: your pole line, {line.Planted} pole{(line.Planted == 1 ? "" : "s")} planted, {line.Strung} span{(line.Strung == 1 ? "" : "s")} strung."
                : $"{who}: no line out there yet. NezTel calls it uneconomic.";
        }
        if (cust is null)
        {
            string pair = on is { } b ? $" Pair {b.Cable.Code} {b.Pair} is waiting for them." : "";
            // who they ring (DP1): a prospect who rings your customers is the next good knock
            if (Town.Ties.Line(s, c, lot.Id) is { Length: > 0 } rings) pair += $" {char.ToUpperInvariant(rings[0])}{rings[1..]}.";
            return s.NezLots.Contains(lot.Id) ? $"{who}{where}: on NezTel's line.{pair}" : $"{who}{where}: no phone yet.{pair}";
        }
        var pos = SwitchRules.Pos(s, cust.Id);
        string pairName = SwitchRules.PairOf(s, c, cust) is { } at
            ? $"pair {at.Cable.Code} {at.Pair}{(s.Switch.PairMoves.ContainsKey(cust.Id) ? " (moved off a wet one)" : "")}" : "their line";
        string term = on is { } o ? $"terminal {TerminalName(o.Cable, (o.Pair - 1) / PerTerminal)}" : "the shore";
        if (!cust.SocketFitted) return $"{who}{where}: signed {s.DateOf(cust.JoinedDay)}. No lead-in yet: the install is still to do.";
        if (pos is null && !cust.Installed) return $"{who}{where}: lead-in from {term}; no number free on the frame yet.";
        if (!cust.Installed) return $"{who}{where}: lead-in from {term}; number {SwitchRules.NumberName(pos!.AssignedPort)} waits for its jumper on {pairName}.{fault}";
        string number = pos is null ? "" : $"number {SwitchRules.NumberName(pos.AssignedPort)} on ";
        return $"{who}{where}: {number}{pairName}, lead-in from {term}. Yours since {s.DateOf(cust.JoinedDay)}.{fault}";
    }

    private static (CableDef, int) TerminalOf(ContentDb c, string id)
    {
        int slash = id.LastIndexOf("/t", StringComparison.Ordinal);
        return (c.Cable(id[..slash])!, int.Parse(id[(slash + 2)..], System.Globalization.CultureInfo.InvariantCulture));
    }
}
