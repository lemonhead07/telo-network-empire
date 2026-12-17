using Godot;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// HeldPaper reader for IW4 (Story Events Delivered By Things):
/// displays either Doormat Post &amp; Letters (MailMat) or Thermal Fax Slips (FaxRoll)
/// in your hands while you walk (mousewheel flips pages, G sets down).
/// </summary>
public partial class DeliveryPaperView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    public DeliveryChannel Channel { get; set; } = DeliveryChannel.MailMat;

    private const int Big = 38, Med = 32, Small = 28;

    public override void Rebuild()
    {
        Clear(Body);
        Clear(Footer);
        var s = Sim.State;
        Body.AddThemeConstantOverride("separation", 8);

        var items = EventDeliveryRules.ForChannel(s, Channel);
        PageTotal = Math.Max(1, items.Count);
        PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);

        string headerName = Channel switch
        {
            DeliveryChannel.FaxRoll   => "THERMAL FAX ROLL",
            DeliveryChannel.DeskRadio => "VALLEY FM LOG",
            _                         => "DOORMAT POST & LETTERS",
        };

        Title.Text = items.Count == 0
            ? $"{headerName} — EMPTY"
            : $"{headerName} ({PageNo + 1}/{items.Count})";
        Title.AddThemeFontSizeOverride("font_size", Big);

        if (items.Count == 0)
        {
            string emptyMsg = Channel switch
            {
                DeliveryChannel.FaxRoll =>
                    "Thermal paper roll standing by.\n\n" +
                    "Once your network is rolling, fault dispatches, crew field reports, " +
                    "and major network milestones will curl straight out of this fax machine.",
                DeliveryChannel.DeskRadio =>
                    "Valley FM & local airwaves log.\n\n" +
                    "World tech announcements, industry news, and evening storm warnings " +
                    "broadcast through your desk radio.",
                _ =>
                    "No letters on the mat yet.\n\n" +
                    "Monthly billing accounts, bank notices, subscriber thank-you letters, " +
                    "and new company charters will drop through your letterbox right here.",
            };
            Text(Body, emptyMsg, Small);
        }
        else
        {
            var note = items[PageNo];
            string dateStr = s.DateOf(note.Day).ToString();

            var head = Text(Body, note.Heading, Med);
            head.Modulate = Channel == DeliveryChannel.FaxRoll
                ? new Color(0.10f, 0.36f, 0.22f)
                : new Color(0.48f, 0.16f, 0.12f);

            Text(Body, $"Date: {dateStr}   ·   Ref #{note.Seq}", Small).Modulate = new Color(0.38f, 0.35f, 0.30f);
            Text(Body, note.Text, Med);

            string foot = Channel switch
            {
                DeliveryChannel.FaxRoll => "--- TELO FACSIMILE RX · 9600 BAUD ---   [Wheel] older slips  [G] set down",
                _ => "Delivered to 1 Main Street   ·   [Wheel] flip letters  [G] set down",
            };
            Text(Body, foot, 24).Modulate = new Color(0.44f, 0.38f, 0.28f);
        }

        PageNumber(26);
    }
}
