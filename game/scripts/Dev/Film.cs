using Godot;

namespace Telo.Game;

/// <summary>
/// --film (MK2, with --autoplay): film the bot playing, for the long gameplay video. A camera of its own follows the eye the game
/// is showing (the player's, or the van's from behind) the way a steady hand would: it eases into the bot's sudden turns instead
/// of snapping. A jump of more than 12 m (the fast runs putting the world where the rules are) is a cut. While a screen or the
/// switchboard is open it sits right on the player's eye, because their mouse clicks are read through the camera on show.
/// The phone in your hand goes with the film camera, so it stays in its corner. The floating captions are hidden as in the clips
/// (D51: they are leaving the game). Every line the bot logs is printed again as "FILM frame=N ..." so an edit can find each job
/// in the recording (tools/press/make_film.sh).
/// </summary>
public partial class GameRoot
{
    private Camera3D? _film;
    private Camera3D? _filmSource;
    private int _filmSeen;
    private float _filmCaptionTick;
    private Transform3D _phoneLocal, _phoneSet;
    private double _filmSeconds, _filmMinutes = double.MaxValue;
    /// <summary>The film camera is on: all through a --film run, and during a clip's bot steps (Dev/Clips.cs).</summary>
    private bool _filmOn;

    /// <summary>--film-minutes=N: the run stops once the video is N minutes long (wall-clock minutes vary with the machine's load).</summary>
    private bool FilmFull => _film is not null && _filmSeconds > _filmMinutes * 60;

    private void StartFilm()
    {
        _filmOn = true;
        _film = new Camera3D { Fov = 72, Near = 0.08f, Far = 60000 };
        AddChild(_film);
        var rig = new FilmRig { Tick = FilmFrame };
        AddChild(rig);
        Input.MouseMode = Input.MouseModeEnum.Visible;   // the window may sit on someone's desktop: don't grab their mouse
        _phoneLocal = _phoneSet = _phone.Transform;
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--film-minutes=")) is { } fm) _filmMinutes = double.Parse(fm.Split('=')[1], System.Globalization.CultureInfo.InvariantCulture);
        // captions off, as in the clips; the game shows some again in its own frame update, so they are put away just before drawing
        RenderingServer.FramePreDraw += () => { foreach (var c in _captions) if (IsInstanceValid(c)) c.Visible = false; };
    }

    private void FilmFrame(float delta)
    {
        if (_film is null || !IsInstanceValid(_film) || !_filmOn) return;
        _filmSeconds += delta;   // under Movie Maker every frame is exactly 1/30 s of video
        var shown = GetViewport().GetCamera3D();
        if (shown is not null && shown != _film) _filmSource = shown;   // the game switched eyes (on foot, the van)
        var src = _filmSource is not null && IsInstanceValid(_filmSource) ? _filmSource : _player.Camera;
        float dt = Mathf.Clamp(delta, 1f / 240, 0.1f);
        var want = src.GlobalTransform;
        var have = _film.GlobalTransform;
        // the switchboard is aimed through the player's own eye, so a clip's bot steps ease after it there too (Dev/Clips.cs)
        bool open = AnyScreenOpen || (_switch.InUse && !_clipBotOn);
        float rp = open ? 25f : 14f;    // position: close behind
        float rr = open ? 25f : 4.5f;   // turning: eased, like a head
        if (have.Origin.DistanceTo(want.Origin) > 12f) _film.GlobalTransform = want;   // a cut
        else
        {
            var pos = have.Origin.Lerp(want.Origin, 1 - Mathf.Exp(-rp * dt));
            var rot = have.Basis.GetRotationQuaternion().Slerp(want.Basis.GetRotationQuaternion(), 1 - Mathf.Exp(-rr * dt));
            _film.GlobalTransform = new Transform3D(new Basis(rot), pos);
        }
        _film.Fov = ClipFov(src.Fov);
        if (!_film.Current) _film.MakeCurrent();

        // the phone hangs off the game's eye; draw it off the film's, where the game put it (it may raise or lower it meanwhile)
        if (_phone.GetParent() is Camera3D)
        {
            if (!_phone.Transform.IsEqualApprox(_phoneSet)) _phoneLocal = _phone.Transform;
            _phone.GlobalTransform = _film.GlobalTransform * _phoneLocal;
            _phoneSet = _phone.Transform;
        }

        _filmCaptionTick -= dt;
        if (_filmCaptionTick <= 0) { _filmCaptionTick = 2f; FindCaptions(); }
        _hud.SetCrosshair(false);

        // the bot's log, with the frame it happened on
        while (_filmSeen < _autoLog.Count) GD.Print($"FILM frame={Engine.GetFramesDrawn()} {_autoLog[_filmSeen++]}");
    }
}
