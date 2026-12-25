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

/// <summary>The screenshot run (CU4, moved from GameRoot.cs): godot --path game -- --shot=/abs/path/x.png [--shots=people|shops|readings|installs|millbrook|farland|halden|roads|settings|look|title|press|day|quests|wall|plan] saves x-*.png and quits.</summary>
public partial class GameRoot
{
    /// <summary>
    /// People who walk (EA2c): Main Street at its busiest moment in the next eight weeks, then one of them close up, as you'd see
    /// them in the street with the crosshair on them (their name, mood and line under it). The clock is held still for both and
    /// put back afterwards; the days moved on stay moved on.
    /// </summary>
    private async Task PeopleShots(string path, Camera3D cam, Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var s = Sim.State;
        for (int i = 0; Onboarding.Current(s, _content) != OnboardingStep.Free && i < 60; i++) Sim.GodNextStage(_planet);   // routines start once the first hour is learned
        var best = BusiestMainStreet(56, 3 * 60, 13 * 60);   // from nine till seven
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

    /// <summary>
    /// The busiest 32 m of Main Street at any minute from <paramref name="fromMinute"/> to <paramref name="toMinute"/> (minutes
    /// after six) over the next <paramref name="days"/> days: people out on the pavement count most, someone on a doorstep a
    /// little, and a street with both your customers and NezTel's a little more. Used by --shots=people and --shots=press
    /// (latest: the last minute of the busiest, for the evening light).
    /// </summary>
    private (int Day, int Minute, float East, double N) BusiestMainStreet(int days, int fromMinute, int toMinute, bool latest = false)
    {
        var s = Sim.State;
        var main = _town.Lots.Where(l => l.Lot.Kind == LotKind.House && TownBuilder.StreetOf(l.Lot)?.Name == "Main Street").ToList();
        (double N, int Day, int Minute, float East) best = (-1, s.Day, fromMinute, 0);
        for (int d = s.Day + 1; d <= s.Day + days; d++)
        {
            var trips = main.SelectMany(l => PeopleRules.Day(s, _content, l.Lot, d).Select(o => (l.Lot, o, Yours: PeopleRules.ProviderOf(s, _content, l.Lot) == Provider.Yours))).ToList();
            if (trips.Count < 2) continue;
            for (int m = fromMinute; m <= toMinute; m++)
            {
                var spots = trips.Select(t => (At: _walkers.SpotOn(t.Lot, t.o, m + 0.5), t.Yours)).Where(t => t.At is not null).Select(t => (P: t.At!.Value, t.Yours)).ToList();
                if (spots.Count < 2) continue;
                for (float x0 = -80; x0 <= 60; x0 += 4)
                {
                    var inside = spots.Where(p => p.P.X >= x0 && p.P.X <= x0 + 32).ToList();
                    double n = inside.Sum(p => Mathf.Abs(p.P.Y - TownBuilder.StreetSouth) < 6 ? 1 : 0.6)
                        + (inside.Any(p => p.Yours) && inside.Any(p => !p.Yours) ? 0.5 : 0);   // amber and blue both in the picture
                    if (n > best.N || latest && n == best.N && m > best.Minute) best = (n, d, m, x0);   // latest: the last of the busiest moments
                }
            }
        }
        return (best.Day, best.Minute, best.East, best.N);
    }

    /// <summary>The pole line to the farm part built, for a picture: six poles planted and four spans strung by the line's own
    /// rules (pressing its spot is one work point since HO1, so six presses plant one pole). Used by --shot and --shots=press.</summary>
    private PoleLineView? HalfBuiltLine()
    {
        if (_lines.Count == 0) return null;
        var (premise, line) = _lines[0];
        Sim.State.Cash += 2000;
        for (int i = 0; i < 6; i++) LineRules.Plant(Sim.State, _planet, premise, LineRules.PlantNeeds);
        for (int i = 0; i < 4; i++) LineRules.String(Sim.State, _content, _planet, premise, LineRules.StringNeeds);
        foreach (var refresh in _lineRefresh) refresh();
        return line;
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
        // --shots=press: the store pictures from tools/press/shots.json, nothing on screen but the world (MK1, PressShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=press")) { await PressShots(path, cam); GetTree().Quit(); return; }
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
        // --shots=hands (IW1): paper in your hands in the street and the room, the Board's terminal from standing (HandShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=hands")) { await HandShots(path, cam); GetTree().Quit(); return; }
        // --shots=quests (QU1): every part of every strange job, the write-up and the shelf (QuestShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=quests")) { await QuestShots(path); GetTree().Quit(); return; }
        // --shots=verbs (HO2): each verb mid-way, the thing in your hands (VerbShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=verbs")) { await VerbShots(path, cam); GetTree().Quit(); return; }
        // --shots=wall (TREE1): the memory wall in your room, a card under the crosshair and a page in your hands (WallShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=wall")) { await WallShots(path); GetTree().Quit(); return; }
        // --shots=plan (MAP1): the line plan above the desk, whole and close, a home under the crosshair (PlanShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=plan")) { await PlanShots(path); GetTree().Quit(); return; }
        // --shots=rooms (ROOM1): inside your room, one house of each layout, and (with --from=act5) Halden's rooms (RoomShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=rooms")) { await RoomShots(Shot); GetTree().Quit(); return; }
        // --shots=day (TIME2): the wall clock and the sky racing at home, and PIP's warning as you walk off a job (DayShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=day")) { await DayShots(path, cam); GetTree().Quit(); return; }
        // --shots=walkmap (AP1): where a body can walk, seen from above (WalkMapShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=walkmap")) { await WalkMapShots(path, cam); GetTree().Quit(); return; }
        // --shots=screw (IN2): a terminal screw half seated, seated and left loose (ScrewShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=screw")) { await ScrewShots(Shot); GetTree().Quit(); return; }
        // --shots=sheets (IN3): a signed job sheet by the door, and the spike on the desk (SheetShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=sheets")) { await SheetShots(Shot); GetTree().Quit(); return; }
        // --shots=demo (DEMO1, with --demo): the demo's card on the desk and in your hands (DemoShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=demo")) { await DemoShots(path, Shot); GetTree().Quit(); return; }
        // --shots=repair (HO4): a repair mid-way at a house, and an odd job on Sol's counter (RepairShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=repair")) { await RepairShots(Shot); GetTree().Quit(); return; }
        // --shots=house (IN1): a house for each tell, and an install with the standard open and done (HouseTellsView.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=house")) { await HouseShots(Shot); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=night")) { await NightShots(path); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=dreams")) { await DreamShots(path); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=roads")) { await RoadShots(Shot); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=signs")) { await SignShots(Shot); GetTree().Quit(); return; }
        // --shots=surfaces (LOOK2): things up close, and every model material with no surface (SurfaceShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=surfaces")) { await SurfaceShots(Shot); GetTree().Quit(); return; }
        // --shots=shops (CAL1): Sol's shelf of boxes, sold out, a later year; the parcel, the trade catalogue and the magazine (ShopShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=shops")) { await ShopShots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=gear")) { await GearShots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=world")) { await WorldPackShots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=world2")) { await WorldPack2Shots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=live")) { await LiveShots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=story")) { await StoryShots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=delivery")) { await DeliveryShots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=juice")) { await JuiceShots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=contracts")) { await ContractShots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=rich")) { await RichShots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=rich2")) { await Rich2Shots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=rich3")) { await Rich3Shots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=rich4")) { await Rich4Shots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=rich5")) { await Rich5Shots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=rich6")) { await Rich6Shots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=act6")) { await Act6Shots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=act7")) { await Act7Shots(path, cam); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=finale")) { await FinaleShots(path, cam); GetTree().Quit(); return; }
        // --shots=readings (FIT1, best with --from=act4): the test set's needle on a line, the cables' tags, a coil pit (ReadingShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=readings")) { await ReadingShots(path, cam); GetTree().Quit(); return; }
        // --shots=streetfault (FX1, best with --from=act3): the frame's test set on a dead pair, the pits wrong and right, the plan's pins (FaultShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=streetfault")) { await FaultShots(path, cam); GetTree().Quit(); return; }
        // --shots=installs (JOB1, best with --from=act4): each install type's job on a customer's rug (InstallShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=installs")) { await InstallShots(path, cam); GetTree().Quit(); return; }
        // --shots=boxes (ROOM2): everything the last boxes became, and every prop still without a model (BoxShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=boxes")) { await BoxShots(path, Shot); GetTree().Quit(); return; }
        // --shots=ages (AGE1): Main Street, Sol's window and night lights across Acts 0-5 (AgeShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=ages")) { await AgeShots(path, Shot); GetTree().Quit(); return; }
        // --shots=plots (GROW1 + CREW1): all 6 plot stages and 4 animated crews (PlotShots.cs)
        if (OS.GetCmdlineUserArgs().Contains("--shots=plots")) { await PlotShots(path, Shot); GetTree().Quit(); return; }
        // --shots=rack (DC3): Halden's 42U Core Rack (dressed vs spaghetti leads, A/B power + Sunday generator test)
        if (OS.GetCmdlineUserArgs().Contains("--shots=rack")) { await RackShots(path, Shot); GetTree().Quit(); return; }
        // --shots=pinboard (DC4): Halden's Planning Room Pin Board (mid-act cuts/planned strings vs full dual-homed fairy lights)
        if (OS.GetCmdlineUserArgs().Contains("--shots=pinboard")) { await PinBoardShots(path, Shot); GetTree().Quit(); return; }
        // --shots=dc-plant (DC8): Halden's Plant Room Load Dial (normal vs overload + 2nd standby generator)
        if (OS.GetCmdlineUserArgs().Contains("--shots=dc-plant")) { await PlantShots(path, Shot); GetTree().Quit(); return; }
        // --shots=masts (EA2d, Act 6): aerial & hilltop shots of mobile masts with terrain-clipped LOS coverage rings
        if (OS.GetCmdlineUserArgs().Contains("--shots=masts")) { await MastShots(path, Shot); GetTree().Quit(); return; }
        // --shots=sol (OJ1, DP3): Sol's shop front, the repairs card (from Act 3) and the modem prices (from the 2400): use --from=act5
        if (OS.GetCmdlineUserArgs().Contains("--shots=sol") && _town.Lots.FirstOrDefault(l => l.Lot.Kind == Telo.Sim.Content.LotKind.Shop) is { } sol)
        {
            RefreshViews();
            await Frames(4);
            await Shot("-sol", sol.Body.ToGlobal(new Vector3(-1.2f, 1.65f, 9.0f)), sol.Body.ToGlobal(new Vector3(-1.5f, 1.4f, 4f)));
            await Shot("-sol-card", sol.Body.ToGlobal(new Vector3(-2.05f, 1.5f, 4.65f)), sol.Body.ToGlobal(new Vector3(-2.2f, 1.4f, 4.08f)));
            await Shot("-sol-prices", sol.Body.ToGlobal(new Vector3(-1.92f, 1.48f, 4.55f)), sol.Body.ToGlobal(new Vector3(-1.98f, 1.4f, 4.08f)));   // DP3: the modem price card (from the 2400: use --from=act5 for all three)
            GetTree().Quit(); return;
        }
        // --shots=storm (DP5): the town under a storm sky, the radio lit, and Millbrook's cable pit cut off, then mended (use --from=act3)
        if (OS.GetCmdlineUserArgs().Contains("--shots=nez")) { await NezShots(Shot); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=oldtowns")) { await OldTownShots(Shot); GetTree().Quit(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--shots=storm")) { await StormShots(Shot); GetTree().Quit(); return; }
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
        if (HalfBuiltLine() is { } line)
        {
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
        StandAtSwitchboard(1.0f); await Physics(8); LookAtPoint(_switch.GlobalPosition); await Inside("-switchboard"); await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        // PIP's Almanac and the notebook, picked up and read in your hands in the room (IW1; more in --shots=hands)
        Lift(_almanacPaper); await Inside("-pip"); PapersHome(); await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        Lift(_notebookPaper); await Inside("-notebook"); PapersHome();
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
        await StandAtTerminal(2); await Inside("-terminal"); _board.Press(2); await Inside("-terminal-files"); _board.Close();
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
