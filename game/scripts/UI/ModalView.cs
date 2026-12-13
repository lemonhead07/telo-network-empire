using Godot;
using Telo.Sim.Content;

namespace Telo.Game.UI;

/// <summary>Full-screen overlay with a styled sheet. Subclasses fill Body and call Rebuild() after state changes.</summary>
public abstract partial class ModalView : Control
{
    protected PanelContainer Sheet = null!;
    protected Label Title = null!;
    protected VBoxContainer Body = null!;
    protected HBoxContainer Footer = null!;

    public event Action? Closed;
    public event Action? Opened;

    /// <summary>True when this view is drawn on an object in the world (see WorldScreen) rather than over the screen.</summary>
    public bool InWorld { get; set; }
    /// <summary>The player is currently using this view.</summary>
    public bool IsOpen { get; private set; }
    /// <summary>The instrument's era (paper, terminal, database, dashboard): sets the look, and the pointer drawn on it in the world.</summary>
    public InterfaceTier Tier { get; private set; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        if (!InWorld)
        {
            var dim = new ColorRect { Color = new Color(0, 0, 0, 0.55f) };
            AddChild(dim);
            dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right" }) margin.AddThemeConstantOverride($"margin_{side}", InWorld ? 0 : 220);
        foreach (var side in new[] { "top", "bottom" }) margin.AddThemeConstantOverride($"margin_{side}", InWorld ? 0 : 70);
        AddChild(margin);
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Sheet = new PanelContainer();
        margin.AddChild(Sheet);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 10);
        Sheet.AddChild(v);
        Title = new Label();
        Title.AddThemeFontSizeOverride("font_size", 28);
        v.AddChild(Title);
        // the scrollbar's room is always kept (Reserve): a bar that came and went changed the width, the wrapped lines re-flowed,
        // and on an unlucky length (the phone's text changes with the clock) the two fed each other until Godot's message queue
        // ran out and the game crashed (found by the HO3 autoplay, 9 Jan in Acts 3 and 5)
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Reserve };
        v.AddChild(scroll);
        Body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        Body.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(Body);
        Footer = new HBoxContainer();
        Footer.AddThemeConstantOverride("separation", 10);
        v.AddChild(Footer);
        Visible = InWorld;
    }

    /// <summary>Set the look (paper, terminal, …) and redraw. Used for screens that are visible even when nobody is using them.</summary>
    public void Show(InterfaceTier tier)
    {
        Tier = tier;
        Sheet.Theme = TierStyle.For(tier);
        if (!IsOpen) Rebuild();
        World.WorldScreen.Of(this)?.MarkDirty();
    }

    public void Open(InterfaceTier tier)
    {
        Tier = tier;
        Sheet.Theme = TierStyle.For(tier);
        Visible = true;
        IsOpen = true;
        Rebuild();
        World.WorldScreen.Of(this)?.MarkDirty();
        Opened?.Invoke();
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Visible = InWorld;
        World.WorldScreen.Of(this)?.MarkDirty();
        Closed?.Invoke();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (IsOpen && !InWorld && e.IsActionPressed("cancel")) { Telo.Game.Audio.Sfx.Play("ui.back"); Close(); GetViewport().SetInputAsHandled(); }
    }

    public abstract void Rebuild();

    /// <summary>A key pressed while the player is using this view in the world. Return true if it was used. (Terminals are worked from the keyboard.)</summary>
    public virtual bool OnKey(InputEventKey key) => false;

    /// <summary>The wheel turned while this view is in the player's hands (+1 on, -1 back). Paged views turn a page.</summary>
    public virtual bool OnWheel(int dir)
    {
        if (PageTotal <= 1) return false;
        int to = Math.Clamp(PageNo + dir, 0, PageTotal - 1);
        if (to == PageNo) return true;
        PageNo = to;
        Telo.Game.Audio.Sfx.Play(Tier == InterfaceTier.Paper ? "paper.page" : "ui.move");
        Rebuild();
        return true;
    }

    /// <summary>The page showing, for views read a page at a time (paper in your hands: the wheel turns them).</summary>
    public int PageNo { get; set; }
    /// <summary>How many pages the view had at its last rebuild.</summary>
    public int PageTotal { get; protected set; } = 1;

    /// <summary>"3 / 7" at the foot of a paged view, like the number at the foot of a page.</summary>
    protected void PageNumber(int size = 26)
    {
        if (PageTotal <= 1) return;
        var l = new Label { Text = $"{PageNo + 1} / {PageTotal}", HorizontalAlignment = HorizontalAlignment.Right, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        l.AddThemeFontSizeOverride("font_size", size);
        l.Modulate = new Color(1, 1, 1, 0.6f);
        Footer.AddChild(l);
    }

    // ---- numbered choices (IW1): a line you press with its number key, or by looking at it and clicking ----------------
    private readonly Dictionary<int, (Action Do, bool Enabled)> _choices = new();
    private int _nextChoice = 1;

    /// <summary>Forget the choices of the last rebuild (call at the top of Rebuild in a view that uses <see cref="Choice"/>).</summary>
    protected void ClearChoices() { _choices.Clear(); _choiceButtons.Clear(); _nextChoice = 1; }
    private readonly Dictionary<int, Button> _choiceButtons = new();

    /// <summary>Where numbered line <paramref name="n"/> is on the screen's own pixels (to turn the crosshair onto it: checks, the bot, pictures).</summary>
    public Vector2? ChoicePoint(int n) => _choiceButtons.TryGetValue(n, out var b) && IsInstanceValid(b) ? b.GetGlobalRect().GetCenter() : null;

    /// <summary>
    /// A numbered line: "1  Recall the page". Its number key presses it, and so does a click with the pointer on it. A choice
    /// that can't be made today is greyed out and says why in its own words. <paramref name="key"/> gives it a number of its
    /// own (0 for "back"); otherwise lines are numbered 1, 2, 3 down the page.
    /// </summary>
    protected Button Choice(Container parent, string text, Action onPress, bool enabled = true, int size = 0, int key = -1)
    {
        int n = key >= 0 ? key : _nextChoice++;
        _choices[n] = (onPress, enabled);
        var b = new Button { Text = $"{n}  {text}", Disabled = !enabled, Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.None,
            AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        if (size > 0) b.AddThemeFontSizeOverride("font_size", size);
        var flat = new StyleBoxEmpty { ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 0, ContentMarginBottom = 0 };
        b.AddThemeStyleboxOverride("normal", flat);
        b.AddThemeStyleboxOverride("disabled", flat);
        b.Pressed += () => PressChoice(n);
        parent.AddChild(b);
        _choiceButtons[n] = b;
        return b;
    }

    /// <summary>Press numbered choice <paramref name="n"/>, as its key or a click would.</summary>
    public bool PressChoice(int n)
    {
        if (!_choices.TryGetValue(n, out var c) || !c.Enabled) { Telo.Game.Audio.Sfx.Play("ui.error"); return false; }
        if (ClickSound is { } click) Telo.Game.Audio.Sfx.Play(click);
        // after the key or click is dealt with: the choice may rebuild this view under the button being pressed
        Callable.From(() => { c.Do(); if (IsInsideTree()) Rebuild(); }).CallDeferred();
        return true;
    }

    /// <summary>The number keys press the numbered choices (views with choices call this from OnKey).</summary>
    protected bool ChoiceKey(InputEventKey key)
    {
        int n = Digit(key);
        if (n < 0 || _choices.Count == 0) return false;
        PressChoice(n);
        return true;
    }

    /// <summary>The number on a number key (top row or keypad), or -1.</summary>
    public static int Digit(InputEventKey key) => key.PhysicalKeycode switch
    {
        >= Godot.Key.Key0 and <= Godot.Key.Key9 => (int)(key.PhysicalKeycode - Godot.Key.Key0),
        >= Godot.Key.Kp0 and <= Godot.Key.Kp9 => (int)(key.PhysicalKeycode - Godot.Key.Kp0),
        _ => -1,
    };

    /// <summary>Esc while the player is using this view in the world. Return true if the view dealt with it (went back a page);
    /// false steps away from the screen, as Esc always has.</summary>
    public virtual bool OnCancel() => false;

    protected static void Clear(Container c)
    {
        foreach (var n in c.GetChildren()) { c.RemoveChild(n); n.QueueFree(); }
        for (Node? p = c; p is not null; p = p.GetParent())
            if (p is World.WorldScreen ws) { ws.MarkDirty(); break; }
    }

    protected Label Text(Container parent, string text, int size = 0)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        if (size > 0) l.AddThemeFontSizeOverride("font_size", size);
        parent.AddChild(l);
        return l;
    }

    /// <summary>What a button sounds like when it's pressed (EA7): a page on paper, a soft beep on a screen. Null: the view makes its own.</summary>
    protected virtual string? ClickSound => Tier == InterfaceTier.Paper ? "paper.page" : "ui.select";

    /// <param name="sound">This button's own sound instead of <see cref="ClickSound"/>.</param>
    protected Button Btn(Container parent, string text, Action onPress, bool enabled = true, string? sound = null)
    {
        var b = new Button { Text = text, Disabled = !enabled };
        if ((sound ?? ClickSound) is { } click) b.Pressed += () => Telo.Game.Audio.Sfx.Play(click);
        b.Pressed += onPress;
        parent.AddChild(b);
        return b;
    }

}
