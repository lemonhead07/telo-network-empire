using Godot;
using Telo.Game.Audio;
using Telo.Sim.Net;
using Telo.Sim.World;

namespace Telo.Game.World;

/// <summary>
/// The switchboard as an object: subscriber terminals with paper tags down the left, Board ports with lamps down the right,
/// real jumper wires hanging between them, and your tools on the shelf. Worked standing at it with the crosshair (IW2, D51,
/// D66): look at a spot and press E or click. What you pick up (the probe, the test set, a jumper's end) stays in your hand
/// as you step back or turn to the line rack; a jumper started at a terminal stretches after you; walk off and it all goes
/// back on the shelf. It only shows and drives the sim's SwitchRules; what a wire does is decided there.
/// </summary>
public partial class SwitchboardStation : Node3D
{
    public const float W = 1.6f, H = 1.36f, Face = 0.04f;
    private enum Hand { Empty, Probe, TestSet, Wire, Dirty, Cord }
    private enum Spot { Terminal, Port, Probe, TestSet, Hook, DirtyHook, Switch, Panel, Cord }
    private sealed record Hot(Rect2 Area, Spot Kind, int Index, string Key);

    private static readonly Color[] WireColours =
    {
        new(0.8f, 0.15f, 0.12f), new(0.15f, 0.3f, 0.8f), new(0.9f, 0.8f, 0.2f), new(0.15f, 0.6f, 0.25f), new(0.9f, 0.9f, 0.88f), new(0.85f, 0.45f, 0.1f),
    };
    private static readonly Color Dirty = new(0.36f, 0.33f, 0.29f), Ply = new(0.72f, 0.58f, 0.4f), Brass = new(0.8f, 0.66f, 0.3f), Paper = new(0.95f, 0.93f, 0.85f), Ink = new(0.12f, 0.1f, 0.3f);

    public Simulation Sim { get; set; } = null!;
    /// <summary>Customer ids on a call to the Board right now (their port lamps burn bright).</summary>
    public Func<HashSet<string>> OnLineNow { get; set; } = () => new();
    /// <summary>PIP says something the first time it comes up.</summary>
    public Action<string> Tip { get; set; } = _ => { };
    /// <summary>Before a tool or a jumper comes off the shelf: whatever else is in your hands is put down (paper, kit).</summary>
    public Action? MakeRoom { get; set; }
    /// <summary>What the crosshair is on and what E would do, or what is in your hand: the phone's top line says it.</summary>
    public string HoverText { get; private set; } = "";
    public Interactable Use { get; }
    /// <summary>Something from the board is in your hand (a tool, a jumper).</summary>
    public bool HandFull => _hand != Hand.Empty;
    /// <summary>
    /// The crosshair is on the board, something from it is in your hand, or you're standing at it on an evening it's yours to
    /// answer (EV1): you're working it (the clock at home doesn't race).
    /// </summary>
    public bool InUse => _aimed || HandFull || _near && EveningBoard.Tonight(Sim.State) is { Minder: Minder.You, BedAt: < 0 };
    /// <summary>Where the line rack hangs, in the board's space: the cords' shelf is under it (EV1). Set before the first <see cref="Sync"/>.</summary>
    public Vector3 RackAt { get; set; } = new(1.18f, 0.04f, 0.02f);
    /// <summary>How many cords the shelf has room for (the rack's slots).</summary>
    public const int CordSlots = 12;
    /// <summary>Walk further than this from the board and what you took from it goes back on the shelf.</summary>
    public const float LetGoM = 4f;
    /// <summary>Standing this close to the board on an evening it's yours, you're minding it (EV1).</summary>
    public const float NearM = 2.2f;

    private readonly List<Hot> _hots = new();
    private readonly Dictionary<int, StandardMaterial3D> _lamps = new();
    private Node3D _static = new(), _dynamic = new(), _handNode = new();
    private Hand _hand;
    private string? _wireFrom;
    private string _sig = "";
    private int _builtStage = -1;
    private Vector2 _at;
    private bool _aimed;
    private Hot? _hover;
    private MeshInstance3D _hoverMark = null!;
    /// <summary>Where the hand is drawn when the crosshair is off the board: in front of the eye (world), else null.</summary>
    private Vector3? _heldAt;
    private Vector3 _drawnAt = new(99, 99, 99);
    private Dictionary<string, ThrowResult> _lastThrow = new();
    private double _flash;
    /// <summary>The line whose cord is in your hand (EV1).</summary>
    private int _cordLine = -1;
    private bool _near;
    private double _bellAt;
    private Node3D? _bell;
    private CollisionShape3D _shelfShape = null!;

    public SwitchboardStation()
    {
        Name = "Switchboard";
        AddChild(_static); AddChild(_dynamic); AddChild(_handNode);
        Use = new Interactable();
        Use.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(W, H, 0.12f) } });
        // the cords' shelf under the line rack is part of the board's hand too (EV1)
        _shelfShape = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.64f, 0.22f, 0.16f) } };
        Use.AddChild(_shelfShape);
        Use.OnUse = Press;
        Use.CanUse = () => _hover is not null;
        AddChild(Use);
        // the spot under the crosshair glows faintly (ui.highlight): a terminal, a port, a tool on the shelf
        _hoverMark = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = Vector2.One }, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new Color(1f, 0.9f, 0.6f, 0.14f),
            },
        };
        AddChild(_hoverMark);
    }

    // ---- layout ----------------------------------------------------------------------------------
    private BoardState B => Sim.State.Switch;
    private float Step => 0.95f / (SwitchRules.Size(B) + 1);
    private float RowY(int row) => 0.5f - row * Step;
    private int PortRow(int port) => SwitchRules.IsSpare(B, port) ? SwitchRules.Size(B) + (port - SwitchRules.SpareBase) : port;
    private Vector3 TerminalAt(int row) => new(-0.4f, RowY(row), Face + 0.02f);
    private Vector3 PortAt(int port) => new(0.3f, RowY(PortRow(port)), Face + 0.02f);
    private static string PortName(int port) => port >= SwitchRules.SpareBase ? $"S{port - SwitchRules.SpareBase + 1}" : $"{port + 1}";
    // the cords (EV1): a shelf under the line rack, one hole per slot, each fitted line's cord standing in its hole
    private float ShelfY => RackAt.Y - 0.53f;
    private Vector3 HoleAt(int line) => new(RackAt.X - 0.2475f + line * 0.045f, ShelfY, 0.1f);
    /// <summary>Where a cord's plug sits in a port: between the port's number and its lamp, standing proud of the board.</summary>
    private Vector3 CordPlugAt(int port) => PortAt(port) + new Vector3(0.13f, 0, 0.03f);
    private static readonly Color[] CordColours = { new(0.08f, 0.08f, 0.09f), new(0.62f, 0.1f, 0.08f), new(0.12f, 0.4f, 0.16f) };
    private static Color CordColour(int line) => CordColours[line % CordColours.Length];
    private static readonly Vector2 ProbeAt = new(-0.64f, -0.58f), TestAt = new(-0.38f, -0.58f), HookAt = new(-0.12f, -0.53f), DirtyAt = new(0.06f, -0.53f), SwitchAt = new(0.62f, -0.52f), PanelAt = new(0.64f, 0.625f);

    // where the tools lie on the shelf (its top is at y -0.62): their centres, so the models rest on the plank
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

    private void BuildStatic()
    {
        foreach (var old in _static.GetChildren()) old.QueueFree();
        _hots.Clear(); _lamps.Clear();
        _builtStage = B.Stage;
        // the backboard: plywood on battens, the shelf from an offcut
        Part("room.switchboard", Vector3.Zero, () => new LowPoly().Box(Vector3.Zero, new Vector3(W, H, Face), Ply).Box(new Vector3(0, -0.64f, 0.1f), new Vector3(W, 0.04f, 0.22f), Ply * 0.85f).Instance());
        void Text(string t, Vector3 at, float size, Color col) =>
            _static.AddChild(new Label3D { Text = t, Position = at, FontSize = 48, PixelSize = size / 48f, Modulate = col, OutlineSize = 0 });
        var dark = new Color(0.15f, 0.1f, 0.05f);
        Text("SUBSCRIBERS", new Vector3(-0.58f, 0.6f, Face), 0.045f, dark);
        Text("BOARD PORTS", new Vector3(0.3f, 0.6f, Face), 0.04f, dark);

        int n = SwitchRules.Size(B);
        float h = Mathf.Min(0.07f, Step * 0.72f);
        float post = Mathf.Min(1f, h / 0.045f);   // terminals, ports and lamps shrink a little on a crowded board
        static Node3D Block(Color c) => new LowPoly().Box(new Vector3(0, 0, 0.015f), new Vector3(0.045f, 0.045f, 0.03f), c).Instance();
        for (int row = 0; row < n; row++)
        {
            var tag = Part("switch.tag", new Vector3(-0.62f, RowY(row), Face), () => new LowPoly().Box(new Vector3(0, 0, 0.004f), new Vector3(0.34f, 0.04f, 0.008f), Paper).Instance());
            tag.Scale = new Vector3(1, h / 0.04f, 1);
            Part("switch.terminal", new Vector3(-0.4f, RowY(row), Face), () => Block(Brass)).Scale = Vector3.One * post;
            _hots.Add(new Hot(new Rect2(-0.8f, RowY(row) - Step / 2, 0.45f, Step), Spot.Terminal, row, $"terminal:{row}"));
        }
        foreach (int port in SwitchRules.PortList(B))
        {
            bool spare = SwitchRules.IsSpare(B, port);
            var jack = Part("switch.port", PortAt(port) with { Z = Face }, () => Block(spare ? Nickel : Brass));
            jack.Scale = Vector3.One * post;
            if (spare) Paint(jack, "collar", new StandardMaterial3D { AlbedoColor = Nickel, Metallic = 0.6f, Roughness = 0.35f });
            Text(PortName(port), PortAt(port) + new Vector3(0.09f, 0, -0.01f), Mathf.Min(0.04f, h * 0.8f), dark);
            var mat = new StandardMaterial3D { AlbedoColor = Colors.Black, EmissionEnabled = true, Emission = Colors.Black, EmissionEnergyMultiplier = 2 };
            _lamps[port] = mat;
            var lamp = Part("switch.port-lamp", (PortAt(port) with { Z = Face }) + new Vector3(0.19f, 0, 0), () => Block(Colors.Black));
            lamp.Scale = Vector3.One * post;
            if (Props.HasModel("switch.port-lamp")) Paint(lamp, "lens", mat); else PaintAll(lamp, mat);
            _hots.Add(new Hot(new Rect2(0.24f, RowY(PortRow(port)) - Step / 2, 0.32f, Step), Spot.Port, port, $"port:{port}"));
        }

        // the shelf: tone probe, test set, clean jumpers on a hook, old dirty ones beside them, the test switch
        Part("tool.tone-probe", ProbeRest, () => new LowPoly().Box(Vector3.Zero, new Vector3(0.2f, 0.045f, 0.045f), new Color(0.95f, 0.8f, 0.15f)).Box(new Vector3(0.12f, 0, 0), new Vector3(0.05f, 0.018f, 0.018f), new Color(0.7f, 0.7f, 0.72f)).Instance());
        Part("tool.test-set", TestRest, () => new LowPoly().Box(Vector3.Zero, new Vector3(0.2f, 0.065f, 0.065f), new Color(0.1f, 0.1f, 0.11f)).Instance());
        Part("switch.jumper-hook", new Vector3(HookAt.X, HookAt.Y, Face), () =>
        {
            float old = DirtyAt.X - HookAt.X;
            var lp = new LowPoly().Box(new Vector3(0, 0.06f, 0.02f), new Vector3(0.16f, 0.018f, 0.03f), Brass).Box(new Vector3(old, 0.06f, 0.02f), new Vector3(0.1f, 0.018f, 0.03f), Brass * 0.6f);
            for (int i = 0; i < 5; i++) lp.Box(new Vector3(-0.06f + i * 0.03f, 0, 0.02f), new Vector3(0.011f, 0.11f, 0.011f), WireColours[i]);
            for (int i = 0; i < 3; i++) lp.Box(new Vector3(old - 0.03f + i * 0.03f, -i * 0.006f, 0.02f), new Vector3(0.011f, 0.1f, 0.011f), Dirty);
            return lp.Instance();
        });
        var sw = Part("switch.throw-switch", new Vector3(SwitchAt.X, SwitchAt.Y, Face), () => new LowPoly().Box(new Vector3(0, 0, 0.02f), new Vector3(0.15f, 0.19f, 0.03f), new Color(0.15f, 0.15f, 0.16f)).Box(new Vector3(0, 0.05f, 0.07f), new Vector3(0.03f, 0.15f, 0.09f), Brass).Instance());
        _blade = Props.Parts(sw, "blade").FirstOrDefault();
        var light = new Color(0.95f, 0.93f, 0.85f);
        Text("probe", new Vector3(ProbeAt.X, ProbeAt.Y + 0.05f, 0.1f), 0.026f, dark); Text("test set", new Vector3(TestAt.X, TestAt.Y + 0.06f, 0.1f), 0.026f, dark);
        Text("jumpers", new Vector3(HookAt.X, HookAt.Y + 0.09f, Face + 0.03f), 0.026f, dark); Text("old", new Vector3(DirtyAt.X, DirtyAt.Y + 0.09f, Face + 0.03f), 0.026f, dark);
        Text("TEST", new Vector3(SwitchAt.X, SwitchAt.Y - 0.07f, Face + 0.04f), 0.03f, light);
        _hots.Add(new Hot(new Rect2(ProbeAt.X - 0.12f, ProbeAt.Y - 0.05f, 0.26f, 0.12f), Spot.Probe, 0, "probe"));
        _hots.Add(new Hot(new Rect2(TestAt.X - 0.11f, TestAt.Y - 0.05f, 0.22f, 0.13f), Spot.TestSet, 0, "testset"));
        _hots.Add(new Hot(new Rect2(HookAt.X - 0.085f, HookAt.Y - 0.07f, 0.17f, 0.18f), Spot.Hook, 0, "hook"));
        _hots.Add(new Hot(new Rect2(DirtyAt.X - 0.055f, DirtyAt.Y - 0.07f, 0.11f, 0.18f), Spot.DirtyHook, 0, "dirty"));
        _hots.Add(new Hot(new Rect2(SwitchAt.X - 0.09f, SwitchAt.Y - 0.11f, 0.18f, 0.24f), Spot.Switch, 0, "switch"));
        // the cords' shelf under the line rack (EV1): a plank with a hole per slot, its line's number pencilled below
        _shelfShape.Position = new Vector3(RackAt.X, ShelfY + 0.01f, 0.07f);
        Part("sw.cord-shelf", new Vector3(RackAt.X, ShelfY - 0.0125f, 0.08f), () => new LowPoly().Box(Vector3.Zero, new Vector3(0.6f, 0.025f, 0.12f), Ply * 0.8f)
            .Box(new Vector3(0, -0.05f, -0.055f), new Vector3(0.6f, 0.08f, 0.012f), Ply * 0.7f).Instance());
        for (int line = 0; line < CordSlots; line++)
        {
            Text($"{line + 1}", HoleAt(line) + new Vector3(0, -0.04f, -0.035f), 0.022f, dark);
            _hots.Add(new Hot(new Rect2(HoleAt(line).X - 0.0225f, ShelfY - 0.12f, 0.045f, 0.22f), Spot.Cord, line, $"cord:{line}"));
        }
        // the board's bell on its top edge (EV1): rings while a caller waits
        _bell = Part("sw.bell", new Vector3(-0.66f, 0.71f, Face + 0.03f), () => new LowPoly().Box(new Vector3(0, -0.01f, -0.015f), new Vector3(0.1f, 0.02f, 0.02f), Brass * 0.7f)
            .Box(new Vector3(0, 0.02f, 0), new Vector3(0.07f, 0.05f, 0.05f), Brass).Instance());
        if (B.Stage < SwitchRules.MaxStage(B))
        {
            Part("switch.upgrade-panel", new Vector3(PanelAt.X, PanelAt.Y, Face), () => new LowPoly().Box(new Vector3(0, 0, 0.005f), new Vector3(0.28f, 0.06f, 0.01f), new Color(0.3f, 0.3f, 0.32f)).Instance());
            Text($"+ PANEL ${SwitchRules.PanelPrice}", new Vector3(PanelAt.X, PanelAt.Y, Face + 0.012f), 0.026f, light);
            _hots.Add(new Hot(new Rect2(PanelAt.X - 0.14f, PanelAt.Y - 0.03f, 0.28f, 0.06f), Spot.Panel, 0, "panel"));
        }
        _sig = "";
    }
    /// <summary>Catch the object up with the sim: tags, wires and lamps.</summary>
    public void Sync()
    {
        var s = Sim.State;
        if (_builtStage != B.Stage) BuildStatic();
        string sig = string.Join("|", B.Positions.Select(p => $"{p.CustomerId},{p.AssignedPort},{p.TagRead},{p.Jumper},{p.HotWired},{p.Loose},{SwitchRules.IsLive(s, p)}"))
                     + $"#{EveningBoard.Lines(s)}:{_cordLine}:" + string.Join(",", s.Evening.Cords.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}={kv.Value}"));
        if (sig != _sig)
        {
            _sig = sig;
            foreach (var n in _dynamic.GetChildren()) n.QueueFree();
            float h = Mathf.Min(0.07f, Step * 0.72f);
            for (int row = 0; row < B.Positions.Count; row++)
            {
                var p = B.Positions[row];
                string name = SwitchRules.Who(s, p)?.Name ?? "?";
                if (name.Length > 15) name = name[..15];
                _dynamic.AddChild(new Label3D
                {
                    Text = p.TagRead ? $"{name}  ›{PortName(p.AssignedPort)}" : "▒▒▒▒▒▒▒  ›?", Position = new Vector3(-0.62f, RowY(row), Face + 0.01f),
                    FontSize = 40, PixelSize = Mathf.Min(0.034f, h * 0.62f) / 40f, Modulate = Ink, OutlineSize = 0,
                });
                if (p.Jumper < 0) continue;
                var to = PortAt(p.Jumper) + (p.Loose ? new Vector3(-0.035f, -0.03f, 0.03f) : Vector3.Zero);   // a loose jumper hangs out of its jack
                var col = p.HotWired ? Dirty : WireColours[row % WireColours.Length];
                var end = to + new Vector3(0, 0, 0.015f);
                if (Props.HasModel("switch.jumper-plug"))
                {
                    // the plug sits in the jack (its tip in the hole, 2 cm proud of the board); the wire leaves its back
                    var plug = Plug(col);
                    plug.Position = to + new Vector3(0, 0, 0.02f);
                    if (p.Loose) plug.Rotation = new Vector3(-0.5f, 0.4f, 0);
                    _dynamic.AddChild(plug);
                    end = plug.Position + plug.Basis * new Vector3(0, 0, 0.016f);
                }
                AddWire(_dynamic, TerminalAt(row) + new Vector3(0, 0, 0.015f), end, col, p.Loose ? 0.16f : 0.07f);
            }
            DrawCords();
        }
        UpdateLamps();
        if (_blade is not null) _blade.Rotation = new Vector3(_flash > 0 ? 1.15f : 0, 0, 0);   // the knife swings out while the lines are tried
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
        else UpdateLamps();
        // the bell rings while a caller waits on an evening that's yours to answer (EV1); its hammer is a blur
        bool ringing = EveningBoard.Ringing(Sim.State);
        double now = Time.GetTicksMsec() / 1000.0;
        if (ringing && now - _bellAt > BellEvery) { _bellAt = now; Sfx.Play("sw.bell", _bell?.GlobalPosition ?? GlobalPosition); }
        if (_bell is not null) _bell.Rotation = ringing && now - _bellAt < 0.6 ? new Vector3(0, 0, Mathf.Sin((float)now * 90f) * 0.05f) : Vector3.Zero;
    }

    /// <summary>Seconds between the bell's bursts while somebody's ringing.</summary>
    public const double BellEvery = 3.0;

    /// <summary>
    /// The port lamps, every frame: a caller ringing flashes, a call through burns, a call hung up with the cord still in
    /// flickers (EV1); otherwise a live line glows dim, bright while it's on the Board (the overnight rules), and a tested
    /// port shows green or red. The throw's crossed lines blink red.
    /// </summary>
    private void UpdateLamps()
    {
        var s = Sim.State;
        bool tonight = EveningBoard.Tonight(s) is not null;
        var onLine = tonight ? null : OnLineNow();
        double now = Time.GetTicksMsec() / 1000.0;
        bool blink = (int)(_flash * 6) % 2 == 0, flash = (int)(now * 4) % 2 == 0, flicker = (int)(now * 13) % 3 != 0 && (int)(now * 5) % 4 != 1;
        var amber = new Color(1f, 0.72f, 0.18f);
        foreach (var (port, mat) in _lamps)
        {
            var on = SwitchRules.OnPort(s, port);
            Color col = new(0.05f, 0.05f, 0.05f); bool lit = false;
            var lamp = on is not null && tonight ? EveningBoard.LampOf(s, on.CustomerId) : Lamp.Off;
            if (on is not null && _lastThrow.TryGetValue(on.CustomerId, out var r) && r == ThrowResult.Crossed && _flash > 0) { col = new Color(1f, 0.1f, 0.1f); lit = blink; }
            else if (lamp == Lamp.Ringing) { col = amber; lit = flash; if (!lit) col *= 0.35f; }
            else if (lamp == Lamp.Through) { col = amber; lit = true; }
            else if (lamp == Lamp.HungUp) { col = amber * 0.8f; lit = flicker; if (!lit) col *= 0.4f; }
            else if (on is not null && SwitchRules.IsLive(s, on)) { col = amber; lit = onLine?.Contains(on.CustomerId) == true; if (!lit) col *= 0.45f; }
            else if (SwitchRules.KnownGood(s, port) is { } good) col = good ? new Color(0.1f, 0.4f, 0.15f) : new Color(0.75f, 0.08f, 0.06f);
            mat.AlbedoColor = col; mat.Emission = lit ? col : Colors.Black;
        }
    }

    /// <summary>
    /// Each fitted line's cord (EV1): standing in its hole on the shelf, or plugged into a subscriber's port with the cord
    /// running back to its hole. The one in your hand is drawn by <see cref="DrawHand"/>.
    /// </summary>
    private void DrawCords()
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
                AddWire(_dynamic, HoleAt(line), plug.Position + new Vector3(0, 0, 0.016f), col, 0.12f);
            }
            else
            {
                plug.Position = HoleAt(line) + new Vector3(0, 0.025f, 0);
                plug.Rotation = new Vector3(-Mathf.Pi / 2, 0, 0);   // standing in its hole, tip up
                _dynamic.AddChild(plug);
            }
        }
    }

    private static void AddWire(Node3D parent, Vector3 from, Vector3 to, Color col, float sag)
    {
        var prev = from;
        for (int k = 1; k <= 8; k++)
        {
            float t = k / 8f, bow = Mathf.Sin(t * Mathf.Pi);
            var pt = from.Lerp(to, t) + new Vector3(0, -sag * bow, sag * 1.1f * bow);
            var d = pt - prev; float len = d.Length();
            if (len < 1e-4f) continue;
            var z = d / len; var x = (Mathf.Abs(z.Y) > 0.95f ? Vector3.Right : Vector3.Up).Cross(z).Normalized();
            var seg = new LowPoly().Box(Vector3.Zero, new Vector3(0.012f, 0.012f, len + 0.004f), col).Instance();
            seg.Transform = new Transform3D(new Basis(x, z.Cross(x), z), (pt + prev) / 2);
            seg.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            parent.AddChild(seg);
            prev = pt;
        }
    }

    // ---- using it: the crosshair is the hand (IW2) -------------------------------------------------
    /// <summary>
    /// Each frame: where the centre of <paramref name="cam"/>'s view meets the board, whether the crosshair is on it
    /// (<paramref name="focused"/>: the board is what the look ray found), and where the player stands. Lights the spot under
    /// the crosshair, keeps what's in your hand drawn (on the board, or in front of you when you look away), and puts it all
    /// back on the shelf if you walk off.
    /// </summary>
    public void Aim(Camera3D cam, bool focused, Vector3 standing)
    {
        _near = (standing - GlobalPosition).Length() < NearM;
        if (_hand != Hand.Empty && (standing - GlobalPosition).Length() > LetGoM) { EmptyHand(); return; }
        if (focused && !_aimed) Tip("switch");
        _aimed = focused;
        var inv = GlobalTransform.AffineInverse();
        var o = inv * cam.GlobalPosition;
        var d = inv.Basis * -cam.GlobalBasis.Z;
        Vector3? hit = Mathf.Abs(d.Z) > 1e-5f && (Face - o.Z) / d.Z is > 0 and < 3f and var t ? o + d * t : null;
        _hover = focused && hit is { } h ? _hots.FirstOrDefault(x => x.Area.HasPoint(new Vector2(h.X, h.Y))) : null;
        if (hit is { } on && focused) { _at = new Vector2(on.X, on.Y); _heldAt = null; }
        else _heldAt = cam.GlobalTransform * new Vector3(0.16f, -0.17f, -0.42f);   // looking away: it's in your hand, low and to the right
        HoverText = _hover is not null ? Describe(_hover) : HandText();
        if (_hover is { } hv)
        {
            var c = hv.Area.GetCenter();
            _hoverMark.Position = new Vector3(c.X, c.Y, Face + 0.036f);
            _hoverMark.Scale = new Vector3(hv.Area.Size.X, hv.Area.Size.Y, 1);
        }
        _hoverMark.Visible = _hover is not null;
        var drawAt = _heldAt is { } w ? ToLocal(w) : new Vector3(_at.X, _at.Y, 0.16f);
        if (drawAt.DistanceSquaredTo(_drawnAt) > 1e-6f) { _drawnAt = drawAt; DrawHand(); }
    }

    /// <summary>E or a click with the crosshair on the board: do what the spot under it says.</summary>
    public void Press()
    {
        if (_hover is null) return;
        Click(_hover);
        Sync();
        HoverText = Describe(_hover);
        _drawnAt = new Vector3(99, 99, 99);
        DrawHand();
    }

    /// <summary>Whatever you took from the board goes back on the shelf (a sleep, walking off, picking up something else).</summary>
    public void EmptyHand()
    {
        if (_hand == Hand.Empty) return;
        Sfx.Play("kit.putdown", ToGlobal(new Vector3(HookAt.X, HookAt.Y, Face)), db: -8);
        bool cord = _hand == Hand.Cord;
        _hand = Hand.Empty; _wireFrom = null; _cordLine = -1; HoverText = "";
        DrawHand();
        if (cord) Sync();
    }

    /// <summary>Where a named spot ("hook", "switch", "terminal:0", "port:3") is in the world: to turn the crosshair onto it (the bot, checks, pictures).</summary>
    public Vector3 WorldPointFor(string key)
    {
        var c = _hots.First(h => h.Key == key).Area.GetCenter();
        return ToGlobal(new Vector3(c.X, c.Y, Face));
    }

    private void Click(Hot hot)
    {
        var s = Sim.State;
        var at = SpotAt(hot);
        BoardPosition? At(int row) => row < B.Positions.Count ? B.Positions[row] : null;
        void EmptyHandOn(BoardPosition p)
        {
            if (p.Loose) { if (SwitchRules.Reseat(s, p.CustomerId)) { Sfx.Play("sw.jumper.in", at); Tip("reseat"); } }
            else if (p.Jumper >= 0) { Sfx.Play("sw.jumper.out", at); if (SwitchRules.Pull(s, p.CustomerId) is not null) Tip("pulled"); }
        }
        // a tool off the shelf, or put back (one thing in your hands: paper or kit is put down first)
        void Take(Hand tool) { bool taking = _hand != tool; if (taking) MakeRoom?.Invoke(); _hand = taking ? tool : Hand.Empty; _wireFrom = null; _cordLine = -1; Sfx.Play(taking ? "kit.pickup" : "kit.putdown", at, db: -6); }
        // a cord out of a port: back on the shelf, its line free (pulled mid-call, the caller is cut off)
        void PullCord(int line)
        {
            bool talking = EveningBoard.OnLine(s, line) is not null;
            if (EveningBoard.Pull(s, line) is null) return;
            Sfx.Play("sw.jumper.out", at);
            Tip(talking ? "cutoff" : "cordpull");
        }
        switch (hot.Kind)
        {
            case Spot.Probe: Take(Hand.Probe); break;
            case Spot.TestSet: Take(Hand.TestSet); break;
            case Spot.Hook: Take(Hand.Wire); break;
            case Spot.DirtyHook: Take(Hand.Dirty); break;
            case Spot.Terminal when At(hot.Index) is { } p:
                if (_hand == Hand.Probe) { Sfx.Play("sw.probe", at); if (SwitchRules.ReadTag(s, p.CustomerId)) Tip("probe"); }
                else if (_hand == Hand.Wire) { _wireFrom = p.CustomerId; Sfx.Play("sw.jumper.in", at, db: -4); }
                else if (_hand == Hand.Dirty) { if (SwitchRules.HotWire(s, p.CustomerId)) { Sfx.Play("sw.jumper.in", at, pitch: 0.85f); _hand = Hand.Empty; Tip("hotwire"); } }
                else if (_hand == Hand.Empty) EmptyHandOn(p);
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
                    _hand = Hand.Empty; _cordLine = -1;
                }
                else Sfx.Play("ui.error", at, db: -10);
                break;
            case Spot.Port when _hand == Hand.Empty && SwitchRules.OnPort(s, hot.Index) is { } corded && EveningBoard.LineIn(s, corded.CustomerId) is var inPort and >= 0:
                PullCord(inPort);
                break;
            case Spot.Port when _hand == Hand.Empty && SwitchRules.OnPort(s, hot.Index) is { } bell && EveningBoard.LampOf(s, bell.CustomerId) == Lamp.Ringing:
                break;   // a ringing port wants a cord, not its jumper pulled
            case Spot.Port:
                if (_hand == Hand.TestSet) { bool good = SwitchRules.TestPort(s, hot.Index); Sfx.Play(good ? "sw.test.ok" : "sw.test.bad", at); if (!good) Tip("badport"); }
                else if (_hand == Hand.Wire && _wireFrom is not null)
                {
                    Sfx.Play("sw.jumper.in", at);
                    if (SwitchRules.Jumper(s, _wireFrom, hot.Index) is not null) Tip("pulled");
                    _hand = Hand.Empty; _wireFrom = null;
                }
                else if (_hand == Hand.Empty && SwitchRules.OnPort(s, hot.Index) is { } on) EmptyHandOn(on);
                break;
            case Spot.Switch:
                var tried = Sim.ThrowSwitch();
                _lastThrow = tried.ToDictionary(r => r.CustomerId, r => r.Result);
                _flash = 4;
                ThrowSounds(at, tried);
                if (_lastThrow.Count > 0) Tip(_lastThrow.Values.All(r => r == ThrowResult.Live) ? "thrown" : "thrownbad");
                break;
            case Spot.Panel: if (SwitchRules.AddPanel(s)) { Sfx.Play("tool.screw", at); Sfx.PlayAfter(0.5, "tool.screw", at); } break;
        }
    }

    /// <summary>Where a spot on the board is in the world (its sounds come from there).</summary>
    private Vector3 SpotAt(Hot hot) => ToGlobal(new Vector3(hot.Area.GetCenter().X, hot.Area.GetCenter().Y, Face));

    /// <summary>
    /// The big switch: a clunk, then a relay clicking over for each new line as it's tried, from its port; a crossed line
    /// murmurs, a dead one clicks faintly into nothing; if any came up live, you're paid.
    /// </summary>
    private void ThrowSounds(Vector3 at, List<(string CustomerId, ThrowResult Result)> tried)
    {
        Sfx.Play("sw.throw", at);
        for (int i = 0; i < tried.Count; i++)
        {
            var (id, result) = tried[i];
            double when = 0.35 + i * 0.16;
            var port = SwitchRules.Pos(Sim.State, id) is { Jumper: >= 0 } p ? ToGlobal(PortAt(p.Jumper)) : at;
            Sfx.PlayAfter(when, "sw.relay", port);
            if (result == ThrowResult.Crossed) Sfx.PlayAfter(when + 0.1, "line.crossed", port);
            else if (result == ThrowResult.Dead) Sfx.PlayAfter(when + 0.1, "line.dead", port, db: -8);
        }
        if (tried.Any(t => t.Result == ThrowResult.Live)) SoundCue.Coins(at, after: 0.6 + tried.Count * 0.16);   // a line live: the modem and the first month paid
    }

    /// <summary>What is in your hand and what to do with it (the phone's line when the crosshair is off the board).</summary>
    public string HandText() => _hand switch
    {
        Hand.Probe => "Tone probe in hand: touch a smudged tag to read it",
        Hand.TestSet => "Test set in hand: hold it to a port to see if the port is good",
        Hand.Wire => _wireFrom is null ? "Jumper in hand: touch a subscriber's terminal" : "Now touch the port the tag names",
        Hand.Dirty => "An old jumper in hand: touch a terminal to hot-wire it. Quick, and it will come back to you",
        Hand.Cord => $"Line {_cordLine + 1}'s cord in hand: plug it into the port whose lamp is flashing",
        _ => "",
    };

    private string Describe(Hot hot)
    {
        var s = Sim.State;
        string Person(BoardPosition p) => p.TagRead ? SwitchRules.Who(s, p)?.Name ?? "?" : "a smudged tag";
        string OnWire(BoardPosition p) =>
            p.Loose ? $"{Person(p)}: this jumper is loose. Click to push it home"
            : SwitchRules.IsLive(s, p) ? $"{Person(p)}: LIVE. Pulling this wire cuts them off"
            : p.Jumper >= 0 ? $"{Person(p)}: jumpered to {PortName(p.Jumper)}{(p.HotWired ? " with an old wire" : "")}, not yet tested. Click to pull it"
            : p.TagRead ? $"{Person(p)}: waiting. Their tag says port {PortName(p.AssignedPort)}" : "Smudged tag: use the tone probe";
        switch (hot.Kind)
        {
            case Spot.Probe: return _hand == Hand.Probe ? "Put the tone probe down" : "Pick up the tone probe (reads smudged tags)";
            case Spot.TestSet: return _hand == Hand.TestSet ? "Put the test set down" : "Pick up the test set (checks a port is good)";
            case Spot.Hook: return _hand == Hand.Wire ? "Hang the jumper back up" : "Take a jumper wire";
            case Spot.DirtyHook: return _hand == Hand.Dirty ? "Hang it back up" : "Take an old dirty jumper (hot-wire: fast, works today, trouble later)";
            case Spot.Switch: return SwitchRules.Pending(s).Any(p => p.Jumper >= 0) ? "Throw the test switch: try every new line" : "The test switch (nothing new is jumpered)";
            case Spot.Cord: return DescribeCord(hot.Index);
            case Spot.Panel: return SwitchRules.CanAddPanel(s) ? $"Bolt on another panel: ${SwitchRules.PanelPrice}, room for {SwitchRules.Size(s.Switch) + 8} subscribers" : $"Another panel is ${SwitchRules.PanelPrice}. You have ${s.Cash}";
            case Spot.Terminal:
                if (hot.Index >= B.Positions.Count) return "An empty terminal";
                var p = B.Positions[hot.Index];
                return _hand switch
                {
                    Hand.Probe => p.TagRead ? $"{Person(p)}: the tag is readable" : "Touch with the probe to read this tag",
                    Hand.Wire => $"Start the jumper at {Person(p)}",
                    Hand.Dirty => SwitchRules.IsLive(s, p) ? $"{Person(p)} is already live" : $"Hot-wire {Person(p)}",
                    _ => OnWire(p),
                };
            default:
                string port = $"Port {PortName(hot.Index)}";
                string state = SwitchRules.KnownGood(s, hot.Index) is { } good ? (good ? " (tested good)" : " (tested BAD)") : "";
                if (_hand == Hand.TestSet) return $"Test {port.ToLowerInvariant()}{state}";
                var sub = SwitchRules.OnPort(s, hot.Index);
                var lamp = sub is null ? Lamp.Off : EveningBoard.LampOf(s, sub.CustomerId);
                if (_hand == Hand.Cord)
                    return sub is null || !SwitchRules.IsLive(s, sub) ? $"{port}: nobody's line is live here"
                        : EveningBoard.LineIn(s, sub.CustomerId) >= 0 ? $"{Person(sub)}: a cord's already in"
                        : lamp == Lamp.Ringing ? $"Put {Person(sub)} through on line {_cordLine + 1}"
                        : $"Plug line {_cordLine + 1} into {Person(sub)}'s port (nobody's ringing there: it keeps the line busy)";
                if (_hand == Hand.Empty && sub is not null && EveningBoard.LineIn(s, sub.CustomerId) is var cin and >= 0)
                    return lamp == Lamp.Through ? $"{Person(sub)}: talking on line {cin + 1}. Pulling the cord cuts them off"
                        : $"{Person(sub)}: line {cin + 1}'s cord is in{(lamp == Lamp.HungUp ? ", and they've hung up" : "")}. Click to pull it";
                if (_hand == Hand.Empty && sub is not null && lamp == Lamp.Ringing)
                    return $"{Person(sub)}'s ringing: take a cord from the shelf under the rack";
                if (_hand == Hand.Wire && _wireFrom is not null)
                    return SwitchRules.OnPort(s, hot.Index) is { } taken && SwitchRules.IsLive(s, taken) ? $"{port}: {Person(taken)} is LIVE on it. Plugging here cuts them off" : $"Plug the jumper into {port.ToLowerInvariant()}{state}";
                return SwitchRules.OnPort(s, hot.Index) is { } on ? OnWire(on) : port + (SwitchRules.IsSpare(B, hot.Index) ? ", a spare: for someone whose own port is bad" : "") + state;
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

    /// <summary>What is in your hand follows the crosshair on the board, or sits in your hand when you look away; a jumper
    /// already started trails back to its terminal, stretching as far as you go.</summary>
    private void DrawHand()
    {
        foreach (var n in _handNode.GetChildren()) n.QueueFree();
        if (_hand == Hand.Empty) return;
        var at = _heldAt is { } w ? ToLocal(w) : new Vector3(_at.X, _at.Y, 0.16f);
        var lp = new LowPoly();
        // tools are held with their business end (the probe's tip, the test set's clips) at the cursor, tilted as if in a hand
        Node3D Held(string id, Vector3 tip, Func<Node3D> box)
        {
            var n = Props.Make(id, box);
            n.Rotation = new Vector3(0, 0, -0.5f);
            n.Position = at - n.Basis * tip;
            _handNode.AddChild(n);
            return n;
        }
        switch (_hand)
        {
            case Hand.Cord:
                var cordCol = CordColour(Math.Max(0, _cordLine));
                var cordPlug = Plug(cordCol);
                cordPlug.Position = at;
                _handNode.AddChild(cordPlug);
                var hole = HoleAt(Math.Max(0, _cordLine));
                var tail = at + new Vector3(0, 0, 0.016f);
                AddWire(_handNode, hole, tail, cordCol, Mathf.Clamp(0.06f * (tail - hole).Length() / 0.7f, 0.04f, 0.3f));
                break;
            case Hand.Probe:
                Held("tool.tone-probe", new Vector3(0.13f, 0, 0), () => new LowPoly().Box(Vector3.Zero, new Vector3(0.2f, 0.045f, 0.045f), new Color(0.95f, 0.8f, 0.15f)).Box(new Vector3(0.12f, 0, 0), new Vector3(0.05f, 0.018f, 0.018f), new Color(0.7f, 0.7f, 0.72f)).Instance());
                break;
            case Hand.TestSet:
                Held("tool.test-set", new Vector3(0.11f, -0.02f, 0), () => new LowPoly().Box(Vector3.Zero, new Vector3(0.16f, 0.06f, 0.06f), new Color(0.1f, 0.1f, 0.11f)).Instance());
                break;
            default:
                var col = _hand == Hand.Dirty ? Dirty : WireColours[B.Positions.FindIndex(p => p.CustomerId == _wireFrom) is >= 0 and var i ? i % WireColours.Length : 0];
                var plug = Plug(col);
                plug.Position = at;
                _handNode.AddChild(plug);
                var back = at + new Vector3(0, 0, 0.016f);
                if (_wireFrom is not null && B.Positions.FindIndex(p => p.CustomerId == _wireFrom) is >= 0 and var row)
                    AddWire(_handNode, TerminalAt(row) + new Vector3(0, 0, 0.015f), back, col, Mathf.Clamp(0.05f * (back - TerminalAt(row)).Length() / 0.7f, 0.03f, 0.25f));   // stretched out behind you, it sags more
                else lp.Box(at + new Vector3(0, -0.07f, 0.016f), new Vector3(0.012f, 0.12f, 0.012f), col);
                break;
        }
        _handNode.AddChild(lp.Instance());
    }
}
