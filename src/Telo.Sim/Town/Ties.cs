using System.Runtime.CompilerServices;
using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>
/// Who calls whom (DP1, <c>docs/DEPTH.md</c> R5: the network is worth more than its lines). Every household rings one to three
/// others on its own street or village most, nearer ones likelier, and the shop, the pub, the post office and the gossip ring
/// many, because everyone rings them. A tie goes both ways. Pure and never saved: worked out from the seed and
/// <c>lots.json</c> (a lot's <c>"rings"</c> list replaces its own picks). Three things follow from it:
/// word of mouth runs along ties (a happy customer's people enquire first, <see cref="PickProspect"/>), a line is happier when
/// the people it rings are yours too and less so when they're on NezTel's (<see cref="WeeklyMood"/>, from
/// <see cref="ServiceRules"/>), and people walk round to the people they ring (<see cref="PeopleRules"/>).
/// </summary>
public static class Ties
{
    /// <summary>How many each picks (it gets more when others pick it: the shop and the pub, whom everyone rings).</summary>
    public const int MinPicks = 1, MaxPicks = 3;
    /// <summary>How much likelier a shop or business is to be picked than a home at the same distance.</summary>
    public const int HubWeight = 4;
    /// <summary>On the answering machine, each happy customer a prospect rings counts this many times over an untied prospect.</summary>
    public const int WordOfMouthWeight = 4;

    /// <summary>Who this lot rings, in a fixed order (by lot id). Empty for lots that ring nobody (the Yard, the depot, the Last Mile).</summary>
    public static IReadOnlyList<string> Of(GameState s, ContentDb c, string lotId) =>
        Map(s.Seed, c).TryGetValue(lotId, out var list) ? list : Array.Empty<string>();

    public static bool Tied(GameState s, ContentDb c, string a, string b) => Of(s, c, a).Contains(b);

    /// <summary>
    /// The prospect who rings you next. Word of mouth runs along ties: each happy customer (60 or more) a prospect rings makes
    /// them <see cref="WordOfMouthWeight"/> times likelier than someone nobody of yours rings. One draw, as before.
    /// </summary>
    public static LotDef PickProspect(GameState s, ContentDb c, IReadOnlyList<LotDef> prospects, DetRng rng)
    {
        var weights = new int[prospects.Count];
        int total = 0;
        for (int i = 0; i < prospects.Count; i++)
        {
            int happy = 0;
            foreach (var t in Of(s, c, prospects[i].Id))
                if (TownRules.CustomerAt(s, t) is { Installed: true, Satisfaction: >= 60 }) happy++;
            weights[i] = 1 + WordOfMouthWeight * happy;
            total += weights[i];
        }
        int roll = rng.Next(total);
        for (int i = 0; i < prospects.Count; i++)
        {
            if (roll < weights[i]) return prospects[i];
            roll -= weights[i];
        }
        return prospects[^1];
    }

    /// <summary>The happy customer of yours they ring (and so heard about you from), if any: the first, by lot id.</summary>
    public static string? HeardFrom(GameState s, ContentDb c, string lotId)
    {
        foreach (var t in Of(s, c, lotId))
            if (TownRules.CustomerAt(s, t) is { Installed: true, Satisfaction: >= 60 }) return PeopleRules.NameOf(c.Lots[t]);
        return null;
    }

    /// <summary>
    /// A customer's week on the phone: +1 when more of the people they ring are on your lines than on NezTel's (the calls are
    /// cheap and clear), −1 when more are on NezTel's (every call goes across, and costs them), 0 when even.
    /// </summary>
    public static int WeeklyMood(GameState s, ContentDb c, Customer cust)
    {
        if (cust.LotId is not { } lot || !cust.Installed) return 0;
        int yours = 0, theirs = 0;
        foreach (var t in Of(s, c, lot))
            if (TownRules.CustomerAt(s, t) is { Installed: true }) yours++;
            else theirs++;
        return Math.Sign(yours - theirs);
    }

    /// <summary>
    /// "rings the Feeneys and Sol's Electronics; not yours yet: Iggy Novak": the notebook's line under a household, the people
    /// on your line first (DP1's IDEAS line: which of them are yours is what makes the next good door). Empty when they ring nobody.
    /// </summary>
    public static string Line(GameState s, ContentDb c, string lotId)
    {
        var ids = Of(s, c, lotId).ToList();
        if (ids.Count == 0) return "";
        string Name(string id) => c.Lots.TryGetValue(id, out var l) ? l.Resident : id;
        var yours = ids.Where(id => TownRules.CustomerAt(s, id) is not null).Select(Name).ToList();
        var not = ids.Where(id => TownRules.CustomerAt(s, id) is null).Select(Name).ToList();
        if (yours.Count == 0) return "rings " + And(not);
        if (not.Count == 0) return "rings " + And(yours) + (yours.Count > 1 ? ", all yours" : ", yours");
        return "rings " + And(yours) + "; not yours yet: " + And(not);
    }

    private static string And(List<string> names) =>
        names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];

    // ---- the web, worked out once per seed and content ------------------------------------------------------------
    private static readonly ConditionalWeakTable<ContentDb, Dictionary<ulong, Dictionary<string, string[]>>> Cache = new();

    private static Dictionary<string, string[]> Map(ulong seed, ContentDb c)
    {
        var bySeed = Cache.GetValue(c, _ => new Dictionary<ulong, Dictionary<string, string[]>>());
        lock (bySeed)
        {
            if (!bySeed.TryGetValue(seed, out var map)) bySeed[seed] = map = Build(seed, c);
            return map;
        }
    }

    /// <summary>Who can be on a phone: homes, shops and businesses, not the Last Mile (they come by other roads).</summary>
    public static bool Rings(LotDef l) => l.Kind is LotKind.House or LotKind.Shop && l.Premise is null;

    private static bool Hub(LotDef l) => l.Kind == LotKind.Shop || l.Business;

    private static Dictionary<string, string[]> Build(ulong seed, ContentDb c)
    {
        var all = c.Lots.Values.Where(Rings).OrderBy(l => l.Id, StringComparer.Ordinal).ToList();
        var ties = all.ToDictionary(l => l.Id, _ => new SortedSet<string>(StringComparer.Ordinal));
        void Join(string a, string b) { if (a != b && ties.ContainsKey(a) && ties.ContainsKey(b)) { ties[a].Add(b); ties[b].Add(a); } }

        foreach (var lot in all)
        {
            if (lot.Rings is { Count: > 0 } fixedList) { foreach (var b in fixedList) Join(lot.Id, b); continue; }
            var others = all.Where(l => l.Id != lot.Id && l.Site == lot.Site).ToList();
            if (others.Count == 0) continue;
            var rng = new DetRng(DetRng.Derive(seed, $"ties:{lot.Id}"));
            int picks = Math.Min(others.Count, rng.Range(MinPicks, MaxPicks + 1));
            // nearer is likelier (metres along the streets); a hub is likelier still
            var weights = others.Select(o => 100_000 / (20 + (int)PeopleRules.Along(lot, o)) * (Hub(o) ? HubWeight : 1)).ToList();
            for (int p = 0; p < picks; p++)
            {
                int total = weights.Sum(), roll = rng.Next(total), i = 0;
                while (roll >= weights[i]) roll -= weights[i++];
                Join(lot.Id, others[i].Id);
                others.RemoveAt(i); weights.RemoveAt(i);
            }
        }
        return ties.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray());
    }
}
