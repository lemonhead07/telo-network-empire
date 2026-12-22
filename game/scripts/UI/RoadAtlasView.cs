using Godot;
using Telo.Game.World;
using Telo.Sim.Net;
using Telo.Sim.Planet;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// In-hand 1983 Valley &amp; Coast Road Atlas (RICH1, HeldPaper):
/// Page 0: Settlements across the 2.5 km sphere with live surface distance, 8-point compass bearing &amp; Route 42 bus stops.
/// Page 1: Hilltop mobile masts (EA2d MastCoverage) &amp; Planet Wonders progress (ExploreRules).
/// </summary>
public partial class RoadAtlasView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    public PlanetGen Planet { get; set; } = null!;
    public Func<Vector3> PlayerPos { get; set; } = () => Vector3.Zero;

    private const int Big = 34, Med = 26, Small = 22;

    public override void Rebuild()
    {
        Clear(Body);
        Clear(Footer);
        var s = Sim.State;
        var hereSim = PlanetBuilder.ToSim(PlayerPos()).Normalized();
        Body.AddThemeConstantOverride("separation", 5);

        PageTotal = 2;
        PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);

        if (PageNo == 0)
        {
            Title.Text = "VALLEY & COAST ROAD ATLAS";
            Title.AddThemeFontSizeOverride("font_size", Big);
            Text(Body, $"Live bearings from your position  ·  Odometer: {s.Gear.OdometerKm:0.1} km", Small).Modulate = new Color(0.10f, 0.34f, 0.36f);

            foreach (var site in Planet.Sites)
            {
                if (site.Id.StartsWith("quay", StringComparison.Ordinal)) continue;
                double dist = Planet.SurfaceDistance(hereSim, site.Dir);
                string bear = Compass(hereSim, site.Dir);
                bool hasBus = LivingWorldRules.BusStops.Any(b => b.SiteId == site.Id);
                string distText = dist < 40 ? "HERE" : dist < 1000 ? $"{dist:0} m {bear}" : $"{dist / 1000.0:0.00} km {bear}";
                Text(Body, $"• {Fingerposts.Said(site.Id),-16}  {distText,-16}{(hasBus ? " [BUS 42]" : "")}", Small);
            }
        }
        else
        {
            Title.Text = "MASTS & PLANET WONDERS";
            Title.AddThemeFontSizeOverride("font_size", Big);

            var masts = MastCoverage.FindHilltops(Planet);
            var covered = MastCoverage.CoveredSites(Planet, masts);
            Text(Body, $"HILLTOP RADIO MASTS ({covered.Count} sites in LOS):", Med).Modulate = new Color(0.08f, 0.32f, 0.34f);
            foreach (var m in masts)
            {
                double dist = Planet.SurfaceDistance(hereSim, m.Dir);
                string bear = Compass(hereSim, m.Dir);
                Text(Body, $"• {m.Name,-22} {dist / 1000.0:0.00} km {bear}  ({m.GroundHeightM:0} m elev)", Small);
            }

            int found = s.Explore?.Discovered.Count ?? 0;
            Text(Body, $"LANDMARKS & WONDERS ({found}/{ExploreRules.Wonders.Count}):", Med).Modulate = new Color(0.46f, 0.24f, 0.08f);
            foreach (var w in ExploreRules.Wonders.Take(6))
            {
                bool got = s.Explore?.Discovered.Contains(w.Id) == true;
                Text(Body, got ? $"✓ {w.Name} ({w.Area})" : $"? Undiscovered — {w.Area}", Small);
            }
        }

        PageNumber(26);
    }

    private static string Compass(V3 from, V3 to)
    {
        var east = new V3(0, 1, 0).Cross(from).Normalized();
        var north = from.Cross(east);
        var delta = to - from;
        double e = delta.Dot(east);
        double n = delta.Dot(north);
        if (Math.Abs(e) + Math.Abs(n) < 1e-6) return "";
        double ang = Math.Atan2(e, n) * (180.0 / Math.PI);
        if (ang < 0) ang += 360.0;
        string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        return dirs[(int)Math.Round(ang / 45.0) % 8];
    }
}
