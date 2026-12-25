using Godot;
using Telo.Game.World;
using Telo.Sim.Content;

namespace Telo.Game;

/// <summary>
/// WP1, data-driven scenery (engineering backlog item 3): the plain props in each settlement (clock and water towers,
/// parked vehicles, postboxes, shelters, bins, planters, farm animals, village props) come from content/world_props.json
/// instead of lines of C#, so a new world pack can add scenery without touching GameRoot or the pack views.
/// Placed exactly as <see cref="PlaceProp"/> always did: same site, offset, turn and solid box.
/// </summary>
public partial class GameRoot
{
    private static WorldProps? _scenery;
    public static WorldProps Scenery => _scenery ??= WorldProps.FromJson(Godot.FileAccess.GetFileAsString("res://content/world_props.json"));

    /// <summary>Every placement in world_props.json, on the planet built from this game's seed. Unknown sites are skipped.</summary>
    private void BuildWorldProps()
    {
        if (_worldPackRoot is null) return;
        foreach (var w in Scenery.Placements)
        {
            var site = w.Site == _planet.Town.Id ? _planet.Town : _planet.SiteById(w.Site);
            if (site is null) continue;
            PlaceProp(site, w.Prop, w.East, w.South, w.Yaw, w.Solid is { Length: 3 } s ? new Vector3(s[0], s[1], s[2]) : null);
        }
    }

    /// <summary>The smoke check's look at the scenery data: every prop and place it names exists.</summary>
    private List<string> SceneryProblems() => Scenery.Validate(Props.Catalog, _planet.Sites.Select(s => s.Id));
}
