using Godot;

namespace Telo.Game.World.Verbs;

/// <summary>Small code-built pieces the verbs share (HO2): strands of cable, poles, stakes, ends, tags. Placeholders until modelled.</summary>
public static class VerbKit
{
    public static readonly Color Wood = new(0.33f, 0.24f, 0.16f), Cable = new(0.08f, 0.08f, 0.09f), Rod = new(0.92f, 0.74f, 0.18f),
        Brass = new(0.8f, 0.64f, 0.25f), Grey = new(0.55f, 0.58f, 0.6f), Paper = new(0.95f, 0.92f, 0.82f), Mark = new(1f, 0.82f, 0.15f),
        Copper = new(0.78f, 0.45f, 0.25f), Lamp = new(0.25f, 0.95f, 0.35f), Bad = new(0.95f, 0.2f, 0.15f);

    /// <summary>A thin line (a cable, a rod, a wire): a cylinder stretched between two points with <see cref="Stretch"/>.</summary>
    public static MeshInstance3D Strand(Color colour, float radius = 0.012f) => new()
    {
        Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = 1f, RadialSegments = 5, Rings = 1 },
        MaterialOverride = new StandardMaterial3D { AlbedoColor = colour, Roughness = 0.85f },
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false,
    };

    /// <summary>Lay a strand from a to b (both in its parent's space).</summary>
    public static void Stretch(MeshInstance3D strand, Vector3 a, Vector3 b)
    {
        var d = b - a;
        float len = d.Length();
        strand.Visible = len > 0.01f;
        if (!strand.Visible) return;
        var y = d / len;
        var x = Mathf.Abs(y.Dot(Vector3.Up)) > 0.95f ? Vector3.Right : Vector3.Up.Cross(y).Normalized();
        strand.Transform = new Transform3D(new Basis(x, y * len, x.Cross(y)), (a + b) / 2);
    }

    /// <summary>Something to look at and press E on, switched off until a verb wants it.</summary>
    public static Interactable Hot(string name, Vector3 size)
    {
        var hot = new Interactable { Name = name, CollisionLayer = 0, CollisionMask = 0 };
        hot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        return hot;
    }

    /// <summary>On (look-able) or off.</summary>
    public static void Live(Interactable hot, bool on) => hot.CollisionLayer = on ? 2u : 0u;

    /// <summary>See-through while it's only where something will go.</summary>
    public static void Ghost(Node3D node, bool ghost)
    {
        foreach (var gi in node.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().Append(node as GeometryInstance3D).OfType<GeometryInstance3D>())
        {
            gi.Transparency = ghost ? 0.6f : 0f;
            gi.CastShadow = ghost ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On;
        }
    }

    /// <summary>A line pole as planted: 6 m, a crossarm and two insulators at the top, steps up the side.</summary>
    public static Node3D Pole()
    {
        var lp = new LowPoly().Cylinder(Vector3.Zero, 0.13f, 0.1f, 6f, 7, Wood)
            .Box(new Vector3(0, 5.6f, 0), new Vector3(1.0f, 0.09f, 0.09f), Wood * 0.8f)
            .Cylinder(new Vector3(-0.4f, 5.65f, 0), 0.04f, 0.04f, 0.1f, 6, new Color(0.85f, 0.85f, 0.78f))
            .Cylinder(new Vector3(0.4f, 5.65f, 0), 0.04f, 0.04f, 0.1f, 6, new Color(0.85f, 0.85f, 0.78f))
            .Cylinder(new Vector3(0, -0.02f, 0), 0.36f, 0.36f, 0.05f, 9, new Color(0.36f, 0.26f, 0.16f));
        for (int i = 0; i < 6; i++) lp.Box(new Vector3(i % 2 == 0 ? -0.1f : 0.1f, 2.2f + i * 0.4f, 0), new Vector3(0.18f, 0.03f, 0.03f), Grey);
        return Props.Make("piece.pole-planted", () => lp.Instance("Pole"));
    }

    /// <summary>A marker stake with a hook where a cable is clipped along the ground (a trench, a duct, a verge).</summary>
    public static Node3D Stake()
    {
        var lp = new LowPoly().Box(new Vector3(0, 0.45f, 0), new Vector3(0.05f, 0.9f, 0.05f), Wood * 1.4f)
            .Box(new Vector3(0, 0.86f, 0.035f), new Vector3(0.07f, 0.05f, 0.03f), Grey)
            .Box(new Vector3(0, 0.7f, 0.03f), new Vector3(0.06f, 0.1f, 0.006f), Mark);   // the yellow flag of a marked route
        return Props.Make("piece.route-stake", () => lp.Instance("Stake"));
    }

    /// <summary>A cable end in the hand (piece.cable-end): black sheath, copper showing. Rods are yellow.</summary>
    public static Node3D End(bool rods)
    {
        if (rods) return Props.Make("piece.rods", () => new LowPoly().Cylinder(new Vector3(0, -0.15f, 0), 0.012f, 0.012f, 0.5f, 6, Rod).Instance("Rods"));
        return Props.Make("piece.cable-end", () => new LowPoly().Cylinder(Vector3.Zero, 0.018f, 0.018f, 0.16f, 6, Cable)
            .Cylinder(new Vector3(0, 0.16f, 0), 0.01f, 0.01f, 0.04f, 5, Copper).Instance("CableEnd"));
    }

    /// <summary>A tag printed on a thing (a terminal's number, a pair's label): flat on its face, never floating.</summary>
    public static Label3D Tag(string text, float size = 0.0012f) => new()
    {
        Text = text, FontSize = 32, PixelSize = size, Modulate = new Color(0.1f, 0.08f, 0.06f), OutlineSize = 0, DoubleSided = false,
    };
}
