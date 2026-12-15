using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public sealed record WonderDef(string Id, string Name, string Area, string Quip);

public sealed record SpecialistVehicleDef(string Id, string Name, int MinAct, long Price, string Effect);

/// <summary>Persistent state for WORLD-PACK2 (v49): planet wonder discoveries, specialist fleet & daily garage/cinema/library buffs.</summary>
public sealed class ExploreState
{
    public HashSet<string> Discovered { get; set; } = new();
    public HashSet<string> FleetOwned { get; set; } = new();
    public int TuneUpDay { get; set; } = -1;
    public int CinemaDay { get; set; } = -1;
    public int LibraryDay { get; set; } = -1;
    public int BoatCrossings { get; set; }
}

/// <summary>
/// Pure simulation rules for WORLD-PACK2:
/// - Planet Wonder Discovery Journal (12 iconic landmarks across settlements & countryside)
/// - Alf's Corner Garage Tune-Up + Specialist Fleet unlocks (4x4 Hill Rig, Cherry-Picker Bucket Truck, Harbour Motor Launch)
/// - The Rex Cinema matinees & Carnegie Library telecom manuals.
/// Zero impact on existing Act 5 progression or cash bands until interacted with.
/// </summary>
public static class ExploreRules
{
    public const long TuneUpPrice = 15;
    public const long CinemaPrice = 6;

    public static readonly IReadOnlyList<WonderDef> Wonders = new WonderDef[]
    {
        new("wonder.stone-circle", "The Seven Sisters Stone Circle", "Highmoor Ridge",
            "Seven granite megaliths aligned to the winter solstice. NezTel tried to bolt a microwave dish to the tallest one in 1978 and got run off by the parish council."),
        new("wonder.ruined-tower", "Wrenfold Ruined Watchtower", "Wrenfold Valley",
            "Sixteenth-century lookout tower. Ideal line-of-sight over the valley — and full of jackdaws."),
        new("wonder.campsite", "Pinewood 1980s Campsite", "Millbrook Woods",
            "Canvas A-frame tents and a crackling campfire ring. Somebody's brewing billy tea out here away from every telephone line."),
        new("wonder.signal-box", "Valley Junction Signal Box", "Church Lane South",
            "The old branch line closed in 1966, leaving this brick signal box with its brass levers still oiled."),
        new("wonder.lighthouse", "Farland Striped Lighthouse", "Farland Harbour",
            "Fourteen metres of red-and-white stone sweeping the channel. Keeps the ferry off the reef on stormy nights."),
        new("wonder.windmill", "Hollow Farm Windmill", "Hollow Farm",
            "Whitewashed sails still catching the valley breeze above Ruth's wheat fields."),
        new("wonder.garage", "Alf's Corner Garage & MOT", "Main Street East",
            "Smells of Castrol GTX and hot brake shoes. Alf can coax another twenty miles an hour out of a tired van."),
        new("wonder.cinema", "The Rex Art-Deco Cinema", "Millbrook Market",
            "Cream plaster, burgundy velvet, and 'Electric Dreams' playing on a sticky carpet. Worth every penny of a matinee."),
        new("wonder.chippy", "The Golden Cod Fish & Chips", "Farland Quay",
            "Wrapped in yesterday's Halden Chronicle with enough salt and vinegar to wake the dead."),
        new("wonder.beach-huts", "Pastel Seaside Beach Huts", "Eastgate Coast",
            "Coral, sky-blue, and butter-yellow timber huts facing the ocean breeze."),
        new("wonder.orchard", "Kettle Cross Cider Orchard", "Kettle Cross",
            "Stacked crates of windfall apples and an old oak cider press humming quietly behind the hedgerow."),
        new("wonder.scope", "Highmoor Brass Lookout Telescope", "Highmoor Ridge",
            "On a clear morning you can spot the Town Clock Tower, Hollow Farm's windmill, and Farland's lighthouse across the water."),
    };

    public static readonly IReadOnlyList<SpecialistVehicleDef> Fleet = new SpecialistVehicleDef[]
    {
        new("fleet.hillrig",     "4x4 Telco Hill Rig",            1, 280, "Permanent +22% off-road speed & 48° steep-hill climb"),
        new("fleet.workboat",    "TELO Harbour Motor Launch",     2, 320, "Instant channel crossings between Eastgate Quay & Farland Pier"),
        new("fleet.buckettruck", "TELO Cherry-Picker Truck",      2, 360, "Parked at your Yard: permanently 18% faster work holds"),
    };

    private static readonly Dictionary<string, WonderDef> WonderById = Wonders.ToDictionary(w => w.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, SpecialistVehicleDef> FleetById = Fleet.ToDictionary(f => f.Id, StringComparer.Ordinal);

    public static bool HasWonder(GameState s, string id) => s.Explore.Discovered.Contains(id);
    public static bool HasFleet(GameState s, string id) => s.Explore.FleetOwned.Contains(id);
    public static bool HasTuneUpToday(GameState s) => s.Explore.TuneUpDay == s.Day;
    public static bool HasCinemaToday(GameState s) => s.Explore.CinemaDay == s.Day;

    public static (bool IsNew, string Message) Discover(GameState s, string wonderId)
    {
        if (!WonderById.TryGetValue(wonderId, out var w)) return (false, "");
        bool isNew = s.Explore.Discovered.Add(wonderId);
        if (isNew)
        {
            s.Fitness.CardioXp = Math.Min(100, s.Fitness.CardioXp + 4);
            s.Emit(EventKind.Milestone, $"Discovered {w.Name} ({s.Explore.Discovered.Count}/{Wonders.Count} Planet Wonders).", w.Id);
            return (true, $"WONDER DISCOVERED ({s.Explore.Discovered.Count}/{Wonders.Count}): {w.Name} — {w.Quip}");
        }
        return (false, $"{w.Name}: {w.Quip}");
    }

    public static (bool Ok, string Message) BuyFleet(GameState s, string id)
    {
        if (!FleetById.TryGetValue(id, out var def)) return (false, "Unknown vehicle.");
        if (HasFleet(s, id)) return (false, $"You already own the {def.Name}.");
        if (s.ActIndex < def.MinAct) return (false, $"{def.Name} arrives in Act {def.MinAct}.");
        if (s.Cash < def.Price) return (false, $"Need ${def.Price} for the {def.Name}.");
        s.Cash -= def.Price;
        s.Explore.FleetOwned.Add(id);
        s.Emit(EventKind.Milestone, $"Commissioned {def.Name} (${def.Price}): {def.Effect}.", id);
        return (true, $"Commissioned {def.Name}! {def.Effect}.");
    }

    public static (bool Ok, string Message) GarageTuneUp(GameState s)
    {
        if (HasTuneUpToday(s) && s.Gear.Fuel >= 99f)
            return (false, "Alf: \"Carb's already tuned sweet as a nut today, mate.\"");
        if (s.Cash < TuneUpPrice) return (false, $"Need ${TuneUpPrice} for Alf's full van tune-up & top-off.");
        s.Cash -= TuneUpPrice;
        s.Explore.TuneUpDay = s.Day;
        s.Gear.Fuel = 100f;
        return (true, $"Alf's Garage: plugs gapped, tank brimmed & timing set (${TuneUpPrice}) — van purrs +18% quicker today!");
    }

    public static (bool Ok, string Message) WatchCinema(GameState s)
    {
        if (HasCinemaToday(s)) return (false, "Already caught today's showing at The Rex.");
        if (s.Cash < CinemaPrice) return (false, $"Ticket at The Rex is ${CinemaPrice}.");
        s.Cash -= CinemaPrice;
        s.Explore.CinemaDay = s.Day;
        s.Fitness.PumpDay = s.Day;
        foreach (var c in s.Customers.Where(c => c.Live))
            c.Satisfaction = Math.Min(100, c.Satisfaction + 1);
        return (true, $"The Rex Cinema (${CinemaPrice}): 'Electric Dreams' — left humming the synth theme! Morning Pump active & inspired.");
    }

    public static (bool Ok, string Message) ReadLibraryManual(GameState s)
    {
        if (s.Explore.LibraryDay == s.Day) return (false, "Already browsed the telecom shelf at Carnegie Library today.");
        s.Explore.LibraryDay = s.Day;
        s.Fitness.GripXp = Math.Min(100, s.Fitness.GripXp + 5);
        return (true, "Carnegie Library: studied the 1979 Post Office Line Plant Handbook (+5 Grip / faster technical holds!).");
    }

    public static float VanSpeedMultiplier(GameState s) => HasTuneUpToday(s) ? 1.18f : 1.0f;
    public static float OffRoadBonus(GameState s) => HasFleet(s, "fleet.hillrig") ? 1.22f : 1.0f;
    public static float FleetHoldMultiplier(GameState s) => HasFleet(s, "fleet.buckettruck") ? 0.82f : 1.0f;
}
