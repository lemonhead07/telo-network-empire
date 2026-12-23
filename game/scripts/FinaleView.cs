using Godot;
using Telo.Game.Audio;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Net;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// FULL4 Act 8 Complete — Intelligent Infrastructure, 2034 Blackout Finale &amp; Exchange 0 (2020–35):
/// - Port Private 5G smart monopole (Farland Harbour, 6, -24) &amp; City Sensor Mesh monopole (Main St, -13.5, 11.2)
///   using Props.HasModel("site.sensor-mast") so FULL1's Blender .glb adopts automatically on merge, with rich stand-in here.
/// - Physical 2034 Blackout hands-on recovery spots:
///   (1) HQ 1983 Switchboard Manual Emergency Patch beside the timber frame + dimmed emergency room lamp flicker,
///   (2) Main Street Bare-Copper Backup Jumper post outside HQ,
///   (3) Halden 42U Core Cold Black-Start Breaker beside CoreRack in Halden Hall.
/// - Exchange 0 weathered 1983 cast-iron street pedestal beside 1 Main Street (-6.4, 2.2) with hinged iron door
///   swinging open to reveal the handmade brass-and-bakelite jumper block &amp; pencil lid note
///   ("START HERE, DON'T FORGET THE DRIP LOOP.") + HeldPaper Epilogue Dossier propped by the answering machine.
/// - --shots=finale visual verification suite (5G sensor mast, 2034 Blackout room, Exchange 0 open lid, Epilogue dossier).
/// Zero floating HUD (INWORLD OK).
/// </summary>
public partial class GameRoot
{
    private Node3D? _port5GHost;
    private MeshInstance3D? _port5GStrobe;
    private StandardMaterial3D? _port5GStrobeMat;

    private Node3D? _sensorMeshHost;
    private Interactable? _sensorMeshHot;
    private MeshInstance3D? _sensorMeshStrobe;
    private StandardMaterial3D? _sensorMeshStrobeMat;
    private Label3D? _sensorMeshStatus;

    private Node3D? _blackoutSwitchHost;
    private Interactable? _blackoutSwitchHot;
    private StandardMaterial3D? _blackoutSwitchLedMat;

    private Node3D? _blackoutCopperHost;
    private Interactable? _blackoutCopperHot;
    private StandardMaterial3D? _blackoutCopperLedMat;

    private Node3D? _blackoutHaldenHost;
    private Interactable? _blackoutHaldenHot;
    private StandardMaterial3D? _blackoutHaldenLedMat;

    private Node3D? _exchangeZeroHost;
    private Node3D? _exchangeZeroDoorPivot;
    private Interactable? _exchangeZeroHot;
    private MeshInstance3D? _exchangeZeroBeacon;
    private StandardMaterial3D? _exchangeZeroBeaconMat;
    private Label3D? _exchangeZeroStatus;

    private Node3D? _epilogueDeskHost;
    private Interactable? _epilogueDeskHot;
    private NezPaperView? _epiloguePaperView;
    private WorldScreen? _epilogueScreen;
    private HeldPaper? _epiloguePaper;

    private OmniLight3D? _hqRoomLamp;
    private OmniLight3D? _hqDeskLamp;
    private float _finalePulseT;

    private void BuildFinaleWorld(Node3D room)
    {
        _hqRoomLamp = room.GetNodeOrNull<OmniLight3D>("Lamp");
        _hqDeskLamp = room.GetNodeOrNull<OmniLight3D>("DeskLamp");

        BuildPort5GStation();
        BuildSensorMeshStation();
        BuildBlackoutSpots(room);
        BuildExchangeZeroStation();
        BuildEpilogueDeskDossier(room);
    }

    private void BuildPort5GStation()
    {
        if (_planet.SiteById("farland") is not { } farland) return;
        _port5GHost = new Node3D { Name = "PortPrivate5GMast", Visible = false };
        _port5GHost.GlobalTransform = TownBuilder.Place(_planet, farland, 6f, -24f, 0f, 0f);
        AddChild(_port5GHost);

        _port5GStrobeMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.95f, 0.98f, 1.0f),
            EmissionEnabled = true, Emission = new Color(0.75f, 0.96f, 1.0f), EmissionEnergyMultiplier = 3.2f,
        };
        if (!Props.HasModel("site.sensor-mast"))
        {
            var standin = BuildSensorMastStandin(_port5GStrobeMat, out _port5GStrobe);
            _port5GHost.AddChild(standin);
        }
        _port5GHost.AddChild(new Label3D
        {
            Text = "PORT PRIVATE 5G · 1.2 ms",
            Position = new Vector3(0, 1.72f, 0.42f),
            FontSize = 24, PixelSize = 0.0016f,
            Modulate = new Color(0.64f, 0.96f, 1.0f), OutlineSize = 4, OutlineModulate = Colors.Black,
        });
    }

    private void BuildSensorMeshStation()
    {
        _sensorMeshHost = new Node3D { Name = "CitySensorMeshMast", Visible = false };
        _sensorMeshHost.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, -13.5f, 11.2f, 0f, 0f);
        AddChild(_sensorMeshHost);

        _sensorMeshStrobeMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.92f, 1.0f, 0.96f),
            EmissionEnabled = true, Emission = new Color(0.32f, 0.96f, 0.84f), EmissionEnergyMultiplier = 3.2f,
        };
        if (!Props.HasModel("site.sensor-mast"))
        {
            var standin = BuildSensorMastStandin(_sensorMeshStrobeMat, out _sensorMeshStrobe);
            _sensorMeshHost.AddChild(standin);
        }

        _sensorMeshStatus = new Label3D
        {
            Text = "CITY SENSOR MESH · LIVE",
            Position = new Vector3(0, 1.78f, 0.42f),
            FontSize = 24, PixelSize = 0.0016f,
            Modulate = new Color(0.56f, 0.98f, 0.86f), OutlineSize = 4, OutlineModulate = Colors.Black,
        };
        _sensorMeshHost.AddChild(_sensorMeshStatus);

        _sensorMeshHot = new Interactable
        {
            Name = "SensorMeshCollarHot",
            Position = new Vector3(0, 1.05f, 0.50f),
            CollisionLayer = 0, CollisionMask = 0,
            HoldSeconds = () => FinaleRules.CanServiceSensorMesh(Sim.State) ? 1.1f : 0f,
            Prompt = () => FinaleRules.IsBlackoutActive(Sim.State)
                ? "City Sensor Mesh — OFFLINE during 2034 Blackout (restore manual power first)"
                : FinaleRules.CanServiceSensorMesh(Sim.State)
                    ? $"Calibrate City Sensor Mesh collar & anemometer (+${FinaleRules.SensorServiceBonus} SLA bonus)"
                    : "City Sensor Mesh — Telemetry green & smart-grid calibrated",
            CanUse = () => FinaleRules.CanServiceSensorMesh(Sim.State),
            OnUse = () =>
            {
                var (ok, msg) = FinaleRules.ServiceSensorMesh(Sim.State);
                Sfx.Play(ok ? "coin.chime" : "ui.no", _sensorMeshHost.GlobalPosition);
                if (ok)
                {
                    var up = _sensorMeshHost.GlobalBasis.Y.Normalized();
                    Juice.Sparks(_sensorMeshHost.GlobalPosition + up * 1.1f, _sensorMeshHost.GlobalBasis.Z, 14, new Color(0.30f, 0.98f, 0.86f));
                    _pip.Spot("5G");
                }
                _pip.Say(msg);
                SyncFinaleWorld();
            },
        };
        _sensorMeshHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.95f, 1.8f, 0.95f) } });
        _sensorMeshHost.AddChild(_sensorMeshHot);
    }

    private static Node3D BuildSensorMastStandin(StandardMaterial3D strobeMat, out MeshInstance3D strobeMesh)
    {
        var root = new Node3D { Name = "SensorMastStandin" };
        var plinth = new StandardMaterial3D { AlbedoColor = new Color(0.60f, 0.62f, 0.64f), Roughness = 0.86f };
        var galv = new StandardMaterial3D { AlbedoColor = new Color(0.66f, 0.70f, 0.74f), Metallic = 0.52f, Roughness = 0.42f };
        var radome = new StandardMaterial3D { AlbedoColor = new Color(0.94f, 0.95f, 0.96f), Roughness = 0.36f };
        var orange = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.44f, 0.14f), Roughness = 0.44f };
        var teal = new StandardMaterial3D { AlbedoColor = new Color(0.14f, 0.62f, 0.64f), Metallic = 0.35f, Roughness = 0.40f };
        var yellow = new StandardMaterial3D { AlbedoColor = new Color(0.96f, 0.84f, 0.16f), Roughness = 0.42f };

        // Base plinth + locked ground collar + TELO orange band + yellow patch loop
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.76f, 0.18f, 0.76f) }, Position = new Vector3(0, 0.09f, 0), MaterialOverride = plinth });
        root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.24f, BottomRadius = 0.28f, Height = 1.25f, RadialSegments = 10 }, Position = new Vector3(0, 0.78f, 0), MaterialOverride = galv });
        root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.26f, BottomRadius = 0.26f, Height = 0.12f, RadialSegments = 10 }, Position = new Vector3(0, 1.28f, 0), MaterialOverride = orange });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.16f, 0.24f, 0.06f) }, Position = new Vector3(0, 0.86f, 0.27f), MaterialOverride = yellow });

        // Sleek 5.8 m galvanised monopole shaft
        root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.09f, BottomRadius = 0.14f, Height = 4.4f, RadialSegments = 10 }, Position = new Vector3(0, 3.55f, 0), MaterialOverride = galv });

        // Three wrap-around 5G micro-sector radomes at 120 deg intervals
        for (int i = 0; i < 3; i++)
        {
            float ang = i * Mathf.Tau / 3f;
            var sector = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.24f, 0.82f, 0.12f) },
                Position = new Vector3(Mathf.Sin(ang) * 0.20f, 4.95f, Mathf.Cos(ang) * 0.20f),
                Rotation = new Vector3(0, ang, 0),
                MaterialOverride = radome,
            };
            root.AddChild(sector);
        }

        // Teal weather/anemometer pod & horizontal boom
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.56f, 0.05f, 0.05f) }, Position = new Vector3(0.26f, 4.15f, 0), MaterialOverride = galv });
        root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.12f, Height = 0.22f, RadialSegments = 8 }, Position = new Vector3(0.52f, 4.24f, 0), MaterialOverride = teal });

        // Blinking crown obstruction strobe
        strobeMesh = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.09f, Height = 0.18f, RadialSegments = 8, Rings = 6 },
            Position = new Vector3(0, 5.82f, 0),
            MaterialOverride = strobeMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        root.AddChild(strobeMesh);
        return root;
    }

    private void BuildBlackoutSpots(Node3D room)
    {
        float back = -RoomBuilder.D / 2 + 0.1f;
        var darkBox = new StandardMaterial3D { AlbedoColor = new Color(0.18f, 0.19f, 0.21f), Metallic = 0.4f, Roughness = 0.55f };
        var brass = new StandardMaterial3D { AlbedoColor = new Color(0.84f, 0.68f, 0.24f), Metallic = 0.65f, Roughness = 0.35f };
        var redHandle = new StandardMaterial3D { AlbedoColor = new Color(0.84f, 0.14f, 0.12f), Roughness = 0.45f };

        // 1. HQ 1983 Room Switchboard Emergency Manual Patch Box (mounted cleanly under the Line Rack, clear of the test switch)
        _blackoutSwitchHost = new Node3D
        {
            Name = "BlackoutSwitchboardPatch",
            Position = new Vector3(-0.22f, 0.56f, back + 0.12f),
            Visible = false,
        };
        _blackoutSwitchLedMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1.0f, 0.24f, 0.12f),
            EmissionEnabled = true, Emission = new Color(1.0f, 0.24f, 0.12f), EmissionEnergyMultiplier = 3.0f,
        };
        _blackoutSwitchHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.36f, 0.24f, 0.14f) }, MaterialOverride = darkBox });
        _blackoutSwitchHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.18f, 0.05f, 0.08f) }, Position = new Vector3(0, -0.02f, 0.09f), MaterialOverride = redHandle });
        _blackoutSwitchHost.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.032f, Height = 0.064f, RadialSegments = 8, Rings = 6 }, Position = new Vector3(0.11f, 0.06f, 0.08f), MaterialOverride = _blackoutSwitchLedMat });
        _blackoutSwitchHost.AddChild(new Label3D
        {
            Text = "2034 BLACKOUT\n1983 MANUAL PATCH",
            Position = new Vector3(0, 0.20f, 0.08f),
            FontSize = 24, PixelSize = 0.0014f,
            Modulate = new Color(1.0f, 0.56f, 0.26f), OutlineSize = 5, OutlineModulate = Colors.Black,
        });
        _blackoutSwitchHot = new Interactable
        {
            Name = "BlackoutSwitchboardHot",
            CollisionLayer = 0, CollisionMask = 0,
            HoldSeconds = () => FinaleRules.IsBlackoutActive(Sim.State) && !FinaleRules.IsStepDone(Sim.State, BlackoutStep.RoomSwitchboard) ? 1.4f : 0f,
            Prompt = () => FinaleRules.IsStepDone(Sim.State, BlackoutStep.RoomSwitchboard)
                ? "1983 Switchboard Manual Patch — EMERGENCY TRUNK LIVE"
                : "2034 BLACKOUT [1/3]: Patch 1983 timber switchboard emergency trunk by hand",
            CanUse = () => FinaleRules.IsBlackoutActive(Sim.State) && !FinaleRules.IsStepDone(Sim.State, BlackoutStep.RoomSwitchboard),
            OnUse = () => TriggerBlackoutStep(BlackoutStep.RoomSwitchboard, _blackoutSwitchHost.GlobalPosition),
        };
        _blackoutSwitchHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.45f, 0.40f, 0.30f) } });
        _blackoutSwitchHost.AddChild(_blackoutSwitchHot);
        room.AddChild(_blackoutSwitchHost);

        // 2. Main Street Bare-Copper Backup Jumper Post (just outside 1 Main St beside Exchange 0)
        _blackoutCopperHost = new Node3D { Name = "BlackoutStreetCopperPost", Visible = false };
        _blackoutCopperHost.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, -4.6f, 4.6f, 0f, 0f);
        _blackoutCopperLedMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1.0f, 0.45f, 0.12f),
            EmissionEnabled = true, Emission = new Color(1.0f, 0.45f, 0.12f), EmissionEnergyMultiplier = 3.0f,
        };
        _blackoutCopperHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.42f, 1.15f, 0.34f) }, Position = new Vector3(0, 0.58f, 0), MaterialOverride = darkBox });
        _blackoutCopperHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.28f, 0.32f, 0.05f) }, Position = new Vector3(0, 0.72f, 0.18f), MaterialOverride = brass });
        _blackoutCopperHost.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.06f, Height = 0.12f, RadialSegments = 8, Rings = 6 }, Position = new Vector3(0, 1.24f, 0), MaterialOverride = _blackoutCopperLedMat });
        _blackoutCopperHost.AddChild(new Label3D
        {
            Text = "2034 BLACKOUT\nCOPPER BACKUP JUMPER",
            Position = new Vector3(0, 1.50f, 0.18f),
            FontSize = 24, PixelSize = 0.0016f,
            Modulate = new Color(1.0f, 0.64f, 0.24f), OutlineSize = 4, OutlineModulate = Colors.Black,
        });
        _blackoutCopperHot = new Interactable
        {
            Name = "BlackoutCopperHot",
            Position = new Vector3(0, 0.85f, 0.20f),
            CollisionLayer = 0, CollisionMask = 0,
            HoldSeconds = () => FinaleRules.IsBlackoutActive(Sim.State) && !FinaleRules.IsStepDone(Sim.State, BlackoutStep.StreetCopper) ? 1.4f : 0f,
            Prompt = () => FinaleRules.IsStepDone(Sim.State, BlackoutStep.StreetCopper)
                ? "Main Street Bare-Copper Backup Ring — LIVE"
                : "2034 BLACKOUT [2/3]: Jumper Main Street bare-copper backup ring by hand",
            CanUse = () => FinaleRules.IsBlackoutActive(Sim.State) && !FinaleRules.IsStepDone(Sim.State, BlackoutStep.StreetCopper),
            OnUse = () => TriggerBlackoutStep(BlackoutStep.StreetCopper, _blackoutCopperHost.GlobalPosition),
        };
        _blackoutCopperHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.75f, 1.4f, 0.75f) } });
        _blackoutCopperHost.AddChild(_blackoutCopperHot);
        AddChild(_blackoutCopperHost);

        // 3. Halden 42U Core Cold Black-Start Breaker (right beside CoreRack in Halden Hall)
        if (_dc is not null)
        {
            _blackoutHaldenHost = new Node3D
            {
                Name = "BlackoutHaldenBreaker",
                Position = new Vector3(1.15f, 0f, -6.15f),
                Visible = false,
            };
            _blackoutHaldenLedMat = new StandardMaterial3D
            {
                AlbedoColor = new Color(1.0f, 0.20f, 0.10f),
                EmissionEnabled = true, Emission = new Color(1.0f, 0.20f, 0.10f), EmissionEnergyMultiplier = 3.2f,
            };
            _blackoutHaldenHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.56f, 1.55f, 0.44f) }, Position = new Vector3(0, 0.78f, 0), MaterialOverride = darkBox });
            _blackoutHaldenHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.28f, 0.08f, 0.14f) }, Position = new Vector3(0, 1.05f, 0.25f), MaterialOverride = redHandle });
            _blackoutHaldenHost.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.08f, Height = 0.16f, RadialSegments = 8, Rings = 6 }, Position = new Vector3(0, 1.66f, 0), MaterialOverride = _blackoutHaldenLedMat });
            _blackoutHaldenHost.AddChild(new Label3D
            {
                Text = "2034 BLACKOUT\nHALDEN COLD BLACK-START",
                Position = new Vector3(0, 1.94f, 0.20f),
                FontSize = 26, PixelSize = 0.0017f,
                Modulate = new Color(1.0f, 0.42f, 0.22f), OutlineSize = 5, OutlineModulate = Colors.Black,
            });
            _blackoutHaldenHot = new Interactable
            {
                Name = "BlackoutHaldenHot",
                Position = new Vector3(0, 1.05f, 0.30f),
                CollisionLayer = 0, CollisionMask = 0,
                HoldSeconds = () => FinaleRules.IsBlackoutActive(Sim.State) && !FinaleRules.IsStepDone(Sim.State, BlackoutStep.HaldenBlackStart) ? 1.6f : 0f,
                Prompt = () => FinaleRules.IsStepDone(Sim.State, BlackoutStep.HaldenBlackStart)
                    ? "Halden 42U Core Black-Start — OPTICAL BACKBONE LOCKED"
                    : "2034 BLACKOUT [3/3]: Throw Halden 42U Core manual cold black-start breaker",
                CanUse = () => FinaleRules.IsBlackoutActive(Sim.State) && !FinaleRules.IsStepDone(Sim.State, BlackoutStep.HaldenBlackStart),
                OnUse = () => TriggerBlackoutStep(BlackoutStep.HaldenBlackStart, _blackoutHaldenHost.GlobalPosition),
            };
            _blackoutHaldenHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.85f, 1.8f, 0.85f) } });
            _blackoutHaldenHost.AddChild(_blackoutHaldenHot);
            _dc.AddChild(_blackoutHaldenHost);
        }
    }

    private void TriggerBlackoutStep(BlackoutStep step, Vector3 at)
    {
        var (ok, msg) = FinaleRules.CompleteBlackoutStep(Sim.State, _content, step);
        Sfx.Play(ok ? "sw.throw" : "ui.no", at);
        if (ok)
        {
            var up = at.Normalized();
            Juice.Sparks(at + up * 0.9f, up, 18, new Color(1.0f, 0.78f, 0.24f), big: true);
            Juice.PunchShake(0.18f, 0.5f);
            _pip.Spot("blackout");
            if (Sim.State.Finale?.Blackout == BlackoutPhase.Resolved)
            {
                Sfx.Play("coin.chime", at);
                Juice.ConfettiBurst(at + up * 1.6f, 24);
                _pip.Spot("Exchange 0");
            }
        }
        _pip.Say(msg);
        SyncFinaleWorld();
        SyncOrbitComplex();
        SyncEventDelivery();
        RefreshViews();
    }

    private void BuildExchangeZeroStation()
    {
        _exchangeZeroHost = new Node3D { Name = "ExchangeZeroPedestal", Visible = false };
        _exchangeZeroHost.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, -6.4f, 2.2f, 0f, 0f);
        AddChild(_exchangeZeroHost);

        _exchangeZeroBeaconMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1.0f, 0.72f, 0.20f),
            EmissionEnabled = true, Emission = new Color(1.0f, 0.72f, 0.20f), EmissionEnergyMultiplier = 2.8f,
        };

        if (!Props.HasModel("site.exchange-zero"))
        {
            var iron = new StandardMaterial3D { AlbedoColor = new Color(0.34f, 0.37f, 0.39f), Metallic = 0.38f, Roughness = 0.68f };
            var ironDark = new StandardMaterial3D { AlbedoColor = new Color(0.22f, 0.24f, 0.26f), Metallic = 0.32f, Roughness = 0.74f };
            var brass = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.76f, 0.30f), Metallic = 0.58f, Roughness = 0.32f };
            var bakelite = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.86f, 0.72f), Roughness = 0.55f };
            var copper = new StandardMaterial3D { AlbedoColor = new Color(0.86f, 0.48f, 0.22f), Metallic = 0.58f, Roughness = 0.36f };
            var paperNote = new StandardMaterial3D { AlbedoColor = new Color(0.97f, 0.94f, 0.82f), Roughness = 0.88f };

            // Plinth & weathered 1983 cast-iron shell (open front recess revealing handmade brass/bakelite block)
            _exchangeZeroHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.94f, 0.14f, 0.70f) }, Position = new Vector3(0, 0.07f, 0), MaterialOverride = ironDark });
            // Back, left, right, top domed cap
            _exchangeZeroHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.84f, 1.32f, 0.14f) }, Position = new Vector3(0, 0.80f, -0.23f), MaterialOverride = iron });
            _exchangeZeroHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.12f, 1.32f, 0.58f) }, Position = new Vector3(-0.36f, 0.80f, 0f), MaterialOverride = iron });
            _exchangeZeroHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.12f, 1.32f, 0.58f) }, Position = new Vector3(0.36f, 0.80f, 0f), MaterialOverride = iron });
            _exchangeZeroHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.90f, 0.14f, 0.66f) }, Position = new Vector3(0, 1.48f, 0f), MaterialOverride = iron });
            _exchangeZeroHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.76f, 0.09f, 0.52f) }, Position = new Vector3(0, 1.585f, 0f), MaterialOverride = ironDark });

            // Inside cavity: handmade 1983 bakelite & brass master jumper block + copper drip loop
            _exchangeZeroHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.56f, 0.90f, 0.08f) }, Position = new Vector3(0, 0.82f, -0.11f), MaterialOverride = bakelite });
            for (int row = 0; row < 4; row++)
                _exchangeZeroHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.46f, 0.05f, 0.06f) }, Position = new Vector3(0, 0.52f + row * 0.20f, -0.05f), MaterialOverride = brass });
            _exchangeZeroHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.04f, 0.58f, 0.04f) }, Position = new Vector3(-0.14f, 0.80f, -0.01f), MaterialOverride = copper });
            _exchangeZeroHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.04f, 0.58f, 0.04f) }, Position = new Vector3(0.14f, 0.80f, -0.01f), MaterialOverride = copper });

            // Engraved brass top plaque above door
            _exchangeZeroHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.62f, 0.13f, 0.03f) }, Position = new Vector3(0, 1.48f, 0.33f), MaterialOverride = brass });
            _exchangeZeroHost.AddChild(new Label3D
            {
                Text = "EXCHANGE 0 · 1983",
                Position = new Vector3(0, 1.48f, 0.356f),
                FontSize = 26, PixelSize = 0.0015f,
                Modulate = new Color(0.10f, 0.07f, 0.02f), OutlineSize = 0,
            });

            // Hinged cast-iron front door (pivots open at left hinge x=-0.30, z=+0.28)
            _exchangeZeroDoorPivot = new Node3D { Name = "ExchangeZeroDoorPivot", Position = new Vector3(-0.30f, 0.80f, 0.27f) };
            _exchangeZeroDoorPivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.60f, 1.18f, 0.05f) }, Position = new Vector3(0.30f, 0, 0), MaterialOverride = iron });
            // Brass handle on outer front face
            _exchangeZeroDoorPivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.04f, 0.16f, 0.06f) }, Position = new Vector3(0.54f, 0, 0.05f), MaterialOverride = brass });
            // Inside lid pencil note (visible when door swings open!)
            _exchangeZeroDoorPivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.46f, 0.30f, 0.01f) }, Position = new Vector3(0.30f, 0.12f, -0.032f), MaterialOverride = paperNote });
            _exchangeZeroDoorPivot.AddChild(new Label3D
            {
                Text = "START HERE,\nDON'T FORGET\nTHE DRIP LOOP.\n— 1983",
                Position = new Vector3(0.30f, 0.12f, -0.042f),
                RotationDegrees = new Vector3(0, 180f, 0),
                FontSize = 22, PixelSize = 0.0013f,
                Modulate = new Color(0.14f, 0.12f, 0.10f), OutlineSize = 0,
            });
            _exchangeZeroHost.AddChild(_exchangeZeroDoorPivot);
        }

        _exchangeZeroBeacon = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.07f, Height = 0.14f, RadialSegments = 8, Rings = 6 },
            Position = new Vector3(0, 1.68f, 0),
            MaterialOverride = _exchangeZeroBeaconMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _exchangeZeroHost.AddChild(_exchangeZeroBeacon);

        _exchangeZeroStatus = new Label3D
        {
            Text = "WORK ORDER READY",
            Position = new Vector3(0, 1.585f, 0.275f),
            FontSize = 22, PixelSize = 0.0013f,
            Modulate = new Color(1.0f, 0.90f, 0.56f), OutlineSize = 3, OutlineModulate = Colors.Black,
        };
        _exchangeZeroHost.AddChild(_exchangeZeroStatus);

        _exchangeZeroHot = new Interactable
        {
            Name = "ExchangeZeroOpenHot",
            Position = new Vector3(0, 0.95f, 0.36f),
            CollisionLayer = 0, CollisionMask = 0,
            HoldSeconds = () => FinaleRules.CanOpenExchangeZero(Sim.State) && Sim.State.Finale?.ExchangeZeroOpened != true ? 1.5f : 0f,
            Prompt = () => Sim.State.Finale?.ExchangeZeroOpened == true
                ? "Read the 1983–2035 Exchange 0 Epilogue Dossier (Open Sandbox active)"
                : FinaleRules.CanOpenExchangeZero(Sim.State)
                    ? "Unbolt Exchange 0 cast-iron lid & read the 1983 note inside"
                    : "Exchange 0 — Finish the work order steps first",
            CanUse = () => FinaleRules.CanOpenExchangeZero(Sim.State),
            OnUse = () =>
            {
                bool first = Sim.State.Finale?.ExchangeZeroOpened != true;
                var (ok, msg) = FinaleRules.OpenExchangeZero(Sim.State, _content);
                if (!ok) { Sfx.Play("ui.no", _exchangeZeroHost.GlobalPosition); _pip.Say(msg); return; }
                Sfx.Play(first ? "coin.chime" : "paper.page", _exchangeZeroHost.GlobalPosition);
                if (first)
                {
                    var up = _exchangeZeroHost.GlobalBasis.Y.Normalized();
                    Juice.Sparks(_exchangeZeroHost.GlobalPosition + up * 1.0f, _exchangeZeroHost.GlobalBasis.Z, 22, new Color(1.0f, 0.84f, 0.34f), big: true);
                    Juice.ConfettiBurst(_exchangeZeroHost.GlobalPosition + up * 1.8f, 30);
                }
                _pip.Say(msg);
                SyncFinaleWorld();
                SyncEventDelivery();
                if (_epiloguePaper is not null)
                {
                    _epiloguePaperView?.Rebuild();
                    Lift(_epiloguePaper);
                }
            },
        };
        _exchangeZeroHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.1f, 1.7f, 0.85f) } });
        _exchangeZeroHost.AddChild(_exchangeZeroHot);
    }

    private void BuildEpilogueDeskDossier(Node3D room)
    {
        float back = -RoomBuilder.D / 2 + 0.1f;
        var brassBase = new StandardMaterial3D { AlbedoColor = new Color(0.86f, 0.70f, 0.24f), Metallic = 0.65f, Roughness = 0.30f };
        var leather = new StandardMaterial3D { AlbedoColor = new Color(0.16f, 0.28f, 0.22f), Roughness = 0.62f };
        var cream = new StandardMaterial3D { AlbedoColor = new Color(0.97f, 0.94f, 0.84f), Roughness = 0.84f };

        // Propped cleanly in front of the Answering Machine (full game only — DemoCard only exists in --demo!)
        _epilogueDeskHost = new Node3D
        {
            Name = "DeskEpilogueDossier",
            Position = new Vector3(0.72f, 0.742f, back + 0.55f),
            RotationDegrees = new Vector3(0, 6f, 0),
            Visible = false,
        };
        _epilogueDeskHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.24f, 0.016f, 0.09f) }, Position = new Vector3(0, 0.008f, 0), MaterialOverride = brassBase });
        var tilt = new Node3D { Position = new Vector3(0, 0.10f, -0.01f), RotationDegrees = new Vector3(-20f, 0, 0) };
        tilt.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.22f, 0.175f, 0.018f) }, MaterialOverride = leather });
        tilt.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.185f, 0.14f, 0.004f) }, Position = new Vector3(0, 0.004f, 0.011f), MaterialOverride = cream });
        tilt.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.16f, 0.028f, 0.005f) }, Position = new Vector3(0, 0.048f, 0.014f), MaterialOverride = brassBase });
        tilt.AddChild(new Label3D
        {
            Text = "EXCHANGE 0\nEPILOGUE\n1983 – 2035",
            Position = new Vector3(0, -0.012f, 0.017f),
            FontSize = 20, PixelSize = 0.00105f,
            Modulate = new Color(0.12f, 0.18f, 0.14f), OutlineSize = 0,
        });
        _epilogueDeskHost.AddChild(tilt);

        _epilogueDeskHot = new Interactable
        {
            Name = "DeskEpilogueDossierHot",
            Position = new Vector3(0, 0.10f, 0),
            CollisionLayer = 0, CollisionMask = 0,
            Prompt = () => "Lift the 1983–2035 Exchange 0 Epilogue Dossier (scroll wheel for Page 2)",
            CanUse = () => Sim.State.Finale?.ExchangeZeroOpened == true,
            OnUse = () =>
            {
                if (_epiloguePaper is null) return;
                _epiloguePaperView?.Rebuild();
                Lift(_epiloguePaper);
            },
        };
        _epilogueDeskHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.26f, 0.22f, 0.16f) } });
        _epilogueDeskHost.AddChild(_epilogueDeskHot);
        room.AddChild(_epilogueDeskHost);

        _epiloguePaperView = new NezPaperView
        {
            Sim = Sim, Content = _content, Planet = _planet,
            Kind = NezPaperView.PaperKind.EpilogueDossier,
            OnChanged = msg => { _pip.Say(msg); SyncFinaleWorld(); },
        };
        _epilogueScreen = WorldScreen.Create(_epiloguePaperView, 0.38f, glows: false);
        _epilogueScreen.Position = new Vector3(0, 0.06f, 0);
        _epilogueScreen.Visible = false;
        _epilogueDeskHot.AddChild(_epilogueScreen);
        _epiloguePaperView.Show(InterfaceTier.Paper);
        _epiloguePaper = Paper(_epilogueDeskHot, _epilogueScreen, "the Exchange 0 Epilogue Dossier", () => InterfaceTier.Paper, new Color(0.16f, 0.28f, 0.22f), 0.016f, fill: 0.50f);
        _epiloguePaper.PickedUp += _ => _epilogueScreen.Visible = true;
    }

    private void SyncFinaleWorld()
    {
        var s = Sim.State;
        bool act8 = FinaleRules.IsUnlocked(s);
        bool blackout = FinaleRules.IsBlackoutActive(s);

        if (_port5GHost is not null)
            _port5GHost.Visible = act8 && ProjectRules.Done(s, FinaleRules.Port5GProjectId);

        if (_sensorMeshHost is not null)
        {
            bool built = act8 && ProjectRules.Done(s, FinaleRules.SensorMeshProjectId);
            _sensorMeshHost.Visible = built;
            if (_sensorMeshHot is not null) _sensorMeshHot.CollisionLayer = built ? 2u : 0u;
            if (_sensorMeshStatus is not null)
            {
                _sensorMeshStatus.Text = blackout
                    ? "CITY SENSOR MESH · BLACKOUT"
                    : FinaleRules.CanServiceSensorMesh(s) ? "CITY SENSOR MESH · CALIBRATE" : "CITY SENSOR MESH · LIVE";
            }
        }

        if (_blackoutSwitchHost is not null)
        {
            bool show = blackout && !FinaleRules.IsStepDone(s, BlackoutStep.RoomSwitchboard);
            _blackoutSwitchHost.Visible = blackout;
            if (_blackoutSwitchHot is not null) _blackoutSwitchHot.CollisionLayer = blackout ? 2u : 0u;
            if (_blackoutSwitchLedMat is not null)
            {
                var col = show ? new Color(1.0f, 0.22f, 0.12f) : new Color(0.20f, 0.96f, 0.44f);
                _blackoutSwitchLedMat.AlbedoColor = col;
                _blackoutSwitchLedMat.Emission = col;
            }
        }

        if (_blackoutCopperHost is not null)
        {
            bool show = blackout && !FinaleRules.IsStepDone(s, BlackoutStep.StreetCopper);
            _blackoutCopperHost.Visible = blackout;
            if (_blackoutCopperHot is not null) _blackoutCopperHot.CollisionLayer = blackout ? 2u : 0u;
            if (_blackoutCopperLedMat is not null)
            {
                var col = show ? new Color(1.0f, 0.45f, 0.12f) : new Color(0.20f, 0.96f, 0.44f);
                _blackoutCopperLedMat.AlbedoColor = col;
                _blackoutCopperLedMat.Emission = col;
            }
        }

        if (_blackoutHaldenHost is not null)
        {
            bool show = blackout && !FinaleRules.IsStepDone(s, BlackoutStep.HaldenBlackStart);
            _blackoutHaldenHost.Visible = blackout;
            if (_blackoutHaldenHot is not null) _blackoutHaldenHot.CollisionLayer = blackout ? 2u : 0u;
            if (_blackoutHaldenLedMat is not null)
            {
                var col = show ? new Color(1.0f, 0.18f, 0.10f) : new Color(0.20f, 0.96f, 0.44f);
                _blackoutHaldenLedMat.AlbedoColor = col;
                _blackoutHaldenLedMat.Emission = col;
            }
        }

        if (_exchangeZeroHost is not null)
        {
            bool postBlackout = act8 && s.Finale?.Blackout == BlackoutPhase.Resolved;
            bool opened = s.Finale?.ExchangeZeroOpened == true;
            bool canInteract = FinaleRules.CanOpenExchangeZero(s);
            _exchangeZeroHost.Visible = postBlackout;
            if (_exchangeZeroHot is not null) _exchangeZeroHot.CollisionLayer = canInteract ? 2u : 0u;
            if (_exchangeZeroDoorPivot is not null)
                _exchangeZeroDoorPivot.RotationDegrees = new Vector3(0, opened ? -112f : 0f, 0);
            if (_exchangeZeroStatus is not null)
            {
                _exchangeZeroStatus.Text = opened
                    ? "EXCHANGE 0 · OPEN SANDBOX"
                    : canInteract ? "EXCHANGE 0 · UNBOLT LID" : "EXCHANGE 0 · 1983 PEDESTAL";
            }
            if (_exchangeZeroBeaconMat is not null)
            {
                var col = opened ? new Color(1.0f, 0.86f, 0.32f) : new Color(1.0f, 0.56f, 0.16f);
                _exchangeZeroBeaconMat.AlbedoColor = col;
                _exchangeZeroBeaconMat.Emission = col;
            }
        }

        if (_epilogueDeskHost is not null)
        {
            bool show = !IsDemo && act8 && s.Finale?.ExchangeZeroOpened == true;
            _epilogueDeskHost.Visible = show;
            if (_epilogueDeskHot is not null) _epilogueDeskHot.CollisionLayer = show ? 2u : 0u;
        }

        // Restore normal HQ room lighting whenever Blackout is NOT active
        if (!blackout)
        {
            if (_hqRoomLamp is not null) { _hqRoomLamp.LightColor = new Color(1f, 0.82f, 0.6f); _hqRoomLamp.LightEnergy = 1.2f; }
            if (_hqDeskLamp is not null) { _hqDeskLamp.LightColor = new Color(1f, 0.7f, 0.45f); _hqDeskLamp.LightEnergy = 0.5f; }
        }
    }

    private void TickFinaleWorld(float dt)
    {
        if (!FinaleRules.IsUnlocked(Sim.State)) return;
        _finalePulseT += dt;

        // Blinking 5G crown strobes
        float strobe = Mathf.Sin(_finalePulseT * 4.5f) > 0.6f ? 4.4f : 0.4f;
        if (_port5GStrobeMat is not null && _port5GHost is { Visible: true })
            _port5GStrobeMat.EmissionEnergyMultiplier = FinaleRules.IsBlackoutActive(Sim.State) ? 0.1f : strobe;
        if (_sensorMeshStrobeMat is not null && _sensorMeshHost is { Visible: true })
            _sensorMeshStrobeMat.EmissionEnergyMultiplier = FinaleRules.IsBlackoutActive(Sim.State) ? 0.1f : strobe;

        // Exchange 0 beacon pulse
        if (_exchangeZeroBeaconMat is not null && _exchangeZeroHost is { Visible: true })
            _exchangeZeroBeaconMat.EmissionEnergyMultiplier = 1.4f + 2.0f * (0.5f + 0.5f * Mathf.Sin(_finalePulseT * 3.2f));

        // 2034 Blackout dramatic amber emergency room lighting & pulsing red recovery beacons
        if (FinaleRules.IsBlackoutActive(Sim.State))
        {
            float emergency = 1.6f + 2.2f * (0.5f + 0.5f * Mathf.Sin(_finalePulseT * 6.5f));
            if (_blackoutSwitchLedMat is not null) _blackoutSwitchLedMat.EmissionEnergyMultiplier = emergency;
            if (_blackoutCopperLedMat is not null) _blackoutCopperLedMat.EmissionEnergyMultiplier = emergency;
            if (_blackoutHaldenLedMat is not null) _blackoutHaldenLedMat.EmissionEnergyMultiplier = emergency;

            float flicker = 0.28f + 0.09f * Mathf.Sin(_finalePulseT * 11.0f) + 0.05f * Mathf.Sin(_finalePulseT * 23.0f);
            if (_hqRoomLamp is not null)
            {
                _hqRoomLamp.LightColor = new Color(1.0f, 0.44f, 0.18f);
                _hqRoomLamp.LightEnergy = flicker;
            }
            if (_hqDeskLamp is not null)
            {
                _hqDeskLamp.LightColor = new Color(1.0f, 0.52f, 0.20f);
                _hqDeskLamp.LightEnergy = 0.65f;
            }
        }
    }

    private async Task FinaleShots(string path, Camera3D cam)
    {
        var s = Sim.State;
        while (s.ActIndex < 8) Sim.GodNextAct();
        foreach (var p in _content.Projects.Where(p => p.Act < 8 && !ProjectRules.IsOptional(p)))
        {
            ProjectRules.Finish(s, _content, p);
            if (p.Reward.Region > 0) s.RegionSigned[p.Id] = p.Reward.Region;
        }
        s.Cash = Math.Max(s.Cash, 220_000);
        PlatformRules.DecidePrivacy(s, PrivacyStance.ProtectCustomers);
        PlatformRules.CompleteRegulatorVisit(s);
        PlatformRules.DecideNezFork(s, NezForkChoice.ContestNadir);
        OrbitRules.BuildGroundDish(s);
        OrbitRules.LaunchSatellite(s);
        OrbitRules.EnableSolarShield(s);

        ProjectRules.Finish(s, _content, _content.Project(FinaleRules.Port5GProjectId)!);
        ProjectRules.Finish(s, _content, _content.Project(FinaleRules.SensorMeshProjectId)!);
        FinaleRules.ServiceSensorMesh(s);

        _holdClock = true;
        s.Minute = 240; // bright 10:00 morning sun
        RefreshViews();
        SyncPlatformWorld();
        SyncOrbitComplex();
        SyncFinaleWorld();
        await Frames(8);

        var cur = cam.Current;
        cam.Current = true;

        // 1. City Sensor Mesh 5G monopole on Main Street
        if (_sensorMeshHost is not null)
        {
            var look = _sensorMeshHost.GlobalPosition + _sensorMeshHost.GlobalBasis.Y * 2.8f;
            var eye = _sensorMeshHost.GlobalPosition + _sensorMeshHost.GlobalBasis.Z * 6.5f + _sensorMeshHost.GlobalBasis.X * 2.6f + _sensorMeshHost.GlobalBasis.Y * 2.4f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, _sensorMeshHost.GlobalBasis.Y.Normalized()), eye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-finale-5g.png"));
            GD.Print("SHOT finale-5g saved");
        }

        // 2. 2034 Blackout active inside 1983 HQ Room (emergency amber lighting + 1983 Switchboard Manual Patch)
        ProjectRules.Finish(s, _content, _content.Project(FinaleRules.SolarSafeProjectId)!);
        SyncFinaleWorld();
        TickFinaleWorld(0.25f);
        await Frames(8);
        {
            var room = _town.Hq;
            float back = -RoomBuilder.D / 2 + 0.1f;
            var look = room.ToGlobal(new Vector3(-1.12f, 1.15f, back + 0.10f));
            var eye = room.ToGlobal(new Vector3(-0.75f, 1.48f, back + 2.05f));
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, room.GlobalBasis.Y.Normalized()), eye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-finale-blackout.png"));
            GD.Print("SHOT finale-blackout saved");
        }

        // 3. Complete Blackout -> finish Exchange 0 -> swing cast-iron lid open revealing handwritten 1983 note!
        FinaleRules.CompleteBlackoutStep(s, _content, BlackoutStep.RoomSwitchboard);
        FinaleRules.CompleteBlackoutStep(s, _content, BlackoutStep.StreetCopper);
        FinaleRules.CompleteBlackoutStep(s, _content, BlackoutStep.HaldenBlackStart);
        ProjectRules.Finish(s, _content, _content.Project(FinaleRules.ExchangeZeroProjectId)!);
        FinaleRules.OpenExchangeZero(s, _content);
        RefreshViews();
        SyncFinaleWorld();
        await Frames(8);

        if (_exchangeZeroHost is not null)
        {
            var look = _exchangeZeroHost.GlobalPosition + _exchangeZeroHost.GlobalBasis.Y * 0.92f - _exchangeZeroHost.GlobalBasis.X * 0.12f;
            var eye = _exchangeZeroHost.GlobalPosition + _exchangeZeroHost.GlobalBasis.Z * 1.95f + _exchangeZeroHost.GlobalBasis.X * 0.72f + _exchangeZeroHost.GlobalBasis.Y * 1.18f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, _exchangeZeroHost.GlobalBasis.Y.Normalized()), eye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-finale-exchange0.png"));
            GD.Print("SHOT finale-exchange0 saved");
        }

        // 4. Epilogue Dossier held in hand (WorldScreen crisp close-up reading real lifetime Ledger/Milestones/Choices)
        if (_epilogueScreen is not null && _epiloguePaperView is not null && _epilogueDeskHost is not null)
        {
            _epiloguePaperView.Rebuild();
            _epilogueScreen.Visible = true;
            var room = _town.Hq;
            float back = -RoomBuilder.D / 2 + 0.1f;
            _epilogueScreen.GlobalTransform = new Transform3D(room.GlobalBasis, room.ToGlobal(new Vector3(0.45f, 1.48f, back + 1.05f)));
            await Frames(6);
            var look = _epilogueScreen.GlobalPosition;
            var eye = look + room.GlobalBasis.Z * 0.50f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, room.GlobalBasis.Y.Normalized()), eye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-finale-epilogue.png"));
            GD.Print("SHOT finale-epilogue saved");
        }

        cam.Current = cur;
        _holdClock = false;
    }
}
