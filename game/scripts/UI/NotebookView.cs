using Godot;
using Telo.Sim.Ledger;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// The company notebook: how each kind of work gets done (earned automation) and the Promise Ledger. Read in your hands
/// (IW1): the first page says where the company stands and lists what's inside; the wheel turns the pages, and a page's
/// number keys do what is written on it (invest, promise, connect).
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
        PageTotal = firstLedger + ledgerPages;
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
            Choice(Body, "How the work gets done", () => PageNo = 1, size: Big);
            Choice(Body, "The Promise Ledger", () => PageNo = firstLedger, size: Big);
        }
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
}
