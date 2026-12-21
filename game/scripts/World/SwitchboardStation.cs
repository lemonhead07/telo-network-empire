using Godot;
using Telo.Game.Audio;
using Telo.Sim.Content;
using Telo.Sim.Net;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.World;

/// <summary>
/// The switchboard as the frame (SB1, D71, docs/THE_FRAME.md): the street side on the left, each landed cable's pairs on 10-pair
/// strips with its colour band; the Board's side on the right, numbers on modules of eight with a lamp, a jack and a punch
/// terminal each; jumper rings and a trough between them; the job clip with the front service card; the reel, the tools and the
/// test switch on the shelf. Worked standing at it with the crosshair (IW2, D51, D66): look at a spot and press E or click; R
/// hurries a jumper straight across. What you pick up stays in your hand as you step back or turn to the line rack; a jumper
/// started at a pair stretches after you; walk off and it all goes back on the shelf. It only shows and drives the sim's
/// SwitchRules; what a wire does is decided there. Cables not yet landed are chalk outlines with their names; so is the next
/// module and, until a cable needs it, the third bay.
/// </summary>
public partial class SwitchboardStation : Node3D
{
    /// <summary>The frame's extent in its own space (its origin is where the old board's centre was): it grows to the left, towards the room's corner.</summary>
    public const float Left = -1.56f, Right = 0.86f, Top = 0.7f, Bottom = -0.68f, Face = 0.04f;
    private enum Hand { Empty, Probe, TestSet, Wire, Cord, Tail }
    private enum Spot { Pair, Port, Probe, TestSet, Hook, Switch, Panel, Cord, Card, Land, Tail, MouseNest, DeadJumper }
    private sealed record Hot(Rect2 Area, Spot Kind, int Index, string Key, string Cable = "");

    private static readonly Color[] WireColours =
    {
        new(0.8f, 0.15f, 0.12f), new(0.15f, 0.3f, 0.8f), new(0.9f, 0.8f, 0.2f), new(0.15f, 0.6f, 0.25f), new(0.9f, 0.9f, 0.88f), new(0.85f, 0.45f, 0.1f),
    };
    private static readonly Color Ply = new(0.72f, 0.58f, 0.4f), Brass = new(0.8f, 0.66f, 0.3f), Paper = new(0.95f, 0.93f, 0.85f), Ink = new(0.12f, 0.1f, 0.3f),
        Chalk = new(0.93f, 0.93f, 0.9f), StripGrey = new(0.25f, 0.25f, 0.27f), ModuleGrey = new(0.17f, 0.17f, 0.19f), Dark = new(0.15f, 0.1f, 0.05f);

    public Simulation Sim { get; set; } = null!;
    /// <summary>Customer ids on a call to the Board right now (their number's lamp burns bright).</summary>
    public Func<HashSet<string>> OnLineNow { get; set; } = () => new();
    /// <summary>PIP says something the first time it comes up.</summary>
    public Action<string> Tip { get; set; } = _ => { };
    /// <summary>Before a tool or a jumper comes off the shelf: whatever else is in your hands is put down (paper, kit).</summary>
    public Action? MakeRoom { get; set; }
    /// <summary>RICH3 ("Number Please"): fired with a warm caller snippet when plugging a caller through.</summary>
    public Action<string>? OnCallerThrough { get; set; }
    /// <summary>Real seconds to hold E for work of so many game minutes (mending a dead number).</summary>
    public Func<int, float> HoldFor { get; set; } = _ => 0f;
    /// <summary>Work at the frame took so many game minutes (they pass when it's done, TIME2).</summary>
    public Action<int>? Worked { get; set; }
    /// <summary>The kit within reach (a module box carried in from the van, SB2).</summary>
    public Func<Tools> KitHere { get; set; } = () => Tools.None;
    /// <summary>A module box from the van was fitted: the carried box is used up.</summary>
    public Action? UsedModuleBox { get; set; }
    /// <summary>What the crosshair is on and what E would do, or what is in your hand: the phone's top line says it.</summary>
    public string HoverText { get; private set; } = "";
    public Interactable Use { get; }
    /// <summary>Something from the frame is in your hand (a tool, a jumper).</summary>
    public bool HandFull => _hand != Hand.Empty;
    /// <summary>
    /// The crosshair is on the frame, something from it is in your hand, or you're standing at it on an evening it's yours to
    /// answer (EV1): you're working it (the clock at home doesn't race).
    /// </summary>
    public bool InUse => _aimed || HandFull || _near && EveningBoard.Tonight(Sim.State) is { Minder: Minder.You, BedAt: < 0 };
    /// <summary>Where the line rack hangs, in the frame's space: the cords' shelf is under it (EV1). Set before the first <see cref="Sync"/>.</summary>
    public Vector3 RackAt { get; set; } = new(1.18f, 0.04f, 0.02f);
    /// <summary>How many cords the shelf has room for (the rack's slots).</summary>
    public const int CordSlots = 12;
    /// <summary>Walk further than this from the frame and what you took from it goes back on the shelf.</summary>
    public const float LetGoM = 4f;
    /// <summary>Standing this close to the frame on an evening it's yours, you're minding it (EV1).</summary>
    public const float NearM = 2.2f;
    /// <summary>The first connections are taught by the things themselves: the pair glows, then the number (THE_FRAME.md §4.4).</summary>
    public const int TaughtConnections = 3;

    private readonly List<Hot> _hots = new();
    private readonly Dictionary<int, StandardMaterial3D> _lamps = new();
    private readonly Dictionary<string, int> _firstSlot = new();
    private Node3D _static = new(), _dynamic = new(), _handNode = new();
    private Hand _hand;
    /// <summary>The customer whose pair the jumper in your hand is punched on.</summary>
    private string? _wireFrom;
    /// <summary>The cable whose tail is in your hand (SB2).</summary>
    private string? _tailCable;
    private string _sig = "", _builtKey = "";
    private Vector2 _at;
    private bool _aimed;
    private Hot? _hover;
    /// <summary>FIT1: the loop the test set reads now (-1: nothing), its needle, and the ohms at full scale.</summary>
    private float _needleOhms = -1;
    private Node3D? _needle;
    private const float NeedleFullOhms = 1500;
    private MeshInstance3D _hoverMark = null!, _cueMark = null!;
    /// <summary>Where the hand is drawn when the crosshair is off the frame: in front of the eye (world), else null.</summary>
    private Vector3? _heldAt;
    private Vector3 _drawnAt = new(99, 99, 99);
    private Dictionary<string, ThrowResult> _lastThrow = new();
    private double _flash;
    /// <summary>The line whose cord is in your hand (EV1).</summary>
    private int _cordLine = -1;
    private bool _near, _inRoom;
    private double _bellAt, _mendSeen;
    private int _mendPort = -1;
    private Node3D? _bell, _flag;
    private CollisionShape3D _shelfShape = null!;
    private Hand _drawnHand = Hand.Empty;
    private string? _drawnWireFrom, _drawnTailCable;
    private int _drawnCordLine = -1;
    private Node3D? _heldProp;
    private Vector3 _heldTip;
    private MeshInstance3D? _handWireMesh;
    private readonly Dictionary<int, BoardPosition> _portMap = new();

    public SwitchboardStation()
    {
        Name = "Switchboard";
        AddChild(_static); AddChild(_dynamic); AddChild(_handNode);
        Use = new Interactable();
        Use.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Right - Left, Top - Bottom, 0.12f) }, Position = new Vector3((Left + Right) / 2, (Top + Bottom) / 2, 0) });
        // the cords' shelf under the line rack is part of the frame's hand too (EV1)
        _shelfShape = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.64f, 0.22f, 0.16f) } };
        Use.AddChild(_shelfShape);
        Use.OnUse = Press;
        Use.CanUse = () => _hover is not null;
        Use.AltPrompt = HurryPrompt;
        Use.OnAlt = Hurry;
        // the frame's held jobs (HO1): mending a dead number, landing a cable, testing its pairs, a pair change, fitting a module
        Use.HoldSeconds = () => HoldJob() is { } job ? HoldFor(job.Minutes) : 0f;
        Use.OnHold = _ => { _mendPort = MendTarget(); _mendSeen = Time.GetTicksMsec() / 1000.0; };
        AddChild(Use);
        // the spot under the crosshair glows faintly (ui.highlight); the teaching cue glows warmer (the pair, then the number)
        _hoverMark = Glow(new Color(1f, 0.9f, 0.6f, 0.14f));
        _cueMark = Glow(new Color(1f, 0.85f, 0.3f, 0.35f));
    }

    private MeshInstance3D Glow(Color col)
    {
        var m = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = Vector2.One }, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = col,
            },
        };
        AddChild(m);
        return m;
    }

    // ---- layout (the frame's own space: x right, y up, the face at z = Face) ----------------------------------------
    private BoardState B => Sim.State.Switch;
    private ContentDb C => Sim.Content;
    /// <summary>Strip slots in the first street bay; the rest are on the third bay, bolted on when a cable needs it.</summary>
    private const int BaySlots = 7;
    private const float RingX = -0.03f, TroughY = -0.5f, SpareY = -0.44f, BayJoin = -0.8f;
    private static float NumX(int j) => 0.1f + j * 0.092f;
    private static float ModY(int m) => 0.42f - m * 0.107f;
    private static Vector2 NumAt(int port) => port >= SwitchRules.SpareBase ? new(NumX(port - SwitchRules.SpareBase), SpareY) : new(NumX(port % 8), ModY(port / 8));
    /// <summary>A number's jack (the test set and the evening's cords go in here).</summary>
    private static Vector3 PortAt(int port) { var n = NumAt(port); return new(n.X, n.Y, Face + 0.02f); }
    /// <summary>A number's punch terminal (the jumper lands here).</summary>
    private static Vector3 PunchAt(int port) { var n = NumAt(port); return new(n.X, n.Y - 0.033f, Face + 0.015f); }
    private static float StripX(int slot) => -0.14f - slot * 0.1f - (slot >= BaySlots ? 0.04f : 0f);
    private static float PairY(int i) => 0.36f - (i - 1) * 0.078f;
    private int Slot(CableDef cab, int pair) => _firstSlot.GetValueOrDefault(cab.Id) + (pair - 1) / 10;
    private Vector3 PairAt(CableDef cab, int pair) => new(StripX(Slot(cab, pair)) + 0.012f, PairY((pair - 1) % 10 + 1), Face + 0.015f);
    private Vector3? PairOf(BoardPosition p) => SwitchRules.PairOf(Sim.State, C, SwitchRules.Who(Sim.State, p)) is { } at ? PairAt(at.Cable, at.Pair) : null;
    /// <summary>Where a jumper's street end is: its customer's pair, or the pair beside it a hurried one went on.</summary>
    private Vector3? StreetEndOf(BoardPosition p) => SwitchRules.PairOf(Sim.State, C, SwitchRules.Who(Sim.State, p)) is { } at ? PairAt(at.Cable, SwitchRules.StreetEnd(Sim.State, C, p)) : null;
    /// <summary>Where a cable comes in at the bottom of the frame, and where its coiled tail hangs (under its first strip's outline).</summary>
    private Vector3 EntryAt(CableDef k) => new(StripX(_firstSlot.GetValueOrDefault(k.Id)), Bottom + 0.04f, Face);
    private Vector3 CoilAt(CableDef k) => new(StripX(_firstSlot.GetValueOrDefault(k.Id)), PairY(10) - 0.1f, Face + 0.05f);
    private static string PortName(int port) => SwitchRules.NumberName(port);
    private static readonly Vector3 CardAt = new(-0.03f, 0.585f, Face + 0.02f);
    // the cords (EV1): a shelf under the line rack, one hole per slot, each fitted line's cord standing in its hole
    private float ShelfY => RackAt.Y - 0.53f;
    private Vector3 HoleAt(int line) => new(RackAt.X - 0.2475f + line * 0.045f, ShelfY, 0.1f);
    /// <summary>Where a cord's plug sits in a number's jack, standing proud of the module.</summary>
    private static Vector3 CordPlugAt(int port) => PortAt(port) + new Vector3(0, 0, 0.03f);
    private static readonly Color[] CordColours = { new(0.08f, 0.08f, 0.09f), new(0.62f, 0.1f, 0.08f), new(0.12f, 0.4f, 0.16f) };
    private static Color CordColour(int line) => CordColours[line % CordColours.Length];
    private static readonly Vector2 ProbeAt = new(-0.64f, -0.58f), TestAt = new(-0.38f, -0.58f), HookAt = new(-0.12f, -0.56f), SwitchAt = new(0.66f, -0.56f);

    // where the tools lie on the shelf (its top is at y -0.62): their centres, so the models rest on the plank
    private const float ShelfEdgeY = -0.633f, ShelfEdgeZ = 0.2115f;   // the shelf plank's front edge (frame.shelf)
    private static readonly Vector3 ProbeRest = new(-0.64f, -0.598f, 0.1f), TestRest = new(-0.38f, -0.591f, 0.1f);
    private static readonly Color Nickel = new(0.7f, 0.72f, 0.75f);
    private Node3D? _blade;

    /// <summary>A named prop (D30) placed on the board: the Blender model if there is one, else the old box.</summary>
    private Node3D Part(string id, Vector3 at, Func<Node3D> box, Node3D? parent = null)
    {
        var n = Props.Make(id, box);
        n.Position = at;
        (parent ?? _static).AddChild(n);
        return n;
    }

    /// <summary>Every mesh under a model's nodes named <paramref name="prefix"/>… gets <paramref name="mat"/> (lamp lenses, plug sleeves).</summary>
    private static void Paint(Node3D model, string prefix, Material mat)
    {
        foreach (var part in Props.Parts(model, prefix))
        {
            if (part is MeshInstance3D mi) mi.MaterialOverride = mat;
            foreach (var inner in part.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) inner.MaterialOverride = mat;
        }
    }

    /// <summary>Every mesh in a placeholder gets <paramref name="mat"/> (the box lamp when there is no model).</summary>
    private static void PaintAll(Node3D root, Material mat)
    {
        foreach (var mi in root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Append(root as MeshInstance3D).OfType<MeshInstance3D>())
        {
            mi.MaterialOverride = mat;
            mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }

    private void Text(Node3D parent, string t, Vector3 at, float size, Color col, float turn = 0) =>
        parent.AddChild(new Label3D { Text = t, Position = at, FontSize = 48, PixelSize = size / 48f, Modulate = col, OutlineSize = 0, Rotation = new Vector3(0, 0, turn) });

    /// <summary>A chalk outline on the wall or the ply: where something will go.</summary>
    private void ChalkBox(float x0, float y0, float x1, float y1, float z = 0.003f)
    {
        var lp = new LowPoly();
        const float w = 0.008f;
        lp.Box(new Vector3((x0 + x1) / 2, y0, z), new Vector3(x1 - x0, w, 0.002f), Chalk).Box(new Vector3((x0 + x1) / 2, y1, z), new Vector3(x1 - x0, w, 0.002f), Chalk)
          .Box(new Vector3(x0, (y0 + y1) / 2, z), new Vector3(w, y1 - y0, 0.002f), Chalk).Box(new Vector3(x1, (y0 + y1) / 2, z), new Vector3(w, y1 - y0, 0.002f), Chalk);
        _static.AddChild(lp.Instance());
    }

    private string Key() => $"{Sim.State.ActIndex}|{B.Stage}|{SwitchRules.MaxStage(B)}|{B.ModuleBoxes}|{B.WetKnown.Count}|{B.MouseNest}|{B.DeadJumpers?.Count ?? 0}|{string.Join(",", C.Cables.Select(k => SwitchRules.Stage(Sim.State, k)?.ToString() ?? "-"))}";

    private static void ClearChildren(Node n)
    {
        foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); }
    }

    private void BuildStatic()
    {
        ClearChildren(_static);
        _hots.Clear(); _lamps.Clear(); _firstSlot.Clear();
        _builtKey = Key();
        int slot = 0;
        foreach (var cab in C.Cables) { _firstSlot[cab.Id] = slot; slot += cab.Strips; }
        var stage = C.Cables.ToDictionary(k => k.Id, k => SwitchRules.Stage(Sim.State, k));   // null: not at the frame yet
        bool thirdBay = C.Cables.Any(k => stage[k.Id] is not null && _firstSlot[k.Id] + k.Strips > BaySlots);
        // the bays: plywood on battens, the Board's side and the first street bay from the start; the third when a cable needs it
        // (the models are 0.75 m wide and stretched to the bay, SB3); the jumper trough runs along the street bays' foot from t0
        // to t1, as far as the rings: jumpers never go further right in it, and the TEST switch is under the Board's side
        void Bay(float x0, float x1, float t0, float t1, bool tea = false)
        {
            float w = x1 - x0, cx = (x0 + x1) / 2, tw = t1 - t0;
            var bay = Part("frame.bay", new Vector3(cx, (Top + Bottom) / 2 + 0.03f, 0), () => new LowPoly()
                .Box(Vector3.Zero, new Vector3(w, Top - Bottom - 0.08f, Face), Ply)
                .Box(new Vector3(0, (Top - Bottom) / 2 - 0.07f, 0.02f), new Vector3(w + 0.02f, 0.04f, 0.03f), Ply * 0.75f)
                .Box(new Vector3(0, -(Top - Bottom) / 2 + 0.03f, 0.02f), new Vector3(w + 0.02f, 0.04f, 0.03f), Ply * 0.75f).Instance());
            var trough = tw <= 0 ? null : Part("frame.trough", new Vector3((t0 + t1) / 2, TroughY - 0.035f, Face + 0.03f),
                () => new LowPoly().Box(Vector3.Zero, new Vector3(tw, 0.012f, 0.06f), new Color(0.4f, 0.4f, 0.42f)).Instance());
            if (Props.HasModel("frame.bay"))
            {
                bay.Scale = new Vector3(w / 0.75f, 1, 1);
                foreach (var ring in Props.Parts(bay, "tea")) ring.Visible = tea;   // the tea ring, on the Board's side only
            }
            if (trough is not null && Props.HasModel("frame.trough")) trough.Scale = new Vector3(tw / 0.75f, 1, 1);
        }
        Bay(-0.06f, Right, 0, 0, tea: true); Bay(BayJoin, -0.06f, BayJoin + 0.01f, RingX + 0.03f);
        if (thirdBay) Bay(Left, BayJoin, Left + 0.01f, BayJoin);
        else { ChalkBox(Left + 0.02f, Bottom + 0.06f, BayJoin - 0.02f, Top - 0.02f); Text(_static, "next bay", new Vector3((Left + BayJoin) / 2, 0.05f, 0.005f), 0.05f, Chalk); }
        Text(_static, "STREET SIDE", new Vector3(-0.45f, 0.6f, Face), 0.04f, Dark);
        Text(_static, "THE BOARD'S SIDE", new Vector3(0.48f, 0.6f, Face), 0.036f, Dark);

        // SB5: Era-evolving header plate (Act 2 Terminal Cards -> Acts 3-4 Digital Switch Panel)
        if (Sim.State.ActIndex >= 2)
        {
            bool digital = Sim.State.ActIndex >= 3;
            var plateCol = digital ? new Color(0.06f, 0.14f, 0.10f) : new Color(0.10f, 0.12f, 0.16f);
            var textCol = digital ? new Color(0.28f, 0.96f, 0.48f) : new Color(1.0f, 0.78f, 0.28f);
            string tag = digital ? "DIGITAL SWITCH PANEL" : "TERMINAL CARDS SYNCED";
            _static.AddChild(new LowPoly().Box(new Vector3(0.48f, 0.665f, Face + 0.008f), new Vector3(0.56f, 0.055f, 0.012f), plateCol).Instance("EraPlate"));
            Text(_static, tag, new Vector3(0.48f, 0.665f, Face + 0.016f), 0.022f, textCol);
        }

        // SB5: Mouse nest twist in the jumper trough (clear with E!)
        if (B.MouseNest)
        {
            var nestPos = new Vector3(-0.28f, TroughY - 0.008f, Face + 0.042f);
            var straw = new Color(0.76f, 0.64f, 0.34f);
            var tuft = new LowPoly()
                .Box(nestPos, new Vector3(0.15f, 0.042f, 0.055f), straw)
                .Box(nestPos + new Vector3(-0.04f, 0.024f, 0.01f), new Vector3(0.07f, 0.022f, 0.03f), Paper)
                .Box(nestPos + new Vector3(0.04f, 0.018f, -0.008f), new Vector3(0.05f, 0.020f, 0.028f), new Color(0.45f, 0.36f, 0.20f));
            _static.AddChild(tuft.Instance("MouseNest"));
            Text(_static, "NEST", nestPos + new Vector3(0, 0.042f, 0.028f), 0.020f, new Color(0.95f, 0.35f, 0.20f));
            _hots.Add(new Hot(new Rect2(nestPos.X - 0.09f, nestPos.Y - 0.03f, 0.18f, 0.08f), Spot.MouseNest, 0, "mousenest"));
        }

        // SB5: Recoverable dead jumpers left behind by churned customers (click with E for +$3 scrap copper)
        if (B.DeadJumpers is { Count: > 0 } deadList)
        {
            float baseDx = -0.02f, dy = TroughY + 0.055f;
            for (int i = 0; i < Math.Min(4, deadList.Count); i++)
            {
                var dj = deadList[i];
                float dx = baseDx - i * 0.13f;
                var dPos = new Vector3(dx, dy, Face + 0.036f);
                _static.AddChild(new LowPoly()
                    .Box(dPos, new Vector3(0.028f, 0.085f, 0.014f), new Color(0.46f, 0.36f, 0.28f))
                    .Box(dPos + new Vector3(0, -0.04f, 0.008f), new Vector3(0.075f, 0.028f, 0.004f), new Color(0.84f, 0.72f, 0.56f))
                    .Instance($"DeadJmp_{dj.Id}"));
                Text(_static, $"DEAD #{SwitchRules.NumberName(dj.Port)}", dPos + new Vector3(0, -0.04f, 0.012f), 0.012f, Ink);
                _hots.Add(new Hot(new Rect2(dx - 0.05f, dy - 0.06f, 0.10f, 0.11f), Spot.DeadJumper, i, dj.Id));
            }
        }

        // the street side (SB2): a cable not here yet is a chalk outline with its name and a "?"; one whose tail has come in hangs
        // coiled under its outline until its strips are mounted, the tail dressed in and its pairs punched down; landed, each
        // strip carries its colour band and pairs, a red tag on every pair known to be wet
        var staticWires = new LowPoly();
        foreach (var cab in C.Cables)
        {
            var band = Color.FromHtml(cab.Colour);
            var st = stage[cab.Id];
            for (int t = 0; t < cab.Strips; t++)
            {
                int k = _firstSlot[cab.Id] + t;
                float x = StripX(k);
                if (k >= BaySlots && !thirdBay) continue;   // the third bay's outline says it all
                var outline = new Rect2(x - 0.045f, PairY(10) - 0.05f, 0.09f, PairY(1) + 0.15f - PairY(10));
                if (st is null or LandStage.Coiled)
                {
                    ChalkBox(x - 0.04f, PairY(10) - 0.05f, x + 0.04f, PairY(1) + 0.1f, Face + 0.003f);   // chalked on the ply
                    if (t == 0) Text(_static, cab.Name.ToUpperInvariant() + (st is null ? "?" : ""), new Vector3(x, 0.0f, Face + 0.005f), 0.034f, Chalk, Mathf.Pi / 2);
                    if (st is not null) _hots.Add(new Hot(outline, Spot.Land, t, $"land:{cab.Code}", cab.Id));
                    continue;
                }
                int first = t * 10 + 1, last = Math.Min(cab.Pairs, first + 9);
                Part("frame.strip-10", new Vector3(x, (PairY(1) + PairY(10)) / 2, Face), () => new LowPoly().Box(new Vector3(0, 0, 0.01f), new Vector3(0.07f, 0.8f, 0.02f), StripGrey).Instance());
                _static.AddChild(new LowPoly().Box(new Vector3(x, PairY(1) + 0.105f, Face + 0.012f), new Vector3(0.08f, 0.05f, 0.004f), Paper)
                    .Box(new Vector3(x, PairY(1) + 0.068f, Face + 0.022f), new Vector3(0.07f, 0.018f, 0.004f), band).Instance());
                Text(_static, $"{cab.Code} {first}-{last}", new Vector3(x, PairY(1) + 0.105f, Face + 0.016f), 0.022f, Ink);
                if (t == 0)   // the cable's tag above its first strip (FIT1): its copper, its ohms a kilometre, how far to the street
                {
                    _static.AddChild(new LowPoly().Box(new Vector3(x, PairY(1) + 0.175f, Face + 0.012f), new Vector3(0.078f, 0.075f, 0.003f), new Color(0.98f, 0.95f, 0.78f)).Instance());
                    Text(_static, $"{cab.Gauge:0.0#} mm {cab.Kind}\n{cab.OhmsPerKm} Ω/km\n{cab.LengthM / 1000:0.0} km{(cab.Loaded ? "\nLOADED" : "")}",
                        new Vector3(x, PairY(1) + 0.175f, Face + 0.0145f), 0.0105f, Ink);
                }
                if (st < LandStage.Punched)
                {
                    _hots.Add(new Hot(outline, Spot.Land, t, $"land:{cab.Code}", cab.Id));   // mounted: the tail next, then the pairs
                    continue;
                }
                if (st == LandStage.Punched)
                {
                    Text(_static, "untested", new Vector3(x, PairY(1) + 0.135f, Face + 0.016f), 0.016f, new Color(0.7f, 0.1f, 0.08f));
                    _hots.Add(new Hot(new Rect2(x - 0.045f, PairY(1) + 0.04f, 0.09f, 0.11f), Spot.Land, t, $"land:{cab.Code}", cab.Id));
                }
                for (int n = first; n <= last; n++)
                {
                    var at = PairAt(cab, n);
                    Part("frame.pair", at with { Z = Face + 0.02f }, () => new LowPoly().Box(Vector3.Zero, new Vector3(0.026f, 0.022f, 0.012f), Brass).Instance());
                    Text(_static, $"{n}", at + new Vector3(-0.032f, 0, 0.005f), 0.02f, Chalk);
                    if (SwitchRules.KnownWet(Sim.State, cab, n))   // a red tag on a wet pair
                        _static.AddChild(new LowPoly().Box(at + new Vector3(0.024f, 0.012f, 0.008f), new Vector3(0.016f, 0.022f, 0.003f), new Color(0.85f, 0.1f, 0.08f)).Instance());
                    _hots.Add(new Hot(new Rect2(x - 0.045f, at.Y - 0.039f, 0.09f, 0.078f), Spot.Pair, n, $"pair:{cab.Code}:{n}", cab.Id));
                }
            }
            // the tail: coiled on a hook under its outline until it's dressed in, then running up from the entry to its strip
            if (st is LandStage.Coiled or LandStage.Mounted)
            {
                var c0 = CoilAt(cab);
                var sheath = new Color(band.R * 0.75f, band.G * 0.75f, band.B * 0.75f);
                var tail = Part("frame.cable-tail", c0, () =>
                {
                    var coil = new LowPoly();
                    for (int a = 0; a < 8; a++)
                    {
                        float ang = a * Mathf.Pi / 4, r = 0.042f;
                        coil.Box(new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, 0), new Vector3(0.03f, 0.03f, 0.03f), sheath);
                    }
                    return coil.Box(new Vector3(0.05f, -0.035f, 0.02f), new Vector3(0.05f, 0.03f, 0.003f), Paper).Instance();   // the tag
                });
                if (Props.HasModel("frame.cable-tail")) Paint(tail, "sheath", new StandardMaterial3D { AlbedoColor = sheath, Roughness = 0.6f });
                AddWire(staticWires, EntryAt(cab), c0 + new Vector3(0, -0.04f, 0), band * 0.75f, 0.02f);
                Text(_static, $"{cab.Code} {cab.Pairs} pr", c0 + new Vector3(0.05f, -0.035f, 0.024f), 0.012f, Ink);
                _hots.Add(new Hot(new Rect2(c0.X - 0.06f, c0.Y - 0.06f, 0.12f, 0.1f), Spot.Tail, 0, $"tail:{cab.Code}", cab.Id));
            }
            else if (st >= LandStage.Dressed)
                AddWire(staticWires, EntryAt(cab), new Vector3(StripX(_firstSlot[cab.Id]), PairY(10) - 0.04f, Face + 0.03f), band * 0.75f, 0.01f);
            if (st is not null)   // where it comes up through the shelf
            {
                Part("frame.cable-entry", EntryAt(cab), () => new LowPoly().Box(new Vector3(0, 0.02f, 0), new Vector3(0.04f, 0.006f, 0.04f), Dark).Instance());
            }
        }
        if (staticWires.TriangleCount > 0)
        {
            var tails = staticWires.Instance("CableTails");
            tails.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            _static.AddChild(tails);
        }
        // the jumper's road: rings down the middle, a trough along the bottom
        for (float y = 0.42f; y > TroughY; y -= 0.17f)   // round the jumpers' lanes (Route), the trough is each bay's
            Part("frame.ring", new Vector3(RingX + 0.006f, y, Face), () => new LowPoly().Box(new Vector3(-0.006f, 0, 0.04f), new Vector3(0.05f, 0.012f, 0.05f), Nickel * 0.8f)
                .Box(new Vector3(-0.006f, 0, 0.015f), new Vector3(0.012f, 0.012f, 0.03f), Nickel * 0.8f).Instance());

        // the Board's side: modules of eight numbers (lamp, jack, punch), then the spare circuits
        static Node3D Block(Color c, float w = 0.03f) => new LowPoly().Box(new Vector3(0, 0, 0.01f), new Vector3(w, w, 0.02f), c).Instance();
        for (int m = 0; m <= B.Stage; m++)
        {
            Part("frame.module-8", new Vector3((NumX(0) + NumX(7)) / 2, ModY(m), Face), () => new LowPoly().Box(new Vector3(0, -0.002f, 0.004f), new Vector3(0.75f, 0.098f, 0.008f), ModuleGrey).Instance());
            for (int j = 0; j < 8; j++) Number(m * 8 + j, false);
        }
        if (B.Stage < SwitchRules.MaxStage(B))
        {
            float y = ModY(B.Stage + 1);
            ChalkBox(NumX(0) - 0.05f, y - 0.05f, NumX(7) + 0.05f, y + 0.05f, Face + 0.003f);
            Text(_static, B.ModuleBoxes > 0 ? "next module" : $"next module  (Sol's, ${SwitchRules.PanelPrice})", new Vector3((NumX(0) + NumX(7)) / 2, y, Face + 0.005f), 0.034f, Chalk);
            _hots.Add(new Hot(new Rect2(NumX(0) - 0.05f, y - 0.05f, NumX(7) - NumX(0) + 0.1f, 0.1f), Spot.Panel, 0, "panel"));
        }
        foreach (int port in SwitchRules.SparePorts) Number(port, true);
        Text(_static, "DON'T", new Vector3(NumX(2) + 0.01f, SpareY, Face + 0.005f), 0.04f, Chalk);   // chalked by the spares (THE_FRAME §9)

        void Number(int port, bool spare)
        {
            var jack = Part("switch.port", PortAt(port) with { Z = Face }, () => Block(spare ? Nickel : Brass * 0.6f, 0.024f));
            if (spare) Paint(jack, "collar", new StandardMaterial3D { AlbedoColor = Nickel, Metallic = 0.6f, Roughness = 0.35f });
            Part("frame.punch", PunchAt(port) with { Z = Face }, () => Block(Brass, 0.018f));
            Text(_static, PortName(port), PortAt(port) + new Vector3(-0.03f, 0.03f, -0.01f), 0.02f, spare ? Dark : Chalk);
            var mat = new StandardMaterial3D { AlbedoColor = Colors.Black, EmissionEnabled = true, Emission = Colors.Black, EmissionEnergyMultiplier = 2 };
            _lamps[port] = mat;
            var lamp = Part("switch.port-lamp", (PortAt(port) with { Z = Face }) + new Vector3(0, 0.031f, 0), () => Block(Colors.Black, 0.024f));
            lamp.Scale = Vector3.One * 0.7f;
            if (Props.HasModel("switch.port-lamp")) Paint(lamp, "lens", mat); else PaintAll(lamp, mat);
            var at = NumAt(port);
            _hots.Add(new Hot(new Rect2(at.X - 0.046f, at.Y - 0.0535f, 0.092f, 0.107f), Spot.Port, port, $"port:{port}"));
        }

        // the job clip at the top, between the sides: the front card hangs in it (drawn in Sync), a red flag stands up while any waits
        Part("frame.job-clip", CardAt + new Vector3(0, 0.085f, 0), () => new LowPoly().Box(Vector3.Zero, new Vector3(0.08f, 0.025f, 0.02f), Nickel * 0.7f).Instance());
        _flag = Part("frame.flag", CardAt + new Vector3(0.12f, 0.03f, 0), () => new LowPoly().Box(new Vector3(0, 0.035f, 0), new Vector3(0.006f, 0.07f, 0.006f), Nickel)   // hinged at its foot
            .Box(new Vector3(0.025f, 0.056f, 0), new Vector3(0.05f, 0.032f, 0.004f), new Color(0.8f, 0.12f, 0.1f)).Instance());
        _hots.Add(new Hot(new Rect2(CardAt.X - 0.16f, CardAt.Y - 0.08f, 0.32f, 0.16f), Spot.Card, 0, "card"));

        // the shelf: tone probe, test set, the reel of jumper wire, the test switch
        Part("frame.shelf", new Vector3(-0.03f, -0.64f, 0.1f), () => new LowPoly().Box(Vector3.Zero, new Vector3(1.74f, 0.04f, 0.22f), Ply * 0.85f).Instance());
        Part("tool.tone-probe", ProbeRest, () => new LowPoly().Box(Vector3.Zero, new Vector3(0.2f, 0.045f, 0.045f), new Color(0.95f, 0.8f, 0.15f)).Box(new Vector3(0.12f, 0, 0), new Vector3(0.05f, 0.018f, 0.018f), new Color(0.7f, 0.7f, 0.72f)).Instance());
        Part("tool.test-set", TestRest, () => new LowPoly().Box(Vector3.Zero, new Vector3(0.2f, 0.065f, 0.065f), new Color(0.1f, 0.1f, 0.11f)).Instance());
        Part("frame.reel", new Vector3(HookAt.X, HookAt.Y, 0.1f), () => new LowPoly().Box(Vector3.Zero, new Vector3(0.03f, 0.1f, 0.1f), Ply * 0.6f)
            .Box(new Vector3(0, 0, 0), new Vector3(0.05f, 0.075f, 0.075f), new Color(0.8f, 0.15f, 0.12f)).Box(new Vector3(0.008f, 0, 0), new Vector3(0.052f, 0.06f, 0.06f), new Color(0.9f, 0.9f, 0.88f)).Instance());
        var sw = Part("switch.throw-switch", new Vector3(SwitchAt.X, SwitchAt.Y, Face), () => new LowPoly().Box(new Vector3(0, 0, 0.02f), new Vector3(0.15f, 0.19f, 0.03f), new Color(0.15f, 0.15f, 0.16f)).Box(new Vector3(0, 0.05f, 0.07f), new Vector3(0.03f, 0.15f, 0.09f), Brass).Instance());
        _blade = Props.Parts(sw, "blade").FirstOrDefault();
        // what lives where, pencilled on the shelf's front edge (above it, the trough would hide them)
        Text(_static, "probe", new Vector3(ProbeAt.X, ShelfEdgeY, ShelfEdgeZ), 0.02f, Dark); Text(_static, "test set", new Vector3(TestAt.X, ShelfEdgeY, ShelfEdgeZ), 0.02f, Dark);
        Text(_static, "jumper wire", new Vector3(HookAt.X, ShelfEdgeY, ShelfEdgeZ), 0.02f, Dark);
        Text(_static, "TEST", new Vector3(SwitchAt.X, SwitchAt.Y - 0.07f, Face + 0.04f), 0.03f, Paper);
        _hots.Add(new Hot(new Rect2(ProbeAt.X - 0.12f, ProbeAt.Y - 0.05f, 0.26f, 0.12f), Spot.Probe, 0, "probe"));
        _hots.Add(new Hot(new Rect2(TestAt.X - 0.11f, TestAt.Y - 0.05f, 0.22f, 0.13f), Spot.TestSet, 0, "testset"));
        _hots.Add(new Hot(new Rect2(HookAt.X - 0.09f, HookAt.Y - 0.07f, 0.18f, 0.16f), Spot.Hook, 0, "hook"));
        _hots.Add(new Hot(new Rect2(SwitchAt.X - 0.09f, SwitchAt.Y - 0.11f, 0.18f, 0.24f), Spot.Switch, 0, "switch"));
        // the cords' shelf under the line rack (EV1): a plank with a hole per slot, its line's number pencilled below
        _shelfShape.Position = new Vector3(RackAt.X, ShelfY + 0.01f, 0.07f);
        Part("sw.cord-shelf", new Vector3(RackAt.X, ShelfY - 0.0125f, 0.08f), () => new LowPoly().Box(Vector3.Zero, new Vector3(0.6f, 0.025f, 0.12f), Ply * 0.8f)
            .Box(new Vector3(0, -0.05f, -0.055f), new Vector3(0.6f, 0.08f, 0.012f), Ply * 0.7f).Instance());
        for (int line = 0; line < CordSlots; line++)
        {
            Text(_static, $"{line + 1}", HoleAt(line) + new Vector3(0, -0.04f, -0.035f), 0.022f, Dark);
            _hots.Add(new Hot(new Rect2(HoleAt(line).X - 0.0225f, ShelfY - 0.12f, 0.045f, 0.22f), Spot.Cord, line, $"cord:{line}"));
        }
        // the bell on the frame's top edge (EV1): rings while a caller waits
        _bell = Part("sw.bell", new Vector3(0.8f, 0.64f, Face + 0.03f), () => new LowPoly().Box(new Vector3(0, -0.01f, -0.015f), new Vector3(0.1f, 0.02f, 0.02f), Brass * 0.7f)
            .Box(new Vector3(0, 0.02f, 0), new Vector3(0.07f, 0.05f, 0.05f), Brass).Instance());
        _sig = "";
    }

    /// <summary>The front card in the clip: the first customer waiting for a jumper.</summary>
    private BoardPosition? Front => B.Positions.FirstOrDefault(p => p.Jumper < 0 && SwitchRules.Who(Sim.State, p) is { Live: true, Installed: false });

    /// <summary>Catch the object up with the sim: the card, the wires and the lamps.</summary>
    public void Sync()
    {
        var s = Sim.State;
        if (_builtKey != Key()) BuildStatic();
        string sig = string.Join("|", B.Positions.Select(p => $"{p.CustomerId},{p.AssignedPort},{p.TagRead},{p.Jumper},{p.JumperPair},{p.HotWired},{p.Loose},{SwitchRules.IsLive(s, p)},{B.PairMoves.GetValueOrDefault(p.CustomerId)}"))
                     + $"#{EveningBoard.Lines(s)}:{_cordLine}:" + string.Join(",", s.Evening.Cords.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}={kv.Value}"));
        if (sig != _sig)
        {
            _sig = sig;
            ClearChildren(_dynamic);
            var wires = new LowPoly();
            for (int row = 0; row < B.Positions.Count; row++)
            {
                var p = B.Positions[row];
                if (p.Jumper < 0 || StreetEndOf(p) is not { } from) continue;
                var col = WireColours[row % WireColours.Length];
                var to = PunchAt(p.Jumper) + (p.Loose ? new Vector3(-0.03f, -0.05f, 0.04f) : Vector3.Zero);   // a loose jumper hangs off its terminal
                if (p.HotWired) AddWire(wires, from, to, col, 0.1f);   // hurried: straight across the face, no rings
                else AddPath(wires, Route(from, to, row), col);
            }
            DrawCard();
            DrawCords(wires);
            if (wires.TriangleCount > 0)
            {
                var wireMesh = wires.Instance("Wires");
                wireMesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                _dynamic.AddChild(wireMesh);
            }
        }
        UpdateLamps();
        if (_blade is not null) _blade.Rotation = new Vector3(_flash > 0 ? 1.15f : 0, 0, 0);   // the knife swings out while the lines are tried
    }

    /// <summary>
    /// A dressed jumper's road: out of the pair to the strip's gutter, down to the trough, along to the rings, up to the
    /// number's module, along its bottom lip (under the jacks, not across them) and up into its terminal.
    /// </summary>
    private static List<Vector3> Route(Vector3 from, Vector3 to, int lane)
    {
        float off = lane % 10 * 0.004f, z = Face + 0.032f;
        float gx = from.X + 0.035f + off * 0.3f, ty = TroughY - 0.022f + off * 0.5f, rx = RingX - 0.012f + off, ly = to.Y - 0.014f - off * 0.25f;
        return new() { from, new(gx, from.Y, z), new(gx, ty, z), new(rx, ty, z), new(rx, ly, z), new(to.X, ly, z), to };
    }

    private static void AddPath(LowPoly lp, List<Vector3> pts, Color col)
    {
        for (int i = 1; i < pts.Count; i++) AddWire(lp, pts[i - 1], pts[i], col, 0.004f);
    }

    /// <summary>The front card in the clip: who, their street, their pair (or "?") and their number, with the cable's colour band.</summary>
    private void DrawCard()
    {
        var s = Sim.State;
        int waiting = B.Positions.Count(p => p.Jumper < 0 && SwitchRules.Who(s, p) is { Live: true, Installed: false });
        if (_flag is not null) _flag.Rotation = new Vector3(0, 0, waiting > 0 ? 0 : -1.4f);   // the flag lies down when nothing waits
        if (Front is not { } f) return;
        var cust = SwitchRules.Who(s, f);
        var at = SwitchRules.PairOf(s, C, cust);
        var band = at is { } a0 ? Color.FromHtml(a0.Cable.Colour) : Colors.Gray;
        _dynamic.AddChild(new LowPoly().Box(CardAt, new Vector3(0.3f, 0.15f, 0.004f), Paper).Box(CardAt + new Vector3(-0.14f, 0, 0.003f), new Vector3(0.02f, 0.15f, 0.004f), band).Instance());
        string pair = at is { } a ? $"{a.Cable.Code} {(f.TagRead ? a.Pair.ToString() : "?")}" : "?";
        if (at is { } a1 && !SwitchRules.IsLanded(s, a1.Cable)) pair += " (not landed)";
        else if (at is { } a2 && f.TagRead && SwitchRules.KnownWet(s, a2.Cable, a2.Pair)) pair += " WET";
        else if (B.PairMoves.ContainsKey(f.CustomerId)) pair += " (spare)";
        string name = cust?.Name ?? "?";
        if (name.Length > 20) name = name[..20];
        Text(_dynamic, name.ToUpperInvariant(), CardAt + new Vector3(0.01f, 0.045f, 0.004f), 0.026f, Ink);
        Text(_dynamic, at?.Cable.Name ?? "", CardAt + new Vector3(0.01f, 0.01f, 0.004f), 0.022f, Ink);
        Text(_dynamic, $"{pair}  →  No. {PortName(f.AssignedPort)}", CardAt + new Vector3(0.01f, -0.035f, 0.004f), 0.034f, Ink);
        if (waiting > 1) Text(_dynamic, $"+{waiting - 1} more", CardAt + new Vector3(0.11f, -0.065f, 0.004f), 0.016f, Ink);
    }
    private readonly Dictionary<Color, StandardMaterial3D> _sleeves = new();

    /// <summary>A jumper's end in the wire's colour (the plug model's "sleeve" and "boot" are painted).</summary>
    private Node3D Plug(Color col)
    {
        var plug = Props.Make("switch.jumper-plug", () => new LowPoly().Box(Vector3.Zero, new Vector3(0.03f, 0.03f, 0.03f), col).Instance());
        if (!_sleeves.TryGetValue(col, out var mat)) _sleeves[col] = mat = new StandardMaterial3D { AlbedoColor = col, Roughness = 0.7f };
        Paint(plug, "sleeve", mat); Paint(plug, "boot", mat);
        return plug;
    }

    public override void _Process(double delta)
    {
        if (_flash > 0) { _flash -= delta; Sync(); }
        else if (_inRoom) UpdateLamps();
        // the bell rings while a caller waits on an evening that's yours to answer (EV1); its hammer is a blur
        bool ringing = EveningBoard.Ringing(Sim.State);
        double now = Time.GetTicksMsec() / 1000.0;
        if (ringing && now - _bellAt > BellEvery) { _bellAt = now; Sfx.Play("sw.bell", _bell?.GlobalPosition ?? GlobalPosition); }
        if (_bell is not null) _bell.Rotation = ringing && now - _bellAt < 0.6 ? new Vector3(0, 0, Mathf.Sin((float)now * 90f) * 0.05f) : Vector3.Zero;
    }

    /// <summary>Seconds between the bell's bursts while somebody's ringing.</summary>
    public const double BellEvery = 3.0;

    /// <summary>
    /// The number lamps, every frame while in the room: a caller ringing flashes, a call through burns, a call hung up with the cord still in
    /// flickers (EV1); otherwise a live line glows dim, bright while it's on the Board (the overnight rules), and a tested
    /// number shows green or red; one being mended sparks. The throw's crossed lines blink red.
    /// </summary>
    private void UpdateLamps()
    {
        var s = Sim.State;
        bool tonight = EveningBoard.Tonight(s) is not null;
        var onLine = tonight ? null : OnLineNow();
        double now = Time.GetTicksMsec() / 1000.0;
        bool blink = (int)(_flash * 6) % 2 == 0, flash = (int)(now * 4) % 2 == 0, flicker = (int)(now * 13) % 3 != 0 && (int)(now * 5) % 4 != 1;
        var amber = new Color(1f, 0.72f, 0.18f);
        _portMap.Clear();
        foreach (var p in s.Switch.Positions)
            if (p.Jumper >= 0) _portMap[p.Jumper] = p;
        foreach (var (port, mat) in _lamps)
        {
            _portMap.TryGetValue(port, out var on);
            Color col = new(0.05f, 0.05f, 0.05f); bool lit = false;
            var lamp = on is not null && tonight ? EveningBoard.LampOf(s, on.CustomerId) : Lamp.Off;
            if (port == _mendPort && now - _mendSeen < 0.2) { col = new Color(1f, 0.95f, 0.8f); lit = (int)(now * 17) % 2 == 0; }
            else if (port == s.Switch.BlownLampPort) { col = new Color(0.06f, 0.05f, 0.05f); lit = false; }   // SB5: blown bulb stays dead dark until replaced
            else if (on is not null && _lastThrow.TryGetValue(on.CustomerId, out var r) && r == ThrowResult.Crossed && _flash > 0) { col = new Color(1f, 0.1f, 0.1f); lit = blink; }
            else if (lamp == Lamp.Ringing) { col = amber; lit = flash; if (!lit) col *= 0.35f; }
            else if (lamp == Lamp.Through) { col = amber; lit = true; }
            else if (lamp == Lamp.HungUp) { col = amber * 0.8f; lit = flicker; if (!lit) col *= 0.4f; }
            else if (on is not null && SwitchRules.IsLive(s, on)) { col = amber; lit = onLine?.Contains(on.CustomerId) == true; if (!lit) col *= 0.45f; }
            else if (SwitchRules.KnownGood(s, port) is { } good) col = good ? new Color(0.1f, 0.4f, 0.15f) : new Color(0.75f, 0.08f, 0.06f);
            mat.AlbedoColor = col; mat.Emission = lit ? col : Colors.Black;
        }
    }

    /// <summary>
    /// Each fitted line's cord (EV1): standing in its hole on the shelf, or plugged into a subscriber's number with the cord
    /// running back to its hole. The one in your hand is drawn by <see cref="DrawHand"/>.
    /// </summary>
    private void DrawCords(LowPoly wires)
    {
        var s = Sim.State;
        for (int line = 0; line < Math.Min(EveningBoard.Lines(s), CordSlots); line++)
        {
            if (_hand == Hand.Cord && _cordLine == line) continue;
            var col = CordColour(line);
            var plug = Plug(col);
            if (s.Evening.Cords.TryGetValue(line, out var who) && SwitchRules.Pos(s, who) is { Jumper: >= 0 } p)
            {
                plug.Position = CordPlugAt(p.Jumper);
                _dynamic.AddChild(plug);
                AddWire(wires, HoleAt(line), plug.Position + new Vector3(0, 0, 0.016f), col, 0.12f);
            }
            else
            {
                plug.Position = HoleAt(line) + new Vector3(0, 0.025f, 0);
                plug.Rotation = new Vector3(-Mathf.Pi / 2, 0, 0);   // standing in its hole, tip up
                _dynamic.AddChild(plug);
            }
        }
    }

    /// <summary>Append a sagging square-section wire (8 segments) into a single shared <see cref="LowPoly"/> mesh.</summary>
    private static void AddWire(LowPoly lp, Vector3 from, Vector3 to, Color col, float sag)
    {
        const float half = 0.006f;
        var prev = from;
        for (int k = 1; k <= 8; k++)
        {
            float t = k / 8f, bow = Mathf.Sin(t * Mathf.Pi);
            var pt = from.Lerp(to, t) + new Vector3(0, -sag * bow, sag * 1.1f * bow);
            var d = pt - prev; float len = d.Length();
            if (len < 1e-4f) continue;
            var z = d / len;
            var x = (Mathf.Abs(z.Y) > 0.95f ? Vector3.Right : Vector3.Up).Cross(z).Normalized();
            var y = z.Cross(x);
            var a = prev - z * 0.002f; var b = pt + z * 0.002f;
            var hx = x * half; var hy = y * half;
            var a0 = a - hx - hy; var a1 = a + hx - hy; var a2 = a + hx + hy; var a3 = a - hx + hy;
            var b0 = b - hx - hy; var b1 = b + hx - hy; var b2 = b + hx + hy; var b3 = b - hx + hy;
            lp.Quad(a0, a1, b1, b0, col * 0.78f, -y);
            lp.Quad(a1, a2, b2, b1, col * 0.88f, x);
            lp.Quad(a2, a3, b3, b2, col * 1.04f, y);
            lp.Quad(a3, a0, b0, b3, col * 0.92f, -x);
            prev = pt;
        }
    }

    // ---- using it: the crosshair is the hand (IW2) -------------------------------------------------
    /// <summary>
    /// Each frame: where the centre of <paramref name="cam"/>'s view meets the frame, whether the crosshair is on it
    /// (<paramref name="focused"/>: the frame is what the look ray found), and where the player stands. Lights the spot under
    /// the crosshair, keeps what's in your hand drawn (on the frame, or in front of you when you look away), and puts it all
    /// back on the shelf if you walk off.
    /// </summary>
    public void Aim(Camera3D cam, bool focused, Vector3 standing)
    {
        float distSq = (standing - GlobalPosition).LengthSquared();
        _inRoom = distSq < 100f;
        _near = distSq < NearM * NearM;
        if (_hand != Hand.Empty && distSq > LetGoM * LetGoM) { EmptyHand(); return; }
        if (!_inRoom && !focused && _hand == Hand.Empty)
        {
            if (_hoverMark.Visible) _hoverMark.Visible = false;
            if (_cueMark.Visible) _cueMark.Visible = false;
            HoverText = "";
            return;
        }
        if (focused && !_aimed) Tip("switch");
        _aimed = focused;
        var inv = GlobalTransform.AffineInverse();
        var o = inv * cam.GlobalPosition;
        var d = inv.Basis * -cam.GlobalBasis.Z;
        Vector3? hit = Mathf.Abs(d.Z) > 1e-5f && (Face - o.Z) / d.Z is > 0 and < 3f and var t ? o + d * t : null;
        _hover = focused && hit is { } h ? _hots.FirstOrDefault(x => x.Area.HasPoint(new Vector2(h.X, h.Y))) : null;
        if (hit is { } on && focused) { _at = new Vector2(on.X, on.Y); _heldAt = null; }
        else _heldAt = cam.GlobalTransform * new Vector3(0.16f, -0.17f, -0.42f);   // looking away: it's in your hand, low and to the right
        _needleOhms = -1;
        HoverText = _hover is not null ? Describe(_hover) : HandText();
        if (_needle is not null && IsInstanceValid(_needle))   // the test set's needle swings to the loop's ohms (FIT1)
        {
            float want = _needleOhms < 0 ? -0.9f : Mathf.Lerp(-0.9f, 0.9f, Mathf.Clamp(_needleOhms / NeedleFullOhms, 0, 1));
            _needle.Rotation = new Vector3(0, 0, Mathf.Lerp(_needle.Rotation.Z, -want, 0.2f));
        }
        if (_hover is { } hv)
        {
            var c = hv.Area.GetCenter();
            _hoverMark.Position = new Vector3(c.X, c.Y, Face + 0.036f);
            _hoverMark.Scale = new Vector3(hv.Area.Size.X, hv.Area.Size.Y, 1);
        }
        _hoverMark.Visible = _hover is not null;
        UpdateCue();
        var drawAt = _heldAt is { } w ? ToLocal(w) : new Vector3(_at.X, _at.Y, 0.16f);
        if (drawAt.DistanceSquaredTo(_drawnAt) > 1e-6f) { _drawnAt = drawAt; DrawHand(); }
    }

    /// <summary>The first few connections are taught by the things: with a jumper in hand the card's pair glows, then its number.</summary>
    private bool Teaching => B.Positions.Count(p => p.EverLive) < TaughtConnections;

    private void UpdateCue()
    {
        Vector3? at = null;
        if (_hand == Hand.Wire && Teaching)
        {
            if (_wireFrom is null && Front is { TagRead: true } f && PairOf(f) is { } pa) at = pa;
            else if (_wireFrom is not null && SwitchRules.Pos(Sim.State, _wireFrom) is { } w) at = PortAt(NumberFor(w));
        }
        _cueMark.Visible = at is not null;
        if (at is not { } a) return;
        _cueMark.Position = new Vector3(a.X, a.Y, Face + 0.045f);
        _cueMark.Scale = new Vector3(0.08f, 0.075f, 1) * (1f + 0.12f * Mathf.Sin((float)Time.GetTicksMsec() / 180f));
    }

    /// <summary>The number a customer's jumper should go to: theirs, or a free spare when theirs tested dead.</summary>
    private int NumberFor(BoardPosition p) =>
        SwitchRules.KnownGood(Sim.State, p.AssignedPort) == false && SwitchRules.SparePorts.FirstOrDefault(i => SwitchRules.OnPort(Sim.State, i) is null, -1) is var spare and >= 0
            ? spare : p.AssignedPort;

    /// <summary>E or a click with the crosshair on the frame: do what the spot under it says.</summary>
    public void Press()
    {
        if (_hover is null) return;
        Click(_hover);
        Sync();
        HoverText = Describe(_hover);
        _drawnAt = new Vector3(99, 99, 99);
        DrawHand();
    }

    /// <summary>Whatever you took from the frame goes back on the shelf (a sleep, walking off, picking up something else).</summary>
    public void EmptyHand()
    {
        if (_hand == Hand.Empty) return;
        Sfx.Play("kit.putdown", ToGlobal(new Vector3(HookAt.X, HookAt.Y, Face)), db: -8);
        bool cord = _hand == Hand.Cord;
        _hand = Hand.Empty; _wireFrom = null; _cordLine = -1; _tailCable = null; HoverText = "";
        _cueMark.Visible = false;
        DrawHand();
        if (cord) Sync();
    }

    /// <summary>Where a named spot ("hook", "switch", "pair:CL:7", "port:3", "card") is in the world: to turn the crosshair onto it (the bot, checks, pictures).</summary>
    public Vector3 WorldPointFor(string key)
    {
        if (_builtKey != Key()) BuildStatic();
        var c = _hots.First(h => h.Key == key).Area.GetCenter();
        return ToGlobal(new Vector3(c.X, c.Y, Face));
    }

    /// <summary>The spot key of a customer's pair on the street side ("pair:CL:7"), or "" if they have none.</summary>
    public string PairKey(string customerId) =>
        SwitchRules.PairOf(Sim.State, C, Sim.State.Customers.FirstOrDefault(c => c.Id == customerId)) is { } at ? $"pair:{at.Cable.Code}:{at.Pair}" : "";

    /// <summary>A dead number with nobody on it, under the crosshair with nothing in your hand: hold E to mend it.</summary>
    private int MendTarget() =>
        _hand == Hand.Empty && _hover is { Kind: Spot.Port, Index: var p } && !SwitchRules.IsSpare(B, p) && SwitchRules.KnownGood(Sim.State, p) == false && SwitchRules.OnPort(Sim.State, p) is null ? p : -1;

    /// <summary>
    /// The held job under the crosshair, if any (HO1: the clock waits while you hold, its minutes pass when done): mend a dead
    /// number; mount a cable's strip or punch its pairs down; the test set along a landed cable; move a customer off a red-tagged
    /// pair; fit a module box carried in from the van.
    /// </summary>
    private (int Minutes, Func<bool> Do, string Sound)? HoldJob()
    {
        var s = Sim.State;
        if (MendTarget() is var m and >= 0) return (SwitchRules.MendMinutes, () =>
        {
            bool ok = SwitchRules.Mend(s, m);
            if (ok)
            {
                var at = ToGlobal(PortAt(m));
                Juice.Sparks(at, GlobalBasis.Z, 18, new Color(0.68f, 0.94f, 1.0f), big: true);
                Juice.ArcFlash(at + GlobalBasis.Z * 0.08f, new Color(0.65f, 0.92f, 1.0f), 4.2f, 0.24f, 4.5f);
                Juice.RingPulse(at + GlobalBasis.Z * 0.04f, new Color(0.28f, 0.96f, 0.56f), 0.32f, 0.4f, GlobalBasis.Z);
                Juice.PunchShake(0.055f, 0.14f);
                Sfx.Play("fault.mend.success", at);
            }
            return ok;
        }, "sw.test.ok");
        switch (_hover)
        {
            case { Kind: Spot.Land, Cable: var id } when C.Cable(id) is { } k && SwitchRules.Stage(s, k) is { } st:
                if (_hand == Hand.Empty && st is LandStage.Coiled or LandStage.Dressed) return (SwitchRules.LandMinutes(k, st), () => SwitchRules.LandStep(s, C, id), "tool.screw");
                if (_hand == Hand.TestSet && st == LandStage.Punched) return (SwitchRules.TestPairsMinutes, () => SwitchRules.TestPairs(s, C, id), "sw.test.ok");
                break;
            case { Kind: Spot.Pair, Cable: var id, Index: var pair } when _hand == Hand.Empty && C.Cable(id) is { } k
                && SwitchRules.OnPair(s, C, id, pair) is { } o && !SwitchRules.IsLive(s, o) && SwitchRules.KnownWet(s, k, pair) && SwitchRules.SparePair(s, C, k) >= 0:
                string who = o.CustomerId;
                return (SwitchRules.PairChangeMinutes, () => SwitchRules.PairChange(s, C, who), "sw.jumper.in");
            case { Kind: Spot.Panel } when B.ModuleBoxes > 0 && (KitHere() & SwitchRules.ModuleNeeds) != 0:
                return (SwitchRules.ModuleFitMinutes, () =>
                {
                    bool ok = SwitchRules.FitModuleBox(s, KitHere());
                    if (ok)
                    {
                        UsedModuleBox?.Invoke();
                        var at = GlobalPosition + GlobalBasis.Z * 0.15f;
                        Juice.Sparks(at, GlobalBasis.Z, 22, new Color(1.0f, 0.86f, 0.42f), big: true);
                        Juice.ArcFlash(at, new Color(1.0f, 0.86f, 0.42f), 5.0f, 0.3f, 6.5f);
                        Juice.RingPulse(at, new Color(0.24f, 0.94f, 0.82f), 1.35f, 0.6f, GlobalBasis.Z);
                        Juice.PopScale(_static, 1.06f, 0.28f);
                        Juice.PunchShake(0.09f, 0.22f);
                        Sfx.Play("build.complete.pop", at);
                    }
                    return ok;
                }, "tool.screw");
        }
        return null;
    }

    /// <summary>R with a jumper in hand on a waiting pair: hurry it straight across to that pair's number.</summary>
    private string? HurryPrompt() =>
        _hand == Hand.Wire && _wireFrom is null && _hover is { Kind: Spot.Pair } h && SwitchRules.OnPair(Sim.State, C, h.Cable, h.Index) is { Jumper: < 0 } o && !SwitchRules.IsLive(Sim.State, o)
            ? "R: hurry it straight across to its number (quick, no rings, no test: trouble later)" : null;

    private void Hurry()
    {
        if (HurryPrompt() is null || _hover is not { } h || SwitchRules.OnPair(Sim.State, C, h.Cable, h.Index) is not { } o) return;
        if (SwitchRules.HotWire(Sim.State, o.CustomerId, -1, C))
        {
            var at = SpotAt(h);
            Sfx.Play("sw.jumper.in", at, pitch: 0.85f);
            Sfx.Play("fault.short.arc", at, db: -4);
            Juice.Sparks(at, GlobalBasis.Z, 18, new Color(1.0f, 0.82f, 0.32f), big: true);
            Juice.ArcFlash(at + GlobalBasis.Z * 0.08f, new Color(0.75f, 0.90f, 1.0f), 4.6f, 0.22f, 5.0f);
            Juice.PunchShake(0.065f, 0.16f);
            _hand = Hand.Empty; _wireFrom = null;
            Tip("hotwire");
        }
        Sync();
        _drawnAt = new Vector3(99, 99, 99);
        DrawHand();
    }

    private void Click(Hot hot)
    {
        var s = Sim.State;
        var at = SpotAt(hot);
        void EmptyHandOn(BoardPosition p)
        {
            if (p.Loose) { if (SwitchRules.Reseat(s, p.CustomerId)) { Sfx.Play("sw.jumper.in", at); Tip("reseat"); } }
            else if (p.Jumper >= 0) { Sfx.Play("sw.jumper.out", at); if (SwitchRules.Pull(s, p.CustomerId) is not null) Tip("pulled"); }
        }
        // a tool off the shelf, or put back (one thing in your hands: paper or kit is put down first)
        void Take(Hand tool) { bool taking = _hand != tool; if (taking) MakeRoom?.Invoke(); _hand = taking ? tool : Hand.Empty; _wireFrom = null; _cordLine = -1; Sfx.Play(taking ? "kit.pickup" : "kit.putdown", at, db: -6); }
        // a cord out of a number: back on the shelf, its line free (pulled mid-call, the caller is cut off)
        void PullCord(int line)
        {
            bool talking = EveningBoard.OnLine(s, line) is not null;
            if (EveningBoard.Pull(s, line) is null) return;
            Sfx.Play("sw.jumper.out", at);
            Tip(talking ? "cutoff" : "cordpull");
        }
        // a held job done (the hold ran its course): do it, and its minutes pass
        if (HoldJob() is { } job)
        {
            bool landing = hot.Kind == Spot.Land && C.Cable(hot.Cable) is { } lk && SwitchRules.Stage(s, lk) == LandStage.Dressed;
            if (job.Do()) { Worked?.Invoke(job.Minutes); Sfx.Play(job.Sound, at); _mendPort = -1; }
            Tip(hot.Kind switch { Spot.Port => "mend", Spot.Pair => "w.spare", Spot.Panel => "module", _ => landing ? "landed" : "tail" });
            return;
        }
        switch (hot.Kind)
        {
            case Spot.Tail:
            case Spot.Land when C.Cable(hot.Cable) is { } tk && SwitchRules.Stage(s, tk) == LandStage.Mounted:
                // the tail: take it off its hook, then touch its strip to dress it in
                if (_hand == Hand.Tail && _tailCable == hot.Cable && hot.Kind == Spot.Land)
                {
                    if (SwitchRules.LandStep(s, C, hot.Cable)) { Worked?.Invoke(SwitchRules.LandMinutes(C.Cable(hot.Cable)!, LandStage.Mounted)); Sfx.Play("tool.screw", at); }
                    _hand = Hand.Empty; _tailCable = null;
                }
                else if (_hand == Hand.Tail && _tailCable == hot.Cable) { _hand = Hand.Empty; _tailCable = null; Sfx.Play("kit.putdown", at, db: -8); }
                else if (C.Cable(hot.Cable) is { } ck && SwitchRules.Stage(s, ck) == LandStage.Mounted) { MakeRoom?.Invoke(); _hand = Hand.Tail; _tailCable = hot.Cable; _wireFrom = null; Sfx.Play("kit.pickup", at, db: -6); }
                else Tip("tail");
                break;
            case Spot.Land: Tip(SwitchRules.Stage(s, C.Cable(hot.Cable)!) == LandStage.Punched ? "landed" : "tail"); break;
            case Spot.Probe: Take(Hand.Probe); break;
            case Spot.TestSet: Take(Hand.TestSet); break;
            case Spot.Hook: Take(Hand.Wire); break;
            case Spot.Card: break;
            case Spot.Pair:
                var owner = SwitchRules.OnPair(s, C, hot.Cable, hot.Index);
                if (_hand == Hand.Empty && SwitchRules.StrayOn(s, C, hot.Cable, hot.Index) is { } stray) { Sfx.Play("sw.jumper.out", at); SwitchRules.Pull(s, stray.CustomerId); Tip("stray"); }
                else if (_hand == Hand.Probe) Probe(hot, at);
                else if (_hand == Hand.TestSet && owner is not null && StreetFaults.IsDead(s, C, SwitchRules.Who(s, owner)))
                {
                    Sfx.Play("sw.test.bad", at);
                    if (StreetFaults.TestAtFrame(s)) Tip("streetfault");
                }
                else if (_hand == Hand.Wire && _wireFrom is null)
                {
                    if (owner is null) Sfx.Play("ui.error", at, db: -12);   // nobody's line is on this pair: nothing to punch it to
                    else { _wireFrom = owner.CustomerId; Sfx.Play("sw.jumper.in", at, db: -4); }
                }
                else if (_hand == Hand.Empty && owner is not null) EmptyHandOn(owner);
                break;
            case Spot.Cord when hot.Index < EveningBoard.Lines(s):
                if (_hand == Hand.Cord && _cordLine == hot.Index) { _hand = Hand.Empty; _cordLine = -1; Sfx.Play("kit.putdown", at, db: -8); }
                else if (EveningBoard.CordIn(s, hot.Index)) { if (_hand == Hand.Empty) PullCord(hot.Index); }
                else { MakeRoom?.Invoke(); _hand = Hand.Cord; _cordLine = hot.Index; _wireFrom = null; Sfx.Play("sw.jumper.out", at, db: -6); }
                break;
            case Spot.Port when _hand == Hand.Cord:
                if (SwitchRules.OnPort(s, hot.Index) is not { } caller || !SwitchRules.IsLive(s, caller)) { Sfx.Play("ui.error", at, db: -10); break; }
                var put = EveningBoard.Answer(s, _cordLine, caller.CustomerId);
                if (put is PlugResult.Through or PlugResult.Quiet)
                {
                    Sfx.Play("sw.jumper.in", at);
                    Tip(put == PlugResult.Through ? "through" : "quietport");
                    if (put == PlugResult.Through) OnCallerThrough?.Invoke(EveningBoard.CallSnippet(s, Sim.Content, caller.CustomerId));
                    _hand = Hand.Empty; _cordLine = -1;
                }
                else Sfx.Play("ui.error", at, db: -10);
                break;
            case Spot.Port when _hand == Hand.Empty && SwitchRules.OnPort(s, hot.Index) is { } corded && EveningBoard.LineIn(s, corded.CustomerId) is var inPort and >= 0:
                PullCord(inPort);
                break;
            case Spot.Port when _hand == Hand.Empty && SwitchRules.OnPort(s, hot.Index) is { } bell && EveningBoard.LampOf(s, bell.CustomerId) == Lamp.Ringing:
                break;   // a ringing number wants a cord, not its jumper pulled
            case Spot.Port:
                if (_hand == Hand.Empty && s.Switch.BlownLampPort == hot.Index && SwitchRules.ReplaceLamp(s, hot.Index))
                {
                    Sfx.Play("tool.clip", at);
                    Juice.Sparks(at, GlobalBasis.Z, 12, new Color(1.0f, 0.92f, 0.52f), big: false);
                    Juice.ArcFlash(at + GlobalBasis.Z * 0.06f, new Color(1.0f, 0.85f, 0.35f), 3.6f, 0.2f, 3.8f);
                    Tip("lampfixed");
                }
                else if (_hand == Hand.TestSet) { bool good = SwitchRules.TestPort(s, hot.Index); Sfx.Play(good ? "sw.test.ok" : "sw.test.bad", at); if (!good) { Juice.Sparks(at, GlobalBasis.Z, 8, new Color(1f, 0.42f, 0.25f)); Tip("badport"); } }
                else if (_hand == Hand.Wire && _wireFrom is not null)
                {
                    Sfx.Play("sw.jumper.in", at);
                    Juice.Sparks(at, GlobalBasis.Z, 6, new Color(0.9f, 0.95f, 1.0f));
                    if (SwitchRules.Jumper(s, _wireFrom, hot.Index) is not null) Tip("pulled");
                    _hand = Hand.Empty; _wireFrom = null;
                }
                else if (_hand == Hand.Empty && SwitchRules.OnPort(s, hot.Index) is { } on) EmptyHandOn(on);
                break;
            case Spot.MouseNest:
                if (SwitchRules.ClearMouseNest(s))
                {
                    Sfx.Play("tool.clip", at);
                    Juice.DustPuff(at + GlobalBasis.Z * 0.08f, 0.42f, 6, new Color(0.84f, 0.78f, 0.64f, 0.65f));
                    Worked?.Invoke(10);
                }
                break;
            case Spot.DeadJumper:
                if (SwitchRules.RecoverDeadJumper(s, hot.Key))
                {
                    Sfx.Play("sw.jumper.out", at);
                    Juice.Sparks(at, GlobalBasis.Z, 10, new Color(1.0f, 0.78f, 0.35f));
                    Worked?.Invoke(5);
                }
                break;
            case Spot.Switch:
                var tried = Sim.ThrowSwitch();
                _lastThrow = tried.ToDictionary(r => r.CustomerId, r => r.Result);
                _flash = 4;
                ThrowSounds(at, tried);
                ThrowJuice(at, tried);
                if (_lastThrow.Count > 0) Tip(_lastThrow.Values.All(r => r == ThrowResult.Live) ? "thrown" : "thrownbad");
                break;
            case Spot.Panel: Tip("module"); break;   // fitted by holding E with the box from Sol's (HoldJob)
        }
    }

    /// <summary>
    /// The tone probe on a pair: the house whose card says "?" has a tone on its line, and the probe's buzz rises as you near
    /// its pair on the strip; on it, the pair sings and is written on the card. A strip with nobody unknown on it stays quiet.
    /// </summary>
    private void Probe(Hot hot, Vector3 at)
    {
        var s = Sim.State;
        if (SwitchRules.ProbeDistance(s, C, hot.Cable, hot.Index) is not int d) { Sfx.Play("sw.probe", at, db: -16, pitch: 0.6f); return; }
        int far = Math.Min(d, 8);
        Sfx.Play("sw.probe", at, db: -2 - far * 1.6f, pitch: 1.35f - far * 0.08f);
        if (d == 0 && SwitchRules.OnPair(s, C, hot.Cable, hot.Index) is { TagRead: false } found && SwitchRules.FindPair(s, found.CustomerId)) Tip("probe");
    }

    private static string Warmth(int? d) => d switch
    {
        null => "the probe is quiet on this strip",
        0 => "the probe sings: this is the pair",
        <= 2 => "the probe buzzes loud: very close",
        <= 5 => "the probe buzzes: warmer",
        _ => "a faint buzz: somewhere on this strip",
    };

    /// <summary>Where a spot on the frame is in the world (its sounds come from there).</summary>
    private Vector3 SpotAt(Hot hot) => ToGlobal(new Vector3(hot.Area.GetCenter().X, hot.Area.GetCenter().Y, Face));

    /// <summary>
    /// The big switch: a clunk, then a relay clicking over for each new line as it's tried, from its port; a crossed line
    /// murmurs, a dead one clicks faintly into nothing; if any came up live, you're paid.
    /// </summary>
    private void ThrowSounds(Vector3 at, List<(string CustomerId, ThrowResult Result)> tried)
    {
        Sfx.Play("switch.throw.big", at);
        for (int i = 0; i < tried.Count; i++)
        {
            var (id, result) = tried[i];
            double when = 0.35 + i * 0.16;
            var port = SwitchRules.Pos(Sim.State, id) is { Jumper: >= 0 } p ? ToGlobal(PortAt(p.Jumper)) : at;
            Sfx.PlayAfter(when, "sw.relay", port);
            if (result == ThrowResult.Crossed) Sfx.PlayAfter(when + 0.1, "fault.short.arc", port);
            else if (result == ThrowResult.Dead) Sfx.PlayAfter(when + 0.1, "line.dead", port, db: -8);
        }
        if (tried.Any(t => t.Result == ThrowResult.Live)) SoundCue.Coins(at, after: 0.6 + tried.Count * 0.16);   // a line live: the modem and the first month paid
    }

    /// <summary>JUICE1: big spark shower, arc flash, lever snap, ring pulse and impact feel on throwing the test switch.</summary>
    private void ThrowJuice(Vector3 at, List<(string CustomerId, ThrowResult Result)> tried)
    {
        if (_blade is not null && IsInstanceValid(_blade))
        {
            var tw = _blade.CreateTween();
            tw.TweenProperty(_blade, "rotation_degrees:x", -62f, 0.07f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(_blade, "rotation_degrees:x", 0f, 0.24f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out).SetDelay(0.18f);
        }
        bool anyBad = tried.Any(t => t.Result is ThrowResult.Crossed or ThrowResult.Dead);
        bool anyLive = tried.Any(t => t.Result == ThrowResult.Live);
        Juice.Sparks(at, GlobalBasis.Z, anyBad ? 26 : 18, anyBad ? new Color(1.0f, 0.62f, 0.28f) : new Color(0.68f, 0.94f, 1.0f), big: true);
        Juice.ArcFlash(at + GlobalBasis.Z * 0.14f, anyBad ? new Color(1.0f, 0.55f, 0.22f) : new Color(0.62f, 0.92f, 1.0f), anyBad ? 3.8f : 3.2f, 0.26f, 6.0f);
        Juice.PunchShake(anyBad ? 0.12f : 0.075f, 0.22f);
        if (tried.Count > 0) Juice.Hitstop(anyBad ? 0.055f : 0.038f);
        if (anyLive)
        {
            Juice.RingPulse(at + GlobalBasis.Z * 0.06f, new Color(1.0f, 0.78f, 0.22f), 0.75f, 0.5f, GlobalBasis.Z);
            foreach (var (id, res) in tried)
            {
                if (res != ThrowResult.Live) continue;
                if (SwitchRules.Pos(Sim.State, id) is { Jumper: >= 0 } p)
                {
                    var pp = ToGlobal(PortAt(p.Jumper));
                    Juice.ArcFlash(pp + GlobalBasis.Z * 0.05f, new Color(1f, 0.78f, 0.22f), 2.4f, 0.35f, 2.2f);
                    Juice.Sparks(pp, GlobalBasis.Z, 8, new Color(1f, 0.85f, 0.3f));
                }
            }
        }
    }

    /// <summary>What is in your hand and what to do with it (the phone's line when the crosshair is off the frame).</summary>
    public string HandText() => _hand switch
    {
        Hand.Probe => "Tone probe in hand: run it down the strip of a card that says ?. It sings on their pair",
        Hand.TestSet => "Test set in hand: touch a number to see if it's good",
        Hand.Wire => _wireFrom is null ? "Jumper in hand: touch the pair on the card" : "Now touch the number on the card",
        Hand.Cord => $"Line {_cordLine + 1}'s cord in hand: plug it into the number whose lamp is flashing",
        Hand.Tail => $"The {C.Cable(_tailCable ?? "")?.Name} cable's tail in hand: touch its strip to dress it in",
        _ => "",
    };

    private string Describe(Hot hot)
    {
        var s = Sim.State;
        string Person(BoardPosition p) => p.TagRead || SwitchRules.IsLive(s, p) ? SwitchRules.Who(s, p)?.Name ?? "?" : "a house whose card says ?";
        string OnWire(BoardPosition p) =>
            p.Loose ? $"{Person(p)}: this jumper is loose. Click to push it home"
            : SwitchRules.IsLive(s, p) ? $"{Person(p)}: LIVE on No. {PortName(p.Jumper)}. Pulling this jumper cuts them off"
            : p.Jumper >= 0 ? $"{Person(p)}: jumpered to No. {PortName(p.Jumper)}{(p.HotWired ? ", hurried straight across" : "")}, not yet tested. Click to pull it"
            : $"{Person(p)}: waiting for a jumper to No. {PortName(p.AssignedPort)}";
        switch (hot.Kind)
        {
            case Spot.MouseNest: return "Mouse nest of paper scraps in the trough — press E to clear it (10 min)";
            case Spot.DeadJumper: return $"Dead jumper from former customer — press E to pull & recover (+${SwitchRules.ScrapCopperValue} scrap copper)";
            case Spot.Probe: return _hand == Hand.Probe ? "Put the tone probe down" : "Pick up the tone probe (finds a pair nobody wrote down)";
            case Spot.TestSet: return _hand == Hand.TestSet ? "Put the test set down" : "Pick up the test set (checks a number is good)";
            case Spot.Hook: return _hand == Hand.Wire ? "Put the jumper wire back on the reel" : "Take a jumper off the reel";
            case Spot.Switch: return SwitchRules.Pending(s).Any(p => p.Jumper >= 0) ? "Throw the test switch: try every new line" : "The test switch (nothing new is jumpered)";
            case Spot.Cord: return DescribeCord(hot.Index);
            case Spot.Panel:
                return B.ModuleBoxes > 0
                    ? (KitHere() & SwitchRules.ModuleNeeds) != 0 ? $"Fit the module here: hold E ({SwitchRules.ModuleFitMinutes} minutes), numbers up to {SwitchRules.Size(B) + 8}" : "The module box is on the van: carry it in here"
                    : $"The next module of numbers goes here. Sol's sells them (${SwitchRules.PanelPrice})";
            case Spot.Tail:
            case Spot.Land:
                var lk = C.Cable(hot.Cable)!;
                var st = SwitchRules.Stage(s, lk);
                return st switch
                {
                    LandStage.Coiled => $"The {lk.Name} cable's strip goes here: hold E to mount it ({SwitchRules.LandMinutes(lk, LandStage.Coiled)} minutes)",
                    LandStage.Mounted => _hand == Hand.Tail && _tailCable == lk.Id ? (hot.Kind == Spot.Land ? $"Dress the {lk.Name} cable's tail in to its strip" : "Hang the tail back on its hook")
                        : $"Take the {lk.Name} cable's tail off its hook",
                    LandStage.Dressed => $"Punch the {lk.Name} cable's {lk.Pairs} pairs down: hold E ({SwitchRules.LandMinutes(lk, LandStage.Dressed)} minutes)",
                    LandStage.Punched => _hand == Hand.TestSet ? $"Test the {lk.Name} pairs: hold E ({SwitchRules.TestPairsMinutes} minutes). Wet ones get red tags"
                        : $"{lk.Name}: landed, not tested. The test set finds its wet pairs",
                    _ => lk.Name,
                };
            case Spot.Card:
                if (Front is not { } f) return "The job clip: no cards waiting";
                var fa = SwitchRules.PairOf(Sim.State, C, SwitchRules.Who(s, f));
                return f.TagRead && fa is { } fp
                    ? $"{Telo.Sim.Town.PeopleRules.Whose(SwitchRules.Who(s, f)?.Name ?? "Someone")} card: {fp.Cable.Name} pair {fp.Pair} to No. {PortName(f.AssignedPort)}"
                    : $"{Telo.Sim.Town.PeopleRules.Whose(SwitchRules.Who(s, f)?.Name ?? "Someone")} card: somewhere on the {fa?.Cable.Name ?? "street's"} strip (nobody wrote the pair down) to No. {PortName(f.AssignedPort)}";
            case Spot.Pair:
                var cab = C.Cable(hot.Cable);
                string name = $"{cab?.Code} {hot.Index}";
                var owner = SwitchRules.OnPair(s, C, hot.Cable, hot.Index);
                if (_hand == Hand.Probe) return $"{name}: {Warmth(SwitchRules.ProbeDistance(s, C, hot.Cable, hot.Index))}";
                // a street fault (FX1): on a dead pair the needle swings to WET, and the loop to the water says how far out it is
                if (_hand == Hand.TestSet && owner is not null && StreetFaults.IsDead(s, C, SwitchRules.Who(s, owner)) && StreetFaults.Reading(s, C) is { } wr)
                {
                    _needleOhms = wr.Ohms;
                    return $"{name}, {Person(owner)}: {StreetFaults.Words(s, C)}" + (s.StreetFault!.Tested ? " (on the job card)" : ". Click: write it on the job card");
                }
                // the test set on a pair (FIT1): the needle reads the loop, the meter says what's on the line
                if (_hand == Hand.TestSet && owner is not null && SwitchRules.Who(s, owner) is { } onLine && LineReadings.For(s, C, onLine) is { } rd)
                {
                    _needleOhms = rd.LoopOhms;
                    Tip("reading");
                    return $"{name}, {Person(owner)}: {LineReadings.Words(rd)}";
                }
                if (_hand == Hand.Empty && SwitchRules.StrayOn(s, C, hot.Cable, hot.Index) is { } stray)
                    return $"{name}: {Person(stray)}'s hurried jumper went on this pair, not theirs. Click to pull it";
                bool wet = cab is not null && SwitchRules.KnownWet(s, cab, hot.Index);
                if (_hand == Hand.Empty && wet && owner is not null && !SwitchRules.IsLive(s, owner))
                    return cab is not null && SwitchRules.SparePair(s, C, cab) is var spare and > 0
                        ? $"{name} is wet (red tag): hold E to move {Person(owner)} to spare pair {spare} ({SwitchRules.PairChangeMinutes} minutes)"
                        : $"{name} is wet and the strip has no spare pair left: jumper it anyway (it'll crackle in the rain)";
                if (_hand == Hand.Wire && _wireFrom is null) return owner is not null && SwitchRules.IsLive(s, owner) ? $"{name}: {Person(owner)} is already live" : $"Punch the jumper on {name}";
                if (_hand == Hand.Wire) return "Now the number: the jumper's started";
                return (owner is null || !owner.TagRead && owner.Jumper < 0 ? $"{name} ({cab?.Name})" : $"{name}: {OnWire(owner)}") + (wet ? ", a wet pair (red tag)" : "");
            default:
                string port = $"No. {PortName(hot.Index)}";
                string state = SwitchRules.KnownGood(s, hot.Index) is { } good ? (good ? " (tested good)" : " (tested DEAD)") : "";
                if (_hand == Hand.TestSet) return $"Test {port}{state}";
                var sub = SwitchRules.OnPort(s, hot.Index);
                var lamp = sub is null ? Lamp.Off : EveningBoard.LampOf(s, sub.CustomerId);
                if (_hand == Hand.Cord)
                    return sub is null || !SwitchRules.IsLive(s, sub) ? $"{port}: nobody's line is live here"
                        : EveningBoard.LineIn(s, sub.CustomerId) >= 0 ? $"{Person(sub)}: a cord's already in"
                        : lamp == Lamp.Ringing ? $"Put {Person(sub)} through on line {_cordLine + 1}"
                        : $"Plug line {_cordLine + 1} into {Person(sub)}'s number (nobody's ringing there: it keeps the line busy)";
                if (_hand == Hand.Empty && sub is not null && EveningBoard.LineIn(s, sub.CustomerId) is var cin and >= 0)
                    return lamp == Lamp.Through ? $"{Person(sub)}: talking on line {cin + 1}. Pulling the cord cuts them off"
                        : $"{Person(sub)}: line {cin + 1}'s cord is in{(lamp == Lamp.HungUp ? ", and they've hung up" : "")}. Click to pull it";
                if (_hand == Hand.Empty && sub is not null && lamp == Lamp.Ringing)
                    return $"{Person(sub)}'s ringing: take a cord from the shelf under the rack";
                if (_hand == Hand.Wire && _wireFrom is not null)
                    return sub is { } taken && SwitchRules.IsLive(s, taken) ? $"{port}: {Person(taken)} is LIVE on it. Punching here cuts them off" : $"Punch the jumper on {port}{state}";
                if (_hand == Hand.Empty && s.Switch.BlownLampPort == hot.Index) return $"{port}: indicator lamp is BLOWN — press E to swap the bulb";
                if (MendTarget() == hot.Index) return $"{port} is dead: hold E to mend it ({SwitchRules.MendMinutes} minutes)";
                return sub is { } onIt ? OnWire(onIt) : port + (SwitchRules.IsSpare(B, hot.Index) ? ", a spare circuit: for someone whose own number is dead" : "") + state;
        }
    }

    private string DescribeCord(int line)
    {
        var s = Sim.State;
        if (line >= EveningBoard.Lines(s)) return "An empty hole: a line card in the rack brings another cord";
        if (_hand == Hand.Cord && _cordLine == line) return $"Put line {line + 1}'s cord back";
        if (s.Evening.Cords.TryGetValue(line, out var who))
        {
            string name = s.Customers.FirstOrDefault(c => c.Id == who)?.Name ?? "someone";
            var lamp = EveningBoard.LampOf(s, who);
            return lamp == Lamp.Through ? $"Line {line + 1}: {name} is talking. Pulling the cord cuts them off"
                : $"Line {line + 1}'s cord is in {name}'s port{(lamp == Lamp.HungUp ? " and they've hung up" : "")}. Click to pull it";
        }
        var ringing = EveningBoard.RingingNow(s).FirstOrDefault();
        string caller = ringing is null ? "" : $" ({s.Customers.FirstOrDefault(c => c.Id == ringing.CustomerId)?.Name ?? "someone"} is ringing)";
        return $"Take line {line + 1}'s cord{caller}";
    }

    /// <summary>What is in your hand follows the crosshair on the frame, or sits in your hand when you look away; a jumper
    /// already punched on a pair trails back to it, stretching as far as you go.</summary>
    private void DrawHand()
    {
        bool sameHand = _hand == _drawnHand && _wireFrom == _drawnWireFrom && _cordLine == _drawnCordLine && _tailCable == _drawnTailCable;
        if (_hand == Hand.Empty)
        {
            if (_drawnHand != Hand.Empty)
            {
                ClearChildren(_handNode);
                _drawnHand = Hand.Empty; _heldProp = null; _handWireMesh = null; _needle = null;
            }
            return;
        }

        var at = _heldAt is { } w ? ToLocal(w) : new Vector3(_at.X, _at.Y, 0.16f);
        if (!sameHand)
        {
            ClearChildren(_handNode);
            _heldProp = null; _handWireMesh = null; _needle = null;
            _drawnHand = _hand; _drawnWireFrom = _wireFrom; _drawnCordLine = _cordLine; _drawnTailCable = _tailCable;
            // tools are held with their business end (the probe's tip, the test set's clips) at the cursor, tilted as if in a hand
            Node3D Held(string id, Vector3 tip, Func<Node3D> box)
            {
                var n = Props.Make(id, box);
                n.Rotation = new Vector3(0, 0, -0.5f);
                _heldProp = n; _heldTip = n.Basis * tip;
                _handNode.AddChild(n);
                return n;
            }
            switch (_hand)
            {
                case Hand.Cord:
                    _heldProp = Plug(CordColour(Math.Max(0, _cordLine)));
                    _heldTip = Vector3.Zero;
                    _handNode.AddChild(_heldProp);
                    _handWireMesh = new MeshInstance3D { Name = "HandWire", MaterialOverride = LowPoly.Material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                    _handNode.AddChild(_handWireMesh);
                    break;
                case Hand.Tail:
                case Hand.Wire:
                    _handWireMesh = new MeshInstance3D { Name = "HandWire", MaterialOverride = LowPoly.Material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                    _handNode.AddChild(_handWireMesh);
                    break;
                case Hand.Probe:
                    Held("tool.tone-probe", new Vector3(0.13f, 0, 0), () => new LowPoly().Box(Vector3.Zero, new Vector3(0.2f, 0.045f, 0.045f), new Color(0.95f, 0.8f, 0.15f)).Box(new Vector3(0.12f, 0, 0), new Vector3(0.05f, 0.018f, 0.018f), new Color(0.7f, 0.7f, 0.72f)).Instance());
                    break;
                case Hand.TestSet:
                    var set = Held("tool.test-set", new Vector3(0.11f, -0.02f, 0), () => new LowPoly().Box(Vector3.Zero, new Vector3(0.16f, 0.06f, 0.06f), new Color(0.1f, 0.1f, 0.11f)).Instance());
                    // its meter (FIT1): a cream face, a scale of ohms, and the needle that swings to the loop's resistance
                    var face = new Node3D { Name = "Meter", Position = new Vector3(-0.02f, 0.032f, 0.031f) };
                    face.AddChild(new LowPoly().Box(Vector3.Zero, new Vector3(0.07f, 0.04f, 0.002f), new Color(0.93f, 0.9f, 0.8f)).Instance("Face"));
                    face.AddChild(new Label3D { Text = $"0   Ω   {NeedleFullOhms:0}", Position = new Vector3(0, 0.012f, 0.0015f), FontSize = 32, PixelSize = 0.00028f, Modulate = Ink, OutlineSize = 0 });
                    _needle = new Node3D { Name = "Needle", Position = new Vector3(0, -0.016f, 0.002f), Rotation = new Vector3(0, 0, 0.9f) };
                    _needle.AddChild(new LowPoly().Box(new Vector3(0, 0.014f, 0), new Vector3(0.0015f, 0.028f, 0.001f), new Color(0.7f, 0.1f, 0.08f)).Instance("Pointer"));
                    face.AddChild(_needle);
                    set.AddChild(face);
                    break;
            }
        }

        if (_heldProp is not null && IsInstanceValid(_heldProp)) _heldProp.Position = at - _heldTip;
        if (_handWireMesh is null || !IsInstanceValid(_handWireMesh)) return;

        var lp = new LowPoly();
        switch (_hand)
        {
            case Hand.Cord:
                var cordCol = CordColour(Math.Max(0, _cordLine));
                var hole = HoleAt(Math.Max(0, _cordLine));
                var tail = at + new Vector3(0, 0, 0.016f);
                AddWire(lp, hole, tail, cordCol, Mathf.Clamp(0.06f * (tail - hole).Length() / 0.7f, 0.04f, 0.3f));
                break;
            case Hand.Tail when C.Cable(_tailCable ?? "") is { } tk:
                var tcol = Color.FromHtml(tk.Colour) * 0.75f;
                lp.Box(at, new Vector3(0.025f, 0.025f, 0.04f), tcol);   // the cable's cut end
                AddWire(lp, EntryAt(tk), at + new Vector3(0, 0, 0.02f), tcol, 0.08f);
                break;
            default:
                int row = _wireFrom is null ? -1 : B.Positions.FindIndex(p => p.CustomerId == _wireFrom);
                var col = WireColours[Math.Max(0, row) % WireColours.Length];
                lp.Box(at, new Vector3(0.014f, 0.014f, 0.03f), Brass);   // the wire's cut end, ready to punch
                var back = at + new Vector3(0, 0, 0.016f);
                var from = row >= 0 ? PairOf(B.Positions[row]) : null;
                var start = from ?? new Vector3(HookAt.X, HookAt.Y, 0.1f);   // trailing from its pair, or off the reel
                AddWire(lp, start, back, col, Mathf.Clamp(0.05f * (back - start).Length() / 0.7f, 0.03f, 0.25f));   // stretched out behind you, it sags more
                break;
        }
        _handWireMesh.Mesh = lp.TriangleCount > 0 ? lp.Build() : null;
    }
}
