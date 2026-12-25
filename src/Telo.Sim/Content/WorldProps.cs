using System.Text.Json;

namespace Telo.Sim.Content;

/// <summary>
/// One piece of plain scenery placed in a settlement (game/content/world_props.json, WP1): a prop from props.json, set down
/// <see cref="East"/> and <see cref="South"/> metres from the site's centre on its levelled ground, turned <see cref="Yaw"/>
/// degrees, with an optional solid box (width, height, depth in metres) so people and the van walk round it.
/// Scenery only: anything that moves, is used, or changes with the story stays in code (WorldPackView.cs and friends).
/// </summary>
public sealed record WorldPropDef
{
    public required string Site { get; init; }
    public required string Prop { get; init; }
    public float East { get; init; }
    public float South { get; init; }
    public float Yaw { get; init; }
    public float[]? Solid { get; init; }
}

/// <summary>All placed scenery. Presentation data like <see cref="PropCatalog"/>, so it is loaded on its own (Props.cs).</summary>
public sealed class WorldProps
{
    private sealed record Doc { public List<WorldPropDef> Placements { get; init; } = new(); }

    public IReadOnlyList<WorldPropDef> Placements { get; }

    public WorldProps(IEnumerable<WorldPropDef> placements) => Placements = placements.ToList();

    public static WorldProps FromJson(string text) =>
        new((JsonSerializer.Deserialize<Doc>(text, ContentDb.Json) ?? new Doc()).Placements);

    /// <summary>Problems with the placements against the prop briefs and the planet's sites (empty when all is well).</summary>
    public List<string> Validate(PropCatalog props, IEnumerable<string> siteIds)
    {
        var sites = siteIds.ToHashSet();
        var e = new List<string>();
        for (int i = 0; i < Placements.Count; i++)
        {
            var w = Placements[i];
            string at = $"placement {i} ({w.Prop} at {w.Site} {w.East}, {w.South})";
            if (props.Get(w.Prop) is null) e.Add($"{at}: no prop '{w.Prop}' in props.json");
            if (!sites.Contains(w.Site)) e.Add($"{at}: no site '{w.Site}' on the planet");
            if (w.Solid is { } s && (s.Length != 3 || s.Any(v => v <= 0 || v > 40))) e.Add($"{at}: solid needs three positive metres");
            if (Math.Abs(w.East) > 200 || Math.Abs(w.South) > 200) e.Add($"{at}: more than 200 m from the site's centre");
        }
        foreach (var g in Placements.GroupBy(w => (w.Site, w.Prop, w.East, w.South)).Where(g => g.Count() > 1))
            e.Add($"{g.Key.Prop} at {g.Key.Site} {g.Key.East}, {g.Key.South}: placed twice");
        return e;
    }
}
