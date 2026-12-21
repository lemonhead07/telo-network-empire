using Godot;
using Telo.Game.Audio;
using Telo.Sim.Content;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// In-hand weekly broadsheet: The Halden Chronicle (RICH1, HeldPaper).
/// Page 0: Masthead, date, lead headline &amp; story, optional printed TELO advert ([1] to book for $45).
/// Page 1: Town Wire, Letters to the Editor (named valley residents) &amp; Market Ticker.
/// </summary>
public partial class ChronicleView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    public ContentDb Content { get; set; } = null!;
    public Action<string>? OnChanged { get; set; }

    private const int Big = 34, Med = 27, Small = 23;

    public override void Rebuild()
    {
        Clear(Body);
        Clear(Footer);
        var s = Sim.State;
        var issue = ChronicleRules.CurrentIssue(s, Content);
        Body.AddThemeConstantOverride("separation", 6);

        PageTotal = 2;
        PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);

        if (PageNo == 0)
        {
            Title.Text = "THE HALDEN CHRONICLE";
            Title.AddThemeFontSizeOverride("font_size", Big);

            Text(Body, $"Issue #{issue.IssueNo}  ·  {issue.DateLine}  ·  {issue.Edition}", Small).Modulate = new Color(0.32f, 0.28f, 0.22f);
            Text(Body, issue.LeadHeadline, Med).Modulate = new Color(0.10f, 0.10f, 0.12f);
            Text(Body, issue.LeadBody, Small);

            if (issue.PaidAdCopy is not null)
            {
                Text(Body, "— DISPLAY ADVERTISEMENT —", Small).Modulate = new Color(0.08f, 0.34f, 0.36f);
                Text(Body, issue.PaidAdCopy, Small).Modulate = new Color(0.10f, 0.24f, 0.26f);
            }
            else if (s.ActIndex >= 1 || s.ProjectsDone.Count >= 1)
            {
                Text(Body, $"ADVERTISING DESK: Press [1] to book this week's TELO display ad (${ChronicleRules.LocalAdCost} — +2 satisfaction & +15% pitch odds).", Small)
                    .Modulate = new Color(0.50f, 0.24f, 0.08f);
            }
            else
            {
                Text(Body, "LOCAL NOTICE: Classified display advertising opens in Act 1.", Small);
            }
        }
        else
        {
            Title.Text = $"CHRONICLE #{issue.IssueNo} — WIRE & LETTERS";
            Title.AddThemeFontSizeOverride("font_size", Big);

            Text(Body, "TOWN WIRE:", Med).Modulate = new Color(0.10f, 0.20f, 0.38f);
            foreach (var w in issue.WireItems)
                Text(Body, $"• {w}", Small);

            Text(Body, "LETTERS TO THE EDITOR:", Med).Modulate = new Color(0.38f, 0.20f, 0.10f);
            foreach (var l in issue.Letters)
                Text(Body, l, Small);

            Text(Body, issue.Ticker, Small).Modulate = new Color(0.14f, 0.32f, 0.22f);
        }

        PageNumber(26);
    }

    public override bool OnKey(InputEventKey key)
    {
        if (!key.Pressed || key.Echo) return false;
        if (PageNo == 0 && key.Keycode == Key.Key1)
        {
            var res = ChronicleRules.BuyLocalAd(Sim.State);
            Sfx.Play(res.Ok ? "coin.chime" : "ui.no");
            OnChanged?.Invoke(res.Message);
            Rebuild();
            return true;
        }
        return base.OnKey(key);
    }
}
