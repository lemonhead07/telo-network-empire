using Godot;
using Telo.Game.Audio;
using Telo.Game.Player;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// GEAR1 in-world wiring (Pillars 1, 2 & 3):
/// 1) Personal gear (boots, shoes, waterproof mac, tool belt, headtorch [H], walkman [T], pager, brick mobile)
/// 2) Wheels & fleet (rideable BMX push-bike outside HQ, van upgrades + TELO livery, Main St forecourt petrol pump)
/// 3) Room & workshop HQ (filter coffee maker, Patch the cat, solder refurb workbench, bulk stock shelf, 1984 home PC).
/// Everything is a physical in-world prop — zero floating UI (IW3).
/// </summary>
public partial class GameRoot
{
    private Bike? _bike;
    private Interactable? _petrolPump;
    private Interactable? _coffeeProp, _catProp, _workbenchProp, _stockShelfProp, _homePcProp;
    private Node3D? _workbenchSalvage, _stockShelfBoxes, _solGearSlots;
    private Node3D? _gearRoomRoot;
    private string _gearVisualSig = "";
    private int _lastFaultAlertCount = -1;

    private bool RidingBike => _bike is not null && _bike.Ridden;

    /// <summary>Build all GEAR1 room HQ props (hidden until bought), bike, petrol pump, and shop gear displays.</summary>
    private void BuildGearWorld(Node3D room)
    {
        float back = -RoomBuilder.D / 2 + 0.1f;
        _gearRoomRoot = new Node3D { Name = "GearHQ" };
        room.AddChild(_gearRoomRoot);

        // 1. Filter Coffee Maker on the back-left corner of the desk
        _coffeeProp = new Interactable
        {
            Name = "CoffeeMaker", Position = new Vector3(0.48f, 0.74f, back + 0.24f), RotationDegrees = new Vector3(0, 18, 0),
            CollisionLayer = 2, CollisionMask = 0, Visible = false,
            Prompt = () => GearRules.HasCoffeeToday(Sim.State)
                ? "Filter coffee maker (pot's warm — morning buzz active!)"
                : "Brew a pot of filter coffee (+12% sprint & 10% faster holds today)",
            CanUse = () => GearRules.Has(Sim.State, "room.coffee") && !GearRules.HasCoffeeToday(Sim.State),
            HoldSeconds = () => 1.6f,
            OnUse = () =>
            {
                var (ok, msg) = GearRules.BrewCoffee(Sim.State);
                if (ok)
                {
                    var p = _coffeeProp!.GlobalPosition + _coffeeProp.GlobalBasis.Y * 0.28f;
                    Sfx.Play("work.done", p);
                    Juice.SteamPuff(p, 0.42f, 4);
                    Juice.PopScale(_coffeeProp, 1.18f, 0.24f);
                    _pip.Say(msg);
                    SyncGearStats();
                }
            },
        };
        _coffeeProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.40f, 0.34f, 0.28f) }, Position = new Vector3(0, 0.17f, 0) });
        _coffeeProp.AddChild(Props.Make("room.coffee"));
        _gearRoomRoot.AddChild(_coffeeProp);

        // 2. Patch the Workshop Cat & Basket tucked cosily beside the desk
        _catProp = new Interactable
        {
            Name = "WorkshopCat", Position = new Vector3(0.10f, 0f, back + 0.78f), RotationDegrees = new Vector3(0, 22, 0),
            CollisionLayer = 2, CollisionMask = 0, Visible = false,
            Prompt = () => GearRules.HasCatBuffToday(Sim.State)
                ? $"Pat Patch the workshop cat ({Sim.State.Gear.CatPats} pats — purring happily)"
                : "Pat Patch the workshop cat (+5% work focus today)",
            CanUse = () => GearRules.Has(Sim.State, "room.cat"),
            OnUse = () =>
            {
                var (ok, msg) = GearRules.PatCat(Sim.State);
                if (ok) { Sfx.Play("ui.click", _catProp!.GlobalPosition, db: -4, pitch: 0.72f); Juice.PopScale(_catProp, 1.12f, 0.26f); _pip.Say(msg); SyncGearStats(); }
            },
        };
        _catProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.70f, 0.36f, 0.56f) }, Position = new Vector3(0, 0.18f, 0) });
        _catProp.AddChild(Props.Make("room.cat-bed"));
        _gearRoomRoot.AddChild(_catProp);

        // 3. Solder & Refurbish Workbench against the south-west wall
        _workbenchProp = new Interactable
        {
            Name = "RefurbWorkbench", Position = new Vector3(-0.35f, 0f, RoomBuilder.D / 2 - 0.42f), RotationDegrees = new Vector3(0, 180, 0),
            CollisionLayer = 2, CollisionMask = 0, Visible = false,
            Prompt = () => Sim.State.Gear.SalvageQueue > 0
                ? $"Refurbish salvage unit into working modem ({Sim.State.Gear.SalvageQueue} on bench)"
                : $"Solder Refurb Workbench ({Sim.State.Gear.RefurbishedTotal} fixed) — buy broken salvage ($10-$12) at Dunn's or press R",
            AltPrompt = () => Sim.State.Gear.SalvageQueue > 0
                ? $"Refurbish & sell salvage unit for ${GearRules.SalvageSellPrice}"
                : $"Order broken salvage unit (${GearRules.SalvagePrice(Sim.State)})",
            CanUse = () => GearRules.Has(Sim.State, "room.workbench") && Sim.State.Gear.SalvageQueue > 0,
            HoldSeconds = () => Sim.State.Gear.SalvageQueue > 0 ? 1.8f : 0f,
            OnUse = () =>
            {
                var (ok, msg) = GearRules.RefurbishSalvage(Sim.State, keepAsModem: true);
                if (ok)
                {
                    var p = _workbenchProp!.GlobalPosition + _workbenchProp.GlobalBasis.Y * 0.95f;
                    Sfx.Play("build.complete.pop", p);
                    Juice.Sparks(p, _workbenchProp.GlobalBasis.Y, 12, new Color(1.0f, 0.82f, 0.34f));
                    Juice.PopScale(_workbenchProp, 1.07f, 0.22f);
                    _pip.Say(msg); _cargo.Refresh(); SyncGearWorld();
                }
            },
            OnAlt = () =>
            {
                if (Sim.State.Gear.SalvageQueue > 0)
                {
                    var (ok, msg) = GearRules.RefurbishSalvage(Sim.State, keepAsModem: false);
                    if (ok) { Sfx.Play("work.done", _workbenchProp!.GlobalPosition); _pip.Say(msg); SyncGearWorld(); }
                }
                else
                {
                    var (ok, msg) = GearRules.BuySalvage(Sim.State);
                    Sfx.Play(ok ? "kit.pickup" : "ui.click", _workbenchProp!.GlobalPosition);
                    _pip.Say(msg);
                    SyncGearWorld();
                }
            },
        };
        _workbenchProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.45f, 1.35f, 0.70f) }, Position = new Vector3(0, 0.68f, 0) });
        _workbenchProp.AddChild(Props.Make("room.workbench"));
        _workbenchSalvage = new Node3D { Name = "SalvageTray" };
        _workbenchProp.AddChild(_workbenchSalvage);
        _gearRoomRoot.AddChild(_workbenchProp);

        // 4. Bulk Spare-Parts Shelving along the east wall (between AdBoard and Window)
        _stockShelfProp = new Interactable
        {
            Name = "BulkStockShelf", Position = new Vector3(RoomBuilder.W / 2 - 0.26f, 0f, -0.18f), RotationDegrees = new Vector3(0, -90, 0),
            Scale = new Vector3(0.84f, 0.92f, 0.92f),
            CollisionLayer = 2, CollisionMask = 0, Visible = false,
            Prompt = () => $"Bulk Spare-Parts Shelving ({Sim.State.Modems} modems, {Sim.State.Gear.SalvageQueue} salvage — 10% off salvage)",
            AltPrompt = () => MarketEventsRules.HasPendingWarranty(Sim.State)
                ? $"Claim warranty batch credit (+${MarketEventsRules.WarrantyCreditAmount(Sim.State)})"
                : null,
            OnAlt = () =>
            {
                var res = MarketEventsRules.ClaimWarrantyBatch(Sim.State);
                Sfx.Play(res.Ok ? "coin.chime" : "ui.no", _stockShelfProp!.GlobalPosition);
                _pip.Say(res.Message);
                SyncEventDelivery();
            },
            CanUse = () => false,
        };
        _stockShelfProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.25f, 1.72f, 0.44f) }, Position = new Vector3(0, 0.86f, 0) });
        _stockShelfProp.AddChild(Props.Make("room.stockshelf"));
        _stockShelfBoxes = new Node3D { Name = "StockBoxes" };
        _stockShelfProp.AddChild(_stockShelfBoxes);
        _gearRoomRoot.AddChild(_stockShelfProp);

        // 5. 1984 Home Microcomputer on a small wooden side table under the window (clear of the corner filing cabinet)
        _homePcProp = new Interactable
        {
            Name = "HomeMicroPC", Position = new Vector3(2.48f, 0f, 0.92f), RotationDegrees = new Vector3(0, -90, 0),
            CollisionLayer = 2, CollisionMask = 0, Visible = false,
            Prompt = () => "Read 1984 Home Microcomputer (live gear, fleet & refurb readout)",
            CanUse = () => GearRules.Has(Sim.State, "room.homepc"),
            OnUse = () =>
            {
                var s = Sim.State;
                Sfx.Play("ui.click", _homePcProp!.GlobalPosition);
                _pip.Say($"MICRO-84: {s.Gear.Owned.Count}/{GearRules.Catalog.Count} gear · {s.Explore.Discovered.Count}/{ExploreRules.Wonders.Count} wonders · {s.Explore.FleetOwned.Count}/{ExploreRules.Fleet.Count} fleet · Van fuel {s.Gear.Fuel:0}% · {s.TotalSubscribers} subs.");
            },
        };
        _homePcProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.62f, 1.15f, 0.56f) }, Position = new Vector3(0, 0.58f, 0) });
        var pcStand = new LowPoly().Box(new Vector3(0, 0.36f, 0), new Vector3(0.60f, 0.72f, 0.54f), RoomBuilder.Wood * 0.92f).Instance("Stand");
        _homePcProp.AddChild(pcStand);
        var pcModel = Props.Make("room.home-pc");
        pcModel.Position = new Vector3(0, 0.72f, 0);
        _homePcProp.AddChild(pcModel);
        _homePcProp.AddChild(new OmniLight3D { Position = new Vector3(0, 1.02f, 0.14f), LightColor = new Color(0.28f, 0.95f, 0.45f), LightEnergy = 0.45f, OmniRange = 1.6f });
        _gearRoomRoot.AddChild(_homePcProp);

        // 6. Rideable BMX Push-Bike parked beside HQ front step (hidden until fleet.bike bought)
        _bike = new Bike { Name = "PlayerBike", SeaRadius = (float)_planet.RadiusM, IsPaved = p => _planet.IsPaved(PlanetBuilder.ToSim(p)), Visible = false };
        AddChild(_bike);
        PlaceBikeAtHome();
        _bike.Frame.Prompt = () => "Ride the BMX push-bike (W/S pedal, A/D steer, Space bell, E dismount)";
        _bike.Frame.CanUse = () => GearRules.Has(Sim.State, "fleet.bike") && !_van.Driven && !RidingBike;
        _bike.Frame.OnUse = EnterBike;

        // 7. Main Street Forecourt Petrol Pump standing right beside the van parking apron
        var pumpHost = new Node3D { Name = "MainStreetPetrolPump" };
        pumpHost.GlobalTransform = TownBuilder.Place(_planet, 6.2f, TownBuilder.StreetSouth - 5.4f, 0f, 0f);
        AddChild(pumpHost);
        pumpHost.AddChild(new LowPoly().Box(new Vector3(0, 0.03f, 0), new Vector3(2.2f, 0.06f, 1.6f), new Color(0.64f, 0.63f, 0.60f)).Instance("Apron"));
        _petrolPump = new Interactable
        {
            Name = "PetrolPump", CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => Sim.State.Gear.Fuel >= 98f
                ? $"Main Street Petrol Pump — van tank full ({Sim.State.Gear.Fuel:0}%)"
                : $"Brim the van tank (${GearRules.RefuelPrice}, currently {Sim.State.Gear.Fuel:0}%)",
            CanUse = () => Sim.State.Gear.Fuel < 98f,
            HoldSeconds = () => 1.8f,
            OnUse = () =>
            {
                var (ok, msg) = GearRules.Refuel(Sim.State);
                Sfx.Play(ok ? "work.done" : "ui.click", _petrolPump!.GlobalPosition);
                _pip.Say(msg);
                SyncGearStats();
                _van.SetDashReadout(Sim.State.Gear.OdometerKm, Sim.State.Gear.Fuel);
            },
        };
        _petrolPump.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.9f, 2.0f, 0.65f) }, Position = new Vector3(0, 1.0f, 0) });
        _petrolPump.AddChild(Props.Make("prop.petrol-pump"));
        _petrolPump.AddChild(new Label3D
        {
            Text = "PETROL $8", Position = new Vector3(0, 1.84f, 0.22f), FontSize = 48, PixelSize = 0.0022f,
            Modulate = new Color(0.98f, 0.96f, 0.90f), OutlineSize = 0,
        });
        pumpHost.AddChild(_petrolPump);

        // 8. Sol's Gear & Field Kit Display Bench (inside Sol's opposite wall, X = -4.52)
        BuildSolGearBench();

        // Wire Van fuel drain
        _van.OnDistanceDriven = metres =>
        {
            GearRules.ConsumeFuel(Sim.State, metres);
            Sim.State.Gear.OdometerKm += metres / 1000f;
            _van.FuelCap = GearRules.VanFuelSpeedCap(Sim.State);
            _van.SetDashReadout(Sim.State.Gear.OdometerKm, Sim.State.Gear.Fuel);
        };
        _cargo.HeavyPace = () => Mathf.Min(1.05f, GearRules.CarryPace(Sim.State) + FitnessRules.CarryPaceBonus(Sim.State));

        SyncGearWorld();
    }

    private void PlaceBikeAtHome()
    {
        if (_bike is null) return;
        var spot = _town.Hq.ToGlobal(new Vector3(-1.35f, 0.05f, RoomBuilder.D / 2 + 1.55f));
        _bike.PlaceAt(spot, _town.Hq.GlobalBasis.X);
    }

    private void EnterBike()
    {
        if (_bike is null || RidingBike || _van.Driven) return;
        if (Reading is { } page) PutDownPaper(page);
        if (_cargo.Held is not null) _cargo.Drop();
        _player.SetActive(false);
        _bike.SetRidden(true);
        _phone.Reparent(_bike.Camera, false);
    }

    private void ExitBike(bool quiet = false)
    {
        if (_bike is null || !RidingBike) return;
        _bike.SetRidden(false);
        _player.SetActive(true);
        _phone.Reparent(_player.Camera, false);
        _player.PlaceAt(_bike.GlobalPosition + _bike.GlobalBasis.X * -1.35f + _bike.Up * 0.45f, _bike.Forward);
        if (!quiet) Sfx.Play("ui.click", _bike.GlobalPosition + _bike.Up, db: -4, pitch: 0.9f);
    }

    private void BuildSolGearBench()
    {
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Shop) is not { } sol) return;
        // Positioned cleanly near Sol's south-west wall (Z = 2.75), well clear of the blue Line Cards counter
        var bench = new StaticBody3D { Name = "SolGearRack", Position = new Vector3(-4.52f, 0, 2.75f), RotationDegrees = new Vector3(0, 90, 0) };
        if (Props.HasModel("shop.shelf"))
        {
            var bay = Props.Make("shop.shelf");
            bay.Scale = new Vector3(1.06f, 1.0f, 1.0f);
            bench.AddChild(bay);
        }
        else
        {
            bench.AddChild(new LowPoly().Box(new Vector3(0, 0.95f, 0), new Vector3(1.9f, 1.9f, 0.44f), new Color(0.44f, 0.30f, 0.19f)).Instance("Frame"));
        }
        bench.AddChild(new LowPoly().Box(new Vector3(0, 2.02f, -0.20f), new Vector3(1.80f, 0.22f, 0.02f), new Color(0.10f, 0.40f, 0.44f)).Instance("Header"));
        bench.AddChild(new Label3D
        {
            Text = "FIELD GEAR & WORKSHOP", Position = new Vector3(0, 2.02f, -0.185f), FontSize = 48, PixelSize = 0.0024f,
            Modulate = new Color(0.96f, 0.88f, 0.42f), OutlineSize = 0, Shaded = true,
        });
        bench.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.95f, 1.9f, 0.46f) }, Position = new Vector3(0, 0.95f, 0) });
        _solGearSlots = new Node3D { Name = "GearItems" };
        bench.AddChild(_solGearSlots);
        sol.Body.AddChild(bench);
    }

    private void SyncSolGearBench()
    {
        if (_solGearSlots is null) return;
        foreach (var c in _solGearSlots.GetChildren()) { _solGearSlots.RemoveChild(c); c.QueueFree(); }
        var s = Sim.State;
        // Show available GEAR1/RICH1 items (prioritise unowned newer-act tools like TDR so they always appear on the 9-slot shelf)
        var items = GearRules.Catalog.Where(g => g.MinAct <= s.ActIndex)
            .OrderBy(g => GearRules.Has(s, g.Id) ? 1 : 0)
            .ThenByDescending(g => g.MinAct)
            .Take(9).ToList();
        float[] shelfY = { 1.52f, 0.94f, 0.36f };
        for (int idx = 0; idx < items.Count; idx++)
        {
            var g = items[idx];
            int row = idx / 3, col = idx % 3;
            float x = -0.58f + col * 0.58f;
            float y = shelfY[row];
            bool owned = GearRules.Has(s, g.Id);

            var spot = new Interactable
            {
                Name = $"Gear_{g.Id}", Position = new Vector3(x, y, 0.02f), CollisionLayer = 2, CollisionMask = 0,
                Prompt = () => GearRules.Has(Sim.State, g.Id)
                    ? $"{g.Name} (OWNED — {g.Effect})"
                    : $"Buy {g.Name} (${g.Price}) — {g.Effect}",
                CanUse = () => !GearRules.Has(Sim.State, g.Id),
                OnUse = () =>
                {
                    var (ok, msg) = GearRules.Buy(Sim.State, g.Id);
                    Sfx.Play(ok ? "work.done" : "ui.click", _player.GlobalPosition);
                    _pip.Say(msg);
                    SyncGearWorld();
                },
            };
            spot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.42f, 0.36f, 0.34f) }, Position = new Vector3(0, 0.16f, 0) });
            if (!owned)
            {
                string boxProp = g.Kind switch
                {
                    GearKind.Personal => "box.tool",
                    GearKind.Fleet => "box.cable",
                    _ => "box.appliance",
                };
                if (g.Id == "gear.tdr" && Props.HasModel("prop.tdr-meter"))
                {
                    var m = Props.Make("prop.tdr-meter");
                    m.Scale = Vector3.One * 0.85f;
                    spot.AddChild(m);
                }
                else if (Props.HasModel(boxProp))
                {
                    var m = Props.Make(boxProp);
                    m.Scale = new Vector3(0.46f, 0.46f, 0.46f);
                    spot.AddChild(m);
                }
                else
                {
                    spot.AddChild(new LowPoly().Box(new Vector3(0, 0.10f, 0), new Vector3(0.28f, 0.18f, 0.22f), new Color(0.76f, 0.48f, 0.22f)).Instance("Box"));
                }
            }
            // Price / OWNED card on the shelf lip
            spot.AddChild(new LowPoly().Box(new Vector3(0, -0.02f, 0.21f), new Vector3(0.42f, 0.09f, 0.01f),
                owned ? new Color(0.22f, 0.56f, 0.32f) : new Color(0.95f, 0.92f, 0.80f)).Instance("Card"));
            string shortName = g.Name.Length > 15 ? g.Name[..15] : g.Name;
            spot.AddChild(new Label3D
            {
                Text = owned ? $"{shortName}\nOWNED" : $"{shortName}\n${g.Price}",
                Position = new Vector3(0, -0.02f, 0.218f), FontSize = 28, PixelSize = 0.0011f,
                Modulate = owned ? new Color(0.96f, 0.98f, 0.96f) : new Color(0.12f, 0.10f, 0.08f), OutlineSize = 0,
            });
            _solGearSlots.AddChild(spot);
        }
    }

    /// <summary>Sync all live movement/van/hold multipliers from GearRules.</summary>
    private void SyncGearStats()
    {
        var s = Sim.State;
        bool inStorm = s.Down.Count > 0;
        _player.WalkMult = GearRules.WalkMultiplier(s, inStorm) * TownInvestRules.WalkBonusMultiplier(s);
        _player.SprintMult = GearRules.SprintMultiplier(s, inStorm) * FitnessRules.SprintMultiplier(s);
        _player.SlideMult = GearRules.SlideSpeedMultiplier(s) * FitnessRules.SlideMultiplier(s);
        _player.JumpMult = FitnessRules.JumpMultiplier(s);
        _player.FloorMaxAngle = Mathf.DegToRad(GearRules.ClimbFloorAngleDeg(s));
        _player.TorchOn = GearRules.Has(s, "gear.torch") && s.Gear.TorchOn;

        _van.OffRoadLimit = GearRules.VanOffRoadSpeed(s) * ExploreRules.OffRoadBonus(s);
        _van.FuelCap = GearRules.VanFuelSpeedCap(s) * ExploreRules.VanSpeedMultiplier(s);
        _van.ApplyUpgrades(
            GearRules.Has(s, "van.tyres"),
            GearRules.Has(s, "van.roofrack"),
            GearRules.Has(s, "van.shelving"),
            GearRules.Has(s, "van.livery"));

        // Pager live alert when a new fault appears while out in the field
        if (GearRules.Has(s, "gear.pager"))
        {
            int faults = s.Faults.Count;
            if (_lastFaultAlertCount >= 0 && faults > _lastFaultAlertCount)
            {
                Sfx.Play("phone.ring", _player.GlobalPosition, db: -6, pitch: 1.85f);
                _pip.Say($"PAGER BEEP: New line fault reported ({faults} open).");
            }
            _lastFaultAlertCount = faults;
        }
    }

    /// <summary>Sync visible HQ props, salvage cartons, bulk stock shelf boxes, BMX bike, van upgrades & Sol's gear rack.</summary>
    private float _steamTimer;
    private void TickGearSteam(float dt)
    {
        if (_coffeeProp is null || !_coffeeProp.Visible) return;
        if (!GearRules.HasCoffeeToday(Sim.State)) return;
        _steamTimer -= dt;
        if (_steamTimer <= 0f)
        {
            _steamTimer = 1.6f;
            if (_coffeeProp.GlobalPosition.DistanceSquaredTo(_player.GlobalPosition) < 12f * 12f)
                Juice.SteamPuff(_coffeeProp.GlobalPosition + _coffeeProp.GlobalBasis.Y * 0.30f, 0.28f, 1);
        }
    }

    private void SyncGearWorld()
    {
        var s = Sim.State;
        SyncGearStats();

        string sig = $"{s.ActIndex}|{s.Gear.Owned.Count}|{s.Gear.SalvageQueue}|{s.Modems}|{s.Gear.CoffeeDay}|{s.Gear.CatPatDay}|{string.Join(",", s.Gear.Owned.OrderBy(x => x))}";
        if (sig == _gearVisualSig) return;
        _gearVisualSig = sig;

        if (_coffeeProp is not null) { bool has = GearRules.Has(s, "room.coffee"); _coffeeProp.Visible = has; _coffeeProp.CollisionLayer = has ? 2u : 0u; }
        if (_catProp is not null) { bool has = GearRules.Has(s, "room.cat"); _catProp.Visible = has; _catProp.CollisionLayer = has ? 2u : 0u; }
        if (_workbenchProp is not null) { bool has = GearRules.Has(s, "room.workbench"); _workbenchProp.Visible = has; _workbenchProp.CollisionLayer = has ? 2u : 0u; }
        if (_stockShelfProp is not null) { bool has = GearRules.Has(s, "room.stockshelf"); _stockShelfProp.Visible = has; _stockShelfProp.CollisionLayer = has ? 2u : 0u; }
        if (_homePcProp is not null) { bool has = GearRules.Has(s, "room.homepc"); _homePcProp.Visible = has; _homePcProp.CollisionLayer = has ? 2u : 0u; }
        if (_bike is not null) { bool has = GearRules.Has(s, "fleet.bike"); _bike.Visible = has; _bike.Frame.CollisionLayer = has ? 2u : 0u; }

        // Stack broken salvage units visually on the workbench tray
        if (_workbenchSalvage is not null)
        {
            foreach (var c in _workbenchSalvage.GetChildren()) { _workbenchSalvage.RemoveChild(c); c.QueueFree(); }
            for (int i = 0; i < Mathf.Min(s.Gear.SalvageQueue, 6); i++)
            {
                var box = Props.HasModel("box.modem") ? Props.Make("box.modem")
                    : new LowPoly().Box(new Vector3(0, 0.04f, 0), new Vector3(0.22f, 0.08f, 0.16f), new Color(0.65f, 0.52f, 0.36f)).Instance("Salv");
                box.Scale = new Vector3(0.45f, 0.45f, 0.45f);
                box.Position = new Vector3(0.44f + (i % 2) * 0.14f, 0.88f + (i / 2) * 0.07f, 0.04f);
                _workbenchSalvage.AddChild(box);
            }
        }

        // Fill bulk stock shelf visually with modem/cable cartons
        if (_stockShelfBoxes is not null)
        {
            foreach (var c in _stockShelfBoxes.GetChildren()) { _stockShelfBoxes.RemoveChild(c); c.QueueFree(); }
            int count = Mathf.Clamp(s.Modems + s.Gear.SalvageQueue, 0, 9);
            float[] shelfY = { 0.28f, 0.80f, 1.30f };
            for (int i = 0; i < count; i++)
            {
                var box = Props.HasModel(i % 3 == 0 ? "box.cable" : "box.modem")
                    ? Props.Make(i % 3 == 0 ? "box.cable" : "box.modem")
                    : new LowPoly().Box(new Vector3(0, 0.08f, 0), new Vector3(0.28f, 0.14f, 0.24f), new Color(0.75f, 0.60f, 0.38f)).Instance("Box");
                box.Scale = new Vector3(0.55f, 0.55f, 0.55f);
                box.Position = new Vector3(-0.36f + (i % 3) * 0.36f, shelfY[i / 3], 0.02f);
                _stockShelfBoxes.AddChild(box);
            }
        }

        SyncSolGearBench();
    }

    /// <summary>Handle [H] Brass Headtorch and [T] Cassette Walkman hotkeys.</summary>
    private bool HandleGearInput(InputEvent e)
    {
        if (e.IsActionPressed("torch") && GearRules.Has(Sim.State, "gear.torch") && !_van.Driven)
        {
            Sim.State.Gear.TorchOn = !Sim.State.Gear.TorchOn;
            Sfx.Play("ui.click", _player.GlobalPosition, db: -4, pitch: Sim.State.Gear.TorchOn ? 1.25f : 0.85f);
            SyncGearStats();
            return true;
        }
        if (e.IsActionPressed("tape") && GearRules.Has(Sim.State, "gear.walkman"))
        {
            string msg = GearRules.CycleTape(Sim.State);
            Sfx.Play("ui.click", _player.GlobalPosition, db: -4, pitch: 1.1f);
            if (Sim.State.Gear.WalkmanOn)
            {
                _radio.YieldToWalkman();
                string track = Audio.MusicPlayer.PickContextTrack(Sim.State.ActIndex, _stormLevel > 0.35f, walkmanOn: true, Sim.State.Gear.TapeIndex);
                _music.PlayTrack(track, crossfadeSeconds: 0.9f, volumeDb: -8f);
            }
            else if (!_radio.IsOn)
            {
                _music.Stop(0.8f);
            }
            _pip.Say(msg);
            return true;
        }
        if (e.IsActionPressed("mobile") && GearRules.Has(Sim.State, "gear.brickphone"))
        {
            CheckMachineRemotely("1988 Brick Mobile");
            return true;
        }
        return false;
    }

    /// <summary>--shots=gear showcase: upgraded Room HQ, BMX Bike outside door, TELO Van + Petrol Pump, and Sol's Field Gear Rack.</summary>
    private async Task GearShots(string path, Camera3D cam)
    {
        var s = Sim.State;
        s.ActIndex = Math.Max(s.ActIndex, 2);
        s.Cash += 5000;
        s.Modems = Math.Max(s.Modems, 5);
        foreach (var g in GearRules.Catalog)
            if (g.Id is not ("gear.shoes" or "gear.walkman" or "gear.pager")) GearRules.Buy(s, g.Id);
        GearRules.BuySalvage(s);
        GearRules.BuySalvage(s);
        GearRules.BuySalvage(s);
        s.Gear.Fuel = 62f;
        SyncGearWorld();
        SyncSolShelf();

        // Park the upgraded van neatly right beside the Main Street Petrol Pump
        var pumpPos = TownBuilder.Place(_planet, 6.2f, TownBuilder.StreetSouth - 5.4f, 0f, 0f);
        var vanSpot = TownBuilder.Place(_planet, 6.2f, TownBuilder.StreetSouth - 2.6f, -90f, 0.1f);
        _van.PlaceAt(vanSpot.Origin, vanSpot.Basis.Z);
        PlaceBikeAtHome();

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

        // 1. Upgraded Room HQ: wide room (stock shelf + 1984 Home PC + workbench) and cozy desk close-up (Coffee Maker + Patch the Cat)
        var hq = _town.Hq;
        await Take("-gear-room-hq", hq.ToGlobal(new Vector3(-1.35f, 1.80f, -0.45f)), hq.ToGlobal(new Vector3(1.15f, 0.72f, 0.75f)));
        await Take("-gear-room-desk", hq.ToGlobal(new Vector3(-0.85f, 1.48f, -0.45f)), hq.ToGlobal(new Vector3(0.45f, 0.52f, -1.95f)));

        // 2. BMX Push-Bike parked outside your front door
        var bikeAt = _bike!.GlobalPosition;
        var bUp = bikeAt.Normalized();
        await Take("-gear-bike", bikeAt + _town.Hq.GlobalBasis.Z * 2.25f + _town.Hq.GlobalBasis.X * -1.45f + bUp * 1.15f, bikeAt + bUp * 0.55f);

        // 3. Upgraded TELO Van (Teal & Amber side livery, roof pipe tube) beside the Main Street Petrol Pump front face
        var vAt = _van.GlobalPosition;
        var vUp = vAt.Normalized();
        await Take("-gear-van-pump",
            TownBuilder.Place(_planet, 2.2f, TownBuilder.StreetSouth + 1.8f, 0, 1.95f).Origin,
            (vAt + pumpPos.Origin) * 0.5f + vUp * 1.05f);

        // 4. Sol's Field Gear & Workshop Rack inside Sol's (cleanly south of Line Cards counter)
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Shop) is { } sol)
            await Take("-gear-sols-rack", sol.Body.ToGlobal(new Vector3(-1.75f, 1.38f, 3.05f)), sol.Body.ToGlobal(new Vector3(-4.52f, 1.08f, 2.75f)));
    }
}
