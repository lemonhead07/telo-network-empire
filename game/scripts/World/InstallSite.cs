using Godot;
using Telo.Game.Audio;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.World;

/// <summary>
/// The physical side of a house install: the places on and in a house where you clip, screw, staple and plug.
/// It only shows the sim's <see cref="InstallJob"/> and passes clicks to it; what counts as done, slipped or faulty is decided there.
/// Lives in the house's local space (front door faces +Z). All placeholder boxes.
/// <para>
/// IN1, the standard and the house: beside the job's yellow marks, pale ones for the standard (two more clips, a drip loop, a
/// sealed box, wall plugs, the spare pair, the socket's second screw, staples every foot), each open once its stage is begun.
/// What this house needs of them shows on the house itself, its tells (<see cref="ShowHouse"/>): a bent aerial (wind), a green
/// stain down the wall (rain), cracked render, a trike by the door (children). Read the house; do what it needs.
/// </para>
/// </summary>
public partial class InstallSite : Node3D
{
    private sealed record Piece(InstallStep Step, int Index, Node3D Node);
    private sealed record Spot(InstallStep Step, int First, int Last, Interactable Hotspot, Node3D Ghost, bool Twist = false);
    /// <summary>One point of the standard: its pale mark, and the pieces it adds (shown once it's done).</summary>
    private sealed record StdSpot(int Index, Interactable Hotspot, Node3D Ghost, Node3D Piece);
    private readonly List<StdSpot> _std = new();
    private readonly HashSet<int> _stdKept = new();
    private StdSpot? _stdHold;
    private float _stdHoldT;
    private Node3D? _leadIn;        // the straight drop into the box: the drip loop takes its place once it is in (IN1)
    private Node3D? _drip;
    private Action<int>? _doStandard;
    private readonly Dictionary<HouseNeed, Node3D> _tells = new();

    /// <summary>Where a twist on each stage shows up (and is dealt with): beside the stage's first point.</summary>
    private readonly Dictionary<InstallStep, Vector3> _twistAt = new();
    private Spot? _twistSpot;
    private Node3D? _twistProp;

    /// <summary>A stage's progress as its ordinary points count it: the twist's action (if it's on this stage) comes first and isn't theirs.</summary>
    private int Done(Spot s) => _job is not { } j ? 0 : s.Twist ? j.Progress(s.Step) : j.Progress(s.Step) - j.TwistOffset(s.Step);

    private static readonly Color Black = new(0.06f, 0.06f, 0.07f), Grey = new(0.62f, 0.64f, 0.66f), Cream = new(0.9f, 0.88f, 0.8f),
        Beige = new(0.78f, 0.74f, 0.62f), Steel = new(0.75f, 0.77f, 0.8f);

    private readonly List<Piece> _pieces = new();
    private readonly List<Spot> _spots = new();
    private Interactable _phone = null!, _sheet = null!;
    private Node3D _sheetMesh = null!;
    private static readonly Vector3 EmptyLabel = new(0, 0.075f, -0.03f);   // above the printed lines on the blank sheet
    private Label3D _sheetText = null!;
    private Node3D? _signedStars;
    private Vector3 _sheetPos;
    /// <summary>The signed sheet on the board by the door (IN3): who signed and how many stars, until you take it for the spike.</summary>
    private (string Name, int Stars)? _signed;
    private InstallJob? _job;
    private Action<InstallStep>? _act;
    /// <summary>A termination let go (IN2): the stage, where in the hold (thousandths), and whether Shift was down.</summary>
    private Action<InstallStep, int, bool>? _terminate;
    /// <summary>Each terminating stage's screw: drawn turning and sinking while you hold, then where it was left.</summary>
    private readonly Dictionary<InstallStep, (Node3D Screw, Vector3 At, Vector3 Out)> _screws = new();
    private bool _seatHeard;
    /// <summary>How far tired hands shake the screwdriver, in metres (set by the game from the sim's tiredness).</summary>
    public static Func<float> Shake { get; set; } = () => 0f;
    /// <summary>Developer pictures only: no work marks drawn.</summary>
    public static bool DevNoMarks { get; set; }
    /// <summary>A tap isn't a termination: let go before this share of the hold and nothing happens.</summary>
    public const float MinLetGo = 0.2f;
    private static float SeatT => InstallJob.SeatAt / 1000f;
    private Action? _signOff;
    private Func<Tools> _onSite = () => Tools.All;
    private Func<Tools, string> _kitNames = t => t.ToString();
    private string _testNote = "";
    private readonly Dictionary<Node3D, Transform3D> _square = new();
    private readonly HashSet<InstallStep> _crooked = new();
    private double _t;
    /// <summary>The spot E is held on now, and how far through (0..1): its piece slides into place as you work (HO1, no bar).</summary>
    private Spot? _holdSpot;
    private float _holdT;
    private Node3D _phoneProp = null!;
    private Vector3 _phoneHome;
    /// <summary>Real seconds of holding for a step of this many game minutes. Set by the game.</summary>
    public static Func<int, float> HoldFor { get; set; } = minutes => minutes * 0.33f;

    /// <summary>Where the player works on a step (for the walking player and automated checks).</summary>
    /// A stage with several clicks (three clips along the lead-in, three staples along the skirting) has a point for each:
    /// this is the one for the next click, not always the first.
    public Interactable? SpotFor(InstallStep step) =>
        (_spots.FirstOrDefault(x => x.Step == step && Done(x) >= x.First && Done(x) <= x.Last)
         ?? _spots.FirstOrDefault(x => x.Step == step && !x.Twist))?.Hotspot;
    public Interactable Phone => _phone;
    public Interactable Sheet => _sheet;

    /// <summary>The install here is finished: wire, socket and modem are part of the house now.</summary>
    public bool Fitted { get; private set; }
    public bool Active => _job is not null;
    /// <summary>The standard's point with this id (for automated checks), or null.</summary>
    public Interactable? StandardSpot(string id) => _std.FirstOrDefault(x => InstallJob.Standard[x.Index].Id == id)?.Hotspot;
    /// <summary>Work points in the order a careful installer uses them (for automated checks).</summary>
    public IEnumerable<Interactable> WorkOrder => _spots.SelectMany(s => Enumerable.Repeat(s.Hotspot, s.Last - s.First + 1)).Append(_phone).Append(_sheet);

    public InstallSite(float wallH, float floorY, float poleDist)
    {
        Name = "InstallSite";
        float f = floorY;

        // --- outside: down the front wall, left of the window ---
        float x = -3.6f, z = 3.53f;
        Vector3 pole = new(x, 6.5f, poleDist), p1 = new(x, Mathf.Min(wallH - 0.35f, 2.7f), z), p2 = new(x, 2.0f, z), p3 = new(x, 1.35f, z), jb = new(x, 0.85f, z + 0.03f);
        AddPiece(InstallStep.DropWire, 0, P("install.wall-clip", p1, new Vector3(0.08f, 0.08f, 0.06f), Steel), Wire(pole, p1));
        AddPiece(InstallStep.DropWire, 1, P("install.wall-clip", p2, new Vector3(0.08f, 0.05f, 0.05f), Steel), Wire(p1, p2));
        AddPiece(InstallStep.DropWire, 2, P("install.wall-clip", p3, new Vector3(0.08f, 0.05f, 0.05f), Steel), Wire(p2, p3), _leadIn = Wire(p3, jb));
        Point(InstallStep.DropWire, 0, 0, p1); Point(InstallStep.DropWire, 1, 1, p2); Point(InstallStep.DropWire, 2, 2, p3);
        AddPiece(InstallStep.JunctionBox, 0, P("install.junction-box", jb, new Vector3(0.2f, 0.26f, 0.06f), Grey));
        AddPiece(InstallStep.JunctionBox, 1, P("install.junction-cover", jb + new Vector3(0, 0, 0.04f), new Vector3(0.22f, 0.28f, 0.03f), Cream));
        Point(InstallStep.JunctionBox, 0, 1, jb);
        Screw(InstallStep.JunctionBox, jb + new Vector3(0.0f, 0.04f, 0.03f), Vector3.Back);

        // --- inside: through the wall, along the left skirting to a socket by the hall table ---
        float wx = -3.77f, sk = f + 0.1f;
        Vector3 entry = new(x, 0.85f, 3.28f), corner = new(wx, sk, 3.26f), s1 = new(wx, sk, 2.5f), s2 = new(wx, sk, 1.6f), s3 = new(wx, sk, 0.8f),
            socket = new(wx, f + 0.4f, 0.3f), modem = new(-3.35f, f + 0.74f, -0.75f), phone = new(-3.35f, f + 0.76f, -0.25f);
        AddPiece(InstallStep.Socket, 0, P("install.socket-back", socket, new Vector3(0.03f, 0.1f, 0.1f), Grey));
        AddPiece(InstallStep.Socket, 1, P("install.socket-face", socket + new Vector3(0.02f, 0, 0), new Vector3(0.02f, 0.12f, 0.12f), Cream));
        Point(InstallStep.Socket, 0, 1, socket);
        Screw(InstallStep.Socket, socket + new Vector3(0.015f, 0.02f, 0), Vector3.Right);
        AddPiece(InstallStep.Cable, 0, Wire(entry, corner), Wire(corner, s1), Staple(s1));
        AddPiece(InstallStep.Cable, 1, Wire(s1, s2), Staple(s2));
        AddPiece(InstallStep.Cable, 2, Wire(s2, s3), Staple(s3), Wire(s3, new Vector3(wx, sk, 0.3f)), Wire(new Vector3(wx, sk, 0.3f), socket));
        Point(InstallStep.Cable, 0, 0, s1); Point(InstallStep.Cable, 1, 1, s2); Point(InstallStep.Cable, 2, 2, s3);
        AddPiece(InstallStep.Modem, 0, P("install.modem", modem, new Vector3(0.3f, 0.07f, 0.22f), Beige), Wire(socket, modem + new Vector3(-0.1f, 0, 0.1f)),
            Props.HasModel("install.modem") ? new Node3D() : Box(modem + new Vector3(-0.1f, 0.04f, 0.06f), new Vector3(0.02f, 0.012f, 0.02f), new Color(0.9f, 0.2f, 0.15f))); // the model has its own lights
        Point(InstallStep.Modem, 0, 0, modem);
        _twistAt[InstallStep.DropWire] = new Vector3(x + 0.9f, 0.6f, z + 0.9f);       // ivy at the foot of the wall, the dog in the garden
        _twistAt[InstallStep.JunctionBox] = jb + new Vector3(0.4f, 0.1f, 0.12f);       // the old box, the wasps
        _twistAt[InstallStep.Socket] = socket + new Vector3(0.35f, 0.25f, 0);          // the kettle
        _twistAt[InstallStep.Cable] = s1 + new Vector3(0.3f, 0.35f, 0);                // the new wallpaper

        // ---- the standard (IN1): each point's pieces, and its pale mark a hand's width from the job's own ----
        var clipA = new Vector3(x, (p1.Y + p2.Y) / 2, z); var clipB = new Vector3(x, (p2.Y + p3.Y) / 2, z);
        Std("clips", clipB + new Vector3(0.0f, 0, 0.04f),
            P("install.wall-clip", clipA, new Vector3(0.07f, 0.045f, 0.045f), Steel), P("install.wall-clip", clipB, new Vector3(0.07f, 0.045f, 0.045f), Steel));
        // the drip loop: the lead-in dips below the box and comes up into it, so rain drips off the bottom of the loop
        Vector3 d0 = p3 + new Vector3(0.0f, -0.05f, 0.02f), d1 = new(x + 0.16f, 0.98f, z + 0.03f), d2 = new(x + 0.2f, 0.62f, z + 0.03f), d3 = new(x + 0.06f, 0.6f, z + 0.03f), d4 = jb + new Vector3(0.04f, -0.13f, 0.02f);
        Std("drip", new Vector3(x + 0.32f, 1.2f, z + 0.05f), Wire(d0, d1), Wire(d1, d2), Wire(d2, d3), Wire(d3, d4));
        var silicone = new Color(0.93f, 0.93f, 0.9f);
        Std("seal", jb + new Vector3(0, -0.3f, 0.03f),
            Box(jb + new Vector3(0, 0.145f, 0.005f), new Vector3(0.23f, 0.018f, 0.075f), silicone), Box(jb + new Vector3(0, -0.145f, 0.005f), new Vector3(0.23f, 0.018f, 0.075f), silicone),
            Box(jb + new Vector3(-0.112f, 0, 0.005f), new Vector3(0.018f, 0.29f, 0.075f), silicone), Box(jb + new Vector3(0.112f, 0, 0.005f), new Vector3(0.018f, 0.29f, 0.075f), silicone));
        var plugRim = new Color(0.85f, 0.7f, 0.2f);
        Std("plugs", jb + new Vector3(-0.32f, 0.1f, 0.03f), new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) }
            .Select(c => (Node3D)Box(jb + new Vector3(c.Item1 * 0.085f, c.Item2 * 0.115f, 0.06f), new Vector3(0.018f, 0.018f, 0.012f), plugRim)).ToArray());
        Std("spare", jb + new Vector3(0.32f, -0.05f, 0.03f),
            Box(jb + new Vector3(0.05f, -0.175f, 0.03f), new Vector3(0.01f, 0.07f, 0.01f), new Color(0.95f, 0.55f, 0.1f)),
            Box(jb + new Vector3(0.066f, -0.175f, 0.03f), new Vector3(0.01f, 0.07f, 0.01f), new Color(0.95f, 0.95f, 0.95f)),
            Box(jb + new Vector3(0.058f, -0.22f, 0.03f), new Vector3(0.04f, 0.025f, 0.004f), new Color(0.98f, 0.85f, 0.2f)));   // a tag: SPARE
        Std("screw", socket + new Vector3(0.05f, 0.3f, 0),
            Box(socket + new Vector3(0.033f, -0.042f, 0), new Vector3(0.006f, 0.014f, 0.014f), Steel));
        Std("staples", new Vector3(wx + 0.04f, sk, 2.05f),
            Staple(new Vector3(wx, sk, 2.9f)), Staple(new Vector3(wx, sk, 2.05f)), Staple(new Vector3(wx, sk, 1.2f)), Staple(new Vector3(wx, sk, 0.5f)));
        BuildTells(wallH);
        // HO4: where a repairer opens up each part of the line
        BuildChecks(new Dictionary<InstallStep, Vector3>
        {
            [InstallStep.Socket] = socket + new Vector3(0.06f, 0.16f, 0), [InstallStep.Cable] = s2 + new Vector3(0.06f, 0.08f, 0),
            [InstallStep.JunctionBox] = jb + new Vector3(0, 0.2f, 0.06f), [InstallStep.DropWire] = p2 + new Vector3(0, 0, 0.08f),
        });

        // the customer's own telephone: always there; during a job it is how you test
        var phoneProp = Props.Make("install.telephone", () => new LowPoly().Box(Vector3.Zero, new Vector3(0.2f, 0.1f, 0.22f), new Color(0.5f, 0.12f, 0.1f))
            .Box(new Vector3(0, 0.07f, 0), new Vector3(0.24f, 0.05f, 0.07f), new Color(0.42f, 0.1f, 0.08f)).Instance());
        phoneProp.Position = phone;
        AddChild(phoneProp);
        _phoneProp = phoneProp; _phoneHome = phone;
        _phone = Hotspot(phone, new Vector3(0.34f, 0.3f, 0.34f));
        _phone.Prompt = () => RepairPhonePrompt() ?? PhonePrompt();
        _phone.CanUse = () => _job is { CanFinish: true } || RepairPhoneReady();
        _phone.OnUse = () =>
        {
            if (_job is { CanFinish: true }) _act?.Invoke(InstallStep.Test);
            else if (RepairPhoneReady()) _listen?.Invoke();
        };
        _phone.HoldSeconds = () => _job is { CanFinish: true } || RepairPhoneReady() ? HoldFor(InstallJob.TestMinutes) : 0f;
        _phone.StartSound = () => "line.hook";   // lift the handset, listen (quiet), and what you hear is the test's result (NoteTest)
        _phone.HoldSound = () => null;
        _phone.DoneSound = () => null;
        // the telephone lifts a little in your hand while you listen (no bar: HO1)
        _phone.OnHold = t => _phoneProp.Position = _phoneHome + new Vector3(0, 0.05f * Mathf.Sin(Mathf.Min(t * 4, 1) * Mathf.Pi / 2), 0);

        // the job sheet hangs by the door while you work
        var sheetPos = new Vector3(1.25f, f + 1.4f, 3.27f);
        _sheetMesh = new Node3D();
        var board = Props.Make("install.job-sheet", () => new LowPoly().Box(Vector3.Zero, new Vector3(0.3f, 0.4f, 0.03f), new Color(0.45f, 0.3f, 0.18f))
            .Box(new Vector3(0, -0.02f, -0.02f), new Vector3(0.26f, 0.33f, 0.01f), new Color(0.95f, 0.93f, 0.86f)).Instance());
        board.Position = sheetPos;
        _sheetMesh.AddChild(board);
        _sheetPos = sheetPos;
        _sheetText = new Label3D { Text = "JOB\nSHEET", Position = sheetPos + EmptyLabel, RotationDegrees = new Vector3(0, 180, 0), FontSize = 48, PixelSize = 0.0012f, Modulate = Black, OutlineSize = 0,
            Width = 200, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _sheetMesh.AddChild(_sheetText);
        AddChild(_sheetMesh);
        _sheet = Hotspot(sheetPos, new Vector3(0.4f, 0.5f, 0.2f));
        _sheet.Prompt = SheetPrompt;
        _sheet.CanUse = () => _job is { CanFinish: true } || _signed is not null;
        _sheet.OnUse = () =>
        {
            if (_job is { CanFinish: true }) { Sfx.Play("paper.slip", _sheet.GlobalPosition); _signOff?.Invoke(); }
            else if (_signed is not null) { Sfx.Play("paper.page", _sheet.GlobalPosition); ClearSigned(); }   // folded into your pocket, for the spike
        };

        Sync();
    }

    // ---- driven by GameRoot ------------------------------------------------------------------
    /// <param name="onSite">Kit the player has with them right now.</param>
    /// <param name="standard">Do the standard's point with this index (<see cref="InstallJob.Standard"/>).</param>
    public void Begin(InstallJob job, Action<InstallStep> act, Action<InstallStep, int, bool> terminate, Action<int> standard, Action signOff, Func<Tools> onSite, Func<Tools, string> kitNames)
    {
        ClearSigned();
        _job = job; _act = act; _terminate = terminate; _doStandard = standard; _signOff = signOff; _onSite = onSite; _kitNames = kitNames; _testNote = "";
        _stdKept.Clear();
        ClearTwist();
        if (job.Twist is { } t && _twistAt.TryGetValue(t.Stage, out var at))
        {
            // the twist as a labelled placeholder box (models later), with its own point to deal with it
            _twistProp = new Node3D();
            _twistProp.AddChild(Box(at, new Vector3(0.45f, 0.45f, 0.3f), new Color(0.35f, 0.55f, 0.25f)));
            _twistProp.AddChild(new Label3D { Text = t.Title, Position = at + new Vector3(0, 0.45f, 0), FontSize = 40, PixelSize = 0.003f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new Color(1f, 0.95f, 0.8f), OutlineSize = 8 });
            AddChild(_twistProp);
            Point(t.Stage, 0, 0, at + new Vector3(0, 0.3f, 0.2f), twist: true);
            _twistSpot = _spots[^1];
        }
        Sync();
    }

    private void ClearTwist()
    {
        _twistProp?.QueueFree(); _twistProp = null;
        if (_twistSpot is { } old) { _spots.Remove(old); old.Hotspot.QueueFree(); old.Ghost.QueueFree(); _twistSpot = null; }
    }

    /// <summary>Job signed off (or the house already had its line when the game loaded).</summary>
    public void ShowFitted()
    {
        if (_job is { } done)
        {
            foreach (var d in InstallJob.Steps.Where(d => done.IsRushed(d.Step))) _crooked.Add(d.Step);   // a slip stays visible
            foreach (var p in _std.Where(p => done.StandardDone(p.Index))) _stdKept.Add(p.Index);         // and so does the standard
        }
        _job = null; Fitted = true;
        ClearTwist();
        Sync();
        if (IsInsideTree())
        {
            var p = _phoneProp is not null && IsInstanceValid(_phoneProp) ? _phoneProp.GlobalPosition : GlobalPosition;
            Juice.PopScale(_phoneProp, 1.24f, 0.28f);
            Juice.RingPulse(p + Vector3.Up * 0.1f, new Color(1.0f, 0.82f, 0.24f), 0.95f, 0.55f, GlobalBasis.Y);
            Juice.ConfettiBurst(p + Vector3.Up * 0.35f, 18);
            Sfx.Play("build.complete.pop", p);
            TownVoice.SayAt("install_ok", p, 8f, 14f);
        }
    }

    public void NoteTest(InstallTestResult r)
    {
        _testNote = r.DialTone ? "Dial tone. Clear as a bell." : r.FaultAt is { } s ? $"No dial tone. Something is wrong at the {Telo.Sim.Core.Words.Mid(InstallJob.Def(s).Title)}: redo it." : "";
        // what the handset says: dial tone, and the modem on the table answering down the line; or a click and nothing
        if (r.DialTone)
        {
            SoundCue.PlayFor("line.dial", _phone, 1.4);
            Sfx.PlayAfter(1.5, "line.modem", _phone.GlobalPosition, db: -4);
            Juice.ArcFlash(_phone.GlobalPosition + Vector3.Up * 0.15f, new Color(0.35f, 0.98f, 0.62f), 2.5f, 0.25f, 3.0f);
            Juice.Sparks(_phone.GlobalPosition + Vector3.Up * 0.08f, Vector3.Up, 8, new Color(1.0f, 0.86f, 0.35f));
        }
        else Sfx.Play("line.dead", _phone.GlobalPosition);
        Sfx.PlayAfter(r.DialTone ? 1.45 : 1.2, "line.hook", _phone.GlobalPosition);   // handset back on its cradle
    }

    // ---- what each step sounds like (EA7) ----------------------------------------------------------
    /// <summary>The tool at work while E is held on a step (or on this house's twist).</summary>
    private string ToolFor(Spot s) => s.Twist
        ? _job?.Twist?.Id switch { "ivy" => "tool.cable", "old-box" => "tool.screw", "wallpaper" => "tool.clip", _ => "work.tick" }
        : s.Step switch
        {
            InstallStep.DropWire => "tool.cable",
            InstallStep.JunctionBox => "tool.screw",
            InstallStep.Socket => "tool.drill",
            InstallStep.Cable => "tool.staple",
            _ => "work.tick",   // the modem: unboxed and plugged in, heard as it clips home
        };

    /// <summary>When the step is done: the socket screwed to the wall, the modem's plug clipped home; otherwise the usual click.</summary>
    private static string DoneFor(Spot s) => s.Twist ? "work.done" : s.Step switch
    {
        InstallStep.Socket => "tool.screw",
        InstallStep.Modem => "tool.clip",
        _ => "work.done",
    };

    public void Sync()
    {
        foreach (var p in _pieces)
        {
            p.Node.Visible = Fitted || (_job is not null && _job.Progress(p.Step) - _job.TwistOffset(p.Step) > p.Index);
            // mistakes show: a stage that slipped hangs crooked
            bool crooked = _job?.IsRushed(p.Step) ?? _crooked.Contains(p.Step);
            foreach (var child in p.Node.GetChildren().OfType<Node3D>())
                if (_square.TryGetValue(child, out var square))
                    child.Transform = crooked ? square * new Transform3D(new Basis(Vector3.Back, 0.2f) * new Basis(Vector3.Right, 0.12f), new Vector3(0, -0.015f, 0)) : square;
        }
        foreach (var s in _spots)
        {
            s.Ghost.Visible = _job is not null && Done(s) <= s.Last;
            s.Hotspot.CollisionLayer = _job is not null ? 2u : 0u;
        }
        foreach (var (step, sc) in _screws)
        {
            // left where the hand left it: flush, standing proud (loose) or sunk and crooked (nicked); under the cover once it's on
            bool terminated = _job is { } jt && jt.Progress(step) > jt.TwistOffset(step) && !jt.IsDone(step);
            sc.Screw.Visible = terminated;
            if (terminated) PoseScrew(step, _job!.SeatOf(step) switch { Seat.Loose => 0.45f, Seat.Nicked => 1f, _ => SeatT }, 0f);
        }
        foreach (var p in _std)
        {
            bool open = (_job is { } j && j.StandardOpen(p.Index)) || _callbackIndex == p.Index;   // a callback: its one point (IN3, HO4)
            p.Piece.Visible = _job is { } jd ? jd.StandardDone(p.Index) || (p == _stdHold && _stdHoldT > 0) : (Fitted && _stdKept.Contains(p.Index)) || (p == _stdHold && _stdHoldT > 0);
            p.Ghost.Visible = open && p != _stdHold;
            p.Hotspot.CollisionLayer = open ? 2u : 0u;
        }
        if (_leadIn is not null) _leadIn.Visible = _drip is not { Visible: true };
        // the twist goes once it's been dealt with
        if (_twistProp is not null && _job?.Twist is { } t) _twistProp.Visible = _job.Progress(t.Stage) == 0;
        _phone.CollisionLayer = _job is not null || _repair is not null ? 2u : 0u;
        _sheet.CollisionLayer = _job is not null || _signed is not null ? 2u : 0u;
        _sheetMesh.Visible = _job is not null || _signed is not null;
        SyncRepair();
    }

    /// <summary>The marker for the step that is next pulses; the ones after it wait, small. While E is held it shrinks away.</summary>
    public override void _Process(double delta)
    {
        if (_job is null && _repair is null && _callbackIndex is null) return;
        _t += delta;
        ProcessRepair();
        if (_job is null) { foreach (var p in _std) p.Ghost.Scale = Vector3.One * (0.9f + 0.12f * (float)Math.Sin(_t * 2.2 + p.Index)); return; }
        foreach (var s in _spots)
            s.Ghost.Visible = !DevNoMarks && _job is not null && Done(s) <= s.Last && !(s == _holdSpot && Terminating(s));   // on a screw, the screw is the gauge
        foreach (var s in _spots)
            s.Ghost.Scale = Vector3.One * (s == _holdSpot ? Mathf.Lerp(1.1f, 0.15f, _holdT)
                : SpotTurn(s) ? 1.25f + 0.3f * (float)Math.Sin(_t * 6) : 0.55f);
        foreach (var p in _std) p.Ghost.Scale = Vector3.One * (0.9f + 0.12f * (float)Math.Sin(_t * 2.2 + p.Index));   // the standard breathes; the job pulses
    }

    /// <summary>
    /// No bar (HO1): while E is held on a spot, the piece that step fits (the clip, the box, the socket) comes in from a
    /// hand's width away and settles into place; let go and it goes back. The step itself is still done by the sim.
    /// </summary>
    private void HoldPiece(Spot spot, float t)
    {
        if (t <= 0)
        {
            _seatHeard = false;
            if (_holdSpot == spot) { _holdSpot = null; _holdT = 0; Sync(); }
            return;
        }
        _holdSpot = spot; _holdT = t;
        if (_job is null) return;
        if (!spot.Twist && _job.TerminationNext(spot.Step) && _screws.ContainsKey(spot.Step))
        {
            PoseScrew(spot.Step, t, Shake());
            if (t >= SeatT && !_seatHeard) { _seatHeard = true; Sfx.Play("tool.clip", _screws[spot.Step].Screw.GlobalPosition, db: 2); }   // flush: the click
        }
        int index = _job.Progress(spot.Step) - _job.TwistOffset(spot.Step);
        var piece = _pieces.FirstOrDefault(p => p.Step == spot.Step && p.Index == index);
        if (piece is null) return;
        float e = 1 - (1 - t) * (1 - t);
        piece.Node.Visible = true;
        foreach (var child in piece.Node.GetChildren().OfType<Node3D>())
            if (_square.TryGetValue(child, out var square))
                child.Transform = new Transform3D(square.Basis.Scaled(Vector3.One * Mathf.Lerp(0.7f, 1f, e)), square.Origin + new Vector3(0, 0.12f * (1 - e), 0));
    }

    // ---- the terminations (IN2) -------------------------------------------------------------------
    /// <summary>Developer pictures (--shots=screw): the stage's spot as if E were held to <paramref name="t"/>, and where its screw is.</summary>
    public Vector3? DevHold(InstallStep step, float t)
    {
        if (_spots.FirstOrDefault(x => x.Step == step && !x.Twist) is not { } spot || !_screws.TryGetValue(step, out var sc)) return null;
        HoldPiece(spot, t);
        return sc.Screw.GlobalPosition;
    }

    private bool Terminating(Spot s) => !s.Twist && _job is { } j && j.TerminationNext(s.Step) && _screws.ContainsKey(s.Step) && SpotReady(s);

    /// <summary>A terminal screw: a brass head with its slot, on a short shank, pointing out along <paramref name="outward"/>.</summary>
    private void Screw(InstallStep step, Vector3 at, Vector3 outward)
    {
        var brass = new Color(0.78f, 0.66f, 0.32f);
        var mesh = new LowPoly()
            .Cylinder(new Vector3(0, -0.02f, 0), 0.0035f, 0.0035f, 0.02f, 6, Steel)
            .Cylinder(Vector3.Zero, 0.014f, 0.012f, 0.005f, 8, brass)
            .Box(new Vector3(0, 0.0052f, 0), new Vector3(0.022f, 0.0018f, 0.0032f), new Color(0.25f, 0.2f, 0.1f))
            .Instance("TermScrew");
        var screw = new Node3D { Name = $"Screw-{step}", Visible = false };
        screw.AddChild(mesh);
        AddChild(screw);
        _screws[step] = (screw, at, outward);
    }

    /// <summary>
    /// The screw at <paramref name="t"/> of the hold: turning in from two centimetres proud, flush at the seat, then on past it,
    /// sinking and tipping as it bites the wire. <paramref name="shake"/> is tired hands (metres either way).
    /// </summary>
    private void PoseScrew(InstallStep step, float t, float shake)
    {
        var (screw, at, outward) = _screws[step];
        float proud = t <= SeatT ? Mathf.Lerp(0.018f, 0f, t / SeatT) : Mathf.Lerp(0f, -0.003f, (t - SeatT) / (1 - SeatT));
        float tip = t > SeatT ? 0.35f * (t - SeatT) / (1 - SeatT) : 0f;
        var up = outward.Normalized();
        var side = Mathf.Abs(up.Dot(Vector3.Up)) > 0.9f ? Vector3.Right : Vector3.Up;
        var x = side.Cross(up).Normalized(); var z = x.Cross(up).Normalized();
        var basis = new Basis(x, up, z) * new Basis(Vector3.Up, t * 14f) * new Basis(Vector3.Right, tip);
        var jitter = shake > 0 ? (x * (GD.Randf() - 0.5f) + z * (GD.Randf() - 0.5f)) * 2 * shake : Vector3.Zero;
        screw.Transform = new Transform3D(basis, at + up * proud + jitter);
        screw.Visible = true;
    }

    // ---- prompts -----------------------------------------------------------------------------
    private string SpotPrompt(Spot s)
    {
        if (_job is not { } j) return "";
        var d = InstallJob.Def(s.Step);
        int done = Done(s);
        if (done > s.Last) return s.Twist ? $"{j.Twist!.Title}: dealt with" : $"{d.Title}: done";
        if (j.CanDo(s.Step) && done >= s.First && j.Missing(s.Step, _onSite()) is var missing && missing != Tools.None)
            return $"{j.VerbFor(s.Step)}: you need {_kitNames(missing)} here (from the van)";
        if (!s.Twist && j.TerminationNext(s.Step))
            return $"{(j.KnownFault == s.Step ? "Redo: " : "")}{j.VerbFor(s.Step)}: terminate the pair. Let go as the screw seats (Shift: quicker)";
        if (j.CanDo(s.Step) && done >= s.First)
            return $"{(j.KnownFault == s.Step ? "Redo: " : "")}{j.VerbFor(s.Step)} ({j.Progress(s.Step) + 1} of {j.Clicks(s.Step)})";
        var first = j.NextStep is { } n ? InstallJob.Def(n) : d;
        return first.Step == s.Step ? $"{d.Title}: do the one before this first" : $"First: {Telo.Sim.Core.Words.Mid(first.Verb)} ({(first.Outside ? "outside" : "inside")})";
    }

    private bool SpotTurn(Spot s) => _job is { } j && j.CanDo(s.Step) && Done(s) >= s.First && Done(s) <= s.Last;
    private bool SpotReady(Spot s) => SpotTurn(s) && _job!.Missing(s.Step, _onSite()) == Tools.None;

    /// <summary>What each point of the standard is for: the house it matters on, in the trade's words.</summary>
    private static string StdWhy(StandardPoint p) => p.Id switch
    {
        "clips" => "where the wind gets at a lead-in",
        "drip" => "so the rain drips off the loop, not into the box",
        "seal" => "where the rain runs down the wall",
        "plugs" => "where the render is soft and a screw won't hold",
        "spare" => "for the extension they'll want one day",
        "screw" => "where little hands pull at things",
        "staples" => "where little hands, and dogs, pull at things",
        _ => "",
    };

    private string StdPrompt(StdSpot p)
    {
        if (_callbackIndex == p.Index)
        {
            var cb = InstallJob.Standard[p.Index];
            return (RepairJob.Needs & ~_onSite()) is var lack && lack != Tools.None ? $"Callback: {Telo.Sim.Core.Words.Mid(cb.Verb)}: you need {_kitNames(lack)} here (from the van)"
                : $"Callback: {Telo.Sim.Core.Words.Mid(cb.Verb)}, as the job sheet asked ({_callbackMinutes} min)";
        }
        if (_job is not { } j) return "";
        var def = InstallJob.Standard[p.Index];
        if (j.StandardDone(p.Index)) return $"{def.Verb}: done";
        if ((def.Needs & ~_onSite()) is var missing && missing != Tools.None) return $"{def.Verb}: you need {_kitNames(missing)} here (from the van)";
        return $"The standard: {Telo.Sim.Core.Words.Mid(def.Verb)}, {StdWhy(def)} ({def.Minutes} min)";
    }

    private bool StdReady(StdSpot p) => _callbackIndex == p.Index ? (RepairJob.Needs & ~_onSite()) == Tools.None
        : _job is { } j && j.StandardOpen(p.Index) && (InstallJob.Standard[p.Index].Needs & ~_onSite()) == Tools.None;

    /// <summary>A point of the standard: its pieces (hidden until it's done) and its pale mark, which takes E like the job's own.</summary>
    private void Std(string id, Vector3 at, params Node3D[] parts)
    {
        int index = InstallJob.StandardIndex(id);
        var piece = new Node3D { Name = $"Std-{id}", Visible = false };
        if (id == "drip") _drip = piece;
        foreach (var part in parts) piece.AddChild(part);
        AddChild(piece);
        var ghost = new MeshInstance3D
        {
            Position = at, Mesh = new BoxMesh { Size = Vector3.One * 0.06f }, Visible = false,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.7f, 0.88f, 1f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(ghost);
        var hot = Hotspot(at, Vector3.One * 0.18f);
        var spot = new StdSpot(index, hot, ghost, piece);
        hot.Prompt = () => StdPrompt(spot);
        hot.CanUse = () => StdReady(spot);
        hot.OnUse = () => { if (!StdReady(spot)) return; if (_callbackIndex == index) _callback?.Invoke(); else _doStandard?.Invoke(index); };
        hot.HoldSeconds = () => !StdReady(spot) ? 0f : HoldFor(_callbackIndex == index ? _callbackMinutes : InstallJob.Standard[index].Minutes);
        // while E is held the pieces are on the wall (no bar: HO1); the tool is heard
        hot.OnHold = t =>
        {
            _stdHold = t > 0 ? spot : null; _stdHoldT = t;
            if (t > 0) { piece.Visible = true; ghost.Visible = false; if (piece == _drip && _leadIn is not null) _leadIn.Visible = false; }   // the pieces sit where they go while you work; let go and they go back
            else Sync();
        };
        hot.HoldSound = () => id switch { "drip" => "tool.cable", "staples" => "tool.staple", "plugs" => "tool.drill", "screw" or "spare" => "tool.screw", _ => "tool.clip" };
        hot.DoneSound = () => "work.done";
        _std.Add(spot);
    }

    // ---- the house's tells (IN1): what this house needs, on the house -----------------------------------
    private void BuildTells(float wallH)
    {
        var mast = new Color(0.55f, 0.57f, 0.6f);
        // wind: a TV aerial on a pole bracketed to the corner, its elements bent over by the gales
        var aerial = new Node3D { Name = "Tell-aerial" };
        var aerialModel = Props.Make("house.bent-aerial", () =>
        {
            var lp = new LowPoly().Box(new Vector3(0, 0.9f, 0), new Vector3(0.04f, 2.6f, 0.04f), mast)
                .Box(new Vector3(0, -0.2f, -0.06f), new Vector3(0.06f, 0.06f, 0.14f), mast).Box(new Vector3(0, 0.5f, -0.06f), new Vector3(0.06f, 0.06f, 0.14f), mast);
            return lp.Instance();
        });
        aerial.AddChild(aerialModel);
        if (!Props.HasModel("house.bent-aerial"))
        {
            // the boom and its elements, knocked askew: built separately so they can lean
            var boom = new LowPoly().Box(new Vector3(0, 0, 0.35f), new Vector3(0.03f, 0.03f, 0.9f), mast);
            for (int i = 0; i < 5; i++) boom.Box(new Vector3(0, 0, 0.05f + i * 0.17f), new Vector3(0.5f - i * 0.05f, 0.02f, 0.02f), mast);
            var head = boom.Instance();
            head.Position = new Vector3(0, 2.15f, 0);
            head.Rotation = new Vector3(0.75f, 0.6f, 0.9f);   // knocked over by the gales, hanging off the mast
            head.Scale = Vector3.One * 1.3f;
            aerial.AddChild(head);
        }
        aerial.Position = new Vector3(3.72f, wallH - 0.9f, 3.68f);
        aerial.Rotation = new Vector3(0.12f, 0, -0.1f);   // and the mast leaning with it
        Tell(HouseNeed.Exposed, aerial);

        // rain: a broken gutter end and the green-black stain it has run down the wall
        var stain = Props.Make("house.gutter-stain", () =>
        {
            var lp = new LowPoly();
            var green = new Color(0.6f, 0.62f, 0.5f); var dark = new Color(0.5f, 0.53f, 0.42f);   // a damp grey-green, not paint
            // runs of damp from the gutter's open end, ragged at the edges, pooling green at the foot of the wall
            (float X, float W, float Top, float Len, Color C)[] runs =
            {
                (0f, 0.22f, 0f, wallH * 0.5f, green), (0.1f, 0.08f, -0.1f, wallH * 0.85f, green), (-0.1f, 0.07f, -0.2f, wallH * 0.45f, green),
                (0.02f, 0.34f, -wallH * 0.45f, wallH * 0.55f, green), (-0.02f, 0.06f, -0.05f, wallH * 0.75f, dark), (0.06f, 0.04f, -0.3f, wallH * 0.6f, dark),
            };
            foreach (var r in runs) lp.Box(new Vector3(r.X, r.Top - r.Len / 2, 0), new Vector3(r.W, r.Len, 0.006f), r.C);
            lp.Box(new Vector3(0.02f, -wallH + 0.2f, 0.002f), new Vector3(0.5f, 0.4f, 0.006f), new Color(0.42f, 0.52f, 0.3f));   // moss where it pools
            lp.Box(new Vector3(0, 0.12f, 0.12f), new Vector3(0.36f, 0.1f, 0.14f), new Color(0.75f, 0.76f, 0.74f));                 // the gutter's open end
            return lp.Instance();
        });
        stain.Position = new Vector3(-1.12f, wallH - 0.05f, 3.585f);   // a leaking gutter joint between the window and the door
        Tell(HouseNeed.Wet, stain);

        // soft render: cracks spreading from the window corner, and a patch where it has come away
        var crack = new Color(0.22f, 0.2f, 0.18f);
        var cracks = Props.Make("house.cracked-render", () =>
        {
            var lp = new LowPoly();
            Vector3[] path = { new(0, 0, 0), new(0.12f, -0.22f, 0), new(0.05f, -0.45f, 0), new(0.18f, -0.7f, 0), new(0.1f, -1.0f, 0) };
            for (int i = 0; i + 1 < path.Length; i++)
            {
                var a = path[i]; var b = path[i + 1]; var mid = (a + b) / 2; float len = (b - a).Length();
                lp.Box(mid, new Vector3(0.024f, len, 0.006f), crack);   // a crack segment (leaned by the instance below)
            }
            lp.Box(new Vector3(0.3f, -1.3f, 0), new Vector3(0.34f, 0.24f, 0.008f), new Color(0.58f, 0.3f, 0.24f));   // the bare brick behind
            return lp.Instance();
        });
        cracks.Position = new Vector3(1.2f, 2.3f, 3.585f);
        cracks.Rotation = new Vector3(0, 0, 0.08f);
        Tell(HouseNeed.Render, cracks);

        // children: a trike left by the front step
        var red = new Color(0.8f, 0.15f, 0.12f); var tyre = new Color(0.08f, 0.08f, 0.09f);
        var trike = Props.Make("house.trike", () => new LowPoly()
            .Box(new Vector3(0, 0.28f, 0), new Vector3(0.05f, 0.05f, 0.5f), red)
            .Box(new Vector3(0, 0.42f, 0.05f), new Vector3(0.16f, 0.04f, 0.18f), new Color(0.15f, 0.15f, 0.15f))
            .Box(new Vector3(0, 0.45f, 0.26f), new Vector3(0.04f, 0.32f, 0.04f), red)
            .Box(new Vector3(0, 0.6f, 0.26f), new Vector3(0.36f, 0.03f, 0.03f), new Color(0.85f, 0.85f, 0.88f))
            .Box(new Vector3(0, 0.15f, 0.3f), new Vector3(0.05f, 0.3f, 0.3f), tyre)
            .Box(new Vector3(-0.2f, 0.1f, -0.2f), new Vector3(0.04f, 0.2f, 0.2f), tyre)
            .Box(new Vector3(0.2f, 0.1f, -0.2f), new Vector3(0.04f, 0.2f, 0.2f), tyre)
            .Box(new Vector3(0, 0.1f, -0.2f), new Vector3(0.4f, 0.03f, 0.03f), red)
            .Instance());
        trike.Position = new Vector3(1.25f, 0.02f, 4.5f);
        trike.Rotation = new Vector3(0, 0.6f, 0);
        Tell(HouseNeed.Busy, trike);
    }

    private void Tell(HouseNeed need, Node3D node)
    {
        node.Visible = false;
        AddChild(node);
        _tells[need] = node;
    }

    /// <summary>Show what this house needs of the standard, on the house (none in the first hour: <c>Simulation.HouseOf</c>).</summary>
    public void ShowHouse(HouseNeed need)
    {
        foreach (var (n, node) in _tells) node.Visible = (need & n) != 0;
    }

    private string PhonePrompt()
    {
        if (_job is not { } j) return "";
        if (!j.CanFinish) return _testNote.Length > 0 ? _testNote : "The telephone. Finish the wiring, then listen for dial tone";
        return j.Tested ? _testNote : "Lift the handset and listen for dial tone";
    }

    /// <summary>They looked it over and signed (IN3): the stars and their line on the board by the door, until you take it.</summary>
    public void ShowSigned(JobSheet sheet, string name)
    {
        ClearSigned();
        _signed = (name, sheet.Stars);
        _sheetText.Text = JobSheetLook.Words(sheet, name);
        _sheetText.FontSize = 19;
        _sheetText.Position = _sheetPos + new Vector3(0, 0.012f, -0.03f);
        _signedStars = JobSheetLook.Stars(sheet.Stars, _sheetPos + new Vector3(0, 0.09f, -0.031f), Vector3.Left, Vector3.Up, 0.014f);
        _sheetMesh.AddChild(_signedStars);
        Sync();
    }

    /// <summary>The signed sheet taken off the board (or left behind when you go: it's on the spike either way).</summary>
    public void ClearSigned()
    {
        if (_signed is null) return;
        _signed = null;
        _signedStars?.QueueFree(); _signedStars = null;
        _sheetText.Text = "JOB\nSHEET"; _sheetText.FontSize = 48; _sheetText.Position = _sheetPos + EmptyLabel;
        Sync();
    }

    private string SheetPrompt()
    {
        if (_job is null && _signed is { } signed) return $"{signed.Name} signed your job sheet: {signed.Stars} of 5 stars. Take it for the spike";
        if (_job is not { } j) return "";
        if (!j.CanFinish) return $"Job sheet for {j.CustomerName}. Next: {(j.NextStep is { } n ? Telo.Sim.Core.Words.Mid(InstallJob.Def(n).Verb) : "test")}";
        return j.Tested ? $"Sign off {Telo.Sim.Town.PeopleRules.Whose(j.CustomerName)} install (tested)" : $"Sign off {Telo.Sim.Town.PeopleRules.Whose(j.CustomerName)} install WITHOUT testing (or use their telephone first)";
    }

    // ---- building blocks ---------------------------------------------------------------------
    private void AddPiece(InstallStep step, int index, params Node3D[] parts)
    {
        var group = new Node3D();
        foreach (var p in parts) { group.AddChild(p); _square[p] = p.Transform; }
        AddChild(group);
        _pieces.Add(new Piece(step, index, group));
    }

    private void Point(InstallStep step, int first, int last, Vector3 pos, bool twist = false)
    {
        var ghost = new MeshInstance3D
        {
            Position = pos, Mesh = new BoxMesh { Size = Vector3.One * 0.1f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.82f, 0.15f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(ghost);
        var hot = Hotspot(pos, Vector3.One * 0.36f);
        var spot = new Spot(step, first, last, hot, ghost, twist);
        hot.Prompt = () => SpotPrompt(spot);
        hot.CanUse = () => SpotReady(spot);
        hot.OnUse = () => { if (SpotReady(spot)) _act?.Invoke(step); };
        hot.HoldSeconds = () => !SpotReady(spot) ? 0f
            : Terminating(spot) ? HoldFor(_job!.MinutesFor(step)) / SeatT * (Input.IsActionPressed("sprint") ? 0.5f : 1f)   // the seat comes when a plain step would end
            : HoldFor(_job!.MinutesFor(step));
        hot.OnHold = t => HoldPiece(spot, t);
        // a termination (IN2): judged by where you let go
        hot.LetsGo = () => Terminating(spot);
        hot.OnLetGo = t =>
        {
            if (t < MinLetGo || !Terminating(spot)) { Sync(); return; }
            if (t >= 1f) Sfx.Play("tool.thump", _screws[step].Screw.GlobalPosition, db: -6, pitch: 1.3f);   // held right through: the slot chews, the wire's nicked
            _terminate?.Invoke(step, Mathf.RoundToInt(t * 1000), Input.IsActionPressed("sprint"));
        };
        // the top clip of the lead-in is up the ladder: it rattles against the wall as you start
        hot.StartSound = () => !twist && step == InstallStep.DropWire && _job is { } j && j.Progress(step) == j.TwistOffset(step) ? "kit.ladder" : null;
        hot.HoldSound = () => Terminating(spot) && _holdT >= SeatT ? null : ToolFor(spot);   // seated: the driver goes quiet
        hot.DoneSound = () => DoneFor(spot);
        _spots.Add(spot);
    }

    private Interactable Hotspot(Vector3 pos, Vector3 size)
    {
        var it = new Interactable { Position = pos, CollisionLayer = 0, CollisionMask = 0 };
        it.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        AddChild(it);
        return it;
    }

    private static MeshInstance3D Box(Vector3 pos, Vector3 size, Color col)
    {
        var mi = new LowPoly().Box(Vector3.Zero, size, col).Instance();
        mi.Position = pos;
        return mi;
    }

    /// <summary>A named prop at <paramref name="pos"/>: its model if there is one, else the old box.</summary>
    private static Node3D P(string id, Vector3 pos, Vector3 size, Color col)
    {
        var n = Props.Make(id, () => new LowPoly().Box(Vector3.Zero, size, col).Instance());
        n.Position = pos;
        return n;
    }

    private static MeshInstance3D Staple(Vector3 pos) => Box(pos, new Vector3(0.02f, 0.05f, 0.03f), Steel);

    /// <summary>A thin black cable between two points.</summary>
    private static MeshInstance3D Wire(Vector3 a, Vector3 b, float thickness = 0.022f)
    {
        var d = b - a; float len = d.Length();
        var mi = new LowPoly().Box(Vector3.Zero, new Vector3(thickness, thickness, len), Black).Instance();
        var z = d / len;
        var up = Mathf.Abs(z.Y) > 0.95f ? Vector3.Right : Vector3.Up;
        var x = up.Cross(z).Normalized();
        mi.Transform = new Transform3D(new Basis(x, z.Cross(x), z), (a + b) / 2);
        mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return mi;
    }
}
