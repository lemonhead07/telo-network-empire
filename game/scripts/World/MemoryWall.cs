using Godot;
using Telo.Sim.Tree;

namespace Telo.Game.World;

/// <summary>
/// The memory wall (TREE1, <c>docs/THE_WALL.md</c> §3): Nez's notes on the future, pinned to a cork board on the wall opposite
/// the desk with string between them. The tech tree as a graph, in the world. The sim lays it out (<see cref="TreeView"/>);
/// this only draws it, as real things (D26): index cards, pins and string. Each card is an <see cref="Interactable"/>, so the
/// crosshair lights it and PIP's phone says what it is, needs and costs; E on a page's card takes it off the wall to read.
/// Pivot: the board's bottom centre on the wall line, its face toward +Z.
/// </summary>
public partial class MemoryWall : Node3D
{
    public const float W = 2.3f, H = 1.36f, Cork = 0.022f;
    private const float Margin = 0.05f, HeadH = 0.1f, Gap = 0.03f;

    public Func<TreeWall>? Lay { get; set; }
    public Func<TreeCard, string> Line { get; set; } = k => k.Title;
    public Func<TreeCard, bool> CanRead { get; set; } = _ => false;
    public Action<TreeCard>? Read { get; set; }
    /// <summary>The page card that is off the wall in your hands (its slot stands empty).</summary>
    public Func<string?> Away { get; set; } = () => null;
    /// <summary>A card you have dreamt of (DR1): a small pencil moon in its corner.</summary>
    public Func<string, bool> Dreamt { get; set; } = _ => false;
    /// <summary>PROG1 progressive fog-of-discovery: Ahead cards beyond this act render as sealed kraft '???' envelopes.</summary>
    public Func<int> MaxAct { get; set; } = () => 99;

    private static readonly Color Ink = new(0.12f, 0.16f, 0.42f), OldInk = new(0.22f, 0.14f, 0.08f), Pencil = new(0.38f, 0.38f, 0.4f),
        RedInk = new(0.72f, 0.1f, 0.08f), Paper = new(0.95f, 0.93f, 0.85f), Blank = new(0.9f, 0.9f, 0.87f), Yellowed = new(0.9f, 0.82f, 0.62f),
        Manila = new(0.84f, 0.72f, 0.48f), Wool = new(0.66f, 0.07f, 0.06f), Cotton = new(0.82f, 0.8f, 0.74f), PinRed = new(0.82f, 0.08f, 0.06f),
        PinBrass = new(0.72f, 0.6f, 0.3f), PinWhite = new(0.9f, 0.9f, 0.88f), PinBlack = new(0.1f, 0.1f, 0.1f), CorkBrown = new(0.6f, 0.44f, 0.28f);

    private readonly Dictionary<string, (Interactable Hot, Node3D Look, Vector3 Pin)> _cards = new();
    private Dictionary<string, TreeCard> _now = new();
    private MeshInstance3D? _strings;
    private string _shown = "";
    private double _since;

    public MemoryWall()
    {
        Name = "MemoryWall";
        AddChild(Props.Make("room.cork-wall", () => new LowPoly()
            .Box(new Vector3(0, H / 2, Cork / 2), new Vector3(W, H, Cork), CorkBrown)
            .Box(new Vector3(0, H + 0.012f, Cork / 2 + 0.004f), new Vector3(W + 0.05f, 0.024f, Cork + 0.008f), new Color(0.42f, 0.28f, 0.16f))   // the frame
            .Box(new Vector3(0, -0.012f, Cork / 2 + 0.004f), new Vector3(W + 0.05f, 0.024f, Cork + 0.008f), new Color(0.42f, 0.28f, 0.16f))
            .Box(new Vector3(-W / 2 - 0.012f, H / 2, Cork / 2 + 0.004f), new Vector3(0.024f, H + 0.05f, Cork + 0.008f), new Color(0.42f, 0.28f, 0.16f))
            .Box(new Vector3(W / 2 + 0.012f, H / 2, Cork / 2 + 0.004f), new Vector3(0.024f, H + 0.05f, Cork + 0.008f), new Color(0.42f, 0.28f, 0.16f))
            .Instance("room.cork-wall")));
    }

    public override void _Process(double delta)
    {
        _since += delta;
        if (_since < 0.5) return;   // twice a second is plenty: cards change when a page is recalled or a project built
        _since = 0;
        Sync();
    }

    /// <summary>Redraw what changed: where cards sit never moves, only how each looks.</summary>
    public void Sync()
    {
        if (Lay is null) return;
        var wall = Lay();
        string away = Away() ?? "";
        int maxAct = MaxAct();
        string sig = away + "|" + maxAct + "|" + string.Join(",", wall.Cards.Select(k => (int)k.State + (Dreamt(k.Id) ? "m" : "")));
        _now = wall.Cards.ToDictionary(k => k.Id);
        if (sig == _shown) return;
        _shown = sig;
        float pitchX = (W - 2 * Margin) / Math.Max(1, wall.Columns), pitchY = (H - 2 * Margin - HeadH) / wall.Rows;
        foreach (var k in wall.Cards)
        {
            if (!_cards.TryGetValue(k.Id, out var card)) _cards[k.Id] = card = Make(k, pitchX, pitchY);
            card.Look.QueueFree();
            bool sealedAhead = k.State == CardState.Ahead && k.Act > maxAct;
            var look = Draw(k, Size(k, pitchX, pitchY), away == k.Id, Dreamt(k.Id), sealedAhead);
            card.Hot.AddChild(look);
            card.Hot.CollisionLayer = away == k.Id ? 0u : 2u;
            _cards[k.Id] = (card.Hot, look, card.Pin);
        }
        DrawStrings(wall);
    }

    private static Vector2 Size(TreeCard k, float pitchX, float pitchY) => k.Kind switch
    {
        CardKind.Act => new Vector2(pitchX * k.Span - Gap, HeadH - 0.028f),
        CardKind.Product => new Vector2(0.085f, 0.038f),
        _ => new Vector2(pitchX - Gap, pitchY - Gap),
    };

    /// <summary>Where a card is in the world (for automated checks), or null if it isn't on the wall.</summary>
    public Vector3? CardAt(string id) => _cards.TryGetValue(id, out var c) ? c.Hot.GlobalPosition : null;

    /// <summary>The card's place on the board (fixed for good) and its hot spot.</summary>
    private (Interactable, Node3D, Vector3) Make(TreeCard k, float pitchX, float pitchY)
    {
        var size = Size(k, pitchX, pitchY);
        float x = -W / 2 + Margin + pitchX * (k.Col + (k.Kind == CardKind.Act ? k.Span / 2f : 0.5f));
        float y = k.Row < 0 ? H - Margin - HeadH / 2 : H - Margin - HeadH - pitchY * (k.Row + 0.5f);
        float z = Cork + 0.002f;
        float tilt = (Hash(k.Id) % 61 - 30) * 0.1f;   // a degree or three, each its own way
        if (k.Kind == CardKind.Product)
        {
            var page = Size(k with { Kind = CardKind.Page }, pitchX, pitchY);
            x += page.X / 2 - size.X / 2 + 0.012f;
            y += -page.Y / 2 + 0.006f - (k.Hang - 1) * 0.034f;
            z += 0.003f;
            tilt = 8 + tilt;
        }
        var hot = new Interactable { Name = "Card_" + k.Id, Position = new Vector3(x, y, z), RotationDegrees = new Vector3(0, 0, tilt), CollisionLayer = 2, CollisionMask = 0 };
        hot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(size.X, size.Y, 0.012f) } });
        string id = k.Id;
        hot.Prompt = () => _now.TryGetValue(id, out var now) ? Line(now) : "";
        hot.CanUse = () => _now.TryGetValue(id, out var now) && CanRead(now);
        hot.OnUse = () => { if (_now.TryGetValue(id, out var now) && CanRead(now)) Read?.Invoke(now); };
        AddChild(hot);
        // the pin is near the top edge, in the card's own tilt
        var pin = hot.Transform * new Vector3(0, size.Y / 2 - (k.Kind == CardKind.Product ? 0.008f : 0.013f), 0);
        return (hot, new Node3D(), pin);
    }

    /// <summary>How the card looks now: written up and ticked, written with a red pin, blank with one word, sealed kraft '???', or foreseen.</summary>
    private static Node3D Draw(TreeCard k, Vector2 size, bool away, bool moon = false, bool sealedAhead = false)
    {
        var look = new Node3D { Name = "Look", Visible = !away };
        if (sealedAhead)
        {
            var kraft = new Color(0.62f, 0.47f, 0.29f);
            var sealLp = new LowPoly().Box(Vector3.Zero, new Vector3(size.X, size.Y, 0.002f), kraft);
            if (k.Kind != CardKind.Product)
                sealLp.Box(new Vector3(0, -size.Y * 0.14f, 0.0016f), new Vector3(0.016f, 0.016f, 0.0014f), RedInk);
            look.AddChild(sealLp.Instance("SealedEnvelope"));
            Write(look, k.Kind == CardKind.Act ? "SEALED" : "???", new Vector2(0, 0.004f), k.Kind == CardKind.Product ? 36 : 46, 0.00032f, OldInk, 260);
            return look;
        }
        bool written = k.State != CardState.Ahead;
        var paper = k.Kind == CardKind.Act ? Manila : k.State switch { CardState.Ahead => Blank, CardState.Foreseen => Yellowed, _ => Paper };
        var lp = new LowPoly().Box(Vector3.Zero, new Vector3(size.X, size.Y, 0.002f), paper);
        if (written && k.Kind is CardKind.Page or CardKind.Project)   // an index card's red rule under the heading
            lp.Box(new Vector3(0, size.Y / 2 - 0.026f, 0.0012f), new Vector3(size.X - 0.01f, 0.0014f, 0.0004f), new Color(0.85f, 0.4f, 0.4f));
        if (k.State == CardState.Done && k.Kind != CardKind.Act)   // ticked in red ink
        {
            var c = new Vector3(size.X / 2 - 0.022f, -size.Y / 2 + 0.018f, 0.0014f);
            Stroke(lp, c + new Vector3(-0.011f, 0.004f, 0), c + new Vector3(-0.003f, -0.006f, 0), 0.0028f, RedInk);
            Stroke(lp, c + new Vector3(-0.003f, -0.006f, 0), c + new Vector3(0.012f, 0.014f, 0), 0.0028f, RedInk);
        }
        if (moon)   // dreamt of: a pencil crescent in the bottom corner, the outer curve and the inner one
        {
            var c = new Vector3(-size.X / 2 + 0.014f, -size.Y / 2 + 0.014f, 0.0014f);
            Arc(lp, c, 0.0075f, 50, 310, Pencil);
            Arc(lp, c + new Vector3(0.0038f, 0, 0), 0.0058f, 72, 288, Pencil);
        }
        look.AddChild(lp.Instance("Paper"));

        // the pin it hangs by
        var pinCol = k.State switch { CardState.Open => PinRed, CardState.Done => PinBrass, CardState.Foreseen => PinBlack, _ => PinWhite };
        float head = k.State == CardState.Open ? 0.0085f : 0.006f;
        var pin = new LowPoly().Cylinder(Vector3.Zero, head, head * 0.8f, 0.007f, 10, pinCol).Instance("Pin");
        pin.Position = new Vector3(0, size.Y / 2 - (k.Kind == CardKind.Product ? 0.008f : 0.013f), 0.001f);
        pin.RotationDegrees = new Vector3(90, 0, 0);   // its axis out of the board
        look.AddChild(pin);

        float px = 0.00032f, hand = 0.00038f;   // metres per pixel of type: pencil, and the bigger written hand
        int wrap = (int)((size.X - 0.016f) / px);
        switch (k.Kind)
        {
            case CardKind.Act:
                bool named = k.State != CardState.Ahead;
                Write(look, named ? $"{k.Title}\n{k.Word}" : $"{k.Word}\n?", new Vector2(0, -0.002f), 48, hand, named ? (k.State == CardState.Foreseen ? OldInk : Ink) : Pencil, (int)((size.X - 0.012f) / hand));
                break;
            case CardKind.Product:
                Write(look, written ? k.Title : "…", new Vector2(0, -0.006f), 40, px * 0.8f, written ? Ink : Pencil, (int)((size.X - 0.008f) / (px * 0.8f)));
                break;
            default:
                if (written)
                {
                    var ink = k.State == CardState.Foreseen ? OldInk : Ink;
                    Write(look, k.Title, new Vector2(0, size.Y / 2 - 0.031f), 48, hand, ink, (int)((size.X - 0.014f) / hand), top: true);
                    Write(look, k.Year.ToString(), new Vector2(size.X / 2 - 0.024f, size.Y / 2 - 0.014f), 40, px * 0.9f, Pencil, 200);
                    if (k.State == CardState.Open && k.Note.Length > 0)
                        Write(look, k.Note, new Vector2(-size.X / 2 + 0.034f, -size.Y / 2 + 0.014f), 40, px * 0.95f, Pencil, 300);
                }
                else
                {
                    Write(look, k.Word, new Vector2(0, 0.004f), 56, px, Pencil, wrap);
                    Write(look, $"{k.Year}?", new Vector2(0, -size.Y / 2 + 0.016f), 40, px * 0.75f, Pencil, 200);
                }
                break;
        }
        return look;
    }

    private static void Write(Node3D on, string text, Vector2 at, int font, float px, Color col, int width, bool top = false)
    {
        on.AddChild(new Label3D
        {
            Text = text, Position = new Vector3(at.X, at.Y, 0.0016f), FontSize = font, PixelSize = px, Modulate = col, OutlineSize = 0,
            Width = width, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = top ? VerticalAlignment.Top : VerticalAlignment.Center, DoubleSided = false,
        });
    }

    /// <summary>A pencil arc round c, from one angle to another (degrees, 0 is +X, counter-clockwise).</summary>
    private static void Arc(LowPoly lp, Vector3 c, float r, float fromDeg, float toDeg, Color col)
    {
        const int N = 9;
        for (int i = 0; i < N; i++)
        {
            float a0 = Mathf.DegToRad(Mathf.Lerp(fromDeg, toDeg, i / (float)N)), a1 = Mathf.DegToRad(Mathf.Lerp(fromDeg, toDeg, (i + 1) / (float)N));
            Stroke(lp, c + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) * r, c + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * r, 0.0015f, col);
        }
    }

    /// <summary>A flat stroke of ink or string from a to b, facing out of the board.</summary>
    private static void Stroke(LowPoly lp, Vector3 a, Vector3 b, float width, Color col)
    {
        var along = (b - a).Normalized();
        var side = new Vector3(-along.Y, along.X, 0) * (width / 2);
        lp.Quad(a - side, b - side, b + side, a + side, col, Vector3.Back);
    }

    /// <summary>String from what each thing needs to what it opens: red wool once the need is met, plain cotton until then.</summary>
    private void DrawStrings(TreeWall wall)
    {
        _strings?.QueueFree();
        var lp = new LowPoly();
        string away = Away() ?? "";
        foreach (var t in wall.Strings)
        {
            if (t.From == away || t.To == away || !_cards.TryGetValue(t.From, out var a) || !_cards.TryGetValue(t.To, out var b)) continue;
            bool met = _now.TryGetValue(t.From, out var from) && from.State == CardState.Done;
            var pa = a.Pin + new Vector3(0, 0, 0.007f); var pb = b.Pin + new Vector3(0, 0, 0.007f);
            Stroke(lp, pa, pb, met ? 0.0026f : 0.0018f, met ? Wool : Cotton);
        }
        _strings = lp.Instance("Strings");
        AddChild(_strings);
    }

    /// <summary>A stable number from an id (string.GetHashCode changes every run).</summary>
    private static int Hash(string s)
    {
        unchecked
        {
            uint h = 2166136261;
            foreach (char ch in s) h = (h ^ ch) * 16777619;
            return (int)(h % 100000);
        }
    }
}
