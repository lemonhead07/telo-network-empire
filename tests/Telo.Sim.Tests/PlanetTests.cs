using Telo.Sim.Planet;

namespace Telo.Sim.Tests;

public class PlanetTests
{
    private static IEnumerable<V3> Samples(int n)
    {
        var rng = new Core.DetRng(1);
        while (n > 0)
        {
            var v = new V3(rng.Next(2001) / 1000.0 - 1, rng.Next(2001) / 1000.0 - 1, rng.Next(2001) / 1000.0 - 1);
            if (v.Length is > 1 or < 0.1) continue;
            n--; yield return v.Normalized();
        }
    }

    [Fact]
    public void SameSeedSamePlanet()
    {
        var a = new PlanetGen(7); var b = new PlanetGen(7);
        Assert.Equal(a.Town.Dir, b.Town.Dir);
        foreach (var p in Samples(200)) Assert.Equal(a.Height(p), b.Height(p));
    }

    [Fact]
    public void Millbrook_is_on_past_the_farm_with_a_dry_road_from_it_and_clear_of_the_villages()
    {
        var g = new PlanetGen(1983);
        var farm = g.SiteById("farm-hollow")!; var mb = g.SiteById("millbrook")!;
        var order = g.Sites.Select(s => s.Id).ToList();                                                     // added after Halden (nothing before it moved), Farland after it
        Assert.Equal(new[] { "halden", "millbrook", "farland" }, order.Skip(order.IndexOf("halden")).ToArray());
        Assert.True(g.SurfaceDistance(mb.Dir, g.Town.Dir) > g.SurfaceDistance(farm.Dir, g.Town.Dir));     // further out than the farm
        Assert.True(mb.HeightM > 3);
        var road = g.Roads.Single(r => r.Id == "road-farm-millbrook");
        Assert.True(g.SurfaceDistance(road.Points[0], farm.Dir) < 1 && g.SurfaceDistance(road.Points[^1], mb.Dir) < 1);
        Assert.All(road.Points, p => Assert.True(g.Height(p) > 1));                                         // dry all the way
        foreach (var o in g.Sites.Where(o => o != mb && o != farm))
            Assert.True(g.SurfaceDistance(mb.Dir, o.Dir) > 600, $"Millbrook is {g.SurfaceDistance(mb.Dir, o.Dir):0} m from {o.Id}");
    }

    [Theory] [InlineData(1UL)] [InlineData(42UL)] [InlineData(2026UL)]
    public void HasBothOceansAndLand_AndATownOnDryFlatGround(ulong seed)
    {
        var g = new PlanetGen(seed);
        double ocean = Samples(3000).Count(p => g.Height(p) < 0) / 3000.0;
        Assert.InRange(ocean, 0.25, 0.75);
        Assert.True(g.Town.HeightM >= 4);
        Assert.Equal(Biome.Town, g.BiomeAt(g.Town.Dir));
        // flattened: a point 40 m from the centre sits at town height
        var east = new V3(0, 1, 0).Cross(g.Town.Dir).Normalized();
        Assert.Equal(g.Town.HeightM, g.Height((g.Town.Dir + east * 0.04).Normalized()), 6);
    }

    [Fact]
    public void HasVariedBiomes()
    {
        var g = new PlanetGen(42);
        var seen = Samples(4000).Select(g.BiomeAt).Distinct().ToList();
        Assert.True(seen.Count >= 6, "biomes: " + string.Join(",", seen));
    }
}

/// <summary>RD1: roads leave by the street ends in places.json, so the asphalt carries straight on from a street.</summary>
public class RoadGateTests
{
    private static readonly PlanetGen Gen = TestContent.Planet(1983);

    [Fact]
    public void Every_road_end_sits_on_its_gate_and_leaves_along_it()
    {
        Assert.Equal(TestContent.Db.RoadGates.Count, Gen.Gates.Count);   // every gate in the data found its road
        foreach (var g in Gen.Gates)
        {
            var road = Gen.Roads.Single(r => r.Id == g.Road);
            var site = Gen.SiteById(g.Site)!;
            var at = Gen.OffsetDir(site, g.East, g.South);
            bool first = (road.Points[0] - at).Length < (road.Points[^1] - at).Length;
            var (end, next) = first ? (road.Points[0], road.Points[1]) : (road.Points[^1], road.Points[^2]);
            Assert.True(Gen.SurfaceDistance(end, at) < 1, $"{g.Road} ends {Gen.SurfaceDistance(end, at):0.0} m from its gate at {g.Site}");
            var ahead = Gen.OffsetDir(site, g.East + g.FaceEast * 10, g.South + g.FaceSouth * 10);
            var a = (ahead - end).Normalized(); var b = (next - end).Normalized();
            Assert.True(a.Dot(b) > 0.9848, $"{g.Road} leaves {g.Site} {Math.Acos(Math.Min(1, a.Dot(b))) * 180 / Math.PI:0}° off its gate");   // cos 10°
        }
        // and every road end in a place has a gate (only the slipways have none)
        foreach (var r in Gen.Roads)
            foreach (var end in new[] { r.Points[0], r.Points[^1] })
                if (Gen.Sites.FirstOrDefault(s => Gen.SurfaceDistance(s.Dir, end) < s.RadiusM * 2) is { } s && !Gen.Quays.Any(q => Gen.SurfaceDistance(q.Dir, end) < 1))
                    Assert.Contains(Gen.Gates, g => g.Road == r.Id && Gen.SurfaceDistance(Gen.OffsetDir(Gen.SiteById(g.Site)!, g.East, g.South), end) < 1);
    }

    [Fact]
    public void Gates_move_no_place_and_the_same_seed_gives_the_same_roads()
    {
        var plain = new PlanetGen(1983);
        Assert.Equal(plain.Sites, Gen.Sites);
        Assert.Equal(plain.Quays, Gen.Quays);
        var again = TestContent.Planet(1983);
        foreach (var (a, b) in Gen.Roads.Zip(again.Roads)) Assert.Equal(a.Points, b.Points);
    }
}
