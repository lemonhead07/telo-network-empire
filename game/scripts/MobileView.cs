using Godot;
using Telo.Game.Audio;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Net;
using Telo.Sim.Planet;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// RICH3 + FULL2 Act 6 Complete — Mobile Revolution (2010–15):
/// - 5 hilltop lattice masts computed via MastCoverage.FindHilltops(_planet), visible in Act 6+:
///   - Commissioning/handover cabinet (wp-power): hold E to commission ($350) or re-tune handover drift (+$55)
///   - Azimuth &amp; mechanical downtilt hand crank (wp-aim): E cranks azimuth +15°, R steps downtilt 0..8°, visibly rotating/tilting the tower's sector antennas
///   - Mounted tool.rf-meter (wp-screen): live dBm / AZ / TILT / PEAK readout on-prop; R lifts handheld RF Field Meter
/// - Town Square Spectrum Auction Board (site.auction-board, wp-bid &amp; wp-notice) + HQ Desk NezTel Bid Fax slip (HeldPaper [1-4] bid)
/// - HQ Desk handheld tool.rf-meter (HeldPaper live dBm/bearing sweep) + sparking valley RF Interference Culprit (hold E to fit notch filter, +$180)
/// - Main Street East TELO Mobile Shop (shop.phone-shop) + Wholesale Roaming Term Sheet counter clipboard (HeldPaper [1-3] sign)
/// Zero floating HUD (INWORLD OK).
/// </summary>
public partial class GameRoot
{
    private sealed class LiveMast
    {
        public MastSite Site = null!;
        public Node3D Host = null!;
        public Node3D AntennaHead = null!;
        public readonly List<MeshInstance3D> Panels = new();
        public Node3D CrankWheel = null!;
        public Node3D CoverageRing = null!;
        public MeshInstance3D Beacon = null!;
        public StandardMaterial3D BeaconMat = null!;
        public Interactable Console = null!;
        public Interactable AimCrank = null!;
        public Interactable MeterHot = null!;
        public Label3D MeterLabel = null!;
        public bool WasCommissioned;
    }

    private readonly List<LiveMast> _liveMasts = new();
    private Node3D? _phoneShopHost;
    private Interactable? _phoneShopHot;
    private Interactable? _roamingBoardHot;
    private Label3D? _phoneShopSign;
    private Label3D? _roamingLabel;
    private NezPaperView? _roamingPaperView;
    private WorldScreen? _roamingScreen;
    private HeldPaper? _roamingPaper;

    private Node3D? _auctionHost;
    private Interactable? _auctionBidHot;
    private Interactable? _auctionNoticeHot;
    private readonly List<Label3D> _auctionCardLabels = new();
    private NezPaperView? _auctionPaperView;
    private WorldScreen? _auctionScreen;
    private HeldPaper? _auctionPaper;

    private Node3D? _deskBidHost;
    private Interactable? _deskBidHot;
    private MeshInstance3D? _deskBidLamp;
    private StandardMaterial3D? _deskBidLampMat;
    private NezPaperView? _deskBidPaperView;
    private WorldScreen? _deskBidScreen;
    private HeldPaper? _deskBidPaper;

    private Node3D? _hqRfHost;
    private Interactable? _hqRfHot;
    private Label3D? _hqRfLcd;
    private NezPaperView? _rfMeterView;
    private WorldScreen? _rfMeterScreen;
    private HeldPaper? _rfMeterPaper;

    private Node3D? _rfCulpritHost;
    private Interactable? _rfCulpritHot;
    private Label3D? _rfCulpritLabel;
    private string? _rfCulpritActiveId;

    private bool _mobileVisible;

    private void BuildMobileNetwork()
    {
        BuildHilltopMasts();
        BuildPhoneShopAndRoaming();
        BuildSpectrumAuctionBoard();
        BuildHqMobileDeskProps(_town.Hq);
        BuildRfInterferenceCulprit();
    }

    private void BuildHilltopMasts()
    {
        var masts = MastCoverage.FindHilltops(_planet);
        float R = (float)_planet.RadiusM;
        var steel = new StandardMaterial3D { AlbedoColor = new Color(0.76f, 0.78f, 0.80f), Metallic = 0.45f, Roughness = 0.5f };
        var crankOrange = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.44f, 0.14f), Metallic = 0.25f, Roughness = 0.45f };
        var brass = new StandardMaterial3D { AlbedoColor = new Color(0.84f, 0.68f, 0.28f), Metallic = 0.6f, Roughness = 0.35f };
        var dishWhite = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.96f, 0.96f), Roughness = 0.4f };
        var ringMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.15f, 0.92f, 0.78f, 0.82f),
            EmissionEnabled = true, Emission = new Color(0.12f, 0.92f, 0.78f), EmissionEnergyMultiplier = 2.4f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        var fillMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.12f, 0.88f, 0.72f, 0.14f),
            EmissionEnabled = true, Emission = new Color(0.12f, 0.85f, 0.70f), EmissionEnergyMultiplier = 0.55f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };

        foreach (var m in masts)
        {
            var up = PlanetBuilder.ToGodot(m.Dir).Normalized();
            float h = Math.Max(0f, (float)m.GroundHeightM);
            var basePos = up * (R + h);
            var east = Vector3.Up.Cross(up).Normalized();
            if (east.LengthSquared() < 0.01f) east = Vector3.Right;
            var south = east.Cross(up).Normalized(); // right-handed (+X east, +Y up, +Z south): unmirrored Label3D & sunlit front

            var host = new Node3D { Name = $"LiveMast_{m.Id}", Transform = new Transform3D(new Basis(east, up, south), basePos), Visible = false };
            float towerH = (float)m.TowerHeightM;
            var concrete = new StandardMaterial3D { AlbedoColor = new Color(0.68f, 0.67f, 0.64f), Roughness = 0.88f };
            // Deep concrete foundation block so corners never float on steep ridges (top sits cleanly at y = +0.9m)
            host.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(4.8f, 3.6f, 4.8f) }, Position = new Vector3(0, -0.9f, 0), MaterialOverride = concrete });
            host.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.7f, BottomRadius = 2.0f, Height = towerH, RadialSegments = 4 }, Position = new Vector3(0, towerH / 2 + 0.8f, 0), MaterialOverride = steel });

            // Rotatable antenna head so cranking azimuth & tilt visibly moves the 3 sector panels
            var head = new Node3D { Name = "AntennaHead", Position = new Vector3(0, towerH - 1.6f, 0) };
            var panels = new List<MeshInstance3D>(3);
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.Tau / 3f;
                var panelPivot = new Node3D { Position = new Vector3(Mathf.Cos(a) * 1.6f, 0, Mathf.Sin(a) * 1.6f), Rotation = new Vector3(0, -a + Mathf.Pi / 2f, 0) };
                var panel = new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.9f, 4.2f, 0.45f) },
                    MaterialOverride = dishWhite,
                };
                panelPivot.AddChild(panel);
                head.AddChild(panelPivot);
                panels.Add(panel);
            }
            host.AddChild(head);

            var bMat = new StandardMaterial3D
            {
                AlbedoColor = new Color(1.0f, 0.68f, 0.14f), EmissionEnabled = true,
                Emission = new Color(1.0f, 0.68f, 0.14f), EmissionEnergyMultiplier = 3.8f,
            };
            var beacon = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 1.3f, Height = 2.6f, RadialSegments = 8, Rings = 6 },
                Position = new Vector3(0, towerH + 2.0f, 0), MaterialOverride = bMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            host.AddChild(beacon);

            // 1. Commissioning & handover power cabinet (wp-power) mounted proud of plinth front
            var console = new Interactable
            {
                Name = $"MastConsole_{m.Id}",
                Position = new Vector3(0, 1.48f, 2.58f),
                CollisionLayer = 0,
                CollisionMask = 0,
                HoldSeconds = () => MobileRules.IsCommissioned(Sim.State, m.Id) ? 0f : 1.4f,
                Prompt = () => MobileRules.IsCommissioned(Sim.State, m.Id)
                    ? (Sim.State.Mobile?.DriftedMastId == m.Id
                        ? $"Re-tune drifted handover sector on {m.Name} (+${MobileRules.HandoverFixBonus})"
                        : $"{m.Name} — LIVE ({Sim.State.Mobile?.MobileSubscribers ?? 0} mobile subs)")
                    : $"Commission {m.Name} (${(DifficultyRules.IsGod(Sim.State) ? 0 : MobileRules.MastCommissionCost)})",
                CanUse = () => !MobileRules.IsCommissioned(Sim.State, m.Id) || Sim.State.Mobile?.DriftedMastId == m.Id,
                OnUse = () =>
                {
                    if (!MobileRules.IsCommissioned(Sim.State, m.Id))
                    {
                        var res = MobileRules.CommissionMast(Sim.State, _planet, m.Id);
                        Sfx.Play(res.Ok ? "work.done" : "ui.no", host.GlobalPosition);
                        if (res.Ok)
                        {
                            Juice.Sparks(host.GlobalPosition + up * 2.5f, up, 18, new Color(0.20f, 0.94f, 0.80f), big: true);
                            Juice.RingPulse(host.GlobalPosition + up * 1.4f, new Color(0.18f, 0.94f, 0.80f), 8f, 0.7f, up);
                            Juice.ConfettiBurst(host.GlobalPosition + up * 3.0f, 20);
                        }
                        _pip.Say(res.Message);
                    }
                    else
                    {
                        var res = MobileRules.TuneDriftedMast(Sim.State, m.Id);
                        Sfx.Play(res.Ok ? "coin.chime" : "ui.no", host.GlobalPosition);
                        _pip.Say(res.Message);
                    }
                    SyncMobileNetwork();
                },
            };
            var cabMat = new StandardMaterial3D { AlbedoColor = new Color(0.58f, 0.62f, 0.64f), Metallic = 0.4f, Roughness = 0.45f };
            console.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.76f, 1.18f, 0.48f) }, MaterialOverride = cabMat });
            console.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.58f, 0.14f, 0.04f) }, Position = new Vector3(0, 0.42f, 0.25f), MaterialOverride = crankOrange });
            console.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.90f, 1.4f, 0.65f) } });
            host.AddChild(console);

            // 2. Physical azimuth & mechanical downtilt hand crank (wp-aim)
            var crankWheel = new Node3D { Name = "CrankWheel", Position = new Vector3(0, 0.16f, 0.20f) };
            crankWheel.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.24f, BottomRadius = 0.24f, Height = 0.06f, RadialSegments = 14 },
                RotationDegrees = new Vector3(90f, 0f, 0f),
                MaterialOverride = crankOrange,
            });
            crankWheel.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.032f, BottomRadius = 0.032f, Height = 0.15f, RadialSegments = 8 },
                Position = new Vector3(0.17f, 0, 0.08f),
                RotationDegrees = new Vector3(90f, 0f, 0f),
                MaterialOverride = brass,
            });

            var aimCrank = new Interactable
            {
                Name = $"MastAimCrank_{m.Id}",
                Position = new Vector3(1.25f, 1.42f, 2.58f),
                CollisionLayer = 0,
                CollisionMask = 0,
                Prompt = () =>
                {
                    if (!MobileRules.IsCommissioned(Sim.State, m.Id))
                        return $"Azimuth & downtilt crank — commission {m.Name} first";
                    var r = MobileRules.SignalReading(Sim.State, _planet, m);
                    string state = r.InterferenceHit ? "RF JAMMED" : r.PeakLocked ? "PEAK LOCK" : $"aim -> {r.TargetSiteName}";
                    return $"Crank azimuth +15° ({r.AzimuthDeg:000}° · {r.SignalDbm} dBm · {state})";
                },
                AltPrompt = () => MobileRules.IsCommissioned(Sim.State, m.Id)
                    ? $"Step mechanical downtilt ({MobileRules.SignalReading(Sim.State, _planet, m).TiltDeg}° -> {(MobileRules.SignalReading(Sim.State, _planet, m).TiltDeg + 1) % 9}°)"
                    : null,
                CanUse = () => MobileRules.IsCommissioned(Sim.State, m.Id),
                OnUse = () =>
                {
                    var (ok, msg, reading) = MobileRules.AdjustAzimuth(Sim.State, _planet, m.Id, 15);
                    crankWheel.RotationDegrees += new Vector3(0, 0, -45f);
                    Sfx.Play(reading.PeakLocked ? "coin.chime" : ok ? "work.tick" : "ui.no", host.GlobalPosition);
                    if (reading.PeakLocked)
                    {
                        Juice.Sparks(host.GlobalPosition + up * 2.2f, up, 16, new Color(0.20f, 0.94f, 0.80f), big: true);
                        Juice.RingPulse(host.GlobalPosition + up * 1.4f, new Color(0.18f, 0.94f, 0.80f), 6f, 0.55f, up);
                    }
                    _pip.Say(msg);
                    SyncMobileNetwork();
                },
                OnAlt = () =>
                {
                    var (ok, msg, reading) = MobileRules.AdjustTilt(Sim.State, _planet, m.Id, 1);
                    Sfx.Play(reading.PeakLocked ? "coin.chime" : ok ? "work.tick" : "ui.no", host.GlobalPosition);
                    if (reading.PeakLocked)
                        Juice.Sparks(host.GlobalPosition + up * 2.2f, up, 14, new Color(0.20f, 0.94f, 0.80f));
                    _pip.Say(msg);
                    SyncMobileNetwork();
                },
            };
            aimCrank.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.36f, 1.04f, 0.32f) }, Position = new Vector3(0, -0.04f, 0), MaterialOverride = cabMat });
            aimCrank.AddChild(crankWheel);
            aimCrank.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.60f, 1.20f, 0.54f) } });
            host.AddChild(aimCrank);

            // 3. Mounted tool.rf-meter readout beside the console (wp-screen)
            var meterModel = MakeRfMeterProp();
            meterModel.Scale = Vector3.One * 1.45f;
            var screenAnchor = Props.Parts(meterModel, "wp-screen").FirstOrDefault()?.Position ?? new Vector3(0, 0.04f, 0.032f);
            var screenSlate = new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.12f, 0.10f), Roughness = 0.6f };
            var meterLabel = new Label3D
            {
                Text = "STANDBY",
                Position = new Vector3(0, 0.34f, 0.07f),
                FontSize = 30,
                PixelSize = 0.0018f,
                Modulate = new Color(0.24f, 0.98f, 0.62f),
                OutlineSize = 4,
                OutlineModulate = new Color(0.04f, 0.08f, 0.06f),
                Shaded = false,
            };
            var meterHot = new Interactable
            {
                Name = $"MastRfMeter_{m.Id}",
                Position = new Vector3(-1.18f, 1.56f, 2.58f),
                CollisionLayer = 0,
                CollisionMask = 0,
                Prompt = () =>
                {
                    if (!MobileRules.IsCommissioned(Sim.State, m.Id))
                        return "RF field meter (standby until mast is commissioned)";
                    var r = MobileRules.SignalReading(Sim.State, _planet, m);
                    return $"Read RF meter: {r.SignalDbm} dBm · AZ {r.AzimuthDeg:000}° · Tilt {r.TiltDeg}° ({r.ScorePct}%)";
                },
                AltPrompt = () => "Hold portable RF field meter to sweep for RF interference",
                OnUse = () =>
                {
                    if (!MobileRules.IsCommissioned(Sim.State, m.Id))
                    {
                        _pip.Say($"{m.Name} RF meter: mast unpowered. Commission the cabinet first.");
                        return;
                    }
                    var r = MobileRules.SignalReading(Sim.State, _planet, m);
                    Sfx.Play("ui.move", host.GlobalPosition);
                    string jam = r.InterferenceHit ? " WARNING: -22 dBm interference hit — sweep with RF meter!" : "";
                    _pip.Say($"RF-1 ({m.Name}): {r.SignalDbm} dBm ({r.ScorePct}%) · AZ {r.AzimuthDeg:000}° (target ~{r.TargetAzDeg:000}° toward {r.TargetSiteName}) · Downtilt {r.TiltDeg}° (ideal {r.TargetTiltDeg}°).{jam}");
                },
                OnAlt = () =>
                {
                    if (_rfMeterPaper is not null)
                    {
                        _rfMeterView?.Rebuild();
                        Lift(_rfMeterPaper);
                    }
                },
            };
            meterHot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.32f, 0.96f, 0.28f) }, Position = new Vector3(0, -0.58f, -0.02f), MaterialOverride = cabMat });
            meterHot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.56f, 0.34f, 0.04f) }, Position = new Vector3(0, 0.34f, 0.03f), MaterialOverride = screenSlate });
            meterModel.Position = screenAnchor * 0.0f;
            meterHot.AddChild(meterModel);
            meterHot.AddChild(meterLabel);
            meterHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.56f, 1.15f, 0.44f) } });
            host.AddChild(meterHot);

            AddChild(host);

            // Terrain-clipped LOS coverage boundary ring & translucent fan (shown once commissioned)
            var ringRoot = new Node3D { Name = $"MastRing_{m.Id}", Visible = false };
            var boundary = MastCoverage.CoverageBoundary(_planet, m, rays: 48);
            var ringPts = boundary.Select(d =>
            {
                var u = PlanetBuilder.ToGodot(d).Normalized();
                float gh = Math.Max(0f, (float)_planet.Height(d));
                return u * (R + gh + 6.0f);
            }).ToList();

            var stFill = new SurfaceTool();
            stFill.Begin(Mesh.PrimitiveType.Triangles);
            var centreTop = up * (R + h + 8.0f);
            for (int i = 0; i < ringPts.Count; i++)
            {
                var p0 = ringPts[i];
                var p1 = ringPts[(i + 1) % ringPts.Count];
                stFill.AddVertex(centreTop); stFill.AddVertex(p0); stFill.AddVertex(p1);
            }
            ringRoot.AddChild(new MeshInstance3D { Mesh = stFill.Commit(), MaterialOverride = fillMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });

            for (int i = 0; i < ringPts.Count; i++)
            {
                var p0 = ringPts[i];
                var p1 = ringPts[(i + 1) % ringPts.Count];
                var diff = p1 - p0;
                float len = diff.Length();
                if (len < 0.5f) continue;
                var seg = new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 3.2f, BottomRadius = 3.2f, Height = len, RadialSegments = 5 },
                    Position = (p0 + p1) * 0.5f, MaterialOverride = ringMat,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                var dir = diff / len;
                var refUp = Mathf.Abs(dir.Y) > 0.98f ? Vector3.Right : Vector3.Up;
                var xAx = refUp.Cross(dir).Normalized();
                seg.Basis = new Basis(xAx, dir, xAx.Cross(dir).Normalized());
                ringRoot.AddChild(seg);
            }
            AddChild(ringRoot);

            var lm = new LiveMast
            {
                Site = m, Host = host, AntennaHead = head, CrankWheel = crankWheel,
                CoverageRing = ringRoot, Beacon = beacon, BeaconMat = bMat,
                Console = console, AimCrank = aimCrank, MeterHot = meterHot, MeterLabel = meterLabel,
            };
            lm.Panels.AddRange(panels);
            _liveMasts.Add(lm);
        }
    }

    private void BuildPhoneShopAndRoaming()
    {
        // Main Street East TELO Mobile Phone Shop (clear of Alf's Garage at 62.5, 27.5)
        _phoneShopHost = new Node3D { Name = "TeloMobileShop", Visible = false };
        if (Props.HasModel("shop.phone-shop"))
        {
            _phoneShopHost.AddChild(Props.Make("shop.phone-shop"));
        }
        else
        {
            _phoneShopHost.AddChild(new LowPoly().Box(new Vector3(0, 1.6f, 0), new Vector3(5.4f, 3.2f, 4.2f), new Color(0.12f, 0.42f, 0.46f)).Instance("ShopBox"));
        }
        _phoneShopSign = new Label3D
        {
            Text = "ACT 6",
            Position = new Vector3(-1.35f, 1.48f, 2.55f),
            FontSize = 36, PixelSize = 0.0024f,
            Modulate = new Color(0.98f, 0.92f, 0.62f), OutlineSize = 0,
        };
        _phoneShopHost.AddChild(_phoneShopSign);

        _phoneShopHot = new Interactable
        {
            Name = "PhoneShopDoor", Position = new Vector3(0, 1.1f, 2.4f), CollisionLayer = 0, CollisionMask = 0,
            Prompt = () => Sim.State.Mobile?.PhoneShopOpen == true
                ? $"TELO Mobile Shop — OPEN ({Sim.State.Mobile.MobileSubscribers} subs, +${MobileRules.MonthlyRevenue(Sim.State)}/mo) — Wholesale Roaming"
                : $"Open TELO Mobile Shop (${(DifficultyRules.IsGod(Sim.State) ? 0 : MobileRules.PhoneShopCost)}) — +40% mobile signups",
            CanUse = () => true,
            OnUse = () =>
            {
                if (Sim.State.Mobile?.PhoneShopOpen != true)
                {
                    var res = MobileRules.OpenPhoneShop(Sim.State, _planet);
                    Sfx.Play(res.Ok ? "coin.chime" : "ui.no", _phoneShopHost!.GlobalPosition);
                    if (res.Ok) Juice.ConfettiBurst(_phoneShopHost!.GlobalPosition + _phoneShopHost.GlobalBasis.Y * 2.2f, 24);
                    _pip.Say(res.Message);
                    SyncMobileNetwork();
                }
                else if (_roamingPaper is not null)
                {
                    _roamingPaperView?.Rebuild();
                    Lift(_roamingPaper);
                }
            },
        };
        _phoneShopHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.2f, 2.2f, 1.1f) } });
        _phoneShopHost.AddChild(_phoneShopHot);

        // Wholesale Roaming Term Sheet lectern / clipboard on the Phone Shop front counter apron
        _roamingBoardHot = new Interactable
        {
            Name = "RoamingCounterSheet",
            Position = new Vector3(1.62f, 1.04f, 2.38f),
            CollisionLayer = 0,
            CollisionMask = 0,
            Prompt = () =>
            {
                var tier = Sim.State.Mobile?.Roaming ?? RoamingTier.None;
                long outflow = MobileRules.MonthlyRoamingOutflow(Sim.State);
                return $"Read Wholesale Roaming Term Sheet ({MobileRules.TermOf(tier).Name} · -${outflow:N0}/mo out)";
            },
            CanUse = () => MobileRules.IsUnlocked(Sim.State),
            OnUse = () =>
            {
                if (_roamingPaper is null) return;
                _roamingPaperView?.Rebuild();
                Lift(_roamingPaper);
            },
        };
        var clipMat = new StandardMaterial3D { AlbedoColor = new Color(0.42f, 0.24f, 0.12f), Roughness = 0.72f };
        var paperMat = new StandardMaterial3D { AlbedoColor = new Color(0.96f, 0.94f, 0.87f), Roughness = 0.86f };
        _roamingBoardHot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.46f, 0.98f, 0.34f) }, Position = new Vector3(0, -0.52f, 0), MaterialOverride = clipMat });
        _roamingBoardHot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.32f, 0.03f, 0.24f) }, Position = new Vector3(0, 0.0f, 0.02f), RotationDegrees = new Vector3(18f, 0f, 0f), MaterialOverride = paperMat });
        _roamingLabel = new Label3D
        {
            Text = "ROAMING\nTERMS",
            Position = new Vector3(0, 0.14f, 0.16f),
            FontSize = 26, PixelSize = 0.0016f,
            Modulate = new Color(0.96f, 0.92f, 0.72f), OutlineSize = 0,
        };
        _roamingBoardHot.AddChild(_roamingLabel);
        _roamingBoardHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.62f, 1.15f, 0.50f) } });
        _phoneShopHost.AddChild(_roamingBoardHot);
        AddChild(_phoneShopHost);
        _phoneShopHost.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 80f, 27.5f, 180f, 0f);

        _roamingPaperView = new NezPaperView
        {
            Sim = Sim, Content = _content, Planet = _planet,
            Kind = NezPaperView.PaperKind.RoamingSheet,
            OnChanged = msg => { _pip.Say(msg); SyncMobileNetwork(); },
        };
        _roamingScreen = WorldScreen.Create(_roamingPaperView, 0.34f, glows: false);
        _roamingScreen.Position = new Vector3(0, 0.12f, 0.06f);
        _roamingScreen.Visible = false;
        _roamingBoardHot.AddChild(_roamingScreen);
        _roamingPaperView.Show(InterfaceTier.Paper);
        _roamingPaper = Paper(_roamingBoardHot, _roamingScreen, "the wholesale roaming term sheet", () => InterfaceTier.Paper, new Color(0.14f, 0.36f, 0.40f), 0.014f, fill: 0.46f);
        _roamingPaper.PickedUp += _ => _roamingScreen.Visible = true;
    }

    private void BuildSpectrumAuctionBoard()
    {
        // Freestanding Town Square Spectrum Auction Board (clear of Banner Post at -10.2, 11.4 and Chronicle at -12.6, 11.4)
        _auctionHost = new Node3D { Name = "SpectrumAuctionBoard", Visible = false };
        Node3D model = Props.HasModel("site.auction-board")
            ? Props.Make("site.auction-board")
            : BuildAuctionBoardStandin();
        _auctionHost.AddChild(model);

        var bidAnchor = Props.Parts(model, "wp-bid").FirstOrDefault()?.Position ?? new Vector3(0.0f, 1.05f, 0.36f);
        var noticeAnchor = Props.Parts(model, "wp-notice").FirstOrDefault()?.Position ?? new Vector3(-0.62f, 1.50f, 0.24f);

        _auctionHost.AddChild(new Label3D
        {
            Text = "REGIONAL SPECTRUM AUCTION",
            Position = new Vector3(0f, 1.82f, 0.12f),
            FontSize = 30, PixelSize = 0.0018f,
            Modulate = new Color(0.98f, 0.88f, 0.56f), OutlineSize = 0,
        });

        _auctionCardLabels.Clear();
        float[] xs = { -0.54f, 0.0f, 0.54f };
        for (int i = 0; i < 3; i++)
        {
            var lbl = new Label3D
            {
                Text = "OPEN",
                Position = new Vector3(xs[i], 1.44f, 0.12f),
                FontSize = 24, PixelSize = 0.0015f,
                Modulate = new Color(0.95f, 0.96f, 0.92f), OutlineSize = 0,
            };
            _auctionHost.AddChild(lbl);
            _auctionCardLabels.Add(lbl);
        }

        _auctionBidHot = new Interactable
        {
            Name = "SpectrumAuctionBid",
            Position = bidAnchor,
            CollisionLayer = 0,
            CollisionMask = 0,
            Prompt = () =>
            {
                int won = SpectrumAuctionRules.WonCount(Sim.State);
                var rival = SpectrumAuctionRules.PendingRivalOutbid(Sim.State);
                return rival is not null
                    ? $"Spectrum Auction Board — NEZTEL OUTBID on {rival.BandLabel}! Lift bidding sheet"
                    : $"Lift Spectrum Auction bidding sheet ({won} licence{(won == 1 ? "" : "s")} won)";
            },
            AltPrompt = () =>
            {
                if (SpectrumAuctionRules.NextRecommendedBid(Sim.State) is not { } rec) return null;
                long amt = SpectrumAuctionRules.NextBidAmount(Sim.State, rec.Id);
                return $"Quick-bid ${amt:N0} on {rec.BandLabel}";
            },
            CanUse = () => SpectrumAuctionRules.IsUnlocked(Sim.State),
            OnUse = () =>
            {
                if (_auctionPaper is null) return;
                _auctionPaperView?.Rebuild();
                Lift(_auctionPaper);
            },
            OnAlt = () =>
            {
                if (SpectrumAuctionRules.NextRecommendedBid(Sim.State) is not { } rec) return;
                var (ok, msg) = SpectrumAuctionRules.PlaceBid(Sim.State, rec.Id);
                Sfx.Play(ok ? "coin.chime" : "ui.no", _auctionHost!.GlobalPosition);
                if (ok) Juice.RingPulse(_auctionHost!.GlobalPosition + _auctionHost.GlobalBasis.Y * 1.1f, new Color(0.96f, 0.58f, 0.16f), 2.4f, 0.45f, _auctionHost.GlobalBasis.Y);
                _pip.Say(msg);
                SyncMobileNetwork();
                SyncEventDelivery();
            },
        };
        _auctionBidHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.10f, 1.05f, 0.55f) } });
        _auctionHost.AddChild(_auctionBidHot);

        _auctionNoticeHot = new Interactable
        {
            Name = "SpectrumAuctionNotice",
            Position = noticeAnchor,
            CollisionLayer = 0,
            CollisionMask = 0,
            Prompt = () => "Inspect Communications Regulator reserve notice",
            CanUse = () => SpectrumAuctionRules.IsUnlocked(Sim.State),
            OnUse = () =>
            {
                SpectrumAuctionRules.EnsureOpen(Sim.State);
                var parts = SpectrumAuctionRules.ActiveCatalog(Sim.State).Select(b =>
                {
                    var st = SpectrumAuctionRules.StateOf(Sim.State, b.Id);
                    return $"{b.BandLabel}: {(st.Status == SpectrumBlockStatus.WonByPlayer ? "TELO" : st.Status == SpectrumBlockStatus.WonByNezTel ? "NEZTEL" : $"${st.HighBid:N0}")}";
                });
                Sfx.Play("paper.slip", _auctionHost!.GlobalPosition);
                _pip.Say($"Spectrum Board — {string.Join(" · ", parts)}. Press E on the lectern to bid.");
            },
        };
        _auctionNoticeHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.55f, 0.58f, 0.30f) } });
        _auctionHost.AddChild(_auctionNoticeHot);
        AddChild(_auctionHost);
        _auctionHost.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, -6.4f, 11.4f, 0f, 0f);

        _auctionPaperView = new NezPaperView
        {
            Sim = Sim, Content = _content, Planet = _planet,
            Kind = NezPaperView.PaperKind.SpectrumAuction,
            OnChanged = msg => { _pip.Say(msg); SyncMobileNetwork(); SyncEventDelivery(); },
        };
        _auctionScreen = WorldScreen.Create(_auctionPaperView, 0.36f, glows: false);
        _auctionScreen.Position = new Vector3(0, 0.18f, 0.08f);
        _auctionScreen.Visible = false;
        _auctionBidHot.AddChild(_auctionScreen);
        _auctionPaperView.Show(InterfaceTier.Paper);
        _auctionPaper = Paper(_auctionBidHot, _auctionScreen, "the spectrum auction sheet", () => InterfaceTier.Paper, new Color(0.14f, 0.22f, 0.38f), 0.015f, fill: 0.48f);
        _auctionPaper.PickedUp += _ => _auctionScreen.Visible = true;
    }

    private void BuildHqMobileDeskProps(Node3D room)
    {
        float back = -RoomBuilder.D / 2 + 0.55f;

        // 1. HQ Desk NezTel Rival Bid Fax Slip (right of Road Atlas at x=2.04, Act 6+)
        _deskBidHost = new Node3D
        {
            Name = "DeskSpectrumFax",
            Position = new Vector3(2.04f, 0.742f, back + 0.22f),
            RotationDegrees = new Vector3(0, -14f, 0),
            Visible = false,
        };
        var slipMat = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.96f, 0.92f), Roughness = 0.85f };
        var headerMat = new StandardMaterial3D { AlbedoColor = new Color(0.14f, 0.32f, 0.62f), Roughness = 0.6f };
        _deskBidHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.24f, 0.010f, 0.30f) }, Position = new Vector3(0, 0.006f, 0), MaterialOverride = slipMat });
        _deskBidHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.22f, 0.004f, 0.045f) }, Position = new Vector3(0, 0.013f, -0.105f), MaterialOverride = headerMat });
        _deskBidLampMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.96f, 0.56f, 0.14f), EmissionEnabled = true,
            Emission = new Color(0.96f, 0.56f, 0.14f), EmissionEnergyMultiplier = 2.6f,
        };
        _deskBidLamp = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.018f, Height = 0.036f, RadialSegments = 8, Rings = 6 },
            Position = new Vector3(0.085f, 0.022f, -0.105f),
            MaterialOverride = _deskBidLampMat,
            Visible = false,
        };
        _deskBidHost.AddChild(_deskBidLamp);

        _deskBidHot = new Interactable
        {
            Name = "DeskSpectrumFaxHot",
            CollisionLayer = 0,
            CollisionMask = 0,
            Prompt = () =>
            {
                var rival = SpectrumAuctionRules.PendingRivalOutbid(Sim.State);
                return rival is not null
                    ? $"Read NezTel bid fax — OUTBID on {rival.BandLabel}! Counter-bid from desk"
                    : $"Read Spectrum Auction & NezTel faxes ({SpectrumAuctionRules.WonCount(Sim.State)} won)";
            },
            CanUse = () => SpectrumAuctionRules.IsUnlocked(Sim.State),
            OnUse = () =>
            {
                if (_deskBidPaper is null) return;
                _deskBidPaperView?.Rebuild();
                Lift(_deskBidPaper);
            },
        };
        _deskBidHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.28f, 0.08f, 0.34f) }, Position = new Vector3(0, 0.03f, 0) });
        _deskBidHost.AddChild(_deskBidHot);
        room.AddChild(_deskBidHost);

        _deskBidPaperView = new NezPaperView
        {
            Sim = Sim, Content = _content, Planet = _planet,
            Kind = NezPaperView.PaperKind.SpectrumAuction,
            OnChanged = msg => { _pip.Say(msg); SyncMobileNetwork(); SyncEventDelivery(); },
        };
        _deskBidScreen = WorldScreen.Create(_deskBidPaperView, 0.34f, glows: false);
        _deskBidScreen.Position = new Vector3(0, 0.04f, 0);
        _deskBidScreen.RotationDegrees = new Vector3(-90, 0, 0);
        _deskBidScreen.Visible = false;
        _deskBidHot.AddChild(_deskBidScreen);
        _deskBidPaperView.Show(InterfaceTier.Paper);
        _deskBidPaper = Paper(_deskBidHot, _deskBidScreen, "NezTel's spectrum fax", () => InterfaceTier.Paper, new Color(0.88f, 0.90f, 0.94f), 0.012f, fill: 0.48f);
        _deskBidPaper.PickedUp += _ => _deskBidScreen.Visible = true;

        // 2. HQ Desk Handheld RF Field Meter (tool.rf-meter, x=0.05, Act 6+)
        _hqRfHost = new Node3D
        {
            Name = "HqRfFieldMeter",
            Position = new Vector3(0.05f, 0.742f, back + 0.22f),
            RotationDegrees = new Vector3(0, 22f, 0),
            Visible = false,
        };
        var rfProp = MakeRfMeterProp();
        rfProp.Position = new Vector3(0, 0.13f, 0);
        _hqRfHost.AddChild(rfProp);
        _hqRfLcd = new Label3D
        {
            Text = "RF-1",
            Position = new Vector3(0, 0.18f, 0.04f),
            FontSize = 20, PixelSize = 0.0012f,
            Modulate = new Color(0.14f, 0.95f, 0.55f), OutlineSize = 0,
        };
        _hqRfHost.AddChild(_hqRfLcd);

        _hqRfHot = new Interactable
        {
            Name = "HqRfMeterHot",
            CollisionLayer = 0,
            CollisionMask = 0,
            Prompt = () => Sim.State.Mobile?.ActiveInterference is { } rf
                ? $"Pick up RF Field Meter — ACTIVE HUNT ({rf.CulpritName})"
                : "Pick up TELO RF-1 Field Meter (mast signal & interference sweep)",
            AltPrompt = () => Sim.State.Mobile?.ActiveInterference is not null
                ? "Quick RF ping on PIP's phone"
                : null,
            CanUse = () => MobileRules.IsUnlocked(Sim.State),
            OnUse = () =>
            {
                if (_rfMeterPaper is null) return;
                _rfMeterView?.Rebuild();
                Lift(_rfMeterPaper);
            },
            OnAlt = () =>
            {
                if (Sim.State.Mobile?.ActiveInterference is not { } hunt) return;
                var dir = PlanetBuilder.ToSim(_player.GlobalPosition).Normalized();
                var r = MobileRules.MeasureInterference(_planet, dir, hunt);
                Sfx.Play("ui.move", _hqRfHost!.GlobalPosition);
                _pip.Say($"RF-1 SWEEP: {r.SignalDbm} dBm · {r.Compass} ({r.BearingDeg:000}°) · {r.DistanceM:0} m ({r.StrengthWord}). {hunt.Clue}");
            },
        };
        _hqRfHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.20f, 0.30f, 0.16f) }, Position = new Vector3(0, 0.14f, 0) });
        _hqRfHost.AddChild(_hqRfHot);
        room.AddChild(_hqRfHost);

        _rfMeterView = new NezPaperView
        {
            Sim = Sim, Content = _content, Planet = _planet,
            PlayerDir = () => PlanetBuilder.ToSim(_van.Driven ? _van.GlobalPosition : _player.GlobalPosition).Normalized(),
            Kind = NezPaperView.PaperKind.RfMeter,
        };
        _rfMeterScreen = WorldScreen.Create(_rfMeterView, 0.34f, glows: false);
        _rfMeterScreen.Position = new Vector3(0, 0.16f, 0.04f);
        _rfMeterScreen.Visible = false;
        _hqRfHot.AddChild(_rfMeterScreen);
        _rfMeterView.Show(InterfaceTier.Terminal);
        _rfMeterPaper = Paper(_hqRfHot, _rfMeterScreen, "the RF field meter", () => InterfaceTier.Terminal, new Color(0.86f, 0.72f, 0.14f), 0.016f, fill: 0.46f);
        _rfMeterPaper.PickedUp += _ => _rfMeterScreen.Visible = true;
    }

    private void BuildRfInterferenceCulprit()
    {
        _rfCulpritHost = new Node3D { Name = "RfInterferenceCulprit", Visible = false };
        var boxMat = new StandardMaterial3D { AlbedoColor = new Color(0.36f, 0.34f, 0.32f), Metallic = 0.35f, Roughness = 0.65f };
        var hazardMat = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.68f, 0.14f), Roughness = 0.5f };
        var glowMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1.0f, 0.28f, 0.14f), EmissionEnabled = true,
            Emission = new Color(1.0f, 0.34f, 0.12f), EmissionEnergyMultiplier = 4.2f,
        };

        _rfCulpritHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.75f, 0.92f, 0.56f) }, Position = new Vector3(0, 0.46f, 0), MaterialOverride = boxMat });
        _rfCulpritHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.78f, 0.12f, 0.58f) }, Position = new Vector3(0, 0.76f, 0), MaterialOverride = hazardMat });
        _rfCulpritHost.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.015f, BottomRadius = 0.025f, Height = 1.45f, RadialSegments = 6 }, Position = new Vector3(0.22f, 1.55f, 0), RotationDegrees = new Vector3(0, 0, -14f), MaterialOverride = boxMat });
        _rfCulpritHost.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.09f, Height = 0.18f, RadialSegments = 8, Rings = 6 }, Position = new Vector3(-0.22f, 0.98f, 0), MaterialOverride = glowMat });
        _rfCulpritLabel = new Label3D
        {
            Text = "RF NOISE SOURCE",
            Position = new Vector3(0, 1.16f, 0.32f),
            FontSize = 24, PixelSize = 0.0018f,
            Modulate = new Color(1.0f, 0.52f, 0.24f), OutlineSize = 0,
        };
        _rfCulpritHost.AddChild(_rfCulpritLabel);

        _rfCulpritHot = new Interactable
        {
            Name = "RfCulpritHot",
            Position = new Vector3(0, 0.55f, 0),
            CollisionLayer = 0,
            CollisionMask = 0,
            HoldSeconds = () => 1.6f,
            Prompt = () => Sim.State.Mobile?.ActiveInterference is { } rf
                ? $"Fit RF notch filter on {rf.CulpritName} (+${MobileRules.InterferenceBounty} bounty)"
                : "Spectrum clean",
            CanUse = () => Sim.State.Mobile?.ActiveInterference is not null,
            OnUse = () =>
            {
                var (ok, msg) = MobileRules.ClearInterference(Sim.State, _planet);
                Sfx.Play(ok ? "work.done" : "ui.no", _rfCulpritHost!.GlobalPosition);
                if (ok)
                {
                    var u = _rfCulpritHost.GlobalPosition.Normalized();
                    Juice.Sparks(_rfCulpritHost.GlobalPosition + u * 0.9f, u, 20, new Color(0.22f, 0.95f, 0.58f), big: true);
                    Juice.RingPulse(_rfCulpritHost.GlobalPosition + u * 0.6f, new Color(0.22f, 0.95f, 0.58f), 4.0f, 0.55f, u);
                }
                _pip.Say(msg);
                SyncMobileNetwork();
                SyncEventDelivery();
            },
        };
        _rfCulpritHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.05f, 1.35f, 0.95f) } });
        _rfCulpritHost.AddChild(_rfCulpritHot);
        AddChild(_rfCulpritHost);
    }

    private static Node3D MakeRfMeterProp()
    {
        if (Props.HasModel("tool.rf-meter"))
            return Props.Make("tool.rf-meter");

        // Compact yellow-and-charcoal handheld RF meter stand-in matching docs/props/full1.json until FULL1 merges
        var root = new Node3D { Name = "tool_rf_meter" };
        var yellow = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.76f, 0.14f), Roughness = 0.55f };
        var charcoal = new StandardMaterial3D { AlbedoColor = new Color(0.18f, 0.20f, 0.22f), Roughness = 0.65f };
        var lcd = new StandardMaterial3D { AlbedoColor = new Color(0.18f, 0.58f, 0.34f), EmissionEnabled = true, Emission = new Color(0.16f, 0.58f, 0.34f), EmissionEnergyMultiplier = 1.4f };
        var steel = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.78f, 0.80f), Metallic = 0.7f, Roughness = 0.35f };
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.11f, 0.22f, 0.048f) }, MaterialOverride = yellow });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.09f, 0.08f, 0.010f) }, Position = new Vector3(0, 0.045f, 0.024f), MaterialOverride = lcd });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.06f, 0.012f) }, Position = new Vector3(0, -0.05f, 0.024f), MaterialOverride = charcoal });
        root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.005f, BottomRadius = 0.008f, Height = 0.16f, RadialSegments = 6 }, Position = new Vector3(0.032f, 0.18f, 0), MaterialOverride = steel });
        return root;
    }

    private static Node3D BuildAuctionBoardStandin()
    {
        // Oak & navy municipal bidding board + NezTel briefcase matching docs/props/full1.json until FULL1 merges
        var root = new Node3D { Name = "site_auction_board" };
        var oak = new StandardMaterial3D { AlbedoColor = new Color(0.46f, 0.30f, 0.16f), Roughness = 0.78f };
        var navy = new StandardMaterial3D { AlbedoColor = new Color(0.10f, 0.18f, 0.32f), Roughness = 0.90f };
        var cream = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.93f, 0.86f), Roughness = 0.86f };
        var orange = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.44f, 0.14f), Roughness = 0.55f };
        var brass = new StandardMaterial3D { AlbedoColor = new Color(0.84f, 0.68f, 0.28f), Metallic = 0.65f, Roughness = 0.35f };
        var briefcaseBlue = new StandardMaterial3D { AlbedoColor = new Color(0.14f, 0.28f, 0.54f), Roughness = 0.55f };

        // Twin oak posts + top lintel + recessed navy felt backing
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.12f, 2.0f, 0.12f) }, Position = new Vector3(-0.84f, 1.0f, 0), MaterialOverride = oak });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.12f, 2.0f, 0.12f) }, Position = new Vector3(0.84f, 1.0f, 0), MaterialOverride = oak });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.86f, 0.14f, 0.16f) }, Position = new Vector3(0, 1.94f, 0), MaterialOverride = oak });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.62f, 1.04f, 0.08f) }, Position = new Vector3(0, 1.42f, 0), MaterialOverride = navy });

        // Three frequency band cards (900 / 1800 / 2100 MHz)
        foreach (float x in new[] { -0.54f, 0f, 0.54f })
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.46f, 0.56f, 0.018f) }, Position = new Vector3(x, 1.42f, 0.048f), MaterialOverride = cream });

        // Sloped front bidding lectern + brass bid paddle
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.24f, 0.10f, 0.42f) }, Position = new Vector3(0, 0.92f, 0.28f), RotationDegrees = new Vector3(16f, 0f, 0f), MaterialOverride = oak });
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.18f, 0.02f, 0.24f) }, Position = new Vector3(0.38f, 0.99f, 0.30f), MaterialOverride = orange });
        root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.02f, Height = 0.16f, RadialSegments = 8 }, Position = new Vector3(0.38f, 0.98f, 0.44f), RotationDegrees = new Vector3(90f, 0f, 0f), MaterialOverride = brass });

        // NezTel briefcase resting beside the right post
        root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.42f, 0.32f, 0.14f) }, Position = new Vector3(1.06f, 0.16f, 0.12f), RotationDegrees = new Vector3(0, -18f, 0), MaterialOverride = briefcaseBlue });
        return root;
    }

    private void SyncMobileNetwork()
    {
        var s = Sim.State;
        bool unlocked = MobileRules.IsUnlocked(s);
        if (unlocked) SpectrumAuctionRules.EnsureOpen(s);

        if (unlocked != _mobileVisible)
        {
            _mobileVisible = unlocked;
            if (_phoneShopHost is not null) _phoneShopHost.Visible = unlocked;
            if (_phoneShopHot is not null) _phoneShopHot.CollisionLayer = unlocked ? 2u : 0u;
            if (_roamingBoardHot is not null) _roamingBoardHot.CollisionLayer = unlocked ? 2u : 0u;
            if (_auctionHost is not null) _auctionHost.Visible = unlocked;
            if (_auctionBidHot is not null) _auctionBidHot.CollisionLayer = unlocked ? 2u : 0u;
            if (_auctionNoticeHot is not null) _auctionNoticeHot.CollisionLayer = unlocked ? 2u : 0u;
            if (_deskBidHost is not null) _deskBidHost.Visible = unlocked;
            if (_deskBidHot is not null) _deskBidHot.CollisionLayer = unlocked ? 2u : 0u;
            if (_hqRfHost is not null) _hqRfHost.Visible = unlocked;
            if (_hqRfHot is not null) _hqRfHot.CollisionLayer = unlocked ? 2u : 0u;
        }

        // Keep parked HeldPaper quads cleanly hidden until picked up
        if (_roamingPaper is { At: HeldPaper.Where.Home } && _roamingScreen is not null) _roamingScreen.Visible = false;
        if (_auctionPaper is { At: HeldPaper.Where.Home } && _auctionScreen is not null) _auctionScreen.Visible = false;
        if (_deskBidPaper is { At: HeldPaper.Where.Home } && _deskBidScreen is not null) _deskBidScreen.Visible = false;
        if (_rfMeterPaper is { At: HeldPaper.Where.Home } && _rfMeterScreen is not null) _rfMeterScreen.Visible = false;

        if (!unlocked)
        {
            if (_rfCulpritHost is not null) _rfCulpritHost.Visible = false;
            if (_rfCulpritHot is not null) _rfCulpritHot.CollisionLayer = 0u;
            return;
        }

        // Update Phone Shop sign & Roaming counter label
        if (_phoneShopSign is not null)
        {
            var tier = s.Mobile?.Roaming ?? RoamingTier.None;
            string tierShort = tier switch
            {
                RoamingTier.CappedWholesale => "CAPPED",
                RoamingTier.ReciprocalPact => "RECIPROCAL",
                RoamingTier.FullNationalHost => "HOST",
                _ => "PAY-ROAM",
            };
            _phoneShopSign.Text = s.Mobile?.PhoneShopOpen == true
                ? $"{s.Mobile.MobileSubscribers} SUBS · {tierShort}"
                : "FIT-OUT $600";
        }
        if (_roamingLabel is not null)
        {
            long outCost = MobileRules.MonthlyRoamingOutflow(s);
            long inRev = MobileRules.MonthlyRoamingInbound(s);
            _roamingLabel.Text = inRev > 0
                ? $"ROAMING\n+${inRev:N0}/mo"
                : outCost > 0
                    ? $"ROAMING\n-${outCost:N0}/mo"
                    : "ROAMING\nTERMS";
        }

        // Update Town Square Spectrum Auction Board cards & HQ Desk Bid Fax alert lamp
        var mainBlocks = SpectrumAuctionRules.Catalog.Where(b => !b.IsFallback).ToList();
        for (int i = 0; i < mainBlocks.Count && i < _auctionCardLabels.Count; i++)
        {
            var def = mainBlocks[i];
            var st = SpectrumAuctionRules.StateOf(s, def.Id);
            string owner = st.Status switch
            {
                SpectrumBlockStatus.WonByPlayer => "TELO WON",
                SpectrumBlockStatus.WonByNezTel => "NEZTEL",
                SpectrumBlockStatus.Bidding when st.Leader == "player" => "TELO LEAD",
                SpectrumBlockStatus.Bidding => "NEZ LEAD",
                _ => "RESERVE",
            };
            _auctionCardLabels[i].FontSize = 30;
            _auctionCardLabels[i].PixelSize = 0.0017f;
            _auctionCardLabels[i].Text = $"{def.BandLabel}\n${st.HighBid:N0}\n{owner}";
            _auctionCardLabels[i].Modulate = st.Status == SpectrumBlockStatus.WonByPlayer
                ? new Color(0.08f, 0.42f, 0.18f)
                : st.Leader == "neztel" || st.Status == SpectrumBlockStatus.WonByNezTel
                    ? new Color(0.68f, 0.10f, 0.10f)
                    : new Color(0.10f, 0.14f, 0.22f);
        }
        if (_deskBidLamp is not null)
            _deskBidLamp.Visible = SpectrumAuctionRules.PendingRivalOutbid(s) is not null;

        // Update HQ RF Field Meter LCD
        if (_hqRfLcd is not null)
        {
            bool hasHunt = s.Mobile?.ActiveInterference is not null;
            _hqRfLcd.Text = hasHunt ? "RF\nHUNT!" : $"RF-1\n{MobileRules.PeakAlignedCount(s)}/5";
            _hqRfLcd.Modulate = hasHunt ? new Color(1.0f, 0.36f, 0.22f) : new Color(0.18f, 0.95f, 0.58f);
        }

        // Update Active RF Interference Culprit placement & subtle spark cue
        if (_rfCulpritHost is not null && _rfCulpritHot is not null)
        {
            if (s.Mobile?.ActiveInterference is { } hunt)
            {
                if (_rfCulpritActiveId != hunt.Id)
                {
                    _rfCulpritActiveId = hunt.Id;
                    var site = _planet.SiteById(hunt.NearSiteId) ?? _planet.Town;
                    _rfCulpritHost.GlobalTransform = TownBuilder.Place(_planet, site, (float)hunt.EastM, (float)hunt.SouthM, 0f, 0f);
                }
                _rfCulpritHost.Visible = true;
                _rfCulpritHot.CollisionLayer = 2u;
                if (_rfCulpritLabel is not null)
                {
                    _rfCulpritLabel.OutlineSize = 5;
                    _rfCulpritLabel.OutlineModulate = new Color(0.06f, 0.05f, 0.04f);
                    _rfCulpritLabel.Text = $"RF NOISE\n{hunt.CulpritName}";
                }
                if (_player is not null && _player.GlobalPosition.DistanceTo(_rfCulpritHost.GlobalPosition) < 42f)
                {
                    var u = _rfCulpritHost.GlobalPosition.Normalized();
                    Juice.Sparks(_rfCulpritHost.GlobalPosition + u * 0.95f, u, 4, new Color(1.0f, 0.58f, 0.16f));
                }
            }
            else
            {
                _rfCulpritActiveId = null;
                _rfCulpritHost.Visible = false;
                _rfCulpritHot.CollisionLayer = 0u;
            }
        }

        // Update all 5 Hilltop Masts (beacons, sector antenna orientation/tilt, mounted RF meter LCD)
        foreach (var lm in _liveMasts)
        {
            lm.Host.Visible = unlocked;
            lm.Console.CollisionLayer = unlocked ? 2u : 0u;
            lm.AimCrank.CollisionLayer = unlocked ? 2u : 0u;
            lm.MeterHot.CollisionLayer = unlocked ? 2u : 0u;

            bool live = MobileRules.IsCommissioned(s, lm.Site.Id);
            lm.CoverageRing.Visible = unlocked && live;

            if (live)
            {
                var r = MobileRules.SignalReading(s, _planet, lm.Site);
                lm.AntennaHead.RotationDegrees = new Vector3(0, -r.AzimuthDeg, 0);
                foreach (var panel in lm.Panels)
                    panel.RotationDegrees = new Vector3(r.TiltDeg * 2.5f, 0, 0);
                string tag = r.InterferenceHit ? "JAMMED!" : r.PeakLocked ? "PEAK!" : $"AIM {r.ScorePct}%";
                lm.MeterLabel.Text = $"{r.SignalDbm} dBm\nAZ {r.AzimuthDeg:000}° T{r.TiltDeg}°\n{tag}";
                lm.MeterLabel.Modulate = r.InterferenceHit
                    ? new Color(1.0f, 0.34f, 0.24f)
                    : r.PeakLocked
                        ? new Color(0.24f, 0.98f, 0.64f)
                        : new Color(0.98f, 0.84f, 0.36f);
            }
            else
            {
                lm.MeterLabel.Text = "STANDBY\nOFFLINE";
                lm.MeterLabel.Modulate = new Color(0.86f, 0.68f, 0.32f);
            }

            if (live != lm.WasCommissioned)
            {
                lm.WasCommissioned = live;
                var col = live ? new Color(1.0f, 0.20f, 0.16f) : new Color(1.0f, 0.68f, 0.14f);
                lm.BeaconMat.AlbedoColor = col;
                lm.BeaconMat.Emission = col;
                lm.BeaconMat.EmissionEnergyMultiplier = live ? 5.2f : 3.6f;
            }
        }
    }

    /// <summary>--shots=act6 (FULL2): captures hilltop mast aiming/RF meter, Town Square auction board, RF interference culprit, and Phone Shop roaming counter.</summary>
    private async Task Act6Shots(string path, Camera3D cam)
    {
        var s = Sim.State;
        while (s.ActIndex < 6) Sim.GodNextAct();
        s.Cash = Math.Max(s.Cash, 65_000);
        if (_content.Project("proj-first-mast") is { } fm)
            Telo.Sim.Build.ProjectRules.Finish(s, _content, fm);

        var masts = MastCoverage.FindHilltops(_planet);
        if (masts.Count > 0)
        {
            MobileRules.CommissionMast(s, _planet, masts[0].Id);
            // Crank mast 0 cleanly onto its exact target azimuth & tilt so the meter shows PEAK!
            var (tAz, tTilt, _) = MobileRules.TargetAim(_planet, masts[0]);
            var aim = MobileRules.EnsureAim(s, _planet, masts[0]);
            aim.AzimuthDeg = tAz;
            aim.TiltDeg = tTilt;
            MobileRules.AdjustAzimuth(s, _planet, masts[0].Id, 0);
        }
        MobileRules.OpenPhoneShop(s, _planet);
        MobileRules.SignRoaming(s, RoamingTier.CappedWholesale);
        SpectrumAuctionRules.EnsureOpen(s);
        SpectrumAuctionRules.PlaceBid(s, SpectrumAuctionRules.Band900);
        // Simulate NezTel overnight counter-bid fax on 900 MHz so the board & desk fax show live rivalry
        s.Day += 2;
        SpectrumAuctionRules.DailyTick(s);
        // Spawn a visible town-centre RF interference culprit on Main Street East verge for the hunt shot
        s.Mobile.ActiveInterference = new RfInterferenceHunt
        {
            Id = "rf-shot",
            CulpritName = "Arcing 'OPEN LATE' Neon Transformer",
            Clue = "Buzzing high-voltage shop transformer spraying wideband crackle along Main Street East.",
            AffectedMastId = masts.Count > 1 ? masts[1].Id : "mast-eastgate-crest",
            NearSiteId = "town-start",
            EastM = 72.5,
            SouthM = 11.4,
            StartedDay = s.Day,
        };

        SyncMobileNetwork();
        _holdClock = true;
        s.Minute = 4 * 60;
        _minuteFrac = 0f;
        bool cur = cam.Current;
        cam.Current = true;

        // 1. Hilltop Mast plinth: commissioning cabinet, orange azimuth/tilt crank, mounted tool.rf-meter & tower behind
        if (_liveMasts.Count > 0)
        {
            var lm = _liveMasts[0];
            var h = lm.Host;
            var up = h.GlobalBasis.Y.Normalized();
            var eye = h.ToGlobal(new Vector3(0.4f, 2.35f, 6.2f));
            var look = h.ToGlobal(new Vector3(0.0f, 1.55f, 2.55f));
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, up), eye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-act6-mast-aim.png"));
            GD.Print("SHOT act6-mast-aim saved");
        }

        // 2. Town Square Spectrum Auction Board (site.auction-board) showing live NezTel vs TELO bids
        if (_auctionHost is not null)
        {
            var up = _auctionHost.GlobalBasis.Y.Normalized();
            var eye = _auctionHost.ToGlobal(new Vector3(0.55f, 1.58f, 2.85f));
            var look = _auctionHost.ToGlobal(new Vector3(0.0f, 1.32f, 0.12f));
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, up), eye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-act6-auction.png"));
            GD.Print("SHOT act6-auction saved");
        }

        // 3. Active RF Interference Culprit sparking on Main Street East verge
        if (_rfCulpritHost is not null)
        {
            var up = _rfCulpritHost.GlobalBasis.Y.Normalized();
            var eye = _rfCulpritHost.ToGlobal(new Vector3(1.25f, 1.45f, 2.55f));
            var look = _rfCulpritHost.ToGlobal(new Vector3(0.0f, 0.72f, 0.0f));
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, up), eye);
            Juice.Sparks(_rfCulpritHost.GlobalPosition + up * 0.95f, up, 12, new Color(1.0f, 0.58f, 0.16f), big: true);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-act6-rf-hunt.png"));
            GD.Print("SHOT act6-rf-hunt saved");
        }

        // 4. Main Street TELO Mobile Shop with Wholesale Roaming Term Sheet lectern + lifted HeldPaper in player's eye
        if (_phoneShopHost is not null && _roamingPaper is not null)
        {
            var stand = _phoneShopHost.ToGlobal(new Vector3(1.8f, 0.25f, 9.6f));
            _player.PlaceAt(stand, _phoneShopHost.ToGlobal(new Vector3(0.2f, 1.8f, 1.6f)) - stand);
            cam.Current = false;
            _player.Camera.Current = true;
            _roamingPaperView?.Rebuild();
            Lift(_roamingPaper);
            await Frames(10);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-act6-shop-roaming.png"));
            GD.Print("SHOT act6-shop-roaming saved");
            PapersHome();
            _player.Camera.Current = false;
        }

        GD.Print($"ACT6 SHOTS OK: masts={s.Mobile.CommissionedMasts.Count} peak={MobileRules.PeakAlignedCount(s)} roaming={s.Mobile.Roaming} auctionOutbid={SpectrumAuctionRules.PendingRivalOutbid(s)?.BandLabel}");
        cam.Current = cur;
        _holdClock = false;
    }
}
