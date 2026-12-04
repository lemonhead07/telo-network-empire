using Godot;
using Telo.Sim.Content;
using Telo.Sim.Ledger;
using Telo.Sim.Town;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// The company notebook: how each kind of work gets done (earned automation) and the Promise Ledger. Read in your hands
/// (IW1): the first page says where the company stands and lists what's inside; the wheel turns the pages, and a page's
/// number keys do what is written on it (invest, promise, connect). Strange jobs (QU1) have a page each once offered: what it is,
/// where to go, what you were handed, and once written up how it ended and the field note. Each street the network reaches has a
/// page of its households (DP1): whose line they're on, how they feel, and who they ring most (<c>Town/Ties.cs</c>).
/// </summary>
public partial class NotebookView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    private const int Head = 50, Big = 42, Small = 36, LedgerPerPage = 1;

    public override void Rebuild()
    {
        Clear(Body); Clear(Footer); ClearChoices();
        var s = Sim.State; var c = Sim.Content;
        Body.AddThemeConstantOverride("separation", 8);
        var work = c.Work.Values.ToList();
        var people = c.Premises.Values.Where(p => p.Act <= s.ActIndex + 1).ToList();
        int ledgerPages = Math.Max(1, (people.Count + LedgerPerPage - 1) / LedgerPerPage);
        int firstLedger = 1 + work.Count;
        var quests = Quests();
        var streets = Streets();
        int firstStreet = firstLedger + ledgerPages;
        int firstQuest = firstStreet + streets.Count;
        PageTotal = firstQuest + quests.Count;
        if (_showStreets && streets.Count > 0) PageNo = firstStreet;
        _showStreets = false;
        if (_showQuest is { } wanted && quests.FindIndex(q => q.Id == wanted) is >= 0 and var qi) PageNo = firstQuest + qi;
        _showQuest = null;
        PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);
        Title.AddThemeFontSizeOverride("font_size", Head);

        if (PageNo == 0)
        {
            var act = c.ActAt(s.ActIndex);
            Title.Text = "COMPANY NOTEBOOK";
            Text(Body, $"Act {act.Index}: {act.Name} ({act.Years})", Big);
            Text(Body, $"Holding you back: {act.BindingConstraint}.", Small);
            var exit = string.Join(", ", act.ExitMilestone.Select(m => m.Kind == Telo.Sim.Content.ConditionKind.Built
                ? $"{c.Project(m.Id ?? "")?.Name ?? m.Id} ({(ActRules.Met(s, m) ? "built" : "not yet")})"
                : $"{m.Kind} {ActRules.Measure(s, m.Kind)}/{m.Value}"));
            if (exit.Length > 0) Text(Body, $"To move on: {exit}", Small);
            if (Telo.Sim.Nez.NezMoves.Notebook(s, c) is { } nez) Text(Body, nez, Small);   // DP4: NezTel's price cut, and the choice
            if (Telo.Sim.Nez.NezMoves.CanMatch(s))
                Choice(Body, $"Match NezTel's price (${Telo.Sim.Nez.NezMoves.CutPerLine} a line less; they'll give up within four weeks)", () => Telo.Sim.Nez.NezMoves.Match(s, c), size: Big);
            Choice(Body, "How the work gets done", () => PageNo = 1, size: Big);
            Choice(Body, "The Promise Ledger", () => PageNo = firstLedger, size: Big);
            if (streets.Count > 0) Choice(Body, "Who rings whom, street by street", () => PageNo = firstStreet, size: Big);
            if (quests.Count > 0) Choice(Body, $"Strange jobs ({quests.Count(q => !QuestRules.Done(s, q.Id))} open)", () => PageNo = firstQuest, size: Big);
        }
        else if (PageNo >= firstQuest) QuestPage(quests[PageNo - firstQuest]);
        else if (PageNo >= firstStreet) StreetPage(streets[PageNo - firstStreet]);
        else if (PageNo < firstLedger)
        {
            var w = work[PageNo - 1];
            var cur = WorkRules.Current(s, c, w.Id);
            Title.Text = w.Name.ToUpperInvariant();
            Text(Body, $"Now ({cur.Mode.ToString().ToLowerInvariant()}): {cur.Description}", Big);
            if (WorkRules.Next(s, c, w.Id) is { } next)
            {
                var can = WorkRules.CanUpgrade(s, c, w.Id);
                string why = can switch
                {
                    UpgradeResult.NeedsAct => $" (needs Act {next.RequiresAct})",
                    UpgradeResult.NeedsSubscribers => $" (needs {next.RequiresSubscribers} paying subscribers; you have {s.LiveSubscribers})",
                    UpgradeResult.NeedsEntry => $" (needs the Almanac's {c.Almanac[next.RequiresEntry!].Title})",
                    UpgradeResult.NotEnoughCash => " (not enough cash)",
                    _ => "",
                };
                Text(Body, $"Next: {next.Description}", Small);
                Text(Body, $"New problem: {next.NewProblem}", Small);
                Choice(Body, $"Invest ${next.Cost}{(next.MonthlyUpkeep > 0 ? $" + ${next.MonthlyUpkeep}/mo" : "")}{why}",
                    () => WorkRules.Upgrade(s, c, w.Id), can == UpgradeResult.Ok, Big);
            }
            else Text(Body, "As far as this goes, for now.", Small);
        }
        else
        {
            Title.Text = "THE PROMISE LEDGER";
            foreach (var p in people.Skip((PageNo - firstLedger) * LedgerPerPage).Take(LedgerPerPage))
            {
                var st = LedgerRules.StatusOf(s, p.Id);
                Text(Body, $"{p.Name}: {p.Reason}. [{st.ToString().ToLowerInvariant()}]", Big);
                Text(Body, p.Story, Small);
                if (st is PromiseStatus.Unserved)
                    Choice(Body, "Promise a line within 90 days", () => LedgerRules.Promise(s, c, p.Id, s.Day + 90), size: Big);
                if (st is not PromiseStatus.Served && p.PoleLine is not null)
                {
                    var line = Telo.Sim.Build.LineRules.ProgressOf(s, p.Id);
                    Text(Body, $"No fee buys this: build the pole line yourself. {line.Planted} poles up, {line.Strung} spans strung. Poles ${p.PoleLine.PoleCost} each, on the van.", Small);
                }
                else if (st is not PromiseStatus.Served)
                    Choice(Body, $"Connect them (${p.CostToServe})", () => LedgerRules.Serve(s, c, p.Id), s.Cash >= p.CostToServe, Big);
            }
        }
        PageNumber(32);
    }

    public override bool OnKey(InputEventKey key) => ChoiceKey(key);

    /// <summary>A street's page holds this many households; a longer street runs over onto the next page.</summary>
    private const int PerStreetPage = 6;

    /// <summary>The streets the network reaches (each cable that has come in), split into pages: (name, households on that page).</summary>
    private List<(string Name, List<LotDef> Homes)> Streets()
    {
        var s = Sim.State; var c = Sim.Content;
        var pages = new List<(string, List<LotDef>)>();
        foreach (var k in c.Cables.Where(k => Telo.Sim.Net.SwitchRules.Arrived(s, k)))
        {
            var homes = k.Lots.Where(c.Lots.ContainsKey).Select(id => c.Lots[id]).Where(Ties.Rings).ToList();
            for (int i = 0; i < homes.Count; i += PerStreetPage)
                pages.Add((homes.Count > PerStreetPage ? $"{k.Name} ({i / PerStreetPage + 1})" : k.Name, homes.Skip(i).Take(PerStreetPage).ToList()));
        }
        return pages;
    }

    private void StreetPage((string Name, List<LotDef> Homes) street)
    {
        var s = Sim.State; var c = Sim.Content;
        Title.Text = street.Name.ToUpperInvariant();
        foreach (var lot in street.Homes)
        {
            var who = PeopleRules.ProviderOf(s, c, lot) == Provider.Yours ? $"yours, {PeopleRules.MoodWord(PeopleRules.MoodOf(s, c, lot))}" : "on NezTel's line";
            Text(Body, $"{lot.Resident} ({who}): {Ties.Line(s, c, lot.Id)}.", Small);
        }
    }

    private string? _showQuest;
    private bool _showStreets;

    /// <summary>Open at the first street's page (who rings whom).</summary>
    public void ShowStreets() { _showStreets = true; Rebuild(); }

    /// <summary>Open at this strange job's page (written up, or its keepsake looked at).</summary>
    public void ShowQuest(string id) { _showQuest = id; Rebuild(); }

    /// <summary>Strange jobs offered so far, open ones first.</summary>
    private List<QuestDef> Quests() =>
        Sim.Content.Quests.Where(q => QuestRules.StateOf(Sim.State, q.Id) is not null).OrderBy(q => QuestRules.Done(Sim.State, q.Id)).ToList();

    private void QuestPage(QuestDef q)
    {
        var s = Sim.State; var c = Sim.Content;
        var st = QuestRules.StateOf(s, q.Id)!;
        string W(string text) => QuestRules.Words(s, c, q, text);
        Title.Text = "STRANGE JOBS";
        Text(Body, $"{q.Name}  [{st.Stage switch { QuestStage.Offered => "waiting for you", QuestStage.Under => "under way", QuestStage.WriteUp => "to write up", _ => "done" }}]", Big);
        switch (st.Stage)
        {
            case QuestStage.Offered:
                Text(Body, q.Delivery == QuestDelivery.Machine ? "A message on the answering machine." : $"{QuestRules.Who(s, c, q, "giver")} wants a word: at their door.", Small);
                break;
            case QuestStage.Under when QuestRules.Part(s, q) is { } part:
                Text(Body, $"Where: {W(part.Where)}.", Small);
                Text(Body, W(q.Message), Small);
                break;
            case QuestStage.WriteUp:
                Text(Body, "Put right. Write it up: pick up this notebook at your desk.", Small);
                break;
            default:
                Text(Body, W(QuestRules.Ending(q, st.Choice).Text), Small);
                Text(Body, q.FieldNote, Small);
                break;
        }
        // what you were handed along the way (her list) stays on the page
        for (int i = 0; i < Math.Min(st.Part + (st.Heard ? 1 : 0), q.Parts.Count); i++)
            if (q.Parts[i].Gives.Length > 0 && st.Stage != QuestStage.Done) Text(Body, W(q.Parts[i].Gives), Small);
    }
}
