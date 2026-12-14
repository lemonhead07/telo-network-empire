using Godot;
using Telo.Game.Audio;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// The catalogue and its shops in the world (CAL1, D79; the rules are <see cref="Stock"/>). In Sol's, a shelf unit against
/// the wall inside the door: a pile of boxes for each thing he sells, the price card on the shelf edge, the pile going down as
/// you and the town buy them and back up on Monday ("SOLD OUT" on the card till then). E on a pile takes one to the counter and
/// pays. At home, the trade catalogue lies on the desk (read in your hands; a number key posts the order form), the parcel waits
/// on your step when it comes, and the trade magazine lands on the mat on the first of the month. Nothing floats: what's
/// on the shelf is the boxes, what's on its way is the catalogue's first page, what's new is the magazine.
/// </summary>
public partial class GameRoot
{
    private Node3D? _shelfUnit, _shelfSlots;
    private string _shelfSig = "";
    /// <summary>The pile you press for each thing on Sol's shelf (the autoplay presses these too).</summary>
    private readonly Dictionary<string, Interactable> _shelfPiles = new();
    private Interactable? _parcel, _catalogueProp, _magazineProp;
    private HeldPaper? _cataloguePaper, _magazinePaper;
    private TradeCatalogueView _catalogue = null!;
    private MagazineView _magazine = null!;
    private int _magazineShown = -1;

    /// <summary>The shelf unit's size: 3 m along the wall, four shelves.</summary>
    private const float ShelfLen = 3.0f, ShelfDepth = 0.42f, ShelfTop = 1.84f;
    private static readonly float[] ShelfAt = { 0.1f, 0.53f, 0.96f, 1.39f };
    private const int SlotsPerShelf = 6;

    /// <summary>Sol's shelf unit: against the wall to the right as you come in, in front of the counter.</summary>
    private void BuildSolShelf()
    {
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Shop) is not { } sol) return;
        var wood = new Color(0.46f, 0.31f, 0.19f);
        var unit = new StaticBody3D { Name = "SolShelf", Position = new Vector3(4.8f, 0, 1.4f), RotationDegrees = new Vector3(0, -90, 0) };
        var lp = new LowPoly()
            .Box(new Vector3(0, ShelfTop / 2, 0.012f), new Vector3(ShelfLen, ShelfTop, 0.024f), wood.Darkened(0.15f));   // the back
        foreach (float x in new[] { -ShelfLen / 2, ShelfLen / 2 }) lp.Box(new Vector3(x, ShelfTop / 2, ShelfDepth / 2), new Vector3(0.03f, ShelfTop, ShelfDepth), wood);
        foreach (float y in ShelfAt.Append(ShelfTop)) lp.Box(new Vector3(0, y - 0.012f, ShelfDepth / 2), new Vector3(ShelfLen, 0.024f, ShelfDepth), wood);
        lp.Box(new Vector3(0, ShelfTop + 0.12f, 0.03f), new Vector3(1.5f, 0.22f, 0.02f), new Color(0.16f, 0.2f, 0.36f));   // the header board
        unit.AddChild(lp.Instance("Frame"));
        unit.AddChild(new Label3D
        {
            Text = "FOR THE HOME", Position = new Vector3(0, ShelfTop + 0.12f, 0.045f), FontSize = 48, PixelSize = 0.0028f,
            Modulate = new Color(0.95f, 0.9f, 0.7f), OutlineSize = 0, Shaded = true,
        });
        unit.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(ShelfLen, ShelfTop, ShelfDepth) }, Position = new Vector3(0, ShelfTop / 2, ShelfDepth / 2) });
        _shelfSlots = new Node3D { Name = "Piles" };
        unit.AddChild(_shelfSlots);
        sol.Body.AddChild(unit);
        _shelfUnit = unit;
    }

    /// <summary>What's on Sol's shelf, in the order it's laid out: what you fit first (at eye level), then what the town buys.</summary>
    private List<CatalogueItemDef> ShelfItems()
    {
        var s = Sim.State;
        return _content.Catalogue.Values.Where(i => i.Store == Store.Sols && i.Id != Stock.ModemId && Stock.OnShelf(s, _content, i))
            .OrderBy(i => i.Town).ThenBy(i => i.Arrives).ThenBy(i => i.Id, StringComparer.Ordinal).Take(SlotsPerShelf * ShelfAt.Length).ToList();
    }

    /// <summary>Lay the piles out again when what's on the shelf, or how many, has changed (the slow tick).</summary>
    private void SyncSolShelf()
    {
        if (_shelfSlots is null) return;
        var s = Sim.State;
        var items = ShelfItems();
        string sig = string.Join(",", items.Select(i => $"{i.Id}:{Stock.Count(s, _content, i)}:{Stock.Price(s, _content, i)}"));
        if (sig == _shelfSig) return;
        _shelfSig = sig;
        foreach (var n in _shelfSlots.GetChildren()) { _shelfSlots.RemoveChild(n); n.QueueFree(); }
        _shelfPiles.Clear();
        int[] order = { 3, 2, 1, 0 };   // eye level first, the floor last
        // what you fit starts at eye level, what the town buys starts on a shelf of its own below it
        int row = 0, col = 0;
        for (int k = 0; k < items.Count; k++)
        {
            if (k > 0 && (col == SlotsPerShelf || items[k].Town != items[k - 1].Town)) { row++; col = 0; }
            if (row >= order.Length) break;
            int shelf = order[row];
            float slotW = ShelfLen / SlotsPerShelf;
            var at = new Vector3(-ShelfLen / 2 + slotW * (col + 0.5f), ShelfAt[shelf], 0);
            _shelfSlots.AddChild(Pile(items[k], at, slotW));
            col++;
        }
    }

    /// <summary>One thing's pile on the shelf: its boxes, side by side and stacked, and its card on the shelf edge.</summary>
    private Node3D Pile(CatalogueItemDef item, Vector3 at, float slotW)
    {
        var s = Sim.State;
        int n = Stock.Count(s, _content, item);
        var pile = new Interactable { Name = $"Pile-{item.Id}", Position = at, CollisionLayer = 2, CollisionMask = 0 };
        pile.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(slotW - 0.04f, 0.4f, ShelfDepth) }, Position = new Vector3(0, 0.2f, ShelfDepth / 2) });
        // the box: its size by what's in it, its colours from its name (the same box every time)
        var (bw, bh, bd) = item.Kind == ItemKind.Appliance ? (0.2f, 0.12f, 0.26f) : (0.18f, 0.1f, 0.22f);
        if (item.Price >= 150) (bw, bh, bd) = (0.22f, 0.16f, 0.3f);
        uint hash = 2166136261; foreach (char ch in item.Id) hash = (hash ^ ch) * 16777619;
        Color[] inks = { new(0.82f, 0.2f, 0.16f), new(0.16f, 0.3f, 0.62f), new(0.2f, 0.5f, 0.3f), new(0.9f, 0.62f, 0.12f), new(0.12f, 0.12f, 0.14f), new(0.55f, 0.24f, 0.5f) };
        var card = (hash >> 4) % 3 == 0 ? new Color(0.92f, 0.9f, 0.84f) : new Color(0.74f, 0.6f, 0.42f);
        var ink = inks[hash % (uint)inks.Length];
        var lp = new LowPoly();
        for (int b = 0; b < n; b++)
        {
            int across = b % 2, up = b / 2;
            var c = new Vector3((across - 0.5f) * (bw + 0.01f), bh / 2 + up * (bh + 0.002f), 0.04f + bd / 2);
            lp.Box(c, new Vector3(bw, bh, bd), card);
            lp.Box(c + new Vector3(0, 0, bd / 2 + 0.001f), new Vector3(bw * 0.98f, bh * 0.28f, 0.002f), ink);   // the band round the front
        }
        if (n > 0) pile.AddChild(lp.Instance("Boxes"));
        // the price card, on the shelf's front edge
        bool sold = n == 0;
        var tag = new LowPoly().Box(new Vector3(0, 0.035f, ShelfDepth + 0.006f), new Vector3(slotW * 0.8f, 0.065f, 0.004f), sold ? new Color(0.96f, 0.86f, 0.3f) : new Color(0.97f, 0.96f, 0.92f));
        pile.AddChild(tag.Instance("Tag"));
        pile.AddChild(new Label3D
        {
            Text = sold ? $"SOLD OUT\nback {Clock.Weekday(Stock.RestockDay(s, item)).ToString()[..3]}" : $"{Short(item.Name)}\n${Stock.Price(s, _content, item)}",
            Position = new Vector3(0, 0.035f, ShelfDepth + 0.0095f), FontSize = 32, PixelSize = 0.0011f, Modulate = sold ? new Color(0.7f, 0.1f, 0.08f) : new Color(0.1f, 0.1f, 0.12f),
            OutlineSize = 0, Shaded = true, Width = slotW * 0.78f / 0.0011f, AutowrapMode = TextServer.AutowrapMode.Off,
        });
        pile.Prompt = () => PilePrompt(item);
        pile.CanUse = () => !ShopShutNow() && Stock.CantBuy(Sim.State, _content, item) is null;
        pile.OnUse = () =>
        {
            if (ShopShutNow() || !Stock.Buy(Sim.State, _content, item.Id)) return;
            Sfx.Play("cash.till", pile.GlobalPosition);
            _pip.Once("shelf");
            SyncSolShelf();
        };
        _shelfPiles[item.Id] = pile;
        return pile;
    }

    private bool ShopShutNow() => !_ignoreHours && _town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Shop) is { } sol && HomeRules.ShopShut(Sim.State, _content, sol.Lot);

    private string PilePrompt(CatalogueItemDef item)
    {
        var s = Sim.State;
        int n = Stock.Count(s, _content, item);
        long price = Stock.Price(s, _content, item);
        string box = $"On the box: \"{item.Spec}\"";
        if (item.Town) return $"{item.Name}, ${price}, {n} on the shelf. The town buys these from Sol. {box}";
        if (Stock.CantBuy(s, _content, item) is { } why) return $"{item.Name}, ${price}: {why}. {box}";
        int want = Stock.Wanted(s, _content, item.Id);
        return $"Buy the {Telo.Sim.Core.Words.Mid(item.Name)}: ${price}, {n} on the shelf{(want > 0 ? $" ({want} waiting for one)" : "")}. {box}";
    }

    /// <summary>A short name for the price card.</summary>
    private static string Short(string name) => name.Length <= 16 ? name : name[..name.LastIndexOf(' ', 15)];

    // ---- at home: the catalogue on the desk, the magazine on the mat, the parcel on the step ----
    private void BuildPost(Node3D room, float back)
    {
        _catalogue = new TradeCatalogueView { Sim = Sim };
        _catalogueProp = RoomBuilder.Prop(room, "TradeCatalogue", new Vector3(0.6f, 0.75f, back + 0.66f), new Vector3(0.21f, 0.025f, 0.29f), new Color(0.85f, 0.72f, 0.2f),
            () => $"Pick up the trade catalogue ({Sim.State.WorldYear} edition)", () => Lift(_cataloguePaper!));
        _catalogueProp.RotationDegrees = new Vector3(0, 12, 0);
        var catScreen = Screen(room, _catalogue, 0.2f, new Vector3(0, 0.014f, 0), new Vector3(-90, 0, 0), glows: false);
        catScreen.Reparent(_catalogueProp, false);
        _cataloguePaper = Paper(_catalogueProp, catScreen, "the trade catalogue", () => InterfaceTier.Paper, new Color(0.85f, 0.72f, 0.2f), 0.012f, fill: 0.5f);
        _cataloguePaper.PickedUp += _ => _pip.Once("catalogue");

        _magazine = new MagazineView { Sim = Sim };
        _magazineProp = RoomBuilder.Prop(room, "Magazine", new Vector3(RoomBuilder.DoorX - 0.3f, 0.006f, RoomBuilder.D / 2 - 0.55f), new Vector3(0.21f, 0.008f, 0.28f), new Color(0.2f, 0.32f, 0.5f),
            () => Sim.State.Magazine is { } m ? $"Pick up The Linesman, the trade magazine (No. {m.Number}{(m.Read ? "" : ", not read yet")})" : "", () => Lift(_magazinePaper!));
        _magazineProp.RotationDegrees = new Vector3(0, 200, 0);
        _magazineProp.Visible = false;
        var magScreen = Screen(room, _magazine, 0.2f, new Vector3(0, 0.006f, 0), new Vector3(-90, 0, 0), glows: false);
        magScreen.Reparent(_magazineProp, false);
        _magazinePaper = Paper(_magazineProp, magScreen, "the trade magazine", () => InterfaceTier.Paper, new Color(0.2f, 0.32f, 0.5f), 0.01f, fill: 0.5f);
        _magazinePaper.PickedUp += _ => { if (Sim.State.Magazine is { } m) m.Read = true; _pip.Once("magazine"); };

        // the parcel: on the step outside your door, a brown box tied with string, the label in Brannock & Hale's red
        _parcel = new Interactable { Name = "Parcel", Position = new Vector3(RoomBuilder.DoorX + 0.75f, 0.17f, RoomBuilder.D / 2 + 0.45f), CollisionLayer = 2, CollisionMask = 0, Visible = false };
        _parcel.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.44f, 0.34f, 0.34f) } });
        _parcel.AddChild(new LowPoly()
            .Box(Vector3.Zero, new Vector3(0.42f, 0.32f, 0.32f), new Color(0.66f, 0.5f, 0.32f))
            .Box(new Vector3(0, 0.161f, 0), new Vector3(0.43f, 0.004f, 0.02f), new Color(0.88f, 0.84f, 0.7f))     // the string
            .Box(new Vector3(0, 0, 0.161f), new Vector3(0.02f, 0.33f, 0.004f), new Color(0.88f, 0.84f, 0.7f))
            .Box(new Vector3(0.1f, 0.05f, 0.162f), new Vector3(0.14f, 0.09f, 0.003f), new Color(0.95f, 0.93f, 0.86f))  // the label
            .Box(new Vector3(0.1f, 0.085f, 0.164f), new Vector3(0.14f, 0.02f, 0.002f), new Color(0.75f, 0.12f, 0.1f))
            .Instance("Box"));
        _parcel.Prompt = () => $"A parcel from Brannock & Hale: {string.Join(", ", Stock.OnStep(Sim.State).Select(p => $"{p.Count} × {_content.Catalogue[p.ItemId].Name}"))}. Bring it in";
        _parcel.CanUse = () => Stock.OnStep(Sim.State).Any();
        _parcel.OnUse = () =>
        {
            if (Stock.TakeIn(Sim.State) == 0) return;
            Sfx.Play("kit.pickup", _parcel.GlobalPosition);
            _parcel.Visible = false;
            _pip.Once("parcel-in");
        };
        _town.Hq.AddChild(_parcel);
    }

    /// <summary>The slow tick: the shelf's piles, the parcel on the step, this month's magazine on the mat.</summary>
    private void WatchShops()
    {
        SyncSolShelf();
        var s = Sim.State;
        if (_parcel is not null)
        {
            bool waiting = Stock.OnStep(s).Any();
            if (waiting && !_parcel.Visible) _pip.Once("parcel");
            _parcel.Visible = waiting;
        }
        if (_magazineProp is not null && _magazinePaper is not null)
        {
            int no = s.Magazine?.Number ?? -1;
            if (no != _magazineShown)
            {
                _magazineShown = no;
                if (_magazinePaper.At != HeldPaper.Where.Held) _magazinePaper.GoHome();
                _magazine.PageNo = 0;
                if (no > 0 && !s.Magazine!.Read) _pip.Once("magazine-in");
            }
            _magazineProp.Visible = s.Magazine is not null;
        }
        if (_cataloguePaper?.Held == true) _catalogue.Rebuild();
    }
}
