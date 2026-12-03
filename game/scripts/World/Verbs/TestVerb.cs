using Godot;
using Telo.Game.Audio;
using Telo.Sim.Build;
using Telo.Sim.Content;

namespace Telo.Game.World.Verbs;

/// <summary>
/// Test (HO2): clip the test set on and read it. Hold E: the set hangs on the thing and its needle swings while it works; then
/// the lamp reads green, or red when a pair was crossed in a hurry, and the sim sends you back to that one end (PIP's phone
/// says which). The reading stays lit a few seconds after you let go.
/// </summary>
public partial class TestVerb : Verb
{
    public override StepKind Kind => StepKind.Test;

    private readonly Interactable _point;
    private Node3D? _set;
    private MeshInstance3D? _needle, _lamp;
    private StandardMaterial3D? _lampMat;
    private float _reading;
    private int _step;
    private bool _live;

    public TestVerb(VerbSite site) : base(site)
    {
        _point = VerbKit.Hot("TestPoint", new Vector3(0.35f, 0.35f, 0.3f));
        AddChild(_point);
        _point.Prompt = () => WhyNot is { } why ? $"{Def.Name}: {why}" : $"{StepDef(_step).Verb}{Clip(StepDef(_step).Verb)} {Of}";
        _point.CanUse = () => _live && WhyNot is null;
        _point.HoldSeconds = () => _point.CanUse() ? HoldNow : 0f;
        _point.StartSound = () => "tool.clip";
        _point.HoldSound = () => "sw.probe";
        _point.DoneSound = () => null;   // the reading makes its own sound
        _point.OnHold = Reading;
        _point.OnUse = () =>
        {
            // a crossed pair reads red; so does a strange job's test that finds the fault (its "reads", QU1)
            bool bad = W.Prog(Def).Crossed is not null || ReadsBad(Now);
            if (!W.Done(Def, false)) return;
            Show(bad);
        };
    }

    /// <summary>What the hold does, unless the step's own words already name the tester (QU1's insulation tester, a test set rung from).</summary>
    private static string Clip(string verb) =>
        verb.Contains("test set", StringComparison.OrdinalIgnoreCase) || verb.Contains("tester", StringComparison.OrdinalIgnoreCase) ? ": hold E and read it" : ": clip the test set on and read it";

    /// <summary>A strange job's scripted reading finds something wrong ("low: …", "bad: …").</summary>
    public static bool ReadsBad(ProjectStepDef? st) => st?.Reads is { } r && (r.StartsWith("low") || r.StartsWith("bad"));

    private Vector3 At(int step) =>
        (Site.View.ModelPoint(Site.View.StageOf(step)) ?? new Vector3(0, 1.0f, Site.View.Front)) + new Vector3(0, 0, 0.06f);

    public override void Sync(int step, int click, bool live)
    {
        _step = step; _live = live;
        if (live) _point.Position = At(step);
        VerbKit.Live(_point, live);
        if (_set is not null && !live && _reading <= 0) _set.Visible = false;
    }

    public override Interactable? Next() => _live ? _point : null;

    /// <summary>The test set hung on the thing while E is held: the needle sweeps up and settles.</summary>
    private void Reading(float t)
    {
        MakeSet();
        _set!.Position = _point.Position + new Vector3(0.12f, -0.02f, 0.06f);
        _set.Visible = t > 0 || _reading > 0;
        if (t <= 0) return;
        _lampMat!.AlbedoColor = new Color(0.2f, 0.2f, 0.18f);
        _lampMat.EmissionEnabled = false;
        _needle!.Rotation = new Vector3(0, 0, Mathf.Lerp(0.9f, -0.5f, t) + 0.08f * Mathf.Sin(t * 40f) * (1 - t));
    }

    private void Show(bool bad)
    {
        MakeSet();
        _set!.Position = _point.Position + new Vector3(0.12f, -0.02f, 0.06f);   // hung where the hold put it (a click with no hold too)
        _set.Visible = true;
        _reading = 5f;
        _lampMat!.AlbedoColor = bad ? VerbKit.Bad : VerbKit.Lamp;
        _lampMat.EmissionEnabled = true;
        _lampMat.Emission = bad ? VerbKit.Bad : VerbKit.Lamp;
        _needle!.Rotation = new Vector3(0, 0, bad ? 0.7f : -0.5f);
        Sfx.Play(bad ? "sw.test.bad" : "sw.test.ok", _set.GlobalPosition);
    }

    public override void Tick(double delta)
    {
        if (_reading <= 0) return;
        _reading -= (float)delta;
        if (_reading <= 0 && _set is not null) _set.Visible = false;
    }

    /// <summary>The test set (piece.test-clip): a small black box, a needle in a window, a lamp, and two leads clipped on.</summary>
    private void MakeSet()
    {
        if (_set is not null) return;
        _set = Props.Make("piece.test-clip", () => new LowPoly().Box(Vector3.Zero, new Vector3(0.12f, 0.16f, 0.05f), VerbKit.Cable)
            .Box(new Vector3(0, 0.03f, 0.026f), new Vector3(0.09f, 0.06f, 0.002f), VerbKit.Paper)
            .Box(new Vector3(-0.07f, -0.02f, 0.02f), new Vector3(0.02f, 0.02f, 0.02f), VerbKit.Bad)
            .Box(new Vector3(-0.09f, -0.04f, 0.02f), new Vector3(0.02f, 0.02f, 0.02f), VerbKit.Cable).Instance("TestSet"));
        _needle = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.003f, 0.05f, 0.002f) }, Position = new Vector3(0, 0.01f, 0.029f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = VerbKit.Cable } };
        _lampMat = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.2f, 0.18f) };
        _lamp = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.012f, Height = 0.024f }, Position = new Vector3(0.035f, -0.05f, 0.028f), MaterialOverride = _lampMat };
        _set.AddChild(_needle);
        _set.AddChild(_lamp);
        _set.Visible = false;
        AddChild(_set);
    }
}
