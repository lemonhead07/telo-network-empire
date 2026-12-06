using Godot;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// The night (DR1, DREAMS.md §3): E on the bed and you lie down facing the window, the lamps go out, the night goes by in the
/// window (a rest of several days runs that many nights, faster, never more than five seconds), then dawn and the view is yours
/// again. The sim has already slept when it starts: this only shows it. The first sleep of each act plays its dream in the
/// middle (Dream.cs). Any key wakes you. Automated runs (--smoke, --shot, --autoplay) skip the night and never dream.
/// </summary>
public partial class GameRoot
{
    /// <summary>The hour the sky shows while the night or a dream has it (null: the game's own clock).</summary>
    private float? _nightHour;
    private bool _night, _nightSkip, _dreaming;
    private ColorRect? _nightFade;
    /// <summary>--shots=dreams: called after each step of a dream (its number), to save a picture.</summary>
    private Func<int, Task>? _afterStep;

    /// <summary>The hour by the game's clock, whatever the sky shows.</summary>
    private float ClockHour => (6f + _dayClock / DayLengthSeconds * SleepRules.Bedtime / 60f) % 24f;

    /// <summary>Tonight's dream, if it has one: marked dreamt before the sim sleeps, so the morning text carries its line.</summary>
    private DreamDef? TonightsDream()
    {
        if (!GameSettings.Dreams || GameSettings.Automated || _night) return null;
        var dream = DreamRules.Tonight(Sim.State, _content);
        if (dream is not null) Sim.Dreamt(dream);
        return dream;
    }

    /// <summary>Shows the night just slept, from <paramref name="fromHour"/> to the morning the clock now says.</summary>
    private void ShowTheNight(float fromHour, int days, DreamDef? dream)
    {
        if (GameSettings.Automated || _night) return;
        _ = TheNight(fromHour, days, dream);
    }

    private async Task TheNight(float fromHour, int days, DreamDef? dream)
    {
        _night = true; _nightSkip = false; _stepsStop = false;
        _holdClock = true;
        var bed = _town.Hq.GetNode<Node3D>("Bed");
        var room = (Node3D)bed.GetParent();
        var lamps = room.GetChildren().OfType<Light3D>().Select(l => (Light: l, Energy: l.LightEnergy)).ToList();
        var paneMat = room.GetNodeOrNull<MeshInstance3D>("WindowPane")?.MaterialOverride as StandardMaterial3D;
        var paneDay = paneMat?.Emission ?? Colors.Black;
        bool hud = _hud.Visible;
        _hud.Visible = false;
        var standAt = _player.GlobalPosition; var standFwd = _player.Forward;
        var stood = _player.Camera.GlobalTransform;
        EyeCamera();
        _clipCam.Fov = _player.Camera.Fov;
        _clipCam.GlobalTransform = stood;
        _player.SetActive(false);
        // your head on the pillow (the bed's far end, by the desk), turned towards the window
        var up = room.GlobalBasis.Y.Normalized();
        var pillow = bed.ToGlobal(new Vector3(0, 0.36f, -0.7f));
        var window = room.ToGlobal(new Vector3(RoomBuilder.W / 2 - 0.06f, 1.75f, 0.8f));
        var lie = new Transform3D(Basis.LookingAt(window - pillow, up), pillow);

        float wake = ClockHour, span = wake - fromHour;
        while (span <= 0.25f) span += 24;
        span += 24 * (days - 1);
        void NightAt(float h)
        {
            _nightHour = (h % 24 + 24) % 24;
            SyncNightLights();   // windows go out as the hours fly by; the street lamps burn till dawn
            if (paneMat is null) return;
            float hh = _nightHour.Value, day = Mathf.SmoothStep(4.6f, 6.6f, hh) * (1 - Mathf.SmoothStep(18.5f, 21f, hh));
            paneMat.Emission = new Color(0.02f, 0.03f, 0.07f).Lerp(paneDay, day);
        }
        try
        {
            NightAt(fromHour);
            await Ease(0.7f, e =>
            {
                _clipCam.GlobalTransform = stood.InterpolateWith(lie, e);
                foreach (var (l, energy) in lamps) l.LightEnergy = energy * (1 - e);
            });
            if (dream is null)
                await Ease(Mathf.Min(3f + 0.7f * (days - 1), 5f), e => NightAt(fromHour + span * e), smooth: false);
            else
            {
                // the first hours of the night, then the window dissolves into the dream
                await Ease(1.6f, e => NightAt(fromHour + 1.5f * e), smooth: false);
                await Fade(1f, 0.9f, new Color(0.10f, 0.13f, 0.24f));
                if (!_nightSkip)
                {
                    _dreaming = true;
                    // the dream ends on its card on the wall: the room is lit in the dream (softly), dark again on the pillow
                    foreach (var (l, energy) in lamps) l.LightEnergy = energy * 0.7f;
                    var play = PlayDream(dream);
                    await Fade(0f, 1.2f);
                    await play;
                    _dreaming = false;
                    await Fade(1f, 0.7f, new Color(0.10f, 0.13f, 0.24f));
                    foreach (var (l, _) in lamps) l.LightEnergy = 0;
                    _clipCam.GlobalTransform = lie;
                    NightAt(fromHour + 1.5f);
                    await Fade(0f, 0.7f);
                    await Ease(1.8f, e => NightAt(fromHour + 1.5f + (span - 1.5f) * e), smooth: false);
                }
            }
        }
        finally
        {
            // you wake: morning light, and the view sits up and is yours again
            _dreaming = false; _stepsStop = true;
            if (_nightSkip) { _clipCam.GlobalTransform = lie; await Fade(0f, 0.25f, skippable: false); }
            NightAt(wake);
            _nightHour = null;
            if (paneMat is not null) paneMat.Emission = paneDay;
            await Ease(0.6f, e =>
            {
                _clipCam.GlobalTransform = lie.InterpolateWith(stood, e);
                foreach (var (l, energy) in lamps) l.LightEnergy = energy * e;
            }, skippable: false);
            foreach (var (l, energy) in lamps) l.LightEnergy = energy;
            _player.PlaceAt(standAt, standFwd);
            _player.SetActive(true);
            _hud.Visible = hud;
            _holdClock = false;
            _stepsStop = false;
            _night = false;
        }
    }

    /// <summary>Every house's windows (<see cref="WindowLit"/>) and every street lamp, for the hour it is (or the night's hour, or a dream).</summary>
    private void SyncNightLights()
    {
        foreach (var lot in _town.Lots) if (lot.Lights is not null) lot.Lights.Visible = WindowLit(lot);
        float h = Hour;
        bool dream = _sky.Dream > 0;
        foreach (var (lit, onAt) in _town.StreetLights) lit.Visible = dream || h >= onAt || h < 6.5f;
    }

    /// <summary>
    /// A house's windows warm: someone is in and it's dark. While you sleep they go out one by one (each house has its own
    /// bedtime between ten and half past twelve); in a dream every window in town is lit, as if every house were connected.
    /// </summary>
    private bool WindowLit(LotView lot)
    {
        bool shop = lot.Lot.Kind == LotKind.Shop;   // Sol's: shut after dark, a lamp left on in the window all night
        if (_nightHour is not { } h) return Clock.Dark(Sim.State) && (shop || HomeRules.IsHome(Sim.State, _content, lot.Lot));
        if (_sky.Dream > 0 || shop) return h is >= 19f or < 6f;
        int hash = 0; foreach (char ch in lot.Lot.Id) hash = hash * 31 + ch;
        float bedtime = 22f + (hash & 0x7fffffff) % 150 / 60f;
        return h >= 20.5f && h < bedtime;   // after midnight (h < 6) every house is in bed
    }

    /// <summary>A key or a button wakes you; in a dream the mouse turns your head a little. Everything else waits for the morning.</summary>
    private bool NightInput(InputEvent e)
    {
        if (!_night) return false;
        if (e is InputEventMouseMotion m) { if (_dreaming) TurnHead(m.Relative); }
        else if (e is InputEventKey { Pressed: true, Echo: false } or InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true })
            _nightSkip = _stepsStop = true;
        GetViewport().SetInputAsHandled();
        return true;
    }

    /// <summary>Calls <paramref name="at"/> with 0..1 over the seconds (eased in and out unless <paramref name="smooth"/> is false); a key cuts it short.</summary>
    private async Task Ease(float seconds, Action<float> at, bool smooth = true, bool skippable = true)
    {
        for (float t = 0; t < seconds; t += (float)GetProcessDeltaTime())
        {
            if (skippable && _nightSkip) return;
            float k = Mathf.Clamp(t / seconds, 0, 1);
            at(smooth ? k * k * (3 - 2 * k) : k);
            await Frames(1);
        }
        at(1);
    }

    /// <summary>The whole view fades to a colour (alpha 1) or back from it (alpha 0).</summary>
    private async Task Fade(float alpha, float seconds, Color? colour = null, bool skippable = true)
    {
        if (_nightFade is null)
        {
            var layer = new CanvasLayer { Layer = 55 };
            AddChild(layer);
            _nightFade = new ColorRect { Color = new Color(0, 0, 0, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
            layer.AddChild(_nightFade);
            _nightFade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        var from = _nightFade.Color;
        var to = colour ?? from; to.A = alpha;
        if (colour is { } c && from.A < 0.01f) from = new Color(c, 0);
        await Ease(seconds, e => _nightFade.Color = from.Lerp(to, e), skippable: skippable);
        if (!skippable || !_nightSkip) _nightFade.Color = to;
        else _nightFade.Color = new Color(to, 0);
    }
}
