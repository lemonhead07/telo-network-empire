using Godot;
using Telo.Game.UI;
using Telo.Sim.Content;

namespace Telo.Game.World;

/// <summary>
/// A page you pick up and read in your hands (IW1, D51, the owner's Q1c): the company notebook, PIP's Almanac handset, the
/// early-access card. E on it lifts it into the lower part of your view, carried by the camera like PIP's phone, so you can
/// walk, look round and talk to people while you read, and the clock runs. The wheel turns its pages and the number keys
/// choose (<see cref="ModalView.Choice"/>). G puts it down: back where it lives if you are beside that, else at your feet,
/// where E picks it up again. Not saved: after a sleep or a load it is back where it lives.
/// </summary>
public sealed class HeldPaper
{
    public enum Where { Home, Held, Ground }

    /// <summary>The thing on the desk you press E on (its model, its collision).</summary>
    public Interactable Prop { get; }
    public WorldScreen Screen { get; }
    public ModalView View => Screen.View;
    public string Label { get; }
    public Where At { get; private set; } = Where.Home;
    public bool Held => At == Where.Held;
    /// <summary>Share of the view's height the page fills in your hands, and how far left of centre it is held (PIP's phone is on the right).</summary>
    public float Fill { get; init; } = 0.42f;
    public float Left { get; init; } = 0.27f;
    /// <summary>Within this many metres of where it lives, G puts it back there.</summary>
    public const float HomeReach = 2.5f;

    private readonly Func<InterfaceTier> _tier;
    private readonly Node3D _screenHome;
    private readonly Transform3D _screenHomeAt;
    private readonly Func<string> _prompt;
    private readonly Func<bool> _canUse;
    private readonly Action? _use;
    private Interactable? _ground;

    /// <summary>Picked up: the game hears of it (PIP's first word on it).</summary>
    public event Action<HeldPaper>? PickedUp;
    /// <summary>What E on it does when it lies on the ground: the game's own pick-up (which makes room in your hands first).</summary>
    public Action<HeldPaper>? Lift { get; set; }

    /// <param name="prop">The thing on the desk. Its prompt, can-use and use become this page's while it is where it lives.</param>
    /// <param name="screen">The page itself, drawn on the prop where it lives.</param>
    /// <param name="tier">The page's look when it is picked up (paper, terminal...).</param>
    public HeldPaper(Interactable prop, WorldScreen screen, string label, Func<InterfaceTier> tier)
    {
        Prop = prop; Screen = screen; Label = label; _tier = tier;
        _screenHome = screen.GetParent<Node3D>();
        _screenHomeAt = screen.Transform;
        _prompt = prop.Prompt; _canUse = prop.CanUse; _use = prop.OnUse;
        // where it lives, E on it is what it always was (pick it up, or a word on why not yet); anywhere else it says nothing
        prop.Prompt = () => At == Where.Home ? _prompt() : "";
        prop.CanUse = () => At == Where.Home && _canUse();
        prop.OnUse = () => { if (At == Where.Home) _use?.Invoke(); };
    }

    /// <summary>Lift it into your hands, carried by <paramref name="cam"/> and sized to its view.</summary>
    public void PickUp(Camera3D cam)
    {
        if (At == Where.Held) return;
        var from = Screen.GlobalPosition;
        SetProp(home: false);
        if (_ground is not null) _ground.CollisionLayer = 0;
        var size = cam.GetViewport().GetVisibleRect().Size;
        float aspect = size.X / Mathf.Max(1, size.Y);
        float d = Screen.FitDistance(cam.Fov, aspect, Fill);
        float halfH = d * Mathf.Tan(Mathf.DegToRad(cam.Fov) / 2), halfW = halfH * aspect;
        // the bottom half of the view, a little left of centre, tipped back a touch like a page held at reading distance
        var at = new Vector3(-Left * halfW, -halfH * (1f - Fill - 0.04f), -d);
        Screen.Reparent(cam, false);
        Screen.Transform = new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(-6)), at);
        Screen.OnTop = true;
        Screen.ShowBacking = true;
        Screen.Keys = true;
        At = Where.Held;
        View.Open(_tier());
        Telo.Game.Audio.Sfx.Play("paper.page", from);
        PickedUp?.Invoke(this);
    }

    /// <summary>
    /// G: put it down. Beside where it lives, it goes back there; anywhere else it lies at <paramref name="feet"/> (a transform
    /// whose Y is up from the ground), where E picks it up again.
    /// </summary>
    public void PutDown(Transform3D feet, Node3D world)
    {
        if (At != Where.Held) return;
        if ((feet.Origin - Prop.GlobalPosition).Length() <= HomeReach) { GoHome(); return; }
        if (_ground is null)
        {
            _ground = new Interactable { Name = Label.Replace(" ", "") + "OnGround", CollisionLayer = 2, CollisionMask = 0 };
            _ground.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.5f, 0.12f, 0.4f) }, Position = new Vector3(0, 0.05f, 0) });
            _ground.Prompt = () => $"Pick up {Label}";
            _ground.OnUse = () => { if (At == Where.Ground) Lift?.Invoke(this); };
            world.AddChild(_ground);
        }
        _ground.CollisionLayer = 2;
        _ground.GlobalTransform = feet;
        Screen.Reparent(_ground, false);
        // lying face up on the ground, its long side across your path
        Screen.Transform = new Transform3D(new Basis(Vector3.Right, -Mathf.Pi / 2), new Vector3(0, 0.015f, 0));
        Leave();
        At = Where.Ground;
        Telo.Game.Audio.Sfx.Play("kit.putdown", feet.Origin);
    }

    /// <summary>The Interactable it lies as on the ground (E picks it up: the game wires that).</summary>
    public Interactable? Ground => At == Where.Ground ? _ground : null;

    /// <summary>Back where it lives, at once (a sleep, a load, G beside its home).</summary>
    public void GoHome()
    {
        if (At == Where.Home) return;
        bool held = At == Where.Held;
        Screen.Reparent(_screenHome, false);
        Screen.Transform = _screenHomeAt;
        if (_ground is not null) _ground.CollisionLayer = 0;
        Leave();
        SetProp(home: true);
        At = Where.Home;
        if (held) Telo.Game.Audio.Sfx.Play("paper.page", Prop.GlobalPosition);
    }

    private void Leave()
    {
        Screen.OnTop = false;
        Screen.ShowBacking = false;
        Screen.Keys = false;
        Screen.Aim(null);
        if (View.IsOpen) View.Close();
    }

    /// <summary>Where it lives, the prop's model shows; away, only the page does (its cover is drawn behind it in your hands).</summary>
    private void SetProp(bool home)
    {
        foreach (var c in Prop.GetChildren())
            if (c is Node3D n && n != Screen) n.Visible = home;
    }
}
