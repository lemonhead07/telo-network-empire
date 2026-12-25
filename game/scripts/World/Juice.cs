using Godot;

namespace Telo.Game.World;

/// <summary>
/// JUICE1: Reusable, lean, object-pooled visual FX &amp; camera-feel utility.
/// Low-poly crisp aesthetic (D51 zero floating UI, zero GpuParticles3D overhead for software rendering).
/// Safe to call anywhere — silently no-ops if not yet mounted in the scene tree.
///
/// Primitives:
///   Juice.Sparks(pos, dir, count, color, big)
///   Juice.DustPuff(pos, scale, count, color, velocity)
///   Juice.SteamPuff(pos, scale, count)
///   Juice.WaterSpray(pos, dir, count)
///   Juice.ConfettiBurst(pos, count)
///   Juice.ArcFlash(pos, color, intensity, duration, range)
///   Juice.RingPulse(pos, color, radius, duration, normal)
///   Juice.PopScale(node, overshoot, duration)
///   Juice.PunchShake(amount, duration)
///   Juice.Hitstop(seconds)
///   Juice.FovKick(addDeg)
///   Juice.LightningFlash(intensity)
/// </summary>
public partial class Juice : Node3D
{
    private static Juice? _i;

    private const int SparkPoolSize = 96;
    private const int PuffPoolSize = 80;
    private const int ConfettiPoolSize = 60;
    private const int FlashPoolSize = 6;
    private const int RingPoolSize = 10;
    private const int RainPoolSize = 84;

    private struct SparkFx
    {
        public MeshInstance3D Node;
        public StandardMaterial3D Mat;
        public Vector3 Vel, Up;
        public float Age, Life, Scale;
        public bool Active;
    }

    private struct PuffFx
    {
        public MeshInstance3D Node;
        public StandardMaterial3D Mat;
        public Vector3 Vel, Up;
        public float Age, Life, StartScale, EndScale, SpinSpeed;
        public bool Active;
    }

    private struct ConfettiFx
    {
        public MeshInstance3D Node;
        public StandardMaterial3D Mat;
        public Vector3 Vel, Up, Spin;
        public float Age, Life;
        public bool Active;
    }

    private struct FlashFx
    {
        public OmniLight3D Light;
        public float Age, Life, Peak;
        public bool Active;
    }

    private struct RingFx
    {
        public MeshInstance3D Node;
        public StandardMaterial3D Mat;
        public float Age, Life, TargetRadius;
        public bool Active;
    }

    private struct RainFx
    {
        public MeshInstance3D Node;
        public Vector3 Offset;
        public float FallSpeed;
    }

    private readonly SparkFx[] _sparks = new SparkFx[SparkPoolSize];
    private readonly PuffFx[] _puffs = new PuffFx[PuffPoolSize];
    private readonly ConfettiFx[] _confetti = new ConfettiFx[ConfettiPoolSize];
    private readonly FlashFx[] _flashes = new FlashFx[FlashPoolSize];
    private readonly RingFx[] _rings = new RingFx[RingPoolSize];
    private readonly RainFx[] _rain = new RainFx[RainPoolSize];

    private int _sparkCursor, _puffCursor, _confettiCursor, _flashCursor, _ringCursor;
    private readonly RandomNumberGenerator _rng = new();

    // Camera feel state
    private float _shakeAmount, _shakeTime, _shakeDuration;
    private float _fovTarget, _fovCurrent;
    private double _hitstopEndWall;
    private bool _hitstopActive;
    private float _lightningPeak;
    private Action<float>? _onLightning;

    private static readonly Color[] ConfettiPalette =
    {
        new(1.00f, 0.80f, 0.16f), // amber gold
        new(0.18f, 0.86f, 0.78f), // telecom teal
        new(0.96f, 0.34f, 0.28f), // pillarbox red
        new(0.32f, 0.74f, 1.00f), // sky electric
        new(0.98f, 0.96f, 0.88f), // warm cream
    };

    /// <summary>Optional hook so LightningFlash pulses PlanetSky's atmospheric flash.</summary>
    public static Action<float>? SkyLightning { set { if (_i is not null) _i._onLightning = value; } }

    /// <summary>Current additive FOV kick (degrees) for the active Van camera.</summary>
    public static float CurrentFovKick => _i?._fovCurrent ?? 0f;

    /// <summary>Current lightning flash strength (0..1) for screenshots or atmosphere.</summary>
    public static float LightningLevel => _i?._lightningPeak ?? 0f;

    public override void _Ready()
    {
        Name = "Juice";
        ProcessMode = ProcessModeEnum.Always; // restores hitstop cleanly even if paused
        _i = this;
        _rng.Randomize();

        // Shared crisp low-poly meshes (zero per-particle allocations at runtime)
        var sparkMesh = new BoxMesh { Size = new Vector3(0.015f, 0.015f, 0.14f) };
        var puffMesh = new SphereMesh { Radius = 0.22f, Height = 0.38f, RadialSegments = 8, Rings = 5 };
        var confettiMesh = new QuadMesh { Size = new Vector2(0.11f, 0.06f) };
        var ringMesh = new TorusMesh { InnerRadius = 0.90f, OuterRadius = 1.0f, Rings = 28, RingSegments = 5 };
        var rainMesh = new BoxMesh { Size = new Vector3(0.016f, 1.45f, 0.016f) };
        var rainMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.76f, 0.86f, 0.98f, 0.42f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            NoDepthTest = false,
        };

        for (int i = 0; i < SparkPoolSize; i++)
        {
            var mat = new StandardMaterial3D
            {
                AlbedoColor = new Color(1f, 0.9f, 0.5f),
                EmissionEnabled = true,
                Emission = new Color(1f, 0.9f, 0.5f),
                EmissionEnergyMultiplier = 3.8f,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            };
            var m = new MeshInstance3D { Mesh = sparkMesh, MaterialOverride = mat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(m);
            _sparks[i] = new SparkFx { Node = m, Mat = mat };
        }

        for (int i = 0; i < PuffPoolSize; i++)
        {
            var mat = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.78f, 0.72f, 0.62f, 0.6f),
                Roughness = 0.95f,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            };
            var m = new MeshInstance3D { Mesh = puffMesh, MaterialOverride = mat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(m);
            _puffs[i] = new PuffFx { Node = m, Mat = mat };
        }

        for (int i = 0; i < ConfettiPoolSize; i++)
        {
            var mat = new StandardMaterial3D
            {
                AlbedoColor = ConfettiPalette[i % ConfettiPalette.Length],
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            };
            var m = new MeshInstance3D { Mesh = confettiMesh, MaterialOverride = mat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(m);
            _confetti[i] = new ConfettiFx { Node = m, Mat = mat };
        }

        for (int i = 0; i < FlashPoolSize; i++)
        {
            var l = new OmniLight3D { Visible = false, ShadowEnabled = false, OmniRange = 6f, OmniAttenuation = 1.6f };
            AddChild(l);
            _flashes[i] = new FlashFx { Light = l };
        }

        for (int i = 0; i < RingPoolSize; i++)
        {
            var mat = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.45f, 0.92f, 1f, 0.9f),
                EmissionEnabled = true,
                Emission = new Color(0.45f, 0.92f, 1f),
                EmissionEnergyMultiplier = 2.8f,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
            var m = new MeshInstance3D { Mesh = ringMesh, MaterialOverride = mat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(m);
            _rings[i] = new RingFx { Node = m, Mat = mat };
        }

        for (int i = 0; i < RainPoolSize; i++)
        {
            var m = new MeshInstance3D { Mesh = rainMesh, MaterialOverride = rainMat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(m);
            _rain[i] = new RainFx
            {
                Node = m,
                Offset = new Vector3(_rng.RandfRange(-9f, 9f), _rng.RandfRange(-2.5f, 12f), _rng.RandfRange(-9f, 9f)),
                FallSpeed = _rng.RandfRange(16f, 24f),
            };
        }
    }

    public override void _ExitTree()
    {
        if (_hitstopActive) { Engine.TimeScale = BaseTimeScale; _hitstopActive = false; }
        if (_i == this) _i = null;
    }

    public override void _Process(double delta)
    {
        // Restore hitstop using wall-clock milliseconds so game Time / soft clocks never stall
        if (_hitstopActive)
        {
            double nowWall = Time.GetTicksMsec() * 0.001;
            if (nowWall >= _hitstopEndWall)
            {
                Engine.TimeScale = BaseTimeScale;
                _hitstopActive = false;
            }
        }

        float dt = Mathf.Min((float)delta, 0.05f);
        if (dt <= 0f) return;

        // Sparks
        for (int i = 0; i < SparkPoolSize; i++)
        {
            ref var s = ref _sparks[i];
            if (!s.Active) continue;
            s.Age += dt;
            if (s.Age >= s.Life) { s.Active = false; s.Node.Visible = false; continue; }
            float t = s.Age / s.Life;
            s.Vel -= s.Up * (9.5f * dt);
            s.Vel *= Mathf.Max(0f, 1f - 1.8f * dt);
            s.Node.GlobalPosition += s.Vel * dt;
            if (s.Vel.LengthSquared() > 0.01f)
            {
                var fwd = s.Vel.Normalized();
                var refUp = Mathf.Abs(fwd.Dot(s.Up)) > 0.96f ? Vector3.Right : s.Up;
                s.Node.Basis = Basis.LookingAt(fwd, refUp);
            }
            float sc = s.Scale * (1f - t * 0.72f);
            s.Node.Scale = new Vector3(sc, sc, sc * (1f + Mathf.Min(s.Vel.Length(), 4f) * 0.22f));
            var c = s.Mat.AlbedoColor; c.A = 1f - t * t;
            s.Mat.AlbedoColor = c;
            s.Mat.EmissionEnergyMultiplier = (1f - t) * 4.5f;
        }

        // Dust / smoke / steam / spray puffs
        for (int i = 0; i < PuffPoolSize; i++)
        {
            ref var p = ref _puffs[i];
            if (!p.Active) continue;
            p.Age += dt;
            if (p.Age >= p.Life) { p.Active = false; p.Node.Visible = false; continue; }
            float t = p.Age / p.Life;
            p.Vel *= Mathf.Max(0f, 1f - 2.1f * dt);
            p.Vel += p.Up * (0.45f * dt);
            p.Node.GlobalPosition += p.Vel * dt;
            p.Node.RotateObjectLocal(Vector3.Up, p.SpinSpeed * dt);
            float sc = Mathf.Lerp(p.StartScale, p.EndScale, 1f - (1f - t) * (1f - t));
            p.Node.Scale = Vector3.One * sc;
            var c = p.Mat.AlbedoColor; c.A = (1f - t) * 0.62f;
            p.Mat.AlbedoColor = c;
        }

        // Confetti
        for (int i = 0; i < ConfettiPoolSize; i++)
        {
            ref var cf = ref _confetti[i];
            if (!cf.Active) continue;
            cf.Age += dt;
            if (cf.Age >= cf.Life) { cf.Active = false; cf.Node.Visible = false; continue; }
            float t = cf.Age / cf.Life;
            cf.Vel -= cf.Up * (5.2f * dt);
            cf.Vel *= Mathf.Max(0f, 1f - 2.4f * dt);
            cf.Node.GlobalPosition += cf.Vel * dt;
            cf.Node.Rotation += cf.Spin * dt;
            var c = cf.Mat.AlbedoColor; c.A = t > 0.7f ? (1f - t) / 0.3f : 1f;
            cf.Mat.AlbedoColor = c;
        }

        // Arc flashes (OmniLight3D pops)
        for (int i = 0; i < FlashPoolSize; i++)
        {
            ref var f = ref _flashes[i];
            if (!f.Active) continue;
            f.Age += dt;
            if (f.Age >= f.Life) { f.Active = false; f.Light.Visible = false; continue; }
            float t = f.Age / f.Life;
            f.Light.LightEnergy = f.Peak * (1f - t) * (1f - t);
        }

        // Expanding rings
        for (int i = 0; i < RingPoolSize; i++)
        {
            ref var r = ref _rings[i];
            if (!r.Active) continue;
            r.Age += dt;
            if (r.Age >= r.Life) { r.Active = false; r.Node.Visible = false; continue; }
            float t = r.Age / r.Life;
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            float sc = Mathf.Max(0.05f, r.TargetRadius * ease);
            r.Node.Scale = new Vector3(sc, 0.35f + (1f - t) * 0.65f, sc);
            var c = r.Mat.AlbedoColor; c.A = (1f - t) * 0.9f;
            r.Mat.AlbedoColor = c;
            r.Mat.EmissionEnergyMultiplier = (1f - t) * 3.6f;
        }

        // Lightning flash decay
        if (_lightningPeak > 0f)
        {
            _lightningPeak = Mathf.MoveToward(_lightningPeak, 0f, dt * 3.4f);
            _onLightning?.Invoke(_lightningPeak);
        }

        // Camera shake on active Camera3D
        if (GetViewport()?.GetCamera3D() is { } cam)
        {
            if (_shakeTime > 0f)
            {
                _shakeTime = Mathf.Max(0f, _shakeTime - dt);
                float k = _shakeDuration > 0.001f ? _shakeTime / _shakeDuration : 0f;
                float amp = _shakeAmount * k * k;
                cam.HOffset = _rng.RandfRange(-amp, amp);
                cam.VOffset = _rng.RandfRange(-amp, amp);
            }
            else if (Mathf.Abs(cam.HOffset) > 0.0001f || Mathf.Abs(cam.VOffset) > 0.0001f)
            {
                cam.HOffset = 0f;
                cam.VOffset = 0f;
            }
        }

        // Smooth FOV kick blend
        _fovCurrent = Mathf.Lerp(_fovCurrent, _fovTarget, Mathf.Min(1f, dt * 6.5f));
        _fovTarget = Mathf.MoveToward(_fovTarget, 0f, dt * 10f);
    }

    // ---- Public Static Primitives ------------------------------------------------------------------

    /// <summary>Burst of stretched bright sparks (electrical shorts, mends, tool strikes, pickups).</summary>
    public static void Sparks(Vector3 pos, Vector3 dir, int count = 12, Color? color = null, bool big = false)
    {
        if (_i is not { } j || !j.IsInsideTree()) return;
        var up = pos.LengthSquared() > 1f ? pos.Normalized() : Vector3.Up;
        var col = color ?? new Color(0.75f, 0.92f, 1.0f);
        var baseDir = dir.LengthSquared() > 0.001f ? dir.Normalized() : up;
        int n = Math.Clamp(count, 1, 32);
        for (int k = 0; k < n; k++)
        {
            ref var s = ref j._sparks[j._sparkCursor];
            j._sparkCursor = (j._sparkCursor + 1) % SparkPoolSize;
            float spread = big ? 0.95f : 0.72f;
            var rand = new Vector3(j._rng.RandfRange(-spread, spread), j._rng.RandfRange(-spread * 0.5f, spread), j._rng.RandfRange(-spread, spread));
            var vDir = (baseDir + rand).Normalized();
            float speed = (big ? j._rng.RandfRange(3.2f, 7.2f) : j._rng.RandfRange(1.6f, 4.4f));
            s.Active = true;
            s.Age = 0f;
            s.Life = big ? j._rng.RandfRange(0.28f, 0.62f) : j._rng.RandfRange(0.18f, 0.42f);
            s.Vel = vDir * speed;
            s.Up = up;
            s.Scale = big ? j._rng.RandfRange(1.1f, 1.8f) : j._rng.RandfRange(0.65f, 1.15f);
            s.Node.GlobalPosition = pos + vDir * 0.04f;
            s.Node.Visible = true;
            s.Mat.AlbedoColor = col;
            s.Mat.Emission = col;
            s.Mat.EmissionEnergyMultiplier = big ? 5.2f : 3.8f;
        }
    }

    /// <summary>Soft low-poly dust/exhaust/gravel puffs that expand, drift and fade.</summary>
    public static void DustPuff(Vector3 pos, float scale = 1f, int count = 4, Color? color = null, Vector3? velocity = null)
    {
        if (_i is not { } j || !j.IsInsideTree()) return;
        var up = pos.LengthSquared() > 1f ? pos.Normalized() : Vector3.Up;
        var col = color ?? new Color(0.80f, 0.74f, 0.63f, 0.58f);
        var baseVel = velocity ?? Vector3.Zero;
        int n = Math.Clamp(count, 1, 16);
        for (int k = 0; k < n; k++)
        {
            ref var p = ref j._puffs[j._puffCursor];
            j._puffCursor = (j._puffCursor + 1) % PuffPoolSize;
            var jit = new Vector3(j._rng.RandfRange(-0.35f, 0.35f), j._rng.RandfRange(-0.12f, 0.35f), j._rng.RandfRange(-0.35f, 0.35f)) * scale;
            p.Active = true;
            p.Age = 0f;
            p.Life = j._rng.RandfRange(0.45f, 0.95f);
            p.Up = up;
            p.Vel = baseVel + jit * 1.4f + up * j._rng.RandfRange(0.35f, 1.0f);
            p.StartScale = 0.45f * scale * j._rng.RandfRange(0.8f, 1.2f);
            p.EndScale = 1.65f * scale * j._rng.RandfRange(0.85f, 1.3f);
            p.SpinSpeed = j._rng.RandfRange(-1.8f, 1.8f);
            p.Node.GlobalPosition = pos + jit * 0.3f;
            p.Node.Scale = Vector3.One * p.StartScale;
            p.Node.Visible = true;
            p.Mat.AlbedoColor = col;
        }
    }

    /// <summary>Warm rising steam/smoke curl (coffee maker, chimney, Alf's garage).</summary>
    public static void SteamPuff(Vector3 pos, float scale = 0.35f, int count = 2) =>
        DustPuff(pos, scale, count, new Color(0.95f, 0.95f, 0.96f, 0.45f), Vector3.Zero);

    /// <summary>Cool water spray splashes when crossing water.</summary>
    public static void WaterSpray(Vector3 pos, Vector3 dir, int count = 6) =>
        DustPuff(pos, 0.72f, count, new Color(0.82f, 0.92f, 1.0f, 0.56f), dir * 2.2f);

    /// <summary>Celebratory confetti shower (finished builds, Walkman tapes, big milestones).</summary>
    public static void ConfettiBurst(Vector3 pos, int count = 24)
    {
        if (_i is not { } j || !j.IsInsideTree()) return;
        var up = pos.LengthSquared() > 1f ? pos.Normalized() : Vector3.Up;
        int n = Math.Clamp(count, 1, 48);
        for (int k = 0; k < n; k++)
        {
            ref var cf = ref j._confetti[j._confettiCursor];
            j._confettiCursor = (j._confettiCursor + 1) % ConfettiPoolSize;
            var rand = new Vector3(j._rng.RandfRange(-1f, 1f), j._rng.RandfRange(-0.2f, 1f), j._rng.RandfRange(-1f, 1f));
            cf.Active = true;
            cf.Age = 0f;
            cf.Life = j._rng.RandfRange(0.9f, 1.65f);
            cf.Up = up;
            cf.Vel = (up * 1.4f + rand).Normalized() * j._rng.RandfRange(2.4f, 5.4f);
            cf.Spin = new Vector3(j._rng.RandfRange(-9f, 9f), j._rng.RandfRange(-9f, 9f), j._rng.RandfRange(-9f, 9f));
            cf.Node.GlobalPosition = pos;
            cf.Node.Visible = true;
            var col = ConfettiPalette[j._rng.RandiRange(0, ConfettiPalette.Length - 1)];
            cf.Mat.AlbedoColor = col;
        }
    }

    /// <summary>Brief bright OmniLight3D flash pop (shorts, throws, mends, lightning).</summary>
    public static void ArcFlash(Vector3 pos, Color? color = null, float intensity = 4.5f, float duration = 0.22f, float range = 6f)
    {
        if (_i is not { } j || !j.IsInsideTree()) return;
        ref var f = ref j._flashes[j._flashCursor];
        j._flashCursor = (j._flashCursor + 1) % FlashPoolSize;
        f.Active = true;
        f.Age = 0f;
        f.Life = Mathf.Max(0.06f, duration);
        f.Peak = intensity;
        f.Light.GlobalPosition = pos;
        f.Light.LightColor = color ?? new Color(0.62f, 0.88f, 1.0f);
        f.Light.LightEnergy = intensity;
        f.Light.OmniRange = range;
        f.Light.Visible = true;
    }

    /// <summary>Expanding crisp torus pulse ring for power-ups, cut-overs, pickups and builds.</summary>
    public static void RingPulse(Vector3 pos, Color? color = null, float radius = 1.6f, float duration = 0.55f, Vector3? normal = null)
    {
        if (_i is not { } j || !j.IsInsideTree()) return;
        ref var r = ref j._rings[j._ringCursor];
        j._ringCursor = (j._ringCursor + 1) % RingPoolSize;
        var up = (normal ?? (pos.LengthSquared() > 1f ? pos.Normalized() : Vector3.Up)).Normalized();
        var col = color ?? new Color(0.45f, 0.92f, 1.0f, 0.9f);
        r.Active = true;
        r.Age = 0f;
        r.Life = Mathf.Max(0.12f, duration);
        r.TargetRadius = Mathf.Max(0.2f, radius);
        r.Node.GlobalPosition = pos;
        var xAx = (Mathf.Abs(up.Y) > 0.95f ? Vector3.Right : Vector3.Up).Cross(up).Normalized();
        var zAx = xAx.Cross(up).Normalized();
        r.Node.Basis = new Basis(xAx, up, zAx);
        r.Node.Scale = Vector3.One * 0.08f;
        r.Node.Visible = true;
        r.Mat.AlbedoColor = col;
        r.Mat.Emission = col;
        r.Mat.EmissionEnergyMultiplier = 3.2f;
    }

    /// <summary>Snappy elastic pop-in scale bounce (caches original scale so repeated calls stay exact).</summary>
    public static void PopScale(Node3D? node, float overshoot = 1.22f, float duration = 0.26f)
    {
        if (node is null || !IsInstanceValid(node) || !node.IsInsideTree()) return;
        const string MetaKey = "juice_base_scale";
        Vector3 baseScale = node.HasMeta(MetaKey) ? (Vector3)node.GetMeta(MetaKey) : node.Scale;
        if (!node.HasMeta(MetaKey)) node.SetMeta(MetaKey, baseScale);
        if (baseScale.LengthSquared() < 1e-6f) baseScale = Vector3.One;
        node.Scale = baseScale * 0.72f;
        var tw = node.CreateTween();
        tw.TweenProperty(node, "scale", baseScale * overshoot, duration * 0.45f)
          .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(node, "scale", baseScale, duration * 0.55f)
          .SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
    }

    /// <summary>Brief camera micro-shake (amount in metres, decays quadratically to exactly 0).</summary>
    public static void PunchShake(float amount = 0.08f, float duration = 0.18f)
    {
        if (_i is null) return;
        _i._shakeAmount = Mathf.Max(_i._shakeAmount, amount);
        _i._shakeDuration = Mathf.Max(_i._shakeDuration, duration);
        _i._shakeTime = Mathf.Max(_i._shakeTime, duration);
    }

    /// <summary>The time scale a hitstop returns to: 1, or the watch mode's chosen speed (WATCH1, Dev/Watch.cs).</summary>
    public static double BaseTimeScale { get; set; } = 1.0;

    /// <summary>Tiny 30–60 ms impact hitstop freeze (restored via wall-clock timer so sim clocks stay safe).</summary>
    public static void Hitstop(float seconds = 0.045f)
    {
        if (_i is null) return;
        float dur = Mathf.Clamp(seconds, 0.02f, 0.065f);
        Engine.TimeScale = 0.08 * BaseTimeScale;
        _i._hitstopActive = true;
        _i._hitstopEndWall = Time.GetTicksMsec() * 0.001 + dur;
    }

    /// <summary>Additive FOV kick for driving speed/boost feel (blends smoothly back down).</summary>
    public static void FovKick(float addDeg)
    {
        if (_i is null) return;
        _i._fovTarget = Mathf.Clamp(addDeg, 0f, 10f);
    }

    /// <summary>Trigger a dramatic storm lightning sky + ambient flash.</summary>
    public static void LightningFlash(float intensity = 1f)
    {
        if (_i is null) return;
        _i._lightningPeak = Mathf.Max(_i._lightningPeak, Mathf.Clamp(intensity, 0.1f, 1.5f));
        _i._onLightning?.Invoke(_i._lightningPeak);
    }

    /// <summary>Update pooled angled storm rain streaks around the active camera.</summary>
    public static void SetRain(float stormLevel, Vector3 camPos, Vector3 camUp, float dt)
    {
        if (_i is not { } j || !j.IsInsideTree()) return;
        bool active = stormLevel > 0.22f;
        var up = camUp.LengthSquared() > 0.1f ? camUp.Normalized() : Vector3.Up;
        var side = up.Cross(Mathf.Abs(up.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized();
        var fwd = up.Cross(side).Normalized();
        var slant = (side * 0.24f + fwd * 0.12f - up).Normalized();
        var xAx = up.Cross(slant).Normalized();
        var zAx = xAx.Cross(slant).Normalized();
        var basis = new Basis(xAx, -slant, zAx);

        int showCount = active ? (int)(RainPoolSize * Mathf.Clamp((stormLevel - 0.15f) / 0.85f, 0.15f, 1f)) : 0;
        for (int i = 0; i < RainPoolSize; i++)
        {
            ref var r = ref j._rain[i];
            if (i >= showCount) { r.Node.Visible = false; continue; }
            r.Offset.Y -= r.FallSpeed * dt;
            r.Offset.X += 3.2f * dt;
            if (r.Offset.Y < -2.5f)
            {
                r.Offset.Y = j._rng.RandfRange(8f, 13f);
                r.Offset.X = j._rng.RandfRange(-9f, 9f);
                r.Offset.Z = j._rng.RandfRange(-9f, 9f);
            }
            r.Node.Visible = true;
            r.Node.GlobalPosition = camPos + side * r.Offset.X + up * r.Offset.Y + fwd * r.Offset.Z;
            r.Node.Basis = basis;
        }
    }
}
