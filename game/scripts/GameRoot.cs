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
    /// Real seconds in a waking day with nothing on (six in the morning till ten at night); the bed skips the night. The player
    /// picks 8, 12 or 16 minutes on the settings page (GameSettings, D65): the clock's own pace and the holds. Measured at 8.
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
    private StaticBody3D _terminalChests = null!;
    /// <summary>How high the tea chests lift the terminal's table: its screen near eye height, read from standing (IW1).</summary>
    private const float TerminalRaise = 0.5f;
    private WorldScreen _pipScreen = null!, _notebookScreen = null!;
    /// <summary>The part of a game minute lived so far (the sim keeps it: Simulation.Live). The sky and lamps read it for a smooth day.</summary>
    private float _minuteFrac { get => (float)Sim.MinuteFraction; set => Sim.MinuteFraction = value; }
    /// <summary>Screenshots stop the clock so people in the street hold still for the picture.</summary>
    private bool _holdClock;
    private Walkers _walkers = null!;
    private Juice _juice = null!;
    private Audio.MusicPlayer _music = null!;
    private Audio.RadioStation _radio = null!;
    private Audio.TownVoice _townVoice = null!;
    private Ages _ages = null!;
    private int? _ageShotAct;
    /// <summary>Seconds into the day (which starts at six), as the sky and lamps want it. The sim owns the clock; this is a view of it.</summary>
    private float _dayClock
    {
        get => (Sim.State.Minute + _minuteFrac) / SleepRules.Bedtime * DayLengthSeconds;
        set { float m = Mathf.Clamp(value / DayLengthSeconds * SleepRules.Bedtime, 0, Clock.MinutesPerDay - 1); Sim.State.Minute = (int)m; _minuteFrac = m - (int)m; }
    }
    /// <summary>Real seconds of holding E for a job step of this many game minutes: as long as the clock says, within reason, and longer when you're tired.</summary>
    private float Hold(float minutes)
    {
        float secs = (float)DayClock.HoldSeconds(Sim.State, minutes, DayLengthSeconds / SleepRules.Bedtime)
                   * GearRules.HoldDurationScale(Sim.State)
                   * DifficultyRules.HoldScale(Sim.State);
        return DifficultyRules.IsGod(Sim.State) ? MathF.Min(secs, 0.16f) : secs;
    }

    private void ApplyDifficultyFlags()
    {
        if (DifficultyRules.IsGod(Sim.State))
        {
            _ignoreHours = true;
            _kitEverywhere = true;
        }
        else if (!_devRun)
        {
            _ignoreHours = false;
            _kitEverywhere = false;
        }
    }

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
    /// <summary>House installs under way, by lot. Not saved: a half-done job is simply started again.</summary>
    private Dictionary<string, InstallJob> _installs => Sim.Installs;   // the sim keeps the jobs; the houses show them

    /// <summary>The hour the sky, lamps and windows show: the clock's, or the night's while you sleep (TheNight.cs).</summary>
    private float Hour => _nightHour ?? ClockHour;
    /// <summary>Something has the player's attention: a screen in the world, the title letter, PIP's handset held up (FrontDoor.cs), or the early-access card (Halden.cs).</summary>
    /// <summary>
    /// Something holds the player still: the title letter (feet only: you look round the room) or PIP's handset raised at the
    /// pause. Reading paper, working the Board's terminal or the switchboard never does (IW1, IW2, Hands.cs).
    /// </summary>
    private bool AnyScreenOpen => _frontDoor || _deviceUp;

    public override void _Ready()
    {
        if (!_booted && !IsDevRun(OS.GetCmdlineUserArgs())) SaveSlots.MoveFromOldFolder();   // LK1: before the settings are read
        InputSetup.Register();
        GameSettings.Apply();   // the player's window, graphics and volume (automated runs get the defaults)
        AddChild(new Telo.Game.Audio.Sfx());   // hybrid audio: EA7 synth + optional OGG overrides (AUDIO2)
        _juice = new Juice(); AddChild(_juice);   // JUICE1: pooled sparks, dust, confetti, flashes, rings, rain, camera feel
        _music = new Telo.Game.Audio.MusicPlayer(); AddChild(_music);
        _radio = new Telo.Game.Audio.RadioStation();
        _radio.Init(_music);
        _radio.InVan = () => _van.Driven;
        _radio.VanPos = () => _van.GlobalPosition;
        _radio.Planet = () => _planet;
        _radio.ActIndex = () => Sim.State.ActIndex;
        _radio.IsStorm = () => _stormLevel > 0.35f;
        _radio.SetDialGlow = (on, col) => _van.SetRadioDial(on, col);
        _radio.Blip = msg => _pip?.Say(msg);
        _radio.LiveBulletin = () =>
        {
            if (StormRules.Tonight(Sim.State, _content) && StormRules.Forecast(Sim.State, _content) is { } fc) return fc;
            if (EventDeliveryRules.UnreadCount(Sim.State, DeliveryChannel.DeskRadio) > 0)
                return EventDeliveryRules.TuneRadio(Sim.State, _content);
            return null;
        };
        AddChild(_radio);
        _townVoice = new Audio.TownVoice(); AddChild(_townVoice);
        InstallSite.HoldFor = minutes => Hold(minutes);
        InstallSite.Shake = () => SleepRules.Level(Sim.State) switch { Tiredness.Tired => 0.0015f, Tiredness.Exhausted => 0.003f, Tiredness.Wrecked => 0.005f, _ => 0f };   // tired hands (IN2)
        _content = LoadContent();
        // developer flags count for the launch they came with; after Quit to title or a load the game starts as a player's would
        var args = _booted ? Array.Empty<string>() : OS.GetCmdlineUserArgs();
        _booted = true;
        _devRun = IsDevRun(args);
        ulong seed = args.FirstOrDefault(a => a.StartsWith("--seed=")) is { } sa ? ulong.Parse(sa["--seed=".Length..]) : DefaultSeed;
        bool loaded = _pendingState is not null;
        Sim = _pendingState is { } saved ? new Simulation(_content, saved) : Simulation.NewGame(_content, seed);
        _pendingState = null;
        Props.ActNow = () => $"act {Sim.State.ActIndex}";   // ROOM2: which act each fallback box was made in
        SetUpDemo(args);   // DEMO1: the demo stops at Act 0 (never saved: the full game carries the same save on)
        _frontDoor = !_devRun && !loaded;   // the title comes up once the world behind it is built (FrontDoor.cs)
        Sim.Morning += WakeInBed;
        Sim.CalledOff += text => _phoneView?.Say(text, "pip.beep");   // walked off, slept on, or left for another job (D63)
        Sim.Morning += _ => _autosaveDue = true;   // written once the night is over (FrontDoor.cs)

        // The world: a small planet, built from the sim's pure terrain function.
        _planet = new PlanetGen(Sim.State.Seed, PlanetGen.DefaultRadiusM, _content.RoadGates);   // RD1: roads leave by the street ends in places.json
        float radius = (float)_planet.RadiusM;
        PlanetBuilder.Build(this, _planet);
        _sky = new PlanetSky(); AddChild(_sky);
        _sky.Setup(radius, PlanetBuilder.ToGodot(_planet.Town.Dir));
        Juice.SkyLightning = level => _sky.Lightning = level;
        _town = TownBuilder.Build(this, _planet, _content);
        _ages = new Ages(_town);
        _ages.Sync(Sim.State.ActIndex, _nezVan);
        VillageLandmarks.Build(_town.Root, _planet);   // looks: each village's school, pub, chapel...
        foreach (var lot in _town.Lots) WireLot(lot);
        BuildPlots();   // GROW1 + CREW1: building plots and animated construction/moving crews
        _ = BuildRoadsWhenPhysicsIsReady();
        BuildProjects();   // project sites (Projects.cs): shown once open to you

        _almanac = new AlmanacView { Sim = Sim };
        _notebook = new NotebookView { Sim = Sim };
        _board = new BoardView { Sim = Sim };
        BuildRoom(_town.Hq);
        BuildRadio(_town.Hq);   // the radio on the shelf of radio parts: the storm forecast (Storms.cs)
        BuildLeaflet(_town.Hq); // NezTel's leaflet inside the door while a town is losing lines (OldTownsView.cs)
        BuildSolShelf();        // Sol's shelf of boxes (CAL1/SHOP1, Shops.cs)
        BuildExtraShops();      // Dunn's Disposals, Millbrook's shops & Warehouse 9 (SHOP1, Shops.cs)
        BuildCouncilNotice(_town.Hq);   // the council's notice by the door: the pole fee (NezMovesView.cs)

        _player = new FirstPersonController { SeaRadius = radius, FeetHeld = () => _frontDoor, StepSound = GroundSound };   // the pause stops the tree, so nothing else holds you
        AddChild(_player);
        _player.GlobalTransform = _town.PlayerSpawn;

        _van = new Van { SeaRadius = radius, IsPaved = p => _planet.IsPaved(PlanetBuilder.ToSim(p)) };
        AddChild(_van);
        _van.GlobalTransform = _town.VanSpawn;
        _cargo = new Cargo(_van, _player, this, () => Sim.State.Modems - _installs.Values.Count(j => j.IsDone(InstallStep.Modem)), () => Sim.State.LineCards,
            () => Telo.Sim.Build.YardRules.OnVan(Sim.State), () => Sim.State.Switch.ModuleBoxes);
        _cargo.MakeRoom = () => { if (Reading is { } page) PutDownPaper(page); _switch.EmptyHand(); _verbHand.LetGo(); };   // one thing in your hands: kit puts the rest down
        _van.Door.Prompt = () => _cargo.Held is { } h ? $"Put the {h.Label} back on the van" : "Drive the van";
        _van.Door.OnUse = () => { if (_cargo.Held is not null) _cargo.StowHeld(sound: true); else EnterVan(); };
        BuildGearWorld(_town.Hq);   // GEAR1: personal gear, BMX bike, van upgrades, petrol pump & room HQ (GearView.cs)
        BuildWorldPack(_town.Hq);   // WORLD-PACK1: Ironworks Gym, Street Life, World Landmarks & Town Investments (WorldPackView.cs)
        BuildWorldPack2();          // WORLD-PACK2: Alf's Garage, Specialist Fleet, Cinema, Chippy, Library, Wonders & Wildlife
        BuildWorldProps();          // WP1: plain scenery from content/world_props.json (WorldScenery.cs)
        BuildLivingWorld();         // LIVE1: moving road traffic, Route 42 bus stops, daily errands, Saturday market & Walkman tapes
        BuildStoryPass(_town.Hq);   // PROG1: readable Story & Instruction Board, Field Manual, plaques & progressive room/world lifecycle
        BuildEventDelivery(_town.Hq); // IW4: physical story event deliverers (Mail Tray, 1985 Thermal Fax, Transistor Desk Radio)
        BuildContracts(_town.Hq);     // CONTRACTS: Commercial Tenders Brass Clipboard & world Leased-Line NTU cabinets

        // people who walk (EA2c): out to Sol's or round to a neighbour, as their routine in the sim says
        _walkers = new Walkers(Sim, _content, _planet, _town)
        {
            Minute = () => Sim.State.Minute + _minuteFrac,
            RealSecondsPerMinute = () => DayLengthSeconds / SleepRules.Bedtime,
            WorkUnderWay = WorkUnderWay,
        };
        AddChild(_walkers);
        BuildFounderDesk(_town.Hq);   // RICH1: Bank Ledger, Halden Chronicle, Road Atlas, neighbours, storm branches & live window
        BuildMobileNetwork();         // RICH3: Act 6 live hilltop mobile masts & Main Street Phone Shop
        BuildOrbitComplex();          // RICH4: Act 7 Halden Flats orbital launch pad, tracking dish & satellites
        BuildPlatformWorld(_town.Hq); // FULL3: Act 7 Data Privacy folder, NezTel merger fax, Regulator, Solar DC & Edge CDN
        BuildFinaleWorld(_town.Hq);   // FULL4: Act 8 5G masts, 2034 Blackout manual craft spots, Exchange 0 & Epilogue dossier
        BuildFestivals();             // RICH5: seasonal Main St garlands & Town Square festival post
        BuildGuildBoard(_town.Hq);    // RICH6: HQ South Wall Trade Guild Certificates Board
        _switch.OnCallerThrough = line => _pip.Say(line);   // RICH3: "Number Please" evening board caller gossip

        // what the ear is in: footsteps and the background read it (Audio/)
        Telo.Game.Audio.Sfx.Indoors = () => PlayerIndoors(_van.Driven ? _van.GlobalPosition : _player.GlobalPosition);
        Telo.Game.Audio.Sfx.Hour = () => Hour;
        Telo.Game.Audio.Sfx.Ear = () => GetViewport().GetCamera3D()?.GlobalPosition ?? _player.GlobalPosition;
        AddChild(NewAmbience());   // wind, birds, crickets, the sea, room tone, the hall (AudioHooks.cs)

        // The only overlay left: the crosshair dot and its hold ring (IW1). Everything else is on things or on PIP's phone.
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
        _pip = new PipTips(_phoneView);
        _lastStep = Onboarding.Current(Sim.State, _content);
        if (_lastStep == OnboardingStep.Enquiry && !_frontDoor) _pip.Once("hello");   // after the title, PIP says it once you start
        if (_lastStep == OnboardingStep.Free) _pip.Skip("customer", "van", "carry", "install", "step", "modem", "dial", "signed", "switch", "oddjob", "knock", "free", "w.leadin", "w.socket", "w.jumper");
        _player.Did = said => { _pip.Spot(said); _hasGuidanceCache = false; };   // the trade's words: explained the first time you do something named with one (WD1)
        if (Sim.State.Staff > 0) _pip.Skip("canhire", "hired");
        _cargo.PickedUp += _ => _pip.Once("carry");
        // a save made in the middle of a house install comes back with the door open and the job where it was
        foreach (var id in Sim.State.Installs.Keys.ToList())
            if (Sim.State.Customers.FirstOrDefault(c => c.Id == id) is { LotId: not null } mid && _town.Lots.FirstOrDefault(l => l.Lot.Id == mid.LotId) is { Install: not null } midView)
                StartInstall(midView, mid);

        RefreshIdleScreens();
        ApplyDifficultyFlags();
        if (!_devRun) SaveSlots.MigrateOldSave();
        if (_frontDoor) EnterFrontDoor();
        if (_afterLoad is { } check) { _afterLoad = null; check(this); }   // --shots=title loads a slot and checks it here
        // developer skip-ahead (DevStart.cs): --from=free|hire|poles|act1..act8, for playtesting without the opening
        if (args.FirstOrDefault(a => a.StartsWith("--from=") || a.StartsWith("--autoplay-from=")) is { } from) StartFrom(from.Split('=')[1]);
        if (args.Contains("--smoke")) _ = RunSmoke();
        if (args.FirstOrDefault(a => a == "--autoplay" || a.StartsWith("--autoplay=")) is { } auto)
            _ = RunAutoplay(auto.Contains('=') ? auto[(auto.IndexOf('=') + 1)..] : null, args);
        if (args.Contains("--film")) StartFilm();   // Dev/Film.cs (MK2): a steady camera on the bot, for the long video
        else if (args.Contains("--watch")) StartWatch(args);   // Dev/Watch.cs (WATCH1): the bot to watch, with words and a speed control
        if (args.FirstOrDefault(a => a.StartsWith("--shot="))is { } shot) _ = TakeScreenshot(shot["--shot=".Length..]);
        if (args.FirstOrDefault(a => a.StartsWith("--shot-projects=")) is { } ps) _ = TakeProjectShots(ps["--shot-projects=".Length..]);   // ProjectShots.cs
        if (args.Contains("--measure-travel")) _ = MeasureTravel();   // Dev/MeasureTravel.cs (AP1)
        if (args.FirstOrDefault(a => a.StartsWith("--clip=")) is { } clip) _ = PlayClip(clip["--clip=".Length..]);   // Dev/Clips.cs (MK2)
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
        for (int i = 0; i < 3; i++)
        {
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        TownBuilder.BuildRoads(_town.Root, _planet, GetWorld3D().DirectSpaceState);
        Fingerposts.Build(_town.Root, _planet, GetWorld3D().DirectSpaceState);   // the way to each place, on a post by the road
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
            Worked(LineRules.PlantMinutes);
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
            Worked(LineRules.StringMinutes);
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
        // worked standing at it under the crosshair (IW2, Hands.cs): the phone says what the spot under it is and what E does
        _switch.Use.Prompt = () => _switch.HoverText.Length > 0 ? _switch.HoverText : SwitchPrompt();
        _switch.MakeRoom = () => { if (Reading is { } page) PutDownPaper(page); if (_cargo.Held is not null) _cargo.Drop(); _verbHand.LetGo(); };
        _switch.HoldFor = m => Hold(m);   // mending a dead number is a held job (HO1)
        _switch.Worked = Worked;
        _switch.KitHere = KitOnSite;   // a module box carried in from the van (SB2)
        _switch.UsedModuleBox = () =>
        {
            if (_cargo.Items.FirstOrDefault(i => i.Tool == Tools.ModuleBox && i.Where != Carryable.Place.Van) is { } used) _cargo.Stow(used);
            _cargo.Refresh();
        };

        // The Board's lines in: lamps, empty sockets for cards not yet bought, and the tally of engaged tones.
        _rack = new LineRack { Position = new Vector3(-0.22f, 1.4f, back + 0.04f) };
        room.AddChild(_rack);
        _switch.RackAt = _rack.Position - _switch.Position;   // the cords' shelf hangs under the rack (EV1)
        _rack.Slot.Prompt = () =>
        {
            var s = Sim.State; var ex = BoardRules.Home(s);
            if (s.LineCards > 0)
                return (BoardRules.FitNeeds & ~KitOnSite()) != Tools.None ? "A line card is waiting on the van: carry it in here" : "Slot in the line card";
            if (CapacityRules.StockedPortCard(s) is { } portKind)
                return $"Slot in the {CapacityRules.Specs[portKind].CardName}";
            return s.LastEvening is { } eve
                ? $"The Board: {ex.LinesIn} line(s) in. Last night {eve.Attempts} calls, {eve.Engaged} engaged tones{(eve.Missed.Count > 0 ? $", {eve.Missed.Count} rang off unanswered" : "")}, busiest at {BoardRules.Clock(eve.BusiestSlot)}"
                : $"The Board: {ex.LinesIn} line(s) in";
        };
        _rack.Slot.CanUse = () => (Sim.State.LineCards > 0 && (BoardRules.FitNeeds & ~KitOnSite()) == Tools.None) || CapacityRules.StockedPortCard(Sim.State) is not null;
        _rack.Slot.HoldSeconds = () => Sim.State.LineCards > 0 ? Hold(BoardRules.FitMinutes) : CapacityRules.StockedPortCard(Sim.State) is not null ? Hold(CapacityRules.PortFitMinutes) : 0f;   // otherwise it's only the rack to read
        // no bar (HO1): the card is set in the next empty slot, plugged home and screwed in, at the model's points there
        WorkPoints.Attach(_rack.Slot, w => w.FromModel(_rack.Model) is { Count: > 0 } at ? at : new WorkPlace[]
        {
            new(_rack.NextSlotAt + new Vector3(0, 0.04f, 0.03f), "place"), new(_rack.NextSlotAt + new Vector3(0, 0, 0.03f), "plug"),
            new(_rack.NextSlotAt + new Vector3(0, -0.04f, 0.03f), "screw"),
        });
        _rack.Slot.DoneSound = () => "sw.card";
        _rack.Slot.OnUse = () =>
        {
            if (Sim.State.LineCards > 0)
            {
                if (!BoardRules.FitCard(Sim.State, KitOnSite())) return;
                Worked(BoardRules.FitMinutes);
                if (_cargo.Items.FirstOrDefault(i => i.Tool == Tools.LineCard && i.Where != Carryable.Place.Van) is { } used) _cargo.Stow(used);
                _cargo.Refresh();
                _pip.Once("cardfit");
                return;
            }
            if (CapacityRules.StockedPortCard(Sim.State) is { } kind && CapacityRules.FitPortCard(Sim.State, _content, kind))
            {
                Worked(CapacityRules.PortFitMinutes);
                WatchPillars();
                _pip.Once("ports");
            }
        };
        BuildPortTray(room, back);   // NET1: exchange port cards beside the rack (CapacityView.cs)

        // Desk with answering machine, PIP's handset on a stand, and the notebook lying open.
        Dress(RoomBuilder.Box(room, new Vector3(1.3f, 0.37f, back + 0.45f), new Vector3(1.7f, 0.74f, 0.8f), RoomBuilder.Wood, solid: true), "room.desk");
        var answering = RoomBuilder.Prop(room, "AnsweringMachine", new Vector3(0.72f, 0.8f, back + 0.4f), new Vector3(0.26f, 0.1f, 0.2f), new Color(0.08f, 0.08f, 0.08f),
            () => MessagesOnMachine > 0 ? $"Play messages ({MessagesOnMachine} waiting)" : "No new messages", PlayMessages);
        Dress(answering, "room.answering-machine");
        _answering = answering;

        // PIP's handset and the notebook are picked up and read in your hands (IW1, Hands.cs): E lifts them, G puts them back
        var handset = RoomBuilder.Prop(room, "Handset", new Vector3(1.3f, 0.86f, back + 0.36f), new Vector3(0.38f, 0.26f, 0.03f), new Color(0.1f, 0.11f, 0.14f),
            () => Onboarding.DeskOpen(Sim.State, _content) ? "Pick up PIP's Almanac" : "PIP's handset. It has more to show you once you know the round",
            () => { if (Onboarding.DeskOpen(Sim.State, _content)) Lift(_almanacPaper); });
        handset.RotationDegrees = new Vector3(-18, 0, 0);
        Dress(handset, "room.pip-handset");
        _pipScreen = Screen(room, _almanac, 0.34f, new Vector3(1.3f, 0.865f, back + 0.385f), new Vector3(-18, 0, 0), glows: true);
        _almanacPaper = Paper(handset, _pipScreen, "PIP's Almanac", () => InterfaceTier.Terminal, new Color(0.09f, 0.1f, 0.12f), 0.018f);

        var notebook = RoomBuilder.Prop(room, "Notebook", new Vector3(1.85f, 0.745f, back + 0.5f), new Vector3(0.52f, 0.02f, 0.34f), new Color(0.5f, 0.12f, 0.1f),
            () => !Onboarding.DeskOpen(Sim.State, _content) ? "The company notebook. Nothing in it yet: there is no company"
                : QuestRules.ToWriteUp(Sim.State, _content) is { } writeUp ? $"Write up {writeUp.Name} in the company notebook" : "Pick up the company notebook",
            () => { if (Onboarding.DeskOpen(Sim.State, _content)) UseNotebook(); });   // a strange job is written up first (Quests.cs)
        Dress(notebook, "room.notebook");
        _notebookScreen = Screen(room, _notebook, 0.48f, new Vector3(1.85f, 0.758f, back + 0.5f), new Vector3(-90, 0, 0), glows: false);
        _notebookPaper = Paper(notebook, _notebookScreen, "the company notebook", () => WorkRules.InterfaceFor(Sim.State, Sim.Content, "billing"), new Color(0.42f, 0.1f, 0.08f), 0.02f);
        BuildSpike(room, back);   // the job spike (IN3, JobSheetsView.cs)
        BuildDemoCard(room, back);   // the demo's card, propped on the answering machine (DEMO1, DemoView.cs)
        BuildPits();                 // the loaded cables' coil pits (Fit.cs, FIT1)
        BuildJoints();               // a joint pit at every terminal, for street faults (StreetFaultsView.cs, FX1)
        BuildPillars();              // pillar pair gain and cut-over points (CapacityView.cs, NET1)
        BuildPost(room, back);       // the trade catalogue on the desk, the magazine on the mat, the parcel on the step (CAL1, Shops.cs)

        // The Board's terminal, on a side table stood on two tea chests so its screen is read from standing (IW1). It turns up
        // with your first hire. Worked where it stands: look at a line and click, or type its number (Hands.cs).
        _terminal = new Node3D { Position = new Vector3(2.62f, TerminalRaise, back + 0.42f), Visible = false };
        room.AddChild(_terminal);
        if (Props.HasModel("room.tea-chest"))
        {
            foreach (float x in new[] { -0.19f, 0.19f })
            {
                var tc = Props.Make("room.tea-chest");
                tc.Position = new Vector3(x, -TerminalRaise / 2, 0);
                _terminal.AddChild(tc);
            }
        }
        else
        {
            var chests = new LowPoly();
            foreach (float x in new[] { -0.19f, 0.19f })
                chests.Box(new Vector3(x, -TerminalRaise / 2, 0), new Vector3(0.36f, TerminalRaise, 0.66f), new Color(0.6f, 0.48f, 0.32f))
                      .Box(new Vector3(x, -0.06f, 0.332f), new Vector3(0.37f, 0.04f, 0.01f), new Color(0.35f, 0.26f, 0.16f))   // the tin edging
                      .Box(new Vector3(x, -TerminalRaise + 0.06f, 0.332f), new Vector3(0.37f, 0.04f, 0.01f), new Color(0.35f, 0.26f, 0.16f));
            _terminal.AddChild(chests.Instance("TeaChests"));
        }
        _terminalChests = new StaticBody3D { CollisionLayer = 0, CollisionMask = 0, Position = new Vector3(0, -TerminalRaise / 2, 0) };
        _terminalChests.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.74f, TerminalRaise, 0.66f) } });
        _terminal.AddChild(_terminalChests);
        if (Props.HasModel("room.terminal")) _terminal.AddChild(Props.Make("room.terminal"));
        else _terminal.AddChild(new LowPoly().Box(new Vector3(0, 0.34f, 0), new Vector3(0.7f, 0.68f, 0.62f), RoomBuilder.Wood * 0.9f)
            .Box(new Vector3(0, 0.9f, -0.08f), new Vector3(0.52f, 0.44f, 0.42f), new Color(0.72f, 0.7f, 0.62f))          // the tube
            .Box(new Vector3(0, 0.7f, 0.2f), new Vector3(0.46f, 0.04f, 0.17f), new Color(0.66f, 0.64f, 0.57f))           // keyboard
            .Box(new Vector3(0, 0.725f, 0.2f), new Vector3(0.4f, 0.012f, 0.12f), new Color(0.2f, 0.2f, 0.2f)).Instance());
        _boardScreen = Screen(_terminal, _board, 0.42f, new Vector3(0, 0.9f, 0.135f), Vector3.Zero, glows: true);
        _boardScreen.PointerScale = 2.4f;   // the blinking block is one of its big character cells
        _terminalUse = new Interactable { Position = new Vector3(0, 0.85f, 0.1f), CollisionLayer = 0, CollisionMask = 0 };
        _terminalUse.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.6f, 0.6f, 0.7f) } });
        // worked where it stands (IW1, Hands.cs): look at a line and click, or type its number
        _terminalUse.Prompt = () => "The Board's terminal: look at a line and click it, or type its number";
        _terminalUse.CanUse = () => false;
        _board.SpendMinutes = m => Worked((int)Mathf.Round(m));   // work at the terminal takes its time (TIME2)
        _terminal.AddChild(_terminalUse);

        // The left wall: today's job tickets on a rail, and the calendar with pay day on it.
        _rail = new TicketRail { Position = new Vector3(-RoomBuilder.W / 2 + 0.08f, 1.45f, -0.95f), RotationDegrees = new Vector3(0, 90, 0) };
        room.AddChild(_rail);
        _rail.Prompt = TicketPrompt;
        _rail.CanUse = t => t.AssignedTo is null && Sim.State.StaffMembers.Any(m => m.Does.Contains(t.Kind));
        _rail.Use = t => { Sfx.Play("paper.slip", _rail.GlobalPosition); if (!_clipboard.Remove(t.Key)) { _clipboard.Add(t.Key); _pip.Once("ticket"); } SyncPaper(); };
        _calendar = new WallCalendar { Position = new Vector3(-RoomBuilder.W / 2 + 0.07f, 1.5f, 0.2f), RotationDegrees = new Vector3(0, 90, 0) };
        room.AddChild(_calendar);
        _wallClock = new WallClock { Position = new Vector3(-RoomBuilder.W / 2 + 0.05f, 2.25f, 0.2f), RotationDegrees = new Vector3(0, 90, 0) };
        room.AddChild(_wallClock);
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
        _sheet.Hot.AltPrompt = () => Sim.State.StaffMembers.Count > 0 && !Telo.Sim.Work.CrewMoraleRules.HasTreatThisWeek(Sim.State)
            ? $"Buy Friday crew doughnuts (${Telo.Sim.Work.CrewMoraleRules.TreatCost})"
            : "Clear the sheet";
        _sheet.Hot.OnAlt = () =>
        {
            if (Sim.State.StaffMembers.Count > 0 && !Telo.Sim.Work.CrewMoraleRules.HasTreatThisWeek(Sim.State))
            {
                var res = Telo.Sim.Work.CrewMoraleRules.BuyCrewTreat(Sim.State);
                Sfx.Play(res.Ok ? "coin.chime" : "ui.no", _sheet.Hot.GlobalPosition);
                if (res.Ok) Juice.ConfettiBurst(_sheet.Hot.GlobalPosition, 16);
                _pip.Say(res.Message);
                return;
            }
            Sfx.Play("paper.page", _sheet.Hot.GlobalPosition);
            Telo.Sim.Plan.PlanRules.PlanFor(Sim.State, PlanDay()).Slots.Clear();
            SyncPaper();
        };

        // Camp bed. Sleeping is how days pass quickly.
        var bed = RoomBuilder.Prop(room, "Bed", new Vector3(-2.2f, 0.22f, 1.4f), new Vector3(0.9f, 0.44f, 1.9f), RoomBuilder.Fabric,
            BedPrompt,   // till morning and the next thing on the timesheet, or through the quiet (TheDay.cs)
            () =>
            {
                if (_night) return;
                int days = 1;
                float fell = Hour;
                var dream = TonightsDream();   // the first sleep of an act dreams it (DR1, TheNight.cs)
                // the night text to PIP ends the day and saves (D34, N4); a quiet spell sleeps until something needs you
                if (Guidance.IsQuiet(Sim.State, _content)) days = Sim.RestUntilNeeded(); else Telo.Sim.Phone.PhoneRules.SendNight(Sim);
                _minuteFrac = 0;   // waking up writes the autosave (FrontDoor.cs)
                if (days > 1) _pip.Say($"{days} days went by. {Sim.State.Date}. Something needs you.");
                RefreshIdleScreens();
                ShowTheNight(fell, days, dream);   // the night goes by in the window, and the dream if there is one
            });
        Dress(bed, "room.camp-bed");
        BuildShelf(room);   // the keepsake shelf under the window (QU1, Quests.cs)
        BuildWall(room);    // the memory wall opposite the desk: the tech tree as cards and string (TREE1, Wall.cs)
        BuildLinePlan(room);   // the line plan above the desk: your network as built (MAP1, Plan.cs)
    }

    private static WorldScreen Screen(Node3D room, ModalView view, float widthM, Vector3 pos, Vector3 rotDeg, bool glows)
    {
        var s = WorldScreen.Create(view, widthM, glows);
        s.Position = pos; s.RotationDegrees = rotDeg;
        room.AddChild(s);
        return s;
    }

    private static readonly HashSet<string> EmptySet = new();
    private (int Day, int LinesIn, int Subs) _boardCacheKey = (-1, -1, -1);
    private HashSet<string>[]? _boardSlots;
    private (string Text, string? TargetLot) _guidanceCache = ("", null);
    private Telo.Sim.Planet.Biome _cachedBiome;
    private bool _hasGuidanceCache;

    /// <summary>Screens show live information even when nobody is using them.</summary>
    private void RefreshIdleScreens()
    {
        _switch.Sync();
        bool nearHq = (_player.GlobalPosition - _town.Hq.GlobalPosition).LengthSquared() < 25f * 25f;
        if (!nearHq && Reading is null) return;
        _almanac.Show(InterfaceTier.Terminal);
        _notebook.Show(WorkRules.InterfaceFor(Sim.State, Sim.Content, "billing"));
        _board.Show(InterfaceTier.Terminal);
    }

    // ---- interactions ------------------------------------------------------------------------
    private string SwitchPrompt()
    {
        var s = Sim.State;
        int waiting = SwitchRules.Pending(s).Count;
        if (SwitchRules.Unseated(s).Count > 0 && SwitchRules.Full(s)) return "Work at the switchboard: it is full. It needs another module of numbers";
        if (waiting > 0) return $"Work at the switchboard ({waiting} new line{(waiting == 1 ? "" : "s")} to jumper)";
        return s.Switch.Positions.Any(p => p.Loose) ? "Work at the switchboard (one of those jumpers looks loose)" : "Work at the switchboard";
    }

    /// <summary>Who is on a call to the Board at this moment of the evening (their port lamps burn bright).</summary>
    private HashSet<string> WhoIsOnTheBoard()
    {
        int slot = Mathf.FloorToInt((Hour - BoardRules.FirstHour) * 2);
        if (slot < 0 || slot >= BoardRules.Slots) return EmptySet;
        var home = BoardRules.Home(Sim.State);
        var key = (Sim.State.Day, home.LinesIn, Sim.State.LiveSubscribers);
        if (_boardSlots is null || _boardCacheKey != key)
        {
            var onLine = new List<string>[BoardRules.Slots];
            BoardRules.Evening(Sim.State, Sim.State.Day, home, _content, onLine);
            _boardSlots = new HashSet<string>[BoardRules.Slots];
            for (int i = 0; i < BoardRules.Slots; i++)
                _boardSlots[i] = onLine[i] is { Count: > 0 } list ? list.ToHashSet() : EmptySet;
            _boardCacheKey = key;
        }
        return _boardSlots[slot];
    }

    private void PlayMessages()
    {
        if (PlayQuestMessage()) return;   // a strange job's message plays before any enquiry (QU1, Quests.cs)
        if (Sim.State.MessagesWaiting == 0) return;
        Sfx.Play("am.beep", _answering?.GlobalPosition);
        if (Sim.TakeEnquiry() is not { } cust) return;
        _pip.Once("customer");
        if (cust.LotId is { } lot && Ties.HeardFrom(Sim.State, _content, lot) is not null) _pip.Once("ties");   // DP1: they heard from someone of yours
    }

    /// <summary>What can be done at this building right now? Decided from sim state every time it is asked.</summary>
    private (string Prompt, Action? Use) LotAction(LotDef lot)
    {
        var s = Sim.State;
        if (lot.Kind == LotKind.Depot)
            return s.HasDepot ? ("1 Main Street: your depot. Staff collect their tickets here each morning and are paid by the week", null)
                : StaffRules.CanLeaseDepot(s) ? ($"Sign the lease on 1 Main Street: ${StaffRules.DepotDeposit} down, ${StaffRules.DepotRentPerMonth} a month. Your staff will work from here", () => { if (StaffRules.LeaseDepot(s)) { Sfx.Play("paper.page", DoorAt(lot)); _pip.Once("depot"); } })
                : !s.StaffMembers.Any(m => m.Does.Count > 0) ? ("TO LET: 1 Main Street. A yard and a workshop. (For when you have someone to put in it.)", null)
                : ($"TO LET: 1 Main Street. ${StaffRules.DepotDeposit} down; you have ${s.Cash}", null);
        // people keep hours: nobody comes to the door when nobody is in (a job already under way carries on)
        if (!_ignoreHours && !WorkUnderWay(lot.Id) && HomeRules.WhyNot(s, _content, lot) is { } away)
        {
            _pip.Once("hours");
            return ($"{lot.Resident}: {away}", null);
        }
        if (lot.Kind == LotKind.Yard) return YardAction(lot);
        // a day holds three jobs (D37): starting a fourth waits till tomorrow; work already under way carries on
        bool capped = !BookingRules.CanStartJob(s, _content) && !WorkUnderWay(lot.Id);
        Action Job(Action start) => () => { start(); BookingRules.CountJob(s); };
        // a broken line comes before anything else at this door
        if (TownRules.FaultAt(s, lot.Id) is { } fault && TownRules.CustomerAt(s, lot.Id) is { } broken)
        {
            var missing = TownRules.RepairNeeds & ~KitOnSite();
            if (capped) return ($"{Telo.Sim.Town.PeopleRules.Cap(Telo.Sim.Town.PeopleRules.Whose(_content, broken))} line: {fault.Text}. {BookingRules.CapReason}", null);
            // HO4: at a house you go in and follow the line; a business's counter is still a hold at the door
            if (_town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: not null } broke)
                return Sim.Repairs.TryGetValue(lot.Id, out var under) && under.FaultId == fault.Id
                    ? ($"{Telo.Sim.Town.PeopleRules.Cap(Telo.Sim.Town.PeopleRules.Whose(_content, broken))} line: {fault.Text}. You're mending it: their handset, then the line", null)
                    : ($"{Telo.Sim.Town.PeopleRules.Cap(Telo.Sim.Town.PeopleRules.Whose(_content, broken))} line: {fault.Text}. Go in and find it", Job(() => StartRepairAt(broke, fault, broken)));
            var at = Telo.Sim.Minigames.Install.RepairJob.StageOf(fault);
            return missing == Tools.None
                ? ($"Fix {Telo.Sim.Town.PeopleRules.Whose(_content, broken)} line: {fault.Text}", Job(() => { if (Sim.RepairByTheBook(lot.Id, fault.Id, KitOnSite())) Worked(Telo.Sim.Minigames.Install.RepairJob.PlannedMinutes(at)); }))
                : ($"{broken.Name} has a fault: {fault.Text}. You need {Cargo.Names(missing)} from the van", null);
        }
        // a job sheet's complaint (IN3): back to put it right before it breaks
        if (JobSheets.CallbackAt(s, lot.Id) is { } sheet && TownRules.CustomerAt(s, lot.Id) is { } moaned)
        {
            var missing = JobSheets.Needs & ~KitOnSite();
            string what = JobSheets.SpotOf(sheet.Callback!);
            if (capped) return ($"{moaned.Name} wrote \"{sheet.Line}\" on the job sheet. {BookingRules.CapReason}", null);
            if (_town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: not null } home)   // HO4: at the spot
                return _callingBack.Contains(lot.Id) ? ($"Callback at {Telo.Sim.Town.PeopleRules.WhereAt(_content, moaned)}: {what}, the pale mark", null)
                    : ($"Callback: {moaned.Name} wrote \"{sheet.Line}\". Go in and put right {what}", Job(() => StartCallbackAt(home, sheet, moaned)));
            if (missing == Tools.None)
                return ($"Callback: put right {what} at {Telo.Sim.Town.PeopleRules.WhereAt(_content, moaned)}", Job(() => { if (Sim.CallBack(sheet.Id, KitOnSite())) Worked(sheet.CallbackMinutes); }));
            return ($"{moaned.Name} wrote \"{sheet.Line}\" on the job sheet. You need {Cargo.Names(missing)} from the van", null);
        }
        if (QuestAtDoor(lot) is { } quest) return quest;   // a strange job: the giver waiting to tell you, or a part on their rug (QU1)
        if (OrderRules.OrderAt(s, lot.Id) is { } order && _content.Products.TryGetValue(order.ProductId, out var product)
            && _town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: not null } orderHome)
        {
            if (_oddJobs.TryGetValue(lot.Id, out var fitting))
                return ($"{fitting.Task.Title}: {(fitting.Task.Next is { } n ? Telo.Sim.Core.Words.Mid(n.Verb) : "show them how it works")} (indoors, on the rug)", null);
            if (capped) return ($"{Telo.Sim.Town.PeopleRules.NameOf(lot)} ordered: {Telo.Sim.Core.Words.Mid(product.Name)}. {BookingRules.CapReason}", null);
            if (Telo.Sim.Act.Actions.NoBox(s, _content, product) is { } nobox)   // CAL1: fitted from its box
                return ($"{Telo.Sim.Town.PeopleRules.NameOf(lot)} ordered: {Telo.Sim.Core.Words.Mid(product.Name)}. There's {nobox}", null);
            return ($"{Telo.Sim.Town.PeopleRules.NameOf(lot)} ordered: {Telo.Sim.Core.Words.Mid(product.Name)} (+${product.Price}). They let you in", Job(() => StartOrder(orderHome, order, product)));
        }
        if (TownRules.JobAt(s, lot.Id) is { } job && _town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: not null } jobHome)
        {
            // houses: the job is done by hand indoors
            if (_oddJobs.TryGetValue(lot.Id, out var doing))
                return ($"{doing.Task.Title}: {(doing.Task.Next is { } nx ? Telo.Sim.Core.Words.Mid(nx.Verb) : "hand it back")} (indoors, on the rug)", null);
            if (capped) return ($"{job.Title} for {Telo.Sim.Town.PeopleRules.NameOf(lot)}. {BookingRules.CapReason}", null);
            return ($"{job.Title} for {Telo.Sim.Town.PeopleRules.NameOf(lot)} (+${job.Pay}): they let you in. Bring the toolbox", Job(() => StartOddJob(jobHome, job)));
        }
        if (TownRules.JobAt(s, lot.Id) is { } quick)
        {
            if (capped) return ($"{quick.Title} for {Telo.Sim.Town.PeopleRules.NameOf(lot)}. {BookingRules.CapReason}", null);
            // HO4: on Sol's counter or in the farmyard, worked like a job on a house's rug
            if (_town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { } there && BenchAt(there) is not null)
                return _oddJobs.ContainsKey(lot.Id) ? ($"{quick.Title}: it's out {(lot.Kind == LotKind.Shop ? "on the counter" : "in the yard")}", null)
                    : ($"{quick.Title} for {Telo.Sim.Town.PeopleRules.NameOf(lot)} (+${quick.Pay}): {(lot.Kind == LotKind.Shop ? "they set it on the counter" : "it's out in the yard")}. Bring the toolbox", Job(() => StartOddJob(there, quick)));
            return ($"{quick.Title} for {Telo.Sim.Town.PeopleRules.NameOf(lot)} (+${quick.Pay})", Job(() => { if (Sim.CompleteJob(quick.Id) is not null) Worked(quick.Hours * 60); SoundCue.Coins(DoorAt(lot)); }));
        }
        var cust = TownRules.CustomerAt(s, lot.Id);
        if (cust is { SocketFitted: false } && CapacityRules.PillarBlocked(s, _content, cust) is { } pillarFull)
            return ($"{cust.Name} is waiting: {pillarFull}", null);
        if (cust is { SocketFitted: false } && _town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: not null } view)
        {
            if (_installs.TryGetValue(lot.Id, out var running))
                return ($"{Telo.Sim.Town.PeopleRules.Cap(Telo.Sim.Town.PeopleRules.Whose(_content, cust))} install: {(running.NextStep is { } n ? Telo.Sim.Core.Words.Mid(running.VerbFor(n)) +(InstallJob.Def(n).Outside ? " (outside wall, left of the window)" : " (indoors)") : "test the line, then sign the job sheet indoors")}", null);
            return s.Modems > 0
                ? (WorkRules.Current(s, _content, "install").Mode != WorkMode.Manual
                    ? $"{cust.Name} is booked in with your technician. Or do the install yourself now"
                    : $"Start {Telo.Sim.Town.PeopleRules.Whose(_content, cust)} install: they let you in (about an hour; bring the kit from the van)", capped ? null : Job(() => StartInstall(view, cust)))
                : ($"{cust.Name} is waiting for their line. You have no modems (Sol's Electronics sells them)", null);
        }
        if (cust is { SocketFitted: false })
            return s.Modems > 0
                ? ($"Fit the main socket for {cust.Name} (uses a modem)", capped ? null : Job(() => { Sfx.Play("tool.screw", DoorAt(lot)); if (TownRules.FitSocket(s, cust.Id, _content)) Worked(TownRules.SocketMinutes); }))
                : ($"{cust.Name} is waiting for a socket. You have no modems (Sol's Electronics sells them)", null);
        if (cust is not null)
            return (cust.Installed ? $"{lot.Resident}: subscriber, satisfaction {cust.Satisfaction}%" : $"{lot.Resident}: socket fitted. Jumper their line at the switchboard", null);

        if (lot.Premise is not null)
            return ($"{lot.Resident}: \"A line out here? I've asked twice.\" (Promise Ledger, in your notebook)", null);

        // a new player isn't asked to sell door to door until they have seen one customer through
        if (!Onboarding.CanKnock(s, _content)) return (lot.Kind == LotKind.House ? $"{Telo.Sim.Town.PeopleRules.Cap(Telo.Sim.Town.PeopleRules.Possessive(lot))} house" : lot.Resident, null);
        var h = TownRules.HouseholdOf(s, lot.Id);
        if (s.Day < h.RetryDay)
            return (h.Status == HouseholdStatus.Declined ? $"{lot.Resident} said no. Try again in {h.RetryDay - s.Day} days" : $"Nobody home at {lot.Resident}'s. Try tomorrow", null);
        if (s.NezLots.Contains(lot.Id)) return ($"{lot.Resident} signed with the national phone monopoly. There's a plaque by the door", null);
        return ($"Knock on {Telo.Sim.Town.PeopleRules.Possessive(lot)} door", () => { Sfx.Play("door.knock", DoorAt(lot)); Sim.Knock(lot.Id); });
    }

    // ---- the install at a customer's house: the sim owns the job, the house shows it -------------
    private void StartInstall(LotView view, Customer cust)
    {
        if (Sim.NewInstallJob(cust.Id) is not { } job) return;
        Sim.StartJob(view.Lot.Id, job);   // _installs is Sim.Installs: the clock follows the job from now (D63)
        OpenDoor(view, true);
        _pip.Once("install");
        if (Onboarding.Reached(Sim.State, _content, OnboardingStep.Free)) _pip.Once("standard");   // the first install past the first hour
        _pip.Once("termination");
        void Done()
        {
            Sim.RecordInstall(job);
            // the modem is out of its box and on their table: the empty box goes back on the van
            if (job.IsDone(InstallStep.Modem) && _cargo.Items.FirstOrDefault(i => i.Tool == Tools.ModemBox && i.Where != Carryable.Place.Van) is { } boxed) _cargo.Stow(boxed);
            _cargo.Refresh();
            view.Install!.Sync();
        }
        view.Install!.Begin(job,
            step =>
            {
                if (step == InstallStep.Test) { var r = job.Test(); view.Install.NoteTest(r); _pip.Once(r.DialTone ? "dial" : "nodial"); }
                else if (job.Do(step, KitOnSite())) _pip.Once(step == InstallStep.Modem ? "modem" : "step");
                Done();
            },
            (step, release, fast) =>
            {
                // a termination (IN2): the sim judges where E was let go; nobody says how it went (the test, or the weather, will)
                var tired = SleepRules.Level(Sim.State);
                if (job.Terminate(step, release, tired, fast, GameSettings.SteadyGenerous, KitOnSite(), Telo.Sim.Town.CertificationRules.SteadyWindowMultiplier(Sim.State)))
                {
                    _pip.Once("termination-done");
                    if (tired >= Tiredness.Tired) _pip.Once("shaky");
                }
                Done();
            },
            std =>
            {
                // the standard (IN1): a point this house needs, or one done anyway (the spare pair, a careful habit)
                if (job.DoStandard(std, KitOnSite())) { Sim.RecordInstall(job); _pip.Once("standard-done"); }
                view.Install.Sync();
            },
            () =>
            {
                if (!Sim.ApplyInstallOutcome(job.Evaluate())) return;
                _installs.Remove(view.Lot.Id);
                view.Install.ShowFitted();
                if (Sim.LastSheet is { } sheet) { view.Install.ShowSigned(sheet, cust.Name); _pip.Once("jobsheet"); }   // IN3: they look it over and sign
                _cargo.Refresh();
                _pip.Once("signed");
            },
            KitOnSite, Cargo.Names);
    }

    /// <summary>A job under way at this house: an install, or an odd job or order on their rug. They stay in for it.</summary>
    private bool WorkUnderWay(string lotId) => _installs.ContainsKey(lotId) || _oddJobs.ContainsKey(lotId) || Sim.Repairs.ContainsKey(lotId) || _callingBack.Contains(lotId);

    /// <summary>Kit in the player's hands or put down within a few metres of them.</summary>
    private Tools KitOnSite() => _kitEverywhere ? Tools.All : _cargo.OnSite(_player.GlobalPosition);

    private static void OpenDoor(LotView view, bool open, bool quiet = false)
    {
        if (view.DoorOpen == open) return;
        view.DoorOpen = open;
        view.SetDoor?.Invoke(open);
        if (!quiet && view.Door.IsInsideTree()) Sfx.Play(open ? "door.open" : "door.close", view.Door.GlobalPosition);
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
            if (v.DoorOpen && !_devDoorsOpen.Contains(v.Lot.Id) && !WorkUnderWay(v.Lot.Id) && !Indoors(v, playerPos, 1.1f)
                && !_cargo.Items.Any(i => i.Where == Carryable.Place.Ground && Indoors(v, i.GlobalPosition, 0))) { OpenDoor(v, false); v.Install.ClearSigned(); }
        }
    }

    // ---- odd jobs by hand: the thing to fix sits on the rug in their front room ------------------
    private void StartOddJob(LotView view, OddJob job) =>
        StartBenchJob(view, Sim.NewOddJobTask(job.Id), "job", job.Id, new Color(0.22f, 0.2f, 0.18f), $"Hand it back to {view.Lot.Resident} (+${job.Pay})",
            bodged => Sim.CompleteJob(job.Id, bodged), () => TownRules.JobAt(Sim.State, view.Lot.Id)?.Id == job.Id, "oddstart", at: BenchAt(view));

    /// <summary>Where a job is set out (HO4): a house's rug (null: the default); Sol's counter shelf; the farmyard by the door.</summary>
    private static Vector3? BenchAt(LotView view) => view.Lot.Kind switch
    {
        LotKind.Shop => view.Door.Position + new Vector3(2.3f, -0.16f, 0.06f),
        LotKind.Farm => view.Door.Position + new Vector3(1.6f, -0.88f, 1.1f),
        _ => null,
    };

    /// <summary>Something from the catalogue, fitted in the customer's front room.</summary>
    private void StartOrder(LotView view, Order order, ProductDef product) =>
        StartBenchJob(view, OrderRules.NewTask(_content, order, Sim.State), "order", order.Id, new Color(0.78f, 0.72f, 0.58f), $"Show {view.Lot.Resident} how it works (+${product.Price})",
            bodged => Sim.CompleteOrder(order.Id, bodged), () => Sim.State.Orders.Any(o => o.Id == order.Id), "order",
            thing: product.Install is { } inst && _content.Installs.TryGetValue(inst, out var def) ? InstallThing(def) : null);

    /// <summary>A small job done by hand indoors: the thing sits on the rug, E works through its steps, R thumps it.</summary>
    /// <param name="thump">R gives it a thump and calls it done (odd jobs, orders); a strange job's rug is done properly (QU1).</param>
    private void StartBenchJob(LotView view, OddJobTask? task, string kind, string refId, Color colour, string handBack, Action<bool> complete, Func<bool> wanted, string pipKey, bool thump = true, Vector3? at = null, Node3D? thing = null)
    {
        if (task is null) return;
        var bench = new Interactable { Position = at ?? new Vector3(1.5f, TownBuilder.HouseFloor + 0.17f, -0.9f), CollisionLayer = 2, CollisionMask = 0 };
        bench.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.6f, 0.5f, 0.5f) } });
        bench.AddChild(new LowPoly().Box(Vector3.Zero, new Vector3(0.42f, 0.26f, 0.3f), colour)
            .Box(new Vector3(0, 0.14f, 0), new Vector3(0.3f, 0.03f, 0.2f), new Color(0.8f, 0.72f, 0.5f))
            .Box(new Vector3(0.12f, 0.05f, 0.155f), new Vector3(0.08f, 0.08f, 0.02f), new Color(0.85f, 0.2f, 0.15f)).Instance());
        if (thing is not null) { thing.Position += new Vector3(0, 0.155f, 0); bench.AddChild(thing); }   // what's being fitted, on top (JOB1)
        // the job's name on a paper tag tied to its front, read up close (it floated over the rug as a title: IW3, nothing floats)
        bench.AddChild(new LowPoly().Box(new Vector3(-0.07f, 0.03f, 0.153f), new Vector3(0.24f, 0.12f, 0.004f), new Color(0.94f, 0.91f, 0.82f)).Instance());
        bench.AddChild(new Label3D
        {
            Text = task.Title, Position = new Vector3(-0.07f, 0.03f, 0.156f), FontSize = 28, PixelSize = 0.0007f, Width = 310,
            AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(0.2f, 0.16f, 0.1f), OutlineSize = 0, DoubleSided = false,
        });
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
            if (!task.Done) { task.Do(KitOnSite()); Sim.JobStep(view.Lot.Id); return; }
            complete(task.Bodged);
            SoundCue.Coins(bench.GlobalPosition);   // handed back, and paid
            EndOddJob(view.Lot.Id);
        };
        bench.AltPrompt = () => task.Done || !thump ? null : "Give it a thump and call it done";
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
        bench.OnAlt = () => { if (thump && task.Bodge()) { Sim.JobStep(view.Lot.Id); Sfx.Play("tool.thump", bench.GlobalPosition); _pip.Once("thump"); } };
        view.Body.AddChild(bench);
        _oddJobs[view.Lot.Id] = (task, bench, wanted);
        Sim.StartJob(view.Lot.Id, new Telo.Sim.Act.Bench(task, kind, refId));   // on the clock from now (D63)
        if (view.SetDoor is not null) OpenDoor(view, true);   // Sol's counter and the farmyard have no door to open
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

        var today = s.Date.Shown;   // the world year (YR1)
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
            // from first light on a working day (the sim lets a ticket be handed over before eight, so they are there to take it)
            bool here = (Clock.IsWorkingDay(s.Day) && Clock.Hour(s) >= Clock.DayStartsAtHour && Clock.Hour(s) < Clock.WorkEndsHour) || _ignoreHours;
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

    /// <summary>In your own room (where the clock speeds up when nothing is due, D63)?</summary>
    private bool PlayerIndoorsAtHome(Vector3 world)
    {
        var l = _town.Hq.ToLocal(world);
        return Mathf.Abs(l.X) < RoomBuilder.W / 2 && Mathf.Abs(l.Z) < RoomBuilder.D / 2 && l.Y < 3;
    }

    /// <summary>Is this world position under a roof: your room, a house, or the data centre's hall?</summary>
    private bool PlayerIndoors(Vector3 world)
    {
        if (PlayerIndoorsAtHome(world)) return true;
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
        if (TownRules.SolTakesRepairs(s)) _pip.Once("sol");   // OJ1: no more odd jobs; Sol's card is in his window
        if (s.Faults.Any(f => f.Source == TownRules.SolSource)) _pip.Once("solfault");
        if (s.Lines.Values.Any(l => l.Planted > 0)) _pip.Once("pole");
        if (s.Orders.Count > 0) _pip.Once("catalogue");
        if (s.Orders.Any(o => _content.Products.TryGetValue(o.ProductId, out var op) && Upgrades.OnLadder(op))) _pip.Once("upgrade");   // DP3
        if (Upgrades.Homes(s, _content).Any(x => Upgrades.Restless(s, _content, x))) _pip.Once("restless");
        if (_lines.Any(l => LineRules.Complete(s, _planet, l.Premise))) _pip.Once("linedone");

        // the Board: lamps follow tonight as it happens; the tally is last night's
        var ex = BoardRules.Home(s);
        var tonight = BoardRules.Evening(s, s.Day, ex);
        int slot = Mathf.FloorToInt((Hour - BoardRules.FirstHour) * 2);
        string tally = (s.LastEvening is { } eve
            ? $"ENGAGED TONES\nlast night: {eve.Engaged}\nthis month: {s.EngagedThisMonth}" + (eve.Missed.Count > 0 ? $"\nno answer: {eve.Missed.Count}" : "") + (eve.GaveUp.Count > 0 ? $"\ngave up: {string.Join(", ", eve.GaveUp.Select(id => s.Customers.FirstOrDefault(c => c.Id == id)?.Name).Where(n => n is not null).Take(3))}" : "")
            : "ENGAGED TONES\nnone yet") + CapacityRules.RackPortLines(s, _content);
        _rack.Show(ex.LinesIn, LinesBusyNow(tonight, slot), tally);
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
        _terminalUse.CollisionLayer = _terminalChests.CollisionLayer = terminal ? 1u : 0u;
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
                ? ($"{lot.Resident}: your order for {dp.Name} goes out on the lorry on {s.DateOf(lorry.Value.ArrivesDay)}", null)
                : ($"{lot.Resident}: poles, cable, pillars, racks. \"Nothing on order for you, love. Come back when you're building something.\"", null);
        }
        bool byLorry = p.Parts == PartsBy.Lorry;
        return Telo.Sim.Build.YardRules.CantBuy(s, _content, p) is { } why
            ? ($"Parts for {p.Name}: {why}", null)
            : ($"Buy the parts for {p.Name}: ${p.Cost} ({(byLorry ? "their lorry takes it to the site the next working morning" : "a crate on your van's roof rack")})", () =>
            {
                if (!Telo.Sim.Build.YardRules.Buy(s, _content, p)) return;
                Worked(Telo.Sim.Build.YardRules.BuyMinutes);
                _cargo.Refresh(); SyncProjects();
                _pip.Once(byLorry ? "lorry" : "yard");
            });
    }

    /// <summary>How long the thing this door currently offers takes to do by hand (zero for a knock or a chat).</summary>
    private float LotHold(LotDef lot)
    {
        var s = Sim.State;
        if (lot.Kind == LotKind.Yard) return Hold(Telo.Sim.Build.YardRules.BuyMinutes);
        bool house = _town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: not null };   // HO4: a house's work is inside
        if (TownRules.FaultAt(s, lot.Id) is { } fault) return house ? 0 : Hold(Telo.Sim.Minigames.Install.RepairJob.PlannedMinutes(Telo.Sim.Minigames.Install.RepairJob.StageOf(fault)));
        if (JobSheets.CallbackAt(s, lot.Id) is { } sheet) return house ? 0 : Hold(sheet.CallbackMinutes);
        if (TownRules.JobAt(s, lot.Id) is { } job && _town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: null } v && BenchAt(v) is null) return Hold(job.Hours * 60);
        if (TownRules.CustomerAt(s, lot.Id) is { SocketFitted: false } && _town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is { Install: null } && s.Modems > 0) return Hold(TownRules.SocketMinutes);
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
            // the modems on his table (CAL1: a shelf of ten, filled on Mondays, or when he's rung for more)
            var modemBox = Stock.Item(_content, Stock.ModemId);
            string? NoModem() => modemBox is null ? (Sim.State.Cash >= TownRules.ModemPrice ? null : $"a modem is ${TownRules.ModemPrice}; you have ${Sim.State.Cash}") : Stock.CantBuy(Sim.State, _content, modemBox);
            counter.Prompt = () => Shut() ? $"The counter is {HomeRules.WhyNot(Sim.State, _content, view.Lot)}" : NoModem() is { } why
                ? $"Modems, ${TownRules.ModemPrice}: {why} (you have {Sim.State.Modems})"
                : $"Buy a modem at the counter: ${TownRules.ModemPrice}, {(modemBox is null ? "" : $"{Stock.Count(Sim.State, _content, modemBox)} on his table, ")}you have {Sim.State.Modems}";
            counter.CanUse = () => !Shut() && NoModem() is null;
            counter.OnUse = () =>
            {
                if (!Shut() && TownRules.BuyModem(Sim.State, _content))
                {
                    Sfx.Play("cash.till", counter.GlobalPosition);
                    Audio.TownVoice.SayAt("shop_sol", counter.GlobalPosition + Vector3.Up * 1.4f, 14f, 24f);
                }
            };
            // a second thing on Sol's counter: a module of numbers when the frame is nearly full (SB2), else a line card once the
            // Board has started filling up
            bool ModuleWanted() => SwitchRules.CanBuyModule(Sim.State) && Sim.State.Switch.ModuleBoxes == 0 && SwitchRules.Size(Sim.State.Switch) - Sim.State.Switch.Positions.Count <= 2
                && Sim.State.Cash >= SwitchRules.PanelPrice;
            bool CardWanted() => Onboarding.DeskOpen(Sim.State, _content) && Sim.State.LastEvening is { Engaged: > 0 } && BoardRules.CanAddLine(Sim.State) && Sim.State.Cash >= BoardRules.CardPrice;
            PortKind? PortWanted() => CapacityRules.PortShort(Sim.State, _content) is { } pk && Sim.State.Cash >= CapacityRules.Specs[pk].CardPrice ? pk : null;
            counter.AltPrompt = () => Shut() ? null
                : ModuleWanted() ? $"Buy a module of eight numbers for the switchboard: ${SwitchRules.PanelPrice}"
                : CardWanted() ? $"Buy a line card for the Board: ${BoardRules.CardPrice}"
                : PortWanted() is { } pk ? $"Buy {CapacityRules.Article(CapacityRules.Specs[pk].CardName)} for the exchange: ${CapacityRules.Specs[pk].CardPrice}" : null;
            counter.OnAlt = () =>
            {
                if (Shut()) return;
                if (ModuleWanted()) { if (SwitchRules.BuyModule(Sim.State)) { Sfx.Play("cash.till", counter.GlobalPosition); _cargo.Refresh(); _pip.Once("module"); } }
                else if (CardWanted()) { if (BoardRules.BuyCard(Sim.State)) { Sfx.Play("cash.till", counter.GlobalPosition); _cargo.Refresh(); _pip.Once("card"); } }
                else if (PortWanted() is { } pk && CapacityRules.BuyPortCard(Sim.State, _content, pk)) { Sfx.Play("cash.till", counter.GlobalPosition); WatchPillars(); _pip.Once("ports"); }
            };
        }
    }

    private void EnterVan()
    {
        _verbHand.LetGo(quiet: true);   // a cable end or a part isn't driven off with (HO2)
        VanDoor();
        _player.SetActive(false);
        _van.SetDriven(true);
        _van.SetDashReadout(Sim.State.Gear.OdometerKm, Sim.State.Gear.Fuel);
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
        _switch?.EmptyHand();
        _verbHand.LetGo(quiet: true);   // a cable end slips back to its last clip, a part goes back by the crates (HO2)
        PapersHome();   // a night's sleep puts every page back where it lives (IW1)
        if (_van.Driven) ExitVan(quiet: true);
        if (RidingBike) ExitBike(quiet: true);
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
        // the day runs on the timesheet (D63, TheDay.cs): on a job the clock follows your progress, walk off and it runs faster
        // until the job is called off, between planned jobs it gets you there on time, at home it speeds up by itself
        if (!_frontDoor && !_holdClock) LiveTheDay(delta);   // reading or at a screen, the clock runs on (D23, IW1)
        UpdateHands((float)delta);   // the crosshair on a screen, paper in your hands (Hands.cs)
        // a dream keeps its hour wherever it goes on the planet: the sun is set for where the eye is, not for the town
        _sky.SetHour(SkyHour(Hour) - (_sky.Dream > 0 && GetViewport().GetCamera3D() is { } eye ? _sky.HoursFromTown(eye.GlobalPosition) : 0));
        UpdateStorm((float)delta);   // the sky greys and the gale rises on a storm day (Storms.cs)
        TickAtmosphere((float)delta); // RICH1: live room window glow + storm rain streaks & lightning
        TickGearSteam((float)delta); // JUICE1: warm rising coffee maker steam
        _van.SetHeadlights((Hour < 6.5f || Hour > 19.5f || _stormLevel > 0.35f) ? 1f : 0f);
        TickCrews(delta);            // CREW1: animated builders, mixer, cherry picker, removal van (GrowthView.cs)
        TickWorldPack((float)delta); // WORLD-PACK1: rotating windmill, lighthouse beacon, wagging pub dog, ringing phone box
        TickWorldPack2((float)delta);// WORLD-PACK2: spinning wind-pump, bobbing channel buoys/launch, flickering campfire
        TickLivingWorld((float)delta);// LIVE1: moving Route 42 bus, Royal Post van, milk float & spinning cassette tapes
        TickStoryPass((float)delta); // PROG1: warm pulsing diegetic NextBeacon room lamp
        TickEventDelivery((float)delta); // IW4: blinking Fax RECEIVE LED & warm pulsing Radio dial
        TickContracts((float)delta);     // CONTRACTS: blinking amber SYNC LEDs on active commercial NTUs
        TickOrbitComplex((float)delta);  // RICH4: orbiting TELO satellites & lift-off sequence
        TickPlatformWorld((float)delta); // FULL3: Act 7 desk fax lamp & Edge CDN LED shimmer
        TickFinaleWorld((float)delta);   // FULL4: Act 8 5G strobes, 2034 Blackout flicker & Exchange 0 beacon
        TickFestivals((float)delta);     // RICH5: festive Main St garland bulb shimmer
        _wallClock.Show(Hour, _holdClock ? 0 : (float)delta);
        _phone.Visible = _deviceUp || !AnyScreenOpen;
        if (_autosaveDue) { _autosaveDue = false; Autosave(); }

        SphereBody who = _van.Driven ? _van : RidingBike ? _bike! : _player;

        _slowTick -= (float)delta;
        if (_slowTick <= 0 || !_hasGuidanceCache)
        {
            _guidanceCache = Guidance.Next(Sim.State, _content);
            _cachedBiome = _planet.BiomeAt(PlanetBuilder.ToSim(who.GlobalPosition));
            _hasGuidanceCache = true;
        }
        var (next, targetLot) = _guidanceCache;

        if (_slowTick <= 0)
        {
            _slowTick = 0.5f;
            SyncProjects();
            SyncQuests();   // strange jobs' sites, people and the keepsake shelf (Quests.cs)
            WatchStorms();   // the radio's forecast, PIP on storms, the sites a storm cut off (Storms.cs)
            WatchOldTowns(); // the leaflet on the floor, PIP on old towns (OldTownsView.cs)
            WatchPits();     // a coil pit shows once its cable is in service (Fit.cs, FIT1)
            WatchJoints();   // joint pits: shown once landed, lids up where tested, the wet sleeve (StreetFaultsView.cs, FX1)
            WatchPillars();  // pillar pair gain units and exchange port card shelf (CapacityView.cs, NET1)
            WatchShops();    // Sol's shelf, the parcel on the step, the magazine on the mat (Shops.cs, CAL1)
            SyncGearWorld(); // GEAR1: HQ props, salvage bench, BMX bike, van upgrades & movement stats (GearView.cs)
            SyncWorldPack(); // WORLD-PACK1: gym PB board, HQ trophy, civic investments & roadside finds (WorldPackView.cs)
            SyncLivingWorld(); // LIVE1: active errand parcel, collected Walkman tapes & Saturday market stalls
            SyncStoryPass();   // PROG1: live Story Board instructions, Field Manual & progressive room tool reveal
            SyncEventDelivery(); // IW4: physical Mail Tray, Thermal Fax & Desk Radio unread state & arrival audio
            SyncContracts();     // CONTRACTS: Commercial Tenders clipboard summary & NTU cabinet visibility
            SyncFounderDesk();   // RICH1: Bank Ledger unlock & storm fallen branch visuals
            SyncMobileNetwork(); // RICH3: Act 6 mobile mast beacons, LOS coverage rings & Phone Shop
            SyncOrbitComplex();  // RICH4: Act 7 orbital launch pad, dish & satellites
            SyncPlatformWorld(); // FULL3: Act 7 Privacy folder, NezTel merger fax, Regulator, Solar DC & Edge CDN
            SyncFinaleWorld();   // FULL4: Act 8 5G masts, 2034 Blackout spots, Exchange 0 & Epilogue dossier
            SyncFestivals();     // RICH5: seasonal Main St garlands & Town Square banner post
            SyncGuildBoard();    // RICH6: HQ Trade Guild Certificates Board
            WatchNezMoves(); // the council notice, NezTel's van on its street, PIP on NezTel's moves (NezMovesView.cs)
            WatchHouseTells(); // what each house needs of the standard, on the house (HouseTellsView.cs, IN1)
            WatchSheets();     // the job spike on the desk, PIP on callbacks (JobSheetsView.cs, IN3)
            WatchRepairs();    // a repair or callback that went another way is put away (RepairsView.cs, HO4)
            WatchDemo();       // the demo played out: its card on the desk (DemoView.cs, DEMO1)
            SyncQuays();
            if (SleepRules.PastBedtime(Sim.State)) _pip.Once("bedtime");
            if (Sim.State.Appointments.Count > 0) _pip.Once("booked");
            if (Sim.State.OnJob is not null) _pip.Once("jobclock");
            WatchTheDay();   // "that's today's jobs done" (TIME2)
            WatchTheEvening();   // who's ringing the Board, who gave up, Grace at the board (EV1)
            if (SleepRules.Level(Sim.State) >= Tiredness.Tired) _pip.Once("tired");
            foreach (var lot in _town.Lots)
            {
                bool fault = TownRules.FaultAt(Sim.State, lot.Lot.Id) is not null;
                bool job = TownRules.JobAt(Sim.State, lot.Lot.Id) is not null
                    || (TownRules.CustomerAt(Sim.State, lot.Lot.Id) is { } cust && Sim.State.Orders.Any(o => o.CustomerId == cust.Id));
                bool target = lot.Lot.Id == targetLot;
                if (lot.LawnBoard is not null) lot.LawnBoard.Visible = target;
                if (lot.LetterboxFlag is not null) lot.LetterboxFlag.Visible = target || job || fault;
                if (lot.DoorNote is not null) lot.DoorNote.Visible = job;
                if (lot.FaultTag is not null) lot.FaultTag.Visible = fault;
            }
            RefreshIdleScreens();
            if (Reading is { } page) page.View.Rebuild();   // the page in your hands keeps up (its own page stays where it was)
            _phoneView.Rebuild();
            SyncNez();
            _ages.Sync(_ageShotAct ?? Sim.State.ActIndex, _nezVan);
            SyncPlots();
            if (_player.Focus is { } lookedAt && (lookedAt.CollisionLayer & FirstPersonController.LookLayer) != 0) _pip.Once("people");   // someone in the street
            SyncHouses(_player.GlobalPosition);
            SyncPaper();
            // who is in: warm windows after dark, and the car on the drive; the street lamps from dusk to dawn
            SyncNightLights();
            foreach (var lot in _town.Lots)
            {
                bool ready = Growth.IsReady(Sim.State, lot.Lot);
                if (lot.Car is not null) lot.Car.Visible = ready && !HomeRules.OutAtWork(Sim.State, _content, lot.Lot);
                // in, or letting you work in their front room (the street doesn't show them then: Walkers.WorkUnderWay)
                if (lot.Resident is not null) lot.Resident.Visible = ready && (WorkUnderWay(lot.Lot.Id) || HomeRules.IsHome(Sim.State, _content, lot.Lot));
                if (lot.Bay is not null) lot.Bay.Visible = _showBay || Telo.Sim.Build.YardRules.HasBay(Sim.State, _content);
                if (lot.Card is not null) lot.Card.Visible = TownRules.SolTakesRepairs(Sim.State);
                if (lot.Lot.Kind == LotKind.Shop) OpenDoor(lot, _ignoreHours || !HomeRules.ShopShut(Sim.State, _content, lot.Lot), quiet: true);   // Sol's door stands open while he is (ROOM2)
                if (lot.PriceCard is not null && lot.Prices is not null)   // DP3: this week's modem prices, as they come down
                {
                    var prices = Upgrades.PriceCard(Sim.State, _content);
                    lot.PriceCard.Visible = prices is not null;
                    if (prices is not null && lot.Prices.Text != prices) lot.Prices.Text = prices;
                }
            }
            _cargo.Refresh();
            foreach (var refresh in _lineRefresh) refresh();
            WatchProgress();
            ListenToTheWorld(0.5f);   // the answering machine, Sol's door bell (Hearing.cs)
        }

        if (targetLot is not null && _town.Lots.FirstOrDefault(l => l.Lot.Id == targetLot) is { } t)
        {
            // in another place than where you stand: name it, as the road signs do (Fingerposts)
            string other = t.Lot.Site != Fingerposts.SiteAt(_planet, who.GlobalPosition) && _planet.SiteById(t.Lot.Site) is not null ? Fingerposts.Said(t.Lot.Site) + ", " : "";
            next += $"  ({other}{(t.Position - who.GlobalPosition).Length():0} m)";
        }

        var biome = _cachedBiome;
        string where = $"{biome}  alt {who.Altitude:0} m" + (_van.Driven ? $"  {Mathf.Abs(_van.Speed) * 3.6f:0} km/h{(_van.OnRoad ? "" : " (off-road)")}  fuel {Sim.State.Gear.Fuel:0}%" : RidingBike ? $"  {Mathf.Abs(_bike!.Speed) * 3.6f:0} km/h (BMX)" : _player.Flying ? "  SURVEY FLIGHT" : "");
        // what the crosshair is on and what E does: on PIP's phone, never under the crosshair (IW1, IW2)
        string here = AnyScreenOpen ? ""
            : _van.Driven ? $"E get out   W/S drive   A/D steer   R radio{(_radio.IsOn ? $" ({_radio.Current?.Freq})" : "")}"
            : RidingBike ? "E dismount   W/S pedal   A/D steer   Space bell"
            : _player.Focus is { } f && f.Prompt() is { Length: > 0 } said ? (!f.CanUse() ? "" : f.HoldSeconds() > 0 ? "Hold E  " : "E  ") + said + (f.AltPrompt() is { } alt ? $"   R  {alt}" : "")
            : Reading is { } inHand ? $"Reading {inHand.Label}   G puts it down" + (inHand.View.PageTotal > 1 ? "   wheel turns" : "")
            : _switch.HandFull ? _switch.HandText()
            : _cargo.Held is { } held ? $"Carrying the {held.Label}   G puts it down" : "";
        Highlight(_player.Focus);
        _phoneView.Tick((float)delta, Hour, AnyScreenOpen ? "" : "▶ " + next, where, here);
        TickPlaytest(next, where, here);   // PT2: the playtest notebook watches the same lines (Playtest.cs)
        // no bars for work (HO1): work points and install spots show their progress on the piece itself (OnHold); a bar is
        // left only for talking and travelling (the Yard, the ferry, the ladder) and the jobs still done at a door (HO4)
        bool bar = !_van.Driven && _player.HoldProgress > 0.01f && _player.Focus is { Pieces: null, OnHold: null };
        _hud.SetHold(bar ? _player.HoldProgress : 0);
        if (bar && _player.Focus is { } barOn) HoldBars.Add($"{barOn.Name}: {barOn.Prompt().Split('(')[0].Trim()}");
        if (_press) PressHide();   // the store pictures: nothing on screen but the world (Dev/PressShots.cs)
    }

    /// <summary>Every hold that still showed the bar this run (what it was on, what it said): --autoplay lists them at the end (HO1).</summary>
    public static readonly SortedSet<string> HoldBars = new(StringComparer.Ordinal);

    public override void _UnhandledInput(InputEvent e)
    {
        if (AnyScreenOpen) return;
        if (_van.Driven && e.IsActionPressed("interact")) { ExitVan(); GetViewport().SetInputAsHandled(); }
        else if (_van.Driven && e.IsActionPressed("alt_use")) { _radio.CycleStation(); GetViewport().SetInputAsHandled(); }
        else if (RidingBike && e.IsActionPressed("interact")) { ExitBike(); GetViewport().SetInputAsHandled(); }
        else if (HandleGearInput(e)) { GetViewport().SetInputAsHandled(); }
        else if (e.IsActionPressed("drop") && !_van.Driven && !RidingBike) { if (Reading is { } page) PutDownPaper(page); else if (!_verbHand.Empty) _verbHand.LetGo(); else _cargo.Drop(); }
        // god keys (the owner's testing tool) work in the editor and debug runs only, never in a player's build (EA6)
        else if (!OS.IsDebugBuild() && e.IsAction("god_help", true) | e.IsAction("god_cash", true) | e.IsAction("god_day", true) | e.IsAction("god_stage", true) | e.IsAction("god_act", true)) { }
        else if (e.IsActionPressed("god_help")) _pip.Say("God keys. F2: $500. F3: next day. F4: finish what the game is asking for. F6: jump to the next act.");
        else if (e.IsActionPressed("god_cash")) God(Sim.GodCash(500));
        else if (e.IsActionPressed("god_day")) { Sim.Sleep(); _minuteFrac = 0; God($"it is {Sim.State.Date}."); }
        else if (e.IsActionPressed("god_stage")) God(Sim.GodNextStage(_planet));
        else if (e.IsActionPressed("god_act")) God(Sim.GodNextAct());
        else if (e.IsActionPressed("save")) Save();
        else if (e.IsActionPressed("load")) Load();
        else if (e.IsActionPressed("playtest_mark")) MarkPlaytest();   // PT2 (Playtest.cs)
        else if (e.IsActionPressed("cancel")) { OpenPause(); GetViewport().SetInputAsHandled(); }   // PIP's handset comes up (FrontDoor.cs)
    }
}
