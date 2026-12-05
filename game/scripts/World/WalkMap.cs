using Godot;

namespace Telo.Game.World;

/// <summary>
/// Where a body can walk (AP1): a grid of half-metre squares laid on the ground around a walk, filled in only as the search
/// reaches each square and remembered afterwards. Each square is tested the way the player's own body meets it: a ray down
/// from just above the neighbouring square's ground finds this square's ground (indoors that's the floor, never the roof);
/// the rise must be one a body can take (the slope's, plus a little step) and the slope within the body's 58°; then a capsule
/// the body's size must touch nothing solid there. A* finds the shortest way over standable squares (a little dearer beside a
/// wall), and the path is straightened to its corners. Navigation only: it never decides what happens at the end.
/// Squares sit on a flat frame laid at the start of a walk, but every ray runs along that square's own "down", so the curve of
/// the planet doesn't matter. Doors that open and buildings that go up change the world: <see cref="Forget"/> drops the memory.
/// </summary>
public sealed class WalkMap
{
    public const float Cell = 0.5f;
    /// <summary>The capsule tested: the player's radius (0.3) and a little more.</summary>
    private const float Body = 0.32f;
    /// <summary>Clear by this much, a straight line may cross the square (when straightening the path).</summary>
    private const float Roomy = 0.55f;
    private const float BodyHeight = 1.75f, Lift = 0.22f, StepUp = 0.12f;
    private static readonly float MaxSlope = Mathf.DegToRad(58);
    private const float ProbeAbove = 1.0f, ProbeBelow = 2.5f;
    private const int MaxExpand = 16000;
    /// <summary>How far round the start and the goal the search may go.</summary>
    private const float Margin = 40f;
    /// <summary>A little greedy: open ground costs a few hundred squares, not thousands; the path is at most a few percent longer.</summary>
    private const float Greed = 1.3f;

    private readonly PhysicsDirectSpaceState3D _space;
    private readonly Godot.Collections.Array<Rid> _ignore;
    private readonly float _sea;
    private readonly List<Frame> _frames = new();
    private readonly Dictionary<(Frame, int, int), ulong> _blocked = new();
    private readonly PhysicsShapeQueryParameters3D _body, _roomy;

    /// <summary>The squares the last search tried (standable or not) and the path it chose, for the <c>--shots=walkmap</c> pictures.</summary>
    public readonly List<(Vector3 At, bool Ok)> Tried = new();
    public readonly List<Vector3> LastPath = new();
    /// <summary>For each corner of the last path: true when it is beside a wall or in a doorway (walk right up to it before turning).</summary>
    public readonly List<bool> LastTight = new();
    /// <summary>Physics queries made since the map was made (a cost check).</summary>
    public long Queries { get; private set; }

    public WalkMap(PhysicsDirectSpaceState3D space, Godot.Collections.Array<Rid> ignore, float seaRadius)
    {
        _space = space; _ignore = ignore; _sea = seaRadius;
        _body = Capsule(Body); _roomy = Capsule(Roomy);
    }

    private PhysicsShapeQueryParameters3D Capsule(float r) => new()
    {
        Shape = new CapsuleShape3D { Radius = r, Height = Mathf.Max(BodyHeight, 2 * r + 0.01f) },
        CollisionMask = 1, Exclude = _ignore, CollideWithAreas = false, CollideWithBodies = true,
    };

    /// <summary>Drop everything remembered (a door opened or shut, a project's stage went up, the scene changed).</summary>
    public void Forget() { _frames.Clear(); _blocked.Clear(); }

    /// <summary>Lay the frame a walk from <paramref name="from"/> to <paramref name="to"/> will use, so <see cref="Block"/> marks it
    /// before the first <see cref="Route"/> (a block with no frame yet marks nothing).</summary>
    public void Prepare(Vector3 from, Vector3 to) => FrameFor(from, to);

    /// <summary>Something is in the way here (a person, a parked van): don't plan through it for a few seconds.</summary>
    public void Block(Vector3 at, float seconds = 10f)
    {
        foreach (var f in _frames)
        {
            var (i, j) = f.CellOf(at);
            if (Mathf.Abs(i) < 100000) _blocked[(f, i, j)] = Time.GetTicksMsec() + (ulong)(seconds * 1000);
        }
    }

    /// <summary>
    /// The way on foot from <paramref name="from"/> to within <paramref name="within"/> of <paramref name="to"/>: the corners to
    /// walk through, the last one being where it arrives (the caller then steps the last bit to the target itself).
    /// Null when no way was found inside the search's limits.
    /// </summary>
    public List<Vector3>? Route(Vector3 from, Vector3 to, float within)
    {
        Tried.Clear(); LastPath.Clear(); LastTight.Clear();
        var frame = FrameFor(from, to);
        var start = frame.StartAt(this, from);
        var (gi, gj) = frame.CellOf(to);
        var (si, sj) = (start.I, start.J);
        int box = (int)(Margin / Cell);
        int iLo = Math.Min(si, gi) - box, iHi = Math.Max(si, gi) + box, jLo = Math.Min(sj, gj) - box, jHi = Math.Max(sj, gj) + box;
        float goalR = Mathf.Max(within - 0.1f, 0.3f);
        var toUp = to.Normalized();
        bool AtGoal(Node n)
        {
            var d = n.Pos - to;
            float vert = d.Dot(toUp);
            // standing under it counts: the eaves, the van's roof rack and a pole's top are reached from the ground below
            return (d - toUp * vert).Length() <= goalR && vert > -4.5f && vert < 1.6f;
        }
        float H(Node n) { var d = n.Pos - to; float v = d.Dot(toUp); return Mathf.Max(0, (d - toUp * v).Length() - goalR) * Greed; }

        var g = new Dictionary<Node, float> { [start] = 0 };
        var prev = new Dictionary<Node, Node>();
        var open = new PriorityQueue<Node, float>();
        var closed = new HashSet<Node>();
        open.Enqueue(start, H(start));
        Node? goal = null, best = start;
        float bestH = H(start);
        int expanded = 0;
        while (open.TryDequeue(out var u, out _))
        {
            if (!closed.Add(u)) continue;
            if (AtGoal(u)) { goal = u; break; }
            if (++expanded > MaxExpand) break;
            float hu = H(u);
            if (hu < bestH) { bestH = hu; best = u; }
            for (int k = 0; k < 8; k++)
            {
                var (di, dj) = Dirs[k];
                int ni = u.I + di, nj = u.J + dj;
                if (ni < iLo || ni > iHi || nj < jLo || nj > jHi) continue;
                var v = Step(frame, u, k);
                if (v is null || closed.Contains(v)) continue;
                // no cutting a corner: a diagonal needs both squares beside it walkable too
                if (di != 0 && dj != 0 && (Step(frame, u, Index(di, 0)) is null || Step(frame, u, Index(0, dj)) is null)) continue;
                float cost = g[u] + u.Pos.DistanceTo(v.Pos) * (v.Roomy ? 1f : 1.5f);
                if (g.TryGetValue(v, out float old) && old <= cost) continue;
                g[v] = cost; prev[v] = u;
                open.Enqueue(v, cost + H(v));
            }
        }
        foreach (var n in frame.All()) Tried.Add((n.Pos, n.Ok));
        if (goal is null) return null;
        var path = new List<Node>();
        for (var n = goal; ; n = prev[n]) { path.Add(n); if (!prev.ContainsKey(n)) break; }
        path.Reverse();
        var corners = Straighten(frame, path);
        LastPath.AddRange(corners);
        return corners;
    }

    /// <summary>Keep a point only where the straight line on to the next kept point would leave roomy, standable squares.</summary>
    private List<Vector3> Straighten(Frame f, List<Node> path)
    {
        var keep = new List<Vector3>();
        int at = 0;
        while (at < path.Count - 1)
        {
            int next = at + 1;
            for (int k = path.Count - 1; k > at + 1; k--)
                if (LineClear(f, path[at], path[k])) { next = k; break; }
            keep.Add(path[next].Pos);
            LastTight.Add(!path[next].Roomy);
            at = next;
        }
        if (keep.Count == 0) { keep.Add(path[^1].Pos); LastTight.Add(false); }
        return keep;
    }

    private bool LineClear(Frame f, Node a, Node b)
    {
        float len = a.Pos.DistanceTo(b.Pos);
        int steps = Mathf.CeilToInt(len / 0.25f);
        float ha = a.Pos.Length(), hb = b.Pos.Length();
        for (int s = 1; s < steps; s++)
        {
            float t = (float)s / steps;
            var p = a.Pos.Lerp(b.Pos, t);
            var (i, j) = f.CellOf(p);
            float h = Mathf.Lerp(ha, hb, t);
            if (f.Level(i, j, h) is not { Ok: true, Roomy: true }) return false;
        }
        return true;
    }

    // ---- the squares ---------------------------------------------------------------------------------------------------

    private static readonly (int, int)[] Dirs = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };
    private static int Index(int di, int dj) => Array.IndexOf(Dirs, (di, dj));

    /// <summary>The square one step from <paramref name="u"/> in direction <paramref name="k"/>, if a body can stand there having come from u.</summary>
    private Node? Step(Frame f, Node u, int k)
    {
        if (!u.Edges.TryGetValue(k, out var v))
        {
            var (di, dj) = Dirs[k];
            v = Probe(f, u, u.I + di, u.J + dj);
            // a spot pushed off its square's centre (or where the body stands now) could be on the far side of a thin wall:
            // the step to it must also be a straight way through
            if (v is { Ok: true } && (v.Shifted || u.Shifted) && !Through(u.Pos, v.Pos)) v = null;
            u.Edges[k] = v;
        }
        if (v is null || !v.Ok) return null;
        if (_blocked.Count > 0 && _blocked.TryGetValue((f, v.I, v.J), out ulong until))
        {
            if (Time.GetTicksMsec() < until) return null;
            _blocked.Remove((f, v.I, v.J));
        }
        return v;
    }

    /// <summary>Find square (i, j)'s ground as seen from u's, and test it.</summary>
    private Node? Probe(Frame f, Node u, int i, int j)
    {
        var centre = f.Centre(i, j);
        if (Ground(centre, u, out var at, out float slope) is not { } ok) return null;
        if (!ok) return null;
        float h = at.Length();
        if (f.Level(i, j, h) is { } known) return known;
        var node = new Node(i, j, at, slope);
        f.Add(node);
        if (Free(_body, at))
        {
            node.Ok = true;
            node.Roomy = Free(_roomy, at);
            return node;
        }
        // a doorway or a gap the grid doesn't sit square on: step away from what the body touches, and try there
        if (Push(at) is { } away)
            foreach (float by in new[] { 0.2f, 0.32f })
            {
                var c = at + away * by;
                if (Ground(c, u, out var at2, out float slope2) is true && Mathf.Abs(at2.Length() - h) < 0.3f && Free(_body, at2))
                {
                    node.Pos = at2; node.Slope = slope2; node.Ok = true; node.Shifted = true;
                    return node;
                }
            }
        return node;   // remembered as blocked
    }

    /// <summary>
    /// The ground under <paramref name="p"/>, looking down from just above u's ground. Null: nothing there (no ground in reach);
    /// false: ground a body can't take from u (too steep, too high a step, under water).
    /// </summary>
    private bool? Ground(Vector3 p, Node u, out Vector3 at, out float slope)
    {
        at = default; slope = 0;
        var up = p.Normalized();
        float hu = u.Pos.Length();
        var q = PhysicsRayQueryParameters3D.Create(up * (hu + ProbeAbove), up * (hu - ProbeBelow), 1, _ignore);
        Queries++;
        var hit = _space.IntersectRay(q);
        if (hit.Count == 0) return null;
        at = (Vector3)hit["position"];
        var n = (Vector3)hit["normal"];
        slope = Mathf.Acos(Mathf.Clamp(n.Dot(up), -1, 1));
        float h = at.Length();
        if (h < _sea + 0.05f) return false;                      // the sea (a jetty's deck is above it)
        if (slope > MaxSlope) return false;
        float run = (at - u.Pos).Length();
        float allowed = run * Mathf.Tan(Mathf.Max(slope, u.Slope)) + StepUp;
        return Mathf.Abs(h - hu) <= allowed;
    }

    /// <summary>Nothing solid on the straight line between two standing spots, at knee and at waist height.</summary>
    private bool Through(Vector3 a, Vector3 b)
    {
        foreach (float h in new[] { 0.35f, 1.0f })
        {
            Queries++;
            if (_space.IntersectRay(PhysicsRayQueryParameters3D.Create(a + a.Normalized() * h, b + b.Normalized() * h, 1, _ignore)).Count > 0) return false;
        }
        return true;
    }

    /// <summary>Which way along the ground the body is pushed by what it touches standing on <paramref name="ground"/> (null: nothing, or only from above or below).</summary>
    private Vector3? Push(Vector3 ground)
    {
        var up = ground.Normalized();
        Place(_body, ground);
        Queries++;
        var rest = _space.GetRestInfo(_body);
        if (rest.Count == 0) return null;
        var n = rest["normal"].AsVector3();
        n -= up * n.Dot(up);
        return n.LengthSquared() > 0.04f ? n.Normalized() : null;
    }

    private static void Place(PhysicsShapeQueryParameters3D shape, Vector3 ground)
    {
        var up = ground.Normalized();
        var side = Mathf.Abs(up.Dot(Vector3.Right)) < 0.9f ? Vector3.Right : Vector3.Forward;
        var x = side.Cross(up).Normalized();
        float half = ((CapsuleShape3D)shape.Shape).Height / 2;
        shape.Transform = new Transform3D(new Basis(x, up, x.Cross(up).Normalized()), ground + up * (Lift + half));
    }

    /// <summary>Would a body standing on <paramref name="ground"/> touch anything solid?</summary>
    private bool Free(PhysicsShapeQueryParameters3D shape, Vector3 ground)
    {
        Place(shape, ground);
        Queries++;
        return _space.IntersectShape(shape, 1).Count == 0;
    }

    /// <summary>For checking by eye (--shots=walkmap): the ground under a point, its slope, and what a body standing there would touch.</summary>
    public string Explain(Vector3 p, float fromH)
    {
        var up = p.Normalized();
        var hit = _space.IntersectRay(PhysicsRayQueryParameters3D.Create(up * (fromH + ProbeAbove), up * (fromH - ProbeBelow), 1, _ignore));
        if (hit.Count == 0) return "no ground";
        var at = hit["position"].AsVector3();
        float slope = Mathf.RadToDeg(Mathf.Acos(Mathf.Clamp(hit["normal"].AsVector3().Dot(up), -1, 1)));
        Place(_body, at);
        var touch = _space.IntersectShape(_body, 4).Select(d => d["collider"].AsGodotObject() is Godot.Node n ? $"{n.GetParent()?.Name}/{n.Name}" : "?");
        return $"ground {at.Length() - fromH:+0.00;-0.00} m, slope {slope:0}°, hit {Named((Godot.Node)hit["collider"].AsGodotObject())}, touches [{string.Join(", ", touch)}]";
    }

    /// <summary>A collider's name, with its parent's when it has none of its own (unnamed bodies are "@StaticBody3D@1190").</summary>
    private static string Named(Godot.Node n) => n.Name.ToString().StartsWith('@') && n.GetParent() is { } up
        ? $"{up.Name}/{n.Name}{(n is Node3D b ? $" at {b.Position:0.0}" : "")}{(n.GetChildOrNull<CollisionShape3D>(0)?.Shape is BoxShape3D box ? $" size {box.Size:0.0}" : "")}"
        : n.Name;

    // ---- frames: a flat grid laid on the planet at the start of a walk, kept for walks nearby ---------------------------

    private Frame FrameFor(Vector3 from, Vector3 to)
    {
        foreach (var f in _frames)
            if (f.O.DistanceTo(from) < 250 && f.O.DistanceTo(to) < 250) return f;
        var o = from;
        var up = o.Normalized();
        var e = Vector3.Up.Cross(up);
        if (e.LengthSquared() < 1e-4f) e = Vector3.Right.Cross(up);
        e = e.Normalized();
        var f2 = new Frame(o, e, up.Cross(e).Normalized());
        _frames.Add(f2);
        if (_frames.Count > 8) _frames.RemoveAt(0);
        return f2;
    }

    private sealed class Node
    {
        public readonly int I, J;
        public Vector3 Pos;
        public float Slope;
        public bool Ok, Roomy;
        /// <summary>Not at its square's centre (pushed clear of a doorframe, or where the body stands): steps to it are checked by ray.</summary>
        public bool Shifted;
        public readonly Dictionary<int, Node?> Edges = new();
        public Node(int i, int j, Vector3 pos, float slope) { I = i; J = j; Pos = pos; Slope = slope; }
    }

    private sealed class Frame
    {
        public readonly Vector3 O, E, N;
        private readonly Dictionary<(int, int), List<Node>> _cells = new();
        public Frame(Vector3 o, Vector3 e, Vector3 n) { O = o; E = e; N = n; }

        public Vector3 Centre(int i, int j) => O + E * (i * Cell) + N * (j * Cell);

        public (int, int) CellOf(Vector3 p)
        {
            // the point brought back onto the frame's plane along its own up, then measured along E and N
            var d = p.Normalized() * O.Length() - O;
            return (Mathf.RoundToInt(d.Dot(E) / Cell), Mathf.RoundToInt(d.Dot(N) / Cell));
        }

        /// <summary>The square's level nearest this height (within 0.4 m), if it has been found.</summary>
        public Node? Level(int i, int j, float h)
        {
            if (!_cells.TryGetValue((i, j), out var levels)) return null;
            Node? best = null; float bd = 0.4f;
            foreach (var n in levels) { float d = Mathf.Abs(n.Pos.Length() - h); if (d < bd) { bd = d; best = n; } }
            return best;
        }

        public void Add(Node n)
        {
            if (!_cells.TryGetValue((n.I, n.J), out var levels)) _cells[(n.I, n.J)] = levels = new List<Node>();
            levels.Add(n);
        }

        public IEnumerable<Node> All() => _cells.Values.SelectMany(l => l);

        /// <summary>Where the body stands now: its own square, at its own feet (never remembered: it may be half in a doorway).</summary>
        public Node StartAt(WalkMap map, Vector3 feet)
        {
            var (i, j) = CellOf(feet);
            var up = feet.Normalized();
            var q = PhysicsRayQueryParameters3D.Create(feet + up * 0.5f, feet - up * 1.5f, 1, map._ignore);
            map.Queries++;
            var hit = map._space.IntersectRay(q);
            var at = hit.Count > 0 ? (Vector3)hit["position"] : feet;
            float slope = hit.Count > 0 ? Mathf.Acos(Mathf.Clamp(((Vector3)hit["normal"]).Dot(up), -1, 1)) : 0;
            return new Node(i, j, at, slope) { Ok = true, Roomy = false, Shifted = true };
        }
    }
}
