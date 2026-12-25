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

/// <summary>The headless check (CU4, moved from GameRoot.cs): godot --headless --path game -- --smoke walks, drives, installs, runs 700 days and saves, printing "WORLD OK" and "SMOKE OK".</summary>
public partial class GameRoot
{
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

        // --- install: sockets, then the switchboard, by eye and hand: the crosshair turned onto each spot and E pressed (IW2) ---
        QuickCustomers(3);
        _switch.Sync();
        StandAtSwitchboard(1.0f);
        await Physics(10);
        // take a jumper, touch the first waiting terminal, touch its port
        // (SB1) the first customers' pairs are on their cards; the frame's first module may have a dead number, mended first
        var firstPos = SwitchRules.Pending(Sim.State)[0];
        string pairKey = _switch.PairKey(firstPos.CustomerId);
        foreach (string key in new[] { "hook", pairKey, $"port:{firstPos.AssignedPort}" }) await PressOnBoard(key);
        bool told = _pip.Said("w.jumper");   // WD1: taking the jumper (E, through FirstPersonController.Did) has PIP say what one is
        bool clicked = firstPos.Jumper == firstPos.AssignedPort && !_switch.HandFull && told && pairKey.Length > 0;
        GD.Print($"SWITCHBOARD {(clicked ? "OK" : "FAIL")}: three presses ran a jumper from {pairKey} to No. {firstPos.Jumper + 1}; PIP explained the jumper: {told}");
        // a tool stays in your hand as you step back, and goes back on the shelf when you walk off
        await PressOnBoard("probe");
        bool heldProbe = _switch.HandFull;
        StandAtSwitchboard(SwitchboardStation.LetGoM + 1f);
        await Physics(4);
        bool letGo = heldProbe && !_switch.HandFull;
        GD.Print($"SWITCHBOARD HAND {(letGo ? "OK" : "FAIL")}: probeInHand={heldProbe} backOnTheShelfWhenYouWalkOff={!_switch.HandFull}");
        clicked &= letGo;
        StandAtSwitchboard(1.0f);
        await Physics(6);
        // the rest the proper way (read, test, spare if bad), then the test switch
        foreach (var pos in SwitchRules.Pending(Sim.State))
        {
            SwitchRules.FindPair(Sim.State, pos.CustomerId);
            int port = SwitchRules.TestPort(Sim.State, pos.AssignedPort) ? pos.AssignedPort : SwitchRules.SparePorts.First(i => SwitchRules.OnPort(Sim.State, i) is null);
            SwitchRules.Jumper(Sim.State, pos.CustomerId, port);
        }
        _switch.Sync();
        await PressOnBoard("switch");
        bool perfect = SwitchRules.Pending(Sim.State).Count == 0 && Sim.State.LiveSubscribers >= 3;
        // --- paper in your hands (IW1): pick it up, it comes with you, G puts it down; back on the desk by morning ---
        var desk = _notebookPaper.Prop.GlobalPosition;
        _player.PlaceAt(desk + _town.Hq.GlobalBasis.Z * 1.0f, -_town.Hq.GlobalBasis.Z);
        await Frames(3);
        Lift(_almanacPaper);
        bool lifted = _almanacPaper.Held && _almanac.IsOpen && _almanacPaper.Screen.GetParent() == _player.Camera;
        Lift(_notebookPaper);   // one page at a time: the handset goes back on its stand
        bool swapped = _notebookPaper.Held && _almanacPaper.At == HeldPaper.Where.Home && !_almanac.IsOpen;
        _notebook.OnWheel(1);   // the wheel turns a page
        bool turned = _notebook.PageNo == 1;
        _player.PlaceAt(_town.Hq.ToGlobal(new Vector3(RoomBuilder.DoorX, 0.3f, RoomBuilder.D / 2 + 6f)), _player.Forward);
        await Frames(3);
        PutDownPaper(_notebookPaper);   // out in the street: it lies at your feet
        bool onGround = _notebookPaper.At == HeldPaper.Where.Ground && _notebookPaper.Ground is { } lying && (lying.GlobalPosition - _player.GlobalPosition).Length() < 2f;
        _notebookPaper.Ground!.OnUse!();
        bool again = _notebookPaper.Held;
        PapersHome();
        bool paper = lifted && swapped && turned && onGround && again && _notebookPaper.At == HeldPaper.Where.Home && !_notebook.IsOpen;
        GD.Print($"PAPER {(paper ? "OK" : "FAIL")}: lifted={lifted} oneAtATime={swapped} wheelTurns={turned} downAtFeet={onGround} pickedUpAgain={again} home={_notebookPaper.At}");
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
        bool needsKit = TownRules.FaultAt(Sim.State, faultLot.Lot.Id) is not null;
        // HO4: in at the door, the handset, the line out from the socket to the part at fault (the toolbox from here), redo it, listen
        faultLot.Door.OnUse!();
        bool atTheSpot = false;
        if (faultLot.Install is { } rs && Sim.Repairs.TryGetValue(faultLot.Lot.Id, out var rj))
        {
            rs.Phone.OnUse!();
            needsKit &= !rs.CheckSpotFor(RepairJob.Line[0])!.CanUse();
            _kitEverywhere = true;
            foreach (var step in RepairJob.Line) { if (rj.Found) break; rs.CheckSpotFor(step)!.OnUse!(); }
            bool early = Sim.State.Faults.Count == 0;
            rs.CheckSpotFor(rj.At)!.OnUse!();
            rs.Phone.OnUse!();
            atTheSpot = !early && rj.Fixed;
        }
        _kitEverywhere = false;
        GD.Print($"REPAIR {(atTheSpot ? "OK" : "FAIL")}: mended at the part that was wrong");
        await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);
        bool roadGate = roadShut && _roadBarrier is null;
        bool auto = hired && techDid && needsKit && roadGate && atTheSpot && Sim.State.Faults.Count == 0;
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
            // its box first (CAL1): off Sol's shelf, or by post and in off the step
            var s = Sim.State;
            if (Stock.Box(_content, _content.Products[ord.ProductId]) is { } box && !Stock.HaveFor(s, _content, _content.Products[ord.ProductId]))
            {
                if (box.Store == Telo.Sim.Content.Store.Post && Stock.Post(s, _content, box.Id) is { } parcel) { parcel.Day = s.Day; Stock.TakeIn(s); }
                else Stock.Buy(s, _content, box.Id);
            }
            long feeBefore = buyer.MonthlyFee, cashBefore = Sim.State.Cash;
            shopper.Door.OnUse!();
            _kitEverywhere = true;
            for (int i = 0; i < 14 && _oddJobs.TryGetValue(shopper.Lot.Id, out var fit); i++) fit.Bench.OnUse!();
            _kitEverywhere = false;
            var bought = _content.Products[ord.ProductId];
            catalogue = buyer.Products.Contains(bought.Id) && buyer.MonthlyFee == feeBefore + bought.MonthlyExtra && Sim.State.Cash == cashBefore + bought.Price && !Stock.HaveFor(Sim.State, _content, bought);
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
        _board.Close();   // walked away: logged off (Hands.cs)
        bool sysop = terminalShown && letIn && mailed && !_board.IsOpen;
        GD.Print($"TERMINAL {(sysop ? "OK" : "FAIL")}: shown={terminalShown} letIn={letIn} mailed={mailed} closed={!_board.IsOpen}");
        // --- WP1: the scenery in world_props.json names real props and places, and stands where it always did ---
        var sceneryProblems = SceneryProblems();
        bool scenery = sceneryProblems.Count == 0 && Scenery.Placements.Count >= 60 && _worldPackRoot?.GetNodeOrNull("landmark_clock-tower_-74_28") is not null;
        foreach (var p in sceneryProblems.Take(5)) GD.Print($"SCENERY problem: {p}");
        GD.Print($"SCENERY {(scenery ? "OK" : "FAIL")}: {Scenery.Placements.Count} placements, clock tower {(_worldPackRoot?.GetNodeOrNull("landmark_clock-tower_-74_28") is not null ? "standing" : "missing")}");
        // --- PT2: the playtest notebook opens, takes a mark (F8) and sums up on quitting, in a folder of its own ---
        PlaytestRoot = "user://shot-playtest";
        OpenPlaytestNotes();
        await Frames(5);
        Sim.Sleep();
        await Frames(5);
        MarkPlaytest();
        FinishPlaytest();
        string page = Godot.FileAccess.GetFileAsString($"{_notesDir}/notes.md");
        bool notebook = page.Contains("# TELO playtest notes") && page.Contains("### Mark 1") && page.Contains("began, ") && page.Contains("## Summary");
        GD.Print($"PLAYTEST {(notebook ? "OK" : "FAIL")}: {page.Length} chars in {PlaytestFolder}");
        Sim.AdvanceDays(700);
        var reloaded = new Simulation(_content, SaveCodec.FromJson(SaveCodec.ToJson(Sim.State)));
        bool ok = world && doors && paid && house && auto && lineBuilt && catalogue && board && sysop && clicked && perfect && paper && notebook && scenery && reloaded.State.Day == Sim.State.Day && Sim.State.ActIndex >= 1;
        PrintFallbacks();
        GD.Print($"SMOKE {(ok ? "OK" : "FAIL")}: doors={doors} paid={paid} perfect={perfect} {Sim.State.Date} act={Sim.State.ActIndex} subs={Sim.State.LiveSubscribers} cash={Sim.State.Cash}");
        GetTree().Quit(ok ? 0 : 1);
    }

    /// <summary>ROOM2: every prop that was built without a model this run, with what stood in and the act it was made in.</summary>
    private static void PrintFallbacks()
    {
        foreach (var (id, how) in Props.Fallbacks.OrderBy(f => f.Value).ThenBy(f => f.Key)) GD.Print($"FALLBACK {id}: {how}");
        GD.Print($"FALLBACKS {Props.Fallbacks.Count} ({Props.Fallbacks.Count(f => f.Value.StartsWith("box"))} labelled boxes)");
    }
}
