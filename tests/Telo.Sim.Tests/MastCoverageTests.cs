using Telo.Sim.Net;
using Telo.Sim.Planet;
using Xunit;

namespace Telo.Sim.Tests;

public class MastCoverageTests
{
    [Fact]
    public void Hill_blocks_mobile_mast_line_of_sight_while_high_tower_clears_it()
    {
        var gen = new PlanetGen(1983);
        var town = gen.Town.Dir.Normalized();
        var east = new V3(0, 1, 0).Cross(town).Normalized();
        var north = town.Cross(east);

        // Find a real hill/ridge peak within 1 km of town, then test a point behind it on the far slope
        V3? peak = null;
        double peakH = double.MinValue;
        double peakDx = 0, peakDy = 0;
        for (int ix = -12; ix <= 12; ix++)
        for (int iy = -12; iy <= 12; iy++)
        {
            double dx = ix * 65.0, dy = iy * 65.0;
            if (dx * dx + dy * dy < 250 * 250) continue;
            var cand = (town + (east * dx + north * dy) * (1.0 / gen.RadiusM)).Normalized();
            double h = gen.Height(cand);
            if (h > peakH) { peakH = h; peak = cand; peakDx = dx; peakDy = dy; }
        }
        Assert.NotNull(peak);
        Assert.True(peakH > 20.0);

        // Place a mast in the valley on the near side and a receiver behind the peak -> hill blocks signal!
        var nearSide = (town + (east * (peakDx * 0.55) + north * (peakDy * 0.55)) * (1.0 / gen.RadiusM)).Normalized();
        var farSide = (town + (east * (peakDx * 1.45) + north * (peakDy * 1.45)) * (1.0 / gen.RadiusM)).Normalized();
        bool blockedByHill = MastCoverage.HasLineOfSight(gen, nearSide, towerHeightM: 10.0, farSide, maxRangeM: 2200.0);
        Assert.False(blockedByHill);

        // Moving the mast up onto the hilltop itself clears the ridge and reaches the far slope!
        bool clearsFromHilltop = MastCoverage.HasLineOfSight(gen, peak!.Value, towerHeightM: 32.0, farSide, maxRangeM: 2200.0);
        Assert.True(clearsFromHilltop);

        // Unobstructed short-range line of sight inside town succeeds
        var nearby = (town + east * (60.0 / gen.RadiusM)).Normalized();
        Assert.True(MastCoverage.HasLineOfSight(gen, town, towerHeightM: 20.0, nearby));
    }

    [Fact]
    public void Hilltop_masts_are_deterministic_and_cover_planet_settlements()
    {
        var gen = new PlanetGen(1983);
        var a = MastCoverage.FindHilltops(gen, 5);
        var b = MastCoverage.FindHilltops(gen, 5);
        Assert.Equal(a.Count, b.Count);
        Assert.True(a.Count >= 4);
        for (int i = 0; i < a.Count; i++)
        {
            Assert.Equal(a[i].Id, b[i].Id);
            Assert.Equal(a[i].GroundHeightM, b[i].GroundHeightM);
        }

        var covered1 = MastCoverage.CoveredSites(gen, a.Take(1));
        var coveredAll = MastCoverage.CoveredSites(gen, a);
        Assert.True(coveredAll.Count >= covered1.Count);
        Assert.True(coveredAll.Count >= 4);

        var ring = MastCoverage.CoverageBoundary(gen, a[0], rays: 36);
        Assert.Equal(36, ring.Count);
    }
}
