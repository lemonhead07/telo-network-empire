using System.Text.Json.Nodes;
using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Act;
using Telo.Sim.Town;
using Telo.Sim.Build;

namespace Telo.Game;

/// <summary>
/// --clip=&lt;id&gt; (MK2): plays one clip from tools/press/clips.json the way the player sees it, then quits. Record it with
/// tools/press/make_clip.sh, which runs Godot's Movie Maker at a fixed 30 fps (frames are rendered one at a time, so the cloud's
/// slow software renderer still gives smooth video) and turns the result into an mp4.
/// A clip is a start (its act through --from, its hour) and steps, each a JSON object:
///   {"walk": place, "look": place?, "speed": m/s?, "gaze": 0..1?}  on foot along the walk map, looking where it goes (or at "look")
///   {"turn": place, "seconds": s}                                    stand and turn to look at it
///   {"wait": s}                                                       stand there
///   {"cut": place, "face": place, "air": true?}                      start somewhere else (a new shot); "air" stays off the ground
///   {"drive": place}                                                  into the van, the game's own driving view, out again
///   {"fly": place, "height": m, "seconds": s}                         the player's fly mode (F), up and over towards it
///   {"hour": h}                                                       the light at that hour (the clock is held still)
///   {"drift": place, "height": m, "look": place, "seconds": s}        float slowly to over it, looking at "look" (a dream's camera, Dream.cs)
///   {"pass": minutes, "seconds": s, "look": place?}                    the town's clock runs that many minutes in s seconds (the light,
///                                                                      the windows, people coming home), the eye turning to "look"
///   {"bot": n | action, "while": prefix?, "seconds": s?}              the bot plays, as a person does (Dev/Autoplay.cs's Do): n of its own
///                                                                      choices, or that action (an id, or the first ready one starting so);
///                                                                      then on while its choice starts with "while". The clock runs; the
///                                                                      steady film camera (Dev/Film.cs) eases after the body's own eye;
///                                                                      "beat": s waits after each action (0.8).
/// A clip's "setup" puts the game at its moment first (ClipSetup): frame (the first customer's card waiting at the frame),
/// evening (callers ringing at the board), ticket (a slip on the rail and Jory at the door).
/// --clip-phone frames it for a 1080x1920 phone video (make_clip.sh PHONE=1): a wider eye, the title wrapped.
/// Places: a lot id, proj:&lt;project&gt;, room, switchboard, rack, board, van, vanside, door:&lt;lot&gt;, in:&lt;lot&gt; (the front room, door
/// opened), hero:&lt;project&gt;[:lift] (the site itself), site:&lt;site&gt;:&lt;east&gt;:&lt;south&gt;[:lift], dc:&lt;x&gt;:&lt;y&gt;:&lt;z&gt; (the data centre's
/// own frame), front:&lt;board|switchboard|rack&gt;:&lt;m&gt; (standing m metres in front of it), pole:&lt;n&gt;[:lift] (the farm pole line's nth pole; -1 the last), quay:&lt;land&gt;[:boat | :x:y:z] (a ferry jetty), card:&lt;project&gt;[:m] (its card on the memory wall; with m, the feet
/// that put your eyes m in front of it). The eye is the player's: 1.62 m up, the player's field of view, a footstep every stride.
/// </summary>
public partial class GameRoot
{
    private Camera3D _clipCam = null!;
    private Vector3 _clipFeet, _clipLook;
    private float _clipBob, _clipStride, _clipHeight;
    private Label? _clipTitle;
    private List<Label3D> _captions = new();

    private const float Eye = 1.62f;
    /// <summary>A clip's bot step is playing: presses wait for the film camera's eye, and each action gets a beat after it.</summary>
    private bool _clipBotOn;
    private static readonly bool ClipPhone = OS.GetCmdlineUserArgs().Contains("--clip-phone");

    /// <summary>The eye's field of view: a phone's tall frame keeps its height, so it is opened up to show as much of the side.</summary>
    private static float ClipFov(float fov) => ClipPhone ? Mathf.Min(fov * 1.3f, 100f) : fov;

    private async Task PlayClip(string id)
    {
        if (id.StartsWith("dream:")) { await PlayDreamClip(id["dream:".Length..]); return; }
        string file = ProjectSettings.GlobalizePath("res://../tools/press/clips.json");
        var clip = JsonNode.Parse(System.IO.File.ReadAllText(file))!.AsArray().FirstOrDefault(c => (string?)c!["id"] == id)?.AsObject();
        if (clip is null) { GD.PrintErr($"--clip={id}: no such clip in {file}"); GetTree().Quit(1); return; }
        // the age it shows: the world you'd have built by then (DevStart.cs), unless --from was given on the command line
        if ((string?)clip["from"] is { Length: > 0 } from && !OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--from="))) StartFrom(from);
        if ((string?)clip["setup"] is { Length: > 0 } setup) ClipSetup(setup);
        Input.MouseMode = Input.MouseModeEnum.Visible;   // stray mouse motion must not turn the player
        _hud.Visible = false;
        await Physics(30);   // roads, jetties, every building's collision
        _walkMap ??= new WalkMap(GetWorld3D().DirectSpaceState, new Godot.Collections.Array<Rid> { _van.GetRid(), _player.GetRid() }, _player.SeaRadius);
        _holdClock = true;
        if (clip["hour"] is { } h) At((float)h);
        EyeCamera();
        _player.SetActive(false);
        _clipFeet = Ground(_player.GlobalPosition, _player.GlobalPosition.Length());
        _clipHeight = _clipFeet.Length();
        _clipLook = _player.Forward;
        FindCaptions();
        // the floating captions (project names, the ▼ and ! over a place, a walker's name) are leaving the game (D51, IW3): clips
        // show the world without them. Signboards and nameplates are things in the world, and stay. The game shows some of them
        // again in its own frame update, so they are put away just before each frame is drawn.
        RenderingServer.FramePreDraw += () => { foreach (var c in _captions) if (IsInstanceValid(c)) c.Visible = false; };
        PlaceEye();
        await Frames(20);   // let the lights, shadows and the world settle before the first frame that counts
        GD.Print($"CLIP START frame={Engine.GetFramesDrawn()}");
        // --clip-no-title: the long video letters its own titles (tools/press/edit_film.py)
        if ((string?)clip["title"] is { Length: > 0 } title && !OS.GetCmdlineUserArgs().Contains("--clip-no-title")) ShowTitle(title);

        await RunSteps(clip["steps"]!.AsArray());
        await ClipTurn(null, 0.6f);
        GD.Print($"CLIP END frame={Engine.GetFramesDrawn()}");
        GetTree().Quit();
    }

    /// <summary>
    /// --clip=dream:&lt;id&gt; (DR1): a dream from content/dreams.json, as it plays the night it's dreamt (Dream.cs), for
    /// make_clip.sh. It starts in its own act (as --from=act&lt;n&gt;) unless --from is given.
    /// </summary>
    private async Task PlayDreamClip(string id)
    {
        if (DreamById(id) is not { } dream) { GD.PrintErr($"--clip=dream:{id}: no such dream in dreams.json"); GetTree().Quit(1); return; }
        if (DreamAct(dream) is > 0 and var act && !OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--from="))) StartFrom($"act{act}");
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _hud.Visible = false;
        await Physics(30);
        _holdClock = true;
        EyeCamera();
        _player.SetActive(false);
        _clipFeet = Ground(_player.GlobalPosition, _player.GlobalPosition.Length());
        _clipHeight = _clipFeet.Length();
        _clipLook = _player.Forward;
        _nightHour = (float)dream.Hour;
        PlaceEye();
        await Frames(20);
        GD.Print($"CLIP START frame={Engine.GetFramesDrawn()}");
        await PlayDream(dream);
        GD.Print($"CLIP END frame={Engine.GetFramesDrawn()}");
        GetTree().Quit();
    }

    // ---- the eye ----------------------------------------------------------------------------------------------------

    /// <summary>Put the camera at the eye over <see cref="_clipFeet"/>, looking along <see cref="_clipLook"/>; the body goes with it.</summary>
    private void PlaceEye()
    {
        var up = _clipFeet.Normalized();
        var eye = _clipFeet + up * (Eye + _clipBob);
        var look = _clipLook;
        // never straight up or down (LookAt would fail, and nobody looks that way)
        float pitch = Mathf.Asin(Mathf.Clamp(look.Dot(up), -0.85f, 0.85f));
        var flat = look - up * look.Dot(up);
        if (flat.LengthSquared() < 1e-6f) flat = up.Cross(Vector3.Right);
        look = flat.Normalized() * Mathf.Cos(pitch) + up * Mathf.Sin(pitch);
        // in a dream the mouse turns your head a little (Dream.cs); a clip leaves it straight
        if (_headYaw != 0 || _headPitch != 0)
        {
            var side = look.Cross(up).Normalized();
            look = look.Rotated(up, -_headYaw).Rotated(side, _headPitch).Normalized();
        }
        _clipCam.LookAtFromPosition(eye, eye + look, up);
        _player.GlobalPosition = _clipFeet;   // hearing, doors and the houses follow where you are
    }

    private void FindCaptions() => _captions = GetTree().Root.FindChildren("*", "Label3D", true, false).OfType<Label3D>()
        .Where(l => l.Billboard != BaseMaterial3D.BillboardModeEnum.Disabled).ToList();

    /// <summary>Turn the eye a little towards <paramref name="want"/> (a direction), as a person's head does: quickly at first, then settling.</summary>
    private void TurnEye(Vector3 want, float rate, float dt)
    {
        if (want.LengthSquared() < 1e-6f) return;
        _clipLook = _clipLook.Normalized().Slerp(want.Normalized(), 1 - Mathf.Exp(-rate * dt)).Normalized();
    }

    /// <summary>The ground under a point, looking down from a little above the height the feet were at (indoors: the floor, not the roof).</summary>
    private Vector3 Ground(Vector3 p, float feetH)
    {
        var up = p.Normalized();
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(up * (feetH + 1.1f), up * (feetH - 4f), 1,
            new Godot.Collections.Array<Rid> { _van.GetRid(), _player.GetRid() }));
        return hit.Count > 0 ? hit["position"].AsVector3() : up * feetH;
    }

    /// <summary>The ground under a point anywhere from 60 m below to 80 m above it.</summary>
    private Vector3 GroundFar(Vector3 at)
    {
        var u = at.Normalized();
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(at + u * 80, at - u * 60, 1,
            new Godot.Collections.Array<Rid> { _van.GetRid(), _player.GetRid() }));
        return hit.Count > 0 ? hit["position"].AsVector3() : at;
    }

    private float Dt => (float)GetProcessDeltaTime();

    // ---- steps --------------------------------------------------------------------------------------------------------

    private async Task ClipWalk(Vector3 target, Vector3? look, float speed, float gaze)
    {
        var route = _walkMap!.Route(_clipFeet, target, 0.9f);
        if (route is null) GD.Print($"CLIP no way on foot to {target}; straight there");
        var path = Rounded(new List<Vector3> { _clipFeet }.Concat(route ?? new List<Vector3> { target }).ToList(), 1.2f);
        float len = 0; for (int i = 1; i < path.Count; i++) len += path[i - 1].DistanceTo(path[i]);
        float s = 0, v = 0, phase = 0;
        while (s < len - 0.02f && !_stepsStop)
        {
            float dt = Dt;
            float want = Mathf.Min(speed, Mathf.Sqrt(2 * 1.2f * (len - s)) + 0.1f);
            v = Mathf.MoveToward(v, want, 1.8f * dt);
            s = Mathf.Min(len, s + v * dt);
            var p = Along(path, s);
            var ahead = Along(path, s + 3.5f);
            // the feet follow the real ground (steps, ramps, hills), smoothed so the eye doesn't jolt
            var g = Ground(p, _clipHeight);
            _clipHeight = Mathf.Lerp(_clipHeight, g.Length(), 1 - Mathf.Exp(-10 * dt));
            _clipFeet = g.Normalized() * _clipHeight;
            var up = _clipFeet.Normalized();
            var travel = ahead - p; travel -= up * travel.Dot(up);
            var lookDir = travel.LengthSquared() > 0.01f ? travel.Normalized() - up * 0.035f : _clipLook;
            if (look is { } at)
            {
                var toward = (at - (_clipFeet + up * Eye)).Normalized();
                lookDir = lookDir.Normalized().Slerp(toward, Mathf.Clamp(gaze, 0, 1));
            }
            TurnEye(lookDir, 2.6f, dt);
            // a stride every 0.75 m: the eye dips a little and a footstep sounds
            phase += v * dt / 0.75f * Mathf.Pi;
            _clipBob = -0.022f * Mathf.Abs(Mathf.Sin(phase)) * Mathf.Clamp(v / 1.2f, 0, 1);
            _clipStride += v * dt;
            if (_clipStride > 0.75f) { _clipStride = 0; Sfx.Play(GroundSound(_clipFeet), _clipFeet, db: -8, pitch: phase % 2 < 1 ? 0.97f : 1.03f); }
            PlaceEye();
            await Frames(1);
        }
        _clipBob = 0;
    }

    private async Task ClipTurn(Vector3? at, float seconds)
    {
        for (float t = 0; t < seconds && !_stepsStop; t += Dt)
        {
            var up = _clipFeet.Normalized();
            if (at is { } a) TurnEye(a - (_clipFeet + up * Eye), 2.0f, Dt);
            PlaceEye();
            await Frames(1);
        }
    }

    private void ClipCut(Vector3 at, Vector3? face, bool air = false)
    {
        _clipFeet = air ? at : Ground(at, at.Length());   // "air": true leaves the eye up there (a drift or a fly starts from it)
        _clipHeight = _clipFeet.Length();
        if (_clipHeight < _player.SeaRadius) GD.Print($"CLIP WARNING: a cut starts {_player.SeaRadius - _clipHeight:0.0} m under the sea");
        var up = _clipFeet.Normalized();
        if (face is { } f) _clipLook = (f - (_clipFeet + up * Eye)).Normalized();
        FindCaptions();
        PlaceEye();
    }

    private async Task ClipDrive(string place)
    {
        // round to the driver's side, in, and away: the game's own view from behind the van
        var door = _van.GlobalPosition - _van.GlobalBasis.X * 2.2f;
        await ClipWalk(door, _van.GlobalPosition, 1.6f, 0.8f);
        _player.SetActive(true);
        _player.PlaceAt(_clipFeet + _clipFeet.Normalized() * 0.2f, _van.Forward);
        EnterVan();
        await Seconds(0.6f);
        await Drive(ParkOf(place) ?? ClipPlace(place));
        await Seconds(0.5f);
        ExitVan();
        await Physics(15);
        _player.SetActive(false);
        _clipFeet = Ground(_player.GlobalPosition, _player.GlobalPosition.Length());
        _clipHeight = _clipFeet.Length();
        _clipLook = _van.Forward;
        _clipCam.Current = true;
        FindCaptions();
        PlaceEye();
    }

    private async Task ClipFly(Vector3 toward, float height, float seconds)
    {
        var start = _clipFeet;
        var up0 = start.Normalized();
        var over = (toward - start); over -= up0 * over.Dot(up0);
        var end = start + over * 0.6f;
        for (float t = 0; t < seconds && !_stepsStop; t += Dt)
        {
            float k = t / seconds, e = k * k * (3 - 2 * k);
            var flat = start.Lerp(end, e);
            var up = flat.Normalized();
            _clipFeet = up * (start.Length() + height * Mathf.Sqrt(e));
            var dir = (toward - (_clipFeet + up * Eye)).Normalized();
            TurnEye(dir, 1.6f, Dt);
            PlaceEye();
            await Frames(1);
        }
    }

    // ---- places and paths ------------------------------------------------------------------------------------------

    private Vector3 ClipPlace(string place)
    {
        var p = place.Split(':');
        float F(int i, float or) => p.Length > i && float.TryParse(p[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x) ? x : or;
        LotView Lot(string lotId) => _town.Lots.First(v => v.Lot.Id == lotId);
        switch (p[0])
        {
            case "room": return WorldOf(Places.Room);
            case "switchboard": return _switch.GlobalPosition;
            case "rack": return _rack.GlobalPosition;
            case "board": return _terminal.GlobalPosition;
            case "van": return _van.GlobalPosition + _van.Up * 1.2f;
            case "vanside": return _van.GlobalPosition - _van.GlobalBasis.X * 2.4f;   // where you stand to get in
            case "door": return Lot(p[1]).Door.GlobalPosition;
            case "in":
                {
                    var lot = Lot(p[1]);
                    _devDoorsOpen.Add(lot.Lot.Id);
                    OpenDoor(lot, true);
                    _walkMap?.Forget();
                    return lot.Body.ToGlobal(new Vector3(0, TownBuilder.HouseFloor + 0.1f, 0.5f));
                }
            case "hero":
                {
                    var view = _projects[p[1]];
                    return view.GlobalPosition + view.GlobalPosition.Normalized() * F(2, 2f);
                }
            case "site":
                {
                    var site = _planet.SiteById(p[1])!;
                    var at = TownBuilder.Place(_planet, site, F(2, 0), F(3, 0), 0, 0).Origin;
                    return GroundFar(at) + at.Normalized() * F(4, 0);
                }
            case "card":
                {
                    // its card on the memory wall (DR1); card:<project>:<m> is where your feet would be to have your eyes that far in front of it
                    var card = _wall.CardAt(p[1]) ?? _wall.GlobalPosition;
                    if (p.Length < 3) return card;
                    var up = card.Normalized();
                    return card + _wall.GlobalBasis.Z.Normalized() * F(2, 0.7f) - up * Eye;
                }
            case "front":
                {
                    // front:<board|switchboard|rack>:<m> where your feet go to stand m metres in front of it, on the floor
                    Node3D thing = p[1] switch { "switchboard" => _switch, "rack" => _rack, _ => _terminal };
                    var at = thing.GlobalPosition + thing.GlobalBasis.Z.Normalized() * F(2, 1.2f);
                    return Ground(at, at.Length());
                }
            case "pole":
                {
                    // pole:<n>[:lift] the farm pole line's nth pole (negative counts from the farm end)
                    var sites = LineRules.PoleSites(_planet, _lines[0].Premise);
                    int n = (int)F(1, 0); if (n < 0) n += sites.Count;
                    var at = PlanetBuilder.ToGodot(sites[Math.Clamp(n, 0, sites.Count - 1)]) * (float)_planet.RadiusM;
                    return GroundFar(at) + at.Normalized() * F(2, 0);
                }
            case "dc": return _dc!.ToGlobal(new Vector3(F(1, 0), F(2, 1.5f), F(3, 0)));
            case "quay":
                {
                    // quay:<land> where you walk on (and step off), quay:<land>:boat the ferry, quay:<land>:x:y:z the jetty's own frame
                    var q = _quayViews.First(v => v.Quay.Land == p[1]);
                    if (p.Length >= 5) return q.Node.ToGlobal(new Vector3(F(2, 0), F(3, 0), F(4, 0)));
                    return p.Length > 2 && p[2] == "boat" ? q.Boat.GlobalPosition + q.Boat.GlobalPosition.Normalized() * 2.5f : q.Arrive;
                }
            default: return WorldOf(place);
        }
    }

    /// <summary>The route's corners joined by straight lines, each corner rounded off (at most <paramref name="r"/> metres), as points every 0.1 m.</summary>
    private static List<Vector3> Rounded(List<Vector3> pts, float r)
    {
        var outPts = new List<Vector3> { pts[0] };
        for (int i = 1; i < pts.Count; i++)
        {
            var a = pts[i - 1]; var b = pts[i];
            if (i == pts.Count - 1) { Line(outPts, outPts[^1], b); break; }
            var c = pts[i + 1];
            float ra = Mathf.Min(r, a.DistanceTo(b) * 0.45f), rc = Mathf.Min(r, b.DistanceTo(c) * 0.45f), rr = Mathf.Min(ra, rc);
            var p0 = b + (a - b).Normalized() * rr;
            var p1 = b + (c - b).Normalized() * rr;
            Line(outPts, outPts[^1], p0);
            for (int k = 1; k <= 8; k++) { float t = k / 8f; outPts.Add(p0.Lerp(b, t).Lerp(b.Lerp(p1, t), t)); }
        }
        return outPts;

        static void Line(List<Vector3> o, Vector3 from, Vector3 to)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(from.DistanceTo(to) / 0.1f));
            for (int k = 1; k <= n; k++) o.Add(from.Lerp(to, (float)k / n));
        }
    }

    private static Vector3 Along(List<Vector3> path, float s)
    {
        for (int i = 1; i < path.Count; i++)
        {
            float d = path[i - 1].DistanceTo(path[i]);
            if (s <= d) return path[i - 1].Lerp(path[i], d > 0 ? s / d : 0);
            s -= d;
        }
        return path[^1];
    }

    /// <summary>A line of words at the start of a clip (what age this is), fading in and out over its first five seconds.</summary>
    private void ShowTitle(string text)
    {
        var layer = new CanvasLayer { Layer = 60 };
        AddChild(layer);
        _clipTitle = new Label { Text = text, Modulate = new Color(1, 1, 1, 0) };
        _clipTitle.AddThemeFontSizeOverride("font_size", 42);
        _clipTitle.AddThemeColorOverride("font_color", new Color(0.98f, 0.95f, 0.86f));
        _clipTitle.AddThemeColorOverride("font_outline_color", new Color(0.08f, 0.07f, 0.06f, 0.85f));
        _clipTitle.AddThemeConstantOverride("outline_size", 12);
        layer.AddChild(_clipTitle);
        var screen = GetViewport().GetVisibleRect().Size;
        _clipTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _clipTitle.VerticalAlignment = VerticalAlignment.Bottom;
        _clipTitle.Position = new Vector2(64, screen.Y - (ClipPhone ? 520 : 320));
        _clipTitle.Size = new Vector2(screen.X - 128, 200);
        var tw = CreateTween();
        tw.TweenProperty(_clipTitle, "modulate:a", 1f, 0.8f).SetDelay(0.3f);
        tw.TweenProperty(_clipTitle, "modulate:a", 0f, 1.0f).SetDelay(3.4f);
    }

    /// <summary>The game's own day runs on, quickly: the sim a minute at a time, the sky with it, the eye turning to <paramref name="look"/>.</summary>
    private async Task ClipPass(float minutes, float seconds, Vector3? look)
    {
        int from = Sim.State.Minute;
        for (float t = 0; t < seconds && !_stepsStop; t += Dt)
        {
            int want = from + (int)(minutes * Mathf.Clamp(t / seconds, 0, 1));
            while (Sim.State.Minute < want) Sim.AdvanceMinutes(1);
            At(Clock.DayStartsAtHour + (Sim.State.Minute + (minutes * t / seconds) % 1) / 60f);
            if (look is { } at) TurnEye(at - (_clipFeet + _clipFeet.Normalized() * Eye), 1.4f, Dt);
            PlaceEye();
            await Frames(1);
        }
        RefreshViews();
    }

    // ---- the bot's own hands (MK2) -----------------------------------------------------------------------------------

    /// <summary>Put the game at a clip's moment (its "setup"), the way the god keys do: nothing here is a rule.</summary>
    private void ClipSetup(string setup)
    {
        var s = Sim.State;
        switch (setup)
        {
            case "frame":
                // the first hour up to the frame: the first customer's house done, their card waiting in the clip
                for (int i = 0; i < 12 && Onboarding.Current(s, _content) < OnboardingStep.Frame; i++) Sim.GodNextStage(_planet);
                break;
            case "ticket":
                // a slip on the rail for Jory, who waits at the door from six on a working day
                if (Telo.Sim.Work.StaffRules.Tickets(s, _content).Count == 0 && Telo.Sim.Town.TownRules.Prospects(s, _content).FirstOrDefault() is { } lot)
                    Telo.Sim.Town.TownRules.SignUp(s, lot);
                break;
            case "evening":
                // the evening at the board (EV1): run on to the first callers ringing; the room has four lines in (as it does by Act 1)
                Telo.Sim.Net.BoardRules.Home(s).LinesIn = Math.Max(4, Telo.Sim.Net.BoardRules.Home(s).LinesIn);
                s.Evening = new Telo.Sim.Net.EveningState();
                s.Minute = Telo.Sim.Net.EveningBoard.Start - 1;
                for (int i = 0; i < 90 && !Telo.Sim.Net.EveningBoard.RingingNow(s).Skip(2).Any(); i++) Sim.AdvanceMinutes(1);
                At(Clock.DayStartsAtHour + s.Minute / 60f);
                break;
            default: GD.PrintErr($"CLIP: no setup called {setup}"); break;
        }
        RefreshViews();
        SyncProjects();
        _switch.Sync();
        GD.Print($"CLIP SETUP {setup}: {Sim.State.Date} {Clock.Text(Sim.State)} step={Onboarding.Current(s, _content)}");
    }

    /// <summary>
    /// The bot plays inside a clip (see the header): the body stands where the eye was and works as a person does, the clock
    /// runs, and the film camera follows its eye with a steady hand; afterwards the clip's eye carries on from where that left off.
    /// </summary>
    private async Task ClipBot(JsonObject step)
    {
        var up = _clipFeet.Normalized();
        var flat = _clipLook - up * _clipLook.Dot(up);
        _player.SetActive(true);
        _player.PlaceAt(_clipFeet + up * 0.05f, flat.LengthSquared() > 1e-4f ? flat.Normalized() : _player.Forward);
        _player.Camera.Transform = new Transform3D(Basis.Identity, new Vector3(0, Eye, 0));
        await Physics(4);
        if (_film is null) StartFilm();
        _filmOn = true;
        _film!.GlobalTransform = _clipCam.GlobalTransform;
        _film.MakeCurrent();
        bool held = _holdClock;
        _holdClock = false;
        _clipBotOn = true;
        float beat = step["beat"] is { } bt ? (float)bt : 0.8f;
        Me.OnSiteOverride = KitInWorkArea;
        _walkMap ??= new WalkMap(GetWorld3D().DirectSpaceState, new Godot.Collections.Array<Rid> { _van.GetRid(), _player.GetRid() }, _player.SeaRadius);

        var want = step["bot"]!;
        string? keepOn = (string?)step["while"];
        int count = want.GetValueKind() == System.Text.Json.JsonValueKind.Number ? (int)want : 0;
        string? first = count == 0 ? (string)want! : null;
        float limit = step["seconds"] is { } sec ? (float)sec : 120f;
        ulong t0 = Time.GetTicksMsec();
        double v0 = _filmSeconds;
        for (int n = 0; n < 40 && !_stepsStop; n++)
        {
            if (_filmSeconds - v0 > limit) break;
            SyncActor();
            string id;
            if (n == 0 && first is not null)
            {
                var ready = Actions.For(Sim, Me, _planet).Where(a => a.Ready).Select(a => a.Id).ToList();
                id = ready.FirstOrDefault(a => a == first) ?? ready.FirstOrDefault(a => a.StartsWith(first)) ?? first;
            }
            else
            {
                // n of the bot's own choices, then (or straight away) on while its choice still starts with "while"
                id = Bot.Choose(Sim, Me, _planet).ActionId;
                bool counted = count > 0 && n < count;
                if (!counted && (keepOn is null || !id.StartsWith(keepOn))) break;
            }
            GD.Print($"CLIP BOT {id} ({Sim.State.Date} {Clock.Text(Sim.State)})");
            await Do(id);
            RefreshViews();
            await Seconds(beat);   // let it be seen before the next thing
        }
        GD.Print($"CLIP BOT done after {(Time.GetTicksMsec() - t0) / 1000f:0} s, {_filmSeconds - v0:0.0} s of video");
        await Seconds(0.6f);

        // the clip's eye carries on from the film camera
        _filmOn = false;
        _clipBotOn = false;
        _holdClock = held;
        _clipFeet = Ground(_player.GlobalPosition, _player.GlobalPosition.Length());
        _clipHeight = _clipFeet.Length();
        _clipLook = -_film.GlobalBasis.Z;
        _player.SetActive(false);
        _clipCam.Current = true;
        FindCaptions();
        PlaceEye();
    }
}
