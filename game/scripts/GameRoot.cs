using Godot;
using Telo.Game.Audio;
using Telo.Game.Player;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Minigames.OddJob;
using Telo.Sim.Net;
using Telo.Sim.Planet;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>Composition root: loads content, owns the Simulation, builds the world, wires interactions. No game rules here.</summary>
public partial class GameRoot : Node3D
{
    /// <summary>
    /// Real seconds in a waking day (six in the morning till ten at night); the bed skips the night. The player picks
    /// 8, 12 or 16 minutes on the settings page (GameSettings). The game's pace is measured at 8, the default.
    /// </summary>
    public static float DayLengthSeconds => GameSettings.DayLengthSeconds;
    /// <summary>One hand-tuned world for now, so the planet is the same every time and content can be placed on it.</summary>
    public const ulong DefaultSeed = 1983;

    public Simulation Sim { get; private set; } = null!;
    private FirstPersonController _player = null!;
    private Hud _hud = null!;
    private PhoneView _phoneView = null!;
    private WorldScreen _phone = null!;
    private SwitchboardStation _switch = null!;
    private AlmanacView _almanac = null!;
    private NotebookView _notebook = null!;
    private BoardView _board = null!;
    private WorldScreen _boardScreen = null!;
    private Node3D _terminal = null!;
    private Interactable _terminalUse = null!;
    private WorldScreen _pipScreen = null!, _notebookScreen = null!;
    private float _minuteFrac;
    /// <summary>Screenshots stop the clock so people in the street hold still for the picture.</summary>
    private bool _holdClock;
    private Walkers _walkers = null!;
    /// <summary>Seconds into the day (which starts at six), as the sky and lamps want it. The sim owns the clock; this is a view of it.</summary>
    private float _dayClock
    {
        get => (Sim.State.Minute + _minuteFrac) / SleepRules.Bedtime * DayLengthSeconds;
        set { float m = Mathf.Clamp(value / DayLengthSeconds * SleepRules.Bedtime, 0, Clock.MinutesPerDay - 1); Sim.State.Minute = (int)m; _minuteFrac = m - (int)m; }
    }
    /// <summary>Real seconds of holding E for a job step of this many game minutes: as long as the clock says, within reason, and longer when you're tired.</summary>
    private float Hold(float minutes) => Mathf.Clamp(minutes * DayLengthSeconds / SleepRules.Bedtime, 0.8f, 6f) * SleepRules.WorkTimePermille(Sim.State) / 1000f;

    /// <summary>
    /// Where the sun is for a clock hour. Daylight is stretched over the waking day so most of it is light: the sun is up
    /// from six until nine at night, dusk is short, and the dark after ten belongs to people who should be in bed.
    /// </summary>
    private static float SkyHour(float h)
    {
        if (h < 6) h += 24;                                  // the small hours (only if you are still up)
        return h <= 21 ? 6f + (h - 6f) * 12f / 15f           // 06:00-21:00 -> sunrise to sunset
             : Mathf.Min(18f + (h - 21f) * 1.2f, 24f);       // 21:00-02:00 -> dusk, then night
    }
    private TicketRail _rail = null!;
    private WallCalendar _calendar = null!;
    private Timesheet _sheet = null!;
    private AdBoard _ads = null!;
    private readonly HashSet<string> _clipboard = new();
    private readonly Dictionary<string, StaffFigure> _figures = new();
    /// <summary>Automated checks ignore who is home and whether the shop is open.</summary>
    private bool _ignoreHours;
    private float _slowTick;
    private ContentDb _content = null!;
    private PlanetGen _planet = null!;
    private PlanetSky _sky = null!;
    private Town _town = null!;
    private Van _van = null!;
    private Cargo _cargo = null!;
    private PipTips _pip = null!;
    private OnboardingStep _lastStep;
    private Node3D? _roadBarrier;
    private LineRack _rack = null!;
    private HashSet<string>? _paged;
    /// <summary>Odd jobs being done by hand indoors, by lot: the task and the thing on the rug.</summary>
    private readonly Dictionary<string, (OddJobTask Task, Interactable Bench, Func<bool> Wanted)> _oddJobs = new();
    private readonly List<Action> _lineRefresh = new();
    private readonly List<(PremiseDef Premise, PoleLineView View)> _lines = new();
    /// <summary>Automated checks pretend all the kit is to hand.</summary>
    private bool _kitEverywhere;
    private Transform3D _cameraHome;
    private Tween? _lean;
    /// <summary>House installs under way, by lot. Not saved: a half-done job is simply started again.</summary>
    private Dictionary<string, InstallJob> _installs => Sim.Installs;   // the sim keeps the jobs; the houses show them

    private float Hour => (6f + _dayClock / DayLengthSeconds * SleepRules.Bedtime / 60f) % 24f;
    /// <summary>Something has the player's attention: a screen in the world, the title letter, PIP's handset held up (FrontDoor.cs), or the early-access card (Halden.cs).</summary>
    private bool AnyScreenOpen => _switch.IsOpen || _almanac.IsOpen || _notebook.IsOpen || _board.IsOpen || _frontDoor || _deviceUp || _cardView?.IsOpen == true;

    public override void _Ready()
    {
        InputSetup.Register();
        GameSettings.Apply();   // the player's window, graphics and volume (automated runs get the defaults)
        AddChild(new Telo.Game.Audio.Sfx());   // every sound, synthesised at startup (EA7, Audio/)
        InstallSite.HoldFor = minutes => Hold(minutes);
        _content = LoadContent();
        // developer flags count for the launch they came with; after Quit to title or a load the game starts as a player's would
        var args = _booted ? Array.Empty<string>() : OS.GetCmdlineUserArgs();
        _booted = true;
        _devRun = IsDevRun(args);
        ulong seed = args.FirstOrDefault(a => a.StartsWith("--seed=")) is { } sa ? ulong.Parse(sa["--seed=".Length..]) : DefaultSeed;
        bool loaded = _pendingState is not null;
        Sim = _pendingState is { } saved ? new Simulation(_content, saved) : Simulation.NewGame(_content, seed);
        _pendingState = null;
        _frontDoor = !_devRun && !loaded;   // the title comes up once the world behind it is built (FrontDoor.cs)
        Sim.Morning += WakeInBed;
        Sim.Morning += _ => _autosaveDue = true;   // written once the night is over (FrontDoor.cs)

        // The world: a small planet, built from the sim's pure terrain function.
        _planet = new PlanetGen(Sim.State.Seed);
        float radius = (float)_planet.RadiusM;
        PlanetBuilder.Build(this, _planet);
        _sky = new PlanetSky(); AddChild(_sky);
        _sky.Setup(radius, PlanetBuilder.ToGodot(_planet.Town.Dir));
        _town = TownBuilder.Build(this, _planet, _content);
        VillageLandmarks.Build(_town.Root, _planet);   // looks: each village's school, pub, chapel...
        foreach (var lot in _town.Lots) WireLot(lot);
        _ = BuildRoadsWhenPhysicsIsReady();
        BuildProjects();   // project sites (Projects.cs): shown once open to you

        _almanac = new AlmanacView { Sim = Sim };
        _notebook = new NotebookView { Sim = Sim };
        _board = new BoardView { Sim = Sim };
        BuildRoom(_town.Hq);
        foreach (var v in new ModalView[] { _almanac, _notebook, _board })
        {
            v.Opened += () => LeanInto(ScreenOf(v));
            v.Closed += LeanBack;
        }

        _player = new FirstPersonController { SeaRadius = radius, IsFrozen = () => AnyScreenOpen, StepSound = GroundSound };
        AddChild(_player);
        _player.GlobalTransform = _town.PlayerSpawn;

        _van = new Van { SeaRadius = radius, IsPaved = p => _planet.IsPaved(PlanetBuilder.ToSim(p)) };
        AddChild(_van);
        _van.GlobalTransform = _town.VanSpawn;
        _cargo = new Cargo(_van, _player, this, () => Sim.State.Modems - _installs.Values.Count(j => j.IsDone(InstallStep.Modem)), () => Sim.State.LineCards,
            () => Telo.Sim.Build.YardRules.OnVan(Sim.State));
        _van.Door.Prompt = () => _cargo.Held is { } h ? $"Put the {h.Label} back on the van" : "Drive the van";
        _van.Door.OnUse = () => { if (_cargo.Held is not null) _cargo.StowHeld(sound: true); else EnterVan(); };

        // people who walk (EA2c): out to Sol's or round to a neighbour, as their routine in the sim says
        _walkers = new Walkers(Sim, _content, _planet, _town)
        {
            Minute = () => Sim.State.Minute + _minuteFrac,
            RealSecondsPerMinute = () => DayLengthSeconds / SleepRules.Bedtime,
            WorkUnderWay = WorkUnderWay,
        };
        AddChild(_walkers);

        // what the ear is in: footsteps and the background read it (Audio/)
        Telo.Game.Audio.Sfx.Indoors = () => PlayerIndoors(_van.Driven ? _van.GlobalPosition : _player.GlobalPosition);
        Telo.Game.Audio.Sfx.Hour = () => Hour;
        Telo.Game.Audio.Sfx.Ear = () => GetViewport().GetCamera3D()?.GlobalPosition ?? _player.GlobalPosition;
        AddChild(NewAmbience());   // wind, birds, crickets, the sea, room tone, the hall (AudioHooks.cs)

        // The only overlay left: a small status strip. (Target: wall calendar, cash tin, pager.)
        var ui = new CanvasLayer();
        AddChild(ui);
        _hud = new Hud(); ui.AddChild(_hud);

        // PIP in your hand: the phone replaces the status strip and the bubbles (spine step 4, D34)
        _phoneView = new PhoneView { Sim = Sim };
        _phone = WorldScreen.Create(_phoneView, 0.24f, glows: true, onTop: true);
        _phone.Position = new Vector3(0.25f, -0.15f, -0.42f); _phone.RotationDegrees = new Vector3(6, -14, 0);
        _player.Camera.AddChild(_phone);
        _phoneView.Show(InterfaceTier.Terminal);
        SetUpDevice();   // the handset also comes up to show the pause page (FrontDoor.cs)
        _pip = new PipTips(_hud) { Phone = _phoneView };
        _lastStep = Onboarding.Current(Sim.State, _content);
        if (_lastStep == OnboardingStep.Enquiry && !_frontDoor) _pip.Once("hello");   // after the title, PIP says it once you start
        if (_lastStep == OnboardingStep.Free) _pip.Skip("customer", "van", "carry", "install", "step", "modem", "dial", "signed", "frame", "oddjob", "knock", "free");
        if (Sim.State.Staff > 0) _pip.Skip("canhire", "hired");
        _cargo.PickedUp += _ => _pip.Once("carry");
        // a save made in the middle of a house install comes back with the door open and the job where it was
        foreach (var id in Sim.State.Installs.Keys.ToList())
            if (Sim.State.Customers.FirstOrDefault(c => c.Id == id) is { LotId: not null } mid && _town.Lots.FirstOrDefault(l => l.Lot.Id == mid.LotId) is { Install: not null } midView)
                StartInstall(midView, mid);

        RefreshIdleScreens();
        if (!_devRun) SaveSlots.MigrateOldSave();
        if (_frontDoor) EnterFrontDoor();
        if (_afterLoad is { } check) { _afterLoad = null; check(this); }   // --shots=title loads a slot and checks it here
        // developer skip-ahead (DevStart.cs): --from=free|hire|poles|act1..act8, for playtesting without the opening
        if (args.FirstOrDefault(a => a.StartsWith("--from=") || a.StartsWith("--autoplay-from=")) is { } from) StartFrom(from.Split('=')[1]);
        if (args.Contains("--smoke")) _ = RunSmoke();
        if (args.FirstOrDefault(a => a == "--autoplay" || a.StartsWith("--autoplay=")) is { } auto)
            _ = RunAutoplay(auto.Contains('=') ? auto[(auto.IndexOf('=') + 1)..] : null, args);
        if (args.FirstOrDefault(a => a.StartsWith("--shot=")) is { } shot) _ = TakeScreenshot(shot["--shot=".Length..]);
        if (args.FirstOrDefault(a => a.StartsWith("--shot-projects=")) is { } ps) _ = TakeProjectShots(ps["--shot-projects=".Length..]);   // ProjectShots.cs
    }

    private static ContentDb LoadContent() => ContentDb.FromJson(ContentDb.FileNames.ToDictionary(
        f => f, f => Godot.FileAccess.GetFileAsString($"res://content/{f}") is { Length: > 0 } t ? t
            : throw new InvalidOperationException($"Missing res://content/{f}")));

    /// <summary>Swap a code-built box for its model when there is one: the box's mesh goes, its collision and click area stay.</summary>
    private static void Dress(Node3D thing, string id)
    {
        if (!Props.HasModel(id)) return;
        if (thing is MeshInstance3D own) own.Mesh = null;
        foreach (var c in thing.GetChildren()) if (c is MeshInstance3D mi && mi.Mesh is BoxMesh) mi.Mesh = null;
        thing.AddChild(Props.Make(id));
    }

    private async Task BuildRoadsWhenPhysicsIsReady()
    {
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        TownBuilder.BuildRoads(_town.Root, _planet, GetWorld3D().DirectSpaceState);
        BuildQuays(GetWorld3D().DirectSpaceState);   // EA3b: the Farland ferry's slipways (Ferry.cs)
        TownDressing.Fields(_town.Root, _planet, GetWorld3D().DirectSpaceState);
        foreach (var p in _content.Premises.Values) BuildPoleLine(p);
        BuildNadir();
        if (!Onboarding.RoadOpen(Sim.State, _content)) BuildRoadBarrier();
    }

    /// <summary>A council barrier across the road out of town, until there is a reason to leave. You can drive round it on the grass; it is a hint, not a wall.</summary>
    private void BuildRoadBarrier()
    {
        if (_planet.Roads.Count == 0) return;
        var pts = _planet.Roads[0].Points; float R = (float)_planet.RadiusM;
        int i = Enumerable.Range(0, pts.Count).FirstOrDefault(k => (pts[k] - _planet.Town.Dir).Length * _planet.RadiusM > _planet.Town.RadiusM * 0.8);
        if (i <= 0 || i >= pts.Count - 1) return;
        var dir = PlanetBuilder.ToGodot(pts[i]);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(dir * (R + 400), dir * (R - 100), 1));
        var ground = hit.Count > 0 ? (Vector3)hit["position"] : dir * (R + (float)_planet.Height(pts[i]));
        var along = (PlanetBuilder.ToGodot(pts[i + 1]) - PlanetBuilder.ToGodot(pts[i - 1])).Normalized();
        var across = along.Cross(dir).Normalized();
        var body = new StaticBody3D { Name = "RoadBarrier", Transform = new Transform3D(new Basis(across, dir, across.Cross(dir)), ground) };
        var lp = new LowPoly();
        for (int k = -4; k <= 4; k++) lp.Box(new Vector3(k * 2f, 0.9f, 0), new Vector3(2f, 0.35f, 0.12f), k % 2 == 0 ? new Color(0.9f, 0.25f, 0.15f) : new Color(0.95f, 0.93f, 0.88f));
        foreach (float x in new[] { -8.5f, -3f, 3f, 8.5f }) lp.Box(new Vector3(x, 0.5f, 0), new Vector3(0.12f, 1f, 0.5f), new Color(0.3f, 0.3f, 0.32f));
        lp.Box(new Vector3(0, 1.75f, 0), new Vector3(3.4f, 1.1f, 0.08f), new Color(0.95f, 0.8f, 0.2f));
        body.AddChild(Props.HasModel("world.road-barrier") ? Props.Make("world.road-barrier") : lp.Instance());
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(18f, 2.2f, 0.5f) }, Position = new Vector3(0, 1.1f, 0) });
        foreach (int side in new[] { -1, 1 })
            body.AddChild(new Label3D
            {
                Text = "ROAD CLOSED\nCouncil resurfacing\nCompletion: pending", Position = new Vector3(0, 1.75f, side * 0.06f), RotationDegrees = new Vector3(0, side < 0 ? 180 : 0, 0),
                FontSize = 48, PixelSize = 0.006f, Modulate = new Color(0.1f, 0.08f, 0.05f), OutlineSize = 0,
            });
        AddChild(body);
        _roadBarrier = body;
    }

    // ---- pole lines the player builds by hand --------------------------------------------------
    private void BuildPoleLine(PremiseDef p)
    {
        var sites = LineRules.PoleSites(_planet, p);
        if (sites.Count == 0) return;
        var end = _town.Lots.FirstOrDefault(l => l.Lot.Premise == p.Id) is { } lot ? lot.Body.ToGlobal(new Vector3(-3.5f, 3f, 3.5f)) : PlanetBuilder.ToGodot(sites[^1]) * (float)_planet.RadiusM;
        var view = new PoleLineView(_planet, sites, end, GetWorld3D().DirectSpaceState);
        AddChild(view);
        _lines.Add((p, view));
        var s = Sim.State;
        void Refresh()
        {
            var l = LineRules.ProgressOf(s, p.Id);
            bool mine = l.Planted > 0 || _cargo.Held is { Tool: Tools.Pole } || WorkRules.Current(s, _content, "install").Mode != WorkMode.Manual;
            view.Sync(l.Planted, l.Strung, mine);
        }
        _lineRefresh.Add(Refresh);

        view.PlantSpot.Prompt = () =>
        {
            int k = LineRules.ProgressOf(s, p.Id).Planted + 1;
            if (s.Cash < p.PoleLine!.PoleCost) return $"Pole {k} of {view.Count} goes here. A pole is ${p.PoleLine.PoleCost}; you have ${s.Cash}";
            var missing = LineRules.PlantNeeds & ~KitOnSite();
            return missing != Tools.None ? $"Pole {k} of {view.Count} goes here: bring {Cargo.Names(missing)} from the van"
                : $"Plant pole {k} of {view.Count} (${p.PoleLine.PoleCost})";
        };
        view.PlantSpot.CanUse = () => LineRules.CanPlant(s, _planet, p) && (LineRules.PlantNeeds & ~KitOnSite()) == Tools.None;
        view.PlantSpot.OnUse = () =>
        {
            if (!LineRules.Plant(s, _planet, p, KitOnSite())) return;
            if (_cargo.Items.FirstOrDefault(i => i.Tool == Tools.Pole && i.Where != Carryable.Place.Van) is { } used) _cargo.Stow(used); // the next pole is on the rack
            Refresh();
        };
        view.PlantSpot.HoldSeconds = () => Hold(LineRules.PlantMinutes);
        view.StringSpot.HoldSeconds = () => Hold(LineRules.StringMinutes);
        // no bar (HO1): a pole goes in at points round its foot, a span is clipped and pulled taut at the pole (WorkPoints)
        WorkPoints.Attach(view.PlantSpot, _ => new WorkPlace[]
        {
            new(new Vector3(0.45f, -0.92f, 0.35f), "dig"), new(new Vector3(-0.4f, -0.92f, 0.4f), "dig"),
            new(new Vector3(0, 0.6f, 0.35f), "lift"), new(new Vector3(0.1f, -0.94f, -0.45f), "tamp"),
        });
        WorkPoints.Attach(view.StringSpot, _ => new WorkPlace[]
        {
            new(new Vector3(0.25f, 0.7f, 0.3f), "clip"), new(new Vector3(0, 1.0f, 0.4f), "pull"), new(new Vector3(-0.25f, 0.7f, 0.3f), "clip"),
        });
        view.PlantSpot.HoldSound = () => "tool.dig";        // the hole, then the pole tamped in
        view.PlantSpot.DoneSound = () => "tool.hammer";
        view.StringSpot.StartSound = () => "kit.ladder";    // up against the pole, then the span pulled off the drum
        view.StringSpot.HoldSound = () => "tool.cable";
        view.StringSpot.Prompt = () =>
        {
            var missing = LineRules.StringNeeds & ~KitOnSite();
            int k = LineRules.ProgressOf(s, p.Id).Strung + 1;
            return missing != Tools.None ? $"Span {k} of {view.Count} is strung from here: you need {Cargo.Names(missing)}"
                : k == view.Count ? $"String the last span, to {p.Name}" : $"String span {k} of {view.Count} to this pole";
        };
        view.StringSpot.CanUse = () => LineRules.CanString(s, _planet, p) && (LineRules.StringNeeds & ~KitOnSite()) == Tools.None;
        view.StringSpot.OnUse = () =>
        {
            if (!LineRules.String(s, _content, _planet, p, KitOnSite())) return;
            if (LineRules.Complete(s, _planet, p)) SoundCue.Coins(after: 0.6);   // the last span: the line's grant is paid
            Refresh();
        };
        Refresh();
    }

    // ---- the room: every "menu" is an object -------------------------------------------------
    private void BuildRoom(Node3D room)
    {
        float back = -RoomBuilder.D / 2 + 0.1f;

        // The frame: a backboard on the wall. Its face is the work surface.
        _switch = new SwitchboardStation { Sim = Sim, Position = new Vector3(-1.4f, 1.36f, back + 0.02f), Tip = key => _pip.Once(key), OnLineNow = WhoIsOnTheBoard };
        room.AddChild(_switch);
        _switch.Use.Prompt = SwitchPrompt;
        _switch.Opened += () => { var size = GetViewport().GetVisibleRect().Size; LeanTo(_switch.LeanPose(_player.Camera.Fov, size.X / size.Y)); };
        _switch.Closed += LeanBack;

        // The Board's lines in: lamps, empty sockets for cards not yet bought, and the tally of engaged tones.
        _rack = new LineRack { Position = new Vector3(-0.22f, 1.4f, back + 0.04f) };
        room.AddChild(_rack);
        _rack.Slot.Prompt = () =>
        {
            var s = Sim.State; var ex = BoardRules.Home(s);
            if (s.LineCards > 0)
                return (BoardRules.FitNeeds & ~KitOnSite()) != Tools.None ? "A line card is waiting on the van: carry it in here" : "Slot in the line card";
            return s.LastEvening is { } eve
                ? $"The Board: {ex.LinesIn} line(s) in. Last night {eve.Attempts} calls, {eve.Engaged} engaged tones, busiest at {BoardRules.Clock(eve.BusiestSlot)}"
                : $"The Board: {ex.LinesIn} line(s) in";
        };
        _rack.Slot.CanUse = () => Sim.State.LineCards > 0 && (BoardRules.FitNeeds & ~KitOnSite()) == Tools.None;
        _rack.Slot.HoldSeconds = () => Sim.State.LineCards > 0 ? Hold(BoardRules.FitMinutes) : 0f;   // otherwise it's only the rack to read
        // no bar (HO1): the card is set in the next empty slot, plugged home and screwed in, at the model's points there
        WorkPoints.Attach(_rack.Slot, w => w.FromModel(_rack.Model) is { Count: > 0 } at ? at : new WorkPlace[]
        {
            new(_rack.NextSlotAt + new Vector3(0, 0.04f, 0.03f), "place"), new(_rack.NextSlotAt + new Vector3(0, 0, 0.03f), "plug"),
            new(_rack.NextSlotAt + new Vector3(0, -0.04f, 0.03f), "screw"),
        });
        _rack.Slot.DoneSound = () => "sw.card";
        _rack.Slot.OnUse = () =>
        {
            if (!BoardRules.FitCard(Sim.State, KitOnSite())) return;
            if (_cargo.Items.FirstOrDefault(i => i.Tool == Tools.LineCard && i.Where != Carryable.Place.Van) is { } used) _cargo.Stow(used);
            _cargo.Refresh();
            _pip.Once("cardfit");
        };

        // Desk with answering machine, PIP's handset on a stand, and the notebook lying open.
        Dress(RoomBuilder.Box(room, new Vector3(1.3f, 0.37f, back + 0.45f), new Vector3(1.7f, 0.74f, 0.8f), RoomBuilder.Wood, solid: true), "room.desk");
        var answering = RoomBuilder.Prop(room, "AnsweringMachine", new Vector3(0.72f, 0.8f, back + 0.4f), new Vector3(0.26f, 0.1f, 0.2f), new Color(0.08f, 0.08f, 0.08f),
            () => Sim.State.MessagesWaiting > 0 ? $"Play messages ({Sim.State.MessagesWaiting} waiting)" : "No new messages", PlayMessages);
        Dress(answering, "room.answering-machine");
        _answering = answering;

        var handset = RoomBuilder.Prop(room, "Handset", new Vector3(1.3f, 0.86f, back + 0.36f), new Vector3(0.38f, 0.26f, 0.03f), new Color(0.1f, 0.11f, 0.14f),
            () => Onboarding.DeskOpen(Sim.State, _content) ? "Read PIP's Almanac" : "PIP's handset. It has more to show you once you know the round",
            () => { if (Onboarding.DeskOpen(Sim.State, _content)) { Sfx.Play("ui.select", _pipScreen.GlobalPosition); _almanac.Open(InterfaceTier.Terminal); } });
        handset.RotationDegrees = new Vector3(-18, 0, 0);
        Dress(handset, "room.pip-handset");
        _pipScreen = Screen(room, _almanac, 0.34f, new Vector3(1.3f, 0.865f, back + 0.385f), new Vector3(-18, 0, 0), glows: true);

        var notebook = RoomBuilder.Prop(room, "Notebook", new Vector3(1.85f, 0.745f, back + 0.5f), new Vector3(0.52f, 0.02f, 0.34f), new Color(0.5f, 0.12f, 0.1f),
            () => Onboarding.DeskOpen(Sim.State, _content) ? "Read the company notebook" : "The company notebook. Nothing in it yet: there is no company",
            () => { if (Onboarding.DeskOpen(Sim.State, _content)) { Sfx.Play("paper.page", _notebookScreen.GlobalPosition); _notebook.Open(WorkRules.InterfaceFor(Sim.State, Sim.Content, "billing")); } });
        Dress(notebook, "room.notebook");
        _notebookScreen = Screen(room, _notebook, 0.48f, new Vector3(1.85f, 0.758f, back + 0.5f), new Vector3(-90, 0, 0), glows: false);

        // The Board's terminal, on a side table. It turns up with your first hire. Worked with the number keys.
        _terminal = new Node3D { Position = new Vector3(2.62f, 0, back + 0.42f), Visible = false };
        room.AddChild(_terminal);
        if (Props.HasModel("room.terminal")) _terminal.AddChild(Props.Make("room.terminal"));
        else _terminal.AddChild(new LowPoly().Box(new Vector3(0, 0.34f, 0), new Vector3(0.7f, 0.68f, 0.62f), RoomBuilder.Wood * 0.9f)
            .Box(new Vector3(0, 0.9f, -0.08f), new Vector3(0.52f, 0.44f, 0.42f), new Color(0.72f, 0.7f, 0.62f))          // the tube
            .Box(new Vector3(0, 0.7f, 0.2f), new Vector3(0.46f, 0.04f, 0.17f), new Color(0.66f, 0.64f, 0.57f))           // keyboard
            .Box(new Vector3(0, 0.725f, 0.2f), new Vector3(0.4f, 0.012f, 0.12f), new Color(0.2f, 0.2f, 0.2f)).Instance());
        _boardScreen = Screen(_terminal, _board, 0.42f, new Vector3(0, 0.9f, 0.135f), Vector3.Zero, glows: true);
        _terminalUse = new Interactable { Position = new Vector3(0, 0.85f, 0.1f), CollisionLayer = 0, CollisionMask = 0 };
        _terminalUse.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.6f, 0.6f, 0.7f) } });
        _terminalUse.Prompt = () => "Sit down at the Board's terminal";
        _terminalUse.OnUse = () => { _board.Open(InterfaceTier.Terminal); if (BoardService.NewFiles(Sim.State).Count > 0) _pip.Once("files"); };
        _terminal.AddChild(_terminalUse);

        // The left wall: today's job tickets on a rail, and the calendar with pay day on it.
        _rail = new TicketRail { Position = new Vector3(-RoomBuilder.W / 2 + 0.08f, 1.45f, -0.95f), RotationDegrees = new Vector3(0, 90, 0) };
        room.AddChild(_rail);
        _rail.Prompt = TicketPrompt;
        _rail.CanUse = t => t.AssignedTo is null && Sim.State.StaffMembers.Any(m => m.Does.Contains(t.Kind));
        _rail.Use = t => { Sfx.Play("paper.slip", _rail.GlobalPosition); if (!_clipboard.Remove(t.Key)) { _clipboard.Add(t.Key); _pip.Once("ticket"); } SyncPaper(); };
        _calendar = new WallCalendar { Position = new Vector3(-RoomBuilder.W / 2 + 0.07f, 1.5f, 0.2f), RotationDegrees = new Vector3(0, 90, 0) };
        room.AddChild(_calendar);
        // the timesheet: tomorrow, hour by hour (spine step 5)
        _sheet = new Timesheet { Position = new Vector3(-RoomBuilder.W / 2 + 0.07f, 1.5f, 1.0f), RotationDegrees = new Vector3(0, 90, 0) };
        room.AddChild(_sheet);
        // the ad board: the booking loop's one lever (D37)
        _ads = new AdBoard { Position = new Vector3(RoomBuilder.W / 2 - 0.07f, 1.55f, -1.15f), RotationDegrees = new Vector3(0, -90, 0) };
        room.AddChild(_ads);
        _ads.Hot.Prompt = () => Sim.State.AdLevel < BookingRules.MaxAdLevel(Sim.State, _content)
            ? $"Put up {BookingRules.Ads[Sim.State.AdLevel + 1].Name} (${BookingRules.Ads[Sim.State.AdLevel + 1].WeeklyCost} a week)"
            : BookingRules.MaxAdLevel(Sim.State, _content) == 0 ? "The ad board. Nothing to advertise yet" : "Every ad you can buy is up";
        _ads.Hot.CanUse = () => Sim.State.AdLevel < BookingRules.MaxAdLevel(Sim.State, _content);
        _ads.Hot.OnUse = () => { Sfx.Play("paper.slip", _ads.Hot.GlobalPosition); BookingRules.SetAds(Sim.State, _content, Sim.State.AdLevel + 1); SyncPaper(); };
        _ads.Hot.AltPrompt = () => Sim.State.AdLevel > 0 ? $"Cancel {BookingRules.Ads[Sim.State.AdLevel].Name}" : null;
        _ads.Hot.OnAlt = () => { Sfx.Play("paper.page", _ads.Hot.GlobalPosition); BookingRules.SetAds(Sim.State, _content, Sim.State.AdLevel - 1); SyncPaper(); };
        _sheet.Hot.Prompt = () => $"Plan tomorrow: fill the timesheet with what fits";
        _sheet.Hot.OnUse = () => { Sfx.Play("paper.page", _sheet.Hot.GlobalPosition); Telo.Sim.Plan.PlanRules.AutoPlan(Sim.State, _content, _planet, PlanDay()); SyncPaper(); };
        _sheet.Hot.AltPrompt = () => "Clear the sheet";
        _sheet.Hot.OnAlt = () => { Sfx.Play("paper.page", _sheet.Hot.GlobalPosition); Telo.Sim.Plan.PlanRules.PlanFor(Sim.State, PlanDay()).Slots.Clear(); SyncPaper(); };

        // Camp bed. Sleeping is how days pass quickly.
        var bed = RoomBuilder.Prop(room, "Bed", new Vector3(-2.2f, 0.22f, 1.4f), new Vector3(0.9f, 0.44f, 1.9f), RoomBuilder.Fabric,
            () => Guidance.IsQuiet(Sim.State, _content) ? "Sleep until something needs you (days may pass)" : "Sleep until morning",
            () =>
            {
                int days = 1;
                // the night text to PIP ends the day and saves (D34, N4); a quiet spell sleeps until something needs you
                if (Guidance.IsQuiet(Sim.State, _content)) days = Sim.RestUntilNeeded(); else Telo.Sim.Phone.PhoneRules.SendNight(Sim);
                _minuteFrac = 0;   // waking up writes the autosave (FrontDoor.cs)
                if (days > 1) _pip.Say($"{days} days went by. {Sim.State.Date}. Something needs you.");
                RefreshIdleScreens();
            });
        Dress(bed, "room.camp-bed");
    }

    private static WorldScreen Screen(Node3D room, ModalView view, float widthM, Vector3 pos, Vector3 rotDeg, bool glows)
    {
        var s = WorldScreen.Create(view, widthM, glows);
        s.Position = pos; s.RotationDegrees = rotDeg;
        room.AddChild(s);
        return s;
    }

    private WorldScreen ScreenOf(ModalView v) => v == _almanac ? _pipScreen : v == _board ? _boardScreen : _notebookScreen;

    private void LeanInto(WorldScreen screen)
    {
        var size = GetViewport().GetVisibleRect().Size;
        LeanTo(screen.LeanPose(_player.Camera.Fov, size.X / size.Y));
    }

    private void LeanTo(Transform3D pose)
    {
        var cam = _player.Camera;
        if (_lean is null || !_lean.IsRunning()) _cameraHome = cam.Transform;
        _lean?.Kill();
        _lean = CreateTween();
        _lean.TweenProperty(cam, "global_transform", pose, 0.35).SetTrans(Tween.TransitionType.Sine);
    }

    private void LeanBack()
    {
        _lean?.Kill();
        _lean = CreateTween();
        _lean.TweenProperty(_player.Camera, "transform", _cameraHome, 0.25).SetTrans(Tween.TransitionType.Sine);
        RefreshIdleScreens();
    }

    /// <summary>Screens show live information even when nobody is using them.</summary>
    private void RefreshIdleScreens()
    {
        _switch.Sync();
        _almanac.Show(InterfaceTier.Terminal);
        _notebook.Show(WorkRules.InterfaceFor(Sim.State, Sim.Content, "billing"));
        _board.Show(InterfaceTier.Terminal);
    }

    // ---- interactions ------------------------------------------------------------------------
    private string SwitchPrompt()
    {
        var s = Sim.State;
        int waiting = SwitchRules.Pending(s).Count;
        if (SwitchRules.Unseated(s).Count > 0 && SwitchRules.Full(s)) return "Work at the switchboard: it is full. It needs another panel";
        if (waiting > 0) return $"Work at the switchboard ({waiting} new line{(waiting == 1 ? "" : "s")} to jumper)";
        return s.Switch.Positions.Any(p => p.Loose) ? "Work at the switchboard (one of those jumpers looks loose)" : "Work at the switchboard";
    }

    /// <summary>Who is on a call to the Board at this moment of the evening (their port lamps burn bright).</summary>
    private HashSet<string> WhoIsOnTheBoard()
    {
        int slot = Mathf.FloorToInt((Hour - BoardRules.FirstHour) * 2);
        if (slot < 0 || slot >= BoardRules.Slots) return new HashSet<string>();
        var onLine = new List<string>[BoardRules.Slots];
        BoardRules.Evening(Sim.State, Sim.State.Day, BoardRules.Home(Sim.State), _content, onLine);
        return (onLine[slot] ?? new List<string>()).ToHashSet();
    }

    private void PlayMessages()
    {
        if (Sim.State.MessagesWaiting == 0) return;
        Sfx.Play("am.beep", _answering?.GlobalPosition);
        if (Sim.TakeEnquiry() is not null) _pip.Once("customer");
    }

    /// <summary>What can be done at this building right now? Decided from sim state every time it is asked.</summary>
    private (string Prompt, Action? Use) LotAction(LotDef lot)
    {
        var s = Sim.State;
        if (lot.Kind == LotKind.Depot)
            return s.HasDepot ? ("1 Main Street: your depot. Staff collect their tickets here each morning and are paid by the week", null)
                : StaffRules.CanLeaseDepot(s) ? ($"Sign the lease on 1 Main Street: ${StaffRules.DepotDeposit} down, ${StaffRules.DepotRentPerMonth} a month. Your staff will work from here", () => { if (StaffRules.LeaseDepot(s)) { Sfx.Play("paper.page", DoorAt(lot)); _pip.Once("depot"); } })
                : s.StaffMembers.Count == 0 ? ("TO LET: 1 Main Street. A yard and a workshop. (For when you have someone to put in it.)", null)
                : ($"TO LET: 1 Main Street. ${StaffRules.DepotDeposit} down; you have ${s.Cash}", null);
        // people keep hours: nobody comes to the door when nobody is in (a job already under way carries on)
        if (!_ignoreHours && !_installs.ContainsKey(lot.Id) && !_oddJobs.ContainsKey(lot.Id) && HomeRules.WhyNot(s, _content, lot) is { } away)
        {
            _pip.Once("hours");
            return ($"{lot.Resident}: {away}", null);
        }
        if (lot.Kind == LotKind.Yard) return YardAction(lot);
        // a day holds three jobs (D37): starting a fourth waits till tomorrow; work already under way carries on
        bool capped = !BookingRules.CanStartJob(s, _content) && !_installs.ContainsKey(lot.Id) && !_oddJobs.ContainsKey(lot.Id);
        Action Job(Action start) => () => { start(); BookingRules.CountJob(s); };
        // a broken line comes before anything else at this door
        if (TownRules.FaultAt(s, lot.Id) is { } fault && TownRules.CustomerAt(s, lot.Id) is { } broken)
        {
            var missing = TownRules.RepairNeeds & ~KitOnSite();
            if (capped) return ($"{broken.Name}'s line: {fault.Text}. {BookingRules.CapReason}", null);
            return missing == Tools.None
                ? ($"Fix {broken.Name}'s line: {fault.Text}", Job(() => TownRules.Repair(s, fault.Id, KitOnSite())))
                : ($"{broken.Name} has a fault: {fault.Text}. You need {Cargo.Names(missing)} from the van", null);
        }
        if (OrderRules.OrderAt(s, lot.Id) is { } order && _content.Products.TryGetValue(order.ProductId, out var product)
            && _town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: not null } orderHome)
        {
            if (_oddJobs.TryGetValue(lot.Id, out var fitting))
                return ($"{fitting.Task.Title}: {(fitting.Task.Next is { } n ? n.Verb.ToLowerInvariant() : "show them how it works")} (indoors, on the rug)", null);
            if (capped) return ($"{lot.Resident} ordered: {product.Name.ToLowerInvariant()}. {BookingRules.CapReason}", null);
            return ($"{lot.Resident} ordered: {product.Name.ToLowerInvariant()} (+${product.Price}). They let you in", Job(() => StartOrder(orderHome, order, product)));
        }
        if (TownRules.JobAt(s, lot.Id) is { } job && _town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: not null } jobHome)
        {
            // houses: the job is done by hand indoors
            if (_oddJobs.TryGetValue(lot.Id, out var doing))
                return ($"{doing.Task.Title}: {(doing.Task.Next is { } nx ? nx.Verb.ToLowerInvariant() : "hand it back")} (indoors, on the rug)", null);
            if (capped) return ($"{job.Title} for {lot.Resident}. {BookingRules.CapReason}", null);
            return ($"{job.Title} for {lot.Resident} (+${job.Pay}): they let you in. Bring the toolbox", Job(() => StartOddJob(jobHome, job)));
        }
        if (TownRules.JobAt(s, lot.Id) is { } quick)
        {
            // the shop and the farm aren't enterable yet: the job is still done at the door
            if (capped) return ($"{quick.Title} for {lot.Resident}. {BookingRules.CapReason}", null);
            return ($"{quick.Title} for {lot.Resident} (+${quick.Pay})", Job(() => { TownRules.CompleteJob(s, _content, quick.Id); SoundCue.Coins(DoorAt(lot)); }));
        }
        var cust = TownRules.CustomerAt(s, lot.Id);
        if (cust is { SocketFitted: false } && _town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: not null } view)
        {
            if (_installs.TryGetValue(lot.Id, out var running))
                return ($"{cust.Name}'s install: {(running.NextStep is { } n ? running.VerbFor(n).ToLowerInvariant() +(InstallJob.Def(n).Outside ? " (outside wall, left of the window)" : " (indoors)") : "test the line, then sign the job sheet indoors")}", null);
            return s.Modems > 0
                ? (WorkRules.Current(s, _content, "install").Mode != WorkMode.Manual
                    ? $"{cust.Name} is booked in with your technician. Or do the install yourself now"
                    : $"Start {cust.Name}'s install: they let you in (about an hour; bring the kit from the van)", capped ? null : Job(() => StartInstall(view, cust)))
                : ($"{cust.Name} is waiting for their line. You have no modems (Sol's Electronics sells them)", null);
        }
        if (cust is { SocketFitted: false })
            return s.Modems > 0
                ? ($"Fit the wall socket for {cust.Name} (uses a modem)", capped ? null : Job(() => { Sfx.Play("tool.screw", DoorAt(lot)); TownRules.FitSocket(s, cust.Id); }))
                : ($"{cust.Name} is waiting for a socket. You have no modems (Sol's Electronics sells them)", null);
        if (cust is not null)
            return (cust.Installed ? $"{lot.Resident}: subscriber, satisfaction {cust.Satisfaction}%" : $"{lot.Resident}: socket fitted. Jumper their line at the switchboard", null);

        if (lot.Premise is not null)
            return ($"{lot.Resident}: \"A line out here? I've asked twice.\" (Promise Ledger, in your notebook)", null);

        // a new player isn't asked to sell door to door until they have seen one customer through
        if (!Onboarding.CanKnock(s, _content)) return (lot.Kind == LotKind.House ? $"{lot.Resident}'s house" : lot.Resident, null);
        var h = TownRules.HouseholdOf(s, lot.Id);
        if (s.Day < h.RetryDay)
            return (h.Status == HouseholdStatus.Declined ? $"{lot.Resident} said no. Try again in {h.RetryDay - s.Day} days" : $"Nobody home at {lot.Resident}'s. Try tomorrow", null);
        if (s.NezLots.Contains(lot.Id)) return ($"{lot.Resident} signed with the national phone monopoly. There's a plaque by the door", null);
        return ($"Knock on {lot.Resident}'s door", () => { Sfx.Play("door.knock", DoorAt(lot)); Sim.Knock(lot.Id); });
    }

    // ---- the install at a customer's house: the sim owns the job, the house shows it -------------
    private void StartInstall(LotView view, Customer cust)
    {
        if (Sim.NewInstallJob(cust.Id) is not { } job) return;
        _installs[view.Lot.Id] = job;
        OpenDoor(view, true);
        _pip.Once("install");
        view.Install!.Begin(job,
            (step, rush) =>
            {
                if (step == InstallStep.Test) { var r = job.Test(); view.Install.NoteTest(r); _pip.Once(r.DialTone ? "dial" : "nodial"); }
                else if (rush) { if (job.Rush(step, KitOnSite())) _pip.Once("bodge"); }
                else if (job.Do(step, KitOnSite()))
                {
                    _pip.Once(step == InstallStep.Modem ? "modem" : "step");
                    if (Sim.TiredSlip()) { job.Slip(step); _pip.Once("slip"); } // tired hands: it went in crooked
                }
                Sim.RecordInstall(job);
                // the modem is out of its box and on their table: the empty box goes back on the van
                if (job.IsDone(InstallStep.Modem) && _cargo.Items.FirstOrDefault(i => i.Tool == Tools.ModemBox && i.Where != Carryable.Place.Van) is { } boxed) _cargo.Stow(boxed);
                _cargo.Refresh();
                view.Install.Sync();
            },
            () =>
            {
                if (!Sim.ApplyInstallOutcome(job.Evaluate())) return;
                _installs.Remove(view.Lot.Id);
                view.Install.ShowFitted();
                _cargo.Refresh();
                _pip.Once("signed");
            },
            KitOnSite, Cargo.Names);
    }

    /// <summary>A job under way at this house: an install, or an odd job or order on their rug. They stay in for it.</summary>
    private bool WorkUnderWay(string lotId) => _installs.ContainsKey(lotId) || _oddJobs.ContainsKey(lotId);

    /// <summary>Kit in the player's hands or put down within a few metres of them.</summary>
    private Tools KitOnSite() => _kitEverywhere ? Tools.All : _cargo.OnSite(_player.GlobalPosition);

    private static void OpenDoor(LotView view, bool open)
    {
        if (view.DoorOpen == open) return;
        view.DoorOpen = open;
        view.SetDoor?.Invoke(open);
        if (view.Door.IsInsideTree()) Sfx.Play(open ? "door.open" : "door.close", view.Door.GlobalPosition);
    }

    /// <summary>Where a building's front door is, for the sounds made at it (null if it isn't built).</summary>
    private Vector3? DoorAt(LotDef lot) => _town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { } v && v.Door.IsInsideTree() ? v.Door.GlobalPosition : null;

    /// <summary>Houses catch up with the sim: finished installs are visible, and doors close behind you once you've left.</summary>
    private void SyncHouses(Vector3 playerPos)
    {
        foreach (var v in _town.Lots)
        {
            if (v.Install is null) continue;
            if (!v.Install.Fitted && TownRules.CustomerAt(Sim.State, v.Lot.Id) is { SocketFitted: true })
            {
                _installs.Remove(v.Lot.Id); // the technician got there first
                v.Install.ShowFitted();
            }
            // Whatever else happens, you are never shut in: a door with you behind it opens.
            if (!v.DoorOpen && Indoors(v, playerPos, 0)) OpenDoor(v, true);
            // The door closes behind you: only once the job is signed off, you have stepped off the doorstep, and none of your kit is still indoors.
            if (_oddJobs.TryGetValue(v.Lot.Id, out var bench) && !bench.Wanted()) EndOddJob(v.Lot.Id); // they got someone else in
            if (v.DoorOpen && !_installs.ContainsKey(v.Lot.Id) && !_oddJobs.ContainsKey(v.Lot.Id) && !Indoors(v, playerPos, 1.1f)
                && !_cargo.Items.Any(i => i.Where == Carryable.Place.Ground && Indoors(v, i.GlobalPosition, 0))) OpenDoor(v, false);
        }
    }

    // ---- odd jobs by hand: the thing to fix sits on the rug in their front room ------------------
    private void StartOddJob(LotView view, OddJob job) =>
        StartBenchJob(view, Sim.NewOddJobTask(job.Id), "job", job.Id, new Color(0.22f, 0.2f, 0.18f), $"Hand it back to {view.Lot.Resident} (+${job.Pay})",
            bodged => TownRules.CompleteJob(Sim.State, _content, job.Id, bodged), () => TownRules.JobAt(Sim.State, view.Lot.Id)?.Id == job.Id, "oddstart");

    /// <summary>Something from the catalogue, fitted in the customer's front room.</summary>
    private void StartOrder(LotView view, Order order, ProductDef product) =>
        StartBenchJob(view, OrderRules.NewTask(_content, order), "order", order.Id, new Color(0.78f, 0.72f, 0.58f), $"Show {view.Lot.Resident} how it works (+${product.Price})",
            bodged => Sim.CompleteOrder(order.Id, bodged), () => Sim.State.Orders.Any(o => o.Id == order.Id), "order");

    /// <summary>A small job done by hand indoors: the thing sits on the rug, E works through its steps, R thumps it.</summary>
    private void StartBenchJob(LotView view, OddJobTask? task, string kind, string refId, Color colour, string handBack, Action<bool> complete, Func<bool> wanted, string pipKey)
    {
        if (task is null) return;
        var bench = new Interactable { Position = new Vector3(1.5f, TownBuilder.HouseFloor + 0.17f, -0.9f), CollisionLayer = 2, CollisionMask = 0 };
        bench.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.6f, 0.5f, 0.5f) } });
        bench.AddChild(new LowPoly().Box(Vector3.Zero, new Vector3(0.42f, 0.26f, 0.3f), colour)
            .Box(new Vector3(0, 0.14f, 0), new Vector3(0.3f, 0.03f, 0.2f), new Color(0.8f, 0.72f, 0.5f))
            .Box(new Vector3(0.12f, 0.05f, 0.155f), new Vector3(0.08f, 0.08f, 0.02f), new Color(0.85f, 0.2f, 0.15f)).Instance());
        bench.AddChild(new Label3D { Text = task.Title, Position = new Vector3(0, 0.36f, 0), FontSize = 40, PixelSize = 0.002f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new Color(0.98f, 0.95f, 0.85f), OutlineSize = 10 });
        bench.Prompt = () =>
        {
            if (task.Done) return handBack;
            var d = task.Next!;
            var missing = task.Missing(KitOnSite());
            return missing != Tools.None ? $"{d.Verb}: you need {Cargo.Names(missing)} here (from the van)"
                : $"{d.Verb} ({task.NextProgress + 1} of {d.Clicks})";
        };
        bench.CanUse = () => task.Done || task.Missing(KitOnSite()) == Tools.None;
        bench.OnUse = () =>
        {
            if (!task.Done) { task.Do(KitOnSite()); return; }
            complete(task.Bodged);
            SoundCue.Coins(bench.GlobalPosition);   // handed back, and paid
            EndOddJob(view.Lot.Id);
        };
        bench.AltPrompt = () => task.Done ? null : "Give it a thump and call it done";
        bench.HoldSeconds = () => task.Done ? 0f : Hold(task.MinutesFor(task.Next!));
        // no bar (HO1): each step is worked at points on the thing itself, its front and top
        WorkPoints.Attach(bench, w =>
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(bench.HoldSeconds() / 1.5f), 2, 4);
            var motions = WorkPoints.Guess(task.Next?.Verb ?? "", n);
            return Enumerable.Range(0, n).Select(i => new WorkPlace(motions[i] == "check"
                ? new Vector3(-0.08f + 0.16f * i / Math.Max(1, n - 1), 0.16f, 0.02f)
                : new Vector3(-0.15f + 0.3f * i / Math.Max(1, n - 1), i % 2 == 0 ? 0.03f : 0.09f, 0.16f), motions[i])).ToList();
        });
        // each step sounds like what it says: open it up, trace the fault, fix it, test it
        bench.HoldSound = () => task.Next is { } d ? SoundCue.ForStep(d.Verb).Hold : null;
        bench.DoneSound = () => task.Next is { } d ? SoundCue.ForStep(d.Verb).Done : null;
        bench.OnAlt = () => { if (task.Bodge()) { Sfx.Play("tool.thump", bench.GlobalPosition); _pip.Once("thump"); } };
        view.Body.AddChild(bench);
        _oddJobs[view.Lot.Id] = (task, bench, wanted);
        Sim.Benches[view.Lot.Id] = new Telo.Sim.Act.Bench(task, kind, refId);
        OpenDoor(view, true);
        _pip.Once(pipKey);
    }

    private void EndOddJob(string lotId)
    {
        Sim.Benches.Remove(lotId);
        if (!_oddJobs.Remove(lotId, out var doing)) return;
        doing.Bench.QueueFree();
    }

    /// <summary>God keys: decree that something has happened, then let every view catch up.</summary>
    private void God(string what)
    {
        _pip.Say("By decree: " + what);
        foreach (var v in _town.Lots) if (_installs.Remove(v.Lot.Id)) v.Install?.ShowFitted();
        RefreshIdleScreens();
    }

    // ---- paper and people: tickets on the rail, handed to staff in person --------------------------
    private string TicketPrompt(Ticket t)
    {
        var s = Sim.State;
        string waited = t.WaitingDays > 0 ? $", waiting {t.WaitingDays} day{(t.WaitingDays == 1 ? "" : "s")}" : "";
        if (t.AssignedTo is { } id && StaffRules.Member(s, id) is { } who) return $"{t.Title}{waited}. {who.Name.Split(' ')[0]} has this ticket";
        if (_clipboard.Contains(t.Key)) return $"{t.Title}: on your clipboard. Hand it over in person, or put it back";
        return s.StaffMembers.FirstOrDefault(m => m.Does.Contains(t.Kind)) is { } could
            ? $"{t.Title}{waited}. Take this ticket to hand to {could.Name.Split(' ')[0]}"
            : $"{t.Title}{waited}. Yours to do";
    }

    private string TicketLine(Ticket t)
    {
        string who = t.AssignedTo is { } id && StaffRules.Member(Sim.State, id) is { } m ? $"with {m.Name.Split(' ')[0].ToUpperInvariant()}" : _clipboard.Contains(t.Key) ? "ON YOUR CLIPBOARD" : "";
        return $"{t.Kind.ToString().ToUpperInvariant()}  {(t.WaitingDays > 0 ? $"day {t.WaitingDays + 1}" : "new")}\n{t.Title}\n{who}";
    }

    /// <summary>The rail, the calendar and where each member of staff is standing all follow the sim.</summary>
    private void SyncPaper()
    {
        var s = Sim.State;
        var tickets = StaffRules.Tickets(s, _content);
        _clipboard.RemoveWhere(k => tickets.All(t => t.Key != k || t.AssignedTo is not null));
        _rail.Show(tickets, TicketLine);

        var today = new Telo.Sim.Core.GameDate(s.Day).ToDate();
        var lines = StaffRules.WeekAhead(s, _content).Select(d =>
        {
            var date = new Telo.Sim.Core.GameDate(d.Day).ToDate();
            return $"{(d.Day == s.Day ? "▶" : "  ")} {date:ddd d}{(d.Note.Length > 0 ? "   " + d.Note : "")}";
        });
        ShowSheet();
        var st = Sim.State;
        _ads.Show($"Running: {BookingRules.Ads[st.AdLevel].Name}{(st.AdLevel > 0 ? $" (${BookingRules.Ads[st.AdLevel].WeeklyCost}/wk)" : "")}\nBooked: {BookingRules.Booked(st, _content)}   Can do: {BookingRules.WeeklyCapacity(st)} a week\nReputation {BookingRules.Reputation(st)}");
        _calendar.Show($"{today:MMMM yyyy}".ToUpperInvariant() + $"        {Clock.Text(s)}\n\n" + string.Join("\n", lines));

        foreach (var m in s.StaffMembers.Where(m => m.Does.Count > 0))
        {
            if (!_figures.TryGetValue(m.Id, out var fig))
            {
                fig = new StaffFigure(m.Name, new Color(0.25f, 0.4f, 0.6f));
                AddChild(fig);
                _figures[m.Id] = fig;
                var member = m;
                fig.Hot.Prompt = () => StaffPrompt(member);
                fig.Hot.CanUse = () => TicketToGive(member) is not null;
                fig.Hot.OnUse = () =>
                {
                    if (TicketToGive(member) is not { } t || !StaffRules.Assign(Sim.State, _content, t.Key, member.Id)) return;
                    _clipboard.Remove(t.Key);
                    Sfx.Play("paper.slip", fig.GlobalPosition);
                    _pip.Once("given");
                    SyncPaper();
                };
            }
            bool here = Clock.WorkingHours(s) || _ignoreHours;
            fig.Visible = here;
            fig.Hot.CollisionLayer = here ? 2u : 0u;
            // at the job they are on; otherwise waiting where they collect tickets: your door, or the depot once there is one
            var at = tickets.FirstOrDefault(t => t.AssignedTo == m.Id && t.LotId is not null) is { } job && _town.Lots.FirstOrDefault(l => l.Lot.Id == job.LotId) is { } site
                ? site.Body.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(1.9f, 0, 4.9f))
                : s.HasDepot && _town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Depot) is { } depot
                    ? depot.Body.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(1.6f, 0, 4.6f))
                    : _town.Hq.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(RoomBuilder.DoorX + 2.4f, -0.1f, RoomBuilder.D / 2 + 1.1f));
            fig.GlobalTransform = at;
        }
    }

    /// <summary>The day the sheet is for: today until mid-afternoon, then tomorrow (evening is for planning).</summary>
    private int PlanDay() => Clock.Hour(Sim.State) >= 15 ? Sim.State.Day + 1 : Sim.State.Day;

    private void ShowSheet()
    {
        var s = Sim.State; int day = PlanDay();
        var plan = s.Plans.FirstOrDefault(p => p.Day == day && p.Who == "player");
        if (plan is not null) Telo.Sim.Plan.PlanRules.Lay(s, _content, _planet, plan);
        var head = $"{(day == s.Day ? "TODAY" : "TOMORROW")}, {new Telo.Sim.Core.GameDate(day).ToDate():ddd d MMM}\n\n";
        var rows = plan is null || plan.Slots.Count == 0 ? new[] { "(nothing planned: E fills it with what fits)" }
            : plan.Slots.Select(x => $"{(x.Grey is null ? "" : "▒ ")}{Telo.Sim.Plan.PlanRules.Clock(x.Start)}  {x.Title}  {x.Minutes / 60}h{x.Minutes % 60:00}{(x.Grey is null ? "" : $"  ({x.Grey})")}{(x.Booking is null ? "" : $"  [{x.Booking}]")}");
        _sheet.Show(head + string.Join("\n", rows));
    }

    private Ticket? TicketToGive(StaffMember m)
    {
        var tickets = StaffRules.Tickets(Sim.State, _content);
        return _clipboard.Select(k => tickets.FirstOrDefault(t => t.Key == k)).FirstOrDefault(t => t is not null && StaffRules.CanTake(Sim.State, _content, m, t));
    }

    private string StaffPrompt(StaffMember m)
    {
        var s = Sim.State;
        string first = m.Name.Split(' ')[0];
        if (TicketToGive(m) is { } t) return $"Give {first} the ticket: {t.Title}";
        int queue = StaffRules.Queue(s, _content, m);
        string pay = s.HasDepot ? $"${m.WeeklyWage} a week" : $"${m.PieceRate} a job";
        if (_clipboard.Count > 0 && queue >= m.JobsPerDay) return $"{first} has a day's work in hand ({queue} tickets). Paid {pay} on Fridays";
        if (queue > 0) return $"{m.Name}: {queue} ticket{(queue == 1 ? "" : "s")} in hand, {m.JobsToday} done today. Paid {pay} on Fridays";
        return s.HasDepot ? $"{m.Name}. Collects tickets from the depot each morning. Paid {pay} on Fridays"
            : $"{m.Name}, waiting for a job ticket. Take one from the rail in your room. Paid {pay} on Fridays";
    }

    /// <summary>Is this world position under a roof: your room, a house, or the data centre's hall?</summary>
    private bool PlayerIndoors(Vector3 world)
    {
        var l = _town.Hq.ToLocal(world);
        if (Mathf.Abs(l.X) < RoomBuilder.W / 2 && Mathf.Abs(l.Z) < RoomBuilder.D / 2 && l.Y < 3) return true;
        foreach (var v in _town.Lots) if (v.Install is not null && Indoors(v, world, 0)) return true;
        return InsideHalden(world);
    }

    /// <summary>Is this world position inside the house (plus a margin, e.g. the doorstep)?</summary>
    private static bool Indoors(LotView v, Vector3 world, float margin)
    {
        var p = v.Body.ToLocal(world);
        return Mathf.Abs(p.X) < 4f + margin && p.Z > -3.5f - margin && p.Z < 3.5f + margin && p.Y < 6f;
    }

    /// <summary>The first hour unlocks one thing at a time; PIP says so at the moment it happens.</summary>
    private void WatchProgress()
    {
        var s = Sim.State;
        var step = Onboarding.Current(s, _content);
        if (step != _lastStep)
        {
            _lastStep = step;
            if (step == OnboardingStep.OddJob) _pip.Once("oddjob");
            if (step == OnboardingStep.Knock) _pip.Once("knock");
            if (step == OnboardingStep.Free) _pip.Once("free");
        }
        if (step >= OnboardingStep.Install && s.Modems == 0 && s.Customers.Any(c => c.Live && !c.SocketFitted)) _pip.Once("nomodem");
        if (s.Staff == 0 && WorkRules.CanUpgrade(s, _content, "install") == UpgradeResult.Ok) _pip.Once("canhire");
        if (s.StaffMembers.Any(m => m.Does.Count > 0)) _pip.Once("hired");
        if (StaffRules.CanLeaseDepot(s)) _pip.Once("tolet");
        if (s.StaffMembers.Count > 0 && Clock.Weekday(s.Day) == DayOfWeek.Friday) _pip.Once("payday");
        if (s.Faults.Count > 0) _pip.Once("fault");
        if (s.Lines.Values.Any(l => l.Planted > 0)) _pip.Once("pole");
        if (s.Orders.Count > 0) _pip.Once("catalogue");
        if (_lines.Any(l => LineRules.Complete(s, _planet, l.Premise))) _pip.Once("linedone");

        // the Board: lamps follow tonight as it happens; the tally is last night's
        var ex = BoardRules.Home(s);
        var tonight = BoardRules.Evening(s, s.Day, ex);
        int slot = Mathf.FloorToInt((Hour - BoardRules.FirstHour) * 2);
        string tally = s.LastEvening is { } eve
            ? $"ENGAGED TONES\nlast night: {eve.Engaged}\nthis month: {s.EngagedThisMonth}" + (eve.GaveUp.Count > 0 ? $"\ngave up: {string.Join(", ", eve.GaveUp.Select(id => s.Customers.FirstOrDefault(c => c.Id == id)?.Name).Where(n => n is not null).Take(3))}" : "")
            : "ENGAGED TONES\nnone yet";
        _rack.Show(ex.LinesIn, slot >= 0 && slot < BoardRules.Slots ? tonight.InUse[slot] : 0, tally);
        if (s.LastEvening is { GaveUp.Count: > 0 } && step >= OnboardingStep.Free)
        {
            _pip.Once("engaged");
            if (!BoardRules.CanAddLine(s) && s.LineCards == 0) _pip.Once("cap");
        }
        if (ActRules.EarlyStartEntry(s, _content) is { } page && s.Archive >= page.ArchiveCost) _pip.Once("almanac");
        if (s.HeadStartDays.Count > 0) _pip.Once("headstart");

        // the Board's terminal turns up with the first hire
        bool terminal = BoardService.TerminalOpen(s);
        _terminal.Visible = terminal;
        _terminalUse.CollisionLayer = terminal ? 1u : 0u;
        if (terminal) _pip.Once("terminal");
        if (BoardService.MailOpen(s) && !BoardService.Delegated(s, _content)) { _pip.Once("mail"); if (s.MailMissed >= 1) _pip.Once("nomail"); }
        if (s.BoardWarned) _pip.Once("solicitor");
        if (terminal && !BoardService.Delegated(s, _content) && WorkRules.CanUpgrade(s, _content, BoardService.WorkId) == UpgradeResult.Ok) _pip.Once("tobi");

        // the pager: beeps once for each new thing that needs you
        if (Attention.HasPager(s))
        {
            _pip.Once("pager");
            var now = Attention.Needs(s, _content);
            if (_paged is not null)
                foreach (var need in now.Where(n => !_paged.Contains(n.Key))) _pip.Say("Pager: " + need.Text, "pip.beep");
            _paged = now.Select(n => n.Key).ToHashSet();
        }
        if (_roadBarrier is not null)
        {
            bool open = Onboarding.RoadOpen(s, _content);
            if (open) { _roadBarrier.QueueFree(); _roadBarrier = null; }
            else if ((_roadBarrier.GlobalPosition - (_van.Driven ? _van.GlobalPosition : _player.GlobalPosition)).Length() < 25) _pip.Once("closed");
        }
    }

    /// <summary>
    /// The Yard's trade counter (EA2b): the parts for the next project open to you. A crate goes on the van's roof rack; big
    /// parts go out on the Yard's lorry the next working morning. (Hours are checked by the caller, like every door.)
    /// </summary>
    private (string Prompt, Action? Use) YardAction(LotDef lot)
    {
        var s = Sim.State;
        if (Telo.Sim.Build.YardRules.ForSale(s, _content).FirstOrDefault() is not { } p)
        {
            var lorry = s.Parts.FirstOrDefault(o => o.Value.Lorry && o.Value.ArrivesDay > s.Day);
            return lorry.Key is { } due && _content.Project(due) is { } dp
                ? ($"{lot.Resident}: your order for {dp.Name} goes out on the lorry on {new Telo.Sim.Core.GameDate(lorry.Value.ArrivesDay)}", null)
                : ($"{lot.Resident}: poles, cable, cabinets, racks. \"Nothing on order for you, love. Come back when you're building something.\"", null);
        }
        bool byLorry = p.Parts == PartsBy.Lorry;
        return Telo.Sim.Build.YardRules.CantBuy(s, _content, p) is { } why
            ? ($"Parts for {p.Name}: {why}", null)
            : ($"Buy the parts for {p.Name}: ${p.Cost} ({(byLorry ? "their lorry takes it to the site the next working morning" : "a crate on your van's roof rack")})", () =>
            {
                if (!Telo.Sim.Build.YardRules.Buy(s, _content, p)) return;
                _cargo.Refresh(); SyncProjects();
                _pip.Once(byLorry ? "lorry" : "yard");
            });
    }

    /// <summary>How long the thing this door currently offers takes to do by hand (zero for a knock or a chat).</summary>
    private float LotHold(LotDef lot)
    {
        var s = Sim.State;
        if (lot.Kind == LotKind.Yard) return Hold(Telo.Sim.Build.YardRules.BuyMinutes);
        if (TownRules.FaultAt(s, lot.Id) is not null) return Hold(TownRules.RepairMinutes);
        if (TownRules.JobAt(s, lot.Id) is { } job && _town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: null }) return Hold(job.Hours * 60);
        return 0;
    }

    private void WireLot(LotView view)
    {
        view.Door.HoldSeconds = () => LotAction(view.Lot).Use is null ? 0f : LotHold(view.Lot);
        view.Door.HoldSound = () => LotSounds(view.Lot).Hold;
        view.Door.DoneSound = () => LotSounds(view.Lot).Done;
        view.Door.Prompt = () => LotAction(view.Lot).Prompt;
        view.Door.CanUse = () => LotAction(view.Lot).Use is not null;
        view.Door.OnUse = () => LotAction(view.Lot).Use?.Invoke();
        if (view.Counter is { } counter)
        {
            bool Shut() => !_ignoreHours && HomeRules.ShopShut(Sim.State, _content, view.Lot);
            counter.Prompt = () => Shut() ? $"The counter is {HomeRules.WhyNot(Sim.State, _content, view.Lot)}" : Sim.State.Cash >= TownRules.ModemPrice
                ? $"Buy a modem at the counter: ${TownRules.ModemPrice} (you have {Sim.State.Modems})"
                : $"A modem is ${TownRules.ModemPrice}. You have ${Sim.State.Cash}";
            counter.CanUse = () => !Shut() && Sim.State.Cash >= TownRules.ModemPrice;
            counter.OnUse = () => { if (!Shut() && TownRules.BuyModem(Sim.State)) Sfx.Play("cash.till", counter.GlobalPosition); };
            // a second thing on Sol's counter, once the Board has started filling up
            counter.AltPrompt = () => !Shut() && Onboarding.DeskOpen(Sim.State, _content) && Sim.State.LastEvening is { Engaged: > 0 } && BoardRules.CanAddLine(Sim.State) && Sim.State.Cash >= BoardRules.CardPrice
                ? $"Buy a line card for the Board: ${BoardRules.CardPrice}" : null;
            counter.OnAlt = () => { if (!Shut() && BoardRules.BuyCard(Sim.State)) { Sfx.Play("cash.till", counter.GlobalPosition); _cargo.Refresh(); _pip.Once("card"); } };
        }
    }

    private void EnterVan()
    {
        VanDoor();
        _player.SetActive(false);
        _van.SetDriven(true);
        _phone.Reparent(_van.Camera, false);
        _pip.Once("van");
    }

    /// <summary>
    /// Every day starts in bed. After a proper night you are already there; after falling asleep on your feet at two,
    /// PIP has got you home, put the kit back on the van and parked it outside.
    /// </summary>
    private void WakeInBed(bool collapsed)
    {
        if (_player is null || _town is null) return;
        if (_switch?.IsOpen == true) _switch.Close();
        if (_van.Driven) ExitVan(quiet: true);
        if (collapsed)
        {
            _cargo.StowHeld();
            _van.PlaceAt(_town.HqPark, _van.Forward);
        }
        var bed = _town.Hq.GetNode<Node3D>("Bed");
        _player.PlaceAt(bed.GlobalPosition + bed.GlobalBasis.X * 0.9f + _player.Up * 0.3f, _player.Forward);
        _minuteFrac = 0;
    }

    private void ExitVan(bool quiet = false)
    {
        if (!quiet) VanDoor();
        _van.SetDriven(false);
        _player.SetActive(true);
        _phone.Reparent(_player.Camera, false);
        _player.PlaceAt(_van.GlobalPosition + _van.GlobalBasis.X * -2.4f + _van.Up * 0.6f, _van.Forward);
    }

    // ---- loop --------------------------------------------------------------------------------
    public override void _Process(double delta)
    {
        if ((!AnyScreenOpen || _switch.IsOpen) && !_holdClock)
        {
            // time passes only as it is lived: real seconds become game minutes, and nothing else moves the clock
            // the waking day (six till ten) lasts DayLengthSeconds; the night is slept, never lived
            // on a booked job the job clock runs instead: the two-hour window lasts four real minutes (Plan/AppointmentRules)
            float perSecond = Telo.Sim.Plan.AppointmentRules.OnTheClock(Sim.State) is not null
                ? (float)Telo.Sim.Plan.AppointmentRules.Window / Telo.Sim.Plan.AppointmentRules.JobRealSeconds
                : (float)SleepRules.Bedtime / DayLengthSeconds;
            _minuteFrac += (float)delta * perSecond;
            int whole = (int)_minuteFrac;
            if (whole > 0) { _minuteFrac -= whole; Sim.AdvanceMinutes(whole); }
        }
        _sky.SetHour(SkyHour(Hour));
        _hud.SetCrosshair(!AnyScreenOpen && !_van.Driven);
        _hud.SetReading(true);   // the phone carries the numbers now
        _phone.Visible = _deviceUp || !AnyScreenOpen;
        if (_autosaveDue) { _autosaveDue = false; Autosave(); }

        var (next, targetLot) = Guidance.Next(Sim.State, _content);
        SphereBody who = _van.Driven ? _van : _player;

        _slowTick -= (float)delta;
        if (_slowTick <= 0)
        {
            _slowTick = 0.5f;
            SyncProjects();
            SyncQuays();
            if (SleepRules.PastBedtime(Sim.State)) _pip.Once("bedtime");
            if (Sim.State.Appointments.Count > 0) _pip.Once("booked");
            if (Telo.Sim.Plan.AppointmentRules.OnTheClock(Sim.State) is not null) _pip.Once("jobclock");
            if (SleepRules.Level(Sim.State) >= Tiredness.Tired) _pip.Once("tired");
            foreach (var lot in _town.Lots)
            {
                bool job = TownRules.JobAt(Sim.State, lot.Lot.Id) is not null || TownRules.FaultAt(Sim.State, lot.Lot.Id) is not null;
                bool target = lot.Lot.Id == targetLot;
                lot.Marker.Visible = job || target;
                lot.Marker.Text = target ? "▼" : TownRules.FaultAt(Sim.State, lot.Lot.Id) is not null ? "!" : "$";
                lot.Marker.Modulate = target ? new Color(1f, 0.85f, 0.2f) : new Color(0.6f, 0.95f, 0.6f);
            }
            if (!AnyScreenOpen) RefreshIdleScreens();
            _phoneView.Rebuild();
            SyncNez();
            if (_player.Focus is { } lookedAt && (lookedAt.CollisionLayer & FirstPersonController.LookLayer) != 0) _pip.Once("people");   // someone in the street
            SyncHouses(_player.GlobalPosition);
            SyncPaper();
            // who is in: warm windows after dark, and the car on the drive
            foreach (var lot in _town.Lots)
            {
                if (lot.Lights is not null) lot.Lights.Visible = Clock.Dark(Sim.State) && HomeRules.IsHome(Sim.State, _content, lot.Lot);
                if (lot.Car is not null) lot.Car.Visible = !HomeRules.OutAtWork(Sim.State, _content, lot.Lot);
                // in, or letting you work in their front room (the street doesn't show them then: Walkers.WorkUnderWay)
                if (lot.Resident is not null) lot.Resident.Visible = WorkUnderWay(lot.Lot.Id) || HomeRules.IsHome(Sim.State, _content, lot.Lot);
                if (lot.Bay is not null) lot.Bay.Visible = _showBay || Telo.Sim.Build.YardRules.HasBay(Sim.State, _content);
            }
            _cargo.Refresh();
            foreach (var refresh in _lineRefresh) refresh();
            WatchProgress();
            ListenToTheWorld(0.5f);   // the answering machine, Sol's door bell (Hearing.cs)
        }

        if (targetLot is not null && _town.Lots.FirstOrDefault(l => l.Lot.Id == targetLot) is { } t)
            next += $"  ({(t.Position - who.GlobalPosition).Length():0} m)";

        var biome = _planet.BiomeAt(PlanetBuilder.ToSim(who.GlobalPosition));
        string where = $"{biome}  alt {who.Altitude:0} m" + (_van.Driven ? $"  {Mathf.Abs(_van.Speed) * 3.6f:0} km/h{(_van.OnRoad ? "" : " (off-road)")}" : _player.Flying ? "  SURVEY FLIGHT" : "");
        string? prompt = _switch.IsOpen ? (_switch.HoverText.Length > 0 ? _switch.HoverText : "Esc steps back") : AnyScreenOpen ? null
            : _van.Driven ? "[E] Get out   [W/S] drive   [A/D] steer"
            : _player.Focus is { } f ? (!f.CanUse() ? "" : f.HoldSeconds() > 0 ? "[Hold E] " : "[E] ") + f.Prompt() + (f.AltPrompt() is { } alt ? $"   [R] {alt}" : "")
            : _cargo.Held is { } held ? $"Carrying the {held.Label}   [G] put it down" : null;
        _hud.Refresh(Sim, prompt, Hour, where, "");
        _phoneView.Tick((float)delta, Hour, AnyScreenOpen ? "" : "▶ " + next, where);
        // no bars for work (HO1): work points and install spots show their progress on the piece itself (OnHold); a bar is
        // left only for talking and travelling (the Yard, the ferry, the ladder) and the jobs still done at a door (HO4)
        bool bar = !_van.Driven && _player.HoldProgress > 0.01f && _player.Focus is { Pieces: null, OnHold: null };
        _hud.SetHold(bar ? _player.HoldProgress : 0);
        if (bar && _player.Focus is { } barOn) HoldBars.Add($"{barOn.Name}: {barOn.Prompt().Split('(')[0].Trim()}");
    }

    /// <summary>Every hold that still showed the bar this run (what it was on, what it said): --autoplay lists them at the end (HO1).</summary>
    public static readonly SortedSet<string> HoldBars = new(StringComparer.Ordinal);

    public override void _UnhandledInput(InputEvent e)
    {
        if (AnyScreenOpen) return;
        if (_van.Driven && e.IsActionPressed("interact")) { ExitVan(); GetViewport().SetInputAsHandled(); }
        else if (e.IsActionPressed("drop") && !_van.Driven) _cargo.Drop();
        // god keys (the owner's testing tool) work in the editor and debug runs only, never in a player's build (EA6)
        else if (!OS.IsDebugBuild() && e.IsAction("god_help", true) | e.IsAction("god_cash", true) | e.IsAction("god_day", true) | e.IsAction("god_stage", true) | e.IsAction("god_act", true)) { }
        else if (e.IsActionPressed("god_help")) _pip.Say("God keys. F2: $500. F3: next day. F4: finish what the game is asking for. F6: jump to the next act.");
        else if (e.IsActionPressed("god_cash")) God(Sim.GodCash(500));
        else if (e.IsActionPressed("god_day")) { Sim.Sleep(); _minuteFrac = 0; God($"it is {Sim.State.Date}."); }
        else if (e.IsActionPressed("god_stage")) God(Sim.GodNextStage(_planet));
        else if (e.IsActionPressed("god_act")) God(Sim.GodNextAct());
        else if (e.IsActionPressed("save")) Save();
        else if (e.IsActionPressed("load")) Load();
        else if (e.IsActionPressed("cancel")) { OpenPause(); GetViewport().SetInputAsHandled(); }   // PIP's handset comes up (FrontDoor.cs)
    }

    // ---- automation hooks for checks / screenshots -------------------------------------------
    private async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    /// <summary>Sign up neighbours and fit their sockets, as a player would over a couple of days.</summary>
    private void QuickCustomers(int count)
    {
        Sim.State.Modems += count;
        for (int i = 0; i < count; i++) if (Sim.TakeEnquiry() is { } c) TownRules.FitSocket(Sim.State, c.Id);
    }

    private async Task RunSmoke()
    {
        // --- world: the player stands on the room floor, the van drives down Main Street ---
        async Task Physics(int frames) { for (int i = 0; i < frames; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
        _ignoreHours = true;   // these checks are about the work, not the time of day (HOURS below checks that)
        await Physics(90);
        float floor = (float)_planet.Town.HeightM + 0.1f;
        bool standing = _player.IsOnFloor() && Mathf.Abs(_player.Altitude - floor) < 0.3f;
        var vanStart = _van.GlobalPosition;
        EnterVan();
        Input.ActionPress("move_forward");
        await Physics(360);
        Input.ActionRelease("move_forward");
        float drove = (_van.GlobalPosition - vanStart).Length();
        float vanAlt = _van.Altitude - (float)_planet.Town.HeightM;
        ExitVan();
        await Physics(60);
        bool world = standing && drove > 50 && Mathf.Abs(vanAlt) < 3 && _player.IsOnFloor() && _planet.Roads.Count > 0;
        GD.Print($"WORLD {(world ? "OK" : "FAIL")}: standing={standing} vanDrove={drove:0}m vanAlt={vanAlt:0.0} roads={_planet.Roads.Count} lots={_town.Lots.Count}");

        // --- town: every door offers something; an odd job pays ---
        bool doors = _town.Lots.All(l => !string.IsNullOrWhiteSpace(l.Door.Prompt()));
        long cash = Sim.State.Cash;
        bool quietStart = Sim.State.Jobs.Count == 0 && Sim.State.MessagesWaiting == 1 && Sim.State.Log.Count == 1 && _town.Lots.All(l => !l.Door.CanUse());
        Sim.OfferJob();
        var jobLot = _town.Lots.First(l => TownRules.JobAt(Sim.State, l.Lot.Id) is not null);
        jobLot.Door.OnUse!();
        bool handsOn = true;
        if (_oddJobs.TryGetValue(jobLot.Lot.Id, out var oj))
        {
            bool needsToolbox = !oj.Bench.CanUse();
            _kitEverywhere = true;
            for (int i = 0; i < 40 && _oddJobs.ContainsKey(jobLot.Lot.Id); i++) oj.Bench.OnUse!();
            _kitEverywhere = false;
            handsOn = needsToolbox && jobLot.DoorOpen && !_oddJobs.ContainsKey(jobLot.Lot.Id);
            GD.Print($"ODDJOB {(handsOn ? "OK" : "FAIL")}: needsToolbox={needsToolbox} doorOpened={jobLot.DoorOpen}");
        }
        bool paid = quietStart && handsOn && Sim.State.Cash > cash;

        // --- house install: sign someone up, get let in, walk through the door, do every step by hand ---
        Customer? first = null;
        for (int i = 0; i < 10 && (first is null || _town.Lots.First(l => l.Lot.Id == first.LotId).Install is null); i++) { Sim.State.MessagesWaiting = 1; first = Sim.TakeEnquiry(); } // until it is someone in a house
        var home = _town.Lots.First(l => l.Lot.Id == first!.LotId);
        bool house = false;
        if (home.Install is { } site)
        {
            home.Door.OnUse!();
            _player.PlaceAt(home.Body.ToGlobal(new Vector3(0, 0.4f, 5.6f)), -home.Body.GlobalBasis.Z);
            await Physics(20);
            Input.ActionPress("move_forward");
            await Physics(110);
            Input.ActionRelease("move_forward");
            var inside = home.Body.ToLocal(_player.GlobalPosition);
            bool walkedIn = inside.Z < 3.0f && Mathf.Abs(inside.X) < 3.5f && _player.IsOnFloor();
            // carry the kit: pick each thing off the van, put it down in the house; nothing works until it is there
            site.WorkOrder.First().OnUse!();
            bool blocked = _installs[home.Lot.Id].Progress(InstallStep.DropWire) == 0;
            var ladder = _cargo.Items.First(i => i.Tool == Tools.Ladder);
            ladder.OnUse!();
            bool slowed = _cargo.Held == ladder && _player.Pace < 1f;
            foreach (var item in _cargo.Items) { if (_cargo.Held is null) item.OnUse!(); _cargo.Drop(); }
            bool carried = blocked && slowed && _cargo.Held is null && KitOnSite() == Tools.All;
            GD.Print($"CARRY {(carried ? "OK" : "FAIL")}: blocked={blocked} slowed={slowed} onSite={KitOnSite()}");
            foreach (var spot in site.WorkOrder.ToList()) spot.OnUse!();
            if (_installs.ContainsKey(home.Lot.Id)) foreach (var spot in site.WorkOrder.ToList()) spot.OnUse!(); // the test found a fault: redo and sign off
            await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);
            bool stayedOpen = home.DoorOpen;                       // job signed, but you and your kit are still inside
            foreach (var item in _cargo.Items) _cargo.Stow(item);
            _player.GlobalTransform = _town.PlayerSpawn;
            await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);
            bool closedBehind = !home.DoorOpen;
            _player.GlobalPosition = home.Body.ToGlobal(new Vector3(0, 0.4f, 0));   // back inside a closed, finished house
            await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);
            bool neverTrapped = home.DoorOpen;
            _player.GlobalTransform = _town.PlayerSpawn;
            await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);
            closedBehind &= neverTrapped && !home.DoorOpen;
            GD.Print($"DOOR {(stayedOpen && closedBehind ? "OK" : "FAIL")}: stayedOpenWhileInside={stayedOpen} closedAfterLeaving={closedBehind}");
            house = stayedOpen && closedBehind && carried && walkedIn && first!.SocketFitted && site.Fitted && Sim.State.Defects.All(d => d.Source != "install");
            GD.Print($"HOUSE {(house ? "OK" : "FAIL")}: walkedIn={walkedIn} at {inside} fitted={first!.SocketFitted}");
            _player.GlobalTransform = _town.PlayerSpawn;
            await Physics(30);
        }

        // --- install: sockets, then the switchboard, by real mouse clicks ---
        QuickCustomers(3);
        _switch.Open();
        await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
        // real mouse clicks on the object: take a jumper, touch the first waiting terminal, touch its port
        var firstPos = SwitchRules.Pending(Sim.State)[0];
        int firstRow = Sim.State.Switch.Positions.IndexOf(firstPos);
        foreach (string key in new[] { "hook", $"terminal:{firstRow}", $"port:{firstPos.AssignedPort}" })
        {
            var at = _switch.DisplayPointFor(key, _player.Camera);
            foreach (bool down in new[] { true, false })
            {
                GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = at, GlobalPosition = at }, true);
                await Frames(2);
            }
        }
        bool clicked = firstPos.Jumper == firstPos.AssignedPort;
        GD.Print($"SWITCHBOARD {(clicked ? "OK" : "FAIL")}: three clicks ran a jumper from terminal {firstRow} to port {firstPos.Jumper}");
        // the rest the proper way (read, test, spare if bad), then a click on the test switch
        foreach (var pos in SwitchRules.Pending(Sim.State))
        {
            SwitchRules.ReadTag(Sim.State, pos.CustomerId);
            int port = SwitchRules.TestPort(Sim.State, pos.AssignedPort) ? pos.AssignedPort : SwitchRules.SparePorts.First(i => SwitchRules.OnPort(Sim.State, i) is null);
            SwitchRules.Jumper(Sim.State, pos.CustomerId, port);
        }
        var sw = _switch.DisplayPointFor("switch", _player.Camera);
        foreach (bool down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = sw, GlobalPosition = sw }, true);
            await Frames(2);
        }
        bool perfect = SwitchRules.Pending(Sim.State).Count == 0 && Sim.State.LiveSubscribers >= 3;
        _switch.Close();
        _almanac.Open(InterfaceTier.Terminal); _almanac.Close();
        _notebook.Open(InterfaceTier.Paper); _notebook.Close();
        // --- the first automation stage: hire the technician, they connect someone without you, a fault needs a repair visit ---
        bool roadShut = _roadBarrier is not null;
        Sim.State.Cash += 1000; Sim.State.Modems += 3;
        bool hired = WorkRules.Upgrade(Sim.State, _content, "install") == UpgradeResult.Ok;
        Customer? next = null;
        for (int i = 0; i < 6 && next is null; i++) { Sim.State.MessagesWaiting = 1; next = Sim.TakeEnquiry(); }
        // paper and people: nothing happens until the ticket is taken off the rail and put in Jory's hand
        Sim.AdvanceDays(2);
        bool waited = next is { Installed: false };
        SyncPaper();
        var slip = StaffRules.Tickets(Sim.State, _content).First(t => t.Key == $"install:{next!.Id}");
        bool onRail = _rail.CanUse(slip) && _figures.ContainsKey("install") && !_figures["install"].Hot.CanUse();
        _rail.Use(slip);
        _figures["install"].Hot.OnUse!();
        bool handed = Sim.State.Assigned.ContainsKey(slip.Key) && _clipboard.Count == 0;
        for (int i = 0; i < 4 && !next!.Installed; i++) Sim.AdvanceDay();
        bool techDid = waited && onRail && handed && next is { Installed: true } && Sim.State.TechInstalls > 0;
        GD.Print($"TICKETS {(techDid ? "OK" : "FAIL")}: waitedWithoutTicket={waited} onRail={onRail} handedOver={handed} done={next!.Installed}");

        // people keep hours: on a weekday morning the family's car is gone and nobody answers; in the evening the windows are lit
        _ignoreHours = false;
        while (Clock.Weekday(Sim.State.Day) != DayOfWeek.Tuesday) Sim.AdvanceDay();
        var famLot = _town.Lots.First(l => l.Lot.Archetype == "family" && l.Car is not null);
        Sim.State.Minute = 5 * 60; _slowTick = 0; await Frames(3);
        bool outByDay = !famLot.Car!.Visible && !famLot.Door.CanUse() && famLot.Door.Prompt().Contains("car");
        Sim.State.Minute = 15 * 60 + 30; _slowTick = 0; await Frames(3);   // half nine: dusk comes late now (Clock.Dark), before bedtime at ten
        bool inByNight = famLot.Car.Visible && famLot.Lights!.Visible;
        _ignoreHours = true;
        bool hours = outByDay && inByNight;
        GD.Print($"HOURS {(hours ? "OK" : "FAIL")}: outAtEleven={outByDay} homeAndLitAtHalfNine={inByNight}");

        // the depot: lease 1 Main Street, and from the next working morning tickets are collected without you
        Sim.State.Cash += 500;
        var depotLot = _town.Lots.First(l => l.Lot.Kind == LotKind.Depot);
        depotLot.Door.OnUse!();
        Customer? later = null;
        for (int i = 0; i < 8 && later is null; i++) { Sim.State.MessagesWaiting = 1; later = Sim.TakeEnquiry(); }
        for (int i = 0; i < 5 && later is { Installed: false }; i++) Sim.AdvanceDay();
        bool depot = Sim.State.HasDepot && later is { Installed: true };
        GD.Print($"DEPOT {(depot ? "OK" : "FAIL")}: leased={Sim.State.HasDepot} collectedAndDone={later?.Installed}");
        techDid &= hours && depot;
        Sim.State.Defects.Add(new LatentDefect { Id = "defect-smoke", SurfaceDay = Sim.State.Day + 1, Source = "technician", CustomerId = next!.Id, Text = "a loose terminal" });
        Sim.AdvanceDay();
        var faultLot = _town.Lots.First(l => l.Lot.Id == next.LotId);
        bool needsKit = TownRules.FaultAt(Sim.State, faultLot.Lot.Id) is not null && !faultLot.Door.CanUse();
        _kitEverywhere = true;
        faultLot.Door.OnUse!();
        _kitEverywhere = false;
        await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);
        bool roadGate = roadShut && _roadBarrier is null;
        bool auto = hired && techDid && needsKit && roadGate && Sim.State.Faults.Count == 0;
        GD.Print($"AUTOMATION {(auto ? "OK" : "FAIL")}: hired={hired} techDid={techDid} faultNeedsKit={needsKit} roadGate={roadGate} faultsLeft={Sim.State.Faults.Count}");
        // --- new infrastructure: build the whole pole line to the farm, pole by span ---
        Sim.State.Cash += 2000;
        bool lineBuilt = _lines.Count > 0;
        foreach (var (premise, view) in _lines)
        {
            bool needsPole = !view.PlantSpot.CanUse();
            _kitEverywhere = true;
            for (int i = 0; i < 200 && (view.PlantSpot.CanUse() || view.StringSpot.CanUse()); i++)
                if (view.PlantSpot.CanUse()) view.PlantSpot.OnUse!(); else view.StringSpot.OnUse!();
            _kitEverywhere = false;
            bool served = Sim.State.Customers.Any(c => c.PremiseId == premise.Id);
            lineBuilt &= needsPole && served;
            GD.Print($"LINE {(needsPole && served ? "OK" : "FAIL")}: {premise.Name} poles={view.Count} needsPole={needsPole} served={served}");
        }
        // --- catalogue: a subscriber orders something; it is fitted by hand and their bill goes up ---
        bool catalogue = false;
        if (Sim.OfferOrder() is { } ord && Sim.State.Customers.First(c => c.Id == ord.CustomerId) is { } buyer && _town.Lots.First(l => l.Lot.Id == buyer.LotId) is { } shopper)
        {
            long feeBefore = buyer.MonthlyFee, cashBefore = Sim.State.Cash;
            shopper.Door.OnUse!();
            _kitEverywhere = true;
            for (int i = 0; i < 14 && _oddJobs.TryGetValue(shopper.Lot.Id, out var fit); i++) fit.Bench.OnUse!();
            _kitEverywhere = false;
            var bought = _content.Products[ord.ProductId];
            catalogue = buyer.Products.Contains(bought.Id) && buyer.MonthlyFee == feeBefore + bought.MonthlyExtra && Sim.State.Cash == cashBefore + bought.Price - bought.Cost;
            GD.Print($"CATALOGUE {(catalogue ? "OK" : "FAIL")}: {buyer.Name} bought {bought.Name}, fee {feeBefore}->{buyer.MonthlyFee}");
        }
        // --- carry: the whole town rings the Board on two lines; a line card is bought, carried and fitted ---
        Sim.GodNextStage(_planet);                                   // connect everyone
        foreach (var w in BoardService.Waiting(Sim.State)) w.HasAccount = true;
        Sim.AdvanceDay();
        for (int i = 0; i < 14 && (Sim.State.LastEvening?.Engaged ?? 0) == 0; i++) Sim.AdvanceDay();   // some evenings are quiet; a fortnight never is
        int engagedBefore = Sim.State.LastEvening?.Engaged ?? 0;
        Sim.State.Cash += 500;
        var solCounter = _town.Lots.First(l => l.Counter is not null).Counter!;
        bool offered = solCounter.AltPrompt() is not null;
        solCounter.OnAlt!();
        bool needsCard = Sim.State.LineCards == 1 && !_rack.Slot.CanUse();
        _kitEverywhere = true; _rack.Slot.OnUse!(); _kitEverywhere = false;
        bool board = engagedBefore > 0 && offered && needsCard && BoardRules.Home(Sim.State).LinesIn == 3 && Sim.State.LineCards == 0;
        GD.Print($"BOARD {(board ? "OK" : "FAIL")}: engagedOnTwoLines={engagedBefore} cardOffered={offered} needsCarrying={needsCard} linesNow={BoardRules.Home(Sim.State).LinesIn}");
        // --- the Board's terminal: let a new caller in with the number keys; in act one, run the night mail ---
        bool terminalShown = _terminal.Visible;
        foreach (var w in BoardService.Waiting(Sim.State)) w.HasAccount = true;
        Sim.State.Customers.First(c => c.Live && c.Installed).HasAccount = false;
        _board.Open(InterfaceTier.Terminal);
        _board.Press(1); _board.Press(1);
        bool letIn = BoardService.Waiting(Sim.State).Count == 0;
        Sim.GodNextAct();
        _board.Rebuild();
        _board.Press(3);
        bool mailed = BoardService.MailRunToday(Sim.State) && Sim.State.MailBillCents > 0;
        _board.Press(0);
        bool sysop = terminalShown && letIn && mailed && !_board.IsOpen;
        GD.Print($"TERMINAL {(sysop ? "OK" : "FAIL")}: shown={terminalShown} letIn={letIn} mailed={mailed} closed={!_board.IsOpen}");
        Sim.AdvanceDays(700);
        var reloaded = new Simulation(_content, SaveCodec.FromJson(SaveCodec.ToJson(Sim.State)));
        bool ok = world && doors && paid && house && auto && lineBuilt && catalogue && board && sysop && clicked && perfect && reloaded.State.Day == Sim.State.Day && Sim.State.ActIndex >= 1;
        GD.Print($"SMOKE {(ok ? "OK" : "FAIL")}: doors={doors} paid={paid} perfect={perfect} {Sim.State.Date} act={Sim.State.ActIndex} subs={Sim.State.LiveSubscribers} cash={Sim.State.Cash}");
        GetTree().Quit(ok ? 0 : 1);
    }

    /// <summary>
    /// People who walk (EA2c): Main Street at its busiest moment in the next eight weeks, then one of them close up, as you'd see
    /// them in the street with the crosshair on them (their name, mood and line under it). The clock is held still for both and
    /// put back afterwards; the days moved on stay moved on.
    /// </summary>
    private async Task PeopleShots(string path, Camera3D cam, Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var s = Sim.State;
        for (int i = 0; Onboarding.Current(s, _content) != OnboardingStep.Free && i < 60; i++) Sim.GodNextStage(_planet);   // routines start once the first hour is learned
        var main = _town.Lots.Where(l => l.Lot.Kind == LotKind.House && TownBuilder.StreetOf(l.Lot)?.Name == "Main Street").ToList();
        // the busiest 32 m of Main Street at any minute from nine till seven, over the next eight weeks: people out on the
        // pavement count most, someone on a doorstep a little
        (double N, int Day, int Minute, float East) best = (-1, s.Day, 4 * 60, 0);
        for (int d = s.Day + 1; d <= s.Day + 56; d++)
        {
            var trips = main.SelectMany(l => PeopleRules.Day(s, _content, l.Lot, d).Select(o => (l.Lot, o, Yours: PeopleRules.ProviderOf(s, _content, l.Lot) == Provider.Yours))).ToList();
            if (trips.Count < 2) continue;
            for (int m = 3 * 60; m <= 13 * 60; m++)
            {
                var spots = trips.Select(t => (At: _walkers.SpotOn(t.Lot, t.o, m + 0.5), t.Yours)).Where(t => t.At is not null).Select(t => (P: t.At!.Value, t.Yours)).ToList();
                if (spots.Count < 2) continue;
                for (float x0 = -80; x0 <= 60; x0 += 4)
                {
                    var inside = spots.Where(p => p.P.X >= x0 && p.P.X <= x0 + 32).ToList();
                    double n = inside.Sum(p => Mathf.Abs(p.P.Y - TownBuilder.StreetSouth) < 6 ? 1 : 0.6)
                        + (inside.Any(p => p.Yours) && inside.Any(p => !p.Yours) ? 0.5 : 0);   // amber and blue both in the picture
                    if (n > best.N) best = (n, d, m, x0);
                }
            }
        }
        while (s.Day < best.Day) Sim.AdvanceDay();
        int minuteWas = s.Minute; float fracWas = _minuteFrac; bool hoursWas = _ignoreHours;
        _holdClock = true; _ignoreHours = false;
        s.Minute = best.Minute; _minuteFrac = 0.5f; _slowTick = 0;
        var cur = cam.Current; cam.Current = true;
        float x = best.East;
        // down the street from upstairs-window height, the first of them a few metres off, the rest along the pavements
        cam.GlobalTransform = TownBuilder.Place(_planet, x + 20, TownBuilder.StreetSouth, 0, 30);
        await Frames(4);
        var site = _planet.Town; var c0 = PlanetBuilder.ToGodot(site.Dir).Normalized(); var ex = Vector3.Up.Cross(c0).Normalized(); var nx = c0.Cross(ex);
        float r = (float)(_planet.RadiusM + site.HeightM);
        Vector2 SiteOf(Vector3 g) { var d = g.Normalized(); return new Vector2(d.Dot(ex) * r, -d.Dot(nx) * r); }
        var inFrame = _walkers.Shown.Select(w => SiteOf(w.Body.GlobalPosition)).Where(p => p.X >= x - 2 && p.X <= x + 34 && p.Y > -6 && p.Y < 40).ToList();
        float first = inFrame.Count > 0 ? inFrame.Min(p => p.X) : x;
        var mid = inFrame.Count > 0 ? inFrame.Aggregate(Vector2.Zero, (acc, p) => acc + p) / inFrame.Count : new Vector2(x + 20, TownBuilder.StreetSouth);
        await shot("-people", TownBuilder.Place(_planet, first - 12, TownBuilder.StreetSouth + 1.2f, 0, 4.0f).Origin,
            TownBuilder.Place(_planet, mid.X + 6, TownBuilder.StreetSouth * 0.6f + mid.Y * 0.4f, 0, 0.3f).Origin, null);
        var seen = _walkers.Shown.ToList();
        GD.Print($"PEOPLE {seen.Count} out at {Clock.TextAt(s.Minute)} on {s.Date} (stretch {x}..{x + 32} m, score {best.N}, {inFrame.Count} in it): " + string.Join("; ", seen.Select(w => $"{w.Kind} {PeopleRules.Describe(s, _content, w.Lot)} at {SiteOf(w.Body.GlobalPosition).Round()}")));

        // close up: stand in front of someone coming down their garden path (the house behind them), or walking along the
        // pavement, a step to the road side of them (the poles and lamps stand on the far side), and look at them. Not someone
        // heading for a door: in front of them is the house.
        Vector3 Roadward(Node3D b)
        {
            var up = b.GlobalPosition.Normalized();
            var toStreet = TownBuilder.Place(_planet, SiteOf(b.GlobalPosition).X, TownBuilder.StreetSouth).Origin - b.GlobalPosition;
            return (toStreet - up * toStreet.Dot(up)).Normalized();
        }
        float Towards(Node3D b) => b.GlobalBasis.Z.Normalized().Dot(Roadward(b));   // 1: walking to the street, -1: to a door
        if (seen.Where(w => w.Kind == WhereKind.Walking && Towards(w.Body) > -0.5f)
                .OrderBy(w => Towards(w.Body) > 0.5f ? 0 : 1).ThenBy(w => w.Body.GlobalPosition.DistanceTo(cam.GlobalPosition)).FirstOrDefault() is { Body: not null } who)
        {
            var body = who.Body; var bup = body.GlobalPosition.Normalized(); var face = body.GlobalBasis.Z.Normalized();
            var aside = face.Cross(bup).Normalized();
            if (aside.Dot(Roadward(body)) < 0) aside = -aside;
            _player.PlaceAt(body.GlobalPosition + face * 3.1f + aside * 1.2f + bup * 0.3f, -face);
            cam.Current = false; _player.Camera.Current = true;
            _player.Camera.Rotation = new Vector3(-0.1f, 0, 0);
            for (int i = 0; i < 20; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            _player.FaceTowards(body.GlobalPosition - _player.GlobalPosition);
            for (int i = 0; i < 6; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            await Frames(10);
            GD.Print($"PEOPLE-LOOK focus={(_player.Focus == who.Hot ? "on them" : _player.Focus is null ? "nothing" : "something else")}: {_player.Focus?.Prompt()}");
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-people-look.png"));
            _player.Camera.Current = false;
            _player.GlobalTransform = _town.PlayerSpawn;
            _player.Camera.Rotation = new Vector3(-0.15f, 0, 0);
        }
        cam.Current = cur;
        s.Minute = minuteWas; _minuteFrac = fracWas; _ignoreHours = hoursWas; _holdClock = false;
    }

    /// <summary>EA3a: Millbrook's Market Street from its east end towards Mill Lane and the hill, then from above with the road back to the farm.</summary>
    private async Task MillbrookShots(Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        if (_planet.SiteById("millbrook") is not { } mb) return;
        await shot("-millbrook", TownBuilder.Place(_planet, mb, 56, 46, 0, 11).Origin, TownBuilder.Place(_planet, mb, -26, -10, 0, 3).Origin, null);
        await shot("-millbrook-air", TownBuilder.Place(_planet, mb, 120, 150, 0, 160).Origin, TownBuilder.Place(_planet, mb, -40, -40).Origin, null);
    }

    /// <summary>Screenshots show the Yard's loading bay whatever the act.</summary>
    private bool _showBay;

    private async Task TakeScreenshot(string path)
    {
        Input.MouseMode = Input.MouseModeEnum.Visible; // stray mouse motion must not move the camera
        _ignoreHours = true;
        _dayClock = DayLengthSeconds * 0.2f;            // mid-morning light
        var cam = new Camera3D { Near = 0.1f, Far = 60000, Fov = 65 };
        AddChild(cam);
        cam.Current = true;
        async Task Shot(string suffix, Vector3 from, Vector3 lookAt, Vector3? camUp = null)
        {
            cam.LookAtFromPosition(from, lookAt, camUp ?? from.Normalized());
            await Frames(12);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", suffix + ".png"));
        }
        await Frames(30);
        // --shots=people: only the people in the street (quick to look at while working on them)
        if (OS.GetCmdlineUserArgs().Contains("--shots=people")) { QuickCustomers(5); await PeopleShots(path, cam, Shot); GetTree().Quit(); return; }
        // --shots=millbrook: only Millbrook and the farm road out to it
        if (OS.GetCmdlineUserArgs().Contains("--shots=millbrook")) { await MillbrookShots(Shot); GetTree().Quit(); return; }
        // --shots=farland: only Farland and the ferry (EA3b)
        if (OS.GetCmdlineUserArgs().Contains("--shots=farland")) { await FarlandShots(Shot); GetTree().Quit(); return; }
        // --shots=halden (with --from=act5): the data centre at each stage, inside, lit at night, from the roof, the card (Halden.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=halden")) { await HaldenShots(path, Shot); GetTree().Quit(); return; }
        // --shots=settings: the settings page and PIP's how-to-play, leaned into on the desk (SettingsShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=settings")) { await SettingsShots(path, Shot); GetTree().Quit(); return; }
        // --shots=title: the title letter, the load page, and the pause page on PIP's handset (EA6a, FrontDoor.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=title")) { if (await TitleShots(path, cam)) GetTree().Quit(); return; }
        // --shots=look: the outdoors in its light, with the frame rate at each view (LOOK1, LookShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=look")) { await LookShots(Shot); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=roads")) { await RoadShots(Shot); GetTree().Quit(); return; }
        var hq = _town.Centre; var up = hq.Normalized();
        await Shot("-town", TownBuilder.Place(_planet, 22, 40, 0, 7).Origin, hq + up * 2);
        await Shot("-shop", TownBuilder.Place(_planet, 70, 20, 0, 2.2f).Origin, TownBuilder.Place(_planet, 76, 1, 0, 2).Origin);
        await Shot("-aerial", TownBuilder.Place(_planet, 250, 500, 0, 420).Origin, hq);
        await Shot("-hq", _town.Hq.ToGlobal(new Vector3(-2.4f, 1.75f, 2.1f)), _town.Hq.ToGlobal(new Vector3(1.2f, 0.7f, -1.9f)));
        await Shot("-desk", _town.Hq.ToGlobal(new Vector3(1.0f, 1.45f, -0.5f)), _town.Hq.ToGlobal(new Vector3(1.4f, 0.8f, -2.05f)));
        await Shot("-gardens", TownBuilder.Place(_planet, -40, -18, 0, 11).Origin, TownBuilder.Place(_planet, -20, -10, 0, 0).Origin);
        await Shot("-fields", TownBuilder.Place(_planet, 140, 190, 0, 22).Origin, TownBuilder.Place(_planet, 230, 290, 0, 0).Origin);
        if (_nadir != Vector3.Zero)
        {
            var nu = _nadir.Normalized(); var side = nu.Cross(Vector3.Up).Normalized();
            if (side.LengthSquared() < 0.1f) side = nu.Cross(Vector3.Right).Normalized();
            await Shot("-nadir", _nadir + nu * 30 + side * 70 + nu.Cross(side) * 40, _nadir + nu * 8, nu);
        }
        if (_planet.SiteById("farm-hollow") is { } farm)
        {
            var f = TownBuilder.Place(_planet, farm, 0, 0).Origin;
            await Shot("-farm", TownBuilder.Place(_planet, farm, -25, 45, 0, 9).Origin, f + f.Normalized() * 2);
            await Shot("-road", ((hq + f) / 2).Normalized() * (hq.Length() + 260), (hq + f) / 2, (f - hq).Normalized());
        }
        // EA2f: the villages opened by projects in Acts 1-2
        foreach (var id in new[] { "wrenfold", "kettle-cross", "highmoor" })
            if (_planet.SiteById(id) is { } v)
                await Shot($"-{id}", TownBuilder.Place(_planet, v, -10, 62, 0, 14).Origin, TownBuilder.Place(_planet, v, 0, 4, 0, 2).Origin);
        await MillbrookShots(Shot);
        foreach (var (prop, mark) in VillageLandmarks.Placed)
            await Shot($"-{prop}", mark.ToGlobal(new Vector3(7f, 6f, 20f)), mark.ToGlobal(new Vector3(0, 2f, 0)));
        await FarlandShots(Shot);
        // EA2b: the Yard, with its loading bay as it is from Act 2, and a crate on the van's roof rack
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Yard) is { } yardView)
        {
            _showBay = true;
            if (yardView.Bay is not null) yardView.Bay.Visible = true;
            await Shot("-yard", yardView.Body.ToGlobal(new Vector3(-6f, 5.5f, 24f)), yardView.Body.ToGlobal(new Vector3(-1.5f, 2.2f, 0f)));
            await Shot("-yard-counter", yardView.Body.ToGlobal(new Vector3(1.2f, 1.75f, 9.5f)), yardView.Body.ToGlobal(new Vector3(0f, 1.5f, 5f)));
            _showBay = false;
            // a crate of parts roped on the van's roof rack (an order made up for the picture, then taken back)
            Sim.State.Parts["shot"] = new PartsOrder();
            _cargo.Refresh();
            await Shot("-crate", _van.ToGlobal(new Vector3(3.6f, 3.4f, 2.2f)), _van.ToGlobal(new Vector3(0, 1.6f, -0.2f)));
            Sim.State.Parts.Remove("shot");
            _cargo.Refresh();
        }
        // DC1: Halden Flats, where the data centre goes (the building itself is DC2)
        if (_planet.SiteById("halden") is { } flats)
            await Shot("-halden", TownBuilder.Place(_planet, flats, -16, -1, 0, 3.2f).Origin, TownBuilder.Place(_planet, flats, -30, -22, 0, 1.2f).Origin);
        // a house part-way through an install: outside wall, then indoors
        Customer? shown = null;
        for (int i = 0; i < 10 && (shown is null || _town.Lots.First(l => l.Lot.Id == shown.LotId).Install is null); i++) { Sim.State.MessagesWaiting = 1; shown = Sim.TakeEnquiry(); }
        if (shown is not null && _town.Lots.First(l => l.Lot.Id == shown.LotId) is { Install: { } site } home)
        {
            if (_roadBarrier is not null) await Shot("-barrier", _roadBarrier.ToGlobal(new Vector3(5, 2.2f, -14)), _roadBarrier.ToGlobal(new Vector3(0, 1.2f, 0)));
            await Shot("-van", _van.ToGlobal(new Vector3(2.6f, 2.0f, 5.2f)), _van.ToGlobal(new Vector3(0, 1.2f, 1.6f)));
            home.Door.OnUse!();
            var order = site.WorkOrder.ToList();
            Vector3 L(float x, float y, float z) => home.Body.ToGlobal(new Vector3(x, y, z));
            // the kit, carried over and put down by the wall
            _player.PlaceAt(L(-2.2f, 0.3f, 5.2f), -home.Body.GlobalBasis.Z);
            foreach (var item in _cargo.Items.Where(i => i.Tool != Tools.ModemBox))
            {
                _player.PlaceAt(L(-3.4f + 0.7f * _cargo.Items.IndexOf(item), 0.05f, 4.9f), -home.Body.GlobalBasis.Z);
                item.OnUse!(); _cargo.Drop();
            }
            _kitEverywhere = true;
            order[0].OnUse!(); order[1].OnUse!();
            await Shot("-install", L(-1.2f, 1.7f, 7.5f), L(-2.6f, 1.6f, 3.5f));
            for (int i = 2; i < 8; i++) order[i].OnUse!();
            await Shot("-house", L(2.6f, 1.7f, 2.6f), L(-3.2f, 0.7f, 0.6f));
            await Shot("-house2", L(-2.8f, 1.7f, 2.4f), L(2.5f, 0.9f, -2.2f));
        }
        // an odd job being done by hand on someone's rug
        OddJob? odd = null;
        for (int i = 0; i < 12 && (odd is null || _town.Lots.First(l => l.Lot.Id == odd.LotId).Install is null || _installs.ContainsKey(odd.LotId)); i++) odd = Sim.OfferJob();
        if (odd is not null && _town.Lots.First(l => l.Lot.Id == odd.LotId) is { Install: not null } jv)
        {
            jv.Door.OnUse!();
            if (_oddJobs.TryGetValue(jv.Lot.Id, out var doing)) { doing.Bench.OnUse!(); doing.Bench.OnUse!(); }
            await Shot("-oddjob", jv.Body.ToGlobal(new Vector3(-0.6f, 1.5f, 1.6f)), jv.Body.ToGlobal(new Vector3(1.5f, 0.3f, -0.9f)));
        }
        // the pole line to the farm, part built
        if (_lines.Count > 0)
        {
            var (_, line) = _lines[0];
            _kitEverywhere = true;
            Sim.State.Cash += 500;
            for (int i = 0; i < 6; i++) line.PlantSpot.OnUse!();
            for (int i = 0; i < 4; i++) line.StringSpot.OnUse!();
            Vector3 a = line.PolePosition(1), b = line.PolePosition(5), u = a.Normalized();
            await Shot("-poles", a + u * 4f + (a - b).Normalized() * 14f + (b - a).Cross(u).Normalized() * 9f, b + u * 4f);
        }
        await Shot("-orbit", (up + _town.Hq.GlobalBasis.X * 0.5f + _town.Hq.GlobalBasis.Z * 0.35f).Normalized() * (float)_planet.RadiusM * 3.3f, Vector3.Zero, Vector3.Up);

        // inside: the room with its live screens, then leaning in to each
        cam.Current = false; _player.Camera.Current = true;
        _player.Camera.Rotation = new Vector3(-0.15f, 0, 0);
        QuickCustomers(3);
        RefreshIdleScreens();
        async Task Inside(string suffix) { await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout); GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", suffix + ".png")); }
        await Inside("-room");
        // the switchboard part-way through a job: one line done properly, one hot-wired, one still to do
        if (SwitchRules.Pending(Sim.State) is { Count: >= 2 } todo)
        {
            SwitchRules.Jumper(Sim.State, todo[0].CustomerId, todo[0].AssignedPort);
            Sim.ThrowSwitch();
            SwitchRules.HotWire(Sim.State, todo[1].CustomerId);
        }
        _switch.Open(); await Inside("-switchboard"); _switch.Close(); await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        _almanac.Open(InterfaceTier.Terminal); await Inside("-pip"); _almanac.Close(); await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        _notebook.Open(InterfaceTier.Paper); await Inside("-notebook"); _notebook.Close();
        // the pointer drawn on each kind of screen: pencil, block, arrow, and the modern hand over a button
        foreach (var (view, tier, name) in new (ModalView, InterfaceTier, string)[] { (_notebook, InterfaceTier.Paper, "paper"), (_notebook, InterfaceTier.Database, "database"), (_almanac, InterfaceTier.Dashboard, "dashboard") })
        {
            await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
            view.Open(tier); WorldScreen.Of(view)?.ShowPointer(new Vector2(700, 380), onButton: tier == InterfaceTier.Dashboard);
            await Inside($"-pointer-{name}"); view.Close();
        }
        // the Board at half past seven with the whole town on two lines
        for (int i = 0; i < 12 && (Sim.State.Staff == 0 || TownRules.Prospects(Sim.State, _content).Any() || !_lines.All(l => LineRules.Complete(Sim.State, _planet, l.Premise))); i++) Sim.GodNextStage(_planet);
        Sim.AdvanceDays(2);
        _dayClock = DayLengthSeconds * (19.6f - 6f) * 60f / SleepRules.Bedtime;
        await ToSignal(GetTree().CreateTimer(1.2), SceneTreeTimer.SignalName.Timeout);
        _player.Camera.Current = false; cam.Current = true;
        cam.GlobalTransform = _rack.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(0.1f, 0.05f, 1.15f));
        await Frames(12);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-board.png"));

        // the wall of your room: job tickets on the rail and the calendar with pay day on it
        Sim.State.Modems += 4;
        for (int i = 0; i < 6; i++) { Sim.State.MessagesWaiting = 1; Sim.TakeEnquiry(); }
        while (!Clock.IsWorkingDay(Sim.State.Day) || Clock.Weekday(Sim.State.Day) == DayOfWeek.Friday) Sim.AdvanceDay();
        _dayClock = DayLengthSeconds * (9.5f - 6f) * 60f / SleepRules.Bedtime;
        SyncPaper();
        if (StaffRules.Tickets(Sim.State, _content).FirstOrDefault(t => _rail.CanUse(t)) is { } pick) _rail.Use(pick);
        cam.GlobalTransform = _rail.GlobalTransform * new Transform3D(new Basis(Vector3.Up, 0.12f), new Vector3(0.62f, 0.02f, 1.75f));
        await Frames(12);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-wall.png"));
        // the ad board and the timesheet: plan tomorrow, put up leaflets
        BookingRules.SetAds(Sim.State, _content, 1);
        Telo.Sim.Plan.PlanRules.AutoPlan(Sim.State, _content, _planet, Sim.State.Day); SyncPaper();
        cam.GlobalTransform = _ads.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(0, 0, 1.1f));
        await Frames(12);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-ads.png"));
        cam.GlobalTransform = _sheet.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(0, 0, 1.0f));
        await Frames(12);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-timesheet.png"));
        // Jory waiting at your door for a ticket
        if (_figures.TryGetValue("install", out var jory))
        {
            cam.LookAtFromPosition(jory.GlobalPosition + jory.GlobalBasis.Z * 3.2f + jory.GlobalBasis.X * 1.4f + jory.GlobalBasis.Y * 1.5f, jory.GlobalPosition + jory.GlobalBasis.Y * 1.1f, jory.GlobalPosition.Normalized());
            await Frames(12);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-jory.png"));
        }
        // Main Street at half past seven on a working day: lit windows and cars show who is in
        _ignoreHours = false;
        _dayClock = DayLengthSeconds * (19.5f - 6f) * 60f / SleepRules.Bedtime; _slowTick = 0;
        await Frames(4);
        await Shot("-evening", TownBuilder.Place(_planet, -62, 22, 0, 5).Origin, TownBuilder.Place(_planet, -20, 14, 0, 2).Origin);
        _dayClock = DayLengthSeconds * (11f - 6f) * 60f / SleepRules.Bedtime; _slowTick = 0;
        await Frames(4);
        await Shot("-midday", TownBuilder.Place(_planet, -62, 22, 0, 5).Origin, TownBuilder.Place(_planet, -20, 14, 0, 2).Origin);
        await PeopleShots(path, cam, Shot);
        _ignoreHours = true;
        _dayClock = DayLengthSeconds * (19.6f - 6f) * 60f / SleepRules.Bedtime;
        // the sysop's terminal, with a caller waiting and uploads to look through
        cam.Current = false; _player.Camera.Current = true;
        Sim.GodNextAct(); Sim.AdvanceDays(8);
        Sim.State.Customers.First(c => c.Live && c.Installed).HasAccount = false;
        await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);
        _board.Open(InterfaceTier.Terminal); WorldScreen.Of(_board)?.ShowPointer(new Vector2(660, 430)); await Inside("-terminal"); _board.Press(2); await Inside("-terminal-files"); _board.Close();
        // Nez: grow past the point it notices you, let a few weeks go by, and look down the street
        for (int i = 0; Sim.State.LiveSubscribers < Telo.Sim.Nez.NezRules.TerritoryAt + 1 && i < 30; i++) Sim.AddCustomer($"Caller {i}", "family", 30);
        Sim.AdvanceDays(21); SyncNez();
        cam.Current = true;
        if (_nezVan is not null) await Shot("-nez-van", _nezVan.ToGlobal(new Vector3(-6f, 2.4f, 7f)), _nezVan.ToGlobal(new Vector3(0, 1.2f, 0)));
        if (_nezPlaques.Values.FirstOrDefault() is { } plaque) await Shot("-nez-house", plaque.GetParent<Node3D>().ToGlobal(new Vector3(2.5f, 2.2f, 9f)), plaque.GlobalPosition);
        GD.Print($"SHOTS OK fps={Engine.GetFramesPerSecond()}");
        GetTree().Quit();
    }
}
