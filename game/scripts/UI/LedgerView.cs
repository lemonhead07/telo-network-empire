using Godot;
using Telo.Game.Audio;
using Telo.Sim.Content;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// In-hand Founder's Bank &amp; Credit Ledger (RICH1, HeldPaper):
/// Page 0: Live company balance sheet, cash flow, SLAs, active loan &amp; credit rating ([4] early payoff).
/// Page 1: First County Bank credit lines ([1]/[2]/[3] draw loan).
/// </summary>
public partial class LedgerView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    public ContentDb Content { get; set; } = null!;
    public Action<string>? OnChanged { get; set; }

    private const int Big = 36, Med = 28, Small = 24;

    public override void Rebuild()
    {
        Clear(Body);
        Clear(Footer);
        var s = Sim.State;
        s.Finance ??= new();
        Body.AddThemeConstantOverride("separation", 6);

        PageTotal = 2;
        PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);

        if (PageNo == 0)
        {
            long rev = Simulation.MonthBilled(s, Content);
            long bills = Simulation.MonthBills(s, Content);
            long sla = ContractRules.MonthlyRevenue(s);
            long loanInst = FinanceRules.MonthlyInstalment(s);
            long net = rev - bills - loanInst;

            Title.Text = "FOUNDER'S BANK LEDGER";
            Title.AddThemeFontSizeOverride("font_size", Big);

            Text(Body, $"Cash on hand: ${s.Cash}   ·   Credit: {s.Finance.Rating}", Med).Modulate = new Color(0.08f, 0.28f, 0.16f);
            Text(Body, $"Rating note: {FinanceRules.RatingNote(s.Finance.Rating)}   ·   Loans repaid: {s.Finance.LoansRepaid}", Small);
            Text(Body, $"Projected month: +${rev} billed (incl. ${sla}/mo SLA)  −  ${bills} bills  −  ${loanInst} loan  =  {(net >= 0 ? "+" : "")}${net}", Small);

            if (s.Finance.Loan is { } loan)
            {
                long payoff = FinanceRules.EarlyPayoffAmount(s);
                Text(Body, "ACTIVE CREDIT LINE:", Med).Modulate = new Color(0.54f, 0.24f, 0.08f);
                Text(Body, $"• {loan.Name}  (principal ${loan.Principal})\n  Balance: ${loan.RemainingTotal}  ·  Instalment: ${loan.MonthlyPayment}/mo  ·  {loan.MonthsLeft} mo left\n  Press [4] to settle early for ${payoff} (10% rebate + credit upgrade)", Small);
            }
            else
            {
                Text(Body, "No active loans. Turn the page (wheel) to inspect First County Bank credit lines.", Small);
            }
            Text(Body, $"Total interest paid to date: ${s.Finance.TotalInterestPaid}", Small);
        }
        else
        {
            Title.Text = "FIRST COUNTY BANK — CREDIT LINES";
            Title.AddThemeFontSizeOverride("font_size", Big);
            Text(Body, $"Standing: {s.Finance.Rating}  ·  {(s.Finance.Loan is null ? "Press [1]–[3] to draw a line:" : "Repay current loan before drawing another.")}", Small);

            for (int i = 0; i < FinanceRules.Offers.Count; i++)
            {
                var o = FinanceRules.Offers[i];
                int pct = FinanceRules.EffectiveInterestPct(s, o);
                long total = FinanceRules.TotalRepayable(s, o);
                long monthly = FinanceRules.EstimatedMonthlyPayment(s, o);
                string lockNote = s.ActIndex < o.MinAct ? $" (Opens Act {o.MinAct})" : "";
                var line = Text(Body, $"[{i + 1}] {o.Name} — ${o.Principal}{lockNote}\n    {pct}% flat over {o.Months} mo  ·  ${monthly}/mo  (total ${total})\n    {o.Note}", Small);
                if (s.ActIndex < o.MinAct) line.Modulate = new Color(0.45f, 0.45f, 0.45f);
            }
        }

        PageNumber(26);
    }

    public override bool OnKey(InputEventKey key)
    {
        if (!key.Pressed || key.Echo) return false;
        if (PageNo == 0 && key.Keycode == Key.Key4)
        {
            var res = FinanceRules.EarlyPayoff(Sim.State);
            Sfx.Play(res.Ok ? "coin.chime" : "ui.no");
            OnChanged?.Invoke(res.Message);
            Rebuild();
            return true;
        }
        if (PageNo == 1)
        {
            int idx = key.Keycode switch { Key.Key1 => 0, Key.Key2 => 1, Key.Key3 => 2, _ => -1 };
            if (idx >= 0 && idx < FinanceRules.Offers.Count)
            {
                var res = FinanceRules.DrawLoan(Sim.State, FinanceRules.Offers[idx].Id);
                Sfx.Play(res.Ok ? "coin.chime" : "ui.no");
                OnChanged?.Invoke(res.Message);
                Rebuild();
                return true;
            }
        }
        return base.OnKey(key);
    }
}
