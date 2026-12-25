using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Net;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// RICH4 Act 7 Orbital Launch Complex at Halden Flats:
/// - Ground tracking dish (space.ground-dish) + interactive commissioning console
/// - Cape Lantern launch pad (space.launch-pad) + 24 m two-stage TELO launcher (space.rocket)
/// - Dramatic 6 s lift-off sequence (thunder, camera shake, steam puffs, sparks, arc flash)
/// - Up to 3 orbiting TELO satellites (space.satellite) circling smoothly ~260 m above the planet surface.
/// Zero floating HUD (INWORLD OK).
/// </summary>
public partial class GameRoot
{
    private Node3D? _orbitPadHost;
    private Node3D? _orbitDishHost;
    private Node3D? _orbitRocket;
    private Interactable? _orbitDishConsole;
    private Interactable? _orbitLaunchConsole;
    private readonly List<Node3D> _orbitSats = new();
    private bool _orbitVisible;
    private bool _orbitLaunching;
    private float _orbitLaunchT;
    private float _orbitPuffCd;
    private float _orbitAngle;

    private void BuildOrbitComplex()
    {
        var steel = new StandardMaterial3D { AlbedoColor = new Color(0.68f, 0.72f, 0.76f), Metallic = 0.5f, Roughness = 0.45f };
        var padBeaconMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1.0f, 0.34f, 0.16f),
            EmissionEnabled = true, Emission = new Color(1.0f, 0.34f, 0.16f), EmissionEnergyMultiplier = 3.2f,
        };
        var satBeaconMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.32f, 0.95f, 1.0f),
            EmissionEnabled = true, Emission = new Color(0.28f, 0.92f, 1.0f), EmissionEnergyMultiplier = 4.2f,
        };

        // Ground launch pad at Halden Flats headland (clear of town centre & phone shop)
        _orbitPadHost = new Node3D { Name = "OrbitLaunchPad", Visible = false };
        _orbitPadHost.AddChild(Props.Make("space.launch-pad"));
        _orbitPadHost.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 126f, -66f, 15f, 0f);
        AddChild(_orbitPadHost);

        _orbitRocket = Props.Make("space.rocket");
        _orbitRocket.Name = "OrbitRocket";
        _orbitRocket.Position = new Vector3(0, 2.0f, 0);
        _orbitPadHost.AddChild(_orbitRocket);

        // Aviation warning light at top of pad tower
        _orbitPadHost.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.55f, Height = 1.1f, RadialSegments = 8, Rings = 6 },
            Position = new Vector3(-5.8f, 35.4f, 0), MaterialOverride = padBeaconMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        _orbitLaunchConsole = new Interactable
        {
            Name = "OrbitLaunchConsole",
            Position = new Vector3(-6.0f, 1.0f, 14.0f),
            CollisionLayer = 0, CollisionMask = 0,
            HoldSeconds = () => (Sim.State.Orbit?.GroundDishBuilt == true && (Sim.State.Orbit?.SatellitesLaunched ?? 0) < OrbitRules.MaxSatellites && !_orbitLaunching) ? 2.0f : 0f,
            Prompt = () =>
            {
                var o = Sim.State.Orbit ?? new();
                if (_orbitLaunching) return "LIFTOFF IN PROGRESS...";
                if (!o.GroundDishBuilt) return "Commission Ground Tracking Dish first (adjacent pad)";
                if (o.SatellitesLaunched >= OrbitRules.MaxSatellites) return $"All {OrbitRules.MaxSatellites}/{OrbitRules.MaxSatellites} TELO relays in orbit!";
                long cost = DifficultyRules.IsGod(Sim.State) ? 0 : OrbitRules.LaunchCost;
                return $"Launch {OrbitRules.NextSatelliteName(Sim.State)} (${cost} · +${OrbitRules.MonthlyRevenuePerSatellite}/mo)";
            },
            CanUse = () => !_orbitLaunching && Sim.State.Orbit?.GroundDishBuilt == true && (Sim.State.Orbit?.SatellitesLaunched ?? 0) < OrbitRules.MaxSatellites,
            OnUse = () =>
            {
                var res = OrbitRules.LaunchSatellite(Sim.State);
                if (!res.Ok) { Sfx.Play("ui.no", _orbitPadHost.GlobalPosition); _pip.Say(res.Message); return; }
                _orbitLaunching = true;
                _orbitLaunchT = 0f;
                _orbitPuffCd = 0f;
                Sfx.Play("storm.thunder", _orbitPadHost.GlobalPosition);
                Juice.PunchShake(0.35f, 2.2f);
                var up = _orbitPadHost.GlobalBasis.Y.Normalized();
                Juice.ArcFlash(_orbitPadHost.GlobalPosition + up * 3.0f, new Color(1.0f, 0.72f, 0.24f), 8.0f, 0.45f, 20f);
                _pip.Say(res.Message);
                SyncOrbitComplex();
            },
        };
        _orbitLaunchConsole.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.95f, 1.35f, 0.60f) }, MaterialOverride = steel });
        _orbitLaunchConsole.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.5f, 2.2f, 1.5f) } });
        _orbitLaunchConsole.AddChild(new Label3D
        {
            Text = "LAUNCH\nCONTROL", Position = new Vector3(0, 1.15f, 0), FontSize = 30, PixelSize = 0.0045f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new Color(1.0f, 0.88f, 0.56f), OutlineSize = 6,
        });
        _orbitPadHost.AddChild(_orbitLaunchConsole);

        // Ground tracking dish next to launch pad
        _orbitDishHost = new Node3D { Name = "OrbitGroundDish", Visible = false };
        _orbitDishHost.AddChild(Props.Make("space.ground-dish"));
        _orbitDishHost.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 152f, -58f, -20f, 0f);
        AddChild(_orbitDishHost);

        _orbitDishConsole = new Interactable
        {
            Name = "OrbitDishConsole",
            Position = new Vector3(0, 1.0f, 4.6f),
            CollisionLayer = 0, CollisionMask = 0,
            HoldSeconds = () =>
            {
                var o = Sim.State.Orbit;
                if (o?.GroundDishBuilt != true) return 1.5f;
                if (o.SatellitesInSafeMode) return 1.2f;
                if (Sim.State.ActIndex >= 8 && !o.SolarShieldActive) return 1.4f;
                return 0f;
            },
            Prompt = () =>
            {
                var o = Sim.State.Orbit;
                if (o?.GroundDishBuilt != true)
                {
                    long cost = DifficultyRules.IsGod(Sim.State) ? 0 : OrbitRules.GroundDishCost;
                    return $"Commission Ground Tracking Dish (${cost})";
                }
                if (o.SatellitesInSafeMode)
                    return "Re-lock TELO orbital constellation out of Solar-Storm Safe Mode";
                if (Sim.State.ActIndex >= 8 && !o.SolarShieldActive)
                {
                    long sc = DifficultyRules.IsGod(Sim.State) ? 0 : OrbitRules.SolarShieldCost;
                    return $"Arm Orbital Solar-Storm Safe Mode shielding (${sc:N0})";
                }
                return o.SolarShieldActive
                    ? "Ground Tracking Dish — ONLINE · SOLAR-STORM SHIELD ARMED"
                    : "Ground Tracking Dish — ALIGNED & ONLINE";
            },
            CanUse = () =>
            {
                var o = Sim.State.Orbit;
                return o?.GroundDishBuilt != true
                    || o.SatellitesInSafeMode
                    || (Sim.State.ActIndex >= 8 && !o.SolarShieldActive);
            },
            OnUse = () =>
            {
                var o = Sim.State.Orbit;
                (bool Ok, string Message) res;
                if (o?.GroundDishBuilt != true)
                    res = OrbitRules.BuildGroundDish(Sim.State);
                else if (o.SatellitesInSafeMode)
                    res = OrbitRules.RecoverFromSafeMode(Sim.State);
                else
                    res = OrbitRules.EnableSolarShield(Sim.State);

                Sfx.Play(res.Ok ? "work.done" : "ui.no", _orbitDishHost.GlobalPosition);
                if (res.Ok)
                {
                    var up = _orbitDishHost.GlobalBasis.Y.Normalized();
                    var col = Sim.State.Orbit?.SolarShieldActive == true ? new Color(0.98f, 0.84f, 0.28f) : new Color(0.32f, 0.94f, 1.0f);
                    Juice.Sparks(_orbitDishHost.GlobalPosition + up * 2.5f, up, 18, col, big: true);
                    Juice.RingPulse(_orbitDishHost.GlobalPosition + up * 1.4f, col, 9f, 0.7f, up);
                }
                _pip.Say(res.Message);
                SyncOrbitComplex();
            },
        };
        _orbitDishConsole.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.85f, 1.25f, 0.55f) }, MaterialOverride = steel });
        _orbitDishConsole.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.4f, 2.2f, 1.4f) } });
        _orbitDishConsole.AddChild(new Label3D
        {
            Text = "TRACKING\nDISH", Position = new Vector3(0, 1.1f, 0), FontSize = 30, PixelSize = 0.0045f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new Color(0.72f, 0.95f, 1.0f), OutlineSize = 6,
        });
        _orbitDishHost.AddChild(_orbitDishConsole);

        // Pre-build 3 orbiting TELO satellite meshes around planet centre
        for (int i = 0; i < OrbitRules.MaxSatellites; i++)
        {
            var sat = Props.Make("space.satellite");
            sat.Name = $"OrbitSat_{i + 1}";
            sat.Scale = Vector3.One * 5.0f;
            sat.Visible = false;
            sat.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.7f, Height = 1.4f, RadialSegments = 8, Rings = 6 },
                Position = new Vector3(0, 0.9f, 0), MaterialOverride = satBeaconMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
            AddChild(sat);
            _orbitSats.Add(sat);
        }
    }

    private void SyncOrbitComplex()
    {
        if (_orbitPadHost is null || _orbitDishHost is null) return;
        bool unlocked = OrbitRules.IsUnlocked(Sim.State);
        _orbitVisible = unlocked;
        _orbitPadHost.Visible = unlocked;
        _orbitDishHost.Visible = unlocked;
        if (_orbitLaunchConsole is not null) _orbitLaunchConsole.CollisionLayer = unlocked ? 2u : 0u;
        if (_orbitDishConsole is not null) _orbitDishConsole.CollisionLayer = unlocked ? 2u : 0u;

        var o = Sim.State.Orbit ?? new();
        if (_orbitRocket is not null && !_orbitLaunching)
        {
            _orbitRocket.Visible = unlocked && o.SatellitesLaunched < OrbitRules.MaxSatellites;
            _orbitRocket.Position = new Vector3(0, 2.0f, 0);
        }
        for (int i = 0; i < _orbitSats.Count; i++)
            _orbitSats[i].Visible = unlocked && i < o.SatellitesLaunched;
    }

    private void TickOrbitComplex(float dt)
    {
        if (!_orbitVisible) return;
        _orbitAngle += dt * 0.08f;
        float orbitR = (float)_planet.RadiusM + 260f;
        for (int i = 0; i < _orbitSats.Count; i++)
        {
            if (!_orbitSats[i].Visible) continue;
            float a = _orbitAngle + i * (Mathf.Tau / OrbitRules.MaxSatellites);
            float tilt = (i - 1) * 0.35f;
            var pos = new Vector3(Mathf.Cos(a) * Mathf.Cos(tilt), Mathf.Sin(tilt) * 0.65f, Mathf.Sin(a) * Mathf.Cos(tilt)).Normalized() * orbitR;
            var up = pos.Normalized();
            var fwd = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)).Normalized();
            var right = fwd.Cross(up).Normalized();
            _orbitSats[i].GlobalTransform = new Transform3D(new Basis(right, up, right.Cross(up).Normalized()), pos);
        }

        if (_orbitLaunching && _orbitRocket is not null && _orbitPadHost is not null)
        {
            _orbitLaunchT += dt;
            float rise = 2.0f + _orbitLaunchT * _orbitLaunchT * 14f;
            _orbitRocket.Position = new Vector3(0, rise, 0);
            _orbitPuffCd -= dt;
            if (_orbitPuffCd <= 0f)
            {
                _orbitPuffCd = 0.14f;
                var up = _orbitPadHost.GlobalBasis.Y.Normalized();
                var nozzle = _orbitRocket.GlobalPosition;
                Juice.SteamPuff(nozzle, 1.9f, 3);
                Juice.Sparks(nozzle, -up, 12, new Color(1.0f, 0.64f, 0.18f), big: true);
            }
            if (_orbitLaunchT >= 6.0f)
            {
                _orbitLaunching = false;
                SyncOrbitComplex();
            }
        }
    }
}
