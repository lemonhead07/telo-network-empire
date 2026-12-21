using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// RICH5 Seasonal Town Festivals &amp; Main Street Garlands:
/// - 5 overhead catenary pennant &amp; bulb strands across Main Street (y = 6.2 m, clear of bus &amp; van roofs)
/// - Town Square oak Festival Banner Post at (-10.2, 11.4) (clear of Chronicle crate at -12.6, 11.4)
/// - Hold [E] to sponsor the active seasonal festival ($25, +3 satisfaction across live lines, lights glow brightly!)
/// Zero floating HUD (INWORLD OK).
/// </summary>
public partial class GameRoot
{
    private readonly List<Node3D> _festGarlands = new();
    private readonly List<StandardMaterial3D> _festBulbMats = new();
    private readonly List<StandardMaterial3D> _festFlagMats = new();
    private Node3D? _festPostHost;
    private Interactable? _festPostHot;
    private Label3D? _festBannerLabel;
    private FestivalKind _festShownKind = FestivalKind.None;
    private bool _festShownSponsored;
    private float _festTime;

    private void BuildFestivals()
    {
        var ropeMat = new StandardMaterial3D { AlbedoColor = new Color(0.18f, 0.16f, 0.14f), Roughness = 0.9f };
        var woodMat = new StandardMaterial3D { AlbedoColor = new Color(0.42f, 0.28f, 0.16f), Roughness = 0.85f };
        var boardMat = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.92f, 0.83f), Roughness = 0.88f };

        for (int c = 0; c < 3; c++)
        {
            _festFlagMats.Add(new StandardMaterial3D { AlbedoColor = Colors.White, Roughness = 0.8f, CullMode = BaseMaterial3D.CullModeEnum.Disabled });
            _festBulbMats.Add(new StandardMaterial3D
            {
                AlbedoColor = new Color(1.0f, 0.92f, 0.72f),
                EmissionEnabled = true, Emission = new Color(1.0f, 0.82f, 0.42f), EmissionEnergyMultiplier = 1.6f,
            });
        }

        // 5 overhead festive catenary strands spanning Main Street (south 7.5..25.5 at y=6.2 m)
        float[] eastSpots = { -46f, -26f, -6f, 14f, 34f };
        foreach (float ex in eastSpots)
        {
            var g = new Node3D { Name = $"FestGarland_{ex:0}", Visible = false };
            var a = TownBuilder.Place(_planet, _planet.Town, ex, 7.5f, 0f, 6.2f).Origin;
            var b = TownBuilder.Place(_planet, _planet.Town, ex, 25.5f, 0f, 6.2f).Origin;
            var up = ((a + b) * 0.5f).Normalized();

            const int segs = 12;
            for (int i = 0; i < segs; i++)
            {
                float t0 = i / (float)segs;
                float t1 = (i + 1) / (float)segs;
                float sag0 = Mathf.Sin(t0 * Mathf.Pi) * 0.85f;
                float sag1 = Mathf.Sin(t1 * Mathf.Pi) * 0.85f;
                var p0 = a.Lerp(b, t0) - up * sag0;
                var p1 = a.Lerp(b, t1) - up * sag1;
                var mid = (p0 + p1) * 0.5f;
                float len = (p1 - p0).Length();
                var dir = (p1 - p0).Normalized();
                var right = dir.Cross(up).Normalized();
                if (right.LengthSquared() < 0.01f) right = Vector3.Right;
                var localUp = right.Cross(dir).Normalized();

                // Rope segment
                var seg = new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.03f, 0.03f, len + 0.02f) },
                    MaterialOverride = ropeMat,
                    Transform = new Transform3D(new Basis(right, localUp, dir), mid),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                g.AddChild(seg);

                // Alternating pennant flag & glowing fairy bulb
                var flag = new MeshInstance3D
                {
                    Mesh = new PrismMesh { Size = new Vector3(0.38f, 0.44f, 0.03f) },
                    MaterialOverride = _festFlagMats[i % _festFlagMats.Count],
                    Transform = new Transform3D(new Basis(dir, -localUp, right), mid - localUp * 0.24f),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                g.AddChild(flag);

                var bulb = new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = 0.095f, Height = 0.19f, RadialSegments = 8, Rings = 6 },
                    MaterialOverride = _festBulbMats[(i + 1) % _festBulbMats.Count],
                    Position = p1 - up * 0.08f,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                g.AddChild(bulb);
            }

            // Support timber poles at kerbside ends
            for (int e = 0; e < 2; e++)
            {
                var top = e == 0 ? a : b;
                var basePt = top - up * 6.2f;
                var poleMid = (basePt + top) * 0.5f;
                var pRight = Vector3.Up.Cross(up).Normalized();
                if (pRight.LengthSquared() < 0.01f) pRight = Vector3.Right;
                var pFwd = pRight.Cross(up).Normalized();
                g.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.11f, Height = 6.4f, RadialSegments = 8 },
                    MaterialOverride = woodMat,
                    Transform = new Transform3D(new Basis(pRight, up, pFwd), poleMid),
                });
            }

            AddChild(g);
            _festGarlands.Add(g);
        }

        // Physical painted oak Festival Banner Post at Town Square verge (-10.2, 11.4)
        _festPostHost = new Node3D { Name = "FestivalBannerPost", Visible = false };
        _festPostHost.Transform = TownBuilder.Place(_planet, _planet.Town, -10.2f, 11.4f, 0f, 0f);
        _festPostHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.14f, 2.35f, 0.14f) }, Position = new Vector3(-0.75f, 1.15f, 0), MaterialOverride = woodMat });
        _festPostHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.14f, 2.35f, 0.14f) }, Position = new Vector3(0.75f, 1.15f, 0), MaterialOverride = woodMat });
        _festPostHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.66f, 0.72f, 0.09f) }, Position = new Vector3(0, 1.88f, 0), MaterialOverride = boardMat });
        _festPostHost.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.78f, 0.10f, 0.16f) }, Position = new Vector3(0, 2.28f, 0), MaterialOverride = woodMat });

        // Top celebratory lantern bulbs
        for (int b = 0; b < 3; b++)
        {
            _festPostHost.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.09f, Height = 0.18f, RadialSegments = 8, Rings = 6 },
                Position = new Vector3(-0.55f + b * 0.55f, 2.39f, 0),
                MaterialOverride = _festBulbMats[b],
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }

        _festBannerLabel = new Label3D
        {
            Text = "", Position = new Vector3(0, 1.88f, 0.052f), FontSize = 36, PixelSize = 0.0022f,
            Modulate = new Color(0.14f, 0.12f, 0.10f), OutlineSize = 0, Width = 680,
            AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center,
        };
        _festPostHost.AddChild(_festBannerLabel);
        _festPostHost.AddChild(new Label3D
        {
            Text = "VALLEY FESTIVAL", Position = new Vector3(0, 1.88f, -0.052f), RotationDegrees = new Vector3(0, 180, 0),
            FontSize = 36, PixelSize = 0.0022f, Modulate = new Color(0.14f, 0.12f, 0.10f), OutlineSize = 0,
        });

        _festPostHot = new Interactable
        {
            Name = "FestivalSponsorHot",
            Position = new Vector3(0, 1.4f, 0.2f),
            CollisionLayer = 0, CollisionMask = 0,
            HoldSeconds = () => FestivalRules.Active(Sim.State) is not null && !FestivalRules.IsSponsored(Sim.State) ? 1.0f : 0f,
            Prompt = () =>
            {
                var fest = FestivalRules.Active(Sim.State);
                if (fest is null) return "";
                if (FestivalRules.IsSponsored(Sim.State)) return $"{fest.Name} — Sponsored by TELO! ({fest.Dates})";
                long cost = DifficultyRules.IsGod(Sim.State) ? 0 : FestivalRules.SponsorCost;
                return $"{fest.Name} ({fest.Dates}) — Sponsor ${cost}: {fest.SponsorTask} (+{FestivalRules.SponsorSatBoost} sat)";
            },
            CanUse = () => FestivalRules.Active(Sim.State) is not null && !FestivalRules.IsSponsored(Sim.State),
            OnUse = () =>
            {
                var res = FestivalRules.Sponsor(Sim.State);
                Sfx.Play(res.Ok ? "coin.chime" : "ui.no", _festPostHost.GlobalPosition);
                if (res.Ok)
                {
                    var up = _festPostHost.GlobalBasis.Y.Normalized();
                    Juice.ConfettiBurst(_festPostHost.GlobalPosition + up * 2.4f, 24);
                    Juice.RingPulse(_festPostHost.GlobalPosition + up * 2.2f, new Color(1.0f, 0.84f, 0.28f), 7f, 0.7f, up);
                }
                _pip.Say(res.Message);
                SyncFestivals();
            },
        };
        _festPostHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.8f, 2.2f, 0.7f) } });
        _festPostHost.AddChild(_festPostHot);
        AddChild(_festPostHost);
    }

    private void SyncFestivals()
    {
        if (_festPostHost is null) return;
        var fest = FestivalRules.Active(Sim.State);
        bool on = fest is not null;
        foreach (var g in _festGarlands) g.Visible = on;
        _festPostHost.Visible = on;
        if (_festPostHot is not null) _festPostHot.CollisionLayer = on ? 2u : 0u;
        if (!on || fest is null)
        {
            _festShownKind = FestivalKind.None;
            return;
        }

        bool sponsored = FestivalRules.IsSponsored(Sim.State);
        if (_festShownKind == fest.Kind && _festShownSponsored == sponsored) return;
        _festShownKind = fest.Kind;
        _festShownSponsored = sponsored;

        (Color f0, Color f1, Color f2, Color b0, Color b1, Color b2) = fest.Kind switch
        {
            FestivalKind.SpringFair => (
                new Color(0.95f, 0.66f, 0.76f), new Color(0.62f, 0.90f, 0.74f), new Color(0.98f, 0.92f, 0.56f),
                new Color(1.0f, 0.86f, 0.92f), new Color(0.76f, 1.0f, 0.84f), new Color(1.0f, 0.94f, 0.66f)),
            FestivalKind.MidsummerGala => (
                new Color(0.88f, 0.24f, 0.22f), new Color(0.96f, 0.76f, 0.22f), new Color(0.96f, 0.94f, 0.86f),
                new Color(1.0f, 0.66f, 0.24f), new Color(1.0f, 0.86f, 0.44f), new Color(1.0f, 0.44f, 0.24f)),
            FestivalKind.HarvestFete => (
                new Color(0.92f, 0.56f, 0.16f), new Color(0.72f, 0.28f, 0.14f), new Color(0.92f, 0.76f, 0.24f),
                new Color(1.0f, 0.72f, 0.22f), new Color(1.0f, 0.54f, 0.16f), new Color(1.0f, 0.86f, 0.42f)),
            _ => ( // FrostFair
                new Color(0.86f, 0.16f, 0.16f), new Color(0.14f, 0.56f, 0.28f), new Color(0.96f, 0.80f, 0.24f),
                new Color(1.0f, 0.82f, 0.28f), new Color(0.24f, 0.96f, 0.48f), new Color(1.0f, 0.28f, 0.24f)),
        };
        Color[] flags = { f0, f1, f2 };
        Color[] bulbs = { b0, b1, b2 };
        for (int i = 0; i < 3; i++)
        {
            _festFlagMats[i].AlbedoColor = flags[i];
            _festBulbMats[i].AlbedoColor = bulbs[i];
            _festBulbMats[i].Emission = bulbs[i];
        }
        if (_festBannerLabel is not null)
        {
            string status = sponsored ? "SPONSORED BY TELO" : $"Hold E to sponsor (${FestivalRules.SponsorCost})";
            _festBannerLabel.Text = $"{fest.Name.ToUpperInvariant()}\n{fest.Dates}  ·  {status}";
        }
    }

    private void TickFestivals(float dt)
    {
        if (_festShownKind == FestivalKind.None) return;
        _festTime += dt;
        bool dusk = Hour < 7.0f || Hour > 17.2f;
        float baseE = _festShownSponsored ? (dusk ? 4.6f : 2.2f) : (dusk ? 2.0f : 0.6f);
        for (int i = 0; i < _festBulbMats.Count; i++)
            _festBulbMats[i].EmissionEnergyMultiplier = baseE + Mathf.Sin(_festTime * 2.8f + i * 2.1f) * 0.45f;
    }
}
