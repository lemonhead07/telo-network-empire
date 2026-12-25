using Telo.Sim.Content;

namespace Telo.Sim.Tests;

/// <summary>WP1: the scenery in world_props.json names real props and real places, and nothing is placed twice.</summary>
public class WorldPropsTests
{
    private static string Read(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Telo.slnx"))) dir = dir.Parent;
        return File.ReadAllText(Path.Combine(dir!.FullName, "game", "content", name));
    }

    [Fact]
    public void ShippingSceneryIsValidOnTheGamesPlanet()
    {
        var scenery = WorldProps.FromJson(Read("world_props.json"));
        var props = PropCatalog.FromJson(Read("props.json"));
        var sites = TestContent.Planet(1983).Sites.Select(s => s.Id);
        Assert.True(scenery.Placements.Count >= 60, $"only {scenery.Placements.Count} placements");
        var errors = scenery.Validate(props, sites);
        Assert.True(errors.Count == 0, string.Join("\n", errors));
    }

    [Fact]
    public void ABadPlacementIsNamed()
    {
        var props = PropCatalog.FromJson(Read("props.json"));
        var w = WorldProps.FromJson("""
            { "placements": [
              { "site": "nowhere", "prop": "prop.postbox", "east": 1, "south": 2 },
              { "site": "town-start", "prop": "prop.unicorn", "east": 3, "south": 4, "solid": [1, 0, 1] },
              { "site": "town-start", "prop": "prop.postbox", "east": 5, "south": 6 },
              { "site": "town-start", "prop": "prop.postbox", "east": 5, "south": 6 }
            ] }
            """);
        var e = w.Validate(props, new[] { "town-start" });
        Assert.Contains(e, x => x.Contains("no site 'nowhere'"));
        Assert.Contains(e, x => x.Contains("no prop 'prop.unicorn'"));
        Assert.Contains(e, x => x.Contains("solid needs three positive metres"));
        Assert.Contains(e, x => x.Contains("placed twice"));
    }
}
