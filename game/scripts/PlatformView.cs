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
/// FULL3 Act 7 Complete — The Platform (2015–20):
/// - HQ Desk Confidential Data Privacy folder (HeldPaper [1] Burn &amp; Zero-Logs / [2] Sign Telemetry Brokerage)
/// - HQ Desk NezTel Merger Fax (HeldPaper [1] Contest Nadir / [2] Merge into Joint National Platform)
/// - Communications Regulator Inspector NPC standing outside HQ with a clipboard after privacy decision
/// - Operational Glasspan Solar Modular DC station at Halden (-38, -14) with wp-cool / wp-power chiller tuning
///   (uses real site.solar-dc .glb via ProjectSiteView once FULL1 merges, or rich low-poly stand-in here)
/// - Operational Town Edge CDN Cabinet on Main Street (11.8, 11.2) with wp-rack / wp-fibre vent &amp; splice maintenance
/// - --shots=act7 visual verification suite (solar DC, edge CDN, Halden Alarm Storm rack, HQ privacy/merger desk)
/// Zero floating HUD (INWORLD OK).
/// </summary>
public partial class GameRoot
{
    private Node3D? _privacyDeskHost;
    private Interactable? _privacyDeskHot;
    private MeshInstance3D? _privacyStampMesh;
    private StandardMaterial3D? _privacyStampMat;
    private NezPaperView? _privacyPaperView;
    private WorldScreen? _privacyScreen;
    private HeldPaper? _privacyPaper;

    private Node3D? _nezForkDeskHost;
    private Interactable? _nezForkDeskHot;
    private MeshInstance3D? _nezForkLamp;
    private StandardMaterial3D? _nezForkLampMat;
    private NezPaperView? _nezForkPaperView;
    private WorldScreen? _nezForkScreen;
    private HeldPaper? _nezForkPaper;

    private Node3D? _regulatorHost;
    private Interactable? _regulatorHot;
    private Label3D? _regulatorPlate;

    private Node3D? _solarDcHost;
    private Node3D? _solarDcStandin;
    private Interactable? _solarDcCoolHot;
    private Label3D? _solarDcStatus;

    private Node3D? _edgeCdnHost;
    private Node3D? _edgeCdnStandin;
    private Interactable? _edgeCdnHot;
    private MeshInstance3D? _edgeCdnLed;
    private StandardMaterial3D? _edgeCdnLedMat;
    private Label3D? _edgeCdnStatus;

    private float _platformPulseT;

    private void BuildPlatformWorld(Node3D room)
    {
        BuildPlatformDeskPapers(room);
        BuildRegulatorInspector();
        BuildSolarDcStation();
        BuildEdgeCdnStation();
    }

    private void BuildPlatformDeskPapers(Node3D room)
    {
        float back = -RoomBuilder.D / 2 + 0.1f;
        var brassTray = new StandardMaterial3D { AlbedoColor = new Color(0.76f, 0.58f, 0.22f), Metallic = 0.6f, Roughness = 0.35f };

        // 1. Confidential Data Privacy Folder in upright brass desk holder (clear of FieldManual & Company Notebook)
        _privacyDeskHost = new Node3D
        {
            Name = "DeskPrivacyFolder",
            Position = new Vector3(1.58f, 0.742f, back + 0.79f),
            RotationDegrees = new Vector3(0, 8f, 0),
            Visible = false,
        };
        var manila = new StandardMaterial3D { AlbedoColor = new Color(0.86f, 0.72f, 0.44f), Roughness = 0.82f };
        var paper = new StandardMaterial3D { AlbedoColor = new Color(0.96f, 0.94f, 0.88f), Roughness = 0.88f };
        _privacyStampMat = new StandardMaterial3D { AlbedoColor = new Color(0.78f, 0.16f, 0.14f), Roughness = 0.55f };
        _privacyDeskHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.24f, 0.016f, 0.10f) }, Position = new Vector3(0, 0.008f, 0), MaterialOverride = brassTray });
        var privTilt = new Node3D { Position = new Vector3(0, 0.095f, -0.01f), RotationDegrees = new Vector3(-22f, 0f, 0f) };
        privTilt.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.21f, 0.17f, 0.018f) }, MaterialOverride = manila });
        privTilt.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.18f, 0.145f, 0.004f) }, Position = new Vector3(0, 0.005f, 0.011f), MaterialOverride = paper });
        _privacyStampMesh = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.15f, 0.036f, 0.004f) },
            Position = new Vector3(0, 0.045f, 0.014f),
            MaterialOverride = _privacyStampMat,
        };
        privTilt.AddChild(_privacyStampMesh);
        privTilt.AddChild(new Label3D
        {
            Text = "DATA PRIVACY\nDOSSIER",
            Position = new Vector3(0, -0.015f, 0.018f),
            FontSize = 22, PixelSize = 0.0011f,
            Modulate = new Color(0.20f, 0.12f, 0.06f), OutlineSize = 0,
        });
        _privacyDeskHost.AddChild(privTilt);

        _privacyDeskHot = new Interactable
        {
            Name = "DeskPrivacyFolderHot",
            Position = new Vector3(0, 0.09f, 0),
            CollisionLayer = 0, CollisionMask = 0,
            Prompt = () =>
            {
                var st = Sim.State.Platform?.Privacy ?? PrivacyStance.Undecided;
                return st == PrivacyStance.Undecided
                    ? "Lift Confidential Data Privacy folder ([1] Burn & Zero-Logs / [2] Sign Telemetry Deal)"
                    : $"Read Data Privacy Charter ({PlatformRules.PrivacyLabel(st)})";
            },
            CanUse = () => PlatformRules.IsUnlocked(Sim.State),
            OnUse = () =>
            {
                if (_privacyPaper is null) return;
                _privacyPaperView?.Rebuild();
                Lift(_privacyPaper);
            },
        };
        _privacyDeskHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.24f, 0.22f, 0.16f) } });
        _privacyDeskHost.AddChild(_privacyDeskHot);
        room.AddChild(_privacyDeskHost);

        _privacyPaperView = new NezPaperView
        {
            Sim = Sim, Content = _content, Planet = _planet,
            Kind = NezPaperView.PaperKind.PrivacyFolder,
            OnChanged = msg => { _pip.Say(msg); SyncPlatformWorld(); SyncEventDelivery(); },
        };
        _privacyScreen = WorldScreen.Create(_privacyPaperView, 0.36f, glows: false);
        _privacyScreen.Position = new Vector3(0, 0.05f, 0);
        _privacyScreen.Visible = false;
        _privacyDeskHot.AddChild(_privacyScreen);
        _privacyPaperView.Show(InterfaceTier.Paper);
        _privacyPaper = Paper(_privacyDeskHot, _privacyScreen, "the Data Privacy folder", () => InterfaceTier.Paper, new Color(0.56f, 0.24f, 0.14f), 0.014f, fill: 0.48f);
        _privacyPaper.PickedUp += _ => _privacyScreen.Visible = true;

        // 2. NezTel Merger Fax in upright brass desk holder right beside Privacy Folder (clear of Notebook & Fax)
        _nezForkDeskHost = new Node3D
        {
            Name = "DeskNezMergerFax",
            Position = new Vector3(1.88f, 0.742f, back + 0.79f),
            RotationDegrees = new Vector3(0, -10f, 0),
            Visible = false,
        };
        var faxPaper = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.96f, 0.98f), Roughness = 0.80f };
        var faxBand = new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.24f, 0.48f), Roughness = 0.55f };
        _nezForkLampMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.96f, 0.38f, 0.16f),
            EmissionEnabled = true, Emission = new Color(0.96f, 0.38f, 0.16f), EmissionEnergyMultiplier = 2.4f,
        };
        _nezForkDeskHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.24f, 0.016f, 0.10f) }, Position = new Vector3(0, 0.008f, 0), MaterialOverride = brassTray });
        var faxTilt = new Node3D { Position = new Vector3(0, 0.095f, -0.01f), RotationDegrees = new Vector3(-22f, 0f, 0f) };
        faxTilt.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.21f, 0.17f, 0.012f) }, MaterialOverride = faxPaper });
        faxTilt.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.19f, 0.036f, 0.004f) }, Position = new Vector3(0, 0.055f, 0.009f), MaterialOverride = faxBand });
        _nezForkLamp = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.016f, Height = 0.032f, RadialSegments = 8, Rings = 6 },
            Position = new Vector3(0.075f, 0.055f, 0.016f),
            MaterialOverride = _nezForkLampMat,
        };
        faxTilt.AddChild(_nezForkLamp);
        faxTilt.AddChild(new Label3D
        {
            Text = "NEZTEL\nMERGER FAX",
            Position = new Vector3(0, -0.012f, 0.015f),
            FontSize = 22, PixelSize = 0.0011f,
            Modulate = new Color(0.10f, 0.18f, 0.36f), OutlineSize = 0,
        });
        _nezForkDeskHost.AddChild(faxTilt);

        _nezForkDeskHot = new Interactable
        {
            Name = "DeskNezMergerFaxHot",
            Position = new Vector3(0, 0.09f, 0),
            CollisionLayer = 0, CollisionMask = 0,
            Prompt = () =>
            {
                var st = Sim.State.Platform?.NezFork ?? NezForkChoice.Undecided;
                return st == NezForkChoice.Undecided
                    ? "Lift NezTel Merger Fax ([1] Contest Nadir / [2] Countersign Joint Platform)"
                    : $"Read NezTel Reply Fax ({PlatformRules.NezForkLabel(st)})";
            },
            CanUse = () => PlatformRules.IsUnlocked(Sim.State),
            OnUse = () =>
            {
                if (_nezForkPaper is null) return;
                _nezForkPaperView?.Rebuild();
                Lift(_nezForkPaper);
            },
        };
        _nezForkDeskHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.24f, 0.22f, 0.16f) } });
        _nezForkDeskHost.AddChild(_nezForkDeskHot);
        room.AddChild(_nezForkDeskHost);

        _nezForkPaperView = new NezPaperView
        {
            Sim = Sim, Content = _content, Planet = _planet,
            Kind = NezPaperView.PaperKind.NezMergerFax,
            OnChanged = msg => { _pip.Say(msg); SyncPlatformWorld(); SyncEventDelivery(); },
        };
        _nezForkScreen = WorldScreen.Create(_nezForkPaperView, 0.36f, glows: false);
        _nezForkScreen.Position = new Vector3(0, 0.05f, 0);
        _nezForkScreen.Visible = false;
        _nezForkDeskHot.AddChild(_nezForkScreen);
        _nezForkPaperView.Show(InterfaceTier.Paper);
        _nezForkPaper = Paper(_nezForkDeskHot, _nezForkScreen, "NezTel's merger fax", () => InterfaceTier.Paper, new Color(0.12f, 0.24f, 0.44f), 0.014f, fill: 0.48f);
        _nezForkPaper.PickedUp += _ => _nezForkScreen.Visible = true;
    }

    private void BuildRegulatorInspector()
    {
        _regulatorHost = new Node3D { Name = "RegulatorInspector", Visible = false };
        var coat = new StandardMaterial3D { AlbedoColor = new Color(0.14f, 0.18f, 0.28f), Roughness = 0.78f };
        var skin = new StandardMaterial3D { AlbedoColor = new Color(0.86f, 0.72f, 0.60f), Roughness = 0.72f };
        var board = new StandardMaterial3D { AlbedoColor = new Color(0.54f, 0.34f, 0.16f), Roughness = 0.65f };
        var sheet = new StandardMaterial3D { AlbedoColor = new Color(0.96f, 0.95f, 0.88f), Roughness = 0.85f };
        var brass = new StandardMaterial3D { AlbedoColor = new Color(0.86f, 0.70f, 0.26f), Metallic = 0.55f, Roughness = 0.35f };

        _regulatorHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.46f, 0.88f, 0.28f) }, Position = new Vector3(0, 1.12f, 0), MaterialOverride = coat });
        _regulatorHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.16f, 0.68f, 0.18f) }, Position = new Vector3(-0.12f, 0.34f, 0), MaterialOverride = coat });
        _regulatorHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.16f, 0.68f, 0.18f) }, Position = new Vector3(0.12f, 0.34f, 0), MaterialOverride = coat });
        _regulatorHost.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.15f, Height = 0.30f, RadialSegments = 10, Rings = 8 }, Position = new Vector3(0, 1.72f, 0), MaterialOverride = skin });
        // Official clipboard in hand
        _regulatorHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.28f, 0.36f, 0.03f) }, Position = new Vector3(0.24f, 1.15f, 0.24f), RotationDegrees = new Vector3(-24f, -15f, 0), MaterialOverride = board });
        _regulatorHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.24f, 0.31f, 0.01f) }, Position = new Vector3(0.24f, 1.16f, 0.26f), RotationDegrees = new Vector3(-24f, -15f, 0), MaterialOverride = sheet });
        _regulatorHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.10f, 0.04f, 0.04f) }, Position = new Vector3(0.24f, 1.32f, 0.21f), MaterialOverride = brass });

        _regulatorPlate = new Label3D
        {
            Text = "COMMUNICATIONS\nREGULATOR",
            Position = new Vector3(0, 2.08f, 0),
            FontSize = 26, PixelSize = 0.0018f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Modulate = new Color(0.98f, 0.90f, 0.62f), OutlineSize = 5, OutlineModulate = Colors.Black,
        };
        _regulatorHost.AddChild(_regulatorPlate);

        _regulatorHot = new Interactable
        {
            Name = "RegulatorClipboardHot",
            Position = new Vector3(0, 1.1f, 0.15f),
            CollisionLayer = 0, CollisionMask = 0,
            Prompt = () => Sim.State.Platform?.Privacy == PrivacyStance.ProtectCustomers
                ? "Meet Communications Regulator — sign Zero-Logs commendation (+$800 grant)"
                : "Meet Communications Regulator — sign telemetry compliance audit (-$3,500 fine)",
            CanUse = () => Sim.State.Platform?.RegulatorVisitPending == true,
            OnUse = () =>
            {
                var (ok, msg) = PlatformRules.CompleteRegulatorVisit(Sim.State);
                Sfx.Play(ok && Sim.State.Platform.Privacy == PrivacyStance.ProtectCustomers ? "coin.chime" : "paper.page", _regulatorHost.GlobalPosition);
                if (ok && Sim.State.Platform.Privacy == PrivacyStance.ProtectCustomers)
                    Juice.ConfettiBurst(_regulatorHost.GlobalPosition + _regulatorHost.GlobalBasis.Y * 1.8f, 16);
                _pip.Say(msg);
                SyncPlatformWorld();
                SyncEventDelivery();
            },
        };
        _regulatorHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.85f, 1.9f, 0.85f) } });
        _regulatorHost.AddChild(_regulatorHot);

        _regulatorHost.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 3.4f, 11.4f, 180f, 0f);
        AddChild(_regulatorHost);
    }

    private void BuildSolarDcStation()
    {
        if (_planet.SiteById("halden") is not { } halden) return;
        _solarDcHost = new Node3D { Name = "GlasspanSolarDcStation", Visible = false };
        _solarDcHost.GlobalTransform = TownBuilder.Place(_planet, halden, -38f, -14f, 0f, 0f);
        AddChild(_solarDcHost);

        // If FULL1's site.solar-dc .glb is NOT on this lane yet, render a detailed low-poly solar modular hall stand-in.
        // Once FULL1 merges into master, ProjectSiteView renders the real .glb and we avoid doubling geometry.
        if (!Props.HasModel("site.solar-dc"))
        {
            _solarDcStandin = BuildSolarDcStandin();
            _solarDcHost.AddChild(_solarDcStandin);
        }

        _solarDcStatus = new Label3D
        {
            Text = "GLASSPAN SOLAR DC · ONLINE",
            Position = new Vector3(0.55f, 2.06f, 1.72f),
            FontSize = 30, PixelSize = 0.0022f,
            Modulate = new Color(0.56f, 0.98f, 0.72f), OutlineSize = 5, OutlineModulate = Colors.Black,
        };
        _solarDcHost.AddChild(_solarDcStatus);

        // wp-cool / wp-power chiller & PV inverter tuning panel
        _solarDcCoolHot = new Interactable
        {
            Name = "SolarDcChillerTuning",
            Position = new Vector3(2.8f, 1.25f, 2.45f),
            CollisionLayer = 0, CollisionMask = 0,
            HoldSeconds = () => Sim.State.Platform?.SolarDcTuned == true ? 0f : 1.2f,
            Prompt = () => Sim.State.Platform?.SolarDcTuned == true
                ? "Glasspan Solar DC — Chillers & PV Inverters peak-tuned (-$650/mo power)"
                : "Tune Glasspan Solar DC evaporative chillers & PV inverters (+$450 rebate, -$650/mo power)",
            CanUse = () => PlatformRules.IsUnlocked(Sim.State) && ProjectRules.Done(Sim.State, PlatformRules.SolarDcProjectId) && Sim.State.Platform?.SolarDcTuned != true,
            OnUse = () =>
            {
                var (ok, msg) = PlatformRules.TuneSolarDc(Sim.State);
                Sfx.Play(ok ? "work.done" : "ui.no", _solarDcHost.GlobalPosition);
                if (ok)
                {
                    var up = _solarDcHost.GlobalBasis.Y.Normalized();
                    Juice.Sparks(_solarDcCoolHot!.GlobalPosition, up, 16, new Color(0.32f, 0.98f, 0.65f), big: true);
                    Juice.RingPulse(_solarDcHost.GlobalPosition + up * 1.4f, new Color(0.30f, 0.95f, 0.68f), 7f, 0.6f, up);
                }
                _pip.Say(msg);
                SyncPlatformWorld();
            },
        };
        _solarDcCoolHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.1f, 1.8f, 0.8f) } });
        _solarDcHost.AddChild(_solarDcCoolHot);
    }

    private void BuildEdgeCdnStation()
    {
        _edgeCdnHost = new Node3D { Name = "TownEdgeCdnStation", Visible = false };
        _edgeCdnHost.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 14.6f, 11.2f, 0f, 0f);
        AddChild(_edgeCdnHost);

        if (!Props.HasModel("site.edge-cdn"))
        {
            _edgeCdnStandin = BuildEdgeCdnStandin();
            _edgeCdnHost.AddChild(_edgeCdnStandin);
        }

        _edgeCdnLedMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.24f, 0.96f, 0.45f),
            EmissionEnabled = true, Emission = new Color(0.24f, 0.96f, 0.45f), EmissionEnergyMultiplier = 2.6f,
        };
        _edgeCdnLed = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.04f, 0.03f) },
            Position = new Vector3(0.34f, 1.38f, 0.45f),
            MaterialOverride = _edgeCdnLedMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        _edgeCdnHost.AddChild(_edgeCdnLed);

        _edgeCdnStatus = new Label3D
        {
            Text = "EDGE CDN · 3.8 ms HIT",
            Position = new Vector3(0, 1.80f, 0.45f),
            FontSize = 24, PixelSize = 0.0016f,
            Modulate = new Color(0.68f, 0.98f, 0.82f), OutlineSize = 4, OutlineModulate = Colors.Black,
        };
        _edgeCdnHost.AddChild(_edgeCdnStatus);

        // wp-rack / wp-fibre vent & splice maintenance spot
        _edgeCdnHot = new Interactable
        {
            Name = "EdgeCdnMaintenance",
            Position = new Vector3(0, 1.05f, 0.56f),
            CollisionLayer = 0, CollisionMask = 0,
            HoldSeconds = () => PlatformRules.CanServiceEdgeCdn(Sim.State) ? 1.0f : 0f,
            Prompt = () => PlatformRules.CanServiceEdgeCdn(Sim.State)
                ? $"Clear leaves from Edge CDN vents & inspect yellow fibre tray (+${PlatformRules.EdgeServiceBonus} SLA bonus)"
                : "Town Edge CDN Cabinet — Vents clear, 3.8 ms local stream cache online",
            CanUse = () => PlatformRules.CanServiceEdgeCdn(Sim.State),
            OnUse = () =>
            {
                var (ok, msg) = PlatformRules.ServiceEdgeCdn(Sim.State);
                Sfx.Play(ok ? "coin.chime" : "ui.no", _edgeCdnHost.GlobalPosition);
                if (ok)
                    Juice.Sparks(_edgeCdnHost.GlobalPosition + _edgeCdnHost.GlobalBasis.Y * 1.1f, _edgeCdnHost.GlobalBasis.Z, 12, new Color(0.98f, 0.84f, 0.22f));
                _pip.Say(msg);
                SyncPlatformWorld();
            },
        };
        _edgeCdnHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.25f, 1.75f, 0.70f) } });
        _edgeCdnHost.AddChild(_edgeCdnHot);
    }

    private static Node3D BuildSolarDcStandin()
    {
        var root = new Node3D { Name = "SolarDcStandin" };
        var panelWhite = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.91f, 0.87f), Roughness = 0.62f };
        var solarBlue = new StandardMaterial3D { AlbedoColor = new Color(0.10f, 0.22f, 0.44f), Metallic = 0.45f, Roughness = 0.28f };
        var galv = new StandardMaterial3D { AlbedoColor = new Color(0.60f, 0.64f, 0.68f), Metallic = 0.45f, Roughness = 0.48f };
        var orange = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.42f, 0.12f), Roughness = 0.45f };
        var louvre = new StandardMaterial3D { AlbedoColor = new Color(0.22f, 0.25f, 0.28f), Roughness = 0.72f };
        var greenGlow = new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.96f, 0.48f), EmissionEnabled = true, Emission = new Color(0.25f, 0.96f, 0.48f), EmissionEnergyMultiplier = 2.4f };

        // Concrete plinth + modular container server hall + TELO orange stripe
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(6.6f, 0.28f, 5.2f) }, Position = new Vector3(0, 0.14f, 0), MaterialOverride = galv });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(5.8f, 2.55f, 3.8f) }, Position = new Vector3(0, 1.55f, -0.25f), MaterialOverride = panelWhite });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(5.84f, 0.24f, 3.84f) }, Position = new Vector3(0, 2.38f, -0.25f), MaterialOverride = orange });
        // Evaporative chiller louvres on east side + green breaker bar + shaded keypad door
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.42f, 1.55f, 2.2f) }, Position = new Vector3(2.96f, 1.28f, -0.25f), MaterialOverride = louvre });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.95f, 2.05f, 0.08f) }, Position = new Vector3(-1.4f, 1.28f, 1.66f), MaterialOverride = louvre });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.50f, 0.08f, 0.06f) }, Position = new Vector3(-0.35f, 1.75f, 1.68f), MaterialOverride = greenGlow });
        // Twin-row tilted photovoltaic canopy on galvanised struts (flush under solar roof)
        foreach (float x in new[] { -2.6f, 0f, 2.6f })
            foreach (float z in new[] { -1.6f, 1.4f })
                root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.14f, 2.84f, 0.14f) }, Position = new Vector3(x, 1.56f, z), MaterialOverride = galv });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(6.4f, 0.09f, 2.15f) }, Position = new Vector3(0, 3.22f, -1.05f), RotationDegrees = new Vector3(14f, 0, 0), MaterialOverride = solarBlue });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(6.4f, 0.09f, 2.15f) }, Position = new Vector3(0, 3.10f, 1.20f), RotationDegrees = new Vector3(14f, 0, 0), MaterialOverride = solarBlue });
        return root;
    }

    private static Node3D BuildEdgeCdnStandin()
    {
        var root = new Node3D { Name = "EdgeCdnStandin" };
        var plinth = new StandardMaterial3D { AlbedoColor = new Color(0.64f, 0.64f, 0.62f), Roughness = 0.88f };
        var slate = new StandardMaterial3D { AlbedoColor = new Color(0.24f, 0.28f, 0.34f), Metallic = 0.35f, Roughness = 0.48f };
        var orange = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.44f, 0.14f), Roughness = 0.45f };
        var yellow = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.82f, 0.14f), Roughness = 0.4f };
        var vent = new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.14f, 0.17f), Roughness = 0.72f };

        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.16f, 0.20f, 0.88f) }, Position = new Vector3(0, 0.10f, 0), MaterialOverride = plinth });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.04f, 1.44f, 0.78f) }, Position = new Vector3(0, 0.92f, 0), MaterialOverride = slate });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.06f, 0.12f, 0.80f) }, Position = new Vector3(0, 1.48f, 0), MaterialOverride = orange });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.06f, 0.84f, 0.52f) }, Position = new Vector3(0.52f, 0.86f, 0), MaterialOverride = vent });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.32f, 0.18f, 0.04f) }, Position = new Vector3(-0.22f, 0.88f, 0.40f), MaterialOverride = yellow });
        return root;
    }

    private void SyncPlatformWorld()
    {
        var s = Sim.State;
        bool unlocked = PlatformRules.IsUnlocked(s);

        if (_privacyDeskHost is not null)
        {
            _privacyDeskHost.Visible = unlocked;
            if (_privacyDeskHot is not null) _privacyDeskHot.CollisionLayer = unlocked ? 2u : 0u;
            if (_privacyStampMat is not null)
            {
                _privacyStampMat.AlbedoColor = s.Platform?.Privacy switch
                {
                    PrivacyStance.ProtectCustomers => new Color(0.16f, 0.56f, 0.26f),
                    PrivacyStance.MonetiseTelemetry => new Color(0.84f, 0.62f, 0.14f),
                    _ => new Color(0.76f, 0.16f, 0.14f),
                };
            }
        }

        if (_nezForkDeskHost is not null)
        {
            _nezForkDeskHost.Visible = unlocked;
            if (_nezForkDeskHot is not null) _nezForkDeskHot.CollisionLayer = unlocked ? 2u : 0u;
            if (_nezForkLamp is not null) _nezForkLamp.Visible = unlocked && (s.Platform?.NezFork ?? NezForkChoice.Undecided) == NezForkChoice.Undecided;
        }

        if (_regulatorHost is not null)
        {
            bool regHere = unlocked && s.Platform?.RegulatorVisitPending == true;
            _regulatorHost.Visible = regHere;
            if (_regulatorHot is not null) _regulatorHot.CollisionLayer = regHere ? 2u : 0u;
        }

        if (_solarDcHost is not null)
        {
            bool built = unlocked && ProjectRules.Done(s, PlatformRules.SolarDcProjectId);
            _solarDcHost.Visible = built;
            if (_solarDcCoolHot is not null) _solarDcCoolHot.CollisionLayer = built ? 2u : 0u;
            if (_solarDcStatus is not null)
                _solarDcStatus.Text = s.Platform?.SolarDcTuned == true ? "GLASSPAN SOLAR DC · PEAK TUNED" : "GLASSPAN SOLAR DC · ONLINE";
        }

        if (_edgeCdnHost is not null)
        {
            bool built = unlocked && ProjectRules.Done(s, PlatformRules.EdgeCdnProjectId);
            _edgeCdnHost.Visible = built;
            if (_edgeCdnHot is not null) _edgeCdnHot.CollisionLayer = built ? 2u : 0u;
            if (_edgeCdnStatus is not null)
                _edgeCdnStatus.Text = PlatformRules.CanServiceEdgeCdn(s) ? "EDGE CDN · CHECK VENTS" : "EDGE CDN · 3.8 ms CACHE";
        }
    }

    private void TickPlatformWorld(float dt)
    {
        if (!PlatformRules.IsUnlocked(Sim.State)) return;
        _platformPulseT += dt;
        if (_nezForkLampMat is not null && _nezForkLamp is { Visible: true })
            _nezForkLampMat.EmissionEnergyMultiplier = 1.2f + 2.0f * (0.5f + 0.5f * Mathf.Sin(_platformPulseT * 5.2f));
        if (_edgeCdnLedMat is not null && _edgeCdnHost is { Visible: true })
            _edgeCdnLedMat.EmissionEnergyMultiplier = 1.6f + 1.4f * (0.5f + 0.5f * Mathf.Sin(_platformPulseT * 3.8f));
    }

    private async Task Act7Shots(string path, Camera3D cam)
    {
        var s = Sim.State;
        while (s.ActIndex < 7) Sim.GodNextAct();
        foreach (var p in _content.Projects.Where(p => p.Act < 7 && !ProjectRules.IsOptional(p)))
        {
            ProjectRules.Finish(s, _content, p);
            if (p.Reward.Region > 0) s.RegionSigned[p.Id] = p.Reward.Region;
        }
        foreach (var pid in new[] { PlatformRules.SolarDcProjectId, PlatformRules.EdgeCdnProjectId, PlatformRules.Ring100GProjectId })
        {
            if (_content.Project(pid) is { } p7)
            {
                ProjectRules.Finish(s, _content, p7);
                if (p7.Reward.Region > 0) s.RegionSigned[p7.Id] = p7.Reward.Region;
            }
        }
        s.Cash = Math.Max(s.Cash, 120_000);
        PlatformRules.DailyTick(s);
        AlarmStormRules.TriggerStorm(s, force: true, scenarioId: "bgp-flap");
        s.Platform.RegulatorVisitPending = true;

        _holdClock = true;
        s.Minute = 240; // crisp 10:00 morning sun
        RefreshViews();
        SyncPlatformWorld();
        SyncHalden();
        await Frames(8);

        var cur = cam.Current;
        cam.Current = true;

        // 1. Glasspan Solar Modular DC beside Halden Flats
        if (_solarDcHost is not null)
        {
            var look = _solarDcHost.GlobalPosition + _solarDcHost.GlobalBasis.Y * 1.6f;
            var eye = _solarDcHost.GlobalPosition + _solarDcHost.GlobalBasis.Z * 9.5f + _solarDcHost.GlobalBasis.X * 5.2f + _solarDcHost.GlobalBasis.Y * 3.6f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, _solarDcHost.GlobalBasis.Y.Normalized()), eye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-act7-solar.png"));
            GD.Print("SHOT act7-solar saved");
        }

        // 2. Town Edge CDN cabinet + Regulator Inspector on Main Street
        if (_edgeCdnHost is not null)
        {
            var look = _edgeCdnHost.GlobalPosition + _edgeCdnHost.GlobalBasis.Y * 1.0f;
            var eye = _edgeCdnHost.GlobalPosition + _edgeCdnHost.GlobalBasis.Z * 3.8f + _edgeCdnHost.GlobalBasis.X * 1.6f + _edgeCdnHost.GlobalBasis.Y * 1.85f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, _edgeCdnHost.GlobalBasis.Y.Normalized()), eye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-act7-edge.png"));
            GD.Print("SHOT act7-edge saved");
        }

        // 3. Halden 42U Core Rack mid-Alarm Storm (cascading red LEDs + NOC syslog panel + red top beacon)
        if (_dc is not null)
        {
            var rack = _dc.CoreRack;
            var look = rack.GlobalPosition + rack.GlobalBasis.Y * 1.35f - rack.GlobalBasis.X * 0.14f;
            var eye = rack.GlobalPosition + rack.GlobalBasis.Z * 2.25f - rack.GlobalBasis.X * 0.25f + rack.GlobalBasis.Y * 1.48f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, rack.GlobalBasis.Y.Normalized()), eye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-act7-alarm.png"));
            GD.Print("SHOT act7-alarm saved");
        }

        // 4. HQ Desk showing Data Privacy Folder + NezTel Merger Fax
        if (_privacyDeskHost is not null && _nezForkDeskHost is not null)
        {
            var room = _town.Hq;
            float back = -RoomBuilder.D / 2 + 0.1f;
            var look = room.ToGlobal(new Vector3(1.48f, 0.78f, back + 0.64f));
            var eye = room.ToGlobal(new Vector3(1.48f, 1.32f, back + 1.32f));
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, room.GlobalBasis.Y.Normalized()), eye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-act7-desk.png"));
            GD.Print("SHOT act7-desk saved");
        }

        cam.Current = cur;
        _holdClock = false;
    }
}
