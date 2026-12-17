using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Planet;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// WORLD-PACK1 in-world wiring (GYM1 + ALIVE1 + WORLD1 + TOWN1):
/// - Main Street Ironworks Gym (walkable brick hall + 5 interactive workout stations + live PB chalkboard + boombox + HQ trophy)
/// - Living Street & Roadside Gameplay (ringing red phone box, Betty's Tea & Pie vans, Barnaby the pub dog, Local Mile sprint posts,
///   roadside salvage crates, loose street cabinets, community noticeboards, scenic lookout benches, bus shelters, postboxes, milestones)
/// - World Skyline & Settlement Landmarks (Clock Tower, Water Towers, rotating Countryside Windmill, sweeping Farland Lighthouse,
///   Harbour Crane, Millbrook Market Stalls, Stone Fountains, Tractor & Hay Bales, Moored Boats, Seagulls, Welcome Signs)
/// - Visible Civic & Marketing Investments (TELO Roadside Billboard, Wrenfold FC Sponsor Board, West Park Bandstand, Street Planters, Footpath Stiles).
/// 100% grounded in-world under the crosshair — zero floating UI (D51/IW3).
/// </summary>
public partial class GameRoot
{
    private Node3D? _worldPackRoot;
    private Node3D? _gymHost;
    private Label3D? _gymChalkLabel;
    private Node3D? _hqTrophyProp;
    private Node3D? _punchbagVisual;
    private float _punchbagSwing;

    // Animated world landmarks
    private Node3D? _windmillSails;
    private Node3D? _lighthouseBeam;
    private OmniLight3D? _mastBeaconLight;
    private readonly List<Node3D> _dogTails = new();
    private float _dogExcited;

    // Local Mile sprint challenge state
    private bool _sprintActive;
    private float _sprintElapsed;

    // Dynamic civic investment visuals & collected roadside interactables
    private readonly Dictionary<string, List<Node3D>> _investNodes = new();
    private readonly Dictionary<string, Interactable> _salvageCrates = new();
    private readonly Dictionary<string, (Interactable Cab, Node3D DoorMesh)> _looseCabs = new();
    private float _phoneBoxRingTimer = 8f;
    private string _worldPackSig = "";

    /// <summary>Build all GYM1, ALIVE1, WORLD1 & TOWN1 models and interactive stations across the planet.</summary>
    private void BuildWorldPack(Node3D room)
    {
        _worldPackRoot = new Node3D { Name = "WorldPack" };
        _town.Root.AddChild(_worldPackRoot);
        _investNodes.Clear();
        _salvageCrates.Clear();
        _looseCabs.Clear();
        _dogTails.Clear();

        BuildIronworksGym(room);
        BuildTownSquareAndMainStreet();
        BuildVillageAndFarmLife();
        BuildMillbrookAndFarland();
        BuildRoadMilestones();
        WirePhoneBoxInteraction();

        // Hook passive fitness XP from real walking/sprinting on the job
        _player.OnFootDistance = metres =>
        {
            FitnessRules.RecordFootDistance(Sim.State, metres, _cargo.Held is not null);
            if (_sprintActive)
            {
                _sprintElapsed += (float)GetProcessDeltaTime();
                if (_sprintElapsed > 90f)
                {
                    _sprintActive = false;
                    _pip.Say("Local Mile timer timed out — ring the Main Street post to try again.");
                }
            }
        };

        SyncWorldPack();
    }

    // ============================================================================================
    // 1. IRONWORKS GYM (Main Street South, E = 82.5, S = 33.0, facing North onto Main Street)
    // ============================================================================================
    private void BuildIronworksGym(Node3D room)
    {
        var gym = new Node3D { Name = "IronworksGym", Transform = TownBuilder.Place(_planet, _planet.Town, 78.0f, 33.0f, 180f) };
        _worldPackRoot!.AddChild(gym);
        _gymHost = gym;

        gym.AddChild(Props.Make("building.gym"));

        // Concrete forecourt apron connecting open double doors (+Z local) out to Main Street pavement
        gym.AddChild(new LowPoly().Box(new Vector3(0, 0.025f, 7.2f), new Vector3(11.4f, 0.05f, 6.4f), new Color(0.66f, 0.65f, 0.62f)).Instance("GymApron").MadeOf("concrete"));

        // Hollow walkable wall collision (leaving central 2.2m front doorway wide open!)
        var walls = new StaticBody3D { Name = "GymWalls" };
        void WallBox(Vector3 pos, Vector3 size) =>
            walls.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = pos });
        WallBox(new Vector3(0, 0.04f, 0), new Vector3(11.0f, 0.08f, 8.0f));          // floor
        WallBox(new Vector3(0, 2.1f, -3.88f), new Vector3(11.0f, 4.2f, 0.28f));     // back wall
        WallBox(new Vector3(-5.38f, 2.1f, 0), new Vector3(0.28f, 4.2f, 8.0f));      // west wall
        WallBox(new Vector3(5.38f, 2.1f, 0), new Vector3(0.28f, 4.2f, 8.0f));       // east wall
        WallBox(new Vector3(-3.3f, 2.1f, 3.88f), new Vector3(4.4f, 4.2f, 0.28f));   // front-left wall
        WallBox(new Vector3(3.3f, 2.1f, 3.88f), new Vector3(4.4f, 4.2f, 0.28f));    // front-right wall
        gym.AddChild(walls);

        // Warm interior ceiling lamps so the gym feels inviting day & night
        gym.AddChild(new OmniLight3D { Position = new Vector3(-2.4f, 3.3f, -0.5f), LightColor = new Color(1.0f, 0.92f, 0.78f), LightEnergy = 1.6f, OmniRange = 10f });
        gym.AddChild(new OmniLight3D { Position = new Vector3(2.4f, 3.3f, -0.5f), LightColor = new Color(1.0f, 0.92f, 0.78f), LightEnergy = 1.6f, OmniRange = 10f });

        // Helper for interactive workout stations (hold E for snappy 1.6s rhythm rep)
        Interactable AddStation(string name, string propId, Vector3 pos, float yawDeg, Vector3 colSize, WorkoutStation station, string labelText)
        {
            var inter = new Interactable
            {
                Name = name, Position = pos, RotationDegrees = new Vector3(0, yawDeg, 0),
                CollisionLayer = 2, CollisionMask = 0,
                Prompt = () =>
                {
                    int left = FitnessRules.SetsRemainingToday(Sim.State);
                    if (left <= 0) return $"{labelText} (2/2 sets done today — rest till tomorrow)";
                    bool free = Sim.State.Fitness.MembershipOwned || TownInvestRules.Has(Sim.State, "invest.gym-kit");
                    return $"Work out: {labelText} ({(free ? "Member" : $"${FitnessRules.DropInFee} drop-in")} · {left} sets left)";
                },
                CanUse = () => FitnessRules.SetsRemainingToday(Sim.State) > 0,
                HoldSeconds = () => 1.6f,
                OnUse = () =>
                {
                    var (ok, msg) = FitnessRules.DoSet(Sim.State, station);
                    Sfx.Play(ok ? "work.done" : "ui.click", gym.ToGlobal(pos));
                    if (station == WorkoutStation.Punchbag) _punchbagSwing = 1.0f;
                    _pip.Say(msg);
                    SyncGearStats();
                    SyncWorldPack();
                },
            };
            inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = colSize }, Position = new Vector3(0, colSize.Y / 2, 0) });
            var vis = Props.Make(propId);
            inter.AddChild(vis);
            if (station == WorkoutStation.Punchbag) _punchbagVisual = vis;
            gym.AddChild(inter);
            return inter;
        }

        AddStation("GymBarbell", "gym.barbell", new Vector3(-3.3f, 0.08f, -1.2f), 90f, new Vector3(2.1f, 2.0f, 1.3f), WorkoutStation.Barbell, "Squat Rack & Barbell (+Strength)");
        AddStation("GymTreadmill", "gym.treadmill", new Vector3(3.3f, 0.08f, -1.2f), -90f, new Vector3(0.9f, 1.4f, 1.8f), WorkoutStation.Treadmill, "1980s Treadmill (+Cardio)");
        AddStation("GymPullup", "gym.pullup", new Vector3(-2.6f, 0.08f, -2.95f), 0f, new Vector3(1.8f, 2.2f, 1.1f), WorkoutStation.Pullup, "Pull-Up Tower (+Grip)");
        AddStation("GymPlyo", "gym.plyobox", new Vector3(2.6f, 0.08f, -2.85f), -18f, new Vector3(1.2f, 0.7f, 0.85f), WorkoutStation.Plyo, "Plyo Jump Boxes (+Agility)");
        AddStation("GymPunchbag", "gym.punchbag", new Vector3(-4.55f, 0.08f, 1.65f), 90f, new Vector3(0.6f, 2.0f, 0.7f), WorkoutStation.Punchbag, "Heavy Punching Bag (+Cardio & Grip)");

        // Wall PB Chalkboard + Membership Join
        var board = new Interactable
        {
            Name = "GymChalkboard", Position = new Vector3(0, 1.25f, -3.66f),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => Sim.State.Fitness.MembershipOwned || TownInvestRules.Has(Sim.State, "invest.gym-kit")
                ? $"Ironworks PB Board — Rank: {FitnessRules.RankTitle(Sim.State)} ({FitnessRules.SetsRemainingToday(Sim.State)} sets left today)"
                : $"Join Ironworks Gym (${FitnessRules.MembershipPrice} lifetime membership — free daily workouts)",
            CanUse = () => !Sim.State.Fitness.MembershipOwned && !TownInvestRules.Has(Sim.State, "invest.gym-kit"),
            OnUse = () =>
            {
                var (ok, msg) = FitnessRules.BuyMembership(Sim.State);
                Sfx.Play(ok ? "work.done" : "ui.click", gym.ToGlobal(new Vector3(0, 1.8f, -3.6f)));
                _pip.Say(msg);
                SyncWorldPack();
            },
        };
        board.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.1f, 1.4f, 0.25f) }, Position = new Vector3(0, 0.65f, 0) });
        board.AddChild(Props.Make("gym.chalkboard"));
        _gymChalkLabel = new Label3D
        {
            Position = new Vector3(0, 0.68f, 0.036f), FontSize = 36, PixelSize = 0.0024f,
            Modulate = new Color(0.95f, 0.96f, 0.88f), OutlineSize = 0, HorizontalAlignment = HorizontalAlignment.Center,
            Text = "IRONWORKS GYM",
        };
        board.AddChild(_gymChalkLabel);
        gym.AddChild(board);

        // 1980s Silver Gym Boombox on back wall
        var boom = new Interactable
        {
            Name = "GymBoombox", Position = new Vector3(1.55f, 1.55f, -3.55f),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => $"Switch gym boombox tape (now playing: {FitnessRules.GymTracks[Sim.State.Fitness.BoomboxTrack]})",
            OnUse = () =>
            {
                string msg = FitnessRules.CycleBoombox(Sim.State);
                Sfx.Play("ui.click", gym.ToGlobal(new Vector3(1.55f, 1.6f, -3.5f)), pitch: 1.2f);
                _pip.Say(msg);
            },
        };
        boom.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.85f, 0.55f, 0.35f) }, Position = new Vector3(0, 0.22f, 0) });
        boom.AddChild(Props.Make("gym.boombox"));
        gym.AddChild(boom);

        // Teal Steel Lockers + Changing Bench + Water Cooler along east front wall
        var lockers = Props.Make("gym.lockers");
        lockers.Position = new Vector3(4.52f, 0.08f, 1.45f);
        lockers.RotationDegrees = new Vector3(0, -90f, 0);
        gym.AddChild(lockers);

        // Bike rack right outside the gym door
        var gymRack = Props.Make("prop.bike-rack");
        gymRack.Position = new Vector3(-3.6f, 0.05f, 4.7f);
        gym.AddChild(gymRack);

        // Brass Local Mile Champion Trophy on the HQ desk (hidden until player beats Lenny's 28.0s record!)
        _hqTrophyProp = Props.Make("gym.trophy");
        _hqTrophyProp.Name = "LocalMileTrophy";
        _hqTrophyProp.Position = new Vector3(-0.35f, 0.74f, -RoomBuilder.D / 2 + 0.32f);
        _hqTrophyProp.Visible = false;
        room.AddChild(_hqTrophyProp);
    }

    // ============================================================================================
    // 2. MAIN STREET, TOWN SQUARE, CLOCK TOWER, TEA VAN, SPRINT POSTS & INVESTMENTS
    // ============================================================================================
    private void BuildTownSquareAndMainStreet()
    {
        var town = _planet.Town;

        // Town Clock & Memorial Tower on Main Street West Plaza (visible all the way down Main Street!)
        PlaceProp(town, "landmark.clock-tower", -74.5f, 28.2f, 180f, solidSize: new Vector3(3.4f, 10f, 3.4f));

        // Municipal Town Hall anchoring Church Lane West (where council votes on NezTel pole fees!)
        var hall = PlaceProp(town, "landmark.town-hall", -101.0f, -56.0f, 0f, solidSize: new Vector3(13.2f, 6.0f, 8.8f));
        hall.AddChild(new LowPoly().Box(new Vector3(0, 0.025f, 6.8f), new Vector3(13.6f, 0.05f, 5.4f), new Color(0.66f, 0.65f, 0.62f)).Instance("HallPlaza").MadeOf("concrete"));

        // Tall 18m Broadcast Radio Mast on the north-west town ridge with blinking red aviation warning light
        var mast = PlaceProp(town, "landmark.radio-mast-hill", -118.0f, -64.0f, 15f, solidSize: new Vector3(3.6f, 16f, 3.6f));
        _mastBeaconLight = new OmniLight3D { Position = new Vector3(0, 17.5f, 0), LightColor = new Color(1.0f, 0.16f, 0.10f), LightEnergy = 3.5f, OmniRange = 24f };
        mast.AddChild(_mastBeaconLight);

        // Tall Valley Water Tower overlooking town & Church Lane skyline
        PlaceProp(town, "landmark.water-tower", 116.0f, -34.0f, -25f, solidSize: new Vector3(4.6f, 12f, 4.6f));

        // Betty's Mobile Tea & Pie Van on Main Street West Pocket Square (interactive energy snack stop!)
        AddTeaVan(town, -74.5f, 6.5f, 0f, "Betty's Tea & Pies (Main St)");

        // Chronicle Newspaper & Sweets Kiosk + Route 42 Country Bus + Electric Milk Float + Red Post Van + Tuxedo Street Cat
        AddNewsKiosk(town, -67.5f, 23.8f, 180f, "Main Street");
        PlaceProp(town, "vehicle.bus-80s", -69.5f, 30.8f, 90f, solidSize: new Vector3(2.4f, 2.8f, 7.4f));
        PlaceProp(town, "vehicle.milk-float", -75.5f, -33.2f, 90f, solidSize: new Vector3(1.7f, 2.0f, 3.6f));
        PlaceProp(town, "vehicle.post-van", 85.2f, 6.8f, 180f, solidSize: new Vector3(1.8f, 1.7f, 3.8f));
        AddStreetCat(town, -12.0f, 9.6f, 0f);

        // Main Street Community Noticeboard right beside Sol's Electronics (tips + civic investments!)
        AddNoticeboard(town, 71.2f, 10.6f, 0f, "board-town", "Main Street");

        // Local Mile Sprint Start & Finish Posts along Main Street (~92m sprint!)
        AddSprintPost(town, -4.5f, 10.8f, 0f, isStart: true);
        AddSprintPost(town, 87.5f, 10.8f, 0f, isStart: false);

        // Street Furniture across Main Street: Postboxes, Bus Shelter, Benches, Bins, Bike Rack, Baseline Planters
        PlaceProp(town, "prop.postbox", 83.2f, 10.8f, 0f, solidSize: new Vector3(0.55f, 1.6f, 0.55f));
        PlaceProp(town, "prop.postbox", -12.0f, 22.8f, 180f, solidSize: new Vector3(0.55f, 1.6f, 0.55f));
        PlaceProp(town, "prop.bus-shelter", -10.5f, 23.8f, 180f, solidSize: new Vector3(3.3f, 2.4f, 1.5f));
        PlaceProp(town, "prop.bike-rack", 68.8f, 7.6f, 0f);
        PlaceProp(town, "prop.litter-bin", 73.2f, 10.8f, 0f);
        PlaceProp(town, "prop.litter-bin", -13.4f, 23.2f, 180f);
        PlaceProp(town, "prop.litter-bin", 76.5f, 23.2f, 180f);
        PlaceProp(town, "prop.flower-planter", -3.8f, 5.2f, 0f);
        PlaceProp(town, "prop.flower-planter", 81.2f, 6.2f, 0f);
        AddScenicBench(town, -74.5f, 10.6f, 0f, "bench-town-sq", "Main Street Pocket Square");
        AddWelcomeSign(town, -110.0f, 22.6f, 90f, "TOWN CENTRE");

        // Loose roadside cabinet & salvage crate on town outskirts
        AddLooseCabinet(town, -81.5f, -14.0f, 90f, "cab-millrow");
        AddSalvageCrate(town, 86.0f, -34.0f, -20f, "crate-churchlane");

        // --- Visible Town Investments (hidden until funded via Community Noticeboard!) ---
        // 1. Main Road TELO Billboard (cleanly on grass verge north of West Main St approach)
        RegisterInvestment("invest.billboard",
            PlaceProp(town, "landmark.billboard", -106.0f, 2.2f, 22f, solidSize: new Vector3(6.2f, 4.8f, 1.2f)));

        // 2. Town Park Bandstand in Main Street West Pocket Park
        RegisterInvestment("invest.bandstand",
            PlaceProp(town, "landmark.bandstand", -75.0f, -6.2f, 0f, solidSize: new Vector3(5.6f, 5.2f, 5.6f)));

        // 3. Main Street Flower Planters beautification
        foreach (var (ex, sz, yaw) in new[] { (-52f, 10.8f, 0f), (-32f, 10.8f, 0f), (12f, 10.8f, 0f), (32f, 10.8f, 0f), (52f, 10.8f, 0f), (10f, 22.8f, 180f) })
            RegisterInvestment("invest.planters", PlaceProp(town, "prop.flower-planter", ex, sz, yaw));

        // 4. Hedgerow Footpath Stiles
        RegisterInvestment("invest.shortcuts", PlaceProp(town, "landmark.bridge-arch", -11.0f, -14.0f, 0f));
        RegisterInvestment("invest.shortcuts", PlaceProp(town, "landmark.bridge-arch", 52.0f, -14.0f, 0f));
    }

    // ============================================================================================
    // 3. HOLLOW FARM & VILLAGES (Windmill, Tractor, Hay, Barnaby the Pub Dog, Pub Tables, FC Board)
    // ============================================================================================
    private void BuildVillageAndFarmLife()
    {
        // --- Hollow Farm ---
        if (_planet.SiteById("farm-hollow") is { } farm)
        {
            var mill = PlaceProp(farm, "landmark.windmill", -24.0f, -24.0f, 32f, solidSize: new Vector3(5.2f, 9f, 5.2f));
            _windmillSails = FindByName(mill, "sails-pivot");
            PlaceProp(farm, "landmark.tractor", 13.5f, 7.5f, -35f, solidSize: new Vector3(2.2f, 2.4f, 3.0f));
            PlaceProp(farm, "landmark.hay-bales", -16.0f, 15.0f, 20f);
            PlaceProp(farm, "landmark.hay-bales", 24.0f, -14.0f, -45f);
            PlaceProp(farm, "landmark.greenhouse", -11.5f, -10.5f, 0f, solidSize: new Vector3(3.2f, 2.8f, 4.4f));
            PlaceProp(farm, "prop.wheelbarrow", -8.0f, -9.5f, 35f);
            PlaceProp(farm, "animal.sheep", -28.0f, 11.0f, 22f);
            PlaceProp(farm, "animal.sheep", 26.0f, 15.0f, -40f);
            PlaceProp(farm, "animal.cow", 18.0f, -22.0f, 30f);
            PlaceProp(farm, "animal.cow", 22.5f, -19.0f, -25f);
            PlaceProp(farm, "animal.cow", -28.5f, -7.5f, 65f);
            AddSalvageCrate(farm, -19.5f, 4.5f, 18f, "crate-farm");
            AddWelcomeSign(farm, -26.0f, 13.5f, 90f, "HOLLOW FARM");
        }

        // --- Kettle Cross (Drover's Arms Pub Dog Barnaby, Beer Garden Tables, Boatyard Gulls & Boat) ---
        if (_planet.SiteById("kettle-cross") is { } kx)
        {
            AddNoticeboard(kx, 0.0f, 14.2f, 180f, "board-kx", "Kettle Cross");
            PlaceProp(kx, "prop.postbox", -24.0f, 2.2f, 0f);
            AddWelcomeSign(kx, -44.0f, 14.0f, 90f, "KETTLE CROSS");
            AddSalvageCrate(kx, 42.0f, 14.0f, -30f, "crate-kx");

            if (VillageLandmarks.Placed.TryGetValue("village.pub", out var pubNode))
            {
                // Barnaby the Pub Dog sitting happily right beside the Drover's Arms porch (clear of the Quiz A-board)!
                var dogInter = new Interactable
                {
                    Name = "BarnabyPubDog", Position = new Vector3(-0.95f, 0, 4.25f), RotationDegrees = new Vector3(0, 14f, 0),
                    CollisionLayer = 2, CollisionMask = 0,
                    Prompt = () => Sim.State.StreetLife.DogPatDay == Sim.State.Day
                        ? $"Pat Barnaby the pub dog ({Sim.State.StreetLife.DogPats} pats — tail going flat out)"
                        : "Pat Barnaby the pub dog (+spirits & Morning Pump!)",
                    OnUse = () =>
                    {
                        var (ok, msg) = StreetLifeRules.PatPubDog(Sim.State);
                        if (ok) { _dogExcited = 4.0f; Sfx.Play("ui.click", pubNode.ToGlobal(new Vector3(-0.95f, 0.4f, 4.25f)), pitch: 1.35f); _pip.Say(msg); SyncGearStats(); }
                    },
                };
                dogInter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.65f, 0.8f, 0.85f) }, Position = new Vector3(0, 0.4f, 0) });
                var dogVis = Props.Make("animal.pub-dog");
                dogInter.AddChild(dogVis);
                if (FindByName(dogVis, "tail-pivot") is { } tail) _dogTails.Add(tail);
                pubNode.AddChild(dogInter);

                // Two sunny beer-garden picnic tables with striped umbrellas flanking the pub lawn (clear of built-in front benches)
                var t1 = Props.Make("prop.pub-table"); t1.Position = new Vector3(-7.0f, 0, 3.8f); t1.RotationDegrees = new Vector3(0, 12f, 0); pubNode.AddChild(t1);
                var t2 = Props.Make("prop.pub-table"); t2.Position = new Vector3(7.0f, 0, 3.8f); t2.RotationDegrees = new Vector3(0, -14f, 0); pubNode.AddChild(t2);

                // Pub Kitchen Hatch: hot meat pie & mug of tea
                var hatch = new Interactable
                {
                    Name = "PubPieHatch", Position = new Vector3(0.2f, 1.1f, 3.65f),
                    CollisionLayer = 2, CollisionMask = 0,
                    Prompt = () => $"Drover's Arms Hatch — hot meat pie & builder's tea (${FitnessRules.TeaSnackPrice}, +sprint boost)",
                    OnUse = () =>
                    {
                        var (ok, msg) = FitnessRules.BuyTeaOrPie(Sim.State, "The Drover's Arms");
                        Sfx.Play(ok ? "work.done" : "ui.click", pubNode.ToGlobal(new Vector3(0.2f, 1.1f, 3.65f)));
                        _pip.Say(msg);
                        SyncGearStats();
                    },
                };
                hatch.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.6f, 1.6f, 0.5f) } });
                pubNode.AddChild(hatch);
            }

            if (VillageLandmarks.Placed.TryGetValue("village.boatyard", out var yardNode))
            {
                var g1 = Props.Make("animal.seagull"); g1.Position = new Vector3(-4.2f, 0, 4.6f); g1.RotationDegrees = new Vector3(0, 35f, 0); yardNode.AddChild(g1);
                var g2 = Props.Make("animal.seagull"); g2.Position = new Vector3(4.8f, 0, 5.2f); g2.RotationDegrees = new Vector3(0, -45f, 0); yardNode.AddChild(g2);
                var boat = Props.Make("landmark.boats-moored"); boat.Position = new Vector3(-1.2f, 0, 6.8f); boat.RotationDegrees = new Vector3(0, 22f, 0); yardNode.AddChild(boat);
            }
        }

        // --- Wrenfold (Village Green, Wishing Well, Obelisk, Picnic, Sheep, FC Sponsor Hoarding) ---
        if (_planet.SiteById("wrenfold") is { } wf)
        {
            AddNoticeboard(wf, 8.0f, 14.0f, 180f, "board-wf", "Wrenfold Green");
            PlaceProp(wf, "prop.bus-shelter", -8.0f, 14.6f, 180f, solidSize: new Vector3(3.3f, 2.4f, 1.5f));
            PlaceProp(wf, "landmark.stone-well", 6.0f, -24.0f, 0f, solidSize: new Vector3(1.9f, 2.6f, 1.9f));
            PlaceProp(wf, "landmark.war-memorial", -4.5f, -24.0f, 0f, solidSize: new Vector3(2.2f, 4.5f, 2.2f));
            PlaceProp(wf, "prop.picnic-blanket", 11.5f, -21.0f, 24f);
            PlaceProp(wf, "animal.sheep", -36.0f, -24.0f, 15f);
            PlaceProp(wf, "prop.wheelbarrow", -26.0f, -23.0f, -20f);
            AddScenicBench(wf, 24.0f, 2.4f, 0f, "bench-wf", "Wrenfold Green");
            AddLooseCabinet(wf, -42.0f, 14.2f, 180f, "cab-wrenfold");
            AddWelcomeSign(wf, 44.0f, 14.0f, -90f, "WRENFOLD");
            RegisterInvestment("invest.wrenfold-fc",
                PlaceProp(wf, "landmark.fc-board", 19.0f, -27.0f, 0f));
        }

        // --- Eastgate (Mavis's Corner Bakery, Red Post Van, Parade) ---
        if (_planet.SiteById("eastgate") is { } eg)
        {
            AddBakery(eg, 20.0f, -9.0f, 0f, "Mavis's Bakery (Eastgate)");
            PlaceProp(eg, "vehicle.post-van", 34.0f, 2.2f, 90f, solidSize: new Vector3(1.8f, 1.7f, 3.8f));
            PlaceProp(eg, "prop.bus-shelter", 18.0f, 14.6f, 180f, solidSize: new Vector3(3.3f, 2.4f, 1.5f));
            PlaceProp(eg, "prop.postbox", 24.0f, 2.0f, 0f);
            AddNoticeboard(eg, 42.0f, 2.2f, 0f, "board-eg", "Eastgate Parade");
            AddScenicBench(eg, -48.0f, 14.0f, 180f, "bench-eg", "Eastgate High Street");
            AddLooseCabinet(eg, 46.0f, 14.2f, 180f, "cab-eastgate");
            AddWelcomeSign(eg, 50.0f, 2.0f, -90f, "EASTGATE");
        }

        // --- Highmoor ---
        if (_planet.SiteById("highmoor") is { } hm)
        {
            PlaceProp(hm, "prop.bus-shelter", -16.0f, 14.6f, 180f, solidSize: new Vector3(3.3f, 2.4f, 1.5f));
            PlaceProp(hm, "animal.sheep", -46.0f, -24.0f, -35f);
            PlaceProp(hm, "prop.picnic-blanket", 45.0f, -18.0f, -18f);
            AddScenicBench(hm, 48.0f, 2.2f, 0f, "bench-hm", "Highmoor Ridge & Valley");
            AddSalvageCrate(hm, -50.0f, 14.0f, 25f, "crate-highmoor");
            AddWelcomeSign(hm, 56.0f, 14.0f, -90f, "HIGHMOOR");
        }
    }

    // ============================================================================================
    // 4. MILLBROOK (Market Stalls, Fountain, Tea Van, Water Tower) & FARLAND (Lighthouse, Crane, Boats)
    // ============================================================================================
    private void BuildMillbrookAndFarland()
    {
        // --- Millbrook Market Town ---
        if (_planet.SiteById("millbrook") is { } mb)
        {
            PlaceProp(mb, "landmark.market-stall", -48.5f, -4.5f, 0f, solidSize: new Vector3(3.1f, 2.4f, 1.6f));
            PlaceProp(mb, "landmark.market-stall", -52.8f, -4.5f, 0f, solidSize: new Vector3(3.1f, 2.4f, 1.6f));
            PlaceProp(mb, "landmark.market-stall", -57.1f, -4.5f, 0f, solidSize: new Vector3(3.1f, 2.4f, 1.6f));
            PlaceProp(mb, "prop.fountain", -52.5f, -14.0f, 0f, solidSize: new Vector3(3.2f, 2.0f, 3.2f));
            PlaceProp(mb, "landmark.water-tower", -58.0f, -32.0f, 18f, solidSize: new Vector3(4.6f, 12f, 4.6f));
            PlaceProp(mb, "vehicle.bus-80s", -54.0f, 1.8f, 90f, solidSize: new Vector3(2.4f, 2.8f, 7.4f));
            AddBakery(mb, -58.0f, 24.0f, 180f, "Mavis's Bakery (Millbrook)");
            AddNewsKiosk(mb, -48.0f, 15.2f, 180f, "Millbrook Market");
            AddTeaVan(mb, 51.0f, -3.5f, 0f, "Betty's Tea & Pies (Millbrook)");
            PlaceProp(mb, "prop.bus-shelter", -10.0f, 14.6f, 180f, solidSize: new Vector3(3.3f, 2.4f, 1.5f));
            PlaceProp(mb, "prop.postbox", 10.0f, 2.2f, 0f);
            PlaceProp(mb, "prop.flower-planter", -33.5f, 2.2f, 0f);
            PlaceProp(mb, "prop.flower-planter", 30.0f, 2.2f, 0f);
            AddNoticeboard(mb, -29.5f, 14.2f, 180f, "board-mb", "Millbrook Market");
            AddSalvageCrate(mb, -52.0f, 14.0f, -15f, "crate-millbrook");
            AddWelcomeSign(mb, -46.0f, -32.0f, 35f, "MILLBROOK");
        }

        // --- Farland Island Harbour ---
        if (_planet.SiteById("farland") is { } fl)
        {
            var lh = PlaceProp(fl, "landmark.lighthouse", 4.5f, -25.0f, 0f, solidSize: new Vector3(4.8f, 14f, 4.8f));
            // Rotating golden lighthouse beacon at the top of the lantern room!
            var beamPivot = new Node3D { Name = "BeaconPivot", Position = new Vector3(0, 13.0f, 0) };
            beamPivot.AddChild(new SpotLight3D
            {
                Position = new Vector3(0, 0, 1.3f), RotationDegrees = new Vector3(-6, 180, 0),
                LightColor = new Color(1.0f, 0.88f, 0.45f), LightEnergy = 18f, SpotRange = 160f, SpotAngle = 22f, ShadowEnabled = false,
            });
            beamPivot.AddChild(new OmniLight3D { LightColor = new Color(1.0f, 0.85f, 0.40f), LightEnergy = 2.5f, OmniRange = 18f });
            lh.AddChild(beamPivot);
            _lighthouseBeam = beamPivot;

            PlaceProp(fl, "landmark.harbour-crane", -13.5f, -35.0f, 165f, solidSize: new Vector3(3.4f, 9f, 3.4f));
            PlaceProp(fl, "landmark.bridge-pier", 5.5f, -39.0f, 0f, solidSize: new Vector3(3.4f, 1.2f, 9.2f));
            PlaceProp(fl, "landmark.boats-moored", 14.0f, -33.0f, 18f);
            PlaceProp(fl, "landmark.boats-moored", 18.5f, -31.5f, -12f);
            PlaceProp(fl, "animal.seagull", -10.5f, -24.0f, 40f);
            PlaceProp(fl, "animal.seagull", 11.5f, -24.5f, -30f);
            PlaceProp(fl, "animal.seagull", 1.2f, -15.5f, 15f);
            PlaceProp(fl, "prop.fountain", 4.2f, -6.5f, 0f, solidSize: new Vector3(3.2f, 2.0f, 3.2f));
            AddNoticeboard(fl, 10.0f, 2.2f, 0f, "board-fl", "Farland Quay");
            AddScenicBench(fl, -10.5f, -11.0f, 180f, "bench-fl", "Farland Lighthouse & Harbour");
            AddLooseCabinet(fl, -30.0f, 14.2f, 180f, "cab-farland");
            AddSalvageCrate(fl, 32.0f, 14.0f, 22f, "crate-farland");
            AddWelcomeSign(fl, -10.0f, -48.0f, 0f, "FARLAND QUAY");
        }
    }

    // ============================================================================================
    // 5. COUNTRY ROAD MILESTONES & RINGING RED PHONE BOX
    // ============================================================================================
    private void BuildRoadMilestones()
    {
        float R = (float)_planet.RadiusM;
        foreach (var road in _planet.Roads)
        {
            if (road.Points.Count < 8) continue;
            // Place 1-2 granite milestones neatly along the road verge (5.5m off road centre)
            int[] picks = road.Points.Count > 20
                ? new[] { road.Points.Count / 3, (road.Points.Count * 2) / 3 }
                : new[] { road.Points.Count / 2 };
            foreach (int idx in picks)
            {
                if (idx <= 1 || idx >= road.Points.Count - 1) continue;
                var d = PlanetBuilder.ToGodot(road.Points[idx]).Normalized();
                var dNext = PlanetBuilder.ToGodot(road.Points[idx + 1]).Normalized();
                var fwd = (dNext - d * dNext.Dot(d)).Normalized();
                var right = fwd.Cross(d).Normalized();
                var vergeDir = (d * R + right * 5.6f).Normalized();
                float h = (float)_planet.Height(PlanetBuilder.ToSim(vergeDir));
                if (h < 0.8f) continue; // keep above beach/ocean
                var bx = (fwd - vergeDir * fwd.Dot(vergeDir)).Normalized();
                var basis = new Basis(bx, vergeDir, bx.Cross(vergeDir));
                var node = new Node3D { Name = $"Milestone_{road.Id}_{idx}", Transform = new Transform3D(basis, vergeDir * (R + h)) };
                node.AddChild(Props.Make("prop.milestone"));
                _worldPackRoot!.AddChild(node);
            }
        }
    }

    private void WirePhoneBoxInteraction()
    {
        if (_town.PhoneBoxHost is not { } host) return;
        var inter = new Interactable
        {
            Name = "PhoneBoxInteract", Position = new Vector3(0, 1.25f, 0),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => StreetLifeRules.IsPhoneBoxRinging(Sim.State)
                ? "Answer the ringing red phone box (coin return / local tip!)"
                : "Red phone box — check the coin return chute",
            AltPrompt = () => "Dial your home answering machine remotely (check enquiries & crew status)",
            CanUse = () => Sim.State.ActIndex <= 3,
            OnUse = () =>
            {
                var (ok, msg) = StreetLifeRules.AnswerPhoneBox(Sim.State);
                Sfx.Play(ok ? "kit.pickup" : "ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                _pip.Say(msg);
                SyncGearStats();
            },
            OnAlt = () => CheckMachineRemotely("Red Phone Box"),
        };
        inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.15f, 2.4f, 1.15f) } });
        host.AddChild(inter);
    }

    // ============================================================================================
    // HELPERS FOR INTERACTIVE WORLD PROPS
    // ============================================================================================
    private Node3D PlaceProp(Site site, string propId, float east, float south, float yawDeg, Vector3? solidSize = null)
    {
        var node = new Node3D { Name = $"{propId.Replace('.', '_')}_{(int)east}_{(int)south}", Transform = TownBuilder.Place(_planet, site, east, south, yawDeg) };
        node.AddChild(Props.Make(propId));
        if (solidSize is { } sz)
        {
            var sb = new StaticBody3D();
            sb.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = sz }, Position = new Vector3(0, sz.Y / 2, 0) });
            node.AddChild(sb);
        }
        _worldPackRoot!.AddChild(node);
        return node;
    }

    private void RegisterInvestment(string investId, Node3D node)
    {
        if (!_investNodes.TryGetValue(investId, out var list)) _investNodes[investId] = list = new();
        list.Add(node);
    }

    private void AddTeaVan(Site site, float east, float south, float yawDeg, string vendorName)
    {
        var host = PlaceProp(site, "vehicle.tea-van", east, south, yawDeg, solidSize: new Vector3(4.3f, 2.4f, 2.0f));
        var hatch = new Interactable
        {
            Name = "TeaVanHatch", Position = new Vector3(-0.2f, 1.3f, 1.25f),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => FitnessRules.HasSnackToday(Sim.State)
                ? $"{vendorName} — grab another hot pie & tea (${FitnessRules.TeaSnackPrice})"
                : $"{vendorName} — hot meat pie & builder's tea (${FitnessRules.TeaSnackPrice}, +sprint & energy today!)",
            OnUse = () =>
            {
                var (ok, msg) = FitnessRules.BuyTeaOrPie(Sim.State, vendorName);
                Sfx.Play(ok ? "work.done" : "ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                _pip.Say(msg);
                SyncGearStats();
            },
        };
        hatch.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.8f, 1.8f, 0.7f) } });
        host.AddChild(hatch);
    }

    private void AddNoticeboard(Site site, float east, float south, float yawDeg, string boardId, string placeName)
    {
        var host = PlaceProp(site, "prop.noticeboard", east, south, yawDeg);
        var inter = new Interactable
        {
            Name = $"Notice_{boardId}", Position = new Vector3(0, 1.35f, 0.1f),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () =>
            {
                if (!StoryGuideRules.IsWorldFeatureUnlocked(Sim.State, _content, WorldFeature.Noticeboards))
                    return StoryGuideRules.LockedWorldNote(WorldFeature.Noticeboards);
                if (!StoryGuideRules.IsWorldFeatureUnlocked(Sim.State, _content, WorldFeature.CivicInvestments))
                    return $"{placeName} Community Noticeboard — read local news (Civic Fund opens in Act 1)";
                var pick = TownInvestRules.CurrentPick(Sim.State);
                return pick is null
                    ? $"{placeName} Community Noticeboard — read local news (all civic projects funded!)"
                    : $"{placeName} Noticeboard — read news & browse civic fund: {pick.Name} (${pick.Price})";
            },
            AltPrompt = () =>
            {
                if (!StoryGuideRules.IsWorldFeatureUnlocked(Sim.State, _content, WorldFeature.CivicInvestments)) return null;
                var pick = TownInvestRules.CurrentPick(Sim.State);
                return pick is null ? null : $"Fund {pick.Name} (${pick.Price})";
            },
            OnUse = () =>
            {
                if (!StoryGuideRules.IsWorldFeatureUnlocked(Sim.State, _content, WorldFeature.Noticeboards))
                {
                    Sfx.Play("ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                    _pip.Say(StoryGuideRules.LockedWorldNote(WorldFeature.Noticeboards));
                    return;
                }
                Sfx.Play("ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                var next = TownInvestRules.CyclePick(Sim.State);
                string tip = StreetLifeRules.ReadNoticeboard(Sim.State, boardId, placeName);
                bool civicOpen = StoryGuideRules.IsWorldFeatureUnlocked(Sim.State, _content, WorldFeature.CivicInvestments);
                string fund = (!civicOpen || next is null) ? "" : $" | Civic Fund [R]: {next.Name} (${next.Price} at {next.Where})";
                _pip.Say(tip + fund);
            },
            OnAlt = () =>
            {
                var pick = TownInvestRules.CurrentPick(Sim.State);
                if (pick is null) return;
                var (ok, msg) = TownInvestRules.Fund(Sim.State, pick.Id);
                Sfx.Play(ok ? "work.done" : "ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                _pip.Say(msg);
                SyncGearStats();
                SyncWorldPack();
            },
        };
        inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.6f, 1.8f, 0.45f) } });
        host.AddChild(inter);
    }

    private void AddSprintPost(Site site, float east, float south, float yawDeg, bool isStart)
    {
        var host = PlaceProp(site, "prop.sprint-post", east, south, yawDeg);
        var inter = new Interactable
        {
            Name = isStart ? "SprintStart" : "SprintFinish", Position = new Vector3(0, 1.1f, 0),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => isStart
                ? (_sprintActive ? $"Local Mile running ({_sprintElapsed:0.0}s) — sprint to the East Main St post!" : $"Ring start bell: Local Mile Sprint (beat Lenny's {FitnessRules.LennysRecordSec:0.0}s!)")
                : (_sprintActive ? $"RING FINISH BELL ({_sprintElapsed:0.0}s)!" : "Local Mile Finish Post — ring the start post west of HQ to begin"),
            OnUse = () =>
            {
                Sfx.Play("phone.ring", host.GlobalPosition + host.GlobalBasis.Y, db: -4, pitch: isStart ? 1.45f : 1.75f);
                if (isStart)
                {
                    _sprintActive = true;
                    _sprintElapsed = 0f;
                    _pip.Say($"DING! Local Mile started — sprint east down Main Street to the finish post outside Dunn's! (Beat {FitnessRules.LennysRecordSec:0.0}s)");
                }
                else if (_sprintActive)
                {
                    _sprintActive = false;
                    var (_, _, msg) = FitnessRules.RecordLocalMile(Sim.State, _sprintElapsed);
                    _pip.Say(msg);
                    SyncGearStats();
                    SyncWorldPack();
                }
                else
                {
                    _pip.Say("Local Mile finish bell — ring the matching yellow post west of your room to start the clock!");
                }
            },
        };
        inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.75f, 2.0f, 0.75f) } });
        host.AddChild(inter);
    }

    private void AddSalvageCrate(Site site, float east, float south, float yawDeg, string crateId)
    {
        var host = new Node3D { Name = $"Crate_{crateId}", Transform = TownBuilder.Place(_planet, site, east, south, yawDeg) };
        var inter = new Interactable
        {
            Name = crateId, Position = Vector3.Zero,
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => "Collect roadside telecom salvage crate (spare copper & handsets)",
            CanUse = () => !Sim.State.StreetLife.CollectedCrates.Contains(crateId),
            OnUse = () =>
            {
                var (ok, msg) = StreetLifeRules.CollectSalvageCrate(Sim.State, crateId);
                if (ok) { Sfx.Play("kit.pickup", host.GlobalPosition); _pip.Say(msg); SyncGearWorld(); SyncWorldPack(); }
            },
        };
        inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.9f, 0.65f, 0.7f) }, Position = new Vector3(0, 0.32f, 0) });
        inter.AddChild(Props.Make("prop.salvage-crate"));
        host.AddChild(inter);
        _worldPackRoot!.AddChild(host);
        _salvageCrates[crateId] = inter;
    }

    private void AddLooseCabinet(Site site, float east, float south, float yawDeg, string cabId)
    {
        var host = new Node3D { Name = $"LooseCab_{cabId}", Transform = TownBuilder.Place(_planet, site, east, south, yawDeg) };
        var vis = Props.Make("prop.loose-cab");
        var door = FindByName(vis, "door-ajar") ?? vis;
        var inter = new Interactable
        {
            Name = cabId, Position = Vector3.Zero,
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => Sim.State.StreetLife.LatchedCabinets.Contains(cabId)
                ? "Street junction cabinet — latched tight & weatherproof"
                : "Latch loose street cabinet door & tidy cone (+$6 council tidy, +Grip)",
            CanUse = () => !Sim.State.StreetLife.LatchedCabinets.Contains(cabId),
            HoldSeconds = () => 1.1f,
            OnUse = () =>
            {
                var (ok, msg) = StreetLifeRules.LatchLooseCabinet(Sim.State, cabId);
                if (ok) { Sfx.Play("work.done", host.GlobalPosition); _pip.Say(msg); SyncGearStats(); SyncWorldPack(); }
            },
        };
        inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.2f, 1.4f, 0.9f) }, Position = new Vector3(0, 0.7f, 0) });
        inter.AddChild(vis);
        host.AddChild(inter);
        _worldPackRoot!.AddChild(host);
        _looseCabs[cabId] = (inter, door);
    }

    private void AddScenicBench(Site site, float east, float south, float yawDeg, string benchId, string viewName)
    {
        var host = PlaceProp(site, "prop.park-bench", east, south, yawDeg);
        var inter = new Interactable
        {
            Name = benchId, Position = new Vector3(0, 0.55f, 0),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => $"Catch your breath on the bench overlooking {viewName} (+Cardio & refreshed)",
            HoldSeconds = () => 1.0f,
            OnUse = () =>
            {
                var (_, msg) = StreetLifeRules.RestAtBench(Sim.State, benchId, viewName);
                Sfx.Play("ui.click", host.GlobalPosition + host.GlobalBasis.Y, db: -6);
                _pip.Say(msg);
                SyncGearStats();
            },
        };
        inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.8f, 1.0f, 0.7f) } });
        host.AddChild(inter);
    }

    private void AddWelcomeSign(Site site, float east, float south, float yawDeg, string title)
    {
        var host = PlaceProp(site, "prop.town-sign", east, south, yawDeg);
        host.AddChild(new Label3D
        {
            Text = $"WELCOME TO\n{title}", Position = new Vector3(0, 1.52f, 0.085f), FontSize = 42, PixelSize = 0.0028f,
            Modulate = new Color(0.96f, 0.95f, 0.88f), OutlineSize = 0, HorizontalAlignment = HorizontalAlignment.Center,
        });
    }

    private void AddBakery(Site site, float east, float south, float yawDeg, string bakeryName)
    {
        var host = PlaceProp(site, "landmark.bakery", east, south, yawDeg, solidSize: new Vector3(7.6f, 4.2f, 6.2f));
        host.AddChild(new LowPoly().Box(new Vector3(0, 0.025f, 5.2f), new Vector3(8.0f, 0.05f, 4.2f), new Color(0.66f, 0.65f, 0.62f)).Instance("BakeryApron").MadeOf("concrete"));
        var door = new Interactable
        {
            Name = "BakeryCounter", Position = new Vector3(0, 1.3f, 3.4f),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => $"{bakeryName} — fresh sausage roll & loaf (${FitnessRules.TeaSnackPrice}, +sprint & energy today!)",
            OnUse = () =>
            {
                var (ok, msg) = FitnessRules.BuyTeaOrPie(Sim.State, bakeryName);
                Sfx.Play(ok ? "work.done" : "ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                _pip.Say(msg);
                SyncGearStats();
            },
        };
        door.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4.5f, 2.2f, 0.6f) } });
        host.AddChild(door);
    }

    private void AddNewsKiosk(Site site, float east, float south, float yawDeg, string area)
    {
        var host = PlaceProp(site, "prop.street-kiosk", east, south, yawDeg, solidSize: new Vector3(2.6f, 2.5f, 1.9f));
        var inter = new Interactable
        {
            Name = "ChronicleKiosk", Position = new Vector3(0, 1.25f, 1.15f),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => $"Chronicle News ({area}) — read today's headline",
            OnUse = () =>
            {
                var s = Sim.State;
                Sfx.Play("ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                _pip.Say($"HALDEN CHRONICLE ({s.WorldYear}): \"Local firm TELO reaches {s.TotalSubscribers} lines across the valley — Route 42 bus still five minutes late.\"");
            },
        };
        inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.4f, 1.8f, 0.6f) } });
        host.AddChild(inter);
    }

    private void AddStreetCat(Site site, float east, float south, float yawDeg)
    {
        var host = PlaceProp(site, "animal.cat-street", east, south, yawDeg);
        var inter = new Interactable
        {
            Name = "StreetTuxedoCat", Position = new Vector3(0, 1.0f, 0),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => "Pat the tuxedo cat perched on the garden pillar",
            OnUse = () =>
            {
                Sfx.Play("ui.click", host.GlobalPosition + host.GlobalBasis.Y, db: -5, pitch: 0.78f);
                _pip.Say("The tuxedo cat blinks regally down Main Street and accepts a chin scratch.");
            },
        };
        inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.65f, 1.4f, 0.65f) } });
        host.AddChild(inter);
    }

    // ============================================================================================
    // LIVE SYNC & PER-FRAME ANIMATIONS
    // ============================================================================================
    private void SyncWorldPack()
    {
        var s = Sim.State;
        if (_gymChalkLabel is not null) _gymChalkLabel.Text = FitnessRules.ChalkboardSummary(s);
        if (_hqTrophyProp is not null) _hqTrophyProp.Visible = FitnessRules.BeatLenny(s);

        string sig = $"{s.TownInvest.Owned.Count}|{s.StreetLife.CollectedCrates.Count}|{s.StreetLife.LatchedCabinets.Count}|{FitnessRules.TotalXp(s)}|{s.Fitness.MembershipOwned}";
        if (sig == _worldPackSig) return;
        _worldPackSig = sig;

        foreach (var (id, nodes) in _investNodes)
        {
            bool owned = TownInvestRules.Has(s, id);
            foreach (var n in nodes)
            {
                n.Visible = owned;
                foreach (var child in n.GetChildren())
                    if (child is StaticBody3D sb)
                        foreach (var sh in sb.GetChildren())
                            if (sh is CollisionShape3D cs) cs.Disabled = !owned;
            }
        }

        foreach (var (cid, inter) in _salvageCrates)
        {
            bool remaining = !s.StreetLife.CollectedCrates.Contains(cid);
            inter.Visible = remaining;
            inter.CollisionLayer = remaining ? 2u : 0u;
        }

        foreach (var (cabId, (_, door)) in _looseCabs)
        {
            bool latched = s.StreetLife.LatchedCabinets.Contains(cabId);
            if (IsInstanceValid(door)) door.RotationDegrees = latched ? new Vector3(0, 38f, 0) : Vector3.Zero;
        }
    }

    /// <summary>Animate spinning windmill sails, sweeping lighthouse beam, wagging Barnaby tail, swaying punchbag & ringing phone box.</summary>
    private void TickWorldPack(float dt)
    {
        if (_windmillSails is not null && IsInstanceValid(_windmillSails))
            _windmillSails.RotateZ(dt * 0.55f);

        if (_lighthouseBeam is not null && IsInstanceValid(_lighthouseBeam))
            _lighthouseBeam.RotateY(dt * 0.85f);

        float t = (float)Time.GetTicksMsec() * 0.001f;
        if (_mastBeaconLight is not null && IsInstanceValid(_mastBeaconLight))
            _mastBeaconLight.LightEnergy = Mathf.Sin(t * 3.2f) > 0.2f ? 4.0f : 0.2f;
        if (_dogExcited > 0f) _dogExcited = Mathf.Max(0f, _dogExcited - dt);
        float wagRate = _dogExcited > 0f ? 14f : 6.5f;
        float wagAmp = _dogExcited > 0f ? 32f : 16f;
        foreach (var tail in _dogTails)
            if (IsInstanceValid(tail))
                tail.RotationDegrees = new Vector3(-46f, Mathf.Sin(t * wagRate) * wagAmp, 0f);

        if (_punchbagSwing > 0.01f && _punchbagVisual is not null && IsInstanceValid(_punchbagVisual))
        {
            _punchbagSwing = Mathf.Max(0f, _punchbagSwing - dt * 0.7f);
            _punchbagVisual.RotationDegrees = new Vector3(Mathf.Sin(t * 10f) * 14f * _punchbagSwing, 0, 0);
        }

        // Subtle periodic ring from Main Street red phone box when player walks within 22 m
        if (_town.PhoneBoxHost is not null && StreetLifeRules.IsPhoneBoxRinging(Sim.State))
        {
            _phoneBoxRingTimer -= dt;
            if (_phoneBoxRingTimer <= 0f)
            {
                _phoneBoxRingTimer = 7.5f;
                var pos = _town.PhoneBoxHost.GlobalPosition;
                if (_player.GlobalPosition.DistanceTo(pos) < 22f)
                    Sfx.Play("phone.ring", pos + _town.PhoneBoxHost.GlobalBasis.Y * 1.4f, db: -8, pitch: 1.05f);
            }
        }
    }

    private static Node3D? FindByName(Node root, string exact)
    {
        if (root.Name == exact && root is Node3D n3) return n3;
        foreach (var c in root.GetChildren())
            if (FindByName(c, exact) is { } found) return found;
        return null;
    }

    /// <summary>--shots=world showcase: Ironworks Gym, Main Street + Clock Tower + Tea Van + Bandstand + Billboard, Kettle Cross Pub & Barnaby, Hollow Farm Windmill + Tractor, Millbrook Market, and Farland Lighthouse & Harbour.</summary>
    private async Task WorldPackShots(string path, Camera3D cam)
    {
        var s = Sim.State;
        s.ActIndex = Math.Max(s.ActIndex, 3);
        s.Cash += 10000;
        // Unlock all civic investments + sample fitness stats so the world showcase shows everything alive!
        FitnessRules.BuyMembership(s);
        FitnessRules.DoSet(s, WorkoutStation.Barbell);
        FitnessRules.DoSet(s, WorkoutStation.Treadmill);
        FitnessRules.RecordLocalMile(s, 24.6f);
        foreach (var inv in TownInvestRules.Catalog) TownInvestRules.Fund(s, inv.Id);
        SyncGearWorld();
        SyncWorldPack();

        cam.Current = true;
        async Task Take(string tag, Vector3 from, Vector3 to)
        {
            cam.GlobalPosition = from;
            cam.LookAt(to, from.Normalized());
            await Frames(4);
            string file = path.Replace(".png", tag + ".png");
            GetViewport().GetTexture().GetImage().SavePng(file);
            GD.Print($"SHOT {file}");
        }

        // 1. Ironworks Gym exterior on Main Street (across from Sol's / Dunn's)
        await Take("-world-gym-ext",
            TownBuilder.Place(_planet, _planet.Town, 70.0f, 16.5f, 0, 3.2f).Origin,
            TownBuilder.Place(_planet, _planet.Town, 78.0f, 33.0f, 0, 2.6f).Origin);

        // 2. Ironworks Gym walkable interior (barbell, treadmill, pullup, plyo, chalkboard, boombox, lockers)
        if (_gymHost is not null)
            await Take("-world-gym-in",
                _gymHost.ToGlobal(new Vector3(0.4f, 1.85f, 3.3f)),
                _gymHost.ToGlobal(new Vector3(-0.3f, 1.45f, -3.2f)));

        // 3. Main Street West Plaza: Clock Tower, Betty's Tea & Pie Van, Park Bandstand & TELO Billboard
        await Take("-world-mainst-plaza",
            TownBuilder.Place(_planet, _planet.Town, -56.0f, 17.0f, 0, 4.8f).Origin,
            TownBuilder.Place(_planet, _planet.Town, -78.0f, 10.0f, 0, 3.0f).Origin);

        // 4. Hollow Farm Countryside: Windmill, Vintage Red Tractor & Rolled Hay Bales
        if (_planet.SiteById("farm-hollow") is { } farm)
            await Take("-world-farm",
                TownBuilder.Place(_planet, farm, 16.0f, 24.0f, 0, 6.5f).Origin,
                TownBuilder.Place(_planet, farm, -8.0f, -6.0f, 0, 3.2f).Origin);

        // 5. Kettle Cross Drover's Arms Pub: Beer-Garden Umbrella Tables & Barnaby the Pub Dog
        if (VillageLandmarks.Placed.TryGetValue("village.pub", out var pubNode))
            await Take("-world-pub-dog",
                pubNode.ToGlobal(new Vector3(0.8f, 2.6f, 12.2f)),
                pubNode.ToGlobal(new Vector3(0.5f, 1.2f, 3.6f)));

        // 6. Millbrook Market Square: Striped Market Stalls, Stone Fountain & Water Tower
        if (_planet.SiteById("millbrook") is { } mb)
            await Take("-world-millbrook",
                TownBuilder.Place(_planet, mb, -32.0f, 12.0f, 0, 4.6f).Origin,
                TownBuilder.Place(_planet, mb, -53.0f, -12.0f, 0, 3.0f).Origin);

        // 7. Farland Island Harbour: Red-and-White Lighthouse, Dockside Crane, Fishing Pier, Moored Boats & Seagulls
        if (_planet.SiteById("farland") is { } fl)
            await Take("-world-farland",
                TownBuilder.Place(_planet, fl, 16.0f, 0.0f, 0, 7.2f).Origin,
                TownBuilder.Place(_planet, fl, 2.0f, -26.0f, 0, 5.2f).Origin);

        // 8. Church Lane Civic Corner: Sandstone Town Hall, 18m Broadcast Radio Mast & Electric Milk Float
        await Take("-world-townhall",
            TownBuilder.Place(_planet, _planet.Town, -82.0f, -34.0f, 0, 5.2f).Origin,
            TownBuilder.Place(_planet, _planet.Town, -104.0f, -58.0f, 0, 4.2f).Origin);

        // 9. Wrenfold Village Green: Wishing Well, Stone Obelisk, Gingham Picnic Blanket & Wrenfold FC Sponsor Board
        if (_planet.SiteById("wrenfold") is { } wf)
            await Take("-world-wrenfold",
                TownBuilder.Place(_planet, wf, 6.0f, -15.5f, 0, 4.8f).Origin,
                TownBuilder.Place(_planet, wf, 6.0f, -28.0f, 0, 1.8f).Origin);
    }
}
