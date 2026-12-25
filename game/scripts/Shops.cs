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
    private Interactable? _parcel, _catalogueProp, _orderFormProp, _magazineProp;
    private HeldPaper? _cataloguePaper, _magazinePaper;
    private TradeCatalogueView _catalogue = null!;
    private MagazineView _magazine = null!;
    private int _magazineShown = -1;
    private int? _shopActOverride;
    private Label3D? _solBulletinLabel;

    private sealed record ExtraShop(string PropId, string Name, string Site, float East, float South, float Yaw, int MinAct, Vector3 SolidSize, Node3D Host, CollisionShape3D Solid, Interactable Door);
    private readonly List<ExtraShop> _extraShops = new();

    /// <summary>Two side-by-side shop.shelf bays (1.8 m each × 0.86 X = 3.10 m along Sol's wall), three shelves matching shop.shelf's shelf_tops.</summary>
    private const float ShelfLen = 3.06f, ShelfDepth = 0.45f, ShelfTop = 1.90f;
    private static readonly float[] ShelfAt = { 0.36f, 0.94f, 1.52f };
    private const int SlotsPerShelf = 6;

    /// <summary>Sol's shelf unit (SHOP1): two real shop.shelf models side by side against the wall inside the door.</summary>
    private void BuildSolShelf()
    {
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Shop) is not { } sol) return;
        var unit = new StaticBody3D { Name = "SolShelf", Position = new Vector3(4.56f, 0, 1.4f), RotationDegrees = new Vector3(0, -90, 0) };
        if (Props.HasModel("shop.shelf"))
        {
            foreach (float bx in new[] { -0.77f, 0.77f })
            {
                var bay = Props.Make("shop.shelf");
                bay.Position = new Vector3(bx, 0, 0);
                bay.Scale = new Vector3(0.85f, 1.0f, 1.0f);
                unit.AddChild(bay);
            }
        }
        else
        {
            var wood = new Color(0.46f, 0.31f, 0.19f);
            var lp = new LowPoly().Box(new Vector3(0, ShelfTop / 2, -ShelfDepth / 2 + 0.012f), new Vector3(ShelfLen, ShelfTop, 0.024f), wood.Darkened(0.15f));
            foreach (float x in new[] { -ShelfLen / 2, ShelfLen / 2 }) lp.Box(new Vector3(x, ShelfTop / 2, 0), new Vector3(0.03f, ShelfTop, ShelfDepth), wood);
            foreach (float y in ShelfAt.Append(ShelfTop)) lp.Box(new Vector3(0, y - 0.012f, 0), new Vector3(ShelfLen, 0.024f, ShelfDepth), wood);
            unit.AddChild(lp.Instance("Frame"));
        }
        unit.AddChild(new LowPoly().Box(new Vector3(0, ShelfTop + 0.12f, -ShelfDepth / 2 + 0.03f), new Vector3(1.5f, 0.22f, 0.02f), new Color(0.16f, 0.2f, 0.36f)).Instance("Header"));
        unit.AddChild(new Label3D
        {
            Text = "FOR THE HOME", Position = new Vector3(0, ShelfTop + 0.12f, -ShelfDepth / 2 + 0.045f), FontSize = 48, PixelSize = 0.0028f,
            Modulate = new Color(0.95f, 0.9f, 0.7f), OutlineSize = 0, Shaded = true,
        });
        unit.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(ShelfLen, ShelfTop, ShelfDepth) }, Position = new Vector3(0, ShelfTop / 2, 0) });
        _shelfSlots = new Node3D { Name = "Piles" };
        unit.AddChild(_shelfSlots);
        sol.Body.AddChild(unit);
        _shelfUnit = unit;

        // Place a trade-carton stack (box.card) on Sol's glass counter display so exchange-card cartons are visible in-shop
        if (Props.HasModel("box.card"))
        {
            var cardDisplay = Props.Make("box.card");
            cardDisplay.Name = "CounterCardBox";
            cardDisplay.Position = new Vector3(2.25f, 1.00f, TownBuilder.ShopCounterZ);
            cardDisplay.RotationDegrees = new Vector3(0, -14, 0);
            cardDisplay.Scale = new Vector3(0.75f, 0.75f, 0.75f);
            sol.Body.AddChild(cardDisplay);
        }

        // RICH2: Diegetic Weekly Trade Bulletin board mounted above Sol's shop counter
        var board = new LowPoly().Box(new Vector3(-1.35f, 1.92f, TownBuilder.ShopCounterZ - 0.55f), new Vector3(1.16f, 0.30f, 0.03f), new Color(0.14f, 0.24f, 0.28f)).Instance("TradeBulletin");
        _solBulletinLabel = new Label3D
        {
            Text = MarketEventsRules.Current(Sim.State).Headline,
            Position = new Vector3(-1.35f, 1.92f, TownBuilder.ShopCounterZ - 0.525f),
            FontSize = 32, PixelSize = 0.0020f,
            Modulate = new Color(0.98f, 0.92f, 0.62f), OutlineSize = 0, Width = 540,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        sol.Body.AddChild(board);
        sol.Body.AddChild(_solBulletinLabel);
    }

    /// <summary>Map each catalogue item to its SHOP1 Blender carton model and shelf scale.</summary>
    private static (string PropId, float Scale, float Height) BoxSpecFor(CatalogueItemDef item)
    {
        if (item.Id is "prod-extension" or "prod-secondline" || item.Kind == ItemKind.Plant)
            return ("box.cable", 0.52f, 0.17f);
        if (item.Id is "cat-rotary" or "cat-pushbutton" or "cat-cordless1" or "cat-cordless2" or "cat-dect" or "prod-answerphone" or "cat-voip")
            return ("box.phone", 0.68f, 0.115f);
        if (item.Id is "kit-modem" or "cat-coupler" or "cat-1200" or "prod-fastmodem" or "cat-9600" or "prod-14k"
            or "cat-288" or "cat-336" or "cat-56k" or "cat-wifi1" or "cat-wifi2" or "cat-wifi3" or "cat-hub")
            return ("box.modem", 0.62f, 0.082f);
        if (item.Id == "cat-ringerbooster" || item.Kind == ItemKind.Tool)
            return ("box.tool", 0.66f, 0.098f);
        if (item.Kind == ItemKind.Card)
            return ("box.card", 0.56f, 0.052f);
        return ("box.appliance", 0.46f, 0.142f);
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
        int[] order = { 2, 1, 0 };   // eye level (1.52 m) first, middle (0.94 m), bottom (0.36 m)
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

    /// <summary>One thing's pile on the shelf: real SHOP1 box.* models (up to 3 shown, gaps when sold) and its price card on the rail.</summary>
    private Node3D Pile(CatalogueItemDef item, Vector3 at, float slotW)
    {
        var s = Sim.State;
        int n = Stock.Count(s, _content, item);
        var pile = new Interactable { Name = $"Pile-{item.Id}", Position = at, CollisionLayer = 2, CollisionMask = 0 };
        pile.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(slotW - 0.04f, 0.44f, ShelfDepth) }, Position = new Vector3(0, 0.22f, 0) });

        var (propId, sc, bh) = BoxSpecFor(item);
        int shown = Math.Min(n, 4);
        if (shown > 0 && Props.HasModel(propId))
        {
            for (int b = 0; b < shown; b++)
            {
                int across = b % 2, up = b / 2;
                var box = Props.Make(propId);
                box.Name = $"Box-{b}";
                float bx = shown == 1 ? 0f : (across - 0.5f) * 0.215f;
                float bz = 0.03f + (up % 2) * -0.015f;
                box.Position = new Vector3(bx, up * (bh + 0.004f), bz);
                box.Scale = new Vector3(sc, sc, sc);
                box.RotationDegrees = new Vector3(0, (b % 2 == 0 ? 1 : -1) * 3f, 0);
                pile.AddChild(box);
            }
        }
        else if (n > 0)
        {
            var (bw, bhh, bd) = (0.18f, 0.11f, 0.22f);
            var lp = new LowPoly();
            for (int b = 0; b < shown; b++)
                lp.Box(new Vector3(((b % 2) - 0.5f) * (bw + 0.01f), bhh / 2 + (b / 2) * (bhh + 0.002f), 0.02f), new Vector3(bw, bhh, bd), new Color(0.78f, 0.66f, 0.48f));
            pile.AddChild(lp.Instance("Boxes"));
        }

        // the price card on shop.shelf's front price rail (z = +ShelfDepth/2)
        bool sold = n == 0;
        float railZ = ShelfDepth / 2 + 0.008f;
        var tag = new LowPoly().Box(new Vector3(0, -0.018f, railZ), new Vector3(slotW * 0.82f, 0.068f, 0.005f), sold ? new Color(0.96f, 0.86f, 0.3f) : new Color(0.97f, 0.96f, 0.92f));
        pile.AddChild(tag.Instance("Tag"));
        pile.AddChild(new Label3D
        {
            Text = sold ? $"SOLD OUT\nback {Clock.Weekday(Stock.RestockDay(s, item)).ToString()[..3]}" : $"{Short(item.Name)}\n${Stock.Price(s, _content, item)}",
            Position = new Vector3(0, -0.018f, railZ + 0.004f), FontSize = 32, PixelSize = 0.0011f, Modulate = sold ? new Color(0.7f, 0.1f, 0.08f) : new Color(0.1f, 0.1f, 0.12f),
            OutlineSize = 0, Shaded = true, Width = slotW * 0.80f / 0.0011f, AutowrapMode = TextServer.AutowrapMode.Off,
        });
        pile.Prompt = () => PilePrompt(item);
        pile.CanUse = () => !ShopShutNow() && Stock.CantBuy(Sim.State, _content, item) is null;
        pile.OnUse = () =>
        {
            if (ShopShutNow() || !Stock.Buy(Sim.State, _content, item.Id)) return;
            Sfx.Play("cash.till", pile.GlobalPosition);
            _pip.Once("shelf");
            SyncSolShelf();
        if (_solBulletinLabel is not null)
        {
            var bull = MarketEventsRules.Current(Sim.State);
            string want = $"{bull.Headline}";
            if (_solBulletinLabel.Text != want) _solBulletinLabel.Text = want;
        }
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

    // ---- SHOP1: Dunn's Disposals (Act 1), Millbrook's Trade Counter & Silicon Cellar (Act 2), Warehouse 9 (Act 4) ----
    private void BuildExtraShops()
    {
        _extraShops.Clear();
        var specs = new (string PropId, string Name, string Site, float East, float South, float Yaw, int MinAct, Vector3 Solid, Func<string> Prompt, Action OnUse)[]
        {
            ("shop.dunns", "Dunn's Disposals", "town-start", 92f, 2f, 0f, 1, new Vector3(7.2f, 3.8f, 5.6f),
                () => "Dunn's Disposals — second-hand NezTel surplus, half price, no warranty (some boxes already tired)",
                () => { _pip.Say("Dunn's Disposals: crates of grey surplus phones and old line cards. Cheap today, no promises next month."); }),
            ("shop.silicon-cellar", "The Silicon Cellar", "millbrook", 38f, 24f, 180f, 2, new Vector3(7.5f, 5.8f, 6.2f),
                () => "The Silicon Cellar — Millbrook's computer & newest-modem shop",
                () => { _pip.Say("The Silicon Cellar: beige towers and the newest modems in the window, at day-one prices."); }),
            ("shop.trade-counter", "Millbrook Trade Counter", "millbrook", 50f, 24f, 180f, 2, new Vector3(8.5f, 4.9f, 6.2f),
                () => Stock.OnStep(Sim.State).Any() || Sim.State.Parcels.Any(p => p.Day > Sim.State.Day)
                    ? "Millbrook Trade Counter — collect pending trade orders over the counter today"
                    : "Millbrook Trade Counter — Brannock & Hale's same-day trade counter (order from the catalogue on your desk)",
                () =>
                {
                    int collected = 0;
                    foreach (var p in Sim.State.Parcels) { if (p.Day > Sim.State.Day) { p.Day = Sim.State.Day; collected++; } }
                    int taken = Stock.TakeIn(Sim.State);
                    if (taken > 0 || collected > 0)
                    {
                        Sfx.Play("kit.pickup", _player.GlobalPosition);
                        _pip.Say($"Picked up {taken} trade box{(taken == 1 ? "" : "es")} over the counter — no waiting for the post.");
                    }
                    else _pip.Say("Millbrook Trade Counter: shelves of cables, cards and test gear ready for same-day pickup once ordered.");
                }),
            ("shop.warehouse9", "Warehouse 9 Electrical", "town-start", 108f, 1f, 0f, 4, new Vector3(12.6f, 5.8f, 7.6f),
                () => "Warehouse 9 Electrical — discount routers, cordless phones and flat TVs (cheap, plentiful, half your callbacks)",
                () => { _pip.Say("Warehouse 9 Electrical: stacked high, sold cheap. Every third router they sell ends up a callback on your spike."); }),
        };

        foreach (var sp in specs)
        {
            if (_planet.SiteById(sp.Site) is not { } site) continue;
            var host = new StaticBody3D { Name = sp.PropId.Replace('.', '_'), Transform = TownBuilder.Place(_planet, site, sp.East, sp.South, sp.Yaw) };
            host.AddChild(Props.Make(sp.PropId));
            // Paved concrete forecourt connecting the shop entrance to the street pavement
            float apronD = sp.Site == "town-start" ? 7.2f : 6.2f;
            float apronZ = sp.Solid.Z / 2 + apronD / 2 - 0.1f;
            host.AddChild(new LowPoly().Box(new Vector3(0, 0.025f, apronZ), new Vector3(sp.Solid.X + 0.8f, 0.05f, apronD), new Color(0.66f, 0.65f, 0.62f)).Instance("Forecourt").MadeOf("concrete"));
            var solid = new CollisionShape3D { Shape = new BoxShape3D { Size = sp.Solid }, Position = new Vector3(0, sp.Solid.Y / 2, 0) };
            host.AddChild(solid);
            var door = new Interactable
            {
                Name = "ShopDoor", Position = new Vector3(0, 1.15f, sp.Solid.Z / 2 + 0.25f),
                CollisionLayer = 2, CollisionMask = 0, Prompt = sp.Prompt, OnUse = sp.OnUse,
            };
            if (sp.PropId == "shop.trade-counter")
            {
                door.AltPrompt = () =>
                {
                    if (CertificationRules.NextEligible(Sim.State) is not { } next) return null;
                    long fee = DifficultyRules.IsGod(Sim.State) ? 0 : next.Cost;
                    return fee == 0
                        ? $"Sit {next.Title} Guild exam (waived)"
                        : $"Sit {next.Title} Guild exam (${fee})";
                };
                door.OnAlt = TrySitNextGuildExam;
            }
            door.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.4f, 2.2f, 0.5f) } });
            host.AddChild(door);
            _town.Root.AddChild(host);
            _extraShops.Add(new ExtraShop(sp.PropId, sp.Name, sp.Site, sp.East, sp.South, sp.Yaw, sp.MinAct, sp.Solid, host, solid, door));
        }
        SyncExtraShops();
    }

    private void SyncExtraShops()
    {
        int act = _shopActOverride ?? Sim.State.ActIndex;
        foreach (var sh in _extraShops)
        {
            bool open = act >= sh.MinAct;
            sh.Host.Visible = open;
            sh.Solid.Disabled = !open;
            sh.Door.CollisionLayer = open ? 2u : 0u;
        }
    }

    // ---- at home: the catalogue & order form on the desk, the magazine on the mat, the parcel on the step ----
    private void BuildPost(Node3D room, float back)
    {
        _catalogue = new TradeCatalogueView { Sim = Sim };
        _catalogueProp = RoomBuilder.Prop(room, "TradeCatalogue", new Vector3(0.6f, 0.74f, back + 0.66f), new Vector3(0.24f, 0.04f, 0.30f), new Color(0.85f, 0.72f, 0.2f),
            () => $"Pick up the trade catalogue ({Sim.State.WorldYear} edition)", () => Lift(_cataloguePaper!));
        _catalogueProp.RotationDegrees = new Vector3(0, 12, 0);
        if (Props.HasModel("room.catalogue"))
        {
            foreach (var c in _catalogueProp.GetChildren()) if (c is MeshInstance3D mi && mi.Mesh is BoxMesh) mi.Mesh = null;
            var catModel = Props.Make("room.catalogue");
            catModel.Position = new Vector3(0, -0.001f, 0);
            _catalogueProp.AddChild(catModel);
        }
        var catScreen = Screen(room, _catalogue, 0.2f, new Vector3(0, 0.041f, 0), new Vector3(-90, 0, 0), glows: false);
        catScreen.Reparent(_catalogueProp, false);
        catScreen.Visible = !Props.HasModel("room.catalogue");
        _cataloguePaper = Paper(_catalogueProp, catScreen, "the trade catalogue", () => InterfaceTier.Paper, new Color(0.85f, 0.72f, 0.2f), 0.012f, fill: 0.5f);
        _cataloguePaper.PickedUp += _ => { catScreen.Visible = true; _pip.Once("catalogue"); };

        // Brannock & Hale printed order-form pad beside the catalogue on the desk (SHOP1)
        _orderFormProp = new Interactable
        {
            Name = "OrderFormPad", Position = new Vector3(0.88f, 0.74f, back + 0.64f), RotationDegrees = new Vector3(0, -8, 0),
            CollisionLayer = 2, CollisionMask = 0,
            Prompt = () => "Brannock & Hale order form pad — open the trade catalogue to post an order",
            OnUse = () => { Lift(_cataloguePaper!); _catalogue.OnWheel(1); },
        };
        _orderFormProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.23f, 0.03f, 0.28f) }, Position = new Vector3(0, 0.015f, 0) });
        if (Props.HasModel("room.order-form"))
            _orderFormProp.AddChild(Props.Make("room.order-form"));
        else
            _orderFormProp.AddChild(new LowPoly().Box(new Vector3(0, 0.005f, 0), new Vector3(0.22f, 0.01f, 0.26f), new Color(0.95f, 0.94f, 0.90f)).Instance("Pad"));
        room.AddChild(_orderFormProp);

        _magazine = new MagazineView { Sim = Sim };
        _magazineProp = RoomBuilder.Prop(room, "Magazine", new Vector3(RoomBuilder.DoorX - 0.3f, 0.002f, RoomBuilder.D / 2 - 0.55f), new Vector3(0.22f, 0.016f, 0.29f), new Color(0.2f, 0.32f, 0.5f),
            () => Sim.State.Magazine is { } m ? $"Pick up The Linesman, the trade magazine (No. {m.Number}{(m.Read ? "" : ", not read yet")})" : "", () => Lift(_magazinePaper!));
        _magazineProp.RotationDegrees = new Vector3(0, 200, 0);
        _magazineProp.Visible = false;
        if (Props.HasModel("room.magazine"))
        {
            foreach (var c in _magazineProp.GetChildren()) if (c is MeshInstance3D mi && mi.Mesh is BoxMesh) mi.Mesh = null;
            _magazineProp.AddChild(Props.Make("room.magazine"));
        }
        var magScreen = Screen(room, _magazine, 0.2f, new Vector3(0, 0.017f, 0), new Vector3(-90, 0, 0), glows: false);
        magScreen.Reparent(_magazineProp, false);
        magScreen.Visible = !Props.HasModel("room.magazine");
        _magazinePaper = Paper(_magazineProp, magScreen, "the trade magazine", () => InterfaceTier.Paper, new Color(0.2f, 0.32f, 0.5f), 0.01f, fill: 0.5f);
        _magazinePaper.PickedUp += _ => { magScreen.Visible = true; if (Sim.State.Magazine is { } m) m.Read = true; _pip.Once("magazine"); };

        // the parcel: on the step outside your door, real SHOP1 room.parcel model (brown paper tied with twine + red stamp)
        _parcel = new Interactable { Name = "Parcel", Position = new Vector3(RoomBuilder.DoorX + 0.75f, 0.01f, RoomBuilder.D / 2 + 0.45f), CollisionLayer = 2, CollisionMask = 0, Visible = false };
        _parcel.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.42f, 0.28f, 0.34f) }, Position = new Vector3(0, 0.14f, 0) });
        if (Props.HasModel("room.parcel"))
            _parcel.AddChild(Props.Make("room.parcel"));
        else
            _parcel.AddChild(new LowPoly().Box(new Vector3(0, 0.14f, 0), new Vector3(0.42f, 0.28f, 0.32f), new Color(0.66f, 0.5f, 0.32f)).Instance("Box"));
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

    /// <summary>The slow tick: the shelf's piles, extra shop buildings, the parcel on the step, this month's magazine on the mat.</summary>
    private void WatchShops()
    {
        SyncSolShelf();
        if (_solBulletinLabel is not null)
        {
            var bull = MarketEventsRules.Current(Sim.State);
            string want = $"{bull.Headline}";
            if (_solBulletinLabel.Text != want) _solBulletinLabel.Text = want;
        }
        SyncExtraShops();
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
        if (_cataloguePaper is not null && Props.HasModel("room.catalogue")) _cataloguePaper.Screen.Visible = _cataloguePaper.Held;
        if (_magazinePaper is not null && Props.HasModel("room.magazine")) _magazinePaper.Screen.Visible = _magazinePaper.Held;
        if (_cataloguePaper?.Held == true) _catalogue.Rebuild();
    }
}
