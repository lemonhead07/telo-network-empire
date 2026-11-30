using Godot;

namespace Telo.Game.UI;

/// <summary>
/// The early-access card (DC9): a handwritten card propped against the biscuit tin on the night-shift desk, there once the
/// board is lit. Not an overlay: you pick it up and read it in your hands (IW1), the wheel turning it over. The game carries on.
/// </summary>
public partial class CardView : ModalView
{
    public override void Rebuild()
    {
        Clear(Body); Clear(Footer);
        PageTotal = 2;
        PageNo = Math.Clamp(PageNo, 0, 1);
        if (PageNo == 0)
        {
            Title.Text = "EARLY ACCESS ENDS HERE";
            Title.AddThemeFontSizeOverride("font_size", 54);
            Text(Body, "Every light on the board is on. For one night, nothing is broken.", 46);
            Text(Body, "Thank you for playing. You started alone, wiring a frame in a rented room. Tonight the whole planet's traffic runs through a building you poured the slab for.", 40);
            Text(Body, "Your network keeps running and your save carries on.", 40);
        }
        else
        {
            Title.Text = "COMING NEXT, FREE";
            Title.AddThemeFontSizeOverride("font_size", 54);
            Text(Body, "Act 6, the phone in everyone's pocket: masts on the hills, and a man in the car park with leaflets.", 38);
            Text(Body, "The rack, patched by hand; following the lights when something breaks; the pin board with its string; and Dana, Moss and the night shift.", 38);
            Text(Body, "P.S. Jory says the big switch was never wired to anything. Don't tell the council.", 36);
        }
        PageNumber(32);
    }
}
