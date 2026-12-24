using Godot;
using Telo.Sim.Content;
using Telo.Sim.Planet;

namespace Telo.Game.World;

/// <summary>
/// Set dressing round where people live: gardens (lawn, fences, hedges, flower beds, a tree, a shed, a washing line),
/// street lamps and a phone box, and a patchwork of fields with hedgerows outside each settlement.
/// Looks only: nothing here has collision or decides anything. Seeded from lot ids and the planet seed, so the same
/// world always looks the same. Placeholder shapes (D15) until models.
/// </summary>
public static class TownDressing
{
    // ---- colours -------------------------------------------------------------------------------
    private static readonly Color Hedge = new(0.24f, 0.42f, 0.20f), Wood = new(0.48f, 0.38f, 0.27f), Post = new(0.38f, 0.29f, 0.20f);
    private static readonly Color Picket = new(0.92f, 0.90f, 0.84f), Brick = new(0.62f, 0.36f, 0.28f), Slab = new(0.70f, 0.68f, 0.62f);
    private static readonly Color Soil = new(0.36f, 0.26f, 0.17f), Leaf = new(0.36f, 0.58f, 0.24f), Trunk = new(0.38f, 0.27f, 0.17f);
    private static readonly Color[] Flowers = { new(0.85f, 0.20f, 0.20f), new(0.95f, 0.82f, 0.25f), new(0.95f, 0.95f, 0.92f), new(0.62f, 0.38f, 0.75f), new(0.95f, 0.55f, 0.65f) };
    private static readonly Color[] Washing = { new(0.85f, 0.3f, 0.3f), new(0.3f, 0.5f, 0.85f), new(0.95f, 0.95f, 0.9f), new(0.95f, 0.8f, 0.3f) };

    /// <summary>Back gardens run at most this far behind a house's centre (less where they meet the gardens of the next street);
    /// front gardens stop this far short of the street's centre line; a plot is at most this wide either side of the house.</summary>
    private const float MaxBack = 14f, FrontFromStreet = 6.5f, MaxHalfPlot = 11f;

    /// <summary>A stable hash (string.GetHashCode changes between runs).</summary>
    private static uint Hash(string s, uint salt = 0)
    {
        uint h = 2166136261u ^ salt;
        foreach (char ch in s) { h ^= ch; h *= 16777619u; }
        h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12;
        return h;
    }

    private static float Frac(uint h, int shift) => ((h >> shift) & 0xFF) / 255f;

    // =============================================================================================
    //  Gardens and street furniture (built with the town)
    // =============================================================================================

    public static void Gardens(Node3D root, PlanetGen gen, Town town)
    {
        var lots = town.Lots.Where(l => l.Lot.Kind != LotKind.Farm).ToList();
        foreach (var view in lots)
        {
            if (view.Lot.Kind == LotKind.Shop)
            {
                var host = new Node3D { Name = "PhoneBoxHost", Position = new Vector3(6.4f, 0, 5.6f) };
                host.AddChild(Props.Make("street.phone-box", () => PhoneBox(Vector3.Zero)));
                view.Body.AddChild(host);
                town.PhoneBoxHost = host;
                continue;
            }
            if (view.Lot.Kind != LotKind.House || TownBuilder.StreetOf(view.Lot) is not { } street) continue;
            var garden = Garden(view.Lot, street, lots, view.Body);
            if (garden.GetChildCount() > 0) view.Body.AddChild(garden);
        }
        StreetLamps(root, gen, lots, town.StreetLights, town.Lamps);
    }

    /// <summary>World east of a point at local x in a lot (yaw 0 faces south, so +x is east; yaw 180 turns it round).</summary>
    private static int EastSign(LotDef lot) => Mathf.Abs(Mathf.Wrap((float)lot.Yaw, -180f, 180f)) < 90 ? 1 : -1;

    private static Node3D Garden(LotDef lot, TownBuilder.Street street, List<LotView> all, Node3D body)
    {
        var garden = new Node3D { Name = "Garden" };
        // FULL1: separate surface-tagged meshes so every material gets its own LOOK2 texture from surfaces.json
        var lawn = new LowPoly();
        var wood = new LowPoly();
        var picket = new LowPoly();
        var brick = new LowPoly();
        var hedge = new LowPoly();
        var paving = new LowPoly();
        var soil = new LowPoly();
        var roof = new LowPoly();
        var trim = new LowPoly();
        var tufts = new LowPoly();
        uint h = Hash(lot.Id);
        int es = EastSign(lot);
        bool facingSouth = es == 1;
        float zStreet = facingSouth ? street.At - (float)lot.South : (float)lot.South - street.At;
        float zf = zStreet - FrontFromStreet;
        float driveX = TownBuilder.DriveSide(lot, facingSouth, street) * TownBuilder.DriveOffset;

        // how far the plot runs either side: halfway to the next building in the row, at most 11 m
        LotView? Neighbour(int side) => all.Where(o => o.Lot != lot && o.Lot.Site == lot.Site && Mathf.Abs((float)(o.Lot.South - lot.South)) < 3
                && Mathf.Sign((float)(o.Lot.East - lot.East)) == side * es && Mathf.Abs((float)(o.Lot.East - lot.East)) < 2 * MaxHalfPlot + 4)
            .OrderBy(o => Mathf.Abs((float)(o.Lot.East - lot.East))).FirstOrDefault();
        var left = Neighbour(-1); var right = Neighbour(1);
        float hwL = left is null ? MaxHalfPlot : Mathf.Min(MaxHalfPlot, Mathf.Abs((float)(left.Lot.East - lot.East)) / 2);
        float hwR = right is null ? MaxHalfPlot : Mathf.Min(MaxHalfPlot, Mathf.Abs((float)(right.Lot.East - lot.East)) / 2);
        // RD1: a lane running past the side of the plot (a north-south street) takes its width: the garden stops at its pavement
        foreach (var lane in TownBuilder.Streets.Where(st => st.NorthSouth && st.Site == lot.Site && st.From < lot.South + 12 && st.To > lot.South - 12))
        {
            float dx = lane.At - (float)lot.East, room = Mathf.Abs(dx) - TownBuilder.StreetHalfWidth - TownBuilder.PavementWidth - 0.4f;
            if (room <= 0 || room > MaxHalfPlot) continue;
            if (Mathf.Sign(dx) * es > 0) hwR = Mathf.Min(hwR, room); else hwL = Mathf.Min(hwL, room);
        }

        // back to back with the next street's gardens: meet halfway, and only one of the two builds the shared fence
        var behind = all.Where(o => o.Lot != lot && o.Lot.Site == lot.Site && Mathf.Abs((float)(o.Lot.East - lot.East)) < 2 * MaxHalfPlot
                && Mathf.Sign((float)(lot.South - o.Lot.South)) == es && Mathf.Abs((float)(o.Lot.South - lot.South)) < 2 * MaxBack + 2)
            .OrderBy(o => Mathf.Abs((float)(o.Lot.South - lot.South))).FirstOrDefault();
        float BackZ = behind is null ? -MaxBack : -Mathf.Abs((float)(behind.Lot.South - lot.South)) / 2;
        bool backFence = behind is null || behind.Lot.Kind != LotKind.House || facingSouth;

        // --- lawn: softly dappled mown turf (GROUND1: gentle sheen instead of hard zebra bars) -----
        bool tidy = lot.Archetype is not ("student" or "gamer");
        var g1 = tidy ? new Color(0.455f, 0.595f, 0.295f) : new Color(0.515f, 0.575f, 0.325f);
        var g2 = tidy ? new Color(0.435f, 0.570f, 0.280f) : new Color(0.495f, 0.555f, 0.310f);
        const float Stripe = 1.6f, PatchLen = 4.2f;
        int k = 0;
        for (float x = -hwL; x < hwR - 0.01f; x += Stripe, k++)
        {
            float x1 = Mathf.Min(x + Stripe, hwR);
            var baseCol = k % 2 == 0 ? g1 : g2;
            int j = 0;
            for (float z = BackZ; z < zf - 0.01f; z += PatchLen, j++)
            {
                float z1 = Mathf.Min(z + PatchLen, zf);
                uint ph = Hash(lot.Id, (uint)(k * 97 + j * 31 + 17));
                float drift = 0.965f + Frac(ph, 4) * 0.07f;
                var c = new Color(baseCol.R * drift, baseCol.G * (drift + (Frac(ph, 12) - 0.5f) * 0.025f), baseCol.B * drift);
                lawn.Quad(new Vector3(x, 0.015f, z), new Vector3(x1, 0.015f, z), new Vector3(x1, 0.015f, z1), new Vector3(x, 0.015f, z1), c, Vector3.Up);
            }
        }

        // tiny soft grass tufts tucked along fences, hedges, and path borders so sharp 90° edges melt into the lawn
        void AddTuft(Vector3 at, uint th, float scale = 1f)
        {
            float baseAng = Frac(th, 0) * Mathf.Tau;
            var colA = (tidy ? g1 : g2) * (0.86f + Frac(th, 8) * 0.16f);
            var colB = g2 * (0.90f + Frac(th, 16) * 0.18f);
            colA.A = 1f; colB.A = 1f;
            for (int b = 0; b < 3; b++)
            {
                float ang = baseAng + b * (Mathf.Tau / 3f) + (Frac(th, b * 6) - 0.5f) * 0.4f;
                float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                var outDir = new Vector3(ca, 0, sa);
                var sideVec = new Vector3(-sa, 0, ca) * (0.045f * scale);
                float ht = (0.11f + Frac(th, 10 + b * 4) * 0.08f) * scale;
                float lean = 0.06f * scale;
                var p0 = at + new Vector3(0, 0.012f, 0) + outDir * 0.02f - sideVec;
                var p1 = at + new Vector3(0, 0.012f, 0) + outDir * 0.02f + sideVec;
                var top = at + new Vector3(0, 0.012f + ht, 0) + outDir * (0.02f + lean);
                tufts.Tri(p0, p1, top, b == 1 ? colB : colA, outDir + Vector3.Up * 0.7f);
            }
        }

        // --- fences: close-board down the sides and across the back ---------------------------------
        void BoardFence(Vector3 a, Vector3 b, float inwardSign)
        {
            var mid = (a + b) / 2; var d = b - a; float len = d.Length();
            bool alongX = Mathf.Abs(d.X) > Mathf.Abs(d.Z);
            wood.Box(mid + new Vector3(0, 0.6f, 0), alongX ? new Vector3(len, 1.15f, 0.05f) : new Vector3(0.05f, 1.15f, len), Wood);
            int posts = Mathf.Max(1, Mathf.RoundToInt(len / 2.4f));
            for (int i = 0; i <= posts; i++) wood.Box(a + d * (i / (float)posts) + new Vector3(0, 0.65f, 0), new Vector3(0.11f, 1.3f, 0.11f), Post);
            var inward = alongX ? new Vector3(0, 0, inwardSign * 0.18f) : new Vector3(inwardSign * 0.18f, 0, 0);
            int clumps = Mathf.Max(2, Mathf.RoundToInt(len / 2.2f));
            for (int i = 0; i < clumps; i++)
            {
                uint th = Hash(lot.Id, (uint)(i * 193 + (alongX ? 501 : 809) + (inwardSign > 0 ? 11 : 23)));
                float f = (i + 0.25f + Frac(th, 4) * 0.5f) / clumps;
                AddTuft(a + d * f + inward, th, 0.9f + Frac(th, 20) * 0.45f);
            }
        }
        if (backFence) BoardFence(new Vector3(-hwL, 0, BackZ), new Vector3(hwR, 0, BackZ), 1f);
        BoardFence(new Vector3(-hwL, 0, BackZ), new Vector3(-hwL, 0, 3.5f), 1f);
        if (right is null || right.Lot.Kind != LotKind.House) BoardFence(new Vector3(hwR, 0, BackZ), new Vector3(hwR, 0, 3.5f), -1f);

        // --- the front boundary: hedge, picket fence, low wall, or open lawn; gaps for the path and drive
        int front = (int)(h % 4);
        var gaps = new List<(float A, float B)> { (-0.9f, 0.9f), (driveX - 1.9f, driveX + 1.9f) };
        var runs = new List<(float A, float B)>();
        float cur = -hwL;
        foreach (var (a, b) in gaps.OrderBy(g => g.A)) { if (a > cur + 0.3f) runs.Add((cur, Mathf.Min(a, hwR))); cur = Mathf.Max(cur, b); }
        if (hwR > cur + 0.3f) runs.Add((cur, hwR));
        int runIdx = 0;
        foreach (var (a, b) in runs)
        {
            float mid = (a + b) / 2, len = b - a;
            switch (front)
            {
                case 0: hedge.Box(new Vector3(mid, 0.45f, zf), new Vector3(len, 0.9f, 0.7f), Hedge * (0.95f + Frac(h, 8) * 0.12f)); break;
                case 1:
                    picket.Box(new Vector3(mid, 0.45f, zf), new Vector3(len, 0.06f, 0.04f), Picket);
                    for (float x = a + 0.12f; x < b; x += 0.32f) picket.Box(new Vector3(x, 0.42f, zf), new Vector3(0.09f, 0.84f, 0.03f), Picket);
                    break;
                case 2:
                    brick.Box(new Vector3(mid, 0.3f, zf), new Vector3(len, 0.6f, 0.3f), Brick);
                    paving.Box(new Vector3(mid, 0.63f, zf), new Vector3(len + 0.04f, 0.06f, 0.36f), Slab);
                    break;
                default: break; // open-plan: the lawn runs to the pavement
            }
            if (front != 3)
            {
                int fc = Mathf.Max(1, Mathf.RoundToInt(len / 1.9f));
                for (int i = 0; i < fc; i++)
                {
                    uint th = Hash(lot.Id, (uint)(runIdx * 431 + i * 73 + 91));
                    float tx = a + (i + 0.2f + Frac(th, 6) * 0.6f) * (len / fc);
                    AddTuft(new Vector3(tx, 0, zf - (front == 0 ? 0.46f : 0.22f)), th, 0.85f + Frac(th, 18) * 0.4f);
                }
            }
            runIdx++;
        }

        // a path of stepping stones to the front door, with subtle stone tone drift and tiny edge tufts
        int stoneIdx = 0;
        for (float z = 5.4f; z < zf - 0.2f; z += 0.95f, stoneIdx++)
        {
            uint sh = Hash(lot.Id, (uint)(stoneIdx * 59 + 303));
            var stoneCol = Slab * (0.96f + Frac(sh, 8) * 0.08f);
            stoneCol.A = 1f;
            paving.Box(new Vector3(0, 0.03f, z), new Vector3(0.95f, 0.04f, 0.6f), stoneCol);
            if (stoneIdx % 2 == 0)
            {
                float sideS = ((sh >> 3) & 1) == 0 ? -0.58f : 0.58f;
                AddTuft(new Vector3(sideS, 0, z + (Frac(sh, 16) - 0.5f) * 0.35f), sh, 0.72f);
            }
        }
        var mail = (h >> 4) % 3 == 0 ? new Color(0.25f, 0.4f, 0.3f) : new Color(0.7f, 0.2f, 0.16f);
        float mz = zf + 0.7f;
        wood.Box(new Vector3(1.35f, 0.5f, mz), new Vector3(0.08f, 1.0f, 0.08f), Post);
        trim.Box(new Vector3(1.35f, 1.1f, mz), new Vector3(0.3f, 0.26f, 0.46f), mail);

        // flower beds under the front windows (kept low: the junction box goes on the wall above the left one)
        foreach (float x in new[] { -2.5f, 2.5f })
        {
            soil.Box(new Vector3(x, 0.06f, 3.95f), new Vector3(1.7f, 0.12f, 0.65f), Soil);
            for (int i = 0; i < 5; i++)
            {
                uint fh = Hash(lot.Id, (uint)(i * 31 + (x > 0 ? 7 : 0)));
                var col = Flowers[(fh + (h >> 3)) % (uint)Flowers.Length];
                float fx = x - 0.65f + i * 0.33f, fz = 3.8f + Frac(fh, 8) * 0.3f, fy = 0.2f + Frac(fh, 16) * 0.12f;
                trim.Box(new Vector3(fx, fy / 2 + 0.05f, fz), new Vector3(0.04f, fy, 0.04f), Leaf * 0.8f).Box(new Vector3(fx, fy + 0.08f, fz), new Vector3(0.16f, 0.12f, 0.16f), col);
            }
        }
        // a shrub by each back corner of the house
        hedge.Gem(new Vector3(-4.8f, 0.55f, -2.6f), 0.7f, 0.55f, 0.5f, 6, Hedge * 1.1f).Gem(new Vector3(4.8f, 0.5f, -2.8f), 0.6f, 0.5f, 0.45f, 6, Hedge);

        // --- the back garden: a tree, then some of a shed, a vegetable patch, a washing line ---------
        int side = (h >> 9) % 2 == 0 ? 1 : -1;
        float treeX = side * Mathf.Min(6.5f + Frac(h, 12) * 2f, (side > 0 ? hwR : hwL) - 2f);
        var treeAt = new Vector3(treeX, 0, Mathf.Min(-6.5f, BackZ + 4.5f + Frac(h, 20) * 2f));
        float treeScale = 0.85f + Frac(h, 6) * 0.45f;
        string treeId = (h >> 25) % 3 == 0 ? "nature.oak" : "nature.fruit-tree";   // most gardens have an apple tree
        if (Props.HasModel(treeId))
        {
            var tree = Props.Make(treeId);
            tree.Position = treeAt;
            tree.Scale = Vector3.One * (treeId == "nature.oak" ? treeScale : treeScale * 1.2f);
            tree.RotationDegrees = new Vector3(0, Frac(h, 14) * 360f, 0);
            body.AddChild(tree);
        }
        else Tree(trim, treeAt, treeScale);
        if ((h >> 13) % 5 < 3)
        {
            float sx = -side * ((side > 0 ? hwL : hwR) - 1.7f);
            var shedCol = new Color(0.45f + Frac(h, 2) * 0.15f, 0.42f, 0.32f);
            wood.Box(new Vector3(sx, 0.95f, BackZ + 1.7f), new Vector3(2.0f, 1.9f, 1.8f), shedCol)
                .Box(new Vector3(sx, 0.85f, BackZ + 2.62f), new Vector3(0.7f, 1.6f, 0.04f), shedCol * 0.7f);
            roof.GableRoof(new Vector3(sx, 1.9f, BackZ + 1.7f), 2.3f, 2.1f, 0.6f, new Color(0.3f, 0.3f, 0.32f));
        }
        if ((h >> 17) % 2 == 0)
        {
            var c = new Vector3(-side * 3.2f, 0, -8.5f);
            soil.Box(c + new Vector3(0, 0.06f, 0), new Vector3(3.6f, 0.12f, 2.6f), Soil);
            for (int r = 0; r < 4; r++)
                for (int i = 0; i < 5; i++)
                    hedge.Gem(c + new Vector3(-1.4f + i * 0.7f, 0.2f, -0.95f + r * 0.63f), 0.17f, 0.12f, 0.05f, 4, Leaf * (r % 2 == 0 ? 1f : 0.85f));
        }
        if ((h >> 21) % 3 != 0)
        {
            // a rotary washing line with the week's washing on it
            var c = new Vector3(side * 1.2f, 0, -7f);
            trim.Box(c + new Vector3(0, 1.0f, 0), new Vector3(0.06f, 2.0f, 0.06f), new Color(0.75f, 0.75f, 0.72f))
                .Box(c + new Vector3(0, 1.95f, 0), new Vector3(2.6f, 0.03f, 0.03f), new Color(0.75f, 0.75f, 0.72f))
                .Box(c + new Vector3(0, 1.95f, 0), new Vector3(0.03f, 0.03f, 2.6f), new Color(0.75f, 0.75f, 0.72f));
            for (int i = 0; i < 4; i++)
            {
                var off = i switch { 0 => new Vector3(0.9f, 0, 0), 1 => new Vector3(-0.8f, 0, 0), 2 => new Vector3(0, 0, 0.9f), _ => new Vector3(0, 0, -0.7f) };
                bool alongX = i >= 2;
                trim.Box(c + off + new Vector3(0, 1.62f, 0), alongX ? new Vector3(0.55f, 0.6f, 0.02f) : new Vector3(0.02f, 0.6f, 0.55f), Washing[(i + (int)(h % 4)) % Washing.Length]);
            }
        }

        void AddBucket(LowPoly lp, string name, string? surface, bool castShadow = true)
        {
            if (lp.TriangleCount == 0) return;
            var mi = lp.Instance(name);
            if (surface is not null) mi.MadeOf(surface);
            if (!castShadow) mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            garden.AddChild(mi);
        }
        AddBucket(lawn, "Lawn", "grass", castShadow: false);
        AddBucket(tufts, "Tufts", "grass", castShadow: false);
        AddBucket(wood, "Wood", "wood");
        AddBucket(picket, "Picket", "painted-wood");
        AddBucket(brick, "Brick", "brick");
        AddBucket(hedge, "Hedge", "grass");
        AddBucket(paving, "Paving", "paving", castShadow: false);
        AddBucket(soil, "Soil", "soil", castShadow: false);
        AddBucket(roof, "ShedRoof", "slate");
        AddBucket(trim, "Trim", null);
        return garden;
    }

    private static void Tree(LowPoly lp, Vector3 at, float s)
    {
        lp.Cylinder(at, 0.2f * s, 0.15f * s, 1.9f * s, 5, Trunk)
          .Gem(at + new Vector3(0, 3.0f * s, 0), 1.8f * s, 1.5f * s, 1.3f * s, 7, Leaf)
          .Gem(at + new Vector3(0.8f * s, 2.5f * s, 0.4f * s), 1.1f * s, 0.9f * s, 0.7f * s, 6, Leaf * 0.9f);
    }

    /// <summary>The incumbent's phone box outside the shop: every call from it is one you are not getting.</summary>
    private static MeshInstance3D PhoneBox(Vector3 at)
    {
        var red = new Color(0.72f, 0.14f, 0.12f); var glass = new Color(0.55f, 0.68f, 0.75f);
        var lp = new LowPoly()
            .Box(at + new Vector3(0, 1.25f, 0), new Vector3(1.0f, 2.5f, 1.0f), red)
            .Box(at + new Vector3(0, 2.6f, 0), new Vector3(1.1f, 0.2f, 1.1f), red * 0.9f)
            .Box(at + new Vector3(0, 2.35f, 0.51f), new Vector3(0.8f, 0.2f, 0.02f), new Color(0.95f, 0.93f, 0.85f));
        foreach (var (n, size) in new[] { (Vector3.Back, new Vector3(0.7f, 1.5f, 0.02f)), (Vector3.Forward, new Vector3(0.7f, 1.5f, 0.02f)), (Vector3.Left, new Vector3(0.02f, 1.5f, 0.7f)), (Vector3.Right, new Vector3(0.02f, 1.5f, 0.7f)) })
            lp.Box(at + new Vector3(0, 1.35f, 0) + n * 0.51f, size, glass);
        var mi = lp.Instance("PhoneBox");
        mi.AddChild(new Label3D { Text = "TELEPHONE", Position = at + new Vector3(0, 2.35f, 0.53f), FontSize = 32, PixelSize = 0.004f, Modulate = new Color(0.1f, 0.1f, 0.1f), OutlineSize = 0 });
        return mi;
    }

    /// <summary>A lamp's sodium orange, the 1980s street at night.</summary>
    private static readonly Color Sodium = new(1f, 0.70f, 0.36f);

    /// <summary>Street lamps on the side of each street away from the pole line, between the driveways. Each has a light
    /// (its lens glowing and a pool of orange on the road and pavement) that the game turns on at dusk, lamp by lamp.</summary>
    private static void StreetLamps(Node3D root, PlanetGen gen, List<LotView> lots, List<(Node3D Lit, float OnAt)> lights, List<(Node3D ModelHost, MeshInstance3D Glow, SpotLight3D Spot, string Key)> lamps)
    {
        var grey = new Color(0.42f, 0.43f, 0.45f);
        var model = Props.MeshOf("street.lamp");
        // under the head, over the road (the model's lens is at 5.06 m, 1.45 m out; the stand-in's lower and nearer)
        var lens = model is not null ? new Vector3(0, 5.05f, -1.45f) : new Vector3(0, 4.93f, -1.35f);
        var glowMesh = new BoxMesh { Size = new Vector3(0.25f, 0.02f, 0.49f) };
        var glow = new StandardMaterial3D { AlbedoColor = Sodium, EmissionEnabled = true, Emission = Sodium, EmissionEnergyMultiplier = 3f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var lamp = model ?? new LowPoly().Cylinder(Vector3.Zero, 0.09f, 0.06f, 5.2f, 6, grey)
            .Box(new Vector3(0, 5.15f, -0.7f), new Vector3(0.08f, 0.08f, 1.5f), grey)
            .Box(new Vector3(0, 5.05f, -1.35f), new Vector3(0.3f, 0.14f, 0.55f), grey * 0.8f)
            .Box(new Vector3(0, 4.96f, -1.35f), new Vector3(0.22f, 0.04f, 0.42f), new Color(1f, 0.9f, 0.62f)).Build();
        foreach (var st in TownBuilder.Streets.Where(s => !s.NorthSouth))
        {
            if (gen.SiteById(st.Site) is not { } site) continue;
            float lampSouth = st.At + 4.7f;
            // where something crosses the south verge: paths and driveways of the buildings on that side
            var blocked = new List<float>();
            foreach (var v in lots.Where(l => l.Lot.Site == st.Site && TownBuilder.StreetOf(l.Lot) == st && l.Lot.South > st.At))
            {
                int es = EastSign(v.Lot);
                blocked.Add((float)v.Lot.East);
                float dx = v.Lot.Kind switch { LotKind.Shop => -3f, LotKind.Depot => -1.9f, LotKind.Yard => TownBuilder.YardDriveX, _ => TownBuilder.DriveSide(v.Lot, es == 1, st) * TownBuilder.DriveOffset };
                blocked.Add((float)v.Lot.East + es * dx);
            }
            for (float x = Mathf.Ceil(st.From / 30f) * 30f - 15f; x <= st.To; x += 30)
            {
                if (x < st.From + 2) continue;
                float px = x;
                for (int tries = 0; tries < 4 && blocked.Any(b => Mathf.Abs(b - px) < 2.8f); tries++) px += 3f;
                if (blocked.Any(b => Mathf.Abs(b - px) < 2.8f)) continue;
                var post = new Node3D { Name = "Lamp", Transform = TownBuilder.Place(gen, site, px, lampSouth) };
                var modelHost = new Node3D { Name = "Model" };
                modelHost.AddChild(new MeshInstance3D { Name = "Mesh", Mesh = lamp });
                post.AddChild(modelHost);
                root.AddChild(post);
                var lit = new Node3D { Name = "Lit", Visible = false };
                var glowInst = new MeshInstance3D { Position = lens, Mesh = glowMesh, MaterialOverride = glow, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                lit.AddChild(glowInst);
                // the pool: straight down from the lens, wide enough to reach the pavement under the post
                var spot = new SpotLight3D
                {
                    Position = lens + new Vector3(0, -0.05f, 0), RotationDegrees = new Vector3(-90, 0, 0),
                    LightColor = Sodium, LightEnergy = 6f, SpotRange = 12f, SpotAngle = 64f, SpotAttenuation = 0.6f, ShadowEnabled = false,
                    DistanceFadeEnabled = true, DistanceFadeBegin = 110f, DistanceFadeLength = 40f,
                };
                lit.AddChild(spot);
                post.AddChild(lit);
                string key = $"{st.Site}:{(int)px}";
                lamps.Add((modelHost, glowInst, spot, key));
                // photocells: each lamp comes on a little before or after dark (20:40 to 21:10), and goes off at dawn
                lights.Add((lit, 20.67f + (Hash(key) % 31) / 60f));
            }
        }
    }

    // =============================================================================================
    //  Fields round the settlements (laid on the terrain once physics is ready)
    // =============================================================================================

    private enum Crop { Wheat, Ploughed, Greens, Rapeseed, Pasture }

    /// <summary>A rectangular field aligned with its settlement's streets: centre and size in metres east/south of the site.</summary>
    private sealed record Field(Site Site, float East, float South, float W, float L, Crop Crop, bool StripesAcross, uint Seed);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<PlanetGen, List<Field>> _fields = new();

    /// <summary>Unit direction of a point east/south of a site (the frame the town is built in).</summary>
    private static Vector3 Dir(PlanetGen gen, Site site, float east, float south) => TownBuilder.Place(gen, site, east, south).Origin.Normalized();

    private static (Vector3 C, Vector3 E, Vector3 N) Frame(Site site)
    {
        var c = PlanetBuilder.ToGodot(site.Dir).Normalized();
        var e = Vector3.Up.Cross(c).Normalized();
        return (c, e, c.Cross(e));
    }

    private static List<Field> FieldsOf(PlanetGen gen)
    {
        if (_fields.TryGetValue(gen, out var list)) return list;
        list = new List<Field>();
        foreach (var site in gen.Sites)
        {
            float inner = (float)site.RadiusM * 1.15f + 12f, outer = inner + 150f;
            const float CellW = 50f, CellL = 66f;
            int n = (int)(outer / CellW) + 1;
            for (int i = -n; i <= n; i++)
                for (int j = -n; j <= n; j++)
                {
                    uint h = Hash(site.Id, (uint)((i + 50) * 131 + (j + 50)) ^ (uint)gen.Seed);
                    float e0 = i * CellW, s0 = j * CellL;
                    float d = Mathf.Sqrt(e0 * e0 + s0 * s0);
                    if (d < inner || d > outer) continue;
                    if (h % 100 < 18) continue; // gaps: rough ground, a copse, nobody's land
                    float w = CellW - 7f - Frac(h, 8) * 8f, l = CellL - 7f - Frac(h, 16) * 10f;
                    if (!Farmable(gen, site, e0, s0, w + 16, l + 16))
                    {
                        // a smaller field in the better half of the plot, if that half will take one
                        float hs = (h >> 3) % 2 == 0 ? -1 : 1;
                        e0 += hs * CellW / 4; w = w / 2 - 2;
                        if (!Farmable(gen, site, e0, s0, w + 12, l + 12)) continue;
                    }
                    var crop = (Crop)((h >> 24) % 5);
                    list.Add(new Field(site, e0, s0, w, l, crop, (h >> 5) % 2 == 0, h));
                }
        }
        _fields.AddOrUpdate(gen, list);
        return list;
    }

    /// <summary>Gentle land, clear of the sea, the roads and every settlement.</summary>
    private static bool Farmable(PlanetGen gen, Site site, float east, float south, float w, float l)
    {
        float lo = float.MaxValue, hi = float.MinValue;
        for (int a = 0; a <= 4; a++)
            for (int b = 0; b <= 4; b++)
            {
                var dir = Dir(gen, site, east + (a / 4f - 0.5f) * w, south + (b / 4f - 0.5f) * l);
                var sd = PlanetBuilder.ToSim(dir);
                foreach (var s in gen.Sites)
                    if ((PlanetBuilder.ToGodot(s.Dir).Normalized() - dir).Length() * (float)gen.RadiusM < s.RadiusM * 1.12f) return false;
                if (gen.IsPaved(sd)) return false;
                float ht = (float)gen.Height(sd);
                if (gen.BiomeAtHeight(sd, ht) is not (Biome.Grassland or Biome.Forest or Biome.Desert or Biome.Tundra)) return false;
                lo = Mathf.Min(lo, ht); hi = Mathf.Max(hi, ht);
            }
        return lo > 3.5f && hi - lo < 10f;
    }

    /// <summary>True inside a field (so the scattered trees leave the crops alone).</summary>
    public static bool InField(PlanetGen gen, Vector3 dir)
    {
        float R = (float)gen.RadiusM;
        foreach (var site in gen.Sites)
        {
            var (c, e, n) = Frame(site);
            var d = (dir.Normalized() - c) * R;
            float east = d.Dot(e), south = -d.Dot(n);
            if (east * east + south * south > 400f * 400f) continue;
            foreach (var f in FieldsOf(gen))
                if (f.Site == site && Mathf.Abs(east - f.East) < f.W / 2 + 1 && Mathf.Abs(south - f.South) < f.L / 2 + 1) return true;
        }
        return false;
    }

    public static void Fields(Node3D root, PlanetGen gen, PhysicsDirectSpaceState3D space)
    {
        float R = (float)gen.RadiusM;
        Vector3? Ground(Vector3 dir, float lift)
        {
            var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(dir * (R + 400), dir * (R - 100), 1));
            return hit.Count > 0 ? (Vector3)hit["position"] + dir * lift : null;
        }

        var hedge = new LowPoly().Box(new Vector3(0, 0.6f, 0), new Vector3(1.0f, 1.2f, 3.3f), Hedge)
            .Gem(new Vector3(0, 1.15f, 0.6f), 0.6f, 0.35f, 0.2f, 5, Hedge * 1.08f).Build();
        var oak = new LowPoly(); Tree(oak, Vector3.Zero, 1.3f);
        var oakMesh = Props.MeshOf("nature.oak") ?? oak.Build();
        var bale = new LowPoly().Cylinder(Vector3.Zero, 0.65f, 0.65f, 1.2f, 8, new Color(0.85f, 0.74f, 0.42f)).Build();
        var sheep = new LowPoly().Box(new Vector3(0, 0.55f, 0), new Vector3(0.6f, 0.5f, 1.0f), new Color(0.93f, 0.92f, 0.86f))
            .Box(new Vector3(0, 0.7f, 0.6f), new Vector3(0.28f, 0.3f, 0.32f), new Color(0.15f, 0.14f, 0.13f))
            .Box(new Vector3(-0.18f, 0.15f, 0.3f), new Vector3(0.08f, 0.3f, 0.08f), new Color(0.15f, 0.14f, 0.13f))
            .Box(new Vector3(0.18f, 0.15f, -0.3f), new Vector3(0.08f, 0.3f, 0.08f), new Color(0.15f, 0.14f, 0.13f)).Build();
        // the earth at a hedge's foot, where the plough turns and the sheep walk (LOOK1): strongest under it, fading out either side
        var foot = new GroundDecal();
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 P(float x, float z) => new(side * x, 0.07f, z);
            foot.Strip(P(0, -1.8f), P(0, 1.8f), P(0.8f, 1.8f), P(0.8f, -1.8f), 1f, 1f, Vector3.Up)
                .Strip(P(0.8f, -1.8f), P(0.8f, 1.8f), P(2.3f, 1.8f), P(2.3f, -1.8f), 1f, 0f, Vector3.Up);
        }
        var footMesh = foot.Build();

        // bucket field props per site so distant settlements can be frustum- and distance-culled
        foreach (var site in gen.Sites)
        {
            var props = new Dictionary<Mesh, List<Transform3D>> { [hedge] = new(), [footMesh] = new(), [oakMesh] = new(), [bale] = new(), [sheep] = new() };
            var (_, se, sn) = Frame(site);

            Transform3D? PlaceAt(Vector3 dir, Vector3 groundPos, Vector3 along, float scale = 1f, bool onSide = false, float sink = 0.05f)
            {
                var fwd = (se * along.X - sn * along.Z).Normalized();
                fwd = (fwd - dir * fwd.Dot(dir)).Normalized();
                var basis = new Basis(dir.Cross(fwd), dir, fwd);   // up is away from the planet, +Z runs along `along`
                if (onSide) basis = basis * new Basis(Vector3.Right, Mathf.Pi / 2);
                return new Transform3D(basis.Scaled(Vector3.One * scale), groundPos - dir * sink);
            }

            void Stand(Mesh mesh, float east, float south, Vector3 along, float scale = 1f, bool onSide = false, float sink = 0.05f)
            {
                var dir = Dir(gen, site, east, south);
                if (Ground(dir, 0) is not { } p) return;
                if (PlaceAt(dir, p, along, scale, onSide, sink) is { } xf) props[mesh].Add(xf);
            }

            var lp = new LowPoly();
            var ploughedLp = new LowPoly();
            foreach (var f in FieldsOf(gen).Where(f => f.Site == site))
            {
                bool furrowed = f.Crop == Crop.Ploughed || (site.Id == "farm-hollow" && f.Crop == Crop.Greens);
                var (ca, cb) = f.Crop switch
                {
                    Crop.Wheat => (new Color(0.84f, 0.72f, 0.38f), new Color(0.77f, 0.64f, 0.32f)),
                    Crop.Ploughed => (new Color(0.46f, 0.34f, 0.23f), new Color(0.38f, 0.27f, 0.18f)),
                    Crop.Greens => site.Id == "farm-hollow"
                        ? (new Color(0.44f, 0.33f, 0.21f), new Color(0.36f, 0.26f, 0.17f))
                        : (new Color(0.40f, 0.58f, 0.25f), new Color(0.32f, 0.49f, 0.21f)),
                    Crop.Rapeseed => (new Color(0.92f, 0.84f, 0.30f), new Color(0.85f, 0.76f, 0.26f)),
                    _ => (new Color(0.52f, 0.68f, 0.33f), new Color(0.50f, 0.66f, 0.32f)),
                };
                var targetLp = furrowed ? ploughedLp : lp;
                // a grid of quads draped on the terrain: 3 m furrows one way, 4 m the other
                float stepA = 3f, stepB = 4f;
                int na = Mathf.CeilToInt((f.StripesAcross ? f.L : f.W) / stepA), nb = Mathf.CeilToInt((f.StripesAcross ? f.W : f.L) / stepB);
                var grid = new Vector3?[na + 1, nb + 1];
                for (int a = 0; a <= na; a++)
                    for (int b = 0; b <= nb; b++)
                    {
                        float ua = a / (float)na - 0.5f, ub = b / (float)nb - 0.5f;
                        float east = f.East + (f.StripesAcross ? ub * f.W : ua * f.W), south = f.South + (f.StripesAcross ? ua * f.L : ub * f.L);
                        grid[a, b] = Ground(Dir(gen, site, east, south), 0.3f);
                    }
                for (int a = 0; a < na; a++)
                    for (int b = 0; b < nb; b++)
                        if (grid[a, b] is { } p00 && grid[a + 1, b] is { } p10 && grid[a + 1, b + 1] is { } p11 && grid[a, b + 1] is { } p01)
                        {
                            var col = a % 2 == 0 ? ca : cb;
                            col *= 0.97f + Frac(f.Seed ^ (uint)(a * 7 + b * 13), 4) * 0.06f; col.A = 1;
                            targetLp.Quad(p00, p10, p11, p01, col, p00.Normalized());
                        }

                // hedgerows round the edge, with a gate gap; an oak in the hedge now and then (one raycast shared by hedge, foot, oak)
                float hw = f.W / 2 + 1.5f, hl = f.L / 2 + 1.5f;
                int gateEdge = (int)(f.Seed % 4);
                var edges = new[]
                {
                    (new Vector2(-hw, -hl), new Vector2(hw, -hl)), (new Vector2(hw, -hl), new Vector2(hw, hl)),
                    (new Vector2(hw, hl), new Vector2(-hw, hl)), (new Vector2(-hw, hl), new Vector2(-hw, -hl)),
                };
                for (int ei = 0; ei < 4; ei++)
                {
                    var (a, b) = edges[ei];
                    float len = (b - a).Length();
                    int units = Mathf.Max(1, Mathf.RoundToInt(len / 3f));
                    var along = new Vector3(b.X - a.X, 0, b.Y - a.Y).Normalized();
                    for (int u = 0; u < units; u++)
                    {
                        if (ei == gateEdge && Mathf.Abs(u - units / 2) <= 1) continue;
                        var pt = a + (b - a) * ((u + 0.5f) / units);
                        uint uh = f.Seed ^ (uint)(ei * 977 + u * 131);
                        if ((uh >> 3) % 23 == 0) continue; // a gap where the hedge has thinned
                        var dir = Dir(gen, site, f.East + pt.X, f.South + pt.Y);
                        if (Ground(dir, 0) is not { } gp) continue;
                        if (PlaceAt(dir, gp, along, 0.85f + Frac(uh, 10) * 0.35f) is { } hx) props[hedge].Add(hx);
                        if (PlaceAt(dir, gp, along) is { } fx) props[footMesh].Add(fx);
                        if ((uh >> 7) % 11 == 0 && PlaceAt(dir, gp, along, 0.8f + Frac(uh, 14) * 0.5f) is { } ox) props[oakMesh].Add(ox);
                    }
                }

                // pasture has hay bales or sheep
                if (f.Crop == Crop.Pasture)
                {
                    bool flock = f.Seed % 2 == 0;
                    int count = flock ? 7 : 5;
                    for (int q = 0; q < count; q++)
                    {
                        uint qh = f.Seed ^ (uint)(q * 7919);
                        float ex = f.East + (Frac(qh, 0) - 0.5f) * f.W * 0.8f, sx = f.South + (Frac(qh, 8) - 0.5f) * f.L * 0.8f;
                        var along = new Vector3(Frac(qh, 16) - 0.5f, 0, Frac(qh, 24) - 0.5f);
                        if (along.LengthSquared() < 0.01f) along = Vector3.Forward;
                        if (flock) Stand(sheep, ex, sx, along);
                        else Stand(bale, ex, sx, along, 1f, onSide: true, sink: -0.6f);
                    }
                }
            }

            // FULL1: Hollow Farm close-in furrowed tilled paddock south of the farmyard fence (clear of roads & buildings)
            if (site.Id == "farm-hollow")
                HollowFarmPaddock(gen, site, Ground, ploughedLp);

            var (sc, _, sNorth) = Frame(site);
            if (lp.TriangleCount > 0)
            {
                var mi = lp.Instance("Fields-" + site.Id);
                mi.MaterialOverride = Surfaces.ForRoad("grass", sNorth, sc);
                mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                root.AddChild(mi);
            }
            if (ploughedLp.TriangleCount > 0)
            {
                var mi = ploughedLp.Instance("Fields-" + site.Id + "-Furrows");
                mi.MaterialOverride = Surfaces.ForRoad("furrows", sNorth, sc);
                mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                root.AddChild(mi);
            }
            foreach (var (mesh, xforms) in props)
            {
                if (xforms.Count == 0) continue;
                var centre = Vector3.Zero;
                foreach (var x in xforms) centre += x.Origin;
                centre /= xforms.Count;
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = xforms.Count };
                for (int i = 0; i < xforms.Count; i++) mm.SetInstanceTransform(i, new Transform3D(xforms[i].Basis, xforms[i].Origin - centre));
                var mmi = new MultiMeshInstance3D
                {
                    Multimesh = mm, Position = centre,
                    CastShadow = mesh == footMesh ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
                    VisibilityRangeEndMargin = 100f, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Disabled,
                };
                GameSettings.ApplyFarProps(mmi);
                root.AddChild(mmi);
            }
        }
        HaldenCoast(root, gen);
    }

    /// <summary>Drape a close-in ploughed tilled-earth paddock south of Hollow Farm's yard fence with real 3D furrow ridges + LOOK2 furrows texture.</summary>
    private static void HollowFarmPaddock(PlanetGen gen, Site farm, Func<Vector3, float, Vector3?> ground, LowPoly ploughedLp)
    {
        // Clear open pasture south of the farmyard fence (z=12) and south of the east road (z=10)
        const float E0 = -9f, E1 = 15f, S0 = 15.5f, S1 = 33.5f;
        const int Na = 24, Nb = 8; // 1.0 m across ridges -> alternating crest (+0.26 m) and trough (+0.16 m)
        var grid = new Vector3?[Na + 1, Nb + 1];
        for (int a = 0; a <= Na; a++)
            for (int b = 0; b <= Nb; b++)
            {
                float east = Mathf.Lerp(E0, E1, a / (float)Na);
                float south = Mathf.Lerp(S0, S1, b / (float)Nb);
                var dir = Dir(gen, farm, east, south);
                var sd = PlanetBuilder.ToSim(dir);
                if (gen.Height(sd) < 0.4) continue;
                float ridge = (a % 2 == 0) ? 0.28f : 0.16f;
                // Feather outer border slightly down into grass so the tilled patch sits naturally in the turf
                if (a == 0 || a == Na || b == 0 || b == Nb) ridge = 0.08f;
                grid[a, b] = ground(dir, ridge);
            }
        var ridgeCol = new Color(0.46f, 0.32f, 0.20f);
        var troughCol = new Color(0.32f, 0.21f, 0.13f);
        for (int a = 0; a < Na; a++)
            for (int b = 0; b < Nb; b++)
                if (grid[a, b] is { } p00 && grid[a + 1, b] is { } p10 && grid[a + 1, b + 1] is { } p11 && grid[a, b + 1] is { } p01)
                {
                    var col = a % 2 == 0 ? ridgeCol : troughCol;
                    col *= 0.95f + Frac(Hash("hollow-furrow", (uint)(a * 37 + b * 17)), 4) * 0.10f; col.A = 1;
                    ploughedLp.Quad(p00, p10, p11, p01, col, p00.Normalized());
                }
    }

    // =============================================================================================
    //  Halden Flats coastal stone sea wall & timber tide-gauge post (FULL1, visual only)
    // =============================================================================================

    /// <summary>World position of Halden Flats's coastal tide-gauge post (and seaward direction), used by --shots=full1.</summary>
    public static Vector3 HaldenTideGaugePos { get; private set; }
    public static Vector3 HaldenSeawardDir { get; private set; }

    private static void HaldenCoast(Node3D root, PlanetGen gen)
    {
        HaldenTideGaugePos = Vector3.Zero;
        HaldenSeawardDir = Vector3.Zero;
        if (gen.SiteById("halden") is not { } halden) return;
        float R = (float)gen.RadiusM;

        // Sweep 120 radials around Halden Flats to trace where dry flats meet the coastal waterline (no lot/road moves)
        const int Rays = 120;
        var hits = new (float East, float South, float Dist, float LandH)?[Rays];
        for (int i = 0; i < Rays; i++)
        {
            float ang = i * Mathf.Tau / Rays;
            float ce = Mathf.Cos(ang), cs = Mathf.Sin(ang);
            bool sawLand = false;
            float prevH = 0f;
            for (float r = 26f; r <= 280f; r += 2.5f)
            {
                float e = ce * r, s = cs * r;
                var dir = Dir(gen, halden, e, s);
                var sd = PlanetBuilder.ToSim(dir);
                float ht = (float)gen.Height(sd);
                if (ht >= 0.55f) { sawLand = true; prevH = ht; continue; }
                if (sawLand && ht <= 0.35f)
                {
                    if (!gen.IsPaved(sd)) hits[i] = (e, s, r, prevH);
                    break;
                }
            }
        }

        // Group adjacent radial hits into contiguous shoreline arcs and pick the best coastal stretch near Halden
        var arcs = new List<List<(float East, float South, float Dist, float LandH)>>();
        int firstGap = -1;
        for (int i = 0; i < Rays; i++) if (hits[i] is null) { firstGap = i; break; }
        int start = firstGap >= 0 ? firstGap : 0;
        List<(float East, float South, float Dist, float LandH)>? cur = null;
        for (int k = 0; k < Rays; k++)
        {
            var h = hits[(start + k) % Rays];
            if (h is { } pt)
            {
                if (cur is null || new Vector2(pt.East - cur[^1].East, pt.South - cur[^1].South).Length() > 14f)
                {
                    cur = new List<(float, float, float, float)>();
                    arcs.Add(cur);
                }
                cur.Add(pt);
            }
            else cur = null;
        }
        var bestArc = arcs.Where(a => a.Count >= 4)
            .OrderBy(a => a.Average(p => p.Dist) - a.Count * 1.6f)
            .FirstOrDefault();
        if (bestArc is null) return;

        // Focus on up to 18 bays centred on the shoreline point closest to Halden Flats
        int closestIdx = 0;
        for (int i = 1; i < bestArc.Count; i++)
            if (bestArc[i].Dist < bestArc[closestIdx].Dist) closestIdx = i;
        int take = Math.Min(bestArc.Count, 19);
        int lo = Math.Clamp(closestIdx - take / 2, 0, bestArc.Count - take);
        var pts = bestArc.GetRange(lo, take);

        var coast = new Node3D { Name = "HaldenCoast" };
        root.AddChild(coast);
        var stoneCol = new Color(0.56f, 0.55f, 0.51f);
        var dampCol = new Color(0.32f, 0.35f, 0.30f);
        var copingCol = new Color(0.70f, 0.68f, 0.63f);
        var ironCol = new Color(0.24f, 0.25f, 0.27f);
        var haldenCentre = Dir(gen, halden, 0, 0) * R;

        int midBay = (pts.Count - 1) / 2;
        for (int i = 0; i < pts.Count - 1; i++)
        {
            var a = pts[i];
            var b = pts[i + 1];
            var dA = Dir(gen, halden, a.East, a.South);
            var dB = Dir(gen, halden, b.East, b.South);
            var pA = dA * R;
            var pB = dB * R;
            float segLen = pA.DistanceTo(pB);
            if (segLen < 0.8f || segLen > 24f) continue;

            var up = (dA + dB).Normalized();
            var along = (pB - pA);
            along = (along - up * along.Dot(up)).Normalized();
            var right = up.Cross(along).Normalized(); // perpendicular to wall
            // Orient +X of bay outward toward the sea (away from Halden's centre)
            var midSea = up * R;
            if (right.Dot(midSea - haldenCentre) < 0) right = -right;
            var fwd = right.Cross(up).Normalized();

            float crest = Mathf.Clamp(Mathf.Max(1.38f, (a.LandH + b.LandH) * 0.5f + 0.35f), 1.38f, 2.35f);
            float wallH = crest + 1.25f;
            var bayNode = new Node3D { Name = $"SeaWallBay_{i}", Transform = new Transform3D(new Basis(right, up, fwd), midSea) };
            coast.AddChild(bayNode);

            var stone = new LowPoly();
            var coping = new LowPoly();
            var wood = new LowPoly();
            var metal = new LowPoly();

            // Coursed stone coastal embankment wall + dark tidal seaweed waterline base
            stone.Box(new Vector3(0, -1.25f + wallH / 2, 0), new Vector3(1.22f, wallH, segLen + 0.42f), stoneCol);
            stone.Box(new Vector3(0.08f, 0.14f, 0), new Vector3(1.20f, 0.56f, segLen + 0.44f), dampCol);
            coping.Box(new Vector3(0, crest + 0.085f, 0), new Vector3(1.42f, 0.17f, segLen + 0.46f), copingCol);

            // Every 3rd bay: seaward battered buttress + weathered timber mooring bollard with iron collar
            if (i % 3 == 0)
            {
                stone.Box(new Vector3(0.68f, -1.1f + (wallH - 0.1f) / 2, 0), new Vector3(0.54f, wallH - 0.2f, 0.72f), stoneCol * 0.94f);
                wood.Cylinder(new Vector3(-0.22f, crest + 0.17f, 0), 0.15f, 0.13f, 0.56f, 8, Post);
                metal.Cylinder(new Vector3(-0.22f, crest + 0.58f, 0), 0.14f, 0.14f, 0.08f, 8, ironCol);
            }

            bayNode.AddChild(stone.Instance("Stone").MadeOf("stone"));
            bayNode.AddChild(coping.Instance("Coping").MadeOf("paving"));
            if (wood.TriangleCount > 0) bayNode.AddChild(wood.Instance("Bollard").MadeOf("wood"));
            if (metal.TriangleCount > 0) bayNode.AddChild(metal.Instance("Iron").MadeOf("metal"));

            // Standing timber tide-gauge post planted seaward of the middle bay
            if (i == midBay)
            {
                var gWood = new LowPoly();
                var gMetal = new LowPoly();
                var gBoard = new LowPoly();
                const float gx = 2.05f;
                // Heavy creosote timber pile + horizontal timber tie-beam back to the stone wall
                gWood.Box(new Vector3(gx, 0.55f, 0), new Vector3(0.24f, 3.60f, 0.24f), Post);
                gWood.Box(new Vector3(gx * 0.5f, crest - 0.18f, 0), new Vector3(gx - 0.15f, 0.16f, 0.14f), Wood);
                // Iron strap collars + brass finial cap
                foreach (float sy in new[] { 0.45f, 1.25f, 2.05f })
                    gMetal.Box(new Vector3(gx, sy, 0), new Vector3(0.27f, 0.06f, 0.27f), ironCol);
                gMetal.Box(new Vector3(gx, 2.38f, 0), new Vector3(0.26f, 0.08f, 0.26f), new Color(0.80f, 0.64f, 0.26f));

                // Painted white tide-gauge graduated scale board on both landward (-X) and seaward (+X) faces
                var boardWhite = new Color(0.95f, 0.94f, 0.89f);
                var tickNavy = new Color(0.12f, 0.17f, 0.28f);
                var surgeRed = new Color(0.82f, 0.18f, 0.14f);
                foreach (float side in new[] { -1f, 1f })
                {
                    gBoard.Box(new Vector3(gx + side * 0.135f, 1.22f, 0), new Vector3(0.03f, 1.92f, 0.22f), boardWhite);
                    for (int t = 0; t <= 8; t++)
                    {
                        float ty = 0.35f + t * 0.20f;
                        bool major = t % 2 == 0;
                        gBoard.Box(new Vector3(gx + side * 0.153f, ty, major ? 0 : 0.03f),
                            new Vector3(0.012f, major ? 0.042f : 0.024f, major ? 0.18f : 0.11f), tickNavy);
                    }
                    // Red storm-surge high-water line matching sea wall crest
                    gBoard.Box(new Vector3(gx + side * 0.155f, crest, 0), new Vector3(0.014f, 0.055f, 0.20f), surgeRed);
                }
                bayNode.AddChild(gWood.Instance("TideGaugePile").MadeOf("wood"));
                bayNode.AddChild(gMetal.Instance("TideGaugeIron").MadeOf("metal"));
                bayNode.AddChild(gBoard.Instance("TideGaugeBoard"));
                HaldenTideGaugePos = bayNode.ToGlobal(new Vector3(gx, 1.25f, 0));
                HaldenSeawardDir = right;
            }
        }
    }
}
