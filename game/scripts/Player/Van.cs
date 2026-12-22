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
    /// <summary>AUDIO2: ambient radio dial glow inside the cabin (set by RadioStation).</summary>
    public void SetRadioDial(bool on, Color col)
    {
        if (_radioGlow is null || _radioMat is null) return;
        _radioGlow.Visible = on;
        _radioMat.AlbedoColor = col;
        _radioMat.Emission = col;
        if (_radioLight is not null) { _radioLight.Visible = on; _radioLight.LightColor = col; }
    }
    /// <summary>JUICE1: headlight warmth multiplier (0 off, 1 dusk/night).</summary>
    public void SetHeadlights(float level)
    {
        if (_headLight is not null) _headLight.LightEnergy = level * 3.0f;
    }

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

        // Diegetic dashboard radio dial glow (AUDIO2 — zero floating UI)
        _radioMat = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.72f, 0.22f), EmissionEnabled = true, Emission = new Color(1f, 0.72f, 0.22f), EmissionEnergyMultiplier = 2.6f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        _radioGlow = new MeshInstance3D { Name = "VanRadioDial", Mesh = new BoxMesh { Size = new Vector3(0.28f, 0.045f, 0.03f) }, MaterialOverride = _radioMat, Position = new Vector3(0.0f, 1.38f, -1.56f), Visible = false };
        _visual.AddChild(_radioGlow);
        _radioLight = new OmniLight3D { Position = new Vector3(0.0f, 1.38f, -1.35f), LightColor = new Color(1f, 0.72f, 0.22f), LightEnergy = 0.85f, OmniRange = 1.8f, Visible = false };
        _visual.AddChild(_radioLight);

        // Diegetic dashboard odometer & fuel strip beside the radio dial (RICH1 — zero floating UI)
        _odoLabel = new Label3D
        {
            Name = "VanDashOdo",
            Text = "000.0 km  F 100%",
            Position = new Vector3(-0.34f, 1.38f, -1.56f),
            FontSize = 24,
            PixelSize = 0.0014f,
            Modulate = new Color(0.76f, 0.96f, 0.78f),
            OutlineSize = 0,
            DoubleSided = false,
            Shaded = false,
        };
        _visual.AddChild(_odoLabel);

        // Warm headlight glow for dusk/night driving (JUICE1)
        _headLight = new OmniLight3D { Position = new Vector3(0f, 0.9f, -2.9f), LightColor = new Color(1.0f, 0.90f, 0.66f), LightEnergy = 0f, OmniRange = 11f };
        _visual.AddChild(_headLight);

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
            Sfx.Play("van.start.beefy", GlobalPosition + Up);
            _engine ??= Sfx.Loop("van.engine", this, db: -80);
            _engineIn = 0.9f;   // the loop comes in once the engine has caught
            // Chunky startup exhaust cough & body bounce
            Juice.DustPuff(GlobalPosition + GlobalBasis.Z * 2.5f + GlobalBasis.X * -0.55f + Up * 0.35f, 0.75f, 5, new Color(0.68f, 0.68f, 0.70f, 0.55f), GlobalBasis.Z * 1.4f);
            Juice.PopScale(_visual, 1.045f, 0.22f);
            Juice.PunchShake(0.055f, 0.16f);
        }
        else
        {
            if (_engine is not null) Sfx.Play("van.stop", GlobalPosition + Up);
            _engine?.Stop(); _engine = null;
        }
    }

    private SfxLoop? _engine;
    private float _engineIn, _lastSpeed;
    private float _exhaustTimer, _dustTimer, _splashTimer, _pitchSquat, _rollLean, _bumpY, _bumpVel;
    private bool _wasFast;
    private MeshInstance3D? _radioGlow;
    private StandardMaterial3D? _radioMat;
    private OmniLight3D? _radioLight, _headLight;
    private Label3D? _odoLabel;

    /// <summary>RICH1: update the cabin dashboard odometer &amp; fuel readout (tints amber/red below 20% fuel).</summary>
    public void SetDashReadout(float odoKm, float fuelPct)
    {
        if (_odoLabel is null) return;
        _odoLabel.Text = $"{odoKm:000.0} km  F {fuelPct:0}%";
        _odoLabel.Modulate = fuelPct < 20f
            ? new Color(1.0f, 0.36f, 0.24f)
            : new Color(0.76f, 0.96f, 0.78f);
    }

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

        // JUICE1: body pitch/roll squat on accel/brake/turn + suspension bump bounce
        float accelNow = (Speed - _lastSpeed) / Mathf.Max(dt, 1e-3f);
        float targetPitch = Mathf.Clamp(-accelNow * 0.0085f, -0.075f, 0.075f);
        float targetRoll = Mathf.Clamp(steer * Mathf.Abs(Speed) * 0.0042f, -0.075f, 0.075f);
        _pitchSquat = Mathf.Lerp(_pitchSquat, targetPitch, Mathf.Min(1f, 7f * dt));
        _rollLean = Mathf.Lerp(_rollLean, targetRoll, Mathf.Min(1f, 7f * dt));
        if (!OnRoad && Mathf.Abs(Speed) > 3.5f && IsOnFloor())
            _bumpVel += (float)(Math.Sin(Time.GetTicksMsec() * 0.023) * 0.45f * (Mathf.Abs(Speed) / MaxSpeed));
        _bumpVel -= _bumpY * 42f * dt;
        _bumpVel *= Mathf.Max(0f, 1f - 8f * dt);
        _bumpY = Mathf.Clamp(_bumpY + _bumpVel * dt, -0.10f, 0.12f);

        // Lean the body to the ground it is on + squat/roll/suspension.
        var n = IsOnFloor() ? GlobalBasis.Inverse() * GetFloorNormal() : Vector3.Up;
        var terrainTilt = new Quaternion(Vector3.Up, n.Normalized());
        var feelTilt = Quaternion.FromEuler(new Vector3(_pitchSquat, 0f, _rollLean));
        _visual.Quaternion = _visual.Quaternion.Slerp(terrainTilt * feelTilt, Mathf.Min(1, 8 * dt));
        _visual.Position = new Vector3(0f, _bumpY, 0f);

        // JUICE1: exhaust puffs, off-road gravel/dust plumes, water spray & speed FOV push
        float absSpd = Mathf.Abs(actual);
        if (Driven)
        {
            _exhaustTimer -= dt;
            float exEvery = Mathf.Abs(throttle) > 0.2f ? 0.08f : 0.34f;
            if (_exhaustTimer <= 0f)
            {
                _exhaustTimer = exEvery;
                var tail = GlobalPosition + GlobalBasis.Z * 2.45f + GlobalBasis.X * -0.58f + Up * 0.34f;
                float exScale = Mathf.Abs(throttle) > 0.2f ? 0.58f : 0.34f;
                Juice.DustPuff(tail, exScale, 1, new Color(0.76f, 0.76f, 0.78f, 0.42f), GlobalBasis.Z * 1.4f + Up * 0.45f);
            }

            if (InWater && absSpd > 0.8f)
            {
                _splashTimer -= dt;
                if (_splashTimer <= 0f)
                {
                    _splashTimer = 0.09f;
                    foreach (float sx in new[] { -0.95f, 0.95f })
                        Juice.WaterSpray(GlobalPosition + GlobalBasis.X * sx + Up * 0.35f, GlobalBasis.X * sx * 0.8f + Up * 0.9f, 2);
                }
            }
            else if (!OnRoad && absSpd > 2.2f && IsOnFloor())
            {
                _dustTimer -= dt;
                if (_dustTimer <= 0f)
                {
                    _dustTimer = 0.07f;
                    foreach (float sx in new[] { -0.9f, 0.9f })
                    {
                        var wheelAt = GlobalPosition + GlobalBasis.X * sx + GlobalBasis.Z * 1.5f + Up * 0.2f;
                        Juice.DustPuff(wheelAt, 0.95f, 1, new Color(0.78f, 0.70f, 0.55f, 0.56f), GlobalBasis.Z * 2.2f + Up * 0.8f);
                    }
                }
            }

            bool fast = absSpd > MaxSpeed * 0.78f;
            if (fast && !_wasFast) Sfx.Play("van.boost.whoosh", GlobalPosition + Up, db: -8);
            _wasFast = fast;
            Juice.FovKick(Mathf.Clamp((absSpd - 6f) / (MaxSpeed - 6f), 0f, 1f) * 6.5f);
            Camera.Fov = 70f + Juice.CurrentFovKick;
        }
    }
}
