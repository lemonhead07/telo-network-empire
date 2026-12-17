using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public sealed record TownInvestDef(
    string Id,
    string Name,
    int MinAct,
    long Price,
    string Where,
    string Effect);

/// <summary>Persistent state for TOWN1 (v48): company marketing, crew morale & visible civic world investments.</summary>
public sealed class TownInvestState
{
    public HashSet<string> Owned { get; set; } = new();
    /// <summary>Selected index while browsing civic investments on a Community Noticeboard.</summary>
    public int BrowseIndex { get; set; }
}

/// <summary>
/// Pure simulation rules for TOWN1 (Pillars 5 & 6 of the expansion menu):
/// Local marketing (roadside billboard, Wrenfold FC sponsorship), crew morale (Friday pub rounds),
/// and visible town investments (Main Street planters, Park Bandstand, Ironworks Gym upgrade,
/// Wrenfold School computer lab, hedgerow footpath stiles). Every purchase spawns real Blender models in the world.
/// </summary>
public static class TownInvestRules
{
    public static readonly IReadOnlyList<TownInvestDef> Catalog = new TownInvestDef[]
    {
        new("invest.planters",    "Main Street Flower Planters",    0,  95, "Main Street",       "Lines Main Street with flowering timber planters (+2 town satisfaction)"),
        new("invest.shortcuts",   "Hedgerow Footpath Stiles",       0,  85, "Town & Villages",   "Builds stone footpath stiles & waymarkers (+5% walking pace)"),
        new("invest.billboard",   "Main Road TELO Billboard",       1, 140, "Town Approach",     "Erects big painted TELO hoarding on the road into town (+3 satisfaction)"),
        new("invest.gym-kit",     "Upgrade Ironworks Gym Kit",      1, 160, "Main Street Gym",   "Donates Olympic plates: free gym access & +50% Fitness XP per set"),
        new("invest.wrenfold-fc", "Sponsor Wrenfold F.C.",          1, 180, "Wrenfold Green",    "Installs TELO pitch hoarding, goalposts & floodlights (+4 satisfaction)"),
        new("invest.pub-rounds",  "Friday Crew Pub Rounds",         2, 120, "Drover's Arms",     "Weekly tab for your crew at Kettle Cross (+3 satisfaction & morale)"),
        new("invest.bandstand",   "Restore Town Park Bandstand",    2, 240, "West Pocket Park",  "Builds an octagonal gazebo bandstand on Main Street West (+5 satisfaction)"),
        new("invest.school-lab",  "Fund School Computer Lab",       3, 320, "Wrenfold School",   "Equips Wrenfold School with 1980s microcomputers (+6 town-wide goodwill)"),
    };

    private static readonly Dictionary<string, TownInvestDef> ById = Catalog.ToDictionary(d => d.Id, StringComparer.Ordinal);

    public static bool Has(GameState s, string id) => s.TownInvest.Owned.Contains(id);

    public static List<TownInvestDef> Available(GameState s) =>
        Catalog.Where(d => d.MinAct <= s.ActIndex && !Has(s, d.Id)).ToList();

    public static TownInvestDef? CurrentPick(GameState s)
    {
        var avail = Available(s);
        if (avail.Count == 0) return null;
        return avail[Math.Abs(s.TownInvest.BrowseIndex) % avail.Count];
    }

    public static TownInvestDef? CyclePick(GameState s)
    {
        var avail = Available(s);
        if (avail.Count == 0) return null;
        s.TownInvest.BrowseIndex = (s.TownInvest.BrowseIndex + 1) % avail.Count;
        return avail[s.TownInvest.BrowseIndex];
    }

    public static (bool Ok, string Message) Fund(GameState s, string id)
    {
        if (!ById.TryGetValue(id, out var def)) return (false, "Unknown civic project.");
        if (Has(s, id)) return (false, $"{def.Name} is already built!");
        if (s.ActIndex < def.MinAct) return (false, $"{def.Name} opens in Act {def.MinAct}.");
        if (s.Cash < def.Price) return (false, $"Need ${def.Price} to fund {def.Name}.");

        s.Cash -= def.Price;
        s.TownInvest.Owned.Add(id);

        int satBoost = id switch
        {
            "invest.planters" => 2,
            "invest.billboard" => 3,
            "invest.wrenfold-fc" => 4,
            "invest.pub-rounds" => 3,
            "invest.bandstand" => 5,
            "invest.school-lab" => 6,
            _ => 1,
        };
        foreach (var c in s.Customers.Where(c => c.Live))
            c.Satisfaction = Math.Min(100, c.Satisfaction + satBoost);

        if (id == "invest.gym-kit") s.Fitness.MembershipOwned = true;
        s.Emit(EventKind.Milestone, $"Funded {def.Name} (${def.Price}) at {def.Where}: {def.Effect}.", id);
        return (true, $"Funded {def.Name} (${def.Price})! Look around {def.Where} to see it built.");
    }

    public static float WalkBonusMultiplier(GameState s) =>
        Has(s, "invest.shortcuts") ? 1.05f : 1.0f;
}
