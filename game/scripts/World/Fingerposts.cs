using Godot;
using Telo.Sim.Planet;

namespace Telo.Game.World;

/// <summary>
/// Road signs: a white direction board beside each road where it leaves a place, facing you as you drive out, with the
/// name of where it goes and how far ("WRENFOLD 0.7 km"), and one at the far end for the way back. The way to a village is read
/// off the world, never off a floating marker (IN_WORLD.md). Looks only: built from the planet's roads, so a road that
/// moves takes its signs with it. Placeholder boxes until the model (`road.sign`).
/// </summary>
public static class Fingerposts
{
    /// <summary>What a place is called on a sign. The town has no name of its own: it's the town.</summary>
    public static string NameOf(string siteId) => siteId switch
    {
        "town-start" => "TOWN",
        "farm-hollow" => "HOLLOW FARM",
        "eastgate" => "EASTGATE",
        "wrenfold" => "WRENFOLD",
        "kettle-cross" => "KETTLE CROSS",
        "highmoor" => "HIGHMOOR",
        "halden" => "HALDEN FLATS",
        "millbrook" => "MILLBROOK",
        "farland" => "FARLAND",
        _ when siteId.StartsWith("quay", StringComparison.Ordinal) => "FERRY",
        _ => siteId.ToUpperInvariant(),
    };

    /// <summary>A place as said in a sentence: "Kettle Cross", "town" for the town.</summary>
    public static string Said(string siteId) => siteId == "town-start" ? "town"
        : string.Join(' ', NameOf(siteId).Split(' ').Select(w => w.Length == 0 ? w : w[0] + w[1..].ToLowerInvariant()));

    /// <summary>The place a point stands in (within its levelled ground and a little more), or null out on the open road.</summary>
    public static string? SiteAt(PlanetGen gen, Vector3 p)
    {
        float R = (float)gen.RadiusM;
        foreach (var s in gen.Sites)
            if ((PlanetBuilder.ToGodot(s.Dir) * R - p).Length() < s.RadiusM * 1.3f) return s.Id;
        return null;
    }

    private static readonly Color Paint = new(0.93f, 0.92f, 0.88f), Ink = new(0.08f, 0.08f, 0.09f), Cap = new(0.12f, 0.12f, 0.13f);

    /// <summary>A post at each end of every road. Call once physics has the terrain (it finds the ground by ray).</summary>
    public static void Build(Node3D root, PlanetGen gen, PhysicsDirectSpaceState3D space)
    {
        float R = (float)gen.RadiusM;
        foreach (var road in gen.Roads)
        {
            var pts = road.Points.Select(PlanetBuilder.ToGodot).ToList();
            float km = 0;
            for (int i = 1; i < pts.Count; i++) km += (pts[i] - pts[i - 1]).Length() * R / 1000f;
            Site? Nearest(Vector3 p) => gen.Sites.OrderBy(s => (PlanetBuilder.ToGodot(s.Dir) - p).LengthSquared()).FirstOrDefault();
            if (Nearest(pts[0]) is not { } from || Nearest(pts[^1]) is not { } to) continue;
            string toName = road.Id.EndsWith("quay", StringComparison.Ordinal) ? "FERRY" : NameOf(to.Id);
            string fromName = NameOf(from.Id);
            Post(root, gen, space, R, pts, from, toName, km);
            var back = Enumerable.Reverse(pts).ToList();
            if (road.Id.EndsWith("quay", StringComparison.Ordinal)) continue;   // at the slipway the ferry is the sign
            Post(root, gen, space, R, back, to, fromName, km);
        }
    }

    /// <summary>
    /// One board on the left of the road (as you drive away from <paramref name="at"/>), just past where the drawn road
    /// starts (three quarters of the place's radius, as <see cref="TownBuilder.BuildRoads"/> leaves it).
    /// </summary>
    private static void Post(Node3D root, PlanetGen gen, PhysicsDirectSpaceState3D space, float R, List<Vector3> pts, Site at, string name, float km)
    {
        var centre = PlanetBuilder.ToGodot(at.Dir);
        // the first point of the road outside the streets, then 12 m on: far enough that the board stands on the open road
        float start = (float)at.RadiusM * 0.75f + 12f;
        Vector3? here = null, along = null;
        for (int i = 1; i < pts.Count; i++)
            if ((pts[i] - centre).Length() * R > start) { here = pts[i]; along = (pts[i] - pts[i - 1]).Normalized(); break; }
        if (here is not { } c || along is not { } dir) return;
        var up = c.Normalized();
        dir = (dir - up * dir.Dot(up)).Normalized();
        var left = up.Cross(dir).Normalized();   // on the left as you leave
        var probe = (c * R + left * 6.6f).Normalized();
        var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(probe * (R + 400), probe * (R - 100), 1));
        if (hit.Count == 0) return;
        var ground = (Vector3)hit["position"];
        // local space: +Y up, +X down the road, +Z towards the road
        var basis = new Basis(dir, up, -left);
        var node = new Node3D { Name = $"Fingerpost-{name}-from-{at.Id}", Transform = new Transform3D(basis, ground) };
        root.AddChild(node);

        if (Props.HasModel("road.sign"))
        {
            // RICH1 cast-iron single-post fingerpost rotated so cream signboard faces back up the road (-X)
            var sign = Props.Make("road.sign");
            sign.Position = new Vector3(0, 0, 1.3f);
            sign.RotationDegrees = new Vector3(0, -90, 0);
            node.AddChild(sign);
            var body = new StaticBody3D { Name = "Posts", CollisionLayer = 1, CollisionMask = 0 };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.22f, 2.2f, 0.22f) }, Position = new Vector3(0, 1.1f, 1.3f) });
            node.AddChild(body);
            node.AddChild(new Label3D
            {
                Text = $"{name}\n{km:0.0} km", FontSize = 64, PixelSize = 0.0024f, Modulate = Ink, OutlineSize = 0, DoubleSided = false,
                Position = new Vector3(-0.064f, 1.90f, 1.3f), Rotation = new Vector3(0, -Mathf.Pi / 2, 0), Width = 650,
            });
        }
        else
        {
            // a direction board on two posts, facing you as you leave (its face looks back up the road, -X), white with black letters
            var lp = new LowPoly()
                .Box(new Vector3(0, 1.0f, 0.1f), new Vector3(0.09f, 2.0f, 0.09f), Paint)
                .Box(new Vector3(0, 1.0f, 2.5f), new Vector3(0.09f, 2.0f, 0.09f), Paint)
                .Box(new Vector3(0, 2.0f, 1.3f), new Vector3(0.05f, 0.9f, 2.8f), Paint)
                .Box(new Vector3(0.012f, 2.0f, 1.3f), new Vector3(0.05f, 0.96f, 2.86f), Cap);   // a dark rim, behind the face
            node.AddChild(lp.Instance("Board"));
            // the two posts are solid (the van stops at them); the board above is out of reach
            var body = new StaticBody3D { Name = "Posts", CollisionLayer = 1, CollisionMask = 0 };
            foreach (float z in new[] { 0.1f, 2.5f })
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.12f, 2.0f, 0.12f) }, Position = new Vector3(0, 1.0f, z) });
            node.AddChild(body);
            node.AddChild(new Label3D
            {
                Text = $"{name}\n{km:0.0} km", FontSize = 64, PixelSize = 0.0056f, Modulate = Ink, OutlineSize = 0, DoubleSided = false,
                Position = new Vector3(-0.035f, 2.0f, 1.3f), Rotation = new Vector3(0, -Mathf.Pi / 2, 0), Width = 2000,
            });
        }
    }
}
