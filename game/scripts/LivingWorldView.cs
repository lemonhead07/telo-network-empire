using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Planet;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// LIVE1 in-world wiring (Living World & Pace Pack):
/// - Moving 1980s Road Traffic (Route 42 Bus, Royal Post Van, Dawn Milk Float gliding along real PlanetGen roads)
/// - Catchable Route 42 Bus Stops (prop.bus-timetable beside every settlement shelter: [E] pick stop, [R] ride for $2)
/// - Daily Community Noticeboard Errands (prop.errand-board + glowing prop.errand-parcel drop spots across 12 locations)
/// - Saturday Village Market & Fete (interactive bargain stalls in Town Square, Millbrook & Wrenfold on Saturdays)
/// - 5 Collectible 1980s Walkman Cassette Tapes (prop.cassette-tape hidden at landmarks & wonders, unlocks on [T])
/// - Remote Answering Machine check (from Red Phone Box [R] or 1988 Brick Mobile [P]).
/// 100% grounded in-world under the crosshair — zero floating UI (D51/IW3).
/// </summary>
public partial class GameRoot
{
    private sealed class RoadCruiser
    {
        public required Node3D Host;
        public required List<Vector3> Waypoints;
        public required float SpeedMps;
        public float DistM;
        public int Dir = 1;
        public float PauseLeft;
        public float TotalLen;
        public float[] CumDist = Array.Empty<float>();
        public OmniLight3D? Headlight;
    }

    private Node3D? _liveRoot;
    private readonly List<RoadCruiser> _cruisers = new();
    private readonly Dictionary<string, (Node3D Host, Interactable Spot)> _errandParcels = new();
    private readonly Dictionary<string, (Node3D Host, Node3D Visual, Interactable Spot)> _tapePickups = new();
    private readonly List<Node3D> _saturdayOnlyNodes = new();
    private readonly List<Node3D> _errandBoardNodes = new();
    private string _liveSig = "";

    private void BuildLivingWorld()
    {
        _liveRoot = new Node3D { Name = "LivingWorld" };
        _town.Root.AddChild(_liveRoot);
        _cruisers.Clear();
        _errandParcels.Clear();
        _tapePickups.Clear();
        _saturdayOnlyNodes.Clear();
        _errandBoardNodes.Clear();

        BuildTrafficVehicles();
        BuildBusStops();
        BuildErrands();
        BuildSaturdayMarket();
        BuildCollectibleTapes();

        SyncLivingWorld();
    }

    // ============================================================================================
    // 1. MOVING 1980s ROAD TRAFFIC (Route 42 Bus, Royal Post Van, Dawn Milk Float)
    // ============================================================================================
    private void BuildTrafficVehicles()
    {
        // Route 42 Country Bus: shuttles smoothly between Town & Eastgate along the real coastal road
        AddRoadCruiser("Route42Bus", "vehicle.bus-80s", "road-town-eastgate", speedMps: 9.5f, startFrac: 0.12f, laneOffsetM: -1.65f);

        // Classic Red Royal Post Van: runs the country road between Town & Hollow Farm
        AddRoadCruiser("RoyalPostVan", "vehicle.post-van", "road-town-farm", speedMps: 8.8f, startFrac: 0.35f, laneOffsetM: -1.55f);

        // Dawn Electric Milk Float: gentle loop along Main Street
        var mainStPts = new List<Vector3>();
        for (float e = -34f; e <= 64f; e += 4f)
            mainStPts.Add(TownBuilder.Place(_planet, _planet.Town, e, TownBuilder.StreetSouth - 1.55f, 0f, 0.02f).Origin);
        AddCustomCruiser("MainStMilkFloat", "vehicle.milk-float", mainStPts, speedMps: 3.8f, startFrac: 0.28f);
    }

    private void AddRoadCruiser(string name, string propId, string roadId, float speedMps, float startFrac, float laneOffsetM)
    {
        var road = _planet.Roads.FirstOrDefault(r => r.Id == roadId);
        if (road is null || road.Points.Count < 4) return;

        float R = (float)_planet.RadiusM;
        var raw = new List<Vector3>(road.Points.Count);
        foreach (var p in road.Points)
        {
            var dir = PlanetBuilder.ToGodot(p).Normalized();
            raw.Add(dir * (R + (float)_planet.Height(p) + 0.04f));
        }

        // Trim first/last 2 points so vehicles turn cleanly just outside town junctions, and offset slightly to left lane
        int start = Math.Min(2, raw.Count - 2);
        int end = Math.Max(start + 2, raw.Count - 2);
        var pts = new List<Vector3>();
        for (int i = start; i < end; i++)
        {
            var cur = raw[i];
            var next = raw[Math.Min(i + 1, end - 1)];
            var up = cur.Normalized();
            var fwd = (next - cur);
            fwd = (fwd - up * fwd.Dot(up));
            if (fwd.LengthSquared() < 1e-4f) continue;
            var left = up.Cross(fwd.Normalized()).Normalized();
            var shifted = (cur + left * laneOffsetM).Normalized();
            double h = _planet.Height(new V3(shifted.X, shifted.Y, shifted.Z));
            pts.Add(shifted * (R + (float)h + 0.04f));
        }
        if (pts.Count < 2) return;
        AddCustomCruiser(name, propId, pts, speedMps, startFrac);
    }

    private void AddCustomCruiser(string name, string propId, List<Vector3> pts, float speedMps, float startFrac)
    {
        if (pts.Count < 2) return;
        var host = new Node3D { Name = name };
        host.AddChild(Props.Make(propId));
        var head = new OmniLight3D
        {
            Name = "Headlight",
            Position = new Vector3(0, 0.9f, 2.6f),
            LightColor = new Color(1.0f, 0.92f, 0.72f),
            LightEnergy = 0f,
            OmniRange = 9f,
        };
        host.AddChild(head);
        _liveRoot!.AddChild(host);

        var cum = new float[pts.Count];
        float total = 0f;
        for (int i = 1; i < pts.Count; i++)
        {
            total += pts[i - 1].DistanceTo(pts[i]);
            cum[i] = total;
        }
        if (total < 1f) return;

        var cruiser = new RoadCruiser
        {
            Host = host,
            Waypoints = pts,
            SpeedMps = speedMps,
            DistM = total * Mathf.Clamp(startFrac, 0.02f, 0.98f),
            TotalLen = total,
            CumDist = cum,
            Headlight = head,
        };
        PositionCruiser(cruiser);
        _cruisers.Add(cruiser);
    }

    private static void PositionCruiser(RoadCruiser c)
    {
        float d = Mathf.Clamp(c.DistM, 0f, c.TotalLen);
        int seg = 0;
        while (seg < c.CumDist.Length - 2 && c.CumDist[seg + 1] < d) seg++;
        float segLen = Mathf.Max(0.01f, c.CumDist[seg + 1] - c.CumDist[seg]);
        float t = Mathf.Clamp((d - c.CumDist[seg]) / segLen, 0f, 1f);
        var pos = c.Waypoints[seg].Lerp(c.Waypoints[seg + 1], t);
        var up = pos.Normalized();
        var rawFwd = c.Dir > 0 ? (c.Waypoints[seg + 1] - c.Waypoints[seg]) : (c.Waypoints[seg] - c.Waypoints[seg + 1]);
        var fwd = rawFwd - up * rawFwd.Dot(up);
        if (fwd.LengthSquared() < 1e-6f) return;
        fwd = fwd.Normalized();
        // worldlife.py vehicles face +Z, so Basis(right, up, +fwd) points nose straight down the road!
        var right = up.Cross(fwd).Normalized();
        fwd = right.Cross(up).Normalized();
        c.Host.GlobalTransform = new Transform3D(new Basis(right, up, fwd), pos);
    }

    // ============================================================================================
    // 2. CATCHABLE ROUTE 42 BUS STOPS (prop.bus-timetable at every settlement shelter)
    // ============================================================================================
    private void BuildBusStops()
    {
        // Kettle Cross didn't have a shelter yet — add one so Route 42 serves all 6 mainland stops!
        if (_planet.SiteById("kettle-cross") is { } kc)
            PlaceProp(kc, "prop.bus-shelter", -10.0f, 14.6f, 180f, solidSize: new Vector3(3.3f, 2.4f, 1.5f));

        foreach (var stop in LivingWorldRules.BusStops)
        {
            if (_planet.SiteById(stop.SiteId) is not { } site) continue;
            // Stand the green Route 42 timetable post neatly 2.4m east of the bus shelter on the kerb, facing the road
            var host = PlaceLiveProp(site, "prop.bus-timetable", stop.East + 2.4f, stop.South - 1.2f, 180f);
            var inter = new Interactable
            {
                Name = $"BusStop_{stop.Id}",
                Position = new Vector3(0, 1.35f, 0),
                CollisionLayer = 2,
                CollisionMask = 0,
                Prompt = () =>
                {
                    if (!StoryGuideRules.IsWorldFeatureUnlocked(Sim.State, _content, WorldFeature.BusService))
                        return StoryGuideRules.LockedWorldNote(WorldFeature.BusService);
                    var dest = LivingWorldRules.CurrentBusDest(Sim.State, stop.Id);
                    return $"Route 42 Bus Stop ({stop.Name}) — next destination: {dest.Name} ([E] change stop)";
                },
                AltPrompt = () =>
                {
                    if (!StoryGuideRules.IsWorldFeatureUnlocked(Sim.State, _content, WorldFeature.BusService)) return null;
                    var dest = LivingWorldRules.CurrentBusDest(Sim.State, stop.Id);
                    return dest.Id == stop.Id ? null : $"Catch Route 42 Bus to {dest.Name} (${LivingWorldRules.BusFare} fare)";
                },
                OnUse = () =>
                {
                    if (!StoryGuideRules.IsWorldFeatureUnlocked(Sim.State, _content, WorldFeature.BusService))
                    {
                        Sfx.Play("ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                        _pip.Say(StoryGuideRules.LockedWorldNote(WorldFeature.BusService));
                        return;
                    }
                    var next = LivingWorldRules.CycleBusDest(Sim.State, stop.Id);
                    Sfx.Play("ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                    _pip.Say($"Route 42 timetable: selected {next.Name}. Press [R] to hop aboard (${LivingWorldRules.BusFare}).");
                },
                OnAlt = () =>
                {
                    var dest = LivingWorldRules.CurrentBusDest(Sim.State, stop.Id);
                    var (ok, _, msg) = LivingWorldRules.TakeBus(Sim.State, stop.Id, dest.Id);
                    if (!ok)
                    {
                        Sfx.Play("ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                        _pip.Say(msg);
                        return;
                    }
                    Sfx.Play("phone.ring", host.GlobalPosition + host.GlobalBasis.Y, db: -4, pitch: 1.55f);
                    if (_planet.SiteById(dest.SiteId) is { } destSite)
                    {
                        var land = TownBuilder.Place(_planet, destSite, dest.East + 2.35f, dest.South - 2.1f, 0f, 0.1f);
                        _player.PlaceAt(land.Origin, land.Basis.Z);
                        Sfx.Play("van.door", land.Origin);
                    }
                    _pip.Say(msg);
                    SyncWorldPack();
                },
            };
            inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.9f, 2.3f, 0.7f) } });
            host.AddChild(inter);
        }
    }

    // ============================================================================================
    // 3. DAILY COMMUNITY NOTICEBOARD ERRANDS (prop.errand-board + prop.errand-parcel drop spots)
    // ============================================================================================
    private void BuildErrands()
    {
        // Place a bright yellow Local Errands mini-board right beside each town's community noticeboard
        (string SiteId, float East, float South, float Yaw)[] boards =
        {
            ("town-start",   72.3f,  10.6f,   0f),
            ("eastgate",      7.8f,  14.4f, 180f),
            ("wrenfold",     -0.2f,  14.4f, 180f),
            ("kettle-cross",  1.8f,  14.4f, 180f),
            ("highmoor",     -6.2f,  14.4f, 180f),
            ("millbrook",     1.8f,  14.4f, 180f),
            ("farland",      -0.2f,  14.4f, 180f),
        };
        foreach (var (siteId, east, south, yaw) in boards)
        {
            if (_planet.SiteById(siteId) is not { } site) continue;
            var host = PlaceLiveProp(site, "prop.errand-board", east, south, yaw);
            var inter = new Interactable
            {
                Name = $"ErrandBoard_{siteId}",
                Position = new Vector3(0, 1.25f, 0),
                CollisionLayer = 2,
                CollisionMask = 0,
                Prompt = () =>
                {
                    if (LivingWorldRules.ErrandDoneToday(Sim.State))
                        return "Local Errands Board — today's errand complete! Check back tomorrow morning";
                    var active = LivingWorldRules.ActiveErrand(Sim.State);
                    if (active is not null)
                        return $"Active Errand: {active.Title} ({active.Area} · ${active.Reward})";
                    var today = LivingWorldRules.ErrandForDay(Sim.State);
                    return $"Pin Today's Errand: {today.Title} ({today.Area} · pays ${today.Reward})";
                },
                OnUse = () =>
                {
                    var (ok, msg) = LivingWorldRules.AcceptErrand(Sim.State);
                    Sfx.Play(ok ? "paper.page" : "ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                    _pip.Say(msg);
                    SyncLivingWorld();
                },
            };
            inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.9f, 1.7f, 0.5f) } });
            host.AddChild(inter);
            _errandBoardNodes.Add(host);
        }

        // Place twine-tied errand parcels at every errand's destination (shown whenever that errand is active!)
        foreach (var errand in LivingWorldRules.Errands)
        {
            if (_planet.SiteById(errand.SiteId) is not { } site) continue;
            var host = PlaceLiveProp(site, "prop.errand-parcel", errand.East, errand.South, 18f);
            var inter = new Interactable
            {
                Name = $"ErrandTarget_{errand.Id}",
                Position = new Vector3(0, 0.25f, 0),
                CollisionLayer = 2,
                CollisionMask = 0,
                Prompt = () => $"Complete Errand: {errand.Title} (+${errand.Reward})",
                CanUse = () => LivingWorldRules.ActiveErrand(Sim.State)?.Id == errand.Id,
                OnUse = () =>
                {
                    var (ok, msg) = LivingWorldRules.CompleteErrand(Sim.State, errand.Id);
                    if (ok)
                    {
                        Sfx.Play("work.done", host.GlobalPosition + host.GlobalBasis.Y);
                        _pip.Say(msg);
                        SyncGearStats();
                        SyncWorldPack();
                    }
                },
            };
            inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.95f, 0.85f, 0.95f) } });
            host.AddChild(inter);
            _errandParcels[errand.Id] = (host, inter);
        }
    }

    // ============================================================================================
    // 4. SATURDAY VILLAGE MARKET & FETE (Town Square pop-up + Millbrook Stalls + Wrenfold Fete)
    // ============================================================================================
    private void BuildSaturdayMarket()
    {
        // Pop-up Saturday Market Stall & Bunting Arch inside Main Street Town Park (wide-open green, Saturdays only!)
        var townStall = PlaceLiveProp(_planet.Town, "landmark.market-stall", -77.5f, -13.5f, 0f);
        var townArch = PlaceLiveProp(_planet.Town, "prop.bunting-arch", -77.5f, -9.8f, 0f);
        AttachMarketCounter(townStall, "Town Park Saturday Market", new Vector3(0, 1.15f, 1.1f), saturdayOnly: true);
        _saturdayOnlyNodes.Add(townStall);
        _saturdayOnlyNodes.Add(townArch);

        // Millbrook permanent Market Stalls: always standing, open for bargains on Saturdays!
        if (_planet.SiteById("millbrook") is { } mb)
        {
            var mbCounter = new Node3D { Name = "MillbrookMarketHost", Transform = TownBuilder.Place(_planet, mb, -52.8f, -4.5f, 0f) };
            _liveRoot!.AddChild(mbCounter);
            AttachMarketCounter(mbCounter, "Millbrook Saturday Market", new Vector3(0, 1.15f, 1.2f), saturdayOnly: false);
        }

        // Wrenfold Fete Tent: open for bargains on Saturdays!
        if (_planet.SiteById("wrenfold") is { } wf)
        {
            var wfCounter = new Node3D { Name = "WrenfoldFeteHost", Transform = TownBuilder.Place(_planet, wf, 28.0f, -21.0f, -15f) };
            _liveRoot!.AddChild(wfCounter);
            AttachMarketCounter(wfCounter, "Wrenfold Village Fete", new Vector3(0, 1.25f, 2.7f), saturdayOnly: false);
        }
    }

    private void AttachMarketCounter(Node3D host, string marketName, Vector3 localPos, bool saturdayOnly)
    {
        var inter = new Interactable
        {
            Name = $"Market_{marketName.Replace(" ", "")}",
            Position = localPos,
            CollisionLayer = 2,
            CollisionMask = 0,
            CanUse = () => !saturdayOnly || LivingWorldRules.IsMarketDay(Sim.State),
            Prompt = () => LivingWorldRules.IsMarketDay(Sim.State)
                ? $"{marketName} — buy Saturday surplus telecom bundle (${LivingWorldRules.MarketBundlePrice})"
                : $"{marketName} — packed up for the week (reopens Saturday!)",
            AltPrompt = () => LivingWorldRules.IsMarketDay(Sim.State)
                ? $"Buy fresh jam scone & lemonade (${LivingWorldRules.MarketSconePrice}, +Morning Pump & Cardio)"
                : null,
            OnUse = () =>
            {
                var (ok, msg) = LivingWorldRules.BuyMarketBundle(Sim.State);
                var p = host.GlobalPosition + host.GlobalBasis.Y;
                Sfx.Play(ok ? "work.done" : "ui.click", p);
                if (ok)
                {
                    Juice.RingPulse(p, new Color(1.0f, 0.82f, 0.24f), 1.6f, 0.5f, host.GlobalBasis.Y);
                    Juice.ConfettiBurst(p, 16);
                    Juice.PopScale(host, 1.12f, 0.24f);
                    TownVoice.SayAt("market", p, 12f, 22f);
                }
                _pip.Say(msg);
                SyncGearWorld();
                SyncGearStats();
                SyncWorldPack();
            },
            OnAlt = () =>
            {
                var (ok, msg) = LivingWorldRules.BuyMarketScone(Sim.State);
                Sfx.Play(ok ? "work.done" : "ui.click", host.GlobalPosition + host.GlobalBasis.Y);
                _pip.Say(msg);
                SyncGearStats();
                SyncWorldPack();
            },
        };
        inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(3.0f, 1.8f, 1.0f) } });
        host.AddChild(inter);
    }

    // ============================================================================================
    // 5. 5 COLLECTIBLE 1980s WALKMAN CASSETTE TAPES (prop.cassette-tape across the planet)
    // ============================================================================================
    private void BuildCollectibleTapes()
    {
        foreach (var tape in LivingWorldRules.CollectibleTapes)
        {
            if (_planet.SiteById(tape.SiteId) is not { } site) continue;
            var host = new Node3D { Name = $"Tape_{tape.Id}", Transform = TownBuilder.Place(_planet, site, tape.East, tape.South, 0f, 0.35f) };
            var vis = Props.Make("prop.cassette-tape");
            host.AddChild(vis);

            var inter = new Interactable
            {
                Name = $"Pickup_{tape.Id}",
                Position = new Vector3(0, 0.14f, 0),
                CollisionLayer = 2,
                CollisionMask = 0,
                Prompt = () => $"Pick up 1980s Walkman cassette: '{tape.Title}'",
                CanUse = () => !LivingWorldRules.HasTape(Sim.State, tape.Id),
                OnUse = () =>
                {
                    var (ok, msg) = LivingWorldRules.CollectTape(Sim.State, tape.Id);
                    if (ok)
                    {
                        var p = host.GlobalPosition + host.GlobalBasis.Y * 0.35f;
                        Sfx.Play("pickup.tape.sparkle", p);
                        Juice.Sparks(p, host.GlobalBasis.Y, 22, new Color(1.0f, 0.86f, 0.26f), big: true);
                        Juice.ArcFlash(p, new Color(1.0f, 0.82f, 0.32f), 4.4f, 0.32f, 5.5f);
                        Juice.RingPulse(p, new Color(1.0f, 0.82f, 0.24f), 1.85f, 0.62f, host.GlobalBasis.Y);
                        Juice.ConfettiBurst(p, 20);
                        Juice.PunchShake(0.055f, 0.16f);
                        _pip.Say(msg);
                        SyncGearStats();
                        SyncWorldPack();
                    }
                },
            };
            inter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.6f, 0.5f, 0.45f) } });
            host.AddChild(inter);
            _liveRoot!.AddChild(host);
            _tapePickups[tape.Id] = (host, vis, inter);
        }
    }

    // ============================================================================================
    // 6. REMOTE ANSWERING MACHINE CHECK (Red Phone Box [R] or 1988 Brick Mobile [P])
    // ============================================================================================
    private void CheckMachineRemotely(string via)
    {
        bool took = false;
        string? signed = null;
        if (Sim.State.MessagesWaiting > 0)
        {
            var c = Sim.TakeEnquiry();
            took = true;
            signed = c?.Name;
        }
        var (_, msg) = LivingWorldRules.RemotePulseSummary(Sim.State, _content, via, took, signed);
        Sfx.Play(took ? "phone.ring" : "ui.click", _player.GlobalPosition, db: -5, pitch: 1.15f);
        _pip.Say(msg);
        SyncWorldPack();
    }

    // ============================================================================================
    // PER-FRAME UPDATES & LIVE SYNC
    // ============================================================================================
    private void TickLivingWorld(float dt)
    {
        bool duskLights = Hour < 6.5f || Hour > 19.5f;
        foreach (var c in _cruisers)
        {
            if (c.PauseLeft > 0f)
            {
                c.PauseLeft -= dt;
                continue;
            }
            c.DistM += c.Dir * c.SpeedMps * dt;
            if (c.DistM >= c.TotalLen)
            {
                c.DistM = c.TotalLen;
                c.Dir = -1;
                c.PauseLeft = 2.5f;
            }
            else if (c.DistM <= 0f)
            {
                c.DistM = 0f;
                c.Dir = 1;
                c.PauseLeft = 2.5f;
            }
            PositionCruiser(c);
            if (c.Headlight is not null && IsInstanceValid(c.Headlight))
                c.Headlight.LightEnergy = duskLights ? 2.2f : 0f;
        }

        // Gentle spin & hover on uncollected Walkman cassette tapes so they glint in the sun
        float t = (float)Time.GetTicksMsec() * 0.001f;
        foreach (var (_, (host, vis, _)) in _tapePickups)
        {
            if (!host.Visible || !IsInstanceValid(vis)) continue;
            vis.RotationDegrees = new Vector3(0f, (t * 48f) % 360f, 0f);
            vis.Position = new Vector3(0f, Mathf.Sin(t * 2.4f) * 0.04f, 0f);
        }
    }

    private void SyncLivingWorld()
    {
        if (_liveRoot is null) return;
        var s = Sim.State;
        bool errandsOpen = StoryGuideRules.IsWorldFeatureUnlocked(s, _content, WorldFeature.DailyErrands);
        bool tapesOpen = StoryGuideRules.IsWorldFeatureUnlocked(s, _content, WorldFeature.WalkmanTapes);
        bool marketOpen = StoryGuideRules.IsWorldFeatureUnlocked(s, _content, WorldFeature.SaturdayMarket);
        bool isSat = marketOpen && LivingWorldRules.IsMarketDay(s);
        string activeErrand = LivingWorldRules.ActiveErrand(s)?.Id ?? "";
        string sig = $"{s.Day}|{s.ActIndex}|{errandsOpen}|{tapesOpen}|{isSat}|{activeErrand}|{s.Living.TapesFound.Count}";
        if (sig == _liveSig) return;
        _liveSig = sig;

        foreach (var b in _errandBoardNodes)
            if (IsInstanceValid(b)) b.Visible = errandsOpen;

        foreach (var (eid, (host, inter)) in _errandParcels)
        {
            bool show = errandsOpen && eid == activeErrand;
            host.Visible = show;
            inter.CollisionLayer = show ? 2u : 0u;
        }

        foreach (var (tid, (host, _, inter)) in _tapePickups)
        {
            bool remaining = tapesOpen && !LivingWorldRules.HasTape(s, tid);
            host.Visible = remaining;
            inter.CollisionLayer = remaining ? 2u : 0u;
        }

        foreach (var node in _saturdayOnlyNodes)
            if (IsInstanceValid(node)) node.Visible = isSat;
    }

    private Node3D PlaceLiveProp(Site site, string propId, float east, float south, float yawDeg)
    {
        var node = new Node3D { Name = $"Live_{propId.Replace('.', '_')}_{(int)east}_{(int)south}", Transform = TownBuilder.Place(_planet, site, east, south, yawDeg) };
        node.AddChild(Props.Make(propId));
        _liveRoot!.AddChild(node);
        return node;
    }

    /// <summary>--shots=live showcase: Route 42 bus stop + moving traffic, Saturday market & errand board, parcel & cassette tape.</summary>
    private async Task LiveShots(string path, Camera3D cam)
    {
        var s = Sim.State;
        s.ActIndex = Math.Max(s.ActIndex, 2);
        s.Day = 7; // Saturday (1983-01-08) so Saturday Market & bunting arch are open!
        s.Cash += 2000;
        LivingWorldRules.AcceptErrand(s);
        // Also force the Main St garage errand visible for the close-up shot
        s.Living.ActiveErrandId = "errand.bakery-bread";
        s.Living.ErrandDay = s.Day;
        _liveSig = "";
        SyncLivingWorld();

        // Position Route 42 bus visibly near Main Street Bus Stop for the hero shot
        if (_cruisers.Count > 0)
        {
            _cruisers[0].DistM = 6f;
            _cruisers[0].Dir = 1;
            PositionCruiser(_cruisers[0]);
        }

        cam.Current = true;
        string stem = path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? path[..^4] : path;
        async Task Take(string suffix, Transform3D at, Vector3 lookAt)
        {
            cam.GlobalTransform = at;
            cam.LookAt(lookAt, at.Origin.Normalized());
            await Frames(3);
            GetViewport().GetTexture().GetImage().SavePng(stem + suffix + ".png");
            GD.Print($"SHOT {stem}{suffix}.png");
        }

        // 1. Main Street Route 42 Bus Stop, Shelter & Timetable Post
        await Take("-live-busstop",
            TownBuilder.Place(_planet, _planet.Town, -5.0f, 17.5f, 0f, 1.9f),
            TownBuilder.Place(_planet, _planet.Town, -9.0f, 23.0f, 0f, 1.3f).Origin);

        // 2. Town Park Saturday Market Stall & Bunting Arch (wide-open green behind Bandstand)
        await Take("-live-market",
            TownBuilder.Place(_planet, _planet.Town, -69.0f, -3.5f, 0f, 2.5f),
            TownBuilder.Place(_planet, _planet.Town, -75.0f, -12.5f, 0f, 1.5f).Origin);

        // 3. Active Errand Parcel on Main Street (Dot Brennan's gate) & Milk Float cruising past
        await Take("-live-errand",
            TownBuilder.Place(_planet, _planet.Town, -20.2f, 13.4f, 0f, 1.15f),
            TownBuilder.Place(_planet, _planet.Town, -22.0f, 11.2f, 0f, 0.25f).Origin);

        // 4. Collectible 1980s Walkman Cassette Tape by Hollow Farm Windmill
        if (_planet.SiteById("farm-hollow") is { } hf)
            await Take("-live-tape",
                TownBuilder.Place(_planet, hf, -18.5f, -19.8f, 0f, 0.95f),
                TownBuilder.Place(_planet, hf, -20.0f, -21.5f, 0f, 0.45f).Origin);

        GD.Print("LIVE SHOTS OK");
    }
}
