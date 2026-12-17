using Godot;
using Telo.Game.Audio;
using Telo.Game.World;

namespace Telo.Game.Player;

/// <summary>First-person walker on the planet, with a look-at interaction ray and a survey (fly) mode for development.</summary>
public partial class FirstPersonController : SphereBody
{
    public const float WalkSpeed = 2.8f, SprintSpeed = 5.2f, SwimSpeed = 1.7f, JumpVelocity = 3.8f;
    public const float CrouchSpeed = 1.9f, CrouchEyeHeight = 1.05f, SlideDuration = 0.55f, SlideCooldown = 0.85f;
    public const float FlySpeed = 45f, FlyFastSpeed = 260f;

    public Camera3D Camera { get; private set; } = null!;
    private SpotLight3D _torch = null!;
    private RayCast3D _ray = null!, _look = null!;
    /// <summary>
    /// Things you can read from further off than arm's length (people in the street) sit on this physics layer alone. The long
    /// look ray finds them; it stops at walls and the ground, and anything within reach (a door) still comes first.
    /// </summary>
    public const uint LookLayer = 4;
    public const float LookReach = 14f;
    private CollisionShape3D _shape = null!;

    /// <summary>Feet held, head free: the title letter, where you look round the room before the game begins.</summary>
    public Func<bool> FeetHeld { get; set; } = () => false;
    /// <summary>
    /// How far up a ladder the head is (HO3's climb, metres): the camera rises from the body, which stays at the ladder's
    /// foot and doesn't walk while it's up.
    /// </summary>
    public float HeadLift { get => _headLift; set { _headLift = Mathf.Max(0, value); if (Camera is not null) Camera.Position = new Vector3(0, EyeHeight + _headLift, -_headLift * Mathf.Tan(HeadLean)); } }
    private float _headLift;
    /// <summary>The ladder's lean (radians): the head goes up it, so it comes forward as it rises.</summary>
    public float HeadLean { get; set; }
    private const float EyeHeight = 1.62f;
    /// <summary>Something was just done (E, a finished hold, or R), in the words its prompt said: PIP spots the trade's words in it (WD1).</summary>
    public Action<string>? Did { get; set; }
    public bool Flying { get; private set; }
    public bool Active { get; private set; } = true;
    /// <summary>Walking speed multiplier (carrying something heavy slows you down).</summary>
    public float Pace { get; set; } = 1f;
    /// <summary>GEAR1 live movement multipliers (set from GearRules in GameRoot).</summary>
    public float WalkMult { get; set; } = 1f;
    public float SprintMult { get; set; } = 1f;
    public float SlideMult { get; set; } = 1.35f;
    public float JumpMult { get; set; } = 1f;
    public Action<float>? OnFootDistance { get; set; }
    public bool TorchOn { get => _torch is not null && _torch.Visible; set { if (_torch is not null) _torch.Visible = value; } }
    public bool Crouching { get; private set; }
    public bool Sliding => _slideLeft > 0f;
    private Vector3 _horizVel;
    private float _bobPhase, _bobAmp, _landDip, _slideLeft, _slideCool, _eyeCur = EyeHeight;
    private Vector3 _slideDir;
    /// <summary>Physics steps the body has taken (developer tools: a stalled walk asks whether it is being stepped at all).</summary>
    public ulong Steps { get; private set; }

    /// <summary>What the player is looking at right now (null if nothing interactable).</summary>
    public Interactable? Focus { get => _focus is not null && IsInstanceValid(_focus) ? _focus : null; private set => _focus = value; }
    private Interactable? _focus;   // a work point is freed once it's done, perhaps while you are still looking at it
    /// <summary>How far through the current hold-to-work action (0 to 1).</summary>
    public float HoldProgress { get; private set; }
    private Interactable? _holding;
    private float _held;
    /// <summary>A let-go hold (IN2) was held right through: nothing more until E comes up.</summary>
    private bool _waitUp;

    // ---- sound (EA7): a footstep for each stride walked on the ground, and the sounds of holding E to work ----------------
    /// <summary>Metres between footsteps.</summary>
    public const float WalkStride = 0.75f, SprintStride = 1.0f;
    /// <summary>What the ground sounds like where you are (a footstep's sound id). Set by GameRoot; asked once a step.</summary>
    public Func<Vector3, string> StepSound { get; set; } = _ => "step.grass";
    private float _stride, _air, _workIn;
    private bool _leftFoot;
    private Vector3 _lastFeet;
    private static readonly Dictionary<string, float> SoundLength = new();

    public override void _Ready()
    {
        _shape = new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.3f, Height = 1.75f }, Position = new Vector3(0, 0.875f, 0) };
        AddChild(_shape);
        Camera = new Camera3D { Position = new Vector3(0, EyeHeight, 0), Fov = 72, Current = true, Near = 0.08f, Far = 60000 };
        AddChild(Camera);
        _torch = new SpotLight3D { Visible = false, Position = new Vector3(0.08f, 0.06f, -0.08f), LightColor = new Color(1f, 0.92f, 0.72f), LightEnergy = 2.6f, SpotRange = 22f, SpotAngle = 36f, ShadowEnabled = false };
        Camera.AddChild(_torch);
        _ray = new RayCast3D { TargetPosition = new Vector3(0, 0, -2.6f), CollisionMask = 3 };
        Camera.AddChild(_ray);
        _look = new RayCast3D { TargetPosition = new Vector3(0, 0, -LookReach), CollisionMask = 1 | LookLayer };
        Camera.AddChild(_look);
        FloorMaxAngle = Mathf.DegToRad(58); // 58°, not 46°: the lips of kerbs, steps and plot edges meet the body at 48–57° (DEMO1)
        FloorSnapLength = 0.4f;
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    /// <summary>Switch the on-foot player off (while driving) or back on.</summary>
    public void SetActive(bool active)
    {
        Active = active;
        Visible = active;
        _shape.Disabled = !active;
        Camera.Current = active;
        if (!active) Focus = null;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!Active) return;
        if (e is InputEventMouseMotion mm && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            float k = GameSettings.MouseSensitivity;   // the player's settings page
            Turn(-mm.Relative.X * k);
            var r = Camera.Rotation;
            r.X = Mathf.Clamp(r.X - mm.Relative.Y * k * (GameSettings.InvertY ? -1 : 1), -1.5f, 1.5f);
            Camera.Rotation = r;
        }
        else if (e is InputEventMouseButton { Pressed: true } && Input.MouseMode != Input.MouseModeEnum.Captured)
            Input.MouseMode = Input.MouseModeEnum.Captured;
        else if (!FeetHeld() && e.IsActionPressed("interact") && Focus?.OnUse is { } use)
        {
            if (Focus.HoldSeconds() <= 0 && Focus.CanUse()) { string said = Focus.Prompt(); use(); Did?.Invoke(said); }   // things that take time are done by holding (see _PhysicsProcess)
            GetViewport().SetInputAsHandled();
        }
        else if (!FeetHeld() && e.IsActionPressed("alt_use") && Focus is { OnAlt: { } alt } && Focus.AltPrompt() is not null)
        {
            string said = Focus.Prompt();
            alt();
            Did?.Invoke(said);
            GetViewport().SetInputAsHandled();
        }
        else if (OS.IsDebugBuild() && !FeetHeld() && e.IsActionPressed("fly")) { Flying = !Flying; VerticalSpeed = 0; }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Active) return;
        Steps++;
        var input = FeetHeld() || _headLift > 0.01f ? Vector2.Zero : Input.GetVector("move_left", "move_right", "move_forward", "move_back");
        if (Flying)
        {
            // Survey mode: fly where you look. Still collides with the world.
            var dir = Camera.GlobalBasis * new Vector3(input.X, 0, input.Y);
            if (Input.IsActionPressed("jump")) dir += Up;
            Velocity = dir.Normalized() * (Input.IsActionPressed("sprint") ? FlyFastSpeed : FlySpeed);
            MoveAndSlide();
            AlignToPlanet();
            _air = 0; _lastFeet = GlobalPosition;   // no footsteps in the air
        }
        else
        {
            float dt = (float)delta;
            bool crouchKey = !FeetHeld() && _headLift <= 0.01f && Input.IsActionPressed("crouch");
            bool sprintKey = !FeetHeld() && _headLift <= 0.01f && Input.IsActionPressed("sprint");
            if (_slideCool > 0f) _slideCool -= dt;

            // Start a snappy crouch-slide when pressing crouch while sprinting on the ground
            if (Input.IsActionJustPressed("crouch") && sprintKey && IsOnFloor() && !InWater && _slideCool <= 0f && input.LengthSquared() > 0.25f)
            {
                _slideDir = (GlobalBasis * new Vector3(input.X, 0, input.Y)).Normalized();
                _slideLeft = SlideDuration;
                _slideCool = SlideCooldown;
                Sfx.Play("step.land", db: -6, pitch: 1.25f);
            }
            if (_slideLeft > 0f) _slideLeft = Mathf.Max(0f, _slideLeft - dt);
            Crouching = crouchKey || _slideLeft > 0f;

            if (Input.IsActionJustPressed("jump") && (IsOnFloor() || InWater) && !FeetHeld() && _headLift <= 0.01f)
            {
                VerticalSpeed = JumpVelocity * JumpMult * (_slideLeft > 0f ? 1.12f : 1f);
                _slideLeft = 0f;
            }

            Vector3 desired;
            if (_slideLeft > 0f)
            {
                float slideSpeed = SprintSpeed * SprintMult * SlideMult * Pace * Mathf.Lerp(0.65f, 1.05f, _slideLeft / SlideDuration);
                desired = _slideDir * slideSpeed;
                _horizVel = desired;
            }
            else
            {
                var dir = (GlobalBasis * new Vector3(input.X, 0, input.Y)).Normalized();
                float speed = InWater ? SwimSpeed
                    : Crouching ? CrouchSpeed * WalkMult
                    : sprintKey ? SprintSpeed * SprintMult
                    : WalkSpeed * WalkMult;
                desired = dir * speed * Pace;
                // Crisp momentum curve: snappy accel/stop (keeps autoplay exact) while removing robotic instant-snap
                float rate = desired.LengthSquared() > _horizVel.LengthSquared() ? 18f : 16f;
                _horizVel = _horizVel.MoveToward(desired, rate * dt * Mathf.Max(1f, speed * 0.6f));
            }

            var prevPos = GlobalPosition;
            MoveOnPlanet(_horizVel, delta);
            if (!InWater && IsOnFloor())
            {
                float d = (GlobalPosition - prevPos).Length();
                if (d > 0.002f && d < 3f) OnFootDistance?.Invoke(d);
            }
            Footsteps(dt, sprintKey && !Crouching);
            UpdateCameraFeel(dt, sprintKey && !Crouching && input.LengthSquared() > 0.1f && IsOnFloor());
        }
        Focus = _ray.IsColliding() ? _ray.GetCollider() as Interactable : null;
        if (Focus is null && _look.IsColliding() && _look.GetCollider() is Interactable far && (far.CollisionLayer & LookLayer) != 0) Focus = far;

        // hold E to work: the job is done when the hold completes; keep holding to carry straight on.
        // A let-go hold (IN2) is judged when E comes up instead, and held right through it waits for E to come up.
        if (_waitUp && !Input.IsActionPressed("interact")) _waitUp = false;
        if (_waitUp) { }
        else if (!FeetHeld() && Focus is { } f && Input.IsActionPressed("interact") && f.CanUse() && f.HoldSeconds() is var need and > 0)
        {
            if (f != _holding)
            {
                if (_holding is not null && IsInstanceValid(_holding))
                {
                    if (_holding.LetsGo() && HoldProgress > 0) _holding.OnLetGo?.Invoke(HoldProgress);   // slid off a screw: as good as letting go
                    _holding.OnHold?.Invoke(0);
                }
                _holding = f; _held = 0; HoldProgress = 0; _workIn = WorkSound(f.StartSound, null, f);
            }
            _workIn -= (float)delta;
            if (_workIn <= 0) _workIn = WorkSound(f.HoldSound, "work.tick", f);
            _held += (float)delta;
            HoldProgress = Mathf.Clamp(_held / need, 0, 1);
            f.OnHold?.Invoke(HoldProgress);   // the work shows on the thing (WorkPoints: the piece turns, sinks, slides home)
            if (_held >= need && f.LetsGo()) { _held = 0; HoldProgress = 0; _waitUp = true; string said = f.Prompt(); f.OnLetGo?.Invoke(1f); f.OnHold?.Invoke(0); _holding = null; Did?.Invoke(said); }
            else if (_held >= need) { _held = 0; HoldProgress = 0; WorkSound(f.DoneSound, "work.done", f); _workIn = 0.35f; string said = f.Prompt(); f.OnUse?.Invoke(); Did?.Invoke(said); }
        }
        else
        {
            if (_holding is not null && IsInstanceValid(_holding))
            {
                if (_holding.LetsGo() && HoldProgress > 0) { string said = _holding.Prompt(); _holding.OnLetGo?.Invoke(HoldProgress); Did?.Invoke(said); }   // let go: judged where it stood
                _holding.OnHold?.Invoke(0);
            }
            _holding = null; _held = 0; HoldProgress = 0;
        }
    }

    /// <summary>A footstep each stride along the ground (none in the air or the water); a thud on landing from a jump. In your ear.</summary>
    private void Footsteps(float delta, bool sprint)
    {
        var at = GlobalPosition;
        var moved = at - _lastFeet;
        _lastFeet = at;
        float d = (moved - Up * moved.Dot(Up)).Length();
        if (d > 1.5f) d = 0;   // put somewhere (out of the van, into bed, off the ferry): not a step
        if (InWater) { _air = 0; return; }
        if (!IsOnFloor()) { _air += delta; return; }
        if (_air > 0.35f) { Sfx.Play("step.land", db: -2); _stride = 0; _landDip = -0.10f; }
        _air = 0;
        _stride += d;
        float every = sprint ? SprintStride : WalkStride;
        if (_stride < every) return;
        _stride = Mathf.Min(_stride - every, every);
        _leftFoot = !_leftFoot;
        Sfx.Play(StepSound(at), db: sprint ? 0 : -2, pitch: _leftFoot ? 0.97f : 1.03f);
    }

    /// <summary>Subtle stride head-bob, soft landing dip, crouch eye-height, and gentle sprint FOV kick.</summary>
    private void UpdateCameraFeel(float dt, bool sprinting)
    {
        if (Camera is null || _headLift > 0.01f) return;
        float horiz = (_horizVel - Up * _horizVel.Dot(Up)).Length();
        float targetEye = Crouching ? CrouchEyeHeight : EyeHeight;
        _eyeCur = Mathf.Lerp(_eyeCur, targetEye, Mathf.Min(1f, 12f * dt));
        _landDip = Mathf.Lerp(_landDip, 0f, Mathf.Min(1f, 10f * dt));

        bool bobbing = IsOnFloor() && !InWater && !Sliding && horiz > 0.6f;
        float targetAmp = bobbing ? (sprinting ? 0.038f : 0.020f) : 0f;
        _bobAmp = Mathf.Lerp(_bobAmp, targetAmp, Mathf.Min(1f, 10f * dt));
        if (bobbing) _bobPhase += dt * (sprinting ? 11.5f : 7.6f);
        float bobY = Mathf.Sin(_bobPhase) * _bobAmp;
        float bobX = Mathf.Cos(_bobPhase * 0.5f) * _bobAmp * 0.45f;
        Camera.Position = new Vector3(bobX, _eyeCur + _landDip + bobY, 0);

        float targetFov = Sliding ? 79f : sprinting ? 76.5f : 72f;
        Camera.Fov = Mathf.Lerp(Camera.Fov, targetFov, Mathf.Min(1f, 7f * dt));
    }

    /// <summary>Play a work sound from the thing being worked (unset: <paramref name="usual"/>). Returns the seconds before the next may play.</summary>
    private static float WorkSound(Func<string?>? sound, string? usual, Interactable at)
    {
        if ((sound is null ? usual : sound()) is not { } id) return 0;
        Sfx.Play(id, at.GlobalPosition);
        if (!SoundLength.TryGetValue(id, out var len))
            SoundLength[id] = len = Sfx.StreamsFor(id) is { Length: > 0 } w ? (float)w.Average(x => x.GetLength()) : 0;
        return Mathf.Max(0.3f, len + 0.04f);   // one after another: a long sound (a drill, a spade) isn't stacked on itself
    }
}
