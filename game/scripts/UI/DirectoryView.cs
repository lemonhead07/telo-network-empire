using Godot;
using Telo.Sim.Content;

namespace Telo.Game.UI;

/// <summary>
/// The directory (LK1): the credits, set as a page of the 1983 phone book. Who made the game, then the people who chipped in
/// (Ko-fi members and early buyers, D60), each a name with a dotted leader to what stands where the number would be
/// (game/content/directory.json). Overleaf, the small print: the engine's licence and its parts' notices, which a shipped
/// game must carry. Shown on the title letter (paper) or PIP's handset. Turned with the arrow keys or the buttons; 0 or Esc back.
/// </summary>
public partial class DirectoryView : ModalView
{
    private readonly DirectoryDef _dir;
    private int _page;
    private const int Pages = 2;

    public DirectoryView(DirectoryDef dir) => _dir = dir;

    /// <summary>Which page is showing: 0 the listings, 1 the small print.</summary>
    public int PageIndex { get => _page; set { _page = Math.Clamp(value, 0, Pages - 1); if (Body is not null) Rebuild(); } }

    private Color Fg => Sheet.Theme?.GetColor("font_color", "Label") ?? Colors.White;
    private Color Accent => Sheet.Theme is { } t ? TierStyle.Accent(t) : Colors.Orange;

    public override void Rebuild()
    {
        Clear(Body); Clear(Footer);
        Title.Text = "TELEPHONE DIRECTORY     TELO AND DISTRICT     1983";
        Title.AddThemeFontSizeOverride("font_size", 30);
        if (_page == 0) Listings(); else SmallPrint();

        var prev = Btn(Footer, "◀ Listings", () => Turn(-1), _page > 0);
        var next = Btn(Footer, "Small print ▶", () => Turn(+1), _page < Pages - 1);
        foreach (var b in new[] { prev, next }) { b.AddThemeFontSizeOverride("font_size", 22); b.FocusMode = FocusModeEnum.None; }
        var folio = new Label { Text = $"page {_page + 1} of {Pages}", SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Modulate = new Color(1, 1, 1, 0.6f) };
        folio.AddThemeFontSizeOverride("font_size", 20);
        Footer.AddChild(folio);
        var back = Btn(Footer, "Back", Close);
        back.AddThemeFontSizeOverride("font_size", 22); back.FocusMode = FocusModeEnum.None;
    }

    private void Listings()
    {
        Text(Body, "Listings as supplied. Alphabetical, more or less. Errors to the exchange, in writing.", 19).Modulate = new Color(1, 1, 1, 0.7f);
        Section("WHO MADE IT");
        foreach (var l in _dir.Makers) Entry(Body, l, 25);
        Section("WITH THANKS TO");
        if (_dir.Supporters.Count == 0)
        {
            Text(Body, "(This page is still being typed. Lines are kept for the people who chip in.)", 21).Modulate = new Color(1, 1, 1, 0.65f);
            return;
        }
        // the phone book's two columns once there are enough names to need them
        int cols = _dir.Supporters.Count > 8 ? 2 : 1;
        var grid = new GridContainer { Columns = cols, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 40);
        grid.AddThemeConstantOverride("v_separation", 2);
        Body.AddChild(grid);
        foreach (var l in _dir.Supporters) Entry(grid, l, cols == 2 ? 20 : 23);
    }

    private void Section(string heading)
    {
        Body.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6) });
        var h = Text(Body, heading, 24);
        h.AddThemeColorOverride("font_color", Accent);
        var rule = new ColorRect { Color = new Color(Fg, 0.5f), CustomMinimumSize = new Vector2(0, 2), MouseFilter = MouseFilterEnum.Ignore };
        Body.AddChild(rule);
    }

    /// <summary>A listing: the name, a dotted leader, and the line where the number would be.</summary>
    private static void Entry(Container parent, DirectoryLine l, int size)
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 6);
        parent.AddChild(row);
        var name = new Label { Text = l.Name, MouseFilter = MouseFilterEnum.Ignore };
        name.AddThemeFontSizeOverride("font_size", size);
        row.AddChild(name);
        var dots = new Label { Text = new string('.', 160), ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(40, 0), Modulate = new Color(1, 1, 1, 0.5f), MouseFilter = MouseFilterEnum.Ignore };
        dots.AddThemeFontSizeOverride("font_size", size);
        row.AddChild(dots);
        var line = new Label { Text = l.Line, MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeFontSizeOverride("font_size", size);
        row.AddChild(line);
    }

    private void SmallPrint()
    {
        Text(Body, "SMALL PRINT", 24).AddThemeColorOverride("font_color", Accent);
        Text(Body, "This game is made with the Godot Engine (godotengine.org/license):", 18);
        // the licence's paragraphs, run on at the page's width (its own line breaks are for an 80-column file)
        string licence = string.Join("\n\n", Engine.GetLicenseText().Trim().Split("\n\n").Select(p => string.Join(" ", p.Split('\n').Select(l => l.Trim()))));
        Text(Body, licence, 15).Modulate = new Color(1, 1, 1, 0.85f);
        Text(Body, "Portions of this software are copyright © The FreeType Project (www.freetype.org). All rights reserved.\n"
            + "The engine also carries ENet (copyright © Lee Salzman, MIT licence) and Mbed TLS (Apache licence 2.0); "
            + "their full notices are in the engine's COPYRIGHT.txt.", 14).Modulate = new Color(1, 1, 1, 0.85f);
        Text(Body, "No real telephone company was harmed. Every company and product in the game is made up.", 18).Modulate = new Color(1, 1, 1, 0.7f);
    }

    private void Turn(int d)
    {
        int was = _page;
        _page = Math.Clamp(_page + d, 0, Pages - 1);
        if (_page != was) Telo.Game.Audio.Sfx.Play("paper.page");
        Rebuild();
    }

    /// <summary>Its buttons turn pages (Turn makes the sound) or close the book.</summary>
    protected override string? ClickSound => null;

    public override bool OnKey(InputEventKey key)
    {
        switch (key.PhysicalKeycode)
        {
            case Key.Left or Key.A or Key.Up or Key.W or Key.Pageup or Key.Key1 or Key.Kp1: Turn(-1); return true;
            case Key.Right or Key.D or Key.Down or Key.S or Key.Pagedown or Key.Space or Key.Key2 or Key.Kp2: Turn(+1); return true;
            case Key.Enter or Key.KpEnter: if (_page < Pages - 1) Turn(+1); else Close(); return true;
            case Key.Key0 or Key.Kp0 or Key.Backspace: Telo.Game.Audio.Sfx.Play("ui.back"); Close(); return true;
        }
        return false;
    }

    /// <summary>Off a world screen (an overlay), keys come here instead of through WorldScreen.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (IsOpen && !InWorld && e is InputEventKey { Pressed: true, Echo: false } k && k.PhysicalKeycode != Key.Escape && OnKey(k)) { GetViewport().SetInputAsHandled(); return; }
        base._UnhandledInput(e);
    }
}
