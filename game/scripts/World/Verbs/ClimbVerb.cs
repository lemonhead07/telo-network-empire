using Godot;
using Telo.Sim.Content;

namespace Telo.Game.World.Verbs;

/// <summary>
/// Climb (HO3): the ladder against the thing, and the work at the top comes within reach. The ladder leans on the model's part
/// for the step (the dish on its mast, the steel frame, the trays); hold E on it and you go up it: you stand at its foot facing
/// it, your head rises rung by rung, the part at the top turns solid while you work, and when the hold is done you come back
/// down. One hold is one click of the step. Let go early and you climb down with nothing done (time, never progress).
/// The body stays at the foot (<see cref="Player.FirstPersonController.HeadLift"/>), so nothing can fall off anything.
/// </summary>
public partial class ClimbVerb : Verb
{
    public override StepKind Kind => StepKind.Climb;

    private const float Lean = 0.26f;      // radians off upright, about 15°
    private const float UpShare = 0.35f;  // the first third of the hold is the climb; the rest is the work at the top
    private const float EyeTop = 1.8f;    // at the top the eye is just under the ladder's top (1.62 m eye less a little)
    private readonly Interactable _ladder;
    private Node3D? _model;
    private int _step;
    private bool _live, _up;
    private float _height = 3f, _lift;
    private Vector3 _foot, _face;
    private Basis _flip = Basis.Identity;

    public ClimbVerb(VerbSite site) : base(site)
    {
        _ladder = VerbKit.Hot("Ladder", new Vector3(0.6f, 3f, 0.5f));
        AddChild(_ladder);
        _ladder.Prompt = () => WhyNot is { } why ? $"{Def.Name}: {why}" : $"{StepDef(_step).Verb}: hold E to climb the ladder and do it {Of}";
        _ladder.CanUse = () => _live && WhyNot is null;
        _ladder.HoldSeconds = () => _ladder.CanUse() ? HoldNow / (1 - UpShare) : 0f;
        _ladder.StartSound = () => "kit.ladder";
        _ladder.HoldSound = () => _lift < _height * 0.98f ? "step.metal" : "tool.screw";
        _ladder.OnHold = Climbing;
        _ladder.OnUse = () => { _up = false; W.Done(Def, false); };
    }

    public override void Sync(int step, int click, bool live)
    {
        _step = step; _live = live;
        if (live) Lay();
        if (_model is not null) _model.Visible = live;
        VerbKit.Live(_ladder, live);
        if (!live) _up = false;
    }

    public override Interactable? Next() => _live ? _ladder : null;

    /// <summary>
    /// Lean the ladder against the step's part: its foot out from the front, its top just under the part's top. A site with no
    /// model (Halden: the hall is the data centre's own) has no part to lean on, so the ladder leans out from the work spot
    /// onto whatever stands in front of it (the hall's frame), and you climb it facing that way, clear of the columns.
    /// </summary>
    private void Lay()
    {
        var box = Site.View.StageBounds(Site.View.StageOf(_step));
        _flip = box is null ? new Basis(Vector3.Up, Mathf.Pi) : Basis.Identity;
        var top = box is { } b ? new Vector3(b.GetCenter().X, Mathf.Clamp(b.End.Y - 0.4f, 2.4f, 14f), b.End.Z + 0.15f)
            : new Vector3(0, 3.5f, Site.View.Front + 1.2f);
        _height = top.Y;
        float len = _height / Mathf.Cos(Lean);
        _foot = new Vector3(top.X, 0, top.Z) + _flip * new Vector3(0, 0, _height * Mathf.Tan(Lean));
        _face = _flip * new Vector3(0, 0, -1);   // looking at the thing
        var basis = _flip * new Basis(Vector3.Right, -Lean);
        _ladder.Transform = new Transform3D(basis, _foot + basis * new Vector3(0, len / 2, 0));
        if (_ladder.GetChild<CollisionShape3D>(0).Shape is BoxShape3D shape) shape.Size = new Vector3(0.6f, len, 0.5f);
        if (_model is null || !Mathf.IsEqualApprox((float)_model.GetMeta("len", 0f), len))
        {
            _model?.QueueFree();
            _model = Ladder(len);
            _model.SetMeta("len", len);
            AddChild(_model);
        }
        _model.Transform = new Transform3D(basis, _foot);
    }

    /// <summary>
    /// The hold: the first part takes you up the ladder (snapped to its foot, looking at it), the rest is the work at the top,
    /// where the step's part fades in. Letting go (t = 0) brings you back down in <see cref="Tick"/>.
    /// </summary>
    private void Climbing(float t)
    {
        if (!_live) return;
        if (t <= 0) { _up = false; Site.View.FadeStage(Site.View.StageOf(_step), 0); return; }
        if (!_up && W.Body?.Invoke() is { } body)
        {
            _up = true;
            body.PlaceAt(ToGlobal(_foot + _flip * new Vector3(0, 0, 0.55f) + new Vector3(0, 0.05f, 0)), GlobalBasis * _face);
            body.Camera.Rotation = Vector3.Zero;
            body.HeadLean = Lean;
        }
        float climb = Mathf.Clamp(t / UpShare, 0, 1);
        _lift = (_height - EyeTop) * Mathf.SmoothStep(0, 1, climb);
        if (W.Body?.Invoke() is { } b2) b2.HeadLift = _lift;
        Site.View.FadeStage(Site.View.StageOf(_step), Mathf.Clamp((t - UpShare) / (1 - UpShare), 0, 1));
    }

    /// <summary>Not holding: back down the ladder, quicker than up.</summary>
    public override void Tick(double delta)
    {
        if (_up || _lift <= 0) return;
        _lift = Mathf.Max(0, _lift - 3.5f * (float)delta);
        if (W.Body?.Invoke() is { } body) body.HeadLift = _lift;
    }

    /// <summary>An extension ladder (piece.ladder-tall): two rails and rungs every 30 cm, foot at the origin.</summary>
    private static Node3D Ladder(float len)
    {
        var lp = new LowPoly()
            .Box(new Vector3(-0.22f, len / 2, 0), new Vector3(0.05f, len, 0.06f), VerbKit.Grey)
            .Box(new Vector3(0.22f, len / 2, 0), new Vector3(0.05f, len, 0.06f), VerbKit.Grey);
        for (float y = 0.3f; y < len - 0.1f; y += 0.3f) lp.Box(new Vector3(0, y, 0), new Vector3(0.44f, 0.03f, 0.03f), VerbKit.Grey * 0.85f);
        return lp.Instance("LadderModel");
    }
}
