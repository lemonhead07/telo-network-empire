using Godot;
using Telo.Game.Audio;
using Telo.Game.World;

namespace Telo.Game.Player;

/// <summary>
/// The service van. Arcade handling: it grips the planet, slows on steep ground, and wallows if you drive into the sea.
/// Steep slopes stop it — terrain is the obstacle that roads will later solve.
/// </summary>
public partial class Van : SphereBody
{
    public const float MaxSpeed = 22f, OffRoadSpeed = 11f, ReverseSpeed = 7f, Accel = 9f, Brake = 16f, WaterSpeed = 2.2f, TurnRate = 1.7f;

    public Camera3D Camera { get; private set; } = null!;
    public Interactable Door { get; private set; } = null!;
    public bool Driven { get; private set; }
    public float Speed { get; private set; }
    private Node3D _visual = null!;
    private Node3D? _pipeTube, _shelving, _liveryDecal;
    /// <summary>GEAR1 dynamic upgrade limits (driven from GearRules in GameRoot).</summary>
    public float OffRoadLimit { get; set; } = OffRoadSpeed;
    public float FuelCap { get; set; } = 999f;
    public Action<float>? OnDistanceDriven { get; set; }
    /// <summary>Is this world position on a road or in a settlement? Off-road the van is half as fast.</summary>
    public Func<Vector3, bool> IsPaved { get; set; } = _ => true;
    public bool OnRoad { get; private set; } = true;

    public override void _Ready()
    {
        FloatDepth = 0.5f;
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 1.05f }, Position = new Vector3(0, 1.05f, 0) });
        FloorMaxAngle = Mathf.DegToRad(36);
        FloorSnapLength = 0.6f;

        _visual = Props.Make("vehicle.van", BoxVan);
        _wheels = Props.Parts(_visual, "wheel-");
        AddChild(_visual);

        // GEAR1 visual upgrade attachments (toggled via ApplyUpgrades when bought)
        if (Props.HasModel("van.pipe-tube"))
        {
            _pipeTube = Props.Make("van.pipe-tube");
            _pipeTube.Name = "PipeTube";
            _pipeTube.Position = new Vector3(-0.62f, 2.04f, 0.22f);
            _pipeTube.Visible = false;
            _visual.AddChild(_pipeTube);
        }
        if (Props.HasModel("van.shelving"))
        {
            _shelving = Props.Make("van.shelving");
            _shelving.Name = "RearShelving";
            _shelving.Position = new Vector3(0f, 0.56f, 1.55f);
            _shelving.Visible = false;
            _visual.AddChild(_shelving);
        }
        var teal = new Color(0.10f, 0.44f, 0.48f);
        var amber = new Color(0.94f, 0.64f, 0.14f);
        var liv = new Node3D { Name = "TeloLivery", Visible = false };
        liv.AddChild(new LowPoly()
            .Box(new Vector3(0, 1.02f, 0.30f), new Vector3(1.98f, 0.34f, 3.55f), teal)
            .Box(new Vector3(0, 0.80f, 0.30f), new Vector3(1.99f, 0.09f, 3.56f), amber)
            .Instance("Stripes"));
        foreach (float side in new[] { -1f, 1f })
            liv.AddChild(new Label3D
            {
                Text = "TELO NETWORKS", Position = new Vector3(side * 1.005f, 1.03f, 0.30f),
                RotationDegrees = new Vector3(0, side > 0 ? 90 : -90, 0), FontSize = 64, PixelSize = 0.0034f,
                Modulate = amber, OutlineSize = 0, Shaded = true,
            });
        _visual.AddChild(liv);
        _liveryDecal = liv;

        Camera = new Camera3D { Position = new Vector3(0, 3.6f, 8.2f), RotationDegrees = new Vector3(-12, 0, 0), Fov = 70, Near = 0.1f, Far = 60000 };
        AddChild(Camera);

        // Interaction shell on layer 2 so it never blocks movement, only the player's look ray.
        Door = new Interactable { CollisionLayer = 2, CollisionMask = 0 };
        Door.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.2f, 1.9f, 4.2f) }, Position = new Vector3(0, 1.0f, -0.25f) }); // stops short of the tailboard and roof rack
        AddChild(Door);
    }

    private List<Node3D> _wheels = new();
    private const float WheelRadius = 0.38f;

    /// <summary>The code-built placeholder, used until game/assets/models/vehicle.van.glb exists.</summary>
    private static Node3D BoxVan()
    {
        var cream = new Color(0.86f, 0.82f, 0.68f); var dark = new Color(0.12f, 0.12f, 0.13f);
        var lp = new LowPoly()
            .Box(new Vector3(0, 1.15f, 0.3f), new Vector3(1.9f, 1.5f, 3.6f), cream)                    // cargo body
            .Box(new Vector3(0, 0.95f, -1.95f), new Vector3(1.9f, 1.1f, 0.9f), cream * 0.97f)           // nose
            .Box(new Vector3(0, 1.5f, -1.52f), new Vector3(1.7f, 0.6f, 0.08f), new Color(0.25f, 0.35f, 0.42f)) // windscreen
            .Box(new Vector3(0, 0.95f, 0.3f), new Vector3(1.94f, 0.22f, 3.62f), new Color(0.72f, 0.28f, 0.16f)) // stripe
            .Box(new Vector3(0, 0.42f, -2.42f), new Vector3(1.9f, 0.18f, 0.12f), dark)                  // bumper
            .Box(new Vector3(-0.6f, 0.82f, -2.41f), new Vector3(0.3f, 0.18f, 0.06f), new Color(1f, 0.95f, 0.7f))
            .Box(new Vector3(0.6f, 0.82f, -2.41f), new Vector3(0.3f, 0.18f, 0.06f), new Color(1f, 0.95f, 0.7f))
            .Box(new Vector3(0, 2.0f, 0.3f), new Vector3(1.2f, 0.08f, 2.4f), new Color(0.5f, 0.5f, 0.52f))  // roof rack (the ladder rides here)
            .Box(new Vector3(0, 0.5f, 2.42f), new Vector3(1.8f, 0.08f, 0.66f), new Color(0.3f, 0.3f, 0.32f)); // tailboard (drum, toolbox, modem)
        foreach (var (x, z) in new[] { (-0.95f, -1.5f), (0.95f, -1.5f), (-0.95f, 1.4f), (0.95f, 1.4f) })
            lp.Box(new Vector3(x, 0.38f, z), new Vector3(0.3f, 0.76f, 0.76f), dark);
        return lp.Instance("Body");
    }

    public void SetDriven(bool driven)
    {
        if (driven == Driven) { Camera.Current = driven; return; }
        Driven = driven;
        Camera.Current = driven;
        // the engine (EA7): the starter, then idle fading in; switched off when you get out
        if (driven)
        {
            Sfx.Play("van.start", GlobalPosition + Up);
            _engine ??= Sfx.Loop("van.engine", this, db: -80);
            _engineIn = 0.9f;   // the loop comes in once the engine has caught
        }
        else
        {
            if (_engine is not null) Sfx.Play("van.stop", GlobalPosition + Up);
            _engine?.Stop(); _engine = null;
        }
    }

    private SfxLoop? _engine;
    private float _engineIn, _lastSpeed;

    /// <summary>Pitch with road speed (idle 1, about 2.6 flat out), a lift while accelerating, louder with throttle; a rumble off-road.</summary>
    private void Engine(float dt, float throttle)
    {
        if (_engine is null) return;
        if (_engineIn > 0) { _engineIn -= dt; _engine.Db = -80; return; }
        float accel = (Mathf.Abs(Speed) - Mathf.Abs(_lastSpeed)) / Mathf.Max(dt, 1e-3f);
        float revs = Mathf.Abs(Speed) / MaxSpeed;
        float target = 1f + 1.6f * revs + (accel > 0.5f ? 0.18f : 0f) + 0.12f * Mathf.Abs(throttle);
        _engine.Pitch = Mathf.Lerp(_engine.Pitch, target, Mathf.Min(1f, 4f * dt));
        _engine.Db = -4f + 4f * Mathf.Abs(throttle) + 2f * revs + (OnRoad ? 0f : 2f);
    }

    public void ApplyUpgrades(bool offRoadTyres, bool pipeTube, bool shelving, bool livery)
    {
        FloorMaxAngle = Mathf.DegToRad(offRoadTyres ? 44f : 36f);
        if (_pipeTube is not null) _pipeTube.Visible = pipeTube;
        if (_shelving is not null) _shelving.Visible = shelving;
        if (_liveryDecal is not null) _liveryDecal.Visible = livery;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        float throttle = Driven ? Input.GetAxis("move_back", "move_forward") : 0;
        float steer = Driven ? Input.GetAxis("move_right", "move_left") : 0;

        OnRoad = IsPaved(GlobalPosition);
        float maxRoad = Mathf.Min(MaxSpeed, FuelCap);
        float maxOff = Mathf.Min(OffRoadLimit, FuelCap);
        float target = throttle > 0 ? (OnRoad ? maxRoad : maxOff) * throttle : ReverseSpeed * throttle;
        if (InWater) target = Mathf.Clamp(target, -WaterSpeed, WaterSpeed);
        float rate = Mathf.Abs(target) < Mathf.Abs(Speed) || Mathf.Sign(target) != Mathf.Sign(Speed) ? Brake : Accel;
        _lastSpeed = Speed;
        Speed = Mathf.MoveToward(Speed, target, rate * dt);
        Engine(dt, throttle);

        Turn(steer * TurnRate * dt * Mathf.Clamp(Speed / 6f, -1f, 1f));
        MoveOnPlanet(Forward * Speed, delta);

        // What we actually achieved (walls and steep slopes eat speed).
        float actual = Velocity.Dot(Forward);
        if (Mathf.Abs(actual) < Mathf.Abs(Speed)) Speed = Mathf.Lerp(Speed, actual, 0.3f);
        if (Driven && Mathf.Abs(actual) > 0.4f) OnDistanceDriven?.Invoke(Mathf.Abs(actual) * dt);

        // Roll the wheels (a model's wheel-* nodes; the box van has none). Front is -Z, so forward turns them about -X.
        foreach (var w in _wheels) w.RotateObjectLocal(Vector3.Right, -Speed / WheelRadius * dt);

        // Lean the body to the ground it is on.
        var n = IsOnFloor() ? GlobalBasis.Inverse() * GetFloorNormal() : Vector3.Up;
        _visual.Quaternion = _visual.Quaternion.Slerp(new Quaternion(Vector3.Up, n.Normalized()), Mathf.Min(1, 8 * dt));
    }
}
