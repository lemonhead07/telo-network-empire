using System.Text.Json.Nodes;
using Godot;
using Telo.Game.Audio;
using Telo.Sim.Content;
using Telo.Sim.Save;

namespace Telo.Game;

/// <summary>
/// The step player clips and dreams share (DR1, DREAMS.md §6): a list of steps in the clip format (Dev/Clips.cs) played through
/// the player's eye, and a dream around it (the act's work shown finished, one ghost of what's next, the dream light, the pad).
/// The dream has the camera while you sleep (D75, rule 7's second exception): the mouse turns your head up to 20°, any key
/// wakes you (TheNight.cs), and nothing is written on the screen.
/// </summary>
public partial class GameRoot
{
    /// <summary>Set to cut the steps short (a key woke you): each step's loop looks at it.</summary>
    private bool _stepsStop;
    /// <summary>How far the mouse has turned your head off the dream's own way (radians, each within ±20°).</summary>
    private float _headYaw, _headPitch;
    private const float HeadTurn = 20f * Mathf.Pi / 180f;
    /// <summary>A dream's sites are showing (finished, or as its ghost): the game's own refresh leaves them be.</summary>
    private bool _dreamShown;

    /// <summary>The steps, one after another, until they end or <see cref="_stepsStop"/> is set.</summary>
    private async Task RunSteps(JsonArray steps)
    {
        foreach (var node in steps)
        {
            if (_stepsStop) break;
            var step = node!.AsObject();
            string? Str(string k) => (string?)step[k];
            float Num(string k, float or) => step[k] is { } v ? (float)v : or;
            if (Str("walk") is { } w) await ClipWalk(ClipPlace(w), Str("look") is { } lk ? ClipPlace(lk) : null, Num("speed", 1.6f), Num("gaze", 0.55f));
            else if (Str("turn") is { } t) await ClipTurn(ClipPlace(t), Num("seconds", 2.5f));
            else if (step["wait"] is { } wt) await ClipTurn(null, (float)wt);
            else if (Str("cut") is { } c) ClipCut(ClipPlace(c), Str("face") is { } f ? ClipPlace(f) : null, step["air"] is not null);
            else if (Str("drive") is { } d) await ClipDrive(d);
            else if (Str("fly") is { } fl) await ClipFly(ClipPlace(fl), Num("height", 120), Num("seconds", 12));
            else if (Str("drift") is { } dr) await ClipDrift(ClipPlace(dr), Num("height", 6), Str("look") is { } lk2 ? ClipPlace(lk2) : null, Num("seconds", 6));
            else if (step["hour"] is { } hr) { At((float)hr); await Frames(2); }
            else if (step["bot"] is not null) await ClipBot(step);
            else if (step["pass"] is { } pass) await ClipPass((float)pass, Num("seconds", 8), Str("look") is { } lk3 ? ClipPlace(lk3) : null);
            if (_afterStep is { } after) await after(steps.IndexOf(node));
        }
    }

    /// <summary>Float slowly from where the eye is to <paramref name="height"/> metres over a place, easing in and out, looking at <paramref name="look"/>.</summary>
    private async Task ClipDrift(Vector3 to, float height, Vector3? look, float seconds)
    {
        var d0 = _clipFeet.Normalized(); float r0 = _clipFeet.Length();
        var d1 = to.Normalized(); float r1 = to.Length() + height;
        for (float t = 0; t < seconds && !_stepsStop; t += Dt)
        {
            float k = Mathf.Clamp(t / seconds, 0, 1), e = k * k * (3 - 2 * k);
            var before = _clipFeet;
            _clipFeet = d0.Slerp(d1, e) * Mathf.Lerp(r0, r1, e);
            var up = _clipFeet.Normalized();
            var want = look is { } at ? at - (_clipFeet + up * Eye) : _clipFeet - before;
            TurnEye(want, 1.1f, Dt);
            PlaceEye();
            await Frames(1);
        }
    }

    /// <summary>The camera clips and dreams look through (made once; the player's own camera is put back after).</summary>
    private void EyeCamera()
    {
        if (_clipCam is null || !IsInstanceValid(_clipCam)) { _clipCam = new Camera3D { Fov = ClipFov(72), Near = 0.08f, Far = 60000 }; AddChild(_clipCam); }
        _clipCam.Current = true;
    }

    /// <summary>The floating captions are hidden just before every frame is drawn (the game shows some again in its own update).</summary>
    private void HideCaptions() { foreach (var c in _captions) if (IsInstanceValid(c)) c.Visible = false; }

    private DreamDef? DreamById(string id) => _content.Dreams.FirstOrDefault(d => d.Id == id);

    /// <summary>The act a dream belongs to: its own act, or the act of the project it follows.</summary>
    private int DreamAct(DreamDef d) => _content.Acts.Select((a, i) => (a, i)).FirstOrDefault(x => x.a.Id == d.When) is { a: not null } hit
        ? hit.i : _content.Project(d.When)?.Act ?? 0;

    /// <summary>
    /// A dream from its first step to its last: its sites shown finished (and its ghost), the dream light and the pad, the
    /// captions hidden; everything put back as it was afterwards, whether it played to the end or a key woke you.
    /// </summary>
    private async Task PlayDream(DreamDef d)
    {
        _nightHour = (float)d.Hour;
        DreamSites(d, true);
        FindCaptions();
        RenderingServer.FramePreDraw += HideCaptions;
        var pad = Sfx.Loop("dream.pad", db: -4);
        var steps = new JsonArray(d.Steps.Select(e => JsonNode.Parse(e.GetRawText())).ToArray());
        try
        {
            await RunSteps(steps);
            if (!_stepsStop) await ClipTurn(_wall.CardAt(d.Card ?? ""), 1.2f);   // it rests on the card a moment, square to it
            if (!_stepsStop && _afterStep is { } after) await after(steps.Count);   // --shots=dreams: the resting picture
        }
        finally
        {
            RenderingServer.FramePreDraw -= HideCaptions;
            pad.Stop();
            DreamSites(d, false);
            foreach (var c in _captions) if (IsInstanceValid(c)) c.Visible = true;
            _headYaw = _headPitch = 0;
        }
    }

    /// <summary>The dream's sites finished (and its ghost see-through), or put back as the game has them.</summary>
    private void DreamSites(DreamDef d, bool on)
    {
        _sky.Dream = on ? 1 : 0;
        foreach (var lot in _town.Lots) if (lot.Lights is not null) lot.Lights.Visible = WindowLit(lot);   // lit (or back) at once
        if (on)
        {
            _dreamShown = true;
            foreach (var id in d.Built) if (_projects.TryGetValue(id, out var v)) v.Dream(ghost: false);
            foreach (var id in d.Ghost) if (_projects.TryGetValue(id, out var v)) v.Dream(ghost: true);
            // Halden's hall shows its own stages (DataCentre.cs): from a copy of the game with the dream's projects built
            var hall = d.Built.Concat(d.Ghost).Where(id => _content.Project(id)?.Site == "halden").ToList();
            if (_dc is not null && hall.Count > 0)
            {
                var dreamt = SaveCodec.FromJson(SaveCodec.ToJson(Sim.State), _content);
                foreach (var id in hall) dreamt.ProjectsDone.Add(id);
                _dc.Sync(dreamt);
            }
            return;
        }
        foreach (var v in _projects.Values) v.Undream();
        _dreamShown = false;
        SyncProjects();   // every site as it stands, Halden's hall included
    }

    /// <summary>
    /// --shots=dreams [--dream=&lt;id&gt;,...]: every dream played through (in whatever act --from gives; its sites are shown by the
    /// dream itself), a picture at the end of each step: x-&lt;dream&gt;-&lt;step&gt;.png.
    /// </summary>
    private async Task DreamShots(string path)
    {
        var only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--dream="))?["--dream=".Length..].Split(',');
        _ignoreHours = false;
        _hud.Visible = false;
        _player.SetActive(false);
        EyeCamera();
        _clipFeet = _player.GlobalPosition; _clipHeight = _clipFeet.Length(); _clipLook = _player.Forward;
        foreach (var d in _content.Dreams.Where(d => only is null || only.Contains(d.Id)))
        {
            _afterStep = async n => { await Frames(6); GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", $"-{d.Id}-{n}.png")); };
            await PlayDream(d);
            GD.Print($"DREAM {d.Id} shot");
        }
        _afterStep = null;
    }

    /// <summary>--shots=night: lie down at ten, pictures through the night (x-night-0.png ... ), as the bed shows it (TheNight.cs).</summary>
    private async Task NightShots(string path)
    {
        _ignoreHours = false;
        var bed = _town.Hq.GetNode<Node3D>("Bed");
        _player.PlaceAt(bed.GlobalPosition + bed.GlobalBasis.X * 0.9f + _player.Up * 0.3f, -bed.GlobalBasis.X);
        _player.SetActive(true);
        At(22f);
        await Frames(10);
        Sim.Sleep(); _minuteFrac = 0;
        var night = TheNight(22f, 1, null);
        // by the night's own hours (the cloud's slow frames run the night slower than the wall clock)
        Func<float, bool>[] when = { h => h > 22.2f, h => h is > 0.5f and < 12f, h => h is > 3f and < 12f, h => h is > 5.2f and < 12f };
        for (int i = 0; i < when.Length && !night.IsCompleted; i++)
        {
            while (!night.IsCompleted && !(_nightHour is { } h && when[i](h))) await Frames(1);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", $"-night-{i}.png"));
        }
        await night;
        await Frames(6);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-night-woke.png"));
    }

    /// <summary>The mouse turns your head a little in a dream (within 20° of where the dream looks).</summary>
    private void TurnHead(Vector2 relative)
    {
        float k = GameSettings.MouseSensitivity;
        _headYaw = Mathf.Clamp(_headYaw + relative.X * k, -HeadTurn, HeadTurn);
        _headPitch = Mathf.Clamp(_headPitch - relative.Y * k, -HeadTurn, HeadTurn);
    }
}
