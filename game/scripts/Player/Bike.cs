using Godot;
using Telo.Game.Audio;
using Telo.Game.World;

namespace Telo.Game.Player;

/// <summary>
/// Second-hand BMX / Push-Bike (GEAR1, Pillar 2): early-game personal wheels parked outside your door.
/// Faster and nimbler than walking (11.5 m/s paved, 8.5 m/s off-road), leans into turns, rolls both wheels,
/// and rings a crisp brass bell on Space / R.
/// </summary>
public partial class Bike : SphereBody
{
    public const float MaxSpeed = 11.5f, OffRoadSpeed = 8.5f, ReverseSpeed = 2.8f, Accel = 11f, Brake = 18f, TurnRate = 2.4f;
    private const float WheelRadius = 0.34f;

    public Camera3D Camera { get; private set; } = null!;
    public Interactable Frame { get; private set; } = null!;
    public bool Ridden { get; private set; }
    public float Speed { get; private set; }
    public Func<Vector3, bool> IsPaved { get; set; } = _ => true;
    public bool OnRoad { get; private set; } = true;

    private Node3D _visual = null!;
    private List<Node3D> _wheels = new();
    private float _lean;

    public override void _Ready()
    {
        FloatDepth = 0.35f;
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.55f }, Position = new Vector3(0, 0.55f, 0) });
        FloorMaxAngle = Mathf.DegToRad(48);
        FloorSnapLength = 0.45f;

        _visual = Props.Make("vehicle.bike", FallbackBike);
        _wheels = Props.Parts(_visual, "wheel-");
        AddChild(_visual);

        Camera = new Camera3D { Position = new Vector3(0, 1.72f, 2.55f), RotationDegrees = new Vector3(-11, 0, 0), Fov = 74, Near = 0.08f, Far = 60000 };
        AddChild(Camera);

        Frame = new Interactable { Name = "BikeFrame", CollisionLayer = 2, CollisionMask = 0 };
        Frame.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.9f, 1.25f, 1.9f) }, Position = new Vector3(0, 0.65f, 0) });
        AddChild(Frame);
    }

    private static Node3D FallbackBike()
    {
        var red = new Color(0.76f, 0.16f, 0.14f);
        var dark = new Color(0.12f, 0.12f, 0.13f);
        return new LowPoly()
            .Box(new Vector3(0, 0.65f, 0), new Vector3(0.12f, 0.42f, 1.1f), red)
            .Box(new Vector3(0, 0.34f, -0.54f), new Vector3(0.10f, 0.68f, 0.68f), dark)
            .Box(new Vector3(0, 0.34f, 0.54f), new Vector3(0.10f, 0.68f, 0.68f), dark)
            .Box(new Vector3(0, 1.02f, -0.42f), new Vector3(0.60f, 0.06f, 0.06f), new Color(0.78f, 0.8f, 0.82f))
            .Instance("BikeFallback");
    }

    public void SetRidden(bool ridden)
    {
        if (ridden == Ridden) { Camera.Current = ridden; return; }
        Ridden = ridden;
        Camera.Current = ridden;
        if (ridden) Sfx.Play("ui.click", GlobalPosition + Up, db: -2, pitch: 1.4f);
        else Speed = 0;
    }

    public void RingBell() => Sfx.Play("phone.ring", GlobalPosition + Up, db: -4, pitch: 1.95f);

    public override void _PhysicsProcess(double delta)
    {
        if (!Visible) return;
        float dt = (float)delta;
        float throttle = Ridden ? Input.GetAxis("move_back", "move_forward") : 0;
        float steer = Ridden ? Input.GetAxis("move_right", "move_left") : 0;
        if (Ridden && (Input.IsActionJustPressed("jump") || Input.IsActionJustPressed("alt_use"))) RingBell();

        OnRoad = IsPaved(GlobalPosition);
        float target = throttle > 0 ? (OnRoad ? MaxSpeed : OffRoadSpeed) * throttle : ReverseSpeed * throttle;
        if (InWater) target = Mathf.Clamp(target, -1.6f, 1.6f);
        float rate = Mathf.Abs(target) < Mathf.Abs(Speed) || Mathf.Sign(target) != Mathf.Sign(Speed) ? Brake : Accel;
        Speed = Mathf.MoveToward(Speed, target, rate * dt);

        Turn(steer * TurnRate * dt * Mathf.Clamp(Speed / 3.5f, -1f, 1f));
        MoveOnPlanet(Forward * Speed, delta);

        float actual = Velocity.Dot(Forward);
        if (Mathf.Abs(actual) < Mathf.Abs(Speed)) Speed = Mathf.Lerp(Speed, actual, 0.35f);

        foreach (var w in _wheels) w.RotateObjectLocal(Vector3.Right, -Speed / WheelRadius * dt);

        // Lean the frame gracefully into corners
        float targetLean = Ridden ? steer * Mathf.Clamp(Speed / MaxSpeed, 0f, 1f) * 0.24f : 0.14f; // slight kickstand lean when parked
        _lean = Mathf.Lerp(_lean, targetLean, Mathf.Min(1f, 8f * dt));
        var n = IsOnFloor() ? GlobalBasis.Inverse() * GetFloorNormal() : Vector3.Up;
        var groundTilt = new Quaternion(Vector3.Up, n.Normalized());
        _visual.Quaternion = _visual.Quaternion.Slerp(groundTilt * new Quaternion(Vector3.Forward, _lean), Mathf.Min(1f, 10f * dt));
    }
}
