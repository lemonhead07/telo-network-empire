using Godot;
using Telo.Game.Audio;
using Telo.Sim.Content;
using Telo.Sim.Nez;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// In-hand viewer for NezTel rivalry papers (RICH3, HeldPaper):
/// - Council Notice mode: full Borough Council pole-attachment fee notice &amp; live councillor roll-call.
/// - Leaflet mode: glossy NezTel monopoly flyer with [1] to Match their price cut straight from your hand!
/// </summary>
public partial class NezPaperView : ModalView
{
    public enum PaperKind { Council, Leaflet }

    public Simulation Sim { get; set; } = null!;
    public ContentDb Content { get; set; } = null!;
    public PaperKind Kind { get; set; }
    public Action<string>? OnChanged { get; set; }

    private const int Big = 32, Med = 25, Small = 21;

    public override void Rebuild()
    {
        Clear(Body);
        Clear(Footer);
        var s = Sim.State;
        Body.AddThemeConstantOverride("separation", 5);
        PageTotal = 1;
        PageNo = 0;

        if (Kind == PaperKind.Council)
        {
            var n = s.Campaign;
            var (against, seats) = NezMoves.Vote(s, Content);
            Title.Text = "BOROUGH COUNCIL NOTICE";
            Title.AddThemeFontSizeOverride("font_size", Big);

            Text(Body, n.PoleFee
                ? $"APPROVED LEVY: ${NezMoves.PoleFeePerMonth}/month on private telephone poles."
                : $"PROPOSED LEVY: ${NezMoves.PoleFeePerMonth}/month on private telephone poles (Vote: {s.DateOf(n.PoleVote)}).", Med)
                .Modulate = new Color(0.14f, 0.30f, 0.20f);

            Text(Body, $"Live tally: {against} of {seats} councillors currently oppose NezTel's levy.", Small);
            Text(Body, "COUNCILLOR ROLL-CALL (businesses served):", Med);
            foreach (var lot in NezMoves.Council(s, Content))
            {
                var cust = TownRules.CustomerAt(s, lot.Id);
                string stance = cust is { Live: true, Installed: true } && cust.Satisfaction >= NezMoves.CouncillorContent
                    ? "NO (backs TELO)"
                    : cust is { Live: true }
                        ? $"UNDECIDED (sat {cust.Satisfaction})"
                        : "YES (not yet on TELO)";
                Text(Body, $"• {lot.Resident,-28} — {stance}", Small);
            }
            if (seats == 0)
                Text(Body, "No council seats populated yet — connect local shops to sway future votes!", Small);
        }
        else
        {
            var cut = s.Campaign.CutTown is { } t ? Content.Project(t) : null;
            Title.Text = "NEZTEL SPECIAL OFFER";
            Title.AddThemeFontSizeOverride("font_size", Big);

            if (cut is not null)
            {
                Text(Body, $"\"${NezMoves.CutPerLine} OFF LINE RENTAL IN {cut.Reward.RegionName.ToUpperInvariant()}!\"", Med)
                    .Modulate = new Color(0.68f, 0.14f, 0.14f);
                Text(Body, s.Campaign.Matched > 0
                    ? "STATUS: You matched NezTel's price cut — holding every valley line!"
                    : "STATUS: Undercutting your rental rate! Press [1] to MATCH their cut for this town.", Small);
            }

            var oldTowns = OldTowns.RestlessTowns(s, Content).ToList();
            if (oldTowns.Count > 0)
            {
                Text(Body, "RESTLESS DIAL-UP TOWNS:", Med).Modulate = new Color(0.46f, 0.24f, 0.08f);
                foreach (var ot in oldTowns)
                    Text(Body, $"• {ot.Reward.RegionName} — NezTel leafleting until its exchange upgrade is built.", Small);
            }
            if (cut is null && oldTowns.Count == 0)
                Text(Body, "No active monopoly leaflets right now.", Small);
        }

        PageNumber(24);
    }

    public override bool OnKey(InputEventKey key)
    {
        if (!key.Pressed || key.Echo) return false;
        if (Kind == PaperKind.Leaflet && key.Keycode == Key.Key1 && NezMoves.CanMatch(Sim.State))
        {
            bool ok = NezMoves.Match(Sim.State, Content);
            Sfx.Play(ok ? "coin.chime" : "ui.no");
            OnChanged?.Invoke(ok ? "Matched NezTel's price cut — holding your subscribers!" : "Couldn't match right now.");
            Rebuild();
            return true;
        }
        return base.OnKey(key);
    }
}
