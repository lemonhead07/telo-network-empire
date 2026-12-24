using System.Text.Json;
using Godot;

namespace Telo.Game.World;

/// <summary>
/// What things are made of (LOOK2): brick, roof tiles, floorboards, asphalt ... A model's materials are named after their
/// palette colour (tools/models); <c>content/surfaces.json</c> says which surface each one is. A surface is a small greyscale
/// detail texture (<c>assets/textures</c>, made by <c>tools/textures/make.py</c>) that <c>shaders/surface.gdshader</c> lays
/// over the material's own colour, flat on each face, so no model needs UVs. <see cref="Props.Make"/> applies it to every
/// model as it loads; code-built boxes and roads ask for a material with <see cref="ForColour"/>, <see cref="ForVertexColour"/>
/// or <see cref="ForRoad"/>. Looks only: nothing here changes where anything is or what it does.
/// </summary>
public static class Surfaces
{
    private sealed record Surface(string Name, Texture2D Texture, float Tile, float Strength, float Bump, float Macro, float? Roughness, float Specular);

    private static Shader? _shader;
    private static Dictionary<string, Surface>? _surfaces;
    private static readonly Dictionary<string, string> _materials = new();
    private static readonly Dictionary<string, Dictionary<string, string>> _models = new();
    private static readonly Dictionary<(string, Color, float, float), ShaderMaterial> _mats = new();
    private static readonly Dictionary<(Mesh, Transform3D, string), Mesh> _baked = new();

    /// <summary>--no-surfaces: everything flat colour again, as before LOOK2 (for before-and-after pictures).</summary>
    public static readonly bool Off = OS.GetCmdlineUserArgs().Contains("--no-surfaces");

    /// <summary>Model materials with no line in surfaces.json, seen while loading models (name and model).</summary>
    public static readonly SortedSet<string> Missing = new();

    private static Dictionary<string, Surface> Table
    {
        get
        {
            if (_surfaces is not null) return _surfaces;
            _surfaces = new();
            _shader = GD.Load<Shader>("res://shaders/surface.gdshader");
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://content/surfaces.json"));
            foreach (var s in doc.RootElement.GetProperty("surfaces").EnumerateObject())
            {
                var tex = GD.Load<Texture2D>($"res://assets/textures/{s.Value.GetProperty("texture").GetString()}.png");
                if (tex is null) { GD.PushWarning($"surface {s.Name}: no texture"); continue; }
                float Opt(string prop, float fallback) => s.Value.TryGetProperty(prop, out var el) ? el.GetSingle() : fallback;
                float? rough = s.Value.TryGetProperty("roughness", out var rel) ? rel.GetSingle() : null;
                _surfaces[s.Name] = new Surface(s.Name, tex, s.Value.GetProperty("tile").GetSingle(), s.Value.GetProperty("strength").GetSingle(),
                    Opt("bump", 0f), Opt("macro", 0f), rough, Opt("specular", 0.25f));
            }
            foreach (var m in doc.RootElement.GetProperty("materials").EnumerateObject()) _materials[m.Name] = m.Value.GetString()!;
            foreach (var m in doc.RootElement.GetProperty("models").EnumerateObject())
                _models[m.Name] = m.Value.EnumerateObject().ToDictionary(e => e.Name, e => e.Value.GetString()!);
            return _surfaces;
        }
    }

    /// <summary>The surface a model's material is made of: "plain" for none, null when surfaces.json doesn't say.</summary>
    public static string? SurfaceOf(string material, string propId)
    {
        _ = Table;
        if (_models.TryGetValue(propId, out var own) && own.TryGetValue(material, out var s)) return s;
        int dot = propId.IndexOf('.');
        if (dot > 0 && _models.TryGetValue(propId[..(dot + 1)], out var group) && group.TryGetValue(material, out s)) return s;
        return _materials.TryGetValue(material, out s) ? s : null;
    }

    private static ShaderMaterial Make(Surface s, Color albedo, float roughness, float metallic, bool vertexColour, bool posFromUv)
    {
        var m = new ShaderMaterial { Shader = _shader };
        m.SetShaderParameter("albedo", albedo);
        m.SetShaderParameter("vertex_colour", vertexColour);
        m.SetShaderParameter("detail", s.Texture);
        m.SetShaderParameter("tile", s.Tile);
        m.SetShaderParameter("strength", s.Strength);
        m.SetShaderParameter("roughness", s.Roughness ?? roughness);
        m.SetShaderParameter("metallic", metallic);
        m.SetShaderParameter("bump", s.Bump);
        m.SetShaderParameter("macro", s.Macro);
        m.SetShaderParameter("specular", s.Specular);
        m.SetShaderParameter("pos_from_uv", posFromUv);
        return m;
    }

    /// <summary>A code-built box (BoxMesh, RoomBuilder) of this colour made of <paramref name="surface"/>. Null if there's no such surface.</summary>
    public static ShaderMaterial? ForColour(Color colour, string surface, float roughness = 0.85f)
    {
        if (Off || !Table.TryGetValue(surface, out var s)) return null;
        var key = ("box:" + surface, colour, roughness, 0f);
        if (!_mats.TryGetValue(key, out var m)) _mats[key] = m = Make(s, colour, roughness, 0, vertexColour: false, posFromUv: false);
        return m;
    }

    /// <summary>A LowPoly mesh (vertex colours, as <see cref="LowPoly.Material"/>) made of <paramref name="surface"/>.</summary>
    public static Material ForVertexColour(string surface)
    {
        if (Off || !Table.TryGetValue(surface, out var s)) return LowPoly.Material;
        var key = ("vc:" + surface, Colors.White, 0.92f, 0f);
        if (!_mats.TryGetValue(key, out var m)) _mats[key] = m = Make(s, Colors.White, 0.92f, 0, vertexColour: true, posFromUv: false);
        return m;
    }

    /// <summary>A LowPoly mesh's instance made of <paramref name="surface"/> (its vertex colours kept): <c>lp.Instance("Driveway").MadeOf("concrete")</c>.</summary>
    public static MeshInstance3D MadeOf(this MeshInstance3D mi, string surface)
    {
        mi.MaterialOverride = ForVertexColour(surface);
        return mi;
    }

    /// <summary>A LowPoly road laid in world space round the curve of the planet: the texture lies in one fixed plane,
    /// across <paramref name="along"/> and <paramref name="up"/> (both unit, at right angles), so it doesn't jump between faces.</summary>
    public static Material ForRoad(string surface, Vector3 along, Vector3 up)
    {
        if (Off || !Table.TryGetValue(surface, out var s)) return LowPoly.Material;
        var m = Make(s, Colors.White, 0.92f, 0, vertexColour: true, posFromUv: false);
        var across = up.Cross(along).Normalized();
        m.SetShaderParameter("frame_along", across);
        m.SetShaderParameter("frame_up", along.Normalized());
        return m;
    }

    /// <summary>Give a freshly made model its surfaces: every mesh under <paramref name="root"/> whose materials are made of
    /// something gets a copy with the model's own positions written into UV and UV2 (made once per mesh) and the surface's material.</summary>
    public static void Apply(Node root, string propId)
    {
        void Walk(Node n, Transform3D toRoot)
        {
            foreach (var c in n.GetChildren())
            {
                var xf = c is Node3D n3 ? toRoot * n3.Transform : toRoot;
                if (c is MeshInstance3D mi && mi.Mesh is { } mesh) mi.Mesh = Prepare(mesh, xf, propId);
                Walk(c, xf);
            }
        }
        Walk(root, Transform3D.Identity);
    }

    /// <summary>One mesh with its surfaces (its positions taken through <paramref name="toRoot"/> into the model's space).
    /// The mesh itself if none of its materials is made of anything.</summary>
    public static Mesh Prepare(Mesh mesh, Transform3D toRoot, string propId)
    {
        if (Off) return mesh;
        var key = (mesh, toRoot, propId);
        if (_baked.TryGetValue(key, out var done)) return done;
        var table = Table;
        int count = mesh.GetSurfaceCount();
        var mats = new Material?[count];
        bool any = false;
        for (int i = 0; i < count; i++)
        {
            var src = mesh.SurfaceGetMaterial(i);
            mats[i] = src;
            if (src is not BaseMaterial3D bm || string.IsNullOrEmpty(src.ResourceName)) continue;
            var name = src.ResourceName;
            var surface = SurfaceOf(name, propId);
            if (surface is null) { Missing.Add($"{name} ({propId})"); continue; }
            if (surface == "plain" || !table.TryGetValue(surface, out var s)) continue;
            var mkey = (surface, bm.AlbedoColor, bm.Roughness, bm.Metallic);
            if (!_mats.TryGetValue(mkey, out var m)) _mats[mkey] = m = Make(s, bm.AlbedoColor, bm.Roughness, bm.Metallic, vertexColour: false, posFromUv: true);
            mats[i] = m;
            any = true;
        }
        if (!any) return _baked[key] = mesh;
        var baked = new ArrayMesh { ResourceName = mesh.ResourceName };
        for (int i = 0; i < count; i++)
        {
            var arrays = mesh.SurfaceGetArrays(i);
            var verts = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv = new Vector2[verts.Length];
            var uv2 = new Vector2[verts.Length];
            for (int v = 0; v < verts.Length; v++)
            {
                var p = toRoot * verts[v];
                uv[v] = new Vector2(p.X, p.Y);
                uv2[v] = new Vector2(p.Z, 0);
            }
            arrays[(int)Mesh.ArrayType.TexUV] = uv;
            arrays[(int)Mesh.ArrayType.TexUV2] = uv2;
            arrays[(int)Mesh.ArrayType.Tangent] = default;
            var prim = mesh is ArrayMesh am ? am.SurfaceGetPrimitiveType(i) : Mesh.PrimitiveType.Triangles;
            baked.AddSurfaceFromArrays(prim, arrays);
            baked.SurfaceSetMaterial(i, mats[i]);
        }
        return _baked[key] = baked;
    }

    /// <summary>Every material of every model in assets/models with no line in surfaces.json (for the --shots=surfaces run).</summary>
    public static List<string> Audit()
    {
        var missing = new SortedSet<string>(Missing);
        foreach (var f in DirAccess.GetFilesAt("res://assets/models").Where(f => f.EndsWith(".glb")))
        {
            var id = f[..^4];
            if (GD.Load<PackedScene>($"res://assets/models/{f}")?.Instantiate() is not { } root) continue;
            foreach (var mi in root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                for (int i = 0; mi.Mesh is { } m && i < m.GetSurfaceCount(); i++)
                    if (m.SurfaceGetMaterial(i) is { ResourceName: { Length: > 0 } name } && SurfaceOf(name, id) is null) missing.Add($"{name} ({id})");
            root.Free();
        }
        return missing.ToList();
    }
}
