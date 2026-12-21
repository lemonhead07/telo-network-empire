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
}
