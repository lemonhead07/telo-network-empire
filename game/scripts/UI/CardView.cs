using Godot;

namespace Telo.Game.UI;

/// <summary>
/// A handwritten card you pick up and read in your hands (IW1), the wheel turning it over; the game carries on.
/// The early-access card (DC9) propped against the biscuit tin on the night-shift desk, there once the board is lit; and the
/// demo's card (DEMO1) propped against the answering machine once Act 0's work is done. Each is a few pages of lines.
/// </summary>
public partial class CardView : ModalView
{
    /// <summary>One side of the card: its heading, then its lines (the first a little bigger).</summary>
    public sealed record Side(string Heading, params string[] Lines);

    /// <summary>The Halden night-shift milestone card (DC9, updated for Acts 6–8 complete).</summary>
    public static readonly Side[] EarlyAccess =
    {
        new("THE BOARD IS LIT",
            "Every light on the board is on. For one night, nothing is broken.",
            "You started alone, wiring a frame in a rented room. Tonight the whole planet's traffic runs through a building you poured the slab for.",
            "Take a breath on the roof — your network keeps running, and Act 6 begins right outside."),
        new("AHEAD OF YOU",
            "Act 6, the phone in everyone's pocket: masts on the hills, spectrum auctions, and a man in the car park with leaflets.",
            "Then the solar cloud on Glasspan, low-Earth orbit, and one weathered 1983 cabinet you never quite forgot.",
            "P.S. Jory says the big switch was never wired to anything. Don't tell the council."),
    };

    private readonly Side[] _sides;
    private readonly int _heading, _first, _rest;

    public CardView() : this(EarlyAccess) { }

    public CardView(Side[] sides, int heading = 54, int first = 46, int rest = 40) { _sides = sides; _heading = heading; _first = first; _rest = rest; }

    public override void Rebuild()
    {
        Clear(Body); Clear(Footer);
        PageTotal = _sides.Length;
        PageNo = Math.Clamp(PageNo, 0, _sides.Length - 1);
        var side = _sides[PageNo];
        Title.Text = side.Heading;
        Title.AddThemeFontSizeOverride("font_size", _heading);
        for (int i = 0; i < side.Lines.Length; i++) Text(Body, side.Lines[i], i == 0 && PageNo == 0 ? _first : _rest - (PageNo > 0 ? 2 : 0));
        PageNumber(32);
    }
}
