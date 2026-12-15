using Godot;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// --shots=shops (CAL1): the catalogue and its shops, as a player meets them. Saves x-shop-shelf (Sol's shelf unit from inside
/// the door, early 1983), x-shop-pile (one pile and its card close up, the crosshair on it, PIP's phone saying what E does),
/// x-shop-soldout (the same shelf after buying every extension kit and a week of the town's shopping), x-shop-1991 (the shelf in
/// a later year, more on it), x-shop-parcel (a parcel on your step), x-shop-catalogue and x-shop-catalogue-post (the trade
/// catalogue in your hands, its first page and its by-post page) and x-shop-magazine (this month's magazine in your hands).
/// </summary>
public partial class GameRoot
{
    private async Task ShopShots(string path, Camera3D cam)
    {
        cam.Current = false; _player.Camera.Current = true;
        _holdClock = true;
        var s = Sim.State;
        s.Cash = 5000;
        async Task Save(string suffix)
        {
            await Frames(10);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", suffix + ".png"));
            GD.Print($"SHOPSHOT {suffix}: {string.Join(", ", ShelfItems().Select(i => $"{i.Id}={Stock.Count(s, _content, i)}"))}");
        }
        async Task Stand(Node3D body, Vector3 at, Vector3 look)
        {
            _player.PlaceAt(body.ToGlobal(at), body.ToGlobal(look) - body.ToGlobal(at));
            _player.Camera.Transform = new Transform3D(Basis.Identity, new Vector3(0, 1.62f, 0));
            await Physics(12);
            var eye = _player.Camera.GlobalPosition;
            var to = body.ToGlobal(look);
            _player.Camera.LookAt(to, _player.Up);
            await Physics(4);
        }
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Shop) is not { } sol) return;
        SyncSolShelf();
        await Stand(sol.Body, new Vector3(1.6f, 0.1f, 2.2f), new Vector3(4.4f, 1.0f, 1.3f));
        await Save("-shop-shelf");
        if (_shelfPiles.TryGetValue("prod-extension", out var ext))
        {
            await Stand(sol.Body, new Vector3(3.6f, 0.1f, 1.0f), sol.Body.ToLocal(ext.GlobalPosition) + new Vector3(0, 0.12f, 0));
            await Save("-shop-pile");
        }
        for (int d = 0; d < 4; d++) Sim.AdvanceDay();   // the town's shopping, then you clear the extension kits
        while (Stock.Buy(s, _content, "prod-extension")) { }
        SyncSolShelf();
        await Stand(sol.Body, new Vector3(1.6f, 0.1f, 2.2f), new Vector3(4.4f, 1.0f, 1.3f));
        await Save("-shop-soldout");
        int year = s.WorldYear;
        s.WorldYear = 1991;
        s.Shelf.Clear(); s.SolOrdered.Clear();
        SyncSolShelf();
        await Stand(sol.Body, new Vector3(1.6f, 0.1f, 2.2f), new Vector3(4.4f, 1.0f, 1.3f));
        await Save("-shop-1991");

        // at home: a parcel on the step, the catalogue and the magazine in your hands
        s.WorldYear = 1986;
        Stock.Post(s, _content, "prod-fax");
        s.Parcels[^1].Day = s.Day;
        Stock.Magazine(s, _content);
        WatchShops();
        var room = _town.Hq;
        await Stand(room, new Vector3(RoomBuilder.DoorX + 0.3f, 0.1f, RoomBuilder.D / 2 + 2.2f), new Vector3(RoomBuilder.DoorX + 0.75f, 0.2f, RoomBuilder.D / 2 + 0.45f));
        await Save("-shop-parcel");
        float back = -RoomBuilder.D / 2 + 0.1f;
        await Stand(room, new Vector3(0.9f, 0.1f, back + 1.4f), new Vector3(0.6f, 0.8f, back + 0.6f));
        Lift(_cataloguePaper!);
        await Save("-shop-catalogue");
        _catalogue.OnWheel(1);
        await Save("-shop-catalogue-post");
        PapersHome();
        Lift(_magazinePaper!);
        await Save("-shop-magazine");
        PapersHome();

        // Desk close-up showing real room.catalogue + room.order-form props
        WatchShops();
        await Stand(room, new Vector3(0.75f, 0.1f, back + 1.35f), new Vector3(0.74f, 0.74f, back + 0.65f));
        await Save("-shop-desk");

        // SHOP1: exterior shots of Dunn's Disposals (Act 1), Millbrook's Silicon Cellar + Trade Counter (Act 2), Warehouse 9 (Act 4)
        cam.Current = true; _player.Camera.Current = false;
        _shopActOverride = 4;
        SyncExtraShops();
        _sky.SetHour(13.5f);
        SyncNightLights();
        async Task ExtShot(string suffix, Vector3 from, Vector3 look)
        {
            cam.GlobalPosition = from;
            cam.LookAt(look, from.Normalized());
            await Frames(6);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", suffix + ".png"));
        }
        if (_extraShops.FirstOrDefault(x => x.PropId == "shop.dunns") is { } dunns)
            await ExtShot("-shop-dunns", dunns.Host.ToGlobal(new Vector3(-5.8f, 3.0f, 11.4f)), dunns.Host.ToGlobal(new Vector3(0.0f, 1.8f, 0.5f)));
        if (_extraShops.FirstOrDefault(x => x.PropId == "shop.silicon-cellar") is { } cellar)
            await ExtShot("-shop-millbrook", cellar.Host.ToGlobal(new Vector3(-5.5f, 4.2f, 18.0f)), cellar.Host.ToGlobal(new Vector3(-6.0f, 2.2f, 0.5f)));
        if (_extraShops.FirstOrDefault(x => x.PropId == "shop.warehouse9") is { } wh9)
            await ExtShot("-shop-warehouse9", wh9.Host.ToGlobal(new Vector3(-4.5f, 4.0f, 15.5f)), wh9.Host.ToGlobal(new Vector3(0.0f, 2.4f, 0.5f)));

        _shopActOverride = null;
        SyncExtraShops();
        s.WorldYear = year;
        GD.Print("SHOP SHOTS OK");
    }
}
