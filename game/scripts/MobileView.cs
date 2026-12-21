using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Net;
using Telo.Sim.Planet;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// RICH3 Act 6 Live Mobile Network &amp; Main Street TELO Mobile Shop:
/// - 5 hilltop lattice masts computed via MastCoverage.FindHilltops(_planet), visible in Act 6+
///   - Uncommissioned: pulsing amber standby beacon + interactive plinth ("Hold E to commission")
///   - Commissioned: bright red aviation beacon + glowing cyan terrain-clipped LOS coverage ring!
/// - Main Street East TELO Mobile Shop (shop.phone-shop, Act 6+): open for $600 to multiply mobile signups +40%.
/// Zero floating HUD (INWORLD OK).
/// </summary>
public partial class GameRoot
{
    private sealed class LiveMast
    {
        public MastSite Site = null!;
        public Node3D Host = null!;
        public Node3D CoverageRing = null!;
        public MeshInstance3D Beacon = null!;
        public StandardMaterial3D BeaconMat = null!;
        public Interactable Console = null!;
        public bool WasCommissioned;
    }

    private readonly List<LiveMast> _liveMasts = new();
    private Node3D? _phoneShopHost;
    private Interactable? _phoneShopHot;
    private Label3D? _phoneShopSign;
    private bool _mobileVisible;

    private void BuildMobileNetwork()
    {
        var masts = MastCoverage.FindHilltops(_planet);
        float R = (float)_planet.RadiusM;
        var steel = new StandardMaterial3D { AlbedoColor = new Color(0.76f, 0.78f, 0.80f), Metallic = 0.45f, Roughness = 0.5f };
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
            var north = up.Cross(east).Normalized();

            var host = new Node3D { Name = $"LiveMast_{m.Id}", Transform = new Transform3D(new Basis(east, up, north), basePos), Visible = false };
            float towerH = (float)m.TowerHeightM;
            host.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(4.5f, 1.4f, 4.5f) }, Position = new Vector3(0, 0.4f, 0), MaterialOverride = steel });
            host.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.7f, BottomRadius = 2.0f, Height = towerH, RadialSegments = 4 }, Position = new Vector3(0, towerH / 2, 0), MaterialOverride = steel });
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.Tau / 3f;
                host.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.9f, 4.2f, 0.45f) },
                    Position = new Vector3(Mathf.Cos(a) * 1.6f, towerH - 2.4f, Mathf.Sin(a) * 1.6f),
                    Rotation = new Vector3(0, -a + Mathf.Pi / 2f, 0),
                    MaterialOverride = dishWhite,
                });
            }
            var bMat = new StandardMaterial3D
            {
                AlbedoColor = new Color(1.0f, 0.68f, 0.14f), EmissionEnabled = true,
                Emission = new Color(1.0f, 0.68f, 0.14f), EmissionEnergyMultiplier = 3.8f,
            };
            var beacon = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 1.3f, Height = 2.6f, RadialSegments = 8, Rings = 6 },
                Position = new Vector3(0, towerH + 1.2f, 0), MaterialOverride = bMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            host.AddChild(beacon);

            var console = new Interactable
            {
                Name = $"MastConsole_{m.Id}",
                Position = new Vector3(0, 1.0f, 3.0f),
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
            console.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.65f, 1.15f, 0.45f) }, MaterialOverride = steel });
            console.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.85f, 1.4f, 0.65f) } });
            host.AddChild(console);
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

            _liveMasts.Add(new LiveMast { Site = m, Host = host, CoverageRing = ringRoot, Beacon = beacon, BeaconMat = bMat, Console = console });
        }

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
                ? $"TELO Mobile Shop — OPEN ({Sim.State.Mobile.MobileSubscribers} subs, +${MobileRules.MonthlyRevenue(Sim.State)}/mo)"
                : $"Open TELO Mobile Shop (${(DifficultyRules.IsGod(Sim.State) ? 0 : MobileRules.PhoneShopCost)}) — +40% mobile signups",
            CanUse = () => Sim.State.Mobile?.PhoneShopOpen != true,
            OnUse = () =>
            {
                var res = MobileRules.OpenPhoneShop(Sim.State, _planet);
                Sfx.Play(res.Ok ? "coin.chime" : "ui.no", _phoneShopHost!.GlobalPosition);
                if (res.Ok) Juice.ConfettiBurst(_phoneShopHost!.GlobalPosition + _phoneShopHost.GlobalBasis.Y * 2.2f, 24);
                _pip.Say(res.Message);
                SyncMobileNetwork();
            },
        };
        _phoneShopHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.4f, 2.2f, 1.2f) } });
        _phoneShopHost.AddChild(_phoneShopHot);
        AddChild(_phoneShopHost);
        _phoneShopHost.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 80f, 27.5f, 180f, 0f);
    }

    private void SyncMobileNetwork()
    {
        bool unlocked = MobileRules.IsUnlocked(Sim.State);
        if (unlocked != _mobileVisible)
        {
            _mobileVisible = unlocked;
            if (_phoneShopHost is not null) _phoneShopHost.Visible = unlocked;
            if (_phoneShopHot is not null) _phoneShopHot.CollisionLayer = unlocked ? 2u : 0u;
        }
        if (_phoneShopSign is not null && unlocked)
        {
            _phoneShopSign.Text = Sim.State.Mobile?.PhoneShopOpen == true
                ? $"{Sim.State.Mobile.MobileSubscribers} SUBS"
                : "FIT-OUT $600";
        }
        foreach (var lm in _liveMasts)
        {
            lm.Host.Visible = unlocked;
            lm.Console.CollisionLayer = unlocked ? 2u : 0u;
            bool live = MobileRules.IsCommissioned(Sim.State, lm.Site.Id);
            lm.CoverageRing.Visible = unlocked && live;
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
}
