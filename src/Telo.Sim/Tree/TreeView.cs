using Telo.Sim.Almanac;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.World;

namespace Telo.Sim.Tree;

public enum CardKind { Act, Page, Project, Product }

/// <summary>
/// How a card on the wall looks. <see cref="Done"/>: written up in your hand and ticked. <see cref="Open"/>: written, with a
/// red pin: you can get at it now (the frontier PIP's "what next" points along). <see cref="Ahead"/>: a blank card with one
/// remembered word and a year. <see cref="Foreseen"/>: the last act's column, in your hand from the start (you know how it
/// ends, not the way there).
/// </summary>
public enum CardState { Done, Open, Ahead, Foreseen }

/// <summary>
/// One card. <see cref="Col"/> and <see cref="Row"/> are its slot on the wall (row -1 is the act headers' row; an act header
/// spans <see cref="Span"/> columns). A product hangs under its page: same slot, <see cref="Hang"/> 1, 2 … below it.
/// <see cref="Note"/> is what it costs, pencilled in the corner ("$60", "8 Archive").
/// </summary>
public sealed record TreeCard(string Id, CardKind Kind, int Act, int Col, int Row, int Span, int Hang,
    string Title, string Word, int Year, CardState State, string Note = "");

/// <summary>A string from what a thing needs to what it opens.</summary>
public sealed record TreeString(string From, string To);

public sealed record TreeWall(IReadOnlyList<TreeCard> Cards, IReadOnlyList<TreeString> Strings, int Columns, int Rows)
{
    public TreeCard? Card(string id) => Cards.FirstOrDefault(k => k.Id == id);
}

/// <summary>
/// The memory wall (TREE1, <c>THE_WALL.md</c> §3): the tech tree as Nez's notes pinned on the cork opposite the desk. Built
/// from content and state every time, never saved. Where a card sits comes from content alone, so nothing moves as you play;
/// only how each card looks comes from state. Columns are acts, left to right (an act with more cards than <see cref="Rows"/>
/// takes more columns); in each, the projects in order (the road), then the act's Almanac pages by date (the side roads),
/// each page with the products it opens hanging under it.
/// </summary>
public static class TreeView
{
    /// <summary>Cards in a column before the act takes another.</summary>
    public const int Rows = 8;

    public static TreeWall Lay(GameState s, ContentDb c)
    {
        var cards = new List<TreeCard>();
        var strings = new List<TreeString>();
        int col = 0;
        int last = c.Acts.Count - 1;
        foreach (var act in c.Acts.OrderBy(a => a.Index))
        {
            var (y0, y1) = Years(act.Years);
            var projects = c.Projects.Where(p => p.Act == act.Index).ToList();
            var pages = c.Almanac.Values.Where(e => e.Act == act.Index)
                .OrderBy(e => AlmanacRules.PublicDate(s, c, e.Announcement).Day).ThenBy(e => e.Id, StringComparer.Ordinal).ToList();
            int n = projects.Count + pages.Count;
            int span = Math.Max(1, (n + Rows - 1) / Rows);
            bool foreseen = act.Index == last;

            cards.Add(new TreeCard(act.Id, CardKind.Act, act.Index, col, -1, span, 0, act.Name, act.Years, y0,
                s.ActIndex > act.Index ? CardState.Done : s.ActIndex == act.Index ? CardState.Open : foreseen ? CardState.Foreseen : CardState.Ahead));

            int slot = 0;
            for (int i = 0; i < projects.Count; i++, slot++)
            {
                var p = projects[i];
                int year = y0 + (int)((y1 - y0) * (i + 0.5) / projects.Count);
                cards.Add(new TreeCard(p.Id, CardKind.Project, act.Index, col + slot / Rows, slot % Rows, 1, 0, p.Name, WordOf(p.Word, p.Name), year,
                    ProjectState(s, c, p, foreseen), $"${p.Cost}"));
            }
            foreach (var e in pages)
            {
                int pc = col + slot / Rows, pr = slot % Rows;
                cards.Add(new TreeCard(e.Id, CardKind.Page, act.Index, pc, pr, 1, 0, e.Title, WordOf(e.Word, e.Title),
                    AlmanacRules.PublicDate(s, c, e.Announcement).Year, PageState(s, e.Id, foreseen), $"{e.ArchiveCost} Archive"));
                int hang = 0;
                foreach (var prod in c.Products.Values.Where(x => x.RequiresEntry == e.Id).OrderBy(x => x.Id, StringComparer.Ordinal))
                {
                    var ps = PageState(s, e.Id, foreseen);
                    cards.Add(new TreeCard(prod.Id, CardKind.Product, act.Index, pc, pr, 1, ++hang, prod.Name, WordOf(null, prod.Name),
                        AlmanacRules.PublicDate(s, c, e.Announcement).Year, ps == CardState.Open ? CardState.Ahead : ps, $"${prod.Price}"));
                }
                slot++;
            }
            col += span;
        }

        // strings: what each thing needs, to it
        var onWall = cards.Select(k => k.Id).ToHashSet();
        void Tie(string from, string to) { if (onWall.Contains(from) && onWall.Contains(to) && from != to) strings.Add(new TreeString(from, to)); }
        foreach (var p in c.Projects)
        {
            foreach (var r in p.RequiresProjects) Tie(r, p.Id);
            if (p.RequiresEntry is { } e) Tie(e, p.Id);
            foreach (var cond in p.Requires)
                if (cond.Kind == ConditionKind.Built && cond.Id is { } b) Tie(b, p.Id);
        }
        foreach (var e in c.Almanac.Values)
            foreach (var r in e.Requires) Tie(r, e.Id);
        foreach (var act in c.Acts)
        {
            // the page whose announcement opens an act strings to its header (recall it early and the act starts early, D17)
            if (act.GateAnnouncement is { } g)
                foreach (var e in c.Almanac.Values.Where(x => x.Announcement == g)) Tie(e.Id, act.Id);
            // a build that ends an act strings to the next act's header
            if (act.Index + 1 < c.Acts.Count)
                foreach (var cond in act.ExitMilestone)
                    if (cond.Kind == ConditionKind.Built && cond.Id is { } b) Tie(b, c.ActAt(act.Index + 1).Id);
        }
        return new TreeWall(cards, strings.Distinct().ToList(), col, Rows);
    }

    private static CardState ProjectState(GameState s, ContentDb c, ProjectDef p, bool foreseen)
    {
        if (ProjectRules.Done(s, p.Id)) return CardState.Done;
        if (ProjectRules.Started(s, p.Id) || (s.ActIndex >= p.Act && p.RequiresProjects.All(r => ProjectRules.Done(s, r))
            && p.Requires.All(x => x.Kind != ConditionKind.Built || ProjectRules.Done(s, x.Id ?? ""))))
            return CardState.Open;
        return foreseen ? CardState.Foreseen : CardState.Ahead;
    }

    private static CardState PageState(GameState s, string id, bool foreseen) => s.Entries.GetValueOrDefault(id) switch
    {
        EntryStatus.Recalled or EntryStatus.Drifting => CardState.Done,
        EntryStatus.Readable => CardState.Open,
        _ => foreseen ? CardState.Foreseen : CardState.Ahead,
    };

    /// <summary>What PIP's phone says about a card under the crosshair: what it is, what it needs and what it costs.</summary>
    public static string Line(GameState s, ContentDb c, TreeCard k)
    {
        switch (k.Kind)
        {
            case CardKind.Act:
                var act = c.Acts.First(a => a.Id == k.Id);
                return k.State switch
                {
                    CardState.Done => $"{act.Name}, {act.Years}: behind you.",
                    CardState.Open => $"Now: {act.Name}, {act.Years}.",
                    CardState.Foreseen => $"{act.Name}, {act.Years}: where it ends. You wrote this one first.",
                    _ => $"{act.Years}: you know it comes. Not what's in it.",
                };
            case CardKind.Project:
                var p = c.Project(k.Id)!;
                if (k.State == CardState.Done) return $"{p.Name}: built.";
                if (k.State == CardState.Open)
                    return ProjectRules.Started(s, p.Id) ? $"{p.Name}: under way."
                        : ProjectRules.Locked(s, c, p) is { } why ? $"{p.Name} (${p.Cost}): {why}." : $"{p.Name} (${p.Cost}): open now.";
                // name what it waits on only when that is something you can see on the wall already
                var before = p.RequiresProjects.Select(c.Project).FirstOrDefault(r => r is not null && !ProjectRules.Done(s, r.Id));
                return Remembered(k) + (before is not null && ProjectState(s, c, before, false) == CardState.Open ? $" It comes after {before.Name}." : "");
            case CardKind.Page:
                var e = c.Almanac[k.Id];
                return k.State switch
                {
                    // a page's card is taken off the wall and read (E): the line starts with that, like every other prompt
                    CardState.Done => s.Entries.GetValueOrDefault(e.Id) == EntryStatus.Drifting
                        ? $"Read \"{e.Title}\": recalled, but drifting. Your notes no longer match the world."
                        : $"Read \"{e.Title}\": recalled.",
                    CardState.Open => $"Read \"{e.Title}\": recall it for {e.ArchiveCost} Archive (you have {s.Archive}).",
                    CardState.Foreseen => $"Read \"{e.Title}\", {k.Year}: in your hand from the start.",
                    _ => Remembered(k) + " A page still corrupted.",
                };
            default:
                var prod = c.Products[k.Id];
                return k.State == CardState.Done ? $"{prod.Name}: in the catalogue (${prod.Price})." : "Something to sell, once you recall the page above it.";
        }
    }

    /// <summary>Pressing E on this card reads its Almanac page (a page you can see the words of).</summary>
    public static bool Readable(TreeCard k) => k.Kind == CardKind.Page && k.State != CardState.Ahead;

    private static string Remembered(TreeCard k) => $"\"{k.Word}\", about {k.Year}. You remember that much, not the way there.";

    private static string WordOf(string? word, string name) =>
        !string.IsNullOrWhiteSpace(word) ? word! : name.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? name;

    /// <summary>"1983–85" → (1983, 1985); "1995–2001" → (1995, 2001).</summary>
    public static (int From, int To) Years(string years)
    {
        var parts = years.Split('–', '-');
        int from = int.TryParse(parts[0].Trim(), out var f) ? f : 1983;
        if (parts.Length < 2 || !int.TryParse(parts[1].Trim(), out var t)) return (from, from);
        if (t < 100) t = from / 100 * 100 + t;
        if (t < from) t += 100;
        return (from, t);
    }
}
