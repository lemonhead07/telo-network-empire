using Godot;
using Telo.Game.Player;
using Telo.Game.World;
using Telo.Game.World.Verbs;
using Telo.Sim.Act;
using Telo.Sim.Ledger;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Net;
using Telo.Sim.Town;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// The walking player (spine step 7): the script player's brain (<see cref="Bot"/>) in the player's body.
/// The bot picks the next action from the sim; this file performs it in the world the way a person would:
/// walking, driving, carrying kit off the van, and holding E on the actual things. It decides nothing itself.
///   godot --path game -- --autoplay                    watch it play the first hour
///   godot --path game -- --autoplay=/abs/dir           ...and save photos and a log there
///   extra: --autoplay-until=demo (with --demo)   --autoplay-until=fixed (with --autoplay-fault)   --autoplay-until=farm   --autoplay-minutes=30
/// </summary>
public partial class GameRoot
{
    private string? _autoDir;
    private int _shotN, _assists;
    private double _lastShot;
    private string _autoWhy = "";
    private readonly HashSet<string> _shotKinds = new();
    private readonly List<string> _autoLog = new();

    private ActorState Me => Sim.Actor("player");

    /// <summary>A repair as a careful repairer does it (HO4): the handset, the line out from the socket to the part at fault, redo, listen.</summary>
    private async Task AutoRepair(LotView lot, InstallSite site)
    {
        if (!site.Repairing) await Use(lot.Door);
        if (!Sim.Repairs.TryGetValue(lot.Lot.Id, out var job)) return;
        if (!job.Heard) await Use(site.Phone);
        foreach (var step in RepairJob.Line)
        {
            if (job.Found) break;
            if (site.CheckSpotFor(step) is { } c) await Use(c);
        }
        if (job.Found && !job.Redone && site.CheckSpotFor(job.At) is { } fix) await Use(fix);
        if (job.Redone) await Use(site.Phone);
    }

    /// <summary>A callback at the spot (HO4): in at the door, then the sheet's one pale mark.</summary>
    private async Task AutoCallback(LotView lot, InstallSite site)
    {
        if (JobSheets.CallbackAt(Sim.State, lot.Lot.Id) is not { } sheet) return;
        if (!site.CallingBack) await Use(lot.Door);
        if (site.StandardSpot(sheet.Callback!) is { } spot) await Use(spot);
    }

    private async Task RunAutoplay(string? dir, string[] args)
    {
        _autoDir = dir;
        if (dir is not null) DirAccess.MakeDirRecursiveAbsolute(dir);
        string until = args.FirstOrDefault(a => a.StartsWith("--autoplay-until="))?.Split('=')[1] ?? "hour";
        float minutes = args.FirstOrDefault(a => a.StartsWith("--autoplay-minutes=")) is { } mn ? float.Parse(mn.Split('=')[1]) : 30f;
        Me.OnSiteOverride = KitInWorkArea;
        // --autoplay-teleport (development): the van jumps to where it's going instead of driving, so the run is all work
        _teleport = args.Contains("--autoplay-teleport");
        // --autoplay-all-projects (with --autoplay-sample): every project is played in full, the other jobs one in X (the long video)
        _allProjects = args.Contains("--autoplay-all-projects");
        _sample = args.FirstOrDefault(a => a.StartsWith("--autoplay-sample=")) is { } smp && int.TryParse(smp.Split('=')[1], out int x) ? Math.Max(1, x) : 1;
        await Frames(40);
        // --autoplay-fault (development, HO4): a fault in the junction box of the first customer's line, to see a repair played
        if (args.Contains("--autoplay-fault") && Sim.State.Customers.FirstOrDefault(c => c.Live && c.Installed && c.LotId is not null
                && _town.Lots.Any(l => l.Lot.Id == c.LotId && l.Install is not null)) is { } broken)
        {
            Sim.State.Faults.Add(new Fault { Id = _planted = Sim.State.NewId("fault"), CustomerId = broken.Id, Text = "a damp terminal in the junction box", Source = "install", OpenedDay = Sim.State.Day, Stage = InstallStep.JunctionBox });
            Note($"   PLANTED a fault at {broken.Name}'s ({broken.LotId})");
        }
        // --autoplay-wetjoint (development, FX1): a wet joint at the second terminal of the busiest landed cable, to see it found and fixed
        if (args.Contains("--autoplay-wetjoint") && Telo.Sim.Net.SwitchRules.Landed(Sim.State, _content)
                .Where(k => Telo.Sim.Net.StreetFaults.Terminals(k) >= 2)
                .OrderByDescending(k => Sim.State.Customers.Count(c => c.Live && Telo.Sim.Net.SwitchRules.PairOf(Sim.State, _content, c)?.Cable.Id == k.Id)).FirstOrDefault() is { } wetCable)
        {
            Sim.State.StreetFault = new StreetFault { CableId = wetCable.Id, Terminal = 1, Day = Sim.State.Day };
            _wetPlanted = true;
            Note($"   PLANTED a wet joint at {Telo.Sim.Net.StreetFaults.PitName(wetCable, 1)} ({Telo.Sim.Net.StreetFaults.Dead(Sim.State, _content).Count} dead)");
        }
        // --autoplay-build=<project>[,<project>...] (development, the long video): those projects built by decree before the run,
        // to film the act past one the bot can't get through (the cold store, beside Eastgate's second trunk: IDEAS)
        if (args.FirstOrDefault(a => a.StartsWith("--autoplay-build=")) is { } pre)
        {
            foreach (string pid in pre["--autoplay-build=".Length..].Split(','))
                if (_content.Project(pid) is { } def) { Telo.Sim.Build.ProjectRules.GodBuild(Sim.State, _content, def); Note($"   (built by decree before the run: {def.Name})"); }
            SyncProjects(); RefreshViews();
        }
        await Snap("start", force: true);
        // --autoplay-goto=<place>[,<place>...] (development): make the trips, the way the body makes every trip, and say where each
        // ended up (e.g. --from=act4 --autoplay-goto=lot-fl-n1: down to the jetty, over on the ferry, up to the pub's door).
        // in:<lot> walks into that house (its door opened, as for a job) and stands in the front room.
        if (args.FirstOrDefault(a => a.StartsWith("--autoplay-goto=")) is { } trip)
        {
            await Physics(30);   // the roads and jetties are built once physics is up
            bool all = true;
            foreach (string dest in trip["--autoplay-goto=".Length..].Split(','))
            {
                int startMin = Sim.State.Day * 1440 + Sim.State.Minute, assistsBefore = _assists;
                ulong t0 = Time.GetTicksMsec();
                bool ok;
                float off;
                if (dest == "dump:hq")
                {
                    // every solid thing in your room, in the room's own frame (which one stands in front of the timesheet?)
                    foreach (var b in _town.Hq.FindChildren("*", "StaticBody3D", true, false).OfType<StaticBody3D>())
                        foreach (var cs in b.GetChildren().OfType<CollisionShape3D>())
                            GD.Print($"HQ BODY {b.GetParent()?.Name}/{b.Name} layer {b.CollisionLayer} at {_town.Hq.ToLocal(cs.GlobalPosition):0.00} {(cs.Shape is BoxShape3D bx ? $"size {bx.Size:0.00}" : cs.Shape?.GetType().Name)}");
                    continue;
                }
                if (dest.StartsWith("at:"))
                {
                    // put down there as a fast run's LineUpWorld does (40 cm up), to see whether the body walks off from it
                    var at = dest == "at:van" ? _van.GlobalPosition - _van.GlobalBasis.X * 2.4f : WorldOf(dest[3..]);
                    _player.PlaceAt(at + at.Normalized() * 0.4f, _player.Forward);
                    await Physics(10);
                    GD.Print($"AUTOPLAY PUT {dest}: floor={_player.IsOnFloor()} {Bumped()}");
                    continue;
                }
                if (dest.StartsWith("walk:"))
                {
                    // on foot whatever the distance, the van left where it is (the script player's walk home from a far village)
                    var to = WorldOf(dest[5..]);
                    if (_roadNet is null) _roadNet = new RoadNet(_planet, _town, GetWorld3D().DirectSpaceState, new Godot.Collections.Array<Rid> { _van.GetRid(), _player.GetRid() });
                    var road = _roadNet.Route(_player.GlobalPosition, to);
                    GD.Print($"AUTOPLAY ROAD {road.Count} points, first {(road.Count > 0 ? road[0].DistanceTo(_player.GlobalPosition) : -1):0} m away, {_player.GlobalPosition.DistanceTo(to):0} m in all");
                    await WalkTo(to, 1.0f);
                    off = (BodyPos() - to).Length();
                    ok = off < 2.5f;
                }
                else if (dest.StartsWith("in:") && _town.Lots.FirstOrDefault(v => v.Lot.Id == dest[3..]) is { Install: not null } house)
                {
                    _devDoorsOpen.Add(house.Lot.Id);   // as if a job were on there, so the door stays open while the body walks in
                    OpenDoor(house, true);
                    await Physics(4);   // the door's shape is switched off at the next physics step
                    var inside = house.Body.ToGlobal(new Vector3(0, TownBuilder.HouseFloor + 0.1f, 0.5f));
                    await WalkTo(inside, 0.8f);
                    off = (BodyPos() - inside).Length();
                    ok = off < 1.5f && Indoors(house, BodyPos(), 0);
                }
                else
                {
                    await GoTo(dest);
                    if ((BodyPos() - WorldOf(dest)).Length() > 2.5f) await WalkTo(WorldOf(dest), 1.0f);   // parked: on foot to the door
                    off = (BodyPos() - WorldOf(dest)).Length();
                    ok = off < 6 && _planet.LandOf(PlanetBuilder.ToSim(BodyPos())) == Places.LandOf(_planet, Sim.Content, dest);
                }
                ok &= _assists == assistsBefore;
                all &= ok;
                await Snap("arrived", force: true);
                float van = (_van.GlobalPosition - BodyPos()).Length();
                GD.Print($"AUTOPLAY GOTO {(ok ? "OK" : "FAIL")}: {dest} {off:0.0} m from the door, van {van:0} m away, {Sim.State.Day * 1440 + Sim.State.Minute - startMin} game minutes, {(Time.GetTicksMsec() - t0) / 1000.0:0.0} s, assists={_assists - assistsBefore}");
            }
            if (_walkMap is not null) GD.Print($"WALKMAP queries={_walkMap.Queries}");
            if (_autoDir is not null) Godot.FileAccess.Open($"{_autoDir}/autoplay.txt", Godot.FileAccess.ModeFlags.Write)?.StoreString(string.Join("\n", _autoLog));
            GetTree().Quit(all ? 0 : 1);
            return;
        }

        ulong started = Time.GetTicksMsec();
        string last = ""; int same = 0;
        string Sig() => $"{Sim.State.Day}:{Sim.State.Minute / 20}:{Me.Place}:{Me.Holding}:{string.Join(",", Me.Kit)}:{Sim.State.Cash}:{string.Join(",", Sim.Installs.Values.Select(j => j.ElapsedMinutes))}:{string.Join(",", Sim.Benches.Values.Select(b => b.Task.ElapsedMinutes))}:{Sim.State.Customers.Count}:{Sim.State.Switch.Positions.Sum(p => p.Jumper + (p.TagRead ? 1 : 0))}:{Sim.State.ProjectsDone.Count}:{Sim.State.Projects.Values.Sum(p => p.Step * 100 + p.Click)}:{Sim.State.MessagesWaiting}:{Sim.State.Orders.Count}:{Sim.State.AdLevel}:{Sim.State.Down.Values.Sum(d => d.Prog.Step * 100 + d.Prog.Click)}";
        string before = "";
        // --autoplay-fast (development, with --autoplay-sample): everything but the jobs shown in full runs at the rules' speed,
        // like the script player, so a run sweeps through the acts; a job picked to show is played live in the world
        bool fast = args.Contains("--autoplay-fast") && _sample > 1;
        for (int i = 0; i < (fast ? 400000 : 4000); i++)
        {
            if (Done(until) || Time.GetTicksMsec() - started > minutes * 60000 || FilmFull) break;
            // many turns inside one frame (rules-speed paths that don't yield): let a frame pass now and then, and say so once
            if (Engine.GetProcessFrames() is var frameNow && frameNow == _spinFrame)
            {
                if (++_spin >= 200) { if (++_spinYields is 1 or 10 or 100 or 1000) Note($"   (200 turns in one frame x{_spinYields}, last {last}, {Sim.State.Date} {Clock.Text(Sim.State)}: letting a frame pass)"); await Physics(1); }
            }
            else { _spinFrame = frameNow; _spin = 0; }
            bool live = !fast || LiveJobOpen();
            if (live) SyncActor();
            // what's in reach: the world's answer while a job is shown live, the rules' own record at rules speed
            Me.OnSiteOverride = live ? KitInWorkArea : null;
            if (Sim.State.ActIndex != _actLogged)
            {
                _actLogged = Sim.State.ActIndex;
                var act = _content.Acts[Sim.State.ActIndex];
                _autoLog.Add($"===== Act {act.Index}: {act.Name} ({Sim.State.Date}, {Sim.State.TotalSubscribers} subscribers, ${Sim.State.Cash})");
                GD.Print("AUTO ", _autoLog[^1]);
                if (fast) await LineUpWorld();
                await Snap($"act{act.Index}", force: true);
            }
            // --autoplay-until=demo (DEMO1, with --demo): once the demo is played out, home to read its card on the desk
            if (until == "demo" && _demoCard is { Visible: true } && !_demoRead)
            {
                _autoLog.Add($"{Sim.State.Date} {Clock.Text(Sim.State)}  demo:card  — that's the demo: read the card on the desk");
                GD.Print("AUTO ", _autoLog[^1]);
                if (Me.Place != Places.Room) await GoTo(Places.Room);
                await Use(_demoCard);
                await Snap("demo-card", force: true);
                continue;
            }
            var (id, why) = Bot.Choose(Sim, Me, _planet);
            Meter(id, why);
            // --autoplay-until=planned (TIME2): the first early night fills tomorrow's timesheet first, so the next day is a
            // planned one (the script player plans only at its own bedtime, 21:45; planning every early night costs it hours)
            if (until == "planned" && id == "sleep" && _plannedDay < 0
                && Actions.For(Sim, Me, _planet).FirstOrDefault(x => x.Id == "plan:tomorrow") is { Ready: true })
                (id, why) = ("plan:tomorrow", $"{why}: plan tomorrow first (--autoplay-until=planned)");
            _autoWhy = why;
            _autoLog.Add($"{Sim.State.Date} {Clock.Text(Sim.State)}  {id}  — {why}");
            if (!fast || live) GD.Print("AUTO ", _autoLog[^1]);
            if (fast && !live)
            {
                if (SkipBySample(id)) continue;
                if (_liveKeys.Count > 0)
                {
                    // this one is shown in full: put the world where the rules are, then play it live
                    _autoLog.Add($"   (showing in full from {Sim.State.Date} {Clock.Text(Sim.State)})");
                    GD.Print("AUTO ", _autoLog[^1]);
                    await LineUpWorld();
                    SyncActor();
                    await Do(id);
                    await Snap(Kind(id));
                    continue;
                }
                if (!Actions.Perform(Sim, Me, _planet, id)) Actions.Perform(Sim, Me, _planet, "wait");
                if (i % 25 == 0) { RefreshViews(); SyncProjects(); await Physics(1); }
                continue;
            }
            string now = Sig();
            same = id == last && now == before ? same + 1 : 0; last = id; before = now;
            if (same >= 2 && id != "wait" && id != "sleep" && id != "evening:mind")   // waiting at the board in spells is not being stuck (EV1)
            {
                // the body tried twice and nothing changed: do it directly in the world and carry on (counted, never hidden)
                await Assist(id);
                // the same assist over and over (a place the body is never counted at): stop, rather than loop for hours
                _assistRun = id == _assistLast ? _assistRun + 1 : 1; _assistLast = id;
                if (_assistRun >= 2 && id.StartsWith("go:proj:") && _projects.TryGetValue(id[8..], out var pv))
                    Note($"   (after it: at {PlaceOf(BodyPos()) ?? "nowhere"}; {id[8..]} visible={pv.Visible} centre={(pv.GlobalPosition - BodyPos()).Length():0.0} m spot={(pv.Spot.GlobalPosition - BodyPos()).Length():0.0} m)");
                if (_assistRun >= 5) { Note($"   (the same assist five times running: {id}; stopping)"); break; }
                continue;
            }
            if (SkipBySample(id)) continue;
            var (planned, work, from) = ClockBefore(id);
            await Do(id);
            WatchJobClock(id, planned, work, from);
            await Snap(Kind(id));
        }

        await Snap("end", force: true);
        Meter(null, "");
        _interest.Finish(Sim.State.ActIndex);
        foreach (var line in _interest.Lines()) { _autoLog.Add($"INTEREST {line}"); GD.Print($"INTEREST {line}"); }   // DP2: where the real hours went, per act
        bool farm = Sim.Content.Premises.Values.Where(p => p.PoleLine is not null).All(p => LedgerRules.StatusOf(Sim.State, p.Id) == PromiseStatus.Served);
        string summary = $"AUTOPLAY {(Done(until) ? "OK" : "STOPPED")}: until={until} {Sim.State.Date} step={Onboarding.Current(Sim.State, _content)} act={Sim.State.ActIndex} subs={Sim.State.TotalSubscribers} cash={Sim.State.Cash} farm={farm} photos={_shotN} assists={_assists}";
        _autoLog.Add(summary);
        GD.Print(summary);
        Note($"SNAGS {_player.Snags} (the body caught on the ground's mesh and lifted free: SphereBody.Unsnag)");
        // HO1: work is done at points on things; any hold that still showed a bar is listed (talking and travelling may)
        GD.Print($"HOLD BARS {HoldBars.Count}{(HoldBars.Count > 0 ? ": " + string.Join(" | ", HoldBars) : "")}");
        // TIME2: every job on the clock, and every one-hold job, against its planned minutes (short = the clock covered less)
        Note($"JOB CLOCK jobs={_clockJobs} short={_clockShort}   WORK CLOCK holds={_workJobs} short={_workShort}");
        _autoLog.Add($"HOLD BARS: {string.Join(" | ", HoldBars)}");
        if (_autoDir is not null) Godot.FileAccess.Open($"{_autoDir}/autoplay.txt", Godot.FileAccess.ModeFlags.Write)?.StoreString(string.Join("\n", _autoLog));
        GetTree().Quit(Done(until) ? 0 : 1);
    }

    // DP2: the interest meter, fed each action the bot chose with the real seconds until the next choice
    private readonly Interest _interest = new();
    private (string Id, string Why)? _metered;
    private double _meteredAt;
    private void Meter(string? id, string why)
    {
        if (_metered is { } last)
            _interest.Record(last.Id, last.Why, Sim.RealSeconds - _meteredAt, Sim.State.ActIndex, Sim.State.Day, () => Interest.Options(Sim.State, _content));
        _metered = id is null ? null : (id, why);
        _meteredAt = Sim.RealSeconds;
    }

    private bool _teleport, _allProjects;
    private ulong _spinFrame; private int _spin, _spinYields;
    private int _actLogged = -1;
    private int _sample = 1, _jobsSeen;
    private readonly HashSet<string> _played = new();
    /// <summary>The job being shown in full right now (fast runs): ticket keys, a project or pole place; and a pole line's progress when it started.</summary>
    private readonly List<string> _liveKeys = new();
    private (int, int) _livePole;

    /// <summary>Is the job being shown in full still going? Its tickets open, its project unbuilt, its pole step not yet done.</summary>
    private bool LiveJobOpen()
    {
        if (_liveKeys.Count == 0) return false;
        var open = Telo.Sim.Work.StaffRules.Tickets(Sim.State, _content).Select(t => t.Key).ToHashSet();
        bool going = _liveKeys.Any(k =>
            Places.IsProject(k, out var pj) ? !Telo.Sim.Build.ProjectRules.Done(Sim.State, pj)
            : Places.IsPole(k, out var pid, out _) ? (Telo.Sim.Build.LineRules.ProgressOf(Sim.State, pid) is var l && (l.Planted, l.Strung) == _livePole)
            : open.Contains(k) && Telo.Sim.Plan.AppointmentRules.HouseWorkLeft(Sim.State, k))
            || Sim.Installs.Count + Sim.Benches.Count > 0;
        if (!going) { _autoLog.Add("   (back to fast)"); _liveKeys.Clear(); }
        return going;
    }

    /// <summary>Fast runs: put the world where the rules say things are. Kit back on the van, the van where it's parked, you beside it.</summary>
    private async Task LineUpWorld()
    {
        if (_van.Driven) ExitVan();
        foreach (var item in _cargo.Items.Where(i => i.Where != Carryable.Place.Van).ToList()) _cargo.Stow(item);
        Me.Kit.Clear(); Me.Holding = Tools.None;
        var vanAt = ParkOf(Me.VanAt) ?? WorldOf(Me.VanAt);
        _van.PlaceAt(vanAt + vanAt.Normalized() * 0.3f, _van.Forward);
        await Physics(5);
        var me = Me.Place == Me.VanAt ? _van.GlobalPosition - _van.GlobalBasis.X * 2.4f : WorldOf(Me.Place);
        _player.PlaceAt(me + me.Normalized() * 0.4f, _player.Forward);
        RefreshViews(); SyncProjects();
        await Physics(10);
    }

    /// <summary>
    /// --autoplay-sample=X (development): play one job in X in full, in the world; finish the rest by decree the moment the
    /// bot sets off for them, so a run gets through the game quickly but still shows every kind of job now and then.
    /// </summary>
    private bool SkipBySample(string id)
    {
        if (_sample <= 1 || !id.StartsWith("go:")) return false;
        string place = id[3..];
        var keys = Telo.Sim.Work.StaffRules.Tickets(Sim.State, _content)
            .Where(t => t.LotId == place && t.AssignedTo is null && Telo.Sim.Plan.AppointmentRules.HouseWorkLeft(Sim.State, t.Key))
            .Select(t => t.Key).ToList();
        bool pole = Places.IsPole(place, out var pid, out _);
        if (pole) keys.Add(place);
        if (Places.IsProject(place, out var projId) && _content.Project(projId) is { } projDef)
        {
            // a project is played in full one time in X like any job; otherwise it's built by decree (paid for, waits skipped)
            if (_played.Contains(place)) return false;
            if (_allProjects || ++_jobsSeen % _sample == 1) { _played.Add(place); _liveKeys.Add(place); _autoLog.Add($"   (playing this one in full: {projDef.Name})"); return false; }
            Telo.Sim.Build.ProjectRules.GodBuild(Sim.State, _content, projDef);   // pays for the parts unless they were bought at the Yard
            _autoLog.Add($"   (skipped by sample: {projDef.Name})");
            SyncProjects(); RefreshViews();
            return true;
        }
        if (keys.Count == 0 || keys.Any(_played.Contains)) return false;   // not a job, or one we're already playing
        if (++_jobsSeen % _sample == 1)
        {
            foreach (var k in keys) _played.Add(k);
            _liveKeys.AddRange(keys);
            if (pole) _livePole = (Telo.Sim.Build.LineRules.ProgressOf(Sim.State, pid).Planted, Telo.Sim.Build.LineRules.ProgressOf(Sim.State, pid).Strung);
            _autoLog.Add($"   (playing this one in full: {string.Join(", ", keys)})");
            return false;
        }

        foreach (var k in keys)
        {
            if (pole && _content.Premises.TryGetValue(pid, out var premise))
            {
                // the pole and the span back to the one before, by decree
                Telo.Sim.Build.LineRules.Plant(Sim.State, _planet, premise, Tools.All);
                while (Telo.Sim.Build.LineRules.CanString(Sim.State, _planet, premise) && Telo.Sim.Build.LineRules.ProgressOf(Sim.State, pid).Strung < Telo.Sim.Build.LineRules.ProgressOf(Sim.State, pid).Planted - 1)
                    Telo.Sim.Build.LineRules.String(Sim.State, _content, _planet, premise, Tools.All);
                if (Telo.Sim.Build.LineRules.ProgressOf(Sim.State, pid).Planted >= Telo.Sim.Build.LineRules.PoleSites(_planet, premise).Count)
                    while (Telo.Sim.Build.LineRules.CanString(Sim.State, _planet, premise)) Telo.Sim.Build.LineRules.String(Sim.State, _content, _planet, premise, Tools.All);
                _autoLog.Add($"   (skipped by sample: {k})");
            }
            else if (Sim.GodFinishTicket(k) is { } title) _autoLog.Add($"   (skipped by sample: {title})");
        }
        RefreshViews();
        return true;
    }

    private bool Done(string until) => until switch
    {
        // --autoplay-until=act3: play on until that act begins (the acts one after another)
        _ when until.StartsWith("act") && int.TryParse(until[3..], out int act) => Sim.State.ActIndex >= act,
        "farm" => Sim.Content.Premises.Values.Where(p => p.PoleLine is not null).All(p => LedgerRules.StatusOf(Sim.State, p.Id) == PromiseStatus.Served),
        // TIME2: the first hour, then a day planned the evening before, played through to the next morning
        "planned" => _plannedDay >= 0 && Sim.State.Day > _plannedDay,
        // --autoplay-until=demo (DEMO1): the demo's card on the desk has been picked up and read
        "demo" => _demoRead,
        // --autoplay-until=fixed (HO4): the fault --autoplay-fault planted is mended
        "fixed" => _planted is not null && Sim.State.Faults.All(f => f.Id != _planted),
        // --autoplay-until=dry (FX1): the wet joint --autoplay-wetjoint planted is found, re-made and proved
        "dry" => _wetPlanted && Sim.State.StreetFault is null,
        _ => Onboarding.Current(Sim.State, _content) == OnboardingStep.Free && Sim.State.LiveSubscribers >= 2 && Sim.Installs.Count == 0 && Sim.Benches.Count == 0,
    };

    // ---- TIME2: the clock against the timesheet ------------------------------------------------------
    private int _plannedDay = -1;
    private string? _planted;
    private bool _wetPlanted;
    private string? _assistLast;
    private int _assistRun;
    private string? _clockKey;
    private int _clockFrom, _clockPlanned, _clockJobs, _clockShort, _workJobs, _workShort;
    private int AbsMinute => Sim.State.Day * Clock.MinutesPerDay + Sim.State.Minute;

    /// <summary>Before an action: a one-hold job's planned minutes (Pace.Work, as the rules give them), and the clock now.</summary>
    private (int Minutes, bool Work, int From) ClockBefore(string id) =>
        Actions.For(Sim, Me, _planet).FirstOrDefault(x => x.Id == id) is { Ready: true, Pace: Pace.Work } act ? (act.Minutes, true, AbsMinute) : (0, false, AbsMinute);

    /// <summary>After an action: a job that came on the clock, a job that came off it (done or called off), a one-hold job done.</summary>
    private void WatchJobClock(string id, int planned, bool work, int from)
    {
        var j = Sim.State.OnJob;
        if (_clockKey is not null && j?.Key != _clockKey)
        {
            int covered = AbsMinute - _clockFrom;
            bool off = DayClock.Open(Sim.State, _clockKey);
            _clockJobs++;
            if (!off && covered < _clockPlanned) _clockShort++;
            Note($"   JOB CLOCK {_clockKey}: planned {_clockPlanned} min, the clock covered {covered}{(off ? " (called off)" : "")}");
            _clockKey = null;
        }
        if (j is not null && j.Key != _clockKey)
        {
            _clockKey = j.Key; _clockFrom = j.Day * Clock.MinutesPerDay + j.Start; _clockPlanned = j.Planned;
            Note($"   JOB CLOCK {j.Key}: on the clock from {Telo.Sim.Plan.PlanRules.Clock(j.Start)}, planned till {Telo.Sim.Plan.PlanRules.Clock(j.End)}");
        }
        if (work && planned > 0 && AbsMinute != from)
        {
            int passed = AbsMinute - from;
            _workJobs++;
            if (passed < planned) _workShort++;
            Note($"   WORK CLOCK {id}: planned {planned} min, the clock covered {passed}");
        }
    }

    // ---- performing one action --------------------------------------------------------------------
    private async Task Do(string id)
    {
        var parts = id.Split(':');
        var lot = _town.Lots.FirstOrDefault(l => l.Lot.Id == Me.Place);
        switch (parts[0])
        {
            case "go": await GoTo(id[3..]); break;
            case "take":
                var item = _cargo.Items.First(i => i.Tool.ToString() == parts[1]);
                await Use(item);
                if (_cargo.Held != item)
                {
                    Note($"   (took no {item.Name}: held {_cargo.Held?.Name ?? "nothing"}, it is {item.Where}, focus {_player.Focus?.Name ?? "none"}, {(item.GlobalPosition - _player.Camera.GlobalPosition).Length():0.00} m from the eye, van {(_van.ToLocal(_player.GlobalPosition)):0.0})");
                    await Snap("take-miss", force: true);
                }
                break;
            case "put":
                // hands are for carrying; the work area is for working. Put it down where the next step that needs it is done,
                // so it is in reach there, and the hands are free to fetch the next piece
                if (WorkArea(lot) is { } area)
                {
                    await WalkTo(area, 1.2f);
                    // set it down to one side, as a person would, not in front of the work (it hid the points it was fetched for)
                    var toWork = area - _player.GlobalPosition;
                    var aside = _player.Up.Cross(toWork);
                    if (aside.LengthSquared() > 0.01f) { _player.FaceTowards(aside); await Physics(2); }
                }
                _cargo.Drop();
                break;
            case "stow": await Use(_van.Door); break;
            case "messages": await Use(RoomProp("AnsweringMachine")); break;
            case "sleep": await Use(RoomProp("Bed")); break;
            case "plan":
                // evening is for planning tomorrow (the bot plans before bed, D63): the timesheet on the wall
                int planFor = PlanDay();
                await Use(_sheet.Hot);
                if (Sim.State.Plans.FirstOrDefault(p => p.Day == planFor && p.Who == "player") is { Slots.Count: > 0 } laid)
                {
                    if (_plannedDay < 0) _plannedDay = planFor;
                    Note($"   PLANNED {new Telo.Sim.Core.GameDate(planFor)}: " + string.Join("; ", laid.Slots.Select(x => $"{Telo.Sim.Plan.PlanRules.Clock(x.Start)} {x.Title} {x.Minutes} min{(x.Grey is null ? "" : $" ({x.Grey})")}")));
                }
                await Snap("timesheet", force: true);
                break;
            case "wait": await Seconds(10); break;
            case "install" when parts[1] == "do" && lot?.Install?.SpotFor(Enum.Parse<InstallStep>(parts[2])) is { } spot: await Use(spot); break;
            case "install" when parts[1] == "std" && lot?.Install?.StandardSpot(parts[2]) is { } sspot: await Use(sspot); break;
            case "install" when parts[1] == "test" && lot?.Install is { } site: await Use(site.Phone); break;
            case "install" when parts[1] == "sign" && lot?.Install is { } signSite: await Use(signSite.Sheet); break;
            case "repair" when lot?.Install is { } rsite: await AutoRepair(lot, rsite); break;       // HO4: inside, at the part that's wrong
            case "callback" when lot?.Install is { } csite: await AutoCallback(lot, csite); break;
            case "install" or "oddjob" or "knock" or "repair" or "callback" or "order" or "socket" or "lease" or "yard" when lot is not null: await Use(lot.Door); break;
            case "buy" when parts[1] == "item" && _shelfPiles.TryGetValue(parts[2], out var pile): await Use(pile); break;   // a box off Sol's shelf (CAL1)
            case "parcel" when _parcel is not null: await Use(_parcel); break;
            case "deload" when Sim.State.Customers.FirstOrDefault(x => x.Id == parts[1]) is { } dl && Telo.Sim.Net.SwitchRules.PairOf(Sim.State, _content, dl) is { } dp && _pits.TryGetValue(dp.Cable.Id, out var pit): await Use(pit); break;   // a coil pit (FIT1)
            case "post" when _catalogueProp is not null: await AtDesk(_catalogueProp, () => Lift(_cataloguePaper!), () => PutDownPaper(_cataloguePaper!), id); break;
            case "buy" when lot?.Counter is { } counter: await Use(counter, alt: parts[1] is "card" or "module" or "port"); break;
            case "bench" when lot is not null && _oddJobs.TryGetValue(lot.Lot.Id, out var bench): await Use(bench.Bench, alt: parts[1] == "thump"); break;
            case "switch": await SwitchWork(parts); break;
            case "fault" when parts[1] == "test" && Telo.Sim.Net.StreetFaults.Dead(Sim.State, _content).FirstOrDefault() is { } deadLine:   // FX1: the test set on a dead pair
                await WalkTo(_switch.GlobalPosition + _switch.GlobalBasis.Z * 1.0f, 0.4f);
                foreach (var key in new[] { "testset", _switch.PairKey(deadLine.Id), "testset" }) { await PressOnBoard(key); await Seconds(0.35f); }
                await Snap("fault-test", force: true);
                break;
            case "fault" when _joints.TryGetValue(Me.Place, out var joint): await Use(joint.Body); await Snap("fault-" + parts[1], force: true); break;   // a joint pit (FX1)
            case "evening" when parts[1] == "mind": await MindTheBoard(); break;
            case "evening": await EveningWork(); break;
            case "pole":
                var view = _lines.First().View;
                await Use(parts[1] == "plant" ? view.PlantSpot : view.StringSpot);
                break;
            case "card" or "port": await Use(_rack.Slot); break;
            case "net" when parts.Length >= 3 && _pillars.TryGetValue(parts[2], out var pu): await Use(pu.Body); break;   // NET1: pair gain or cut-over at the pillar
            case "storm" when Places.IsProject(Me.Place, out var downId) && _stormSites.TryGetValue(downId, out var storm):   // DP5: at the storm pit, as a person would
                if (StormVerbs().Live(storm.Repair)) await PlayVerb(storm.Verbs);
                else await Use(storm.View.Spot);
                break;
            case "project" when Places.IsProject(Me.Place, out var projId) && _projects.TryGetValue(projId, out var site):
                if (_verbSites.TryGetValue(projId, out var verbs) && VerbSite.IsLive(Sim.State, site.Def)) await PlayVerb(verbs);
                else await Use(site.Spot);
                break;
            case "ticket":
                var ticket = StaffRules.Tickets(Sim.State, _content).FirstOrDefault(t => t.Key == $"{parts[1]}:{parts[2]}");
                if (ticket is null) break;
                await WalkTo(_rail.GlobalPosition + _rail.GlobalBasis.Z * 1.0f, 0.5f);
                _rail.Use(ticket); SyncPaper();
                await Snap("ticket");
                if (_figures.Values.FirstOrDefault() is { } fig) await Use(fig.Hot);
                break;
            // paper is picked up and read in the bot's hands, then put back (IW1); the terminal is worked by looking at it
            case "invest": await AtDesk(RoomProp("Notebook"), () => Lift(_notebookPaper), () => PutDownPaper(_notebookPaper), id); break;
            case "recall": await AtDesk(RoomProp("Handset"), () => Lift(_almanacPaper), () => PutDownPaper(_almanacPaper), id); break;
            case "board": await AtDesk(_terminalUse, () => LookAtPoint(_boardScreen.GlobalPosition), () => _player.Camera.Rotation = Vector3.Zero, id); break;
            default:
                Actions.Perform(Sim, Me, _planet, id, advanceClock: false);
                RefreshViews();
                break;
        }
    }

    /// <summary>
    /// One click of a project step played as its verb (HO2), as a person would: whatever the verb says is next (the pole from
    /// the van, the cable end off the drum, the pair's end from the bundle, the instructions off the signpost), then the thing
    /// it goes to (the hole, the next clip, its terminal, the person), until the click lands. A verb that gets stuck is an assist.
    /// </summary>
    private async Task PlayVerb(VerbSite verbs)
    {
        var def = verbs.Def;
        // the site's own progress (a storm repair keeps its in the town's Down record, not with the projects)
        (int, int, bool) Mark() { var p = verbs.World.Prog(def); return (p.Step, p.Click, verbs.World.Built(def)); }
        verbs.Sync();
        var before = Mark();
        for (int guard = 0; guard < 6 && Mark() == before; guard++)
        {
            if (verbs.Next() is not { } it) { Note($"   (verb at {def.Name}: nothing to press, {verbs.Live?.Kind.ToString() ?? "no verb"})"); break; }
            // go to it first: what's in reach is judged where you stand (the end of a cable run is a long way from the toolbox)
            await WalkTo(it.GlobalPosition, 1.4f);
            string was = it.Prompt();
            if (!it.CanUse()) { Note($"   (verb at {def.Name}: {it.Name} says \"{was}\")"); break; }
            await Use(it);
            await Physics(2);
            if (Mark() == before && verbs.Next() == it && it.Prompt() == was) Note($"   (verb at {def.Name}: {it.Name} pressed, nothing changed: \"{was}\")");
        }
        if (Mark() != before) return;
        // stuck: do the click by decree so the run goes on, and count it
        _assists++;
        Note($"   (assist: the {verbs.Live?.Kind.ToString().ToLowerInvariant() ?? "verb"} at {def.Name} done by decree)");
        _verbHand.LetGo(quiet: true);
        int minutes = verbs.World.Minutes(def);
        bool did = Telo.Sim.Town.StormRules.Of(_content, def.Id) is { } downTown ? Sim.StormStep(downTown.Id, Tools.All) : Sim.ProjectStep(def, Tools.All);
        if (did) Worked(minutes);   // its minutes pass, as a click by hand's do
        SyncStorms();
        SyncProjects(); RefreshViews();
    }

    /// <summary>", 4 m from the road sign Fingerpost-…" when a sign's posts stand within 10 m (they are solid: did the van meet one?).</summary>
    private string NearestSign(Vector3 at)
    {
        var sign = _town.Root.GetChildren().OfType<Node3D>().Where(n => n.Name.ToString().StartsWith("Fingerpost-", StringComparison.Ordinal))
            .OrderBy(n => n.GlobalPosition.DistanceTo(at)).FirstOrDefault();
        return sign is not null && sign.GlobalPosition.DistanceTo(at) < 10 ? $", {sign.GlobalPosition.DistanceTo(at):0.0} m from the road sign {sign.Name}" : "";
    }

    /// <summary>A line for the run's log that is also printed (headless runs keep no log file).</summary>
    private void Note(string line) { _autoLog.Add(line); GD.Print("AUTO ", line); }

    private async Task Assist(string id)
    {
        _assists++; Note($"   (assist: {id})");
        var parts = id.Split(':');
        switch (parts[0])
        {
            case "take" when _cargo.Held is null: _cargo.PickUp(_cargo.Items.First(i => i.Tool.ToString() == parts[1])); break;
            case "put": _cargo.Drop(); break;
            case "stow": _cargo.StowHeld(); break;
            case "go": _player.PlaceAt(WorldOf(id[3..]) + WorldOf(id[3..]).Normalized() * 0.4f, _player.Forward); break;
            default:
                Actions.Perform(Sim, Me, _planet, id, advanceClock: false);
                RefreshViews();
                break;
        }
        await Physics(10);
    }

    /// <summary>A page on the desk or the Board's terminal: pick it up or look at it, let the rules do what its numbered line would, look at the result, put it back.</summary>
    private async Task AtDesk(Interactable prop, Action open, Action close, string id)
    {
        await WalkTo(prop.GlobalPosition, 1.3f);
        open();
        await Seconds(1.2f);
        Actions.Perform(Sim, Me, _planet, id, advanceClock: false);
        _notebook.Rebuild(); _almanac.Rebuild(); _board.Rebuild();
        await Seconds(1.2f);
        await Snap(Kind(id), force: true);
        close();
        await Seconds(0.5f);
    }

    /// <summary>The switchboard by hand: the crosshair turned onto each spot and E pressed, as the player does (IW2).</summary>
    private async Task SwitchWork(string[] parts)
    {
        await WalkTo(_switch.GlobalPosition + _switch.GlobalBasis.Z * 1.0f, 0.4f);   // stand at the board: it's worked under the crosshair (IW2)
        var s = Sim.State;
        string[] clicks = parts[1] switch
        {
            "read" => new[] { "probe", _switch.PairKey(parts[2]), "probe" },   // the probe straight to the pair (a person sweeps the strip)
            "test" => new[] { "testset", $"port:{parts[2]}", "testset" },
            "jumper" => Jumper(parts[2]),
            "throw" => new[] { "switch" },
            _ => Array.Empty<string>(),
        };
        // the frame's held jobs (HO1): the crosshair on the spot, E held for the work's minutes (a missed hold is tried again, then assisted, by the loop)
        string Code(string cableId) => _content.Cable(cableId)?.Code ?? "";
        switch (parts[1])
        {
            case "mend": await HoldOnBoard($"port:{parts[2]}"); break;
            case "module": await HoldOnBoard("panel"); break;   // the box carried in from the van first (the sim's bot fetches it)
            case "pairchange": await HoldOnBoard(_switch.PairKey(parts[2])); break;
            case "pull" when s.Switch.Positions.FirstOrDefault(p => p.CustomerId == parts[2]) is { JumperPair: >= 0 } stray:
                await PressOnBoard($"pair:{SwitchRules.PairOf(s, _content, SwitchRules.Who(s, stray))?.Cable.Code}:{stray.JumperPair}"); break;
            case "land" when _content.Cable(parts[2]) is { } k && SwitchRules.Stage(s, k) == LandStage.Mounted:
                await PressOnBoard($"tail:{k.Code}"); await Seconds(0.3f); await PressOnBoard($"land:{k.Code}"); break;   // the tail off its hook, dressed in
            case "land": await HoldOnBoard($"land:{Code(parts[2])}"); break;   // mount the strip, or punch the pairs down
            case "testpairs": await PressOnBoard("testset"); await HoldOnBoard($"land:{Code(parts[2])}"); await PressOnBoard("testset"); break;
        }
        foreach (var key in clicks)
        {
            await PressOnBoard(key);
            await Seconds(0.35f);
        }
        await Snap("switch-" + parts[1], force: parts[1] == "throw");
        // step back once nothing else needs doing here
        SyncActor();
        if (!Bot.Choose(Sim, Me, _planet).ActionId.StartsWith("switch:")) { _switch.EmptyHand(); _player.Camera.Rotation = Vector3.Zero; await Seconds(0.5f); }

        async Task HoldOnBoard(string key)
        {
            LookAtPoint(_switch.WorldPointFor(key));
            await Physics(3);
            float hold = _switch.Use.HoldSeconds();
            Input.ActionPress("interact");
            await Seconds(hold * 0.6f);
            await Snap("hold");
            await Seconds(hold * 0.4f + 0.3f);
            Input.ActionRelease("interact");
        }

        string[] Jumper(string cust)
        {
            var p = s.Switch.Positions.First(x => x.CustomerId == cust);
            int port = SwitchRules.KnownGood(s, p.AssignedPort) == false ? SwitchRules.SparePorts.First(i => SwitchRules.OnPort(s, i) is null) : p.AssignedPort;
            return new[] { "hook", _switch.PairKey(cust), $"port:{port}" };
        }
    }

    /// <summary>Stand at the board for a spell on an evening that's yours (EV1): the clock runs at its cruise there, and the bell will say when.</summary>
    private async Task MindTheBoard()
    {
        if ((BodyPos() - _switch.GlobalPosition).Length() > SwitchboardStation.NearM) await WalkTo(_switch.GlobalPosition + _switch.GlobalBasis.Z * 1.0f, 0.4f);
        LookAtPoint(_switch.WorldPointFor("port:0"));
        int until = Sim.State.Minute + Actions.MindMinutes;
        for (int i = 0; i < 200 && Sim.State.Minute < until && !EveningBoard.Ringing(Sim.State); i++) await Seconds(0.1f);
        await Snap("evening-mind");
    }

    /// <summary>
    /// The evening at the board by hand (EV1), as a player does it: stand at the board, pull each cord whose caller has hung
    /// up (or that sits in a quiet port), then a free cord off the shelf into each flashing port.
    /// </summary>
    private async Task EveningWork()
    {
        await WalkTo(_switch.GlobalPosition + _switch.GlobalBasis.Z * 1.0f, 0.4f);
        StandAtSwitchboard(1.0f);
        await Physics(4);
        var s = Sim.State;
        foreach (var line in s.Evening.Cords.Keys.Where(l => EveningBoard.OnLine(s, l) is null).OrderBy(l => l).ToList())
        {
            await PressOnBoard($"cord:{line}");
            await Seconds(0.3f);
        }
        foreach (var call in EveningBoard.RingingNow(s).ToList())
        {
            int free = EveningBoard.FreeLine(s);
            if (free < 0 || Telo.Sim.Net.SwitchRules.Pos(s, call.CustomerId) is not { Jumper: >= 0 } p) break;
            await PressOnBoard($"cord:{free}");
            await PressOnBoard($"port:{p.Jumper}");
            await Seconds(0.3f);
        }
        await Snap("evening");
        _switch.EmptyHand();
        _player.Camera.Rotation = Vector3.Zero;
    }

    // ---- moving the body --------------------------------------------------------------------------
    private async Task GoTo(string place)
    {
        // across the water (EA3b): down to the jetty (by van if it's with us), the ticket window, the crossing, then on from there
        string here = _planet.LandOf(PlanetBuilder.ToSim(BodyPos())), there = Places.LandOf(_planet, Sim.Content, place);
        if (here != there && _planet.CrossingBetween(here, there) is { } crossing
            && _quayViews.FirstOrDefault(v => v.Crossing == crossing && v.Quay.Land == here) is { } quay)
        {
            bool byVan = _cargo.Held is null && (_van.Driven || (_van.GlobalPosition - BodyPos()).Length() < 40);
            if (byVan) await Drive(quay.Park); else await WalkTo(quay.Arrive, 1.2f);
            await Use(quay.Hut);
            while (_sailing) await Physics(5);
            await Snap("ferry", force: true);
        }
        var target = WorldOf(place);
        // drive or walk by the same measure the brain used (place to place), so it never asks for the van to come over
        // and then walks there leaving it behind
        double brainDist = Places.DistanceM(_planet, Sim.Content, Me.Place, place);
        bool vanHere = _van.Driven || (_van.GlobalPosition - BodyPos()).Length() < 40;
        if (_cargo.Held is null && vanHere && brainDist > Places.DriveOverM)
        {
            await Drive(ParkOf(place) ?? target); Me.VanAt = place;
            if (HaldenPark(place) is not null) await WalkTo(target, 1.0f);   // from the data centre's car park, in through the doors
        }
        else await WalkTo(target, 1.0f);
        Me.Place = place;
    }

    /// <summary>
    /// The work area here: where the next step of the job is done (the eaves for the lead-in, the skirting for the cable,
    /// the bench for an odd job, the door for a repair, the pole). Kit put down here counts as on site when that step is done.
    /// Null when there's no job here: put it down where you stand.
    /// </summary>
    private Vector3? WorkArea(LotView? lot)
    {
        if (lot?.Install is { } site && Sim.Installs.TryGetValue(lot.Lot.Id, out var job))
            return job.NextStep is { } step && site.SpotFor(step) is { } spot ? spot.GlobalPosition : site.Phone.GlobalPosition;
        if (lot is not null && _oddJobs.TryGetValue(lot.Lot.Id, out var bench)) return bench.Bench.GlobalPosition;
        if (lot is not null && TownRules.FaultAt(Sim.State, lot.Lot.Id) is not null) return lot.Door.GlobalPosition;
        if (Places.IsProject(Me.Place, out var projId) && _projects.TryGetValue(projId, out var proj)) return proj.Spot.GlobalPosition;
        // at a pole site the work area is the marker itself (plant here, or string the span back from here), whichever is here
        if (Places.IsPole(Me.Place, out var pid, out _) && _lines.FirstOrDefault(l => l.Premise.Id == pid) is { View: { } view })
        {
            var poleSite = WorldOf(Me.Place);
            return new[] { view.PlantSpot, view.StringSpot }.Select(x => x.GlobalPosition).OrderBy(p => p.DistanceTo(poleSite)).FirstOrDefault(p => p.DistanceTo(poleSite) < 15, poleSite);
        }
        return null;
    }

    /// <summary>
    /// What kit is in reach of the next step, judged from where that step is done rather than where we happen to stand:
    /// the lead-in's clips run along the wire, so the drum and ladder have to follow them.
    /// </summary>
    private Tools KitInWorkArea() =>
        _kitEverywhere ? Tools.All
        : WorkArea(_town.Lots.FirstOrDefault(l => l.Lot.Id == Me.Place)) is { } p ? _cargo.OnSite(p) : KitOnSite();

    /// <summary>Where the van stops for a place: its driveway (or yard, or forecourt). Null where there is none, such as a pole by the road.</summary>
    private Vector3? ParkOf(string place) =>
        place == Places.Room ? _town.HqPark : _town.Lots.FirstOrDefault(v => v.Lot.Id == place)?.Park ?? HaldenPark(place);

    private Vector3 BodyPos() => _van.Driven ? _van.GlobalPosition : _player.GlobalPosition;

    /// <summary>
    /// Walk there the way a person would (AP1): over the walk map, which asks the world where a body can stand, so it goes out
    /// of doors, between houses, across a field or round the back of the Yard without being told how. A long way (town to
    /// village) keeps to the road in the middle and uses the walk map at each end.
    /// </summary>
    private async Task WalkTo(Vector3 target, float within)
    {
        if (_van.Driven) { ExitVan(); await Physics(20); }
        var from = _player.GlobalPosition;
        if (from.DistanceTo(target) > 300)
        {
            _roadNet ??= new RoadNet(_planet, _town, GetWorld3D().DirectSpaceState, new Godot.Collections.Array<Rid> { _van.GetRid(), _player.GetRid() });
            var road = _roadNet.Route(from, target);
            // onto the road, along it, and off it again near the end (its last point is the target itself)
            if (road.Count >= 3)
            {
                await WalkOnMap(road[0], 1.5f);
                foreach (var q in road.Skip(1).SkipLast(2)) if (!await WalkStraight(q, 1.5f)) await WalkOnMap(q, 1.5f);
            }
        }
        await WalkOnMap(target, within);
    }

    private WalkMap? _walkMap;
    /// <summary>Houses whose doors the developer tools hold open (no job needed): see <c>SyncHouses</c>.</summary>
    private readonly HashSet<string> _devDoorsOpen = new();
    private string _walkWorld = "";

    /// <summary>
    /// Walk over the walk map to within <paramref name="within"/> of the target. Stopped by something (a person, Jory, the van):
    /// the square ahead is marked blocked for a while and it plans again from where it stands. Only after three failed plans is
    /// the body lifted to the target, counted as an assist.
    /// </summary>
    private async Task WalkOnMap(Vector3 target, float within)
    {
        _walkMap ??= new WalkMap(GetWorld3D().DirectSpaceState, new Godot.Collections.Array<Rid> { _van.GetRid(), _player.GetRid() }, _player.SeaRadius);
        // the world changes (a door opens, a stage goes up, the ferry lands): forget what it knew
        string world = $"{string.Join(",", _town.Lots.Where(v => v.DoorOpen).Select(v => v.Lot.Id))}|{Sim.State.ProjectsDone.Count}|{Sim.State.Projects.Values.Sum(p => p.Step)}|{Sim.State.ActIndex}|{_planet.LandOf(PlanetBuilder.ToSim(_player.GlobalPosition))}";
        if (world != _walkWorld) { await Physics(2); _walkMap.Forget(); _walkWorld = world; }   // a door's collision switches at the next physics step
        (target, within) = OffTheVan(target, within);
        // into your room from its doorway: a step straight in first, so the turn for the bed or the desk doesn't catch the jamb
        var hqTarget = _town.Hq.ToLocal(target);
        var hqMe = _town.Hq.ToLocal(_player.GlobalPosition);
        if (Mathf.Abs(hqTarget.X) < RoomBuilder.W / 2 && Mathf.Abs(hqTarget.Z) < RoomBuilder.D / 2 - 0.6f
            && Mathf.Abs(hqMe.X - RoomBuilder.DoorX) < RoomBuilder.DoorW && hqMe.Z > RoomBuilder.D / 2 - 0.5f && hqMe.Z < RoomBuilder.D / 2 + 2f)
        {
            // square to the door first (off its middle, the body catches the jamb), then straight in
            if (hqMe.Z > RoomBuilder.D / 2 - 0.1f && Mathf.Abs(hqMe.X - RoomBuilder.DoorX) > 0.12f)
                await WalkStraight(_town.Hq.ToGlobal(new Vector3(RoomBuilder.DoorX, 0.1f, RoomBuilder.D / 2 + 0.8f)), 0.15f);
            await WalkStraight(_town.Hq.ToGlobal(new Vector3(RoomBuilder.DoorX, 0.1f, RoomBuilder.D / 2 - 0.9f)), 0.3f);
        }
        for (int plan = 0; plan < 4; plan++)
        {
            // stopped once already, pressed against the van's side (the planner can't start from inside its footprint): step back
            // off it, the way you came round it, before planning again
            if (plan > 0 && !_van.Driven && _van.GlobalPosition.DistanceTo(_player.GlobalPosition) < 2.6f)
            {
                var away = _player.GlobalPosition - _van.GlobalPosition;
                away -= _player.Up * away.Dot(_player.Up);
                if (away.LengthSquared() > 0.01f) await WalkStraight(_van.GlobalPosition + away.Normalized() * 3.4f, 0.4f);
            }
            BlockVan(target, within);   // the van's body, all but the part by where it's going (kit in, kit out at its back)
            var route = _walkMap.Route(_player.GlobalPosition, target, within);
            if (route is null) { _walkMap.Forget(); route = _walkMap.Route(_player.GlobalPosition, target, within); }   // stale memory? once more, fresh
            // no way on to a spot inside the thing itself (a carry's ghost in its model): already within arm's reach (2.6 m) is close enough
            if (route is null && target.DistanceTo(_player.GlobalPosition) < 2.3f) return;
            // starting beside the van, inside the footprint just blocked off (no square to start from): step off it, then plan
            if (route is null && plan == 0 && !_van.Driven && _van.GlobalPosition.DistanceTo(_player.GlobalPosition) < 2.6f)
            {
                var off = _player.GlobalPosition - _van.GlobalPosition;
                off -= _player.Up * off.Dot(_player.Up);
                if (off.LengthSquared() > 0.01f) await WalkStraight(_van.GlobalPosition + off.Normalized() * 3.4f, 0.4f);
                route = _walkMap.Route(_player.GlobalPosition, target, within);
            }
            if (route is null)
            {
                Note($"   (no way on foot to {target.DistanceTo(_player.GlobalPosition):0} m away; straight at it)");
                if (await WalkStraight(target, within)) return;
                break;
            }
            bool stuck = false;
            var tight = _walkMap.LastTight.ToList();
            if (OS.GetCmdlineUserArgs().Contains("--walkmap-debug"))
            {
                Note($"   route: {string.Join(" > ", route.Select((p, i) => Where(p) + (tight.ElementAtOrDefault(i) ? "*" : "")))}");
                if (_town.Hq.ToLocal(_player.GlobalPosition).Length() < 6)
                    for (float x = -2.5f; x <= 2.0f; x += 0.25f)
                        Note($"   wall x={x:0.00}: {_walkMap.Explain(_town.Hq.ToGlobal(new Vector3(x, 0.3f, 2.1f)), _player.GlobalPosition.Length())}");
            }
            for (int i = 0; i < route.Count && !stuck; i++) stuck = !await WalkStraight(route[i], tight.ElementAtOrDefault(i) ? 0.2f : 0.45f);
            if (!stuck && await WalkStraight(target, within)) return;
            // something in the way: mark the square ahead and plan again from here
            var up = _player.Up;
            var ahead = _player.Forward - up * _player.Forward.Dot(up);
            var blocked = _player.GlobalPosition + ahead.Normalized() * 0.7f;
            _walkMap.Block(blocked);
            Note($"   (stopped by something at {Where(_player.GlobalPosition)}, heading for {Where(target)}; planning again, {plan + 1}: {_walkMap.Explain(blocked, _player.GlobalPosition.Length())}; body {_lastStall})");
        }
        var u = target.Normalized();
        var d = target - _player.GlobalPosition;
        _player.PlaceAt(target + u * 0.3f, d - u * d.Dot(u));
        _assists++; Note($"   (assist: stepped past an obstacle near {Where(target)})");
        await Physics(2);
    }

    /// <summary>What the body last slid against (the walking stops in the engineering backlog): its name, its parent and how it faces.</summary>
    private string _lastStall = "";
    private ulong _stepsSeen;
    private string Bumped()
    {
        var parts = new List<string>();
        for (int k = 0; k < _player.GetSlideCollisionCount(); k++)
            if (_player.GetSlideCollision(k) is { } col && col.GetCollider() is Node n)
                parts.Add($"{n.GetParent()?.Name}/{n.Name} n·up {col.GetNormal().Dot(_player.Up):0.00}");
        var input = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
        // what a step forward would hit (testOnly: nothing moves), and whether the body is being stepped at all
        var up = _player.Up;
        var fwd = _player.Forward - up * _player.Forward.Dot(up);
        string probe = _player.MoveAndCollide(fwd.Normalized() * 0.05f, testOnly: true) is { } hit
            ? $"probe hits {(hit.GetCollider() as Node)?.Name} n·up {hit.GetNormal().Dot(up):0.00} travel {hit.GetTravel().Length():0.000} depth {hit.GetDepth():0.000}"
            : "probe clear";
        string lifted = _player.TestMove(_player.GlobalTransform.Translated(up * 0.05f), fwd.Normalized() * 0.05f) ? "blocked lifted too" : "clear lifted";
        ulong steps = _player.Steps; 
        string since = $"{steps - _stepsSeen}"; _stepsSeen = steps;
        return $"steps={since} {probe}, {lifted} paused={GetTree().Paused} floor={_player.IsOnFloor()} v={_player.Velocity.Length():0.00} active={_player.Active} driven={_van.Driven} input={input.Length():0.00} strength={Input.GetActionStrength("move_forward"):0.00} pace={_player.Pace:0.00} lift={_player.HeadLift:0.00} water={_player.InWater} van={_van.GlobalPosition.DistanceTo(_player.GlobalPosition):0.0} m [{string.Join(", ", parts.Distinct())}]";
    }

    /// <summary>A position for the log: in your room's frame when near it, else in metres from the town's centre.</summary>
    private string Where(Vector3 p)
    {
        var l = _town.Hq.ToLocal(p);
        return l.Length() < 30 ? $"room ({l.X:0.0}, {l.Y:0.0}, {l.Z:0.0})" : $"({p.X:0}, {p.Y:0}, {p.Z:0})";
    }

    /// <summary>The van moves, so it isn't remembered: where it stands now is kept clear of, for the next few seconds' plans.</summary>
    /// <summary>
    /// The van is left out of the walk map's probe (it moves), so its footprint is marked blocked before each plan. Points by the
    /// target stay open, so the back of the van can still be reached for kit; before DEMO1 the whole van was left open whenever
    /// the target was within 4 m of it, and routes went through its side (most of the first hour's walking assists).
    /// </summary>
    private void BlockVan(Vector3 target, float within)
    {
        if (_walkMap is null || _van.Driven || _van.GlobalPosition.DistanceTo(_player.GlobalPosition) > 400) return;
        _walkMap.Prepare(_player.GlobalPosition, target);   // right after Forget there is no frame, and the van went unmarked
        foreach (var (x, z) in VanFootprint)
        {
            var p = _van.ToGlobal(new Vector3(x, 0, z));
            if (p.DistanceTo(target) > within + 0.5f) _walkMap.Block(p, 6f);
        }
    }

    /// <summary>
    /// A target on the van itself (kit on its roof rack, in its back): the walk goes to just outside the van's nearest side
    /// instead, from where the hands reach it. Walking at the thing itself ended against the van's side (found in DEMO1).
    /// </summary>
    private (Vector3, float) OffTheVan(Vector3 target, float within)
    {
        if (_van.Driven || _van.GlobalPosition.DistanceTo(target) > 4f) return (target, within);
        var local = _van.ToLocal(target);
        if (Mathf.Abs(local.X) > 1.2f || Mathf.Abs(local.Z) > 2.4f) return (target, within);
        var me = _van.ToLocal(_player.GlobalPosition);
        float side = Mathf.Abs(local.X) > 0.3f ? Mathf.Sign(local.X) : me.X >= 0 ? 1 : -1;
        var outside = 1.2f - Mathf.Abs(local.X) < 2.4f - Mathf.Abs(local.Z)
            ? new Vector3(side * 1.8f, 0, local.Z)
            : new Vector3(local.X, 0, Mathf.Sign(local.Z) * 3.0f);
        return (_van.ToGlobal(outside), Mathf.Min(within, 0.6f));
    }

    /// <summary>
    /// Points over the van's footprint and a body's width round it (its door box is 2.2 by 4.2 m), closer together than the walk
    /// map's half-metre squares: at 0.6 m apart a square could be missed, and a route went through the van there (2026-12-05).
    /// </summary>
    private static readonly (float, float)[] VanFootprint =
        (from i in Enumerable.Range(0, 13) from k in Enumerable.Range(0, 23) select (-1.5f + i * 0.25f, -2.75f + k * 0.25f)).ToArray();

    /// <summary>Walk straight at the target. False when the body stops getting closer (something in the way) or takes too long.</summary>
    private async Task<bool> WalkStraight(Vector3 target, float within)
    {
        float stuckClock = 0, best = float.MaxValue, total = 0;
        bool ok = true;
        while (true)
        {
            var up = _player.Up;
            var d = target - _player.GlobalPosition;
            var flat = d - up * d.Dot(up);
            float dist = flat.Length();
            if (dist < within) break;
            float dt = (float)GetPhysicsProcessDeltaTime();
            _player.FaceTowards(flat, 5f * dt);
            // slow down to turn, as a person does in a doorway, so the body doesn't swing wide into the frame
            float facing = _player.Forward.Dot(flat / dist);
            Input.ActionPress("move_forward", Mathf.Clamp(dist / 1.5f, 0.35f, 1f) * Mathf.Clamp(facing, 0.15f, 1f));
            await Physics(1);
            total += dt; stuckClock += dt;
            if (total > 1.5f && Time.GetTicksMsec() - _lastShot > 9000) await Snap("walk", force: true);
            if (stuckClock > 1.4f)
            {
                if (dist > best - 0.3f) { _lastStall = $"dist {dist:0.00} facing {facing:0.00} {Bumped()}"; ok = false; break; }
                best = Mathf.Min(best, dist); stuckClock = 0; _stepsSeen = _player.Steps;
            }
            if (total > 120) { ok = false; break; }
        }
        Input.ActionRelease("move_forward");
        await Physics(2);
        return ok;
    }

    private async Task Drive(Vector3 target)
    {
        if (!_van.Driven)
        {
            await WalkTo(_van.GlobalPosition - _van.GlobalBasis.X * 2.0f, 0.8f);
            EnterVan();
            await Seconds(0.4f);
        }
        if (_teleport)
        {
            // development: straight there, parked, facing back the way it came (not counted as an assist: it was asked for)
            var from = _van.GlobalPosition;
            var dir = from - target; dir -= target.Normalized() * dir.Dot(target.Normalized());
            _van.PlaceAt(target + target.Normalized() * 0.3f, dir.LengthSquared() > 0.01f ? dir.Normalized() : _van.Forward);
            await Physics(15);
            ExitVan();
            await Physics(10);
            return;
        }
        // keep to the roads: along Main Street, in at the driveway, out along the road; never across lawns and through houses
        _roadNet ??= new RoadNet(_planet, _town, GetWorld3D().DirectSpaceState, new Godot.Collections.Array<Rid> { _van.GetRid(), _player.GetRid() });
        var start = _van.GlobalPosition;
        var route = _roadNet.Route(_van.GlobalPosition, target);
        float length = 0; var at = _van.GlobalPosition;
        foreach (var p in route) { length += at.DistanceTo(p); at = p; }
        float limit = 40 + length / 4f;

        float t = 0, stuck = 0, nearT = 0;
        int i = 0, stucks = 0, decided = -1;
        bool shotMid = false, reversing = false;
        Vector3 backTo = Vector3.Zero;
        while (t < limit)
        {
            var up = _van.Up;
            Vector3 Flat(Vector3 v) => v - up * v.Dot(up);
            bool last = i == route.Count - 1;
            var to = Flat(route[i] - _van.GlobalPosition);
            float dist = to.Length();

            if (decided != i)
            {
                // a point close behind (backing out of a driveway): reverse out, swinging the tail away from where we're going next,
                // so the van ends up in the street pointing the right way instead of turning circles on the lawn
                decided = i;
                reversing = Mathf.Abs(_van.Forward.SignedAngleTo(to.Normalized(), up)) > 2.0f && dist < 20;
                var next = last ? Vector3.Zero : Flat(route[i + 1] - route[i]).Normalized();
                backTo = route[i] - next * 3.5f;
            }
            if (reversing)
            {
                var back = Flat(backTo - _van.GlobalPosition);
                if (back.Length() < 2.5f) { reversing = false; if (!last) { i++; decided = i; } continue; }
                to = back; dist = back.Length();
            }
            else
            {
                if (!last && dist < 5f) { i++; stucks = 0; continue; }
                // parked: on the spot, or it has been circling close by for a while (the van can't turn that tight)
                if (last && dist < 6f) nearT += (float)GetPhysicsProcessDeltaTime();
                if (last && (dist < 1.8f || (dist < 3.5f && Mathf.Abs(_van.Speed) < 0.6f)
                    || (nearT > 2.5f && Mathf.Abs(_van.Forward.SignedAngleTo(to.Normalized(), up)) > 0.8f))) break;
            }

            float angle = _van.Forward.SignedAngleTo(to.Normalized(), up);
            foreach (var a in new[] { "move_forward", "move_back", "move_left", "move_right" }) Input.ActionRelease(a);
            float steer;
            if (reversing)
            {
                float back = (-_van.Forward).SignedAngleTo(to.Normalized(), up);
                steer = -Mathf.Clamp(back * 1.8f, -1f, 1f);
                Input.ActionPress("move_back", Mathf.Clamp(dist / 6f, 0.4f, 1f));
            }
            else
            {
                steer = Mathf.Clamp(angle * 1.8f, -1f, 1f);
                // how fast: slow enough to make the next corner, and to stop at the end
                float corner = 0;
                if (!last)
                {
                    float turn = to.AngleTo(Flat(route[i + 1] - route[i]));
                    corner = turn < 0.25f ? Van.MaxSpeed : turn < 0.7f ? 11f : 6f;
                }
                float want = Mathf.Min(Van.MaxSpeed, Mathf.Sqrt(corner * corner + 2 * 9f * Mathf.Max(0, dist - (last ? 1.2f : 4f))));
                if (Mathf.Abs(angle) > 0.9f) want = Mathf.Min(want, 6f);
                if (last) want = Mathf.Min(want, Mathf.Max(2.5f, dist * 0.8f)); // creep up the driveway
                float throttle = Mathf.Clamp(want / (_van.OnRoad ? Van.MaxSpeed : Van.OffRoadSpeed), 0f, 1f);
                if (throttle > 0.03f) Input.ActionPress("move_forward", throttle);
            }
            if (Mathf.Abs(steer) > 0.05f) Input.ActionPress(steer > 0 ? "move_left" : "move_right", Mathf.Abs(steer));

            await Physics(1);
            float dt = (float)GetPhysicsProcessDeltaTime();
            t += dt;
            stuck = Mathf.Abs(_van.Speed) < 0.8f ? stuck + dt : 0;
            if (!shotMid && t > 2.5f) { shotMid = true; await Snap("drive", force: true); }
            if (stuck > 2.0f)
            {
                // hit something: back off (or pull forward, if we were reversing), then try again; after a few goes, aim for the next point
                foreach (var a in new[] { "move_forward", "move_back", "move_left", "move_right" }) Input.ActionRelease(a);
                Input.ActionPress(reversing ? "move_forward" : "move_back");
                await Seconds(1.2f);
                Input.ActionRelease("move_forward"); Input.ActionRelease("move_back");
                stuck = 0;
                if (++stucks >= 3 && !last) { i++; stucks = 0; }
            }
        }
        foreach (var a in new[] { "move_forward", "move_back", "move_left", "move_right" }) Input.ActionRelease(a);
        if (OS.GetCmdlineUserArgs().Contains("--walkmap-debug") && t < limit)
            Note($"   (drove {length:0} m in {t:0.0} s; --measure-travel's replay of the same route says {DriveSeconds(new List<Vector3> { start }.Concat(route).ToList()):0.0} s)");
        var stuckAt = _van.GlobalPosition;
        if (t >= limit) { _van.PlaceAt(target, _van.Forward); _assists++; Note($"   (assist: van placed at the destination; stuck at route point {i + 1} of {route.Count}{(reversing ? ", reversing" : "")} at {Where(stuckAt)}{NearestSign(stuckAt)})"); }
        for (int k = 0; k < 60 && Mathf.Abs(_van.Speed) > 0.3f; k++) await Physics(1); // let it roll to a stop
        await Seconds(0.5f);
        ExitVan();
        await Physics(10);
    }

    private RoadNet? _roadNet;

    /// <summary>Walk up to a thing, look at it, and press or hold E on it (R for the second way).</summary>
    private async Task Use(Interactable it, bool alt = false)
    {
        // work done at points on the thing (WorkPoints): walk to it, then work each point in turn, as a player would
        // (the second way, R, is pressed on the next point: it does the whole step at once, as the host's R did)
        if (it.Pieces is { } wp && wp.Host == it && (alt || it.HoldSeconds() > 0))
        {
            if (alt)
            {
                await WalkTo(it.GlobalPosition, 1.4f);
                for (int k = 0; k < 6 && wp.Next is null; k++) await Physics(2);
                if (wp.Next is { } at) await Use(at, alt: true);
                else { it.OnAlt?.Invoke(); _autoLog.Add($"   (no work points on {it.Name}: pressed R directly)"); }
                return;
            }
            await WalkTo(it.GlobalPosition, 1.4f);
            for (int k = 0; k < 6 && wp.Next is null; k++) await Physics(2);
            if (wp.Next is null)
            {
                await Seconds(it.HoldSeconds());
                if (it.CanUse()) it.OnUse?.Invoke();
                _autoLog.Add($"   (no work points on {it.Name}: did the work directly)");
                return;
            }
            var round = wp.Points.ToList();
            foreach (var point in round)
            {
                if (!IsInstanceValid(point) || wp.Next != point || !point.CanUse())
                {
                    Note($"   (work point on {it.Name} skipped: valid={IsInstanceValid(point)} next={wp.Next == point} canUse={IsInstanceValid(point) && point.CanUse()} host={it.CanUse()})");
                    break;
                }
                for (int attempt = 0; attempt < 2 && IsInstanceValid(point) && wp.Next == point; attempt++)
                {
                    await Use(point);
                    if (IsInstanceValid(point) && wp.Next == point)
                        Note($"   (work point {point.Name} on {it.Name} not done, try {attempt + 1}: focus={_player.Focus?.Name ?? "none"} frozen={AnyScreenOpen} " +
                             $"canUse={point.CanUse()} hold={point.HoldSeconds():0.00}s dist={(point.GlobalPosition - _player.Camera.GlobalPosition).Length():0.00} m layer={point.CollisionLayer})");
                }
            }
            return;
        }
        var p = it.GlobalPosition;
        await IntoTheHouseOf(p);
        await WalkTo(p, 1.4f);
        await Aim(p);
        // something across the middle of it (a ladder's rungs behind a frame column): look along it, lower then higher, as a person would
        string blocked = _player.Focus == it ? "" : _player.Focus == _van.Door ? "the van's door" : _player.Focus?.Name ?? "nothing";
        foreach (float along in new[] { -0.35f, 0.35f, -0.7f })
        {
            if (_player.Focus == it) break;
            var shape = it.GetChildOrNull<CollisionShape3D>(0)?.Shape as BoxShape3D;
            if (shape is null) break;
            await Aim(it.GlobalTransform * new Vector3(0, shape.Size.Y * along, 0));
        }
        // still not on it: kit on the van's tailboard seen past the van's door shell from its side, or a thing just out of reach
        // (the bed, the timesheet): step round behind the van, or a step closer, and look again, as a person would
        if (_player.Focus != it && !_van.Driven && _van.ToLocal(p) is var vl && vl.Z > 1.8f && Mathf.Abs(vl.X) < 1.4f && vl.Z < 3.4f)
        {
            await WalkStraight(_van.ToGlobal(new Vector3(Mathf.Clamp(vl.X, -0.6f, 0.6f), 0.1f, 3.3f)), 0.3f);
            await Aim(p);
        }
        else if (_player.Focus != it && Flat(p - _player.GlobalPosition).Length() > 1.2f)
        {
            await WalkTo(p, 0.9f);
            await Aim(p);
        }
        float hold = alt ? 0 : it.HoldSeconds();
        if (_player.Focus == it)
        {
            if (alt) await Tap("alt_use");
            else if (hold > 0 && it.Pieces is { } pw && pw.Host != it)
            {
                // a work point: hold E until the piece is done (the physics clock can fall behind the wall clock under load)
                Input.ActionPress("interact");
                ulong until = Time.GetTicksMsec() + (ulong)((hold * 4 + 3) * 1000);
                bool snapped = false;
                while (IsInstanceValid(it) && pw.Next == it && Time.GetTicksMsec() < until)
                {
                    await Physics(1);
                    if (!snapped && _player.HoldProgress > 0.6f) { snapped = true; await Snap("hold"); }
                }
                Input.ActionRelease("interact");
                await Physics(2);
            }
            else if (hold > 0 && it.LetsGo())
            {
                // a termination (IN2): hold, and let go as the screw seats, as a steady hand would
                Input.ActionPress("interact");
                await Seconds(hold * Telo.Sim.Minigames.Install.InstallJob.SeatAt / 1000f * 0.6f);
                await Snap("hold");
                await Seconds(hold * Telo.Sim.Minigames.Install.InstallJob.SeatAt / 1000f * 0.4f);
                Input.ActionRelease("interact");
                await Physics(2);
            }
            else if (hold > 0)
            {
                Input.ActionPress("interact");
                await Seconds(hold * 0.6f);
                await Snap("hold");
                await Seconds(hold * 0.4f + 0.25f);
                Input.ActionRelease("interact");
            }
            else
            {
                // a thing whose points have just been worked (handing a rug job back) sometimes misses the first press, as a
                // person's might straight after the last piece: press again, as they would
                string before = it.Prompt();
                await Tap("interact");
                // (and a verb's single press, taking a cable end, a part or a card off the signpost, HO2: the same first miss)
                // (and the answering machine, whose count stood still once in the HO3 Act 5 run)
                for (int again = 0; again < 2 && (it.Pieces is not null || it.GetParent() is Verb || it.Name == "AnsweringMachine") && IsInstanceValid(it) && it.CanUse() && it.Prompt() == before && _player.Focus == it; again++)
                {
                    await Physics(6);
                    await Tap("interact");
                }
            }
        }
        else
        {
            // couldn't line the crosshair up (something in the way): do what the press would have done
            await Snap("miss");
            await Seconds(hold);
            if (alt) it.OnAlt?.Invoke(); else if (it.CanUse()) it.OnUse?.Invoke();
            Note($"   (pressed {it.Name} without the crosshair on it: {blocked} in the way; the eye's ray {RayHit(it)})");
        }
        _player.Camera.Rotation = Vector3.Zero;
        await Physics(4);
    }

    /// <summary>
    /// A thing inside a house whose door is open (an install's socket and skirting, a repair's checks) while the body is outside:
    /// in at the door first, as a person goes. Walking at it straight stopped outside, its wall between, and the press went by
    /// decree (every socket of the first hour's install did, unseen until the misses were photographed).
    /// </summary>
    private async Task IntoTheHouseOf(Vector3 p)
    {
        // the outer walls' faces are at x ±4 and z ±3.5 (the install's clips sit just outside, at z 3.53; its skirting and
        // socket just inside, at x −3.77): a thing counts as in from 15 cm inside the face, the body from 40 cm
        if (_town.Lots.FirstOrDefault(v => Indoors(v, p, -0.15f)) is not { } house || Indoors(house, BodyPos(), -0.4f)) return;
        if (!house.DoorOpen) { Note($"   (inside {house.Lot.Id}, its door shut: at it from outside)"); return; }
        await WalkTo(house.Body.ToGlobal(new Vector3(0, TownBuilder.HouseFloor + 0.1f, 0.5f)), 0.8f);
    }

    /// <summary>What the crosshair's ray (2.6 m, layers 1 and 2) meets first, and how far the thing wanted is from the eye.</summary>
    private string RayHit(Interactable want)
    {
        var cam = _player.Camera.GlobalTransform;
        var q = PhysicsRayQueryParameters3D.Create(cam.Origin, cam.Origin + -cam.Basis.Z * 2.6f, 3, new Godot.Collections.Array<Rid> { _player.GetRid() });
        q.CollideWithAreas = false;
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(q);
        string what = hit.Count == 0 ? "meets nothing"
            : $"meets {(hit["collider"].AsGodotObject() is Node n ? $"{n.GetParent()?.Name}/{n.Name}" : "?")} at {(hit["position"].AsVector3() - cam.Origin).Length():0.00} m";
        return $"{what}; it is {(want.GlobalPosition - cam.Origin).Length():0.00} m off, layer {want.CollisionLayer}";
    }

    /// <summary>A world vector with its up-and-down part (where the body stands) taken out.</summary>
    private Vector3 Flat(Vector3 v) { var up = _player.Up; return v - up * v.Dot(up); }

    private async Task Aim(Vector3 p)
    {
        _player.FaceTowards(p - _player.GlobalPosition);
        await Physics(2);
        var cam = _player.Camera.GlobalPosition;
        var up = _player.Up;
        var v = p - cam;
        float vertical = v.Dot(up), horiz = (v - up * vertical).Length();
        _player.Camera.Rotation = new Vector3(Mathf.Clamp(Mathf.Atan2(vertical, horiz), -1.4f, 1.4f), 0, 0);
        await Physics(3);
    }

    private async Task Tap(string action)
    {
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
        await Physics(2);
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
        await Physics(2);
    }

    private async Task Physics(int frames) { for (int i = 0; i < frames; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    private async Task Seconds(float s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);

    // ---- keeping the sim's idea of the body in step with the world -----------------------------------------
    private void SyncActor()
    {
        Me.Place = PlaceOf(BodyPos()) ?? Me.Place;
        Me.VanAt = PlaceOf(_van.GlobalPosition) ?? Me.VanAt;
        Me.Holding = _cargo.Held?.Tool ?? Tools.None;
        Me.Kit.Clear();
        foreach (var i in _cargo.Items.Where(i => i.Where == Carryable.Place.Ground))
            if (PlaceOf(i.GlobalPosition) is { } at) Me.Kit[i.Tool] = at;
    }

    /// <summary>The named place nearest a world position, if it is close enough to count as being there.</summary>
    private string? PlaceOf(Vector3 p)
    {
        // the nearest project, not the first (the cold store stands 3.6 m from the second Eastgate trunk); a big building's work spot is out at its front
        string? near = null; float best = float.MaxValue;
        foreach (var (id, view) in _projects)
        {
            if (!view.Visible) continue;
            float d = Mathf.Min((view.GlobalPosition - p).Length(), (view.Spot.GlobalPosition - p).Length() + 3)
                + (Sim.State.ProjectsDone.Contains(id) ? 4 : 0);   // two sites side by side: the one still being built is where you mean
            if (d < 8 && d < best) (near, best) = (id, d);
        }
        if (near is not null) return Places.Project(near);
        if ((_town.Hq.GlobalPosition - p).Length() < 13) return Places.Room;
        // a pit with work at it (FX1's joints on the wet cable, FIT1's coil pits): standing by it is being there, not at the house behind
        if (Telo.Sim.Net.StreetFaults.CableOf(Sim.State, _content) is { } wet)
            foreach (var (jid, jp) in _joints)
                if (jp.Cable.Id == wet.Id && jp.Body.Visible && (jp.Body.GlobalPosition - p).Length() < 2.5f) return jid;
        foreach (var (cid, cp) in _pits)
            if (cp.Visible && (cp.GlobalPosition - p).Length() < 2.5f && _content.Cable(cid) is { } ck
                && Telo.Sim.Net.LineReadings.NextToDeload(Sim.State, _content, ck) is not null) return Places.Pit(cid);
        var lot = _town.Lots.OrderBy(v => (v.Body.GlobalPosition - p).Length()).FirstOrDefault();
        if (lot is not null && (lot.Body.GlobalPosition - p).Length() < 13) return lot.Lot.Id;
        foreach (var (premise, view) in _lines)
            for (int k = 0; k < view.Count; k++)
                if ((view.PolePosition(k) - p).Length() < 12) return Places.Pole(premise.Id, k);
        return null;
    }

    private Vector3 WorldOf(string place)
    {
        if (place == Places.Room) return _town.Hq.ToGlobal(new Vector3(0.4f, 0.2f, 0.3f));
        if (_town.Lots.FirstOrDefault(v => v.Lot.Id == place) is { } lot)
        {
            // just outside the front door
            var door = lot.Door.GlobalPosition; var up = door.Normalized();
            var outward = door - lot.Body.GlobalPosition; outward -= up * outward.Dot(up);
            return door + outward.Normalized() * 2.2f;
        }
        if (Places.IsProject(place, out var projId) && _projects.TryGetValue(projId, out var proj))
            return proj.Spot.GlobalPosition + proj.GlobalBasis.Z * 2.5f;   // in front of the work spot
        if (Places.IsPole(place, out var pid, out int k) && _lines.FirstOrDefault(l => l.Premise.Id == pid) is { View: { } view })
            return view.PolePosition(k) + view.PolePosition(k).Normalized().Cross(Vector3.Up).Normalized() * 2.5f;
        if (_joints.TryGetValue(place, out var jp)) return jp.Body.GlobalPosition - jp.Body.GlobalBasis.Z * 1.3f;   // FX1: on the pavement behind the pit
        return _player.GlobalPosition;
    }

    private Interactable RoomProp(string name) => _town.Hq.GetNode<Interactable>(name);

    private void RefreshViews()
    {
        foreach (var v in _town.Lots) v.Install?.Sync();
        foreach (var r in _lineRefresh) r();
        _cargo.Refresh(); SyncPaper(); RefreshIdleScreens();
    }

    // ---- photos -------------------------------------------------------------------------------------
    private static string Kind(string id) => id.Split(':')[0] switch
    {
        "install" => "install-" + (id.Split(':').ElementAtOrDefault(1) ?? ""),
        var k => k,
    };

    /// <summary>Save what the player sees: the first time each kind of thing happens, and every few seconds on the move.</summary>
    private async Task Snap(string kind, bool force = false)
    {
        if (_autoDir is null || _shotN >= 400) return;
        if (!force && !_shotKinds.Add(kind) && Time.GetTicksMsec() - _lastShot < 20000) return;
        _shotKinds.Add(kind);
        await Frames(2);
        _shotN++; _lastShot = Time.GetTicksMsec();
        using (var img = GetViewport().GetTexture().GetImage()) img.SavePng($"{_autoDir}/{_shotN:000}-{kind}.png");
        if (_shotN % 10 == 0) GC.Collect();
    }
}
