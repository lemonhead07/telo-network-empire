using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public enum GearKind { Personal, Fleet, Room }

public sealed record GearDef(
    string Id,
    string Name,
    GearKind Kind,
    string Store,
    int MinAct,
    long Price,
    string Effect);

/// <summary>Persistent state for GEAR1 (v47): owned personal gear, fleet upgrades, workshop HQ props, daily rituals & van fuel.</summary>
public sealed class GearState
{
    public HashSet<string> Owned { get; set; } = new();
    /// <summary>Van petrol tank (0..100). At 0 the van limps at 8 m/s — never a strand or fail state.</summary>
    public float Fuel { get; set; } = 100f;
    /// <summary>Broken salvage units waiting on the room workbench to be refurbished.</summary>
    public int SalvageQueue { get; set; }
    /// <summary>Lifetime salvage units refurbished at the workbench.</summary>
    public int RefurbishedTotal { get; set; }
    /// <summary>Day the player last brewed morning coffee (-1 = never).</summary>
    public int CoffeeDay { get; set; } = -1;
    /// <summary>Day the player last patted Patch the workshop cat (-1 = never).</summary>
    public int CatPatDay { get; set; } = -1;
    public int CatPats { get; set; }
    /// <summary>Walkman cassette index (0..2) and whether playing.</summary>
    public int TapeIndex { get; set; }
    public bool WalkmanOn { get; set; }
    /// <summary>Whether the brass headtorch is switched on.</summary>
    public bool TorchOn { get; set; }
    /// <summary>RICH1 (v55): Cumulative kilometres driven in the TELO van (shown on dashboard strip).</summary>
    public float OdometerKm { get; set; }
}

/// <summary>
/// Pure simulation rules for GEAR1 (Pillars 1, 2 & 3):
/// 1) Personal gear & everyday carry (boots, shoes, mac, tool belt, headtorch, walkman, pager, brick mobile)
/// 2) Wheels & fleet (BMX push-bike, van off-road tyres, roof pipe tube, rear shelving, TELO livery, petrol pump fuel)
/// 3) Room & workshop HQ (filter coffee maker, salvage refurb workbench, bulk stock shelves, comfy bed, home microcomputer, Patch the cat).
/// Every effect stays in Telo.Sim; zero impact on saves/timings until bought.
/// </summary>
public static class GearRules
{
    public const int MaxSalvageQueue = 6;
    public const long SalvageBuyPrice = 12;
    public const long SalvageSellPrice = 32;
    public const long RefuelPrice = 8;
    public const float MetresPerFuelPct = 180f;

    public static readonly string[] Tapes = { "1983 Synth", "Coastline Jazz", "Halden Pirate FM" };

    public static readonly IReadOnlyList<GearDef> Catalog = new GearDef[]
    {
        // ---- Pillar 1: Personal Gear & Everyday Carry ----
        new("gear.boots",      "Steel-Cap Hill Boots",      GearKind.Personal, "sols",    0,  28, "+12% walk & sprint pace, steeper hill grip"),
        new("gear.shoes",      "Track Running Shoes",       GearKind.Personal, "sols",    0,  34, "+22% sprint speed, snappier downhill slide"),
        new("gear.mac",        "Yellow Waterproof Mac",     GearKind.Personal, "sols",    0,  24, "Rainstorms never slow you down"),
        new("gear.belt",       "Linesman's Tool Belt",      GearKind.Personal, "sols",    0,  45, "15% faster work holds & jog with ladders/drums"),
        new("gear.torch",      "Brass Headtorch",           GearKind.Personal, "sols",    0,  22, "Toggle [H] warm headlamp for night shifts & attics"),
        new("gear.walkman",    "Pocket Cassette Walkman",   GearKind.Personal, "sols",    0,  30, "Play & switch 80s tapes on the move [T]"),
        new("gear.pager",      "Belt Pager",                GearKind.Personal, "sols",    1,  35, "Live street beeps whenever a town line faults"),
        new("gear.brickphone", "1988 Brick Mobile",         GearKind.Personal, "silicon", 2, 160, "Check stock & crew status from the street"),
        new("gear.tdr",        "TDR Pulse Reflectometer",   GearKind.Personal, "silicon", 2, 135, "Exact metre-accurate fault distance at frame, pillars & pits"),

        // ---- Pillar 2: Your Wheels & Fleet ----
        new("fleet.bike",      "Second-Hand BMX Bike",      GearKind.Fleet,    "sols",    0,  45, "Parked outside your door: 11.5 m/s & rings bell"),
        new("van.tyres",       "All-Terrain Off-Road Tyres",GearKind.Fleet,    "dunns",   1, 110, "Van keeps 18.5 m/s off-road & climbs 44° hills"),
        new("van.roofrack",    "Roof Conduit Pipe Tube",    GearKind.Fleet,    "dunns",   1,  95, "Mounted roof pipe tube + faster heavy kit handling"),
        new("van.shelving",    "Rear Van Shelving Kit",     GearKind.Fleet,    "trade",   1, 140, "Fitted rear racks in the van; +2 spare carry slots"),
        new("van.livery",      "TELO Teal & Amber Livery",  GearKind.Fleet,    "trade",   2, 180, "Custom company paint job (+5% local word of mouth)"),

        // ---- Pillar 3: Room, Workshop & Depot HQ ----
        new("room.coffee",     "Filter Coffee Maker",       GearKind.Room,     "sols",    0,  38, "Brew a daily cup for +12% sprint & 10% faster holds"),
        new("room.cat",        "Patch the Cat & Basket",    GearKind.Room,     "sols",    0,  15, "Workshop cat by your desk; pat daily for +5% focus"),
        new("room.stockshelf", "Bulk Spare-Parts Shelving", GearKind.Room,     "sols",    0,  65, "Stacked timber stock rack; 10% off bulk & salvage"),
        new("room.workbench",  "Solder Refurb Workbench",   GearKind.Room,     "dunns",   1,  95, "Buy broken salvage ($12), refurb into modems or sell ($32)"),
        new("room.comfybed",   "Sprung Comfy Mattress",     GearKind.Room,     "sols",    1,  75, "Wake up refreshed: +6% permanent base pace"),
        new("room.homepc",     "1984 Home Microcomputer",   GearKind.Room,     "silicon", 2, 120, "Glowing green CRT on your desk tracking live empire stats"),
    };

    private static readonly Dictionary<string, GearDef> ById = Catalog.ToDictionary(g => g.Id, StringComparer.Ordinal);

    public static GearDef? Find(string id) => ById.TryGetValue(id, out var d) ? d : null;
    public static bool Has(GameState s, string id) => s.Gear.Owned.Contains(id);
    public static IEnumerable<GearDef> ForStore(string store, int actIndex) =>
        Catalog.Where(g => g.Store == store && g.MinAct <= actIndex);

    public static (bool Ok, string Message) Buy(GameState s, string id)
    {
        if (!ById.TryGetValue(id, out var def)) return (false, "Unknown item.");
        if (Has(s, id)) return (false, $"You already own the {def.Name}.");
        if (s.ActIndex < def.MinAct) return (false, $"{def.Name} arrives in Act {def.MinAct}.");
        long price = MarketEventsRules.AdjustedGearPrice(s, def.Price);
        if (s.Cash < price) return (false, $"Need ${price} for {def.Name}.");

        s.Cash -= price;
        s.Gear.Owned.Add(id);
        int disc = MarketEventsRules.GearDiscountPct(s);
        string discNote = disc > 0 ? $" (-{disc}% surplus sale!)" : "";
        s.Emit(EventKind.Milestone, $"Bought {def.Name} (${price}{discNote}): {def.Effect}.", id);
        return (true, $"Bought {def.Name} (${price}){discNote}.");
    }

    public static bool HasCoffeeToday(GameState s) => Has(s, "room.coffee") && s.Gear.CoffeeDay == s.Day;
    public static bool HasCatBuffToday(GameState s) => Has(s, "room.cat") && s.Gear.CatPatDay == s.Day;

    public static (bool Ok, string Message) BrewCoffee(GameState s)
    {
        if (!Has(s, "room.coffee")) return (false, "No coffee maker yet.");
        if (s.Gear.CoffeeDay == s.Day) return (false, "Pot's already had its morning run — still buzzing.");
        s.Gear.CoffeeDay = s.Day;
        return (true, "Fresh filter coffee! Feeling sharp for today's shift.");
    }

    public static (bool Ok, string Message) PatCat(GameState s)
    {
        if (!Has(s, "room.cat")) return (false, "No workshop cat yet.");
        bool firstToday = s.Gear.CatPatDay != s.Day;
        s.Gear.CatPatDay = s.Day;
        s.Gear.CatPats++;
        return (true, firstToday
            ? "Patch purrs like a 300-baud carrier wave. Good focus for today."
            : "Patch blinks slowly from the basket and kneads the blanket.");
    }

    public static long SalvagePrice(GameState s) =>
        Has(s, "room.stockshelf") ? SalvageBuyPrice - 2 : SalvageBuyPrice;

    public static (bool Ok, string Message) BuySalvage(GameState s)
    {
        if (!Has(s, "room.workbench")) return (false, "Need the Solder Refurb Workbench first.");
        if (s.Gear.SalvageQueue >= MaxSalvageQueue) return (false, "Workbench salvage tray is full (6 units).");
        long price = SalvagePrice(s);
        if (s.Cash < price) return (false, $"Need ${price} for a broken salvage unit.");
        s.Cash -= price;
        int add = Math.Min(MaxSalvageQueue - s.Gear.SalvageQueue, 1 + MarketEventsRules.BonusSalvageUnits(s));
        s.Gear.SalvageQueue += add;
        string bonusNote = add > 1 ? " (+1 auction bonus!)" : "";
        return (true, $"Picked up {add} broken salvage unit{(add == 1 ? "" : "s")} (${price}){bonusNote} — {s.Gear.SalvageQueue} on the bench.");
    }

    /// <summary>Refurbish one broken unit on the workbench: keep as a spare modem or resell for cash.</summary>
    public static (bool Ok, string Message) RefurbishSalvage(GameState s, bool keepAsModem = true)
    {
        if (!Has(s, "room.workbench")) return (false, "Need the Solder Refurb Workbench first.");
        if (s.Gear.SalvageQueue <= 0) return (false, "No broken salvage units on the bench.");
        s.Gear.SalvageQueue--;
        s.Gear.RefurbishedTotal++;
        if (keepAsModem)
        {
            s.Modems++;
            return (true, $"Refurbished salvage into a working modem ({s.Modems} in stock).");
        }
        s.Cash += SalvageSellPrice;
        return (true, $"Refurbished & sold salvage unit for ${SalvageSellPrice}!");
    }

    /// <summary>Gentle fuel consumption while driving. Never strands the player (0% = limp mode).</summary>
    public static void ConsumeFuel(GameState s, float metresDriven)
    {
        if (metresDriven <= 0) return;
        float scale = DifficultyRules.FuelDrainScale(s);
        if (scale <= 0f) return;
        s.Gear.Fuel = MathF.Max(0f, s.Gear.Fuel - (metresDriven * scale) / MetresPerFuelPct);
    }

    public static (bool Ok, string Message) Refuel(GameState s)
    {
        if (s.Gear.Fuel >= 98f) return (false, "Tank is already full.");
        if (s.Cash < RefuelPrice) return (false, $"Need ${RefuelPrice} to top up the tank.");
        s.Cash -= RefuelPrice;
        s.Gear.Fuel = 100f;
        return (true, $"Tank brimmed for ${RefuelPrice} (100%).");
    }

    public static List<string> AvailableTapes(GameState s)
    {
        var list = new List<string>(Tapes);
        foreach (var t in LivingWorldRules.CollectibleTapes)
            if (s.Living.TapesFound.Contains(t.Id)) list.Add(t.Title);
        return list;
    }

    public static string CycleTape(GameState s)
    {
        if (!Has(s, "gear.walkman")) return "No cassette player.";
        var pool = AvailableTapes(s);
        if (!s.Gear.WalkmanOn)
        {
            s.Gear.WalkmanOn = true;
            return $"Walkman playing: {pool[s.Gear.TapeIndex % pool.Count]}";
        }
        s.Gear.TapeIndex = (s.Gear.TapeIndex + 1) % (pool.Count + 1);
        if (s.Gear.TapeIndex == pool.Count)
        {
            s.Gear.TapeIndex = 0;
            s.Gear.WalkmanOn = false;
            return "Walkman clicked off.";
        }
        return $"Tape switched: {pool[s.Gear.TapeIndex]}";
    }

    // ---- Computed live multipliers (single source of truth in Telo.Sim) ----

    public static float WalkMultiplier(GameState s, bool inStorm = false)
    {
        float m = 1f;
        if (Has(s, "gear.boots")) m += 0.12f;
        if (Has(s, "room.comfybed")) m += 0.06f;
        if (inStorm && !Has(s, "gear.mac")) m *= 0.88f;
        return m;
    }

    public static float SprintMultiplier(GameState s, bool inStorm = false)
    {
        float m = WalkMultiplier(s, inStorm);
        if (Has(s, "gear.shoes")) m += 0.22f;
        if (HasCoffeeToday(s)) m += 0.12f;
        return m;
    }

    public static float CarryPace(GameState s)
    {
        float pace = 0.60f;
        if (Has(s, "gear.belt")) pace += 0.20f;
        if (Has(s, "van.roofrack")) pace += 0.08f;
        return MathF.Min(0.95f, pace);
    }

    /// <summary>Multiplier on hold durations (&lt; 1.0 means faster work).</summary>
    public static float HoldDurationScale(GameState s)
    {
        float scale = 1f;
        if (Has(s, "gear.belt")) scale *= 0.85f;
        if (HasCoffeeToday(s)) scale *= 0.90f;
        if (HasCatBuffToday(s)) scale *= 0.95f;
        return MathF.Max(0.65f, scale);
    }

    public static float ClimbFloorAngleDeg(GameState s) => Has(s, "gear.boots") ? 64f : 58f;
    public static float SlideSpeedMultiplier(GameState s) => Has(s, "gear.shoes") ? 1.55f : 1.35f;
    public static float VanOffRoadSpeed(GameState s) => Has(s, "van.tyres") ? 18.5f : 11f;
    public static float VanClimbAngleDeg(GameState s) => Has(s, "van.tyres") ? 44f : 36f;
    public static float VanFuelSpeedCap(GameState s) => s.Gear.Fuel > 0.1f ? 999f : 8f;
    public static int VanExtraCarrySlots(GameState s) => Has(s, "van.shelving") ? 2 : 0;
}
