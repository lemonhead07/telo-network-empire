using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public sealed record BusStopDef(string Id, string Name, string SiteId, int MinAct, float East, float South);

public sealed record ErrandDef(
    string Id,
    string Title,
    string Area,
    string SiteId,
    int MinAct,
    long Reward,
    float East,
    float South,
    string CompletionLine);

public sealed record CollectibleTapeDef(
    string Id,
    string Title,
    string Area,
    string SiteId,
    float East,
    float South,
    string Flavour);

/// <summary>
/// Persistent state for LIVE1 (v50): Route 42 bus rides, daily noticeboard errands,
/// Saturday village market bargains, collectible Walkman cassette tapes, crew overtime surges & remote machine checks.
/// </summary>
public sealed class LivingWorldState
{
    public int BusRides { get; set; }
    public int BusDestIndex { get; set; }
    public string? ActiveErrandId { get; set; }
    public int ErrandDay { get; set; } = -1;
    public int ErrandDoneDay { get; set; } = -1;
    public int ErrandsCompleted { get; set; }
    public int MarketBundleDay { get; set; } = -1;
    public int MarketSconeDay { get; set; } = -1;
    public HashSet<string> TapesFound { get; set; } = new();
    public HashSet<string> OvertimeProjects { get; set; } = new();
    public int RemoteChecks { get; set; }
}

/// <summary>
/// Pure simulation rules for LIVE1 (Living World & Pace Pack):
/// - Catchable Route 42 Bus between unlocked mainland bus shelters ($2 fare)
/// - Daily Community Noticeboard Errands (12 handcrafted small-town side runs)
/// - Saturday Village Market & Fete surplus bundles + scones
/// - 5 collectible 1980s Walkman cassette tapes hidden across settlements & wonders
/// - Remote answering-machine pulse checks (via red phone boxes or 1988 Brick Mobile).
/// Deterministic via DetRng; zero impact on Act 5 script-player progression unless used by the player.
/// </summary>
public static class LivingWorldRules
{
    public const long BusFare = 2;
    public const long MarketBundlePrice = 14;
    public const long MarketSconePrice = 3;

    public static readonly IReadOnlyList<BusStopDef> BusStops = new BusStopDef[]
    {
        new("town",      "Main Street (Town)", "town-start",   0, -10.5f, 23.8f),
        new("eastgate",  "Eastgate High St",   "eastgate",     0,  18.0f, 14.6f),
        new("wrenfold",  "Wrenfold Green",     "wrenfold",     1,  -8.0f, 14.6f),
        new("kettle",    "Kettle Cross",       "kettle-cross", 1, -10.0f, 14.6f),
        new("highmoor",  "Highmoor Ridge",     "highmoor",     2, -16.0f, 14.6f),
        new("millbrook", "Millbrook Market",   "millbrook",    2, -10.0f, 14.6f),
    };

    public static readonly IReadOnlyList<ErrandDef> Errands = new ErrandDef[]
    {
        new("errand.bakery-bread", "Deliver Mavis's warm loaf to Dot Brennan's gate", "Main Street", "town-start", 0, 18, -22.0f, 11.2f,
            "Dot beamed from the porch and pressed $18 and a peppermint into your hand."),
        new("errand.alf-belt", "Drop a spare alternator belt at Alf's Corner Garage", "Main Street East", "town-start", 0, 22, 62.5f, 27.5f,
            "Alf wiped his knuckles on a rag: 'Lifesaver! Here's $22 for the run.'"),
        new("errand.eastgate-flyers", "Deliver fresh Halden Chronicle bundles to Eastgate", "Eastgate", "eastgate", 0, 24, 9.5f, 12.0f,
            "The Eastgate newsagent stacked the bundles neatly and tipped you $24."),
        new("errand.hollow-reel", "Run a spare jumper coil out to Hollow Farm Windmill", "Hollow Farm", "farm-hollow", 0, 28, -20.0f, -20.5f,
            "Ruth Adeyemi waved from the barn: 'Saved me a trip into town — $28 and fresh apples!'"),
        new("errand.signal-oil", "Drop brass lever oil at Valley Junction Signal Box", "Church Lane South", "town-start", 0, 22, -46.0f, -29.0f,
            "Old Arthur oiled the point levers until they gleamed and handed over $22."),
        new("errand.wrenfold-bell", "Deliver spare bell rope to Wrenfold Watchtower path", "Wrenfold", "wrenfold", 1, 30, 34.0f, -24.0f,
            "The parish warden tested the knot twice and paid $30 from the village tin."),
        new("errand.kettle-jukebox", "Drop a spare rectifier valve at the Drover's Arms", "Kettle Cross", "kettle-cross", 1, 32, 11.5f, 11.5f,
            "The jukebox warmed straight back up to 1983 synth-pop — $32 from behind the bar!"),
        new("errand.orchard-fuses", "Deliver cider-press fuses to Kettle Cross Orchard", "Kettle Cross", "kettle-cross", 1, 28, -30.0f, -22.0f,
            "The press hummed back to life immediately — $28 and a bottle of cloudy scrumpy."),
        new("errand.highmoor-scope", "Deliver lens cloth & grease to Highmoor Lookout Telescope", "Highmoor Ridge", "highmoor", 2, 36, 30.5f, -23.0f,
            "You polished the brass eyepiece until Farland's lighthouse shone crisp — $36 council fee."),
        new("errand.millbrook-cinema", "Deliver a spare lobby handset to The Rex Cinema", "Millbrook", "millbrook", 2, 38, 18.5f, -14.5f,
            "The usher clipped it straight in and slipped you $38 plus a handful of butterkist."),
        new("errand.millbrook-library", "Return a 1974 wiring manual to Carnegie Library", "Millbrook", "millbrook", 2, 34, -34.0f, -15.5f,
            "The librarian stamped it three days early with a rare smile — $34 courier fee."),
        new("errand.farland-chippy", "Drop waterproof order pads at The Golden Cod", "Farland Quay", "farland", 3, 44, -17.5f, 11.5f,
            "Salted chips steaming on the counter and $44 dry in your pocket!"),
    };

    public static readonly IReadOnlyList<CollectibleTapeDef> CollectibleTapes = new CollectibleTapeDef[]
    {
        new("tape.copper-rain",     "Copper & Rain",        "Hollow Farm Windmill",   "farm-hollow", -20.0f, -21.5f, "Warm acoustic guitar recorded beside a humming farmhouse transformer."),
        new("tape.midnight-exchange","Midnight Exchange",   "Highmoor Stone Circle",  "highmoor",    26.0f, -27.5f, "Late-night analogue synth arpeggios taped off a 1984 pirate relay."),
        new("tape.harbour-dub",     "Harbour Foghorn Dub",  "Farland Quay",           "farland",    -16.5f,  14.5f, "Deep basslines and distant lighthouse foghorns on C90 chrome."),
        new("tape.wrenfold-brass",  "Wrenfold Brass Band",  "Wrenfold Watchtower",    "wrenfold",    36.5f, -26.5f, "Upbeat village green brass march — keeps a spring in your step."),
        new("tape.silicon-acid",    "Silicon Cellar Acid",  "Millbrook Rex Cinema",   "millbrook",   21.0f, -13.5f, "Crisp 1987 drum-machine tracks traded behind the projection booth."),
    };

    private static readonly Dictionary<string, BusStopDef> StopById = BusStops.ToDictionary(b => b.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, ErrandDef> ErrandById = Errands.ToDictionary(e => e.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, CollectibleTapeDef> TapeById = CollectibleTapes.ToDictionary(t => t.Id, StringComparer.Ordinal);

    // ---- Route 42 Bus Service ----

    public static List<BusStopDef> UnlockedStops(GameState s) =>
        BusStops.Where(b => b.MinAct <= s.ActIndex).ToList();

    public static BusStopDef? FindStop(string id) => StopById.TryGetValue(id, out var d) ? d : null;

    public static BusStopDef CurrentBusDest(GameState s, string fromStopId)
    {
        var choices = UnlockedStops(s).Where(b => b.Id != fromStopId).ToList();
        if (choices.Count == 0) return BusStops[0];
        return choices[Math.Abs(s.Living.BusDestIndex) % choices.Count];
    }

    public static BusStopDef CycleBusDest(GameState s, string fromStopId)
    {
        var choices = UnlockedStops(s).Where(b => b.Id != fromStopId).ToList();
        if (choices.Count == 0) return BusStops[0];
        s.Living.BusDestIndex = (s.Living.BusDestIndex + 1) % choices.Count;
        return choices[s.Living.BusDestIndex];
    }

    public static (bool Ok, int TravelMins, string Message) TakeBus(GameState s, string fromStopId, string toStopId)
    {
        if (fromStopId == toStopId) return (false, 0, "You're already at that stop.");
        if (!StopById.TryGetValue(toStopId, out var dest)) return (false, 0, "Unknown bus stop.");
        if (dest.MinAct > s.ActIndex) return (false, 0, $"Route 42 doesn't serve {dest.Name} until Act {dest.MinAct}.");
        if (s.Cash < BusFare) return (false, 0, $"Route 42 fare is ${BusFare} — short on bus coins.");

        s.Cash -= BusFare;
        s.Living.BusRides++;
        int mins = (fromStopId == "town" && toStopId == "eastgate") || (fromStopId == "eastgate" && toStopId == "town") ? 10 : 18;
        s.Minute = Math.Min(22 * 60 + 30, s.Minute + mins);
        return (true, mins, $"Route 42 dropped you at {dest.Name} (${BusFare} fare, {mins} min ride).");
    }

    // ---- Daily Community Noticeboard Errands ----

    public static ErrandDef ErrandForDay(GameState s)
    {
        var pool = Errands.Where(e => e.MinAct <= s.ActIndex).ToList();
        var rng = new DetRng(DetRng.Derive(s.Seed, $"live-errand:{s.Day}"));
        return pool[rng.Next(pool.Count)];
    }

    public static ErrandDef? ActiveErrand(GameState s)
    {
        if (s.Living.ErrandDay != s.Day || string.IsNullOrEmpty(s.Living.ActiveErrandId)) return null;
        return ErrandById.TryGetValue(s.Living.ActiveErrandId, out var d) ? d : null;
    }

    public static bool ErrandDoneToday(GameState s) => s.Living.ErrandDoneDay == s.Day;

    public static (bool Ok, string Message) AcceptErrand(GameState s)
    {
        if (ErrandDoneToday(s))
            return (false, "Today's community errand is already wrapped up — fresh card goes up tomorrow morning!");
        var today = ErrandForDay(s);
        if (ActiveErrand(s) is { } cur)
            return (true, $"Active errand: {cur.Title} ({cur.Area}, pays ${cur.Reward}). Look for the twine-tied parcel!");
        s.Living.ActiveErrandId = today.Id;
        s.Living.ErrandDay = s.Day;
        return (true, $"Pinned today's errand: {today.Title} ({today.Area} · ${today.Reward} reward).");
    }

    public static (bool Ok, string Message) CompleteErrand(GameState s, string errandId)
    {
        var active = ActiveErrand(s);
        if (active is null || active.Id != errandId)
            return (false, "Pin today's errand at a town noticeboard first.");

        s.Living.ActiveErrandId = null;
        s.Living.ErrandDoneDay = s.Day;
        s.Living.ErrandsCompleted++;
        int bonusPct = MarketEventsRules.PayoutBonusPct(s);
        long pay = bonusPct > 0 ? (active.Reward * (100 + bonusPct) + 50) / 100 : active.Reward;
        s.Cash += pay;
        s.Fitness.CardioXp = Math.Min(100, s.Fitness.CardioXp + 4);
        foreach (var c in s.Customers.Where(c => c.Live))
            c.Satisfaction = Math.Min(100, c.Satisfaction + 1);
        string rushNote = bonusPct > 0 ? $" (+{bonusPct}% rush!)" : "";
        s.Emit(EventKind.Milestone, $"Completed errand ({s.Living.ErrandsCompleted}): {active.Title} (+${pay}{rushNote}).", active.Id);
        return (true, $"ERRAND DONE (+${pay}{rushNote}, +Cardio, town mood +1): {active.CompletionLine}");
    }

    // ---- Saturday Village Market & Fete ----

    public static bool IsMarketDay(GameState s) =>
        new GameDate(s.Day).ToDate().DayOfWeek == DayOfWeek.Saturday;

    public static (bool Ok, string Message) BuyMarketBundle(GameState s)
    {
        if (!IsMarketDay(s))
            return (false, "Market stalls open Saturdays — come back then for surplus telecom bargains!");
        if (s.Living.MarketBundleDay == s.Day)
            return (false, "Already picked over today's Saturday surplus crate — fresh box next Saturday!");
        if (s.Cash < MarketBundlePrice)
            return (false, $"Saturday surplus bundle is ${MarketBundlePrice}.");

        s.Cash -= MarketBundlePrice;
        s.Living.MarketBundleDay = s.Day;
        var rng = new DetRng(DetRng.Derive(s.Seed, $"market:{s.Day}"));
        int roll = rng.Next(3);
        if (roll == 0 && GearRules.Has(s, "room.workbench") && s.Gear.SalvageQueue <= GearRules.MaxSalvageQueue - 2)
        {
            s.Gear.SalvageQueue += 2;
            s.Cash += 6;
            return (true, $"Saturday Market steal! Two repairable modem chassis for your workbench (+$6 spare change in the tin).");
        }
        if (roll == 1)
        {
            long val = 32;
            s.Cash += val;
            s.Fitness.StrengthXp = Math.Min(100, s.Fitness.StrengthXp + 3);
            return (true, $"Saturday Market bargain! Sold a box of clean brass terminal blocks & copper offcuts for ${val} (+Strength).");
        }
        long handsets = 26;
        s.Cash += handsets;
        foreach (var c in s.Customers.Where(c => c.Live))
            c.Satisfaction = Math.Min(100, c.Satisfaction + 2);
        return (true, $"Saturday Market find! Vintage rotary parts brought in ${handsets} and lifted town spirits (+2 mood)!");
    }

    public static (bool Ok, string Message) BuyMarketScone(GameState s)
    {
        if (!IsMarketDay(s))
            return (false, "Tea & scones stall opens Saturdays!");
        if (s.Living.MarketSconeDay == s.Day)
            return (false, "Still full from your Saturday scone & lemonade!");
        if (s.Cash < MarketSconePrice)
            return (false, $"Lemonade & fresh scone is ${MarketSconePrice}.");

        s.Cash -= MarketSconePrice;
        s.Living.MarketSconeDay = s.Day;
        s.Fitness.PumpDay = s.Day;
        s.Fitness.CardioXp = Math.Min(100, s.Fitness.CardioXp + 3);
        return (true, "Warm jam scone & fizzy lemonade at the Saturday Market! (+Morning Pump & +Cardio)");
    }

    // ---- Collectible 1980s Walkman Cassette Tapes ----

    public static bool HasTape(GameState s, string tapeId) => s.Living.TapesFound.Contains(tapeId);

    public static (bool Ok, string Message) CollectTape(GameState s, string tapeId)
    {
        if (!TapeById.TryGetValue(tapeId, out var def)) return (false, "Unknown tape.");
        if (!s.Living.TapesFound.Add(tapeId))
            return (false, $"Already added '{def.Title}' to your Walkman collection.");

        s.Fitness.CardioXp = Math.Min(100, s.Fitness.CardioXp + 5);
        s.Emit(EventKind.Milestone, $"Found Walkman tape '{def.Title}' ({s.Living.TapesFound.Count}/{CollectibleTapes.Count}).", tapeId);
        return (true, $"TAPE FOUND ({s.Living.TapesFound.Count}/{CollectibleTapes.Count}): '{def.Title}' — {def.Flavour} Press [T] to spin it!");
    }

    // ---- Remote Answering Machine & Empire Pulse ----

    public static (bool TookMessage, string Message) RemotePulseSummary(GameState s, ContentDb c, string via, bool tookMessage, string? signedName)
    {
        s.Living.RemoteChecks++;
        int faults = s.Faults.Count;
        int crews = s.DelegatedProjects.Count;
        var err = ActiveErrand(s);
        string msgPart = tookMessage
            ? (signedName is not null ? $"Remote machine ({via}): new signup — {signedName}!" : $"Remote machine ({via}): logged a waiting customer call.")
            : $"Remote machine ({via}): {s.MessagesWaiting} msg waiting.";
        string opsPart = $" Faults: {faults} | Crews active: {crews}" + (err is not null ? $" | Errand: {err.Area}" : "");
        return (tookMessage, msgPart + opsPart);
    }
}
