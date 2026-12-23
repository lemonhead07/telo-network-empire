using Godot;
using Telo.Game.World;
using Telo.Sim.Net;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// --shots=rich (RICH1): 4 visual verification shots covering the Founder's Desk &amp; stand-in models,
/// Main Street fingerpost + Chronicle newsstand, an opened multi-kind street fault pit, and storm branch atmosphere.
/// </summary>
public partial class GameRoot
{
    private async Task RichShots(string path, Camera3D cam)
    {
        var s = Sim.State;
        while (s.ActIndex < 2) Sim.GodNextAct();
        s.Cash = Math.Max(s.Cash, 1500);
        // Unlock a couple of keepsakes so the wider oak shelf looks richly populated
        foreach (var q in _content.Quests.Take(4))
            s.Quests[q.Id] = new QuestState { Stage = QuestStage.Done, Choice = "a" };
        // Ensure Bank Ledger is unlocked & visible and Chronicle / Atlas are ready
        SyncStoryPass();
        SyncContracts();
        SyncFounderDesk();
        SyncQuests();
        _holdClock = true;
        s.Minute = 4 * 60; // 10:00 warm morning light
        _minuteFrac = 0.0f;

        bool cur = cam.Current;
        cam.Current = true;

        // 1. Room desk view: Bank Ledger, Road Atlas, Chronicle stack, Wall Clock, Switchboard Bell & Keepsake Shelf
        var room = _town.Hq;
        var eye = room.ToGlobal(new Vector3(0.45f, 1.56f, 0.55f));
        var look = room.ToGlobal(new Vector3(1.15f, 0.92f, -2.05f));
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(look - eye, room.GlobalBasis.Y.Normalized()), eye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich-desk.png"));
        GD.Print("SHOT rich-desk saved");

        // 1b. Room side view: Walnut Wall Clock + Switchboard Bell + Keepsake Shelf
        var eye2 = room.ToGlobal(new Vector3(-0.20f, 1.62f, 0.85f));
        var look2 = room.ToGlobal(new Vector3(-2.80f, 1.80f, 0.15f));
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(look2 - eye2, room.GlobalBasis.Y.Normalized()), eye2);
        await Frames(6);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich-clock.png"));
        GD.Print("SHOT rich-clock saved");

        // 2. Main Street view: Town Square Chronicle newsstand + nearby cast-iron fingerpost
        var standAt = TownBuilder.Place(_planet, _planet.Town, -12.6f, 11.4f, 0f, 0f).Origin;
        var upS = standAt.Normalized();
        var sEye = TownBuilder.Place(_planet, _planet.Town, -14.8f, 15.6f, 0f, 1.7f).Origin;
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(standAt + upS * 0.6f - sEye, upS), sEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich-street.png"));
        GD.Print("SHOT rich-street saved");

        // 2b. Cast-iron Fingerpost signboard close-up
        var fp = GetTree().Root.FindChildren("Fingerpost-*", "Node3D", true, false).OfType<Node3D>().FirstOrDefault();
        if (fp is not null)
        {
            var fpUp = fp.GlobalPosition.Normalized();
            var fpEye = fp.GlobalPosition - fp.GlobalBasis.X * 4.5f + fp.GlobalBasis.Z * 1.3f + fpUp * 1.9f;
            var fpLook = fp.GlobalPosition + fp.GlobalBasis.Z * 1.3f + fpUp * 1.8f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(fpLook - fpEye, fpUp), fpEye);
            await Frames(6);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich-sign.png"));
            GD.Print("SHOT rich-sign saved");
        }

        // 3. Opened Act 2 street fault pit (EarthLeak — non-wet kind with green/brass earth strap visual)
        var cable = _content.Cables.FirstOrDefault(k => k.Lots.Count >= 4);
        if (cable is not null)
        {
            s.StreetFault = new StreetFault
            {
                CableId = cable.Id,
                Terminal = 0,
                Day = s.Day,
                Kind = StreetFaultKind.EarthLeak,
                Tested = true,
                Opened = new List<int> { 0 },
            };
            if (_joints.TryGetValue(Telo.Sim.Act.Places.Joint(cable.Id, 0), out var pit))
            {
                pit.Body.Visible = true;
                WatchJoints();
                var pAt = pit.Body.GlobalPosition;
                var pUp = pAt.Normalized();
                var pEye = pAt + pit.Body.GlobalBasis.Z * 1.45f + pUp * 1.35f + pit.Body.GlobalBasis.X * 0.55f;
                cam.GlobalTransform = new Transform3D(Basis.LookingAt(pAt + pUp * 0.14f - pEye, pUp), pEye);
                await Frames(8);
                GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich-fault.png"));
                GD.Print("SHOT rich-fault saved");
            }
        }

        // 4. Storm atmosphere: fallen gum branch on a damaged house + dusk storm lighting
        var house = _town.Lots.FirstOrDefault(l => l.Lot.Kind == Telo.Sim.Content.LotKind.House && l.Lot.Premise is null && _stormBranches.ContainsKey(l.Lot.Id));
        if (house is not null)
        {
            var cust = TownRules.CustomerAt(s, house.Lot.Id) ?? TownRules.SignUp(s, house.Lot);
            cust.Live = true; cust.Installed = true;
            s.Faults.Add(new Fault { Id = s.NewId("fault"), CustomerId = cust.Id, Text = "branch took down the lead-in", Source = StormRules.Source, OpenedDay = s.Day });
            s.Minute = 13 * 60; // 19:00 storm dusk
            _stormLevel = 0.85f;
            SyncFounderDesk();
            TickAtmosphere(0.1f);
            var br = _stormBranches[house.Lot.Id];
            var bAt = br.GlobalPosition;
            var bUp = bAt.Normalized();
            var bEye = bAt + house.Body.GlobalBasis.Z * 3.8f + bUp * 2.0f + house.Body.GlobalBasis.X * 1.6f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(bAt + bUp * 0.4f - bEye, bUp), bEye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich-storm.png"));
            GD.Print("SHOT rich-storm saved");
        }

        cam.Current = cur;
        _holdClock = false;
    }

    private async Task Rich2Shots(string path, Camera3D cam)
    {
        var s = Sim.State;
        while (s.ActIndex < 3) Sim.GodNextAct();
        s.Cash = Math.Max(s.Cash, 2500);
        // Mark all quests done (incl. QU4 Speaking Clock & Twins on One Pair) so the wide oak shelf shines
        foreach (var q in _content.Quests)
            s.Quests[q.Id] = new QuestState { Stage = QuestStage.Done, Choice = "local" };
        _terminal.Visible = true;
        SyncQuests();
        SyncStoryPass();
        SyncContracts();
        SyncFounderDesk();
        _holdClock = true;
        s.Minute = 4 * 60;
        _minuteFrac = 0f;

        bool cur = cam.Current;
        cam.Current = true;

        // 1. Wide oak keepsake shelf populated with all 13 keepsakes (incl. brass bell & split plug)
        var room = _town.Hq;
        var sEye = room.ToGlobal(new Vector3(1.55f, 1.24f, 0.80f));
        var sLook = room.ToGlobal(new Vector3(2.94f, 1.08f, 0.80f));
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(sLook - sEye, room.GlobalBasis.Y.Normalized()), sEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich2-shelf.png"));
        GD.Print("SHOT rich2-shelf saved");

        // 2. Terminal tea chests + switchboard cord shelf close-up
        var tEye = room.ToGlobal(new Vector3(1.45f, 0.88f, -0.55f));
        var tLook = room.ToGlobal(new Vector3(2.62f, 0.45f, -2.08f));
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(tLook - tEye, room.GlobalBasis.Y.Normalized()), tEye);
        await Frames(6);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich2-chests.png"));
        GD.Print("SHOT rich2-chests saved");

        // 3. Stage the Speaking Clock world site prop directly to verify look & lighting
        var scProp = Props.Make("site.speaking-clock");
        AddChild(scProp);
        scProp.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, -16f, 14f, 0f, 0f);
        var scUp = scProp.GlobalPosition.Normalized();
        var scEye = scProp.GlobalPosition + scProp.GlobalBasis.Z * 2.4f + scUp * 1.15f + scProp.GlobalBasis.X * 0.7f;
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(scProp.GlobalPosition + scUp * 0.65f - scEye, scUp), scEye);
        await Frames(6);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich2-clock-quest.png"));
        GD.Print("SHOT rich2-clock-quest saved");
        scProp.QueueFree();

        cam.Current = cur;
        _holdClock = false;
    }

    private async Task Rich3Shots(string path, Camera3D cam)
    {
        var s = Sim.State;
        while (s.ActIndex < 6) Sim.GodNextAct();
        s.Cash = Math.Max(s.Cash, 5000);
        // Commission first hilltop mast and open Main Street Mobile Shop for verification
        var masts = MastCoverage.FindHilltops(_planet);
        if (masts.Count > 0) MobileRules.CommissionMast(s, _planet, masts[0].Id);
        MobileRules.OpenPhoneShop(s, _planet);
        foreach (var q in _content.Quests)
            s.Quests[q.Id] = new QuestState { Stage = QuestStage.Done, Choice = "direct" };

        SyncMobileNetwork();
        SyncQuests();
        _holdClock = true;
        s.Minute = 4 * 60;
        _minuteFrac = 0f;

        bool cur = cam.Current;
        cam.Current = true;

        // 1. All 17/17 keepsakes on the wide 1.16 m oak shelf
        var room = _town.Hq;
        var sEye = room.ToGlobal(new Vector3(1.50f, 1.24f, 0.80f));
        var sLook = room.ToGlobal(new Vector3(2.94f, 1.08f, 0.80f));
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(sLook - sEye, room.GlobalBasis.Y.Normalized()), sEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich3-shelf17.png"));
        GD.Print("SHOT rich3-shelf17 saved");

        // 2. Act 6 Mobile Mast & glowing LOS ring from elevated vantage
        if (masts.Count > 0)
        {
            var m = masts[0];
            var mUp = PlanetBuilder.ToGodot(m.Dir).Normalized();
            var mBase = mUp * (float)(_planet.RadiusM + Math.Max(0, m.GroundHeightM));
            var east = Vector3.Up.Cross(mUp).Normalized();
            var mEye = mBase + east * 48f + mUp * 38f + mUp.Cross(east).Normalized() * 44f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(mBase + mUp * 16f - mEye, mUp), mEye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich3-mobile.png"));
            GD.Print("SHOT rich3-mobile saved");
        }

        // 3. Stage the Wedding Chapel & Bush Radio QU5 props side by side for visual check
        var wc = Props.Make("site.wedding-chapel");
        var br = Props.Make("site.bush-radio");
        AddChild(wc);
        AddChild(br);
        wc.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, -16f, 14f, 0f, 0f);
        br.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, -13.6f, 14f, 0f, 0f);
        var mid = (wc.GlobalPosition + br.GlobalPosition) * 0.5f;
        var qUp = mid.Normalized();
        var qEye = mid + wc.GlobalBasis.Z * 3.8f + qUp * 1.4f;
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(mid + qUp * 0.85f - qEye, qUp), qEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich3-quests.png"));
        GD.Print("SHOT rich3-quests saved");
        wc.QueueFree();
        br.QueueFree();

        // 4. Main Street TELO Mobile Shop
        if (_phoneShopHost is not null)
        {
            var shUp = _phoneShopHost.GlobalPosition.Normalized();
            var shEye = _phoneShopHost.GlobalPosition + _phoneShopHost.GlobalBasis.Z * 9.5f + shUp * 2.6f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(_phoneShopHost.GlobalPosition + shUp * 1.6f - shEye, shUp), shEye);
            await Frames(6);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich3-shop.png"));
            GD.Print("SHOT rich3-shop saved");
        }

        cam.Current = cur;
        _holdClock = false;
    }

    private async Task Rich4Shots(string path, Camera3D cam)
    {
        var s = Sim.State;
        while (s.ActIndex < 7) Sim.GodNextAct();
        s.Cash = Math.Max(s.Cash, 10000);
        OrbitRules.BuildGroundDish(s);
        OrbitRules.LaunchSatellite(s);

        SyncOrbitComplex();
        _holdClock = true;
        s.Minute = 4 * 60; // 10:00 warm morning light
        _minuteFrac = 0f;

        bool cur = cam.Current;
        cam.Current = true;

        // 1. Act 7 Halden Flats Orbital Launch Pad, Rocket & Ground Tracking Dish
        if (_orbitPadHost is not null)
        {
            var pUp = _orbitPadHost.GlobalPosition.Normalized();
            var pEye = _orbitPadHost.GlobalPosition + _orbitPadHost.GlobalBasis.Z * 56f + _orbitPadHost.GlobalBasis.X * 26f + pUp * 26f;
            var pLook = _orbitPadHost.GlobalPosition + _orbitPadHost.GlobalBasis.X * 8f + pUp * 14f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(pLook - pEye, pUp), pEye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich4-orbit.png"));
            GD.Print("SHOT rich4-orbit saved");
        }

        // 2. Room stand-ins: framed oak Ticket Rail (west wall) + Memory Wall corkboard
        var room = _town.Hq;
        var rEye = room.ToGlobal(new Vector3(0.05f, 1.48f, -0.35f));
        var rLook = room.ToGlobal(new Vector3(0.10f, 1.42f, 2.20f));
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(rLook - rEye, room.GlobalBasis.Y.Normalized()), rEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich4-room.png"));
        GD.Print("SHOT rich4-room saved");

        // 2b. Framed oak Ticket Rail close-up on the west wall (with 2 sample slips)
        if (_rail is not null)
        {
            _rail.Visible = true;
            _rail.Show(new[]
            {
                new Telo.Sim.Work.Ticket("t1", Telo.Sim.Work.TicketKind.Install, "14 Oak Lane", "lot-n1", 1, null),
                new Telo.Sim.Work.Ticket("t2", Telo.Sim.Work.TicketKind.Repair, "No dial tone", "lot-s2", 2, "Pat"),
            }, t => $"{t.Title} ({t.WaitingDays}d)");
            var trEye = room.ToGlobal(new Vector3(-0.6f, 1.48f, -0.95f));
            var trLook = room.ToGlobal(new Vector3(-2.6f, 1.45f, -0.95f));
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(trLook - trEye, room.GlobalBasis.Y.Normalized()), trEye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich4-rail.png"));
            GD.Print("SHOT rich4-rail saved");
        }

        // 3. Stage the install.telephone, install.job-sheet (-Z face), room.job-spike & house.trike on open grass meadow (y=0)
        var ph = Props.Make("install.telephone");
        var js = Props.Make("install.job-sheet");
        var sp = Props.Make("room.job-spike");
        var tr = Props.Make("house.trike");
        AddChild(ph); AddChild(js); AddChild(sp); AddChild(tr);
        ph.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 106f, -58f, 0f, 0.35f);
        js.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 106.7f, -58f, 180f, 0.45f);
        sp.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 107.3f, -58f, 0f, 0.30f);
        tr.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 108.2f, -58f, 25f, 0.0f);
        var mid = (ph.GlobalPosition + tr.GlobalPosition) * 0.5f;
        var hUp = mid.Normalized();
        var hEye = mid + ph.GlobalBasis.Z * 2.5f + hUp * 0.80f;
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(mid + hUp * 0.2f - hEye, hUp), hEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich4-house.png"));
        GD.Print("SHOT rich4-house saved");
        ph.QueueFree(); js.QueueFree(); sp.QueueFree(); tr.QueueFree();

        cam.Current = cur;
        _holdClock = false;
    }

    private async Task Rich5Shots(string path, Camera3D cam)
    {
        var s = Sim.State;
        while (s.ActIndex < 2) Sim.GodNextAct();
        s.Cash = Math.Max(s.Cash, 5000);
        // Set calendar to Dec 20 (Winter Frost Fair) and sponsor lights!
        s.Day = Telo.Sim.Core.GameDate.From(1983, 12, 20).Day;
        FestivalRules.Sponsor(s);
        SyncFestivals();
        _holdClock = true;

        bool cur = cam.Current;
        cam.Current = true;

        // 1. Main Street glowing Winter Frost Fair garlands + Town Square Festival Banner Post at 17:45 twilight dusk
        s.Minute = (int)(11.75 * 60); // 06:00 + 11:45 = 17:45 dusk
        _minuteFrac = 0f;
        TickFestivals(0.2f);
        var fAt = TownBuilder.Place(_planet, _planet.Town, -8f, 15.5f, 0f, 3.2f).Origin;
        var fUp = fAt.Normalized();
        var fEye = TownBuilder.Place(_planet, _planet.Town, -24f, 18.0f, 0f, 2.3f).Origin;
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(fAt - fEye, fUp), fEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich5-festival.png"));
        GD.Print("SHOT rich5-festival saved");

        // 2. Room shot: WallCalendar alignment fix + framed LinePlan + Grace at the switchboard (19:30 evening)
        s.Minute = (int)(13.5 * 60); // 19:30
        _minuteFrac = 0f;
        var room = _town.Hq;
        var graceDemo = Props.Make("staff.grace");
        _switch.AddChild(graceDemo);
        graceDemo.Position = new Vector3(-0.35f, -_switch.Position.Y, 0.62f);
        var rEye = room.ToGlobal(new Vector3(0.45f, 1.56f, -0.35f));
        var rLook = room.ToGlobal(new Vector3(-2.3f, 1.48f, -0.65f));
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(rLook - rEye, room.GlobalBasis.Y.Normalized()), rEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich5-room.png"));
        GD.Print("SHOT rich5-room saved");
        graceDemo.QueueFree();

        // 3. Open meadow showcase of person.club-member, piece.storm-branch, house.bent-aerial, council-notice & neztel-leaflet
        s.Minute = 4 * 60; // 10:00 morning sun
        _minuteFrac = 0f;
        var cm = Props.Make("person.club-member");
        var sb = Props.Make("piece.storm-branch");
        var ba = Props.Make("house.bent-aerial");
        var cn = Props.Make("piece.council-notice");
        var nl = Props.Make("piece.neztel-leaflet");
        AddChild(cm); AddChild(sb); AddChild(ba); AddChild(cn); AddChild(nl);
        cm.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 105f, -58f, 0f, 0f);
        sb.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 107.6f, -58f, 0f, 0f);
        ba.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 110.2f, -58f, 0f, 0.4f);
        cn.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 106.2f, -57f, 0f, 0.9f);
        nl.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 106.8f, -56.6f, 0f, 0.02f);
        var mid = (cm.GlobalPosition + ba.GlobalPosition) * 0.5f;
        var pUp = mid.Normalized();
        var pEye = mid + cm.GlobalBasis.Z * 5.2f + pUp * 1.6f;
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(mid + pUp * 0.9f - pEye, pUp), pEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich5-props.png"));
        GD.Print("SHOT rich5-props saved");
        cm.QueueFree(); sb.QueueFree(); ba.QueueFree(); cn.QueueFree(); nl.QueueFree();

        cam.Current = cur;
        _holdClock = false;
    }

    /// <summary>--shots=rich6: HQ Trade Guild Board, site.storm-pit, meadow stand-in lineup &amp; Sol window cards.</summary>
    private async Task Rich6Shots(string path, Camera3D cam)
    {
        var s = Sim.State;
        s.ActIndex = 3;
        s.Cash = 5000;
        CertificationRules.Enrol(s, CertificationRules.CopperId);
        CertificationRules.Enrol(s, CertificationRules.FaultId);
        SyncGuildBoard();
        SyncStoryPass();
        SyncEventDelivery();
        _holdClock = true;

        bool cur = cam.Current;
        cam.Current = true;

        // 1. HQ South Wall: Trade Guild Certificates Board (2 earned diplomas + 2 velvet slots) clear of MemoryWall
        s.Minute = 4 * 60; // 10:00 morning sun
        _minuteFrac = 0f;
        var room = _town.Hq;
        var gEye = room.ToGlobal(new Vector3(-2.15f, 1.58f, 0.72f));
        var gLook = room.ToGlobal(new Vector3(-2.12f, 1.58f, RoomBuilder.D / 2 - 0.05f));
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(gLook - gEye, room.GlobalBasis.Y.Normalized()), gEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich6-guild.png"));
        GD.Print("SHOT rich6-guild saved");

        // 2. site.storm-pit showcase in morning sun (concrete pit, muddy floor, lid + frog, joint, branch, terminal)
        var pit = Props.Make("site.storm-pit");
        AddChild(pit);
        pit.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 108f, -60f, 0f, 0f);
        var sAt = pit.GlobalPosition + pit.GlobalBasis.X * 0.45f + pit.GlobalBasis.Y * 0.14f;
        var sUp = sAt.Normalized();
        var sEye = pit.GlobalPosition + pit.GlobalBasis.Z * 3.1f + pit.GlobalBasis.X * 0.85f + sUp * 1.9f;
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(sAt - sEye, sUp), sEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich6-storm.png"));
        GD.Print("SHOT rich6-storm saved");
        pit.QueueFree();

        // 3. Open meadow lineup of all remaining stand-in replacements
        var pole = Props.Make("piece.pole-planted");
        var stake = Props.Make("piece.route-stake");
        var parcel = Props.Make("piece.wrapped-part"); parcel.Scale = new Vector3(0.75f, 0.90f, 0.45f);
        var meter = Props.Make("piece.test-clip"); meter.Scale = Vector3.One * 3.0f;
        var cableEnd = Props.Make("piece.cable-end"); cableEnd.Scale = Vector3.One * 3.0f;
        var rod = Props.Make("piece.rods"); rod.Scale = Vector3.One * 2.5f;
        var stain = Props.Make("house.gutter-stain");
        var crack = Props.Make("house.cracked-render");
        var items = new Node3D[] { pole, stake, parcel, meter, cableEnd, rod, stain, crack };
        foreach (var n in items) AddChild(n);
        pole.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 101f, -58f, 0f, 0f);
        stake.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 103f, -58f, 0f, 0f);
        parcel.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 104.3f, -58f, 12f, 0f);
        meter.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 105.6f, -58f, 0f, 0.6f);
        cableEnd.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 106.5f, -58f, 0f, 0.2f);
        rod.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 107.2f, -58f, 0f, 0.5f);
        stain.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 108.5f, -58f, 0f, 2.65f);
        crack.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 110.1f, -58f, 0f, 2.1f);
        var mid = (stake.GlobalPosition + crack.GlobalPosition) * 0.5f;
        var pUp = mid.Normalized();
        var pEye = mid + stake.GlobalBasis.Z * 7.8f + pUp * 2.2f;
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(mid + pUp * 1.4f - pEye, pUp), pEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich6-props.png"));
        GD.Print("SHOT rich6-props saved");
        foreach (var n in items) n.QueueFree();

        // 4. Sol's display window close-up showing shop.repairs-card and shop.price-card with crisp live ink
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == Telo.Sim.Content.LotKind.Shop) is { } sol)
        {
            _slowTick = 999f;
            if (sol.Card is not null) sol.Card.Visible = true;
            if (sol.PriceCard is not null) sol.PriceCard.Visible = true;
            if (sol.Prices is not null) sol.Prices.Text = "2400    $95\n14.4k   $180\nADSL    $240";
            var front = sol.Card?.Position.Z ?? 3.6f;
            var cAt = sol.Body.ToGlobal(new Vector3(-2.08f, 1.40f, front));
            var cEye = sol.Body.ToGlobal(new Vector3(-2.08f, 1.41f, front + 0.74f));
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(cAt - cEye, sol.Body.GlobalBasis.Y.Normalized()), cEye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-rich6-cards.png"));
            GD.Print("SHOT rich6-cards saved");
        }

        cam.Current = cur;
        _holdClock = false;
    }

    /// <summary>--shots=full1 (FULL1): 17/17 keepsake shelf (0 fallbacks), 6 Act 6-8 props w/ wp-* check, town garden textures + brass door plaque, Hollow Farm furrows, and Halden Flats sea wall + tide gauge.</summary>
    private async Task Full1Shots(string path, Camera3D cam)
    {
        var s = Sim.State;
        foreach (var q in _content.Quests)
            s.Quests[q.Id] = new QuestState { Stage = QuestStage.Done, Choice = "local" };
        SyncQuests();
        _holdClock = true;
        s.Minute = 4 * 60; // 10:00 warm morning sun
        _minuteFrac = 0f;

        bool cur = cam.Current;
        cam.Current = true;

        // 1. Wide oak keepsake shelf with all 17/17 modelled keepsakes (including all 9 FULL1 keepsakes)
        var room = _town.Hq;
        var sEye = room.ToGlobal(new Vector3(1.88f, 1.32f, 0.80f));
        var sLook = room.ToGlobal(new Vector3(2.94f, 1.07f, 0.80f));
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(sLook - sEye, room.GlobalBasis.Y.Normalized()), sEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-full1-shelf.png"));
        GD.Print("SHOT full1-shelf saved");

        // 2. Open meadow showcase of the 6 Act 6-8 props (+ verify every locked wp-* anchor exists)
        var auction = Props.Make("site.auction-board");
        var rf = Props.Make("tool.rf-meter"); rf.Scale = Vector3.One * 3.2f;
        var solar = Props.Make("site.solar-dc");
        var edge = Props.Make("site.edge-cdn");
        var sensor = Props.Make("site.sensor-mast");
        var ex0 = Props.Make("site.exchange-zero");
        var showcase = new (string Id, Node3D Node, string[] Anchors)[]
        {
            ("site.auction-board", auction, new[] { "wp-bid", "wp-notice" }),
            ("tool.rf-meter", rf, new[] { "wp-screen" }),
            ("site.solar-dc", solar, new[] { "wp-power", "wp-cool", "wp-door" }),
            ("site.edge-cdn", edge, new[] { "wp-rack", "wp-fibre" }),
            ("site.sensor-mast", sensor, new[] { "wp-mount", "wp-collar" }),
            ("site.exchange-zero", ex0, new[] { "wp-open", "wp-wire", "wp-plaque" }),
        };
        foreach (var item in showcase)
        {
            AddChild(item.Node);
            var wps = Props.Parts(item.Node, "wp-").Select(n => n.Name.ToString()).ToHashSet();
            var missingWp = item.Anchors.Where(a => !wps.Contains(a)).ToList();
            GD.Print($"FULL1_ANCHORS {item.Id}: found=[{string.Join(",", wps.OrderBy(x => x))}] missing=[{string.Join(",", missingWp)}]");
        }
        auction.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 100.5f, -58f, 10f, 0f);
        rf.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 102.6f, -57.2f, -10f, 0.55f);
        edge.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 104.2f, -58f, 6f, 0f);
        ex0.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 106.4f, -58f, -12f, 0f);
        sensor.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 108.4f, -58.5f, 0f, 0f);
        solar.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, 113.2f, -59.5f, -8f, 0f);
        var mid = (auction.GlobalPosition + solar.GlobalPosition) * 0.5f;
        var mUp = mid.Normalized();
        var mEye = mid + auction.GlobalBasis.Z * 11.8f + mUp * 3.4f - auction.GlobalBasis.X * 1.0f;
        cam.GlobalTransform = new Transform3D(Basis.LookingAt(mid + mUp * 1.55f - mEye, mUp), mEye);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-full1-act68.png"));
        GD.Print("SHOT full1-act68 saved");
        foreach (var item in showcase) item.Node.QueueFree();

        // 3. Town beauty pass: house front garden (split brick/fence/hedge/paving LOOK2 textures) + brass/enamel door plaque
        var house = _town.Lots.FirstOrDefault(l => l.Lot.Kind == Telo.Sim.Content.LotKind.House && l.Lot.Site == _planet.Town.Id && l.Lot.South < TownBuilder.StreetSouth);
        if (house is not null)
        {
            var gEye = house.Body.ToGlobal(new Vector3(2.8f, 2.25f, 10.2f));
            var gLook = house.Body.ToGlobal(new Vector3(-0.2f, 1.55f, 3.5f));
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(gLook - gEye, house.Body.GlobalBasis.Y.Normalized()), gEye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-full1-garden.png"));
            GD.Print("SHOT full1-garden saved");
        }

        // 4. Hollow Farm furrowed tilled-earth surface treatment + farmhouse porch brass nameplate
        if (_planet.SiteById("farm-hollow") is { } farm)
        {
            var fEye = TownBuilder.Place(_planet, farm, -14f, 39f, 0f, 8.0f).Origin;
            var fLook = TownBuilder.Place(_planet, farm, 4f, 18f, 0f, 0.8f).Origin;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(fLook - fEye, fEye.Normalized()), fEye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-full1-farm.png"));
            GD.Print("SHOT full1-farm saved");
        }

        // 5. Halden Flats coastal stone sea wall & timber tide-gauge post
        if (TownDressing.HaldenTideGaugePos != Vector3.Zero)
        {
            var gPos = TownDressing.HaldenTideGaugePos;
            var gUp = gPos.Normalized();
            var sea = TownDressing.HaldenSeawardDir.Normalized();
            var along = gUp.Cross(sea).Normalized();
            var cEye = gPos + sea * 8.5f + along * 9.5f + gUp * 3.4f;
            cam.GlobalTransform = new Transform3D(Basis.LookingAt(gPos - sea * 1.4f - cEye, gUp), cEye);
            await Frames(8);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-full1-coast.png"));
            GD.Print("SHOT full1-coast saved");
        }

        // Surface audit check (0 missing materials expected)
        var missingSurf = Surfaces.Audit();
        GD.Print($"FULL1_SURFACES_MISSING {missingSurf.Count}: {string.Join("; ", missingSurf.Take(10))}");

        cam.Current = cur;
        _holdClock = false;
    }
}
