using Godot;

namespace Telo.Game.UI;

/// <summary>
/// All that is left on the glass of your eyes (IW1, D51): the crosshair dot, and a ring round it that fills while E is held on
/// something that takes time (the Yard, the ferry, the ladder, jobs still done at a door). Everything you read is on a thing
/// in the world, and PIP's words and what E does are on the phone in your hand (<see cref="PhoneView"/>).
/// The one leftover is the switchboard's hover words, under the crosshair while you lean in at it, until IW2 converts it.
/// </summary>
public partial class Hud : Control
{
    private Label _switchboard = null!;
    private float _hold;
    private bool _crosshair = true;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _switchboard = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        _switchboard.AddThemeFontOverride("font", new SystemFont { FontNames = new[] { "Courier New", "DejaVu Sans Mono", "monospace" } });
        _switchboard.AddThemeFontSizeOverride("font_size", 20);
        _switchboard.AddThemeColorOverride("font_color", new Color(0.95f, 0.9f, 0.78f));
        _switchboard.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.8f));
        _switchboard.AddThemeConstantOverride("shadow_offset_x", 2); _switchboard.AddThemeConstantOverride("shadow_offset_y", 2);
        _switchboard.AnchorLeft = 0.5f; _switchboard.AnchorRight = 0.5f; _switchboard.AnchorTop = 0.5f; _switchboard.AnchorBottom = 0.5f;
        _switchboard.OffsetLeft = -400; _switchboard.OffsetRight = 400; _switchboard.OffsetTop = 30;
        AddChild(_switchboard);
    }

    /// <summary>The switchboard's hover words (only while leaning in at it, until IW2); null or empty clears them.</summary>
    public void SetSwitchboard(string? text) => _switchboard.Text = text ?? "";

    /// <summary>How far through a hold of E (0 to 1): drawn as a ring filling round the crosshair.</summary>
    public void SetHold(float progress)
    {
        if (Mathf.IsEqualApprox(progress, _hold)) return;
        _hold = progress;
        QueueRedraw();
    }

    public void SetCrosshair(bool visible)
    {
        if (visible == _crosshair) return;
        _crosshair = visible;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var c = Size / 2;
        if (_crosshair) DrawCircle(c, 2.2f, new Color(0.95f, 0.9f, 0.78f, 0.9f));
        if (_hold <= 0.01f) return;
        const float r = 13f;
        DrawArc(c, r, 0, Mathf.Tau, 48, new Color(0, 0, 0, 0.35f), 4f, true);                                   // the track
        DrawArc(c, r, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * _hold, 48, new Color(1f, 0.82f, 0.25f, 0.95f), 3f, true);   // filled so far
    }
}
