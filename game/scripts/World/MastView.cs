using Godot;
using Telo.Sim.Net;
using Telo.Sim.Planet;

namespace Telo.Game.World;

/// <summary>
/// EA2d (Act 6): Hilltop mobile lattice masts with glowing red aviation beacons and terrain-clipped
/// cyan-green coverage rings computed directly from <see cref="MastCoverage"/> over <see cref="PlanetGen"/>.
/// </summary>
public static class MastView
{
    public static Node3D Build(PlanetGen gen, IEnumerable<MastSite> masts)
    {
        var root = new Node3D { Name = "Act6Masts" };
        var steel = new StandardMaterial3D { AlbedoColor = new Color(0.76f, 0.78f, 0.80f), Metallic = 0.45f, Roughness = 0.5f };
        var dishWhite = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.96f, 0.96f), Roughness = 0.4f };
        var beaconMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1f, 0.18f, 0.14f), EmissionEnabled = true,
            Emission = new Color(1f, 0.22f, 0.18f), EmissionEnergyMultiplier = 5.0f,
        };
        var ringMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.15f, 0.92f, 0.78f, 0.85f),
            EmissionEnabled = true, Emission = new Color(0.12f, 0.92f, 0.78f), EmissionEnergyMultiplier = 2.4f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        var fillMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.12f, 0.88f, 0.72f, 0.16f),
            EmissionEnabled = true, Emission = new Color(0.12f, 0.85f, 0.70f), EmissionEnergyMultiplier = 0.6f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };

        float R = (float)gen.RadiusM;
        foreach (var m in masts)
        {
            var up = PlanetBuilder.ToGodot(m.Dir).Normalized();
            float h = Math.Max(0f, (float)m.GroundHeightM);
            var basePos = up * (R + h);

            // Build orthonormal frame aligned to planet normal
            var east = Vector3.Up.Cross(up).Normalized();
            if (east.LengthSquared() < 0.01f) east = Vector3.Right;
            var north = up.Cross(east).Normalized();
            var host = new Node3D { Name = m.Id, Transform = new Transform3D(new Basis(east, up, north), basePos) };

            float towerH = (float)m.TowerHeightM;
            // Concrete plinth + tall steel lattice tower + 3 sector panel antennas + glowing aviation beacon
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
            var beacon = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 1.3f, Height = 2.6f, RadialSegments = 8, Rings = 6 },
                Position = new Vector3(0, towerH + 1.2f, 0), MaterialOverride = beaconMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            host.AddChild(beacon);
            // JUICE1: gentle pulsing aviation beacon bloom
            var btw = host.CreateTween().SetLoops();
            btw.TweenProperty(beacon, "scale", Vector3.One * 1.45f, 0.65f).SetTrans(Tween.TransitionType.Sine);
            btw.TweenProperty(beacon, "scale", Vector3.One * 0.9f, 0.85f).SetTrans(Tween.TransitionType.Sine);
            root.AddChild(host);

            // Terrain-clipped coverage boundary ring + translucent coverage fan hugging the planet!
            var boundary = MastCoverage.CoverageBoundary(gen, m, rays: 48);
            var ringPts = boundary.Select(d =>
            {
                var u = PlanetBuilder.ToGodot(d).Normalized();
                float gh = Math.Max(0f, (float)gen.Height(d));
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
            root.AddChild(new MeshInstance3D { Mesh = stFill.Commit(), MaterialOverride = fillMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });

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
                    Position = (p0 + p1) * 0.5f,
                    MaterialOverride = ringMat,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                var dir = diff / len;
                var refUp = Mathf.Abs(dir.Y) > 0.98f ? Vector3.Right : Vector3.Up;
                var xAx = refUp.Cross(dir).Normalized();
                var zAx = xAx.Cross(dir).Normalized();
                seg.Basis = new Basis(xAx, dir, zAx);
                root.AddChild(seg);
            }
        }
        return root;
    }
}
