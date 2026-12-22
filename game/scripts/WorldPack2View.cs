using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Planet;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// WORLD-PACK2 in-world wiring (Pack 5 Fleet & Civic + Pack 6 Wilderness & Wildlife):
/// - Alf's Corner Garage & MOT Bay ($15 van tune-up + 4x4 Hill Rig + Cherry-Picker Bucket Truck)
/// - The Rex Art-Deco Cinema (Millbrook), The Golden Cod Fish & Chips (Farland), Carnegie Public Library (Church Lane)
/// - Coastal Quays (TELO Harbour Motor Launch instant channel crossings, Boathouse, Pastel Beach Huts, Crab Pots, bobbing Bell Buoy)
/// - Countryside Wonders & Exploration (Ancient Standing Stone Circle, Ruined Stone Watchtower, Woodland Campsite with flickering fire,
///   Valley Signal Box, Spinning Farm Wind-Pump, Apple Orchard Cider Shed, Roadside Rest Shelter, Brass Lookout Telescopes)
/// - Living Wildlife & Village Charm (Chestnut Horses, Woodland Red Stags, Pond Mallard Ducks, Town Fox, Village Fete Tent, Park Gate & Bunting).
/// 100% grounded in-world under the crosshair — zero floating UI (D51/IW3).
/// </summary>
public partial class GameRoot
{
    private Node3D? _windPumpRotor;
    private readonly List<(Node3D Node, float BaseY, float Phase)> _bobbingBuoys = new();
    private OmniLight3D? _campfireLight;
    private Node3D? _hillRigNode, _bucketTruckNode;

    /// <summary>Build all WORLD-PACK2 landmarks, specialist fleet vehicles, countryside wonders & wildlife.</summary>
    private void BuildWorldPack2()
    {
        if (_worldPackRoot is null) return;
        _bobbingBuoys.Clear();

        BuildTownCivicAndFleet();
        BuildMillbrookAndFarlandPack2();
        BuildVillagesAndWilderness();
        BuildRoadsideRestShelter();
    }

    private void BuildTownCivicAndFleet()
    {
        var town = _planet.Town;

        // 1. Alf's Corner Garage & MOT Bay (Main Street East South, E = 114, S = 34, facing North)
        var garage = PlaceProp(town, "landmark.garage", 114.0f, 34.0f, 180f, solidSize: new Vector3(10.0f, 4.4f, 7.0f));
        garage.AddChild(new LowPoly().Box(new Vector3(0, 0.025f, 6.2f), new Vector3(11.4f, 0.05f, 6.4f), new Color(0.64f, 0.63f, 0.60f)).Instance("GarageApron").MadeOf("concrete"));
        garage.AddChild(new OmniLight3D { Position = new Vector3(-2.3f, 2.8f, 0.5f), LightColor = new Color(1.0f, 0.90f, 0.72f), LightEnergy = 1.4f, OmniRange = 9f });
        var garageInter = new Interactable
        {
            Name = "AlfsGarageService", Position = new Vector3(-1.2f, 1.3f, 3.8f),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => ExploreRules.HasTuneUpToday(Sim.State)
                ? "Alf's Garage & MOT — van tuned up today (+18% speed & full tank!)"
                : $"Alf's Garage & MOT — Full Van Tune-Up & Brim Tank (${ExploreRules.TuneUpPrice}, +18% speed today!)",
            AltPrompt = () => !ExploreRules.HasFleet(Sim.State, "fleet.hillrig")
                ? "Commission 4x4 Telco Hill Rig ($280 — +22% off-road & 48° hill climb)"
                : null,
            HoldSeconds = () => 1.4f,
            OnUse = () =>
            {
                var (isNew, wMsg) = ExploreRules.Discover(Sim.State, "wonder.garage");
                var (ok, msg) = ExploreRules.GarageTuneUp(Sim.State);
                var p = garage.GlobalPosition + garage.GlobalBasis.Y * 1.4f;
                Sfx.Play(ok ? "build.complete.pop" : "ui.click", p);
                if (ok)
                {
                    Juice.Sparks(p, garage.GlobalBasis.Y, 16, new Color(1.0f, 0.86f, 0.32f), big: true);
                    Juice.RingPulse(p, new Color(0.28f, 0.94f, 0.72f), 2.2f, 0.55f, garage.GlobalBasis.Y);
                    Juice.DustPuff(p, 1.1f, 4);
                }
                _pip.Say(isNew ? $"{wMsg} | {msg}" : msg);
                SyncGearStats();
            },
            OnAlt = () =>
            {
                var (ok, msg) = ExploreRules.BuyFleet(Sim.State, "fleet.hillrig");
                Sfx.Play(ok ? "work.done" : "ui.click", garage.GlobalPosition + garage.GlobalBasis.Y);
                _pip.Say(msg);
                SyncGearStats();
            },
        };
        garageInter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(5.2f, 2.5f, 0.8f) } });
        garage.AddChild(garageInter);

        // 2. 4x4 Telco Hill Rig parked proudly on Alf's Garage forecourt
        _hillRigNode = PlaceProp(town, "vehicle.hill-rig", 120.5f, 26.2f, 145f, solidSize: new Vector3(2.1f, 2.3f, 4.4f));
        var hillInter = new Interactable
        {
            Name = "HillRig4x4", Position = new Vector3(0, 1.1f, 0),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => ExploreRules.HasFleet(Sim.State, "fleet.hillrig")
                ? "Your 4x4 Telco Hill Rig — active (+22% off-road speed & steep mountain grip)"
                : "Commission 4x4 Telco Hill Rig ($280, Act 1+ — +22% off-road speed & 48° hill climb)",
            OnUse = () =>
            {
                if (ExploreRules.HasFleet(Sim.State, "fleet.hillrig"))
                {
                    Sfx.Play("ui.click", _hillRigNode.GlobalPosition);
                    _pip.Say("4x4 Telco Hill Rig: muddy tyres, roof spotlights & tow winch ready for Highmoor and mountain masts.");
                    return;
                }
                var (ok, msg) = ExploreRules.BuyFleet(Sim.State, "fleet.hillrig");
                Sfx.Play(ok ? "work.done" : "ui.click", _hillRigNode.GlobalPosition);
                _pip.Say(msg);
                SyncGearStats();
            },
        };
        hillInter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.3f, 2.4f, 4.6f) } });
        _hillRigNode.AddChild(hillInter);

        // 3. TELO Cherry-Picker Bucket Truck parked beside Gorse's Yard / Depot
        _bucketTruckNode = PlaceProp(town, "vehicle.bucket-truck", 91.5f, 44.5f, 180f, solidSize: new Vector3(2.3f, 3.4f, 5.6f));
        var bucketInter = new Interactable
        {
            Name = "BucketTruck", Position = new Vector3(0, 1.5f, 0),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => ExploreRules.HasFleet(Sim.State, "fleet.buckettruck")
                ? "Your TELO Cherry-Picker Bucket Truck — active (-18% overhead/work hold times)"
                : "Commission TELO Cherry-Picker Bucket Truck ($360, Act 2+ — permanently 18% faster holds)",
            OnUse = () =>
            {
                if (ExploreRules.HasFleet(Sim.State, "fleet.buckettruck"))
                {
                    Sfx.Play("ui.click", _bucketTruckNode.GlobalPosition);
                    _pip.Say("TELO Cherry-Picker Bucket Truck: hydraulic boom checked and oiled — makes short work of poles and dishes.");
                    return;
                }
                var (ok, msg) = ExploreRules.BuyFleet(Sim.State, "fleet.buckettruck");
                Sfx.Play(ok ? "work.done" : "ui.click", _bucketTruckNode.GlobalPosition);
                _pip.Say(msg);
                SyncGearStats();
            },
        };
        bucketInter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.5f, 3.2f, 5.8f) } });
        _bucketTruckNode.AddChild(bucketInter);

        // 4. Carnegie Public Library directly across Church Lane from Town Hall
        var lib = PlaceProp(town, "landmark.library", -98.0f, -24.0f, 180f, solidSize: new Vector3(10.0f, 4.8f, 7.0f));
        lib.AddChild(new LowPoly().Box(new Vector3(0, 0.025f, 5.6f), new Vector3(10.4f, 0.05f, 4.6f), new Color(0.66f, 0.65f, 0.62f)).Instance("LibPlaza").MadeOf("concrete"));
        var libInter = new Interactable
        {
            Name = "CarnegieLibrary", Position = new Vector3(0, 1.5f, 3.8f),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => Sim.State.Explore.LibraryDay == Sim.State.Day
                ? "Carnegie Public Library — telecom handbook studied today"
                : "Carnegie Public Library — study 1979 Line Plant Handbook (+5 Grip XP today)",
            HoldSeconds = () => 1.2f,
            OnUse = () =>
            {
                var (ok, msg) = ExploreRules.ReadLibraryManual(Sim.State);
                Sfx.Play(ok ? "work.done" : "ui.click", lib.GlobalPosition + lib.GlobalBasis.Y);
                _pip.Say(msg);
                SyncGearStats();
                SyncWorldPack();
            },
        };
        libInter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(3.4f, 2.6f, 0.8f) } });
        lib.AddChild(libInter);

        // 5. Valley Junction Railway Signal Box on the southern edge of Flats Lane
        var sigBox = PlaceProp(town, "landmark.signal-box", -64.0f, 52.0f, 0f, solidSize: new Vector3(5.6f, 4.8f, 4.0f));
        AddWonderPlaque(sigBox, "wonder.signal-box", "Inspect Valley Junction Signal Box", new Vector3(0, 1.4f, 2.2f));

        // 6. Town Park Archway Gate ("TOWN PARK") + Festive Overhead Bunting in West Pocket Park
        PlaceProp(town, "prop.park-gate", -75.0f, 1.8f, 0f);
        PlaceProp(town, "prop.bunting-arch", -75.0f, -1.6f, 0f);

        // 7. Cheeky Red Town Fox peeking near Church Lane east hedge
        var fox = PlaceProp(town, "animal.fox", 88.0f, -44.0f, -125f);
        var foxInter = new Interactable
        {
            Name = "TownFox", Position = new Vector3(0, 0.45f, 0),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => "Watch the red town fox by the Church Lane hedge",
            OnUse = () =>
            {
                Sfx.Play("ui.click", fox.GlobalPosition, db: -6, pitch: 1.5f);
                _pip.Say("The red fox tilts an ear at your tool belt, flicks its white-tipped brush, and keeps watch over Church Lane.");
            },
        };
        foxInter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.8f, 0.9f, 1.4f) } });
        fox.AddChild(foxInter);
    }

    private void BuildMillbrookAndFarlandPack2()
    {
        // --- Millbrook: The Rex Art-Deco Cinema, Woodland Campsite & Red Stag ---
        if (_planet.SiteById("millbrook") is { } mb)
        {
            var rex = PlaceProp(mb, "landmark.cinema", 65.0f, -9.5f, 0f, solidSize: new Vector3(12.0f, 6.5f, 9.0f));
            rex.AddChild(new LowPoly().Box(new Vector3(0, 0.025f, 7.2f), new Vector3(12.6f, 0.05f, 5.4f), new Color(0.66f, 0.65f, 0.62f)).Instance("RexPlaza").MadeOf("concrete"));
            rex.AddChild(new OmniLight3D { Position = new Vector3(0, 3.3f, 6.2f), LightColor = new Color(1.0f, 0.86f, 0.45f), LightEnergy = 2.4f, OmniRange = 12f });
            var rexInter = new Interactable
            {
                Name = "TheRexCinema", Position = new Vector3(0, 1.6f, 5.2f),
                CollisionLayer = 2, CollisionMask = 0,
                Prompt = () => ExploreRules.HasCinemaToday(Sim.State)
                    ? "The Rex Cinema — caught 'Electric Dreams' today!"
                    : $"The Rex Cinema — catch 'Electric Dreams' (${ExploreRules.CinemaPrice}, Morning Pump & town mood!)",
                OnUse = () =>
                {
                    ExploreRules.Discover(Sim.State, "wonder.cinema");
                    var (ok, msg) = ExploreRules.WatchCinema(Sim.State);
                    Sfx.Play(ok ? "work.done" : "ui.click", rex.GlobalPosition + rex.GlobalBasis.Y);
                    _pip.Say(msg);
                    SyncGearStats();
                },
            };
            rexInter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4.5f, 2.8f, 1.0f) } });
            rex.AddChild(rexInter);

            // Pinewood 1980s Woodland Campsite + crackling campfire light + Woodland Stag
            var camp = PlaceProp(mb, "landmark.campsite", -76.0f, -24.0f, 35f);
            _campfireLight = new OmniLight3D { Position = new Vector3(0, 0.65f, 0.8f), LightColor = new Color(1.0f, 0.52f, 0.14f), LightEnergy = 2.2f, OmniRange = 11f };
            camp.AddChild(_campfireLight);
            AddWonderPlaque(camp, "wonder.campsite", "Warm your hands by the Pinewood 1980s Campsite", new Vector3(0, 0.6f, 0.8f));

            PlaceProp(mb, "animal.deer", -84.0f, -14.0f, 65f);
        }

        // --- Farland: The Golden Cod Fish & Chips + Harbour Brass Lookout Telescope ---
        if (_planet.SiteById("farland") is { } fl)
        {
            var chippy = PlaceProp(fl, "landmark.chippy", -23.0f, -31.5f, 90f, solidSize: new Vector3(7.5f, 4.0f, 6.0f));
            chippy.AddChild(new LowPoly().Box(new Vector3(0, 0.025f, 5.2f), new Vector3(8.0f, 0.05f, 4.4f), new Color(0.66f, 0.65f, 0.62f)).Instance("ChippyApron").MadeOf("concrete"));
            var chipInter = new Interactable
            {
                Name = "GoldenCodChippy", Position = new Vector3(0, 1.4f, 3.4f),
                CollisionLayer = 2, CollisionMask = 0,
                Prompt = () => $"The Golden Cod — piping hot Fish & Chips (${FitnessRules.TeaSnackPrice}, +sprint & energy!)",
                OnUse = () =>
                {
                    ExploreRules.Discover(Sim.State, "wonder.chippy");
                    var (ok, msg) = FitnessRules.BuyTeaOrPie(Sim.State, "The Golden Cod");
                    Sfx.Play(ok ? "work.done" : "ui.click", chippy.GlobalPosition + chippy.GlobalBasis.Y);
                    _pip.Say(msg);
                    SyncGearStats();
                },
            };
            chipInter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4.5f, 2.4f, 0.8f) } });
            chippy.AddChild(chipInter);

            var flScope = PlaceProp(fl, "prop.lookout-scope", 22.0f, -26.0f, -150f);
            AddWonderPlaque(flScope, "wonder.lighthouse", "Look through Farland Harbour brass telescope", new Vector3(0, 1.3f, 0));
        }
    }

    private void BuildVillagesAndWilderness()
    {
        // --- Hollow Farm: Spinning Wind-Pump, Chestnut Horses, Milk Churns & Woodshed ---
        if (_planet.SiteById("farm-hollow") is { } farm)
        {
            var pump = PlaceProp(farm, "landmark.wind-pump", 26.0f, 2.0f, -40f, solidSize: new Vector3(2.4f, 8.5f, 2.4f));
            _windPumpRotor = FindByName(pump, "rotor-pivot");
            PlaceProp(farm, "animal.horse", -32.0f, -16.0f, 55f);
            PlaceProp(farm, "animal.horse", -35.5f, -13.5f, 110f);
            PlaceProp(farm, "prop.milk-churns", -22.5f, 11.5f, 0f);
            PlaceProp(farm, "prop.wood-pile", 6.5f, -8.5f, 0f);
            AddWonderPlaque(pump, "wonder.windmill", "Admire Hollow Farm's windmill & valley wind-pump", new Vector3(0, 1.3f, 0));
        }

        // --- Wrenfold: Ruined Medieval Watchtower, Village Fete Tent, Bunting, Ducks & Horse ---
        if (_planet.SiteById("wrenfold") is { } wf)
        {
            var ruin = PlaceProp(wf, "landmark.ruined-tower", -36.0f, -40.0f, 20f, solidSize: new Vector3(5.6f, 8.2f, 5.6f));
            AddWonderPlaque(ruin, "wonder.ruined-tower", "Explore the Ruined Watchtower above Wrenfold", new Vector3(0, 1.4f, 2.8f));
            PlaceProp(wf, "landmark.fete-tent", 28.0f, -21.0f, -15f, solidSize: new Vector3(6.8f, 3.6f, 4.8f));
            PlaceProp(wf, "prop.bunting-arch", 18.0f, -16.5f, -10f);
            PlaceProp(wf, "animal.ducks", 16.5f, -33.5f, 0f);
            PlaceProp(wf, "animal.horse", 46.0f, -28.0f, -70f);
            PlaceProp(wf, "prop.wood-pile", -24.0f, -22.0f, 90f);
        }

        // --- Kettle Cross: Apple Orchard Cider Shed, Pub Bunting & Boatyard Ducks ---
        if (_planet.SiteById("kettle-cross") is { } kx)
        {
            var orchard = PlaceProp(kx, "landmark.orchard-shed", -38.0f, -24.0f, 25f, solidSize: new Vector3(4.8f, 3.4f, 4.0f));
            AddWonderPlaque(orchard, "wonder.orchard", "Visit Kettle Cross Apple Orchard Cider Shed", new Vector3(0, 1.3f, 2.4f));
            if (VillageLandmarks.Placed.TryGetValue("village.pub", out var pubNode))
            {
                var bunt = Props.Make("prop.bunting-arch");
                bunt.Position = new Vector3(0, 0, 7.6f);
                pubNode.AddChild(bunt);
            }
            if (VillageLandmarks.Placed.TryGetValue("village.boatyard", out var yardNode))
            {
                var ducks = Props.Make("animal.ducks");
                ducks.Position = new Vector3(-4.8f, 0, 7.2f);
                yardNode.AddChild(ducks);
            }
        }

        // --- Highmoor: Ancient Standing Stone Circle ("The Seven Sisters"), Lookout Scope & Red Stag ---
        if (_planet.SiteById("highmoor") is { } hm)
        {
            var stones = PlaceProp(hm, "landmark.stone-circle", -36.0f, -36.0f, 0f);
            AddWonderPlaque(stones, "wonder.stone-circle", "Inspect The Seven Sisters Ancient Stone Circle", new Vector3(0, 1.1f, 0));
            var scope = PlaceProp(hm, "prop.lookout-scope", 46.0f, -24.0f, 160f);
            AddWonderPlaque(scope, "wonder.scope", "Peer through the Highmoor Brass Lookout Telescope", new Vector3(0, 1.3f, 0));
            PlaceProp(hm, "animal.deer", -52.0f, -32.0f, 45f);
        }
    }

    private void BuildRoadsideRestShelter()
    {
        float R = (float)_planet.RadiusM;
        var road = _planet.Roads.FirstOrDefault(r => r.Id == "road-farm-millbrook");
        if (road is null || road.Points.Count < 6) return;
        int idx = road.Points.Count / 2;
        var d = PlanetBuilder.ToGodot(road.Points[idx]).Normalized();
        var dNext = PlanetBuilder.ToGodot(road.Points[idx + 1]).Normalized();
        var fwd = (dNext - d * dNext.Dot(d)).Normalized();
        var right = fwd.Cross(d).Normalized();
        var posDir = (d * R + right * 9.5f).Normalized();
        float h = (float)_planet.Height(PlanetBuilder.ToSim(posDir));
        if (h < 1.0f) return;
        var bx = (fwd - posDir * fwd.Dot(posDir)).Normalized();
        var node = new Node3D { Name = "RoadsideRestShelter", Transform = new Transform3D(new Basis(bx, posDir, bx.Cross(posDir)), posDir * (R + h)) };
        node.AddChild(Props.Make("landmark.rest-shelter"));
        _worldPackRoot!.AddChild(node);
    }

    /// <summary>Decorate Eastgate & Farland Ferry Quays with Boathouse, Pastel Beach Huts, Crab Pots, Bell Buoy & TELO Motor Launch.</summary>
    private void DecorateQuays()
    {
        float R = (float)_planet.RadiusM;
        foreach (var qv in _quayViews)
        {
            var top = qv.Node.GlobalPosition;
            float seaLevel = R - top.Length();

            // 1. TELO Harbour Motor Launch moored alongside the jetty (+X side at waterline!)
            var launchHost = new Node3D { Name = "TeloMotorLaunch", Position = new Vector3(5.2f, seaLevel - 0.15f, qv.Length - 4.0f) };
            launchHost.AddChild(Props.Make("vehicle.work-boat"));
            var launchInter = new Interactable
            {
                Name = "LaunchInteract", Position = new Vector3(-0.8f, 1.3f, 0),
                CollisionLayer = 2, CollisionMask = 0,
                Prompt = () => ExploreRules.HasFleet(Sim.State, "fleet.workboat")
                    ? $"Board TELO Harbour Motor Launch — zip straight across to {qv.Other.Name}!"
                    : "Commission TELO Harbour Motor Launch ($320, Act 2+ — instant channel crossings anytime!)",
                OnUse = () =>
                {
                    if (!ExploreRules.HasFleet(Sim.State, "fleet.workboat"))
                    {
                        var (ok, msg) = ExploreRules.BuyFleet(Sim.State, "fleet.workboat");
                        Sfx.Play(ok ? "work.done" : "ui.click", launchHost.GlobalPosition);
                        _pip.Say(msg);
                        return;
                    }
                    _ = CrossByMotorLaunch(qv);
                },
            };
            launchInter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(3.2f, 2.6f, 6.0f) } });
            launchHost.AddChild(launchInter);
            qv.Node.AddChild(launchHost);
            _bobbingBuoys.Add((launchHost, seaLevel - 0.15f, 0.7f));

            // 2. Coastal Timber Boathouse beside the slipway (-X shore)
            var bh = new Node3D { Name = "CoastalBoathouse", Position = new Vector3(-10.5f, 0.0f, 1.5f) };
            bh.AddChild(Props.Make("landmark.boathouse"));
            qv.Node.AddChild(bh);

            // 3. Trio of Pastel Seaside Beach Huts along the opposite sandy shore (+X shore)
            var huts = new Node3D { Name = "SeasideBeachHuts", Position = new Vector3(12.2f, 0.0f, 1.0f) };
            huts.AddChild(Props.Make("landmark.beach-huts"));
            AddWonderPlaque(huts, "wonder.beach-huts", "Admire the Pastel Seaside Beach Huts", new Vector3(0, 1.2f, 1.5f));
            qv.Node.AddChild(huts);

            // 4. Stacked Crab Pots & Mooring Rope on the jetty corner
            var pots = Props.Make("prop.crab-pots");
            pots.Position = new Vector3(-2.1f, 0.12f, 4.5f);
            qv.Node.AddChild(pots);

            // 5. Floating Red-and-White Channel Bell Buoy bobbing 18 m off the jetty head!
            var buoy = new Node3D { Name = "ChannelBellBuoy", Position = new Vector3(11.5f, seaLevel, qv.Length + 16.0f) };
            buoy.AddChild(Props.Make("prop.buoy-bell"));
            qv.Node.AddChild(buoy);
            _bobbingBuoys.Add((buoy, seaLevel, 2.1f));
        }
    }

    private async Task CrossByMotorLaunch(QuayView from)
    {
        if (_sailing) return;
        _sailing = true;
        var to = _quayViews.First(v => v.Crossing == from.Crossing && v.Quay == from.Other);
        bool van = VanOnSlip(from);
        if (_van.Driven) ExitVan();
        Sfx.Play("ferry.horn", from.Node.GlobalPosition, db: -4, pitch: 1.45f);
        await Fade(1f, 0.35f);
        Sim.State.Explore.BoatCrossings++;
        if (van) _van.PlaceAt(to.Park, to.Inland);
        _player.PlaceAt(to.Arrive, to.Inland);
        _player.Camera.Rotation = Vector3.Zero;
        for (int i = 0; i < 6; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        RefreshIdleScreens();
        await Fade(0f, 0.45f);
        _sailing = false;
        _pip.Say($"TELO Motor Launch zipped across to {to.Quay.Name} ({Sim.State.Explore.BoatCrossings} fast crossings).");
    }

    private void AddWonderPlaque(Node3D host, string wonderId, string promptText, Vector3 localPos)
    {
        var inter = new Interactable
        {
            Name = $"Wonder_{wonderId.Replace('.', '_')}", Position = localPos,
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => ExploreRules.HasWonder(Sim.State, wonderId) ? $"{promptText} (discovered)" : promptText,
            OnUse = () =>
            {
                var (isNew, msg) = ExploreRules.Discover(Sim.State, wonderId);
                Sfx.Play(isNew ? "work.done" : "ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                _pip.Say(msg);
                SyncGearStats();
                SyncWorldPack();
            },
        };
        inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.4f, 2.2f, 2.4f) } });
        host.AddChild(inter);
    }

    /// <summary>Animate spinning farm wind-pump rotor, bobbing channel buoys/boats, and flickering woodland campfire.</summary>
    private void TickWorldPack2(float dt)
    {
        if (_windPumpRotor is not null && IsInstanceValid(_windPumpRotor))
            _windPumpRotor.RotateZ(dt * 1.45f);

        float t = (float)Time.GetTicksMsec() * 0.001f;
        foreach (var (node, baseY, phase) in _bobbingBuoys)
        {
            if (!IsInstanceValid(node)) continue;
            var p = node.Position;
            p.Y = baseY + Mathf.Sin(t * 1.6f + phase) * 0.14f;
            node.Position = p;
            node.RotationDegrees = new Vector3(Mathf.Sin(t * 1.2f + phase) * 4.5f, 0f, Mathf.Cos(t * 1.4f + phase) * 3.5f);
        }

        if (_campfireLight is not null && IsInstanceValid(_campfireLight))
            _campfireLight.LightEnergy = 2.0f + Mathf.Sin(t * 11f) * 0.35f + Mathf.Cos(t * 17f) * 0.25f;
    }

    /// <summary>--shots=world2 showcase: Alf's Garage & Fleet, The Rex Cinema, Golden Cod & Farland, Quay Boathouse & Beach Huts + Motor Launch, Ancient Stone Circle, Ruined Watchtower & Fete, Campsite & Stag, Library & Signal Box.</summary>
    private async Task WorldPack2Shots(string path, Camera3D cam)
    {
        var s = Sim.State;
        s.ActIndex = Math.Max(s.ActIndex, 3);
        s.Cash += 10000;
        foreach (var inv in TownInvestRules.Catalog) TownInvestRules.Fund(s, inv.Id);
        foreach (var flt in ExploreRules.Fleet) ExploreRules.BuyFleet(s, flt.Id);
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

        // 1. Alf's Corner Garage & MOT + 4x4 Telco Hill Rig + Cherry-Picker Bucket Truck
        await Take("-w2-garage-fleet",
            TownBuilder.Place(_planet, _planet.Town, 108.0f, 16.5f, 0, 4.2f).Origin,
            TownBuilder.Place(_planet, _planet.Town, 116.5f, 32.0f, 0, 2.2f).Origin);

        // 2. The Rex Art-Deco Cinema on Millbrook Market Street
        if (_planet.SiteById("millbrook") is { } mb)
        {
            await Take("-w2-rex-cinema",
                TownBuilder.Place(_planet, mb, 58.0f, 10.5f, 0, 4.2f).Origin,
                TownBuilder.Place(_planet, mb, 65.0f, -9.5f, 0, 3.2f).Origin);

            // 3. Pinewood 1980s Woodland Campsite & Red Stag
            await Take("-w2-campsite",
                TownBuilder.Place(_planet, mb, -68.0f, -12.0f, 0, 3.8f).Origin,
                TownBuilder.Place(_planet, mb, -78.0f, -22.0f, 0, 1.4f).Origin);
        }

        // 4. Farland Golden Cod Fish & Chips + Lighthouse
        if (_planet.SiteById("farland") is { } fl)
            await Take("-w2-chippy",
                TownBuilder.Place(_planet, fl, -9.0f, -24.5f, 0, 3.4f).Origin,
                TownBuilder.Place(_planet, fl, -23.0f, -31.5f, 0, 2.2f).Origin);

        // 5. Eastgate Ferry Quay: Coastal Boathouse, Pastel Beach Huts, Motor Launch & Bell Buoy
        if (_quayViews.FirstOrDefault(v => v.Quay.Land == PlanetGen.Mainland) is { } homeQuay)
            await Take("-w2-quay-coast",
                homeQuay.Node.ToGlobal(new Vector3(14.0f, 9.5f, -20.0f)),
                homeQuay.Node.ToGlobal(new Vector3(0.0f, 1.0f, homeQuay.Length * 0.55f)));

        // 6. Highmoor Ancient Standing Stone Circle ("The Seven Sisters") & Stag
        if (_planet.SiteById("highmoor") is { } hm)
            await Take("-w2-stone-circle",
                TownBuilder.Place(_planet, hm, -26.0f, -22.0f, 0, 4.5f).Origin,
                TownBuilder.Place(_planet, hm, -39.0f, -36.0f, 0, 1.8f).Origin);

        // 7. Wrenfold Ruined Stone Watchtower & Village Fete Marquee
        if (_planet.SiteById("wrenfold") is { } wf)
            await Take("-w2-ruin-fete",
                TownBuilder.Place(_planet, wf, -20.0f, -26.0f, 0, 5.2f).Origin,
                TownBuilder.Place(_planet, wf, -36.0f, -40.0f, 0, 3.6f).Origin);

        // 8. Town Park Archway Gate + Bunting + Bandstand + Carnegie Library
        await Take("-w2-park-gate",
            TownBuilder.Place(_planet, _planet.Town, -69.0f, 12.5f, 0, 3.4f).Origin,
            TownBuilder.Place(_planet, _planet.Town, -75.0f, -3.5f, 0, 2.4f).Origin);
    }
}
