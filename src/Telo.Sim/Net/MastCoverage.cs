using Telo.Sim.Core;
using Telo.Sim.Planet;

namespace Telo.Sim.Net;

public sealed record MastSite(string Id, string Name, V3 Dir, double GroundHeightM, double TowerHeightM = 32.0, double RangeM = 1350.0);

/// <summary>
/// EA2d (Act 6, D44): Hilltop mobile masts with real terrain line-of-sight coverage over the 2.5 km sphere.
/// Pure deterministic math against <see cref="PlanetGen"/>: raymarches the 3D chord between a mast's antenna
/// and any target point on the planet, checking whether terrain ridges or planet curvature block the radio beam.
/// </summary>
public static class MastCoverage
{
    public const double DefaultTowerM = 32.0;
    public const double DefaultRangeM = 1350.0;
    public const double ReceiverHeightM = 2.0;

    /// <summary>
    /// True if a straight 3D radio ray from the top of <paramref name="mastDir"/> (+<paramref name="towerHeightM"/>)
    /// to <paramref name="targetDir"/> (+<paramref name="receiverHeightM"/>) clears every intermediate hill and the
    /// planet's own curvature within <paramref name="maxRangeM"/>.
    /// </summary>
    public static bool HasLineOfSight(
        PlanetGen gen, V3 mastDir, double towerHeightM, V3 targetDir,
        double receiverHeightM = ReceiverHeightM, double maxRangeM = DefaultRangeM, int samples = 28)
    {
        var a = mastDir.Normalized();
        var b = targetDir.Normalized();
        double dist = gen.SurfaceDistance(a, b);
        if (dist > maxRangeM) return false;
        if (dist < 1.0) return true;

        double rA = gen.RadiusM + Math.Max(0.0, gen.Height(a)) + towerHeightM;
        double rB = gen.RadiusM + Math.Max(0.0, gen.Height(b)) + receiverHeightM;
        var p0 = a * rA;
        var p1 = b * rB;

        for (int i = 1; i < samples; i++)
        {
            double t = (double)i / samples;
            var p = p0 + (p1 - p0) * t;
            double rayR = p.Length;
            var dir = p * (1.0 / rayR);
            double terrainR = gen.RadiusM + Math.Max(0.0, gen.Height(dir));
            if (terrainR > rayR) return false;   // blocked by hill or planet curvature!
        }
        return true;
    }

    public static bool Covers(PlanetGen gen, MastSite mast, V3 targetDir) =>
        HasLineOfSight(gen, mast.Dir, mast.TowerHeightM, targetDir, ReceiverHeightM, mast.RangeM);

    /// <summary>Which settlement sites on the planet have mobile line-of-sight coverage from at least one mast.</summary>
    public static HashSet<string> CoveredSites(PlanetGen gen, IEnumerable<MastSite> masts)
    {
        var list = masts.ToList();
        var covered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var site in gen.Sites)
            if (list.Any(m => Covers(gen, m, site.Dir)))
                covered.Add(site.Id);
        return covered;
    }

    /// <summary>
    /// Deterministically pick prominent dry hilltops near the planet's populated regions for Act 6 mobile masts.
    /// </summary>
    public static List<MastSite> FindHilltops(PlanetGen gen, int count = 5)
    {
        var anchors = new (string Id, string Name, string NearSite)[]
        {
            ("mast-home-ridge", "Home Ridge Mast", "town-start"),
            ("mast-eastgate-crest", "Eastgate Crest Mast", "eastgate"),
            ("mast-highmoor-peak", "Highmoor Peak Mast", "highmoor"),
            ("mast-millbrook-tor", "Millbrook Tor Mast", "millbrook"),
            ("mast-farland-head", "Farland Head Mast", "farland"),
        };

        var found = new List<MastSite>();
        foreach (var (id, name, siteId) in anchors.Take(count))
        {
            var site = gen.SiteById(siteId) ?? gen.Town;
            var c = site.Dir.Normalized();
            var east = new V3(0, 1, 0).Cross(c).Normalized();
            var north = c.Cross(east);
            var rng = new DetRng(DetRng.Derive(gen.Seed, $"mast:{id}"));

            V3 bestDir = c;
            double bestH = double.MinValue;
            for (int i = 0; i < 180; i++)
            {
                double dx = (rng.Next(2001) / 1000.0 - 1.0) * 520.0;
                double dy = (rng.Next(2001) / 1000.0 - 1.0) * 520.0;
                double d2 = dx * dx + dy * dy;
                if (d2 < 140 * 140 || d2 > 520 * 520) continue;   // outside town centre, within ridge belt
                var cand = (c + (east * dx + north * dy) * (1.0 / gen.RadiusM)).Normalized();
                double h = gen.Height(cand);
                if (h < 12.0) continue;   // stay well above sea/flats
                if (gen.Sites.Any(s => gen.SurfaceDistance(cand, s.Dir) < s.RadiusM + 20.0)) continue;
                if (found.Any(m => gen.SurfaceDistance(cand, m.Dir) < 350.0)) continue;
                if (h > bestH) { bestH = h; bestDir = cand; }
            }
            if (bestH > 0) found.Add(new MastSite(id, name, bestDir, bestH));
        }
        return found;
    }

    /// <summary>
    /// Trace <paramref name="rays"/> radial bearings around a mast, finding the farthest reachable distance
    /// along each bearing before terrain or curvature cuts off line of sight (for rendering terrain-clipped rings!).
    /// </summary>
    public static List<V3> CoverageBoundary(PlanetGen gen, MastSite mast, int rays = 48)
    {
        var c = mast.Dir.Normalized();
        var east = new V3(0, 1, 0).Cross(c).Normalized();
        var north = c.Cross(east);
        var pts = new List<V3>(rays);
        const int steps = 16;

        for (int r = 0; r < rays; r++)
        {
            double ang = (2.0 * Math.PI * r) / rays;
            double ca = Math.Cos(ang), sa = Math.Sin(ang);
            V3 farthest = c;
            for (int k = 1; k <= steps; k++)
            {
                double dist = mast.RangeM * k / steps;
                var dir = (c + (east * (ca * dist) + north * (sa * dist)) * (1.0 / gen.RadiusM)).Normalized();
                if (HasLineOfSight(gen, mast.Dir, mast.TowerHeightM, dir, ReceiverHeightM, mast.RangeM, samples: 14))
                    farthest = dir;
                else
                    break;
            }
            pts.Add(farthest);
        }
        return pts;
    }
}
