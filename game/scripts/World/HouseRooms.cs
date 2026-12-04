using Godot;
using Telo.Sim.Content;

namespace Telo.Game.World;

/// <summary>
/// What is inside a house (ROOM1): one of four furnished front rooms (<c>house.interior-a</c> … <c>-d</c>,
/// <c>tools/models/town.py</c>) picked by the lot's id, and one of eight wallpapers, so next-door neighbours don't match.
/// The model's <c>solid-…</c> boxes become the furniture's collision and are dropped; its <c>paper-…</c> parts (a chimney
/// breast) are papered with the walls. What every layout keeps clear (the hall table, the cable run, the rug where bench
/// jobs go, the door lane) is listed in town.py under "indoors".
/// </summary>
public static class HouseRooms
{
    public const int Layouts = 4;

    /// <summary>The papers (sRGB, as the models' palette): the first four are the ones the house models were drawn with.</summary>
    private static readonly (Color Colour, string Surface)[] Papers =
    {
        (new(0.86f, 0.80f, 0.64f), "wallpaper"),        // cream and gold
        (new(0.74f, 0.80f, 0.70f), "wallpaper"),        // sage
        (new(0.88f, 0.74f, 0.70f), "wallpaper"),        // dusty pink
        (new(0.80f, 0.82f, 0.86f), "wallpaper"),        // pale blue
        (new(0.86f, 0.68f, 0.40f), "wallpaper-bold"),   // mustard, big circles
        (new(0.66f, 0.70f, 0.46f), "wallpaper-bold"),   // avocado
        (new(0.78f, 0.62f, 0.50f), "wallpaper-bold"),   // brown and orange
        (new(0.76f, 0.72f, 0.82f), "wallpaper"),        // lilac
    };

    private static int Hash(string id) { int h = 0; foreach (char c in id) h += c; return h; }

    /// <summary>Which front room (0-3, the model's letter a-d) a house has. Neighbouring ids differ.</summary>
    public static int Layout(string lotId) => Hash(lotId) % Layouts;

    /// <summary>Which wallpaper (0-7) a house has.</summary>
    public static int Paper(string lotId) => (Hash(lotId) * 3 + lotId.Length) % Papers.Length;

    /// <summary>Furnish a house: its front room's furniture (with collision) and its wallpaper on <paramref name="look"/>'s walls.</summary>
    public static void Furnish(StaticBody3D body, LotDef lot, Node3D? look)
    {
        string id = $"house.interior-{(char)('a' + Layout(lot.Id))}";
        Node3D room;
        if (Props.HasModel(id))
        {
            room = Props.Make(id);
            foreach (var part in Props.Parts(room, "solid-"))
            {
                if (part is not MeshInstance3D mi) continue;
                var box = Relative(room, mi) * mi.GetAabb();
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = box.Size }, Position = box.GetCenter() });
                mi.GetParent().RemoveChild(mi);
                mi.QueueFree();
            }
        }
        else room = Placeholder(body);
        room.Name = "Room";
        body.AddChild(room);

        var (colour, surface) = Papers[Paper(lot.Id)];
        Material paper = (Material?)Surfaces.ForColour(colour, surface) ?? new StandardMaterial3D { AlbedoColor = colour, Roughness = 0.9f };
        foreach (var root in new[] { look, room })
            if (root is not null)
                foreach (var part in Props.Parts(root, "paper"))
                    if (part is MeshInstance3D mi) mi.MaterialOverride = paper;
    }

    /// <summary><paramref name="node"/>'s transform in <paramref name="root"/>'s space.</summary>
    private static Transform3D Relative(Node3D root, Node3D node)
    {
        var xf = Transform3D.Identity;
        for (Node? n = node; n is Node3D n3 && n != root; n = n.GetParent()) xf = n3.Transform * xf;
        return xf;
    }

    /// <summary>No model yet: the old sticks of furniture (hall table, sofa, rug, television) as boxes, solid where they were.</summary>
    private static Node3D Placeholder(StaticBody3D body)
    {
        const float F = TownBuilder.HouseFloor;
        var wood = new Color(0.42f, 0.28f, 0.16f); var fabric = new Color(0.36f, 0.42f, 0.5f);
        var lp = new LowPoly();
        void Solid(Vector3 c, Vector3 s, Color col)
        {
            lp.Box(c, s, col);
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = s }, Position = c });
        }
        Solid(new Vector3(-3.35f, F + 0.35f, -0.5f), new Vector3(0.7f, 0.7f, 0.9f), wood);
        Solid(new Vector3(1.6f, F + 0.25f, -2.7f), new Vector3(2.2f, 0.5f, 0.9f), fabric);
        lp.Box(new Vector3(1.6f, F + 0.6f, -3.05f), new Vector3(2.2f, 0.7f, 0.2f), fabric)
          .Box(new Vector3(1.5f, F + 0.01f, -0.9f), new Vector3(2.6f, 0.02f, 1.8f), new Color(0.55f, 0.25f, 0.22f));
        Solid(new Vector3(3.4f, F + 0.3f, 0.8f), new Vector3(0.6f, 0.6f, 1.0f), wood);
        lp.Box(new Vector3(3.35f, F + 0.85f, 0.8f), new Vector3(0.5f, 0.5f, 0.6f), new Color(0.15f, 0.15f, 0.16f))
          .Box(new Vector3(3.09f, F + 0.87f, 0.8f), new Vector3(0.02f, 0.36f, 0.46f), new Color(0.3f, 0.4f, 0.42f));
        return lp.Instance("Furniture");
    }
}
