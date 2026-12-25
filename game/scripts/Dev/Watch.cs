using Godot;
using Telo.Game.World;
using Telo.Sim.Act;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// WATCH1, the bot as something to watch (owner, 2026-12-25: "program the autoplay a little better so I can watch it").
///   godot --path game -- --watch                 the bot plays from the start, in a window, until you close it
///   godot --path game -- --watch --from=act3     ...from further in (any autoplay flag passes through)
///   --watch-speed=2                              start at 2× (1, 2, 3 or 4; ] faster, [ slower while it plays)
/// It is the same walking player as --autoplay (Dev/Autoplay.cs: the script player's brain in the player's body), with
///   - the film camera (Dev/Film.cs), which eases after the bot's head turns instead of snapping, and a free mouse;
///   - a caption: what it is doing now, in the game's own words, and why (the line the bot is following);
///   - a strip with the date, the act, the money and the speed;
///   - a speed control: game time and physics run 1–4× together (driving at no more than 2×, where the van keeps its line);
///   - H hides the captions, and the log and snapshots go to the TELO folder's watch/ (send that folder back).
/// It reads the bot's choice and never changes it, so the script player and its checks are untouched.
/// Developer screen (Dev/): the in-world rule (D51) is for players, and this window is the owner watching the bot.
/// </summary>
public partial class GameRoot
{
    private static readonly float[] WatchSpeeds = { 1f, 2f, 3f, 4f };
    private const float MaxDriveSpeed = 2f;
    private int _watchSpeed;
    private Label? _watchDoing, _watchWhy, _watchStrip;
    private Control? _watchCaption;
    private string _watchId = "", _watchLabel = "";
    private float _watchTick;

    /// <summary>--watch: start the walking player with the film camera, the caption and the speed keys.</summary>
    private void StartWatch(string[] args)
    {
        string stamp = Time.GetDatetimeStringFromSystem().Replace(':', '-').Replace('T', '_');
        // no pictures to take without a screen (a headless check): then no folder, and the log stays on the console
        string? dir = DisplayServer.GetName() == "headless" ? null : ProjectSettings.GlobalizePath($"user://watch/{stamp}");
        var a = args.ToList();
        // play on as far as it gets (the last act is 8), for up to ten hours; close the window to stop
        if (!a.Any(x => x.StartsWith("--autoplay-until="))) a.Add("--autoplay-until=act9");
        if (!a.Any(x => x.StartsWith("--autoplay-minutes="))) a.Add("--autoplay-minutes=600");
        if (a.FirstOrDefault(x => x.StartsWith("--watch-speed=")) is { } ws && float.TryParse(ws.Split('=')[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float want))
            _watchSpeed = Math.Max(0, Array.FindLastIndex(WatchSpeeds, s => s <= want));
        StartFilm();
        BuildWatchCaption();
        AddChild(new WatchRig { Tick = WatchFrame, Pressed = WatchKey });
        ApplyWatchSpeed();
        GD.Print($"WATCH log and snapshots: {dir ?? "(none: headless)"}");
        if (!args.Any(x => x == "--autoplay" || x.StartsWith("--autoplay="))) _ = RunAutoplay(dir, a.ToArray());   // already started by --autoplay
    }

    private void BuildWatchCaption()
    {
        var layer = new CanvasLayer { Layer = 50 };
        AddChild(layer);
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(root);

        // the caption: bottom middle, like subtitles
        var box = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(0.05f, 0.06f, 0.05f, 0.62f), ContentMarginLeft = 22, ContentMarginRight = 22, ContentMarginTop = 10, ContentMarginBottom = 12, CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8 });
        box.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        box.AnchorLeft = 0.14f; box.AnchorRight = 0.86f; box.OffsetLeft = 0; box.OffsetRight = 0; box.OffsetTop = -132; box.OffsetBottom = -28;
        box.GrowVertical = Control.GrowDirection.Begin;
        root.AddChild(box);
        var lines = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        lines.AddThemeConstantOverride("separation", 2);
        box.AddChild(lines);
        _watchDoing = WatchLabel(30, new Color(1f, 0.93f, 0.62f));
        _watchWhy = WatchLabel(21, new Color(0.88f, 0.9f, 0.86f));
        lines.AddChild(_watchDoing);
        lines.AddChild(_watchWhy);
        _watchCaption = box;

        // the strip: top left, small
        _watchStrip = WatchLabel(18, new Color(0.8f, 0.95f, 0.8f));
        _watchStrip.HorizontalAlignment = HorizontalAlignment.Left;
        _watchStrip.AutowrapMode = TextServer.AutowrapMode.Off;
        _watchStrip.Position = new Vector2(18, 12);
        root.AddChild(_watchStrip);
    }

    private static Label WatchLabel(int size, Color colour)
    {
        var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", colour);
        l.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
        l.AddThemeConstantOverride("outline_size", 6);
        return l;
    }

    private void WatchFrame(float delta)
    {
        if (_watchDoing is null || Sim is null) return;
        // the van is driven at no more than 2×: at 4× its longer physics steps overshoot the turn into a destination
        double wantScale = _van.Driven ? Math.Min(WatchSpeeds[_watchSpeed], MaxDriveSpeed) : WatchSpeeds[_watchSpeed];
        if (Juice.BaseTimeScale != wantScale && Math.Abs(Engine.TimeScale - Juice.BaseTimeScale) < 0.001) { Juice.BaseTimeScale = wantScale; Engine.TimeScale = wantScale; }
        _watchTick -= delta / Math.Max(1f, (float)Engine.TimeScale);   // real seconds: the words change at reading pace at any speed
        if (_watchTick > 0) return;
        _watchTick = 0.25f;
        if (_metered is { } now && now.Id != _watchId)
        {
            _watchId = now.Id;
            _watchLabel = WatchSays(now.Id);
            _watchDoing.Text = _watchLabel;
            _watchWhy!.Text = now.Why.Length > 0 ? "because: " + now.Why : "";
        }
        var s = Sim.State;
        _watchStrip!.Text = $"WATCHING THE BOT  ·  {s.Date} {Clock.Text(s)}  ·  Act {s.ActIndex}: {_content.ActAt(s.ActIndex).Name}  ·  ${s.Cash:N0}  ·  {s.TotalSubscribers} subs\n" +
                            $"speed {WatchSpeeds[_watchSpeed]:0}×{(Juice.BaseTimeScale < WatchSpeeds[_watchSpeed] ? $" (driving at {Juice.BaseTimeScale:0}×)" : "")}   ]  faster   [  slower   H  hide words   close the window to stop" +
                            (_assists > 0 ? $"   ·   helped {_assists}×" : "");
    }

    /// <summary>What the bot is doing, in the game's own words: the action's label where the rules list it, else the id made plain.</summary>
    private string WatchSays(string id)
    {
        if (Actions.For(Sim, Me, _planet).FirstOrDefault(x => x.Id == id) is { Label.Length: > 0 } act) return act.Label;
        return id switch
        {
            "wait" => "Waiting",
            "sleep" => "Off to bed",
            "evening:mind" => "Minding the switchboard for the evening",
            _ when id.StartsWith("go:") => "Heading to " + Plain(id[3..]),
            _ when id.StartsWith("stow:") => "Putting the " + Plain(id[5..]) + " in the van",
            _ when id.StartsWith("put:") => "Putting down the " + Plain(id[4..]),
            _ => Plain(id.Replace(':', ' ')),
        };
        static string Plain(string s) => s.Replace("lot-", "").Replace('-', ' ').Replace('.', ' ');
    }

    private void WatchKey(Key k)
    {
        switch (k)
        {
            case Key.Bracketright: case Key.Equal: case Key.KpAdd:
                _watchSpeed = Math.Min(WatchSpeeds.Length - 1, _watchSpeed + 1); ApplyWatchSpeed(); break;
            case Key.Bracketleft: case Key.Minus: case Key.KpSubtract:
                _watchSpeed = Math.Max(0, _watchSpeed - 1); ApplyWatchSpeed(); break;
            case Key.H:
                if (_watchCaption is not null) _watchCaption.Visible = !_watchCaption.Visible;
                if (_watchStrip is not null) _watchStrip.Visible = _watchCaption?.Visible ?? true;
                break;
        }
        _watchTick = 0;
    }

    /// <summary>Game time and physics speed up together (Engine.TimeScale). More steps a second instead was tried and made the
    /// bot miss kit on slow frames (several steps inside one drawn frame). A hitstop (Juice) comes back to this speed, not to 1.</summary>
    private void ApplyWatchSpeed()
    {
        float s = WatchSpeeds[_watchSpeed];
        Juice.BaseTimeScale = s;
        Engine.TimeScale = s;   // physics steps stay 60 a second, each s times longer: movers sweep their moves, so nothing tunnels
        Note($"   (watch speed {s:0}×)");
    }
}
