using Godot;
using Telo.Game.Audio;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// In-hand Commercial Tenders folder (CONTRACTS, HeldPaper):
/// Page 0 shows open tenders (press [1] or [2] while holding to sign!) and active NTUs to commission;
/// Page 1 shows your commissioned commercial SLAs &amp; monthly recurring revenue.
/// </summary>
public partial class TenderView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    public Action<string>? OnChanged { get; set; }

    private const int Big = 36, Med = 29, Small = 25;

    public override void Rebuild()
    {
        Clear(Body);
        Clear(Footer);
        var s = Sim.State;
        s.Contracts ??= new();
        Body.AddThemeConstantOverride("separation", 6);

        PageTotal = 2;
        PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);

        if (PageNo == 0)
        {
            var open = ContractRules.OpenTenders(s);
            Title.Text = $"COMMERCIAL TENDERS ({s.Contracts.Completed.Count}/{ContractRules.Catalog.Count})";
            Title.AddThemeFontSizeOverride("font_size", Big);

            if (s.Contracts.Active.Count > 0)
            {
                Text(Body, "ACTIVE — DRIVE OUT TO COMMISSION NTU:", Med).Modulate = new Color(0.54f, 0.24f, 0.08f);
                foreach (var a in s.Contracts.Active)
                {
                    if (ContractRules.Find(a.ContractId) is not { } spec) continue;
                    int left = a.DueDay - s.Day;
                    string due = left >= 0 ? $"{left}d left for +25% bonus" : "past early bonus (full pay still stands)";
                    Text(Body, $"• {spec.Client} — {spec.Title}\n  Where: {spec.LocationHint}  |  ${spec.LumpSum} + ${spec.MonthlySla}/mo ({due})", Small);
                }
            }

            if (open.Count > 0)
            {
                Text(Body, "OPEN FOR BID (PRESS [1] OR [2] TO SIGN):", Med).Modulate = new Color(0.10f, 0.24f, 0.44f);
                for (int i = 0; i < open.Count; i++)
                {
                    var o = open[i];
                    Text(Body, $"[{i + 1}] {o.Client} — {o.Title}\n    Pay: ${o.LumpSum} lump (+25% in {o.DeadlineDays}d) + ${o.MonthlySla}/mo SLA\n    Site: {o.LocationHint}\n    \"{o.Brief}\"", Small);
                }
            }
            else if (s.Contracts.Active.Count == 0)
            {
                Text(Body, s.Contracts.Completed.Count >= ContractRules.Catalog.Count
                    ? "Every commercial tender in the valley is signed and live on TELO!"
                    : "No new commercial tenders right now. Grow your subscriber count and advance acts to open bigger corporate contracts.", Small);
            }
        }
        else
        {
            long sla = ContractRules.MonthlyRevenue(s);
            bool faultRebate = s.Faults.Count > 0 || s.StreetFault is not null;
            Title.Text = $"LIVE COMMERCIAL SLAs (${sla}/mo)";
            Title.AddThemeFontSizeOverride("font_size", Big);

            Text(Body, $"Commissioned: {s.Contracts.Completed.Count}/{ContractRules.Catalog.Count}   ·   Early bonuses: {s.Contracts.OnTimeBonuses}   ·   Lump earned: ${s.Contracts.TotalEarned}", Small);
            if (faultRebate && s.Contracts.Completed.Count > 0)
                Text(Body, "SLA NOTICE: Open line faults are currently trimming monthly SLA retainers by 25% — fix faults promptly!", Small).Modulate = new Color(0.68f, 0.14f, 0.14f);

            if (s.Contracts.Completed.Count == 0)
            {
                Text(Body, "No commercial leased lines commissioned yet. Sign a tender on Page 1, then visit the client's NTU cabinet to commission it!", Small);
            }
            else
            {
                foreach (var spec in ContractRules.Catalog.Where(c => s.Contracts.Completed.Contains(c.Id)))
                    Text(Body, $"✓ {spec.Client} — {spec.Title} (${spec.MonthlySla}/mo SLA)", Small);
            }
        }

        PageNumber(26);
    }

    public override bool OnKey(InputEventKey key)
    {
        if (PageNo != 0) return false;
        int idx = key.PhysicalKeycode switch
        {
            Key.Key1 or Key.Kp1 => 0,
            Key.Key2 or Key.Kp2 => 1,
            _ => -1,
        };
        if (idx < 0) return false;
        var open = ContractRules.OpenTenders(Sim.State);
        if (idx >= open.Count) return false;

        var (ok, msg) = ContractRules.Accept(Sim.State, open[idx].Id);
        Sfx.Play(ok ? "paper.slip" : "ui.click");
        Rebuild();
        OnChanged?.Invoke(msg);
        return true;
    }
}
