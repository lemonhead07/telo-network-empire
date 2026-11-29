using Godot;
using Telo.Game.Player;
using Telo.Game.World;
using Telo.Sim.Act;
using Telo.Sim.Content;

namespace Telo.Game;

/// <summary>
/// --measure-travel (AP1): how much further the script player's trips really are than the crow flies, measured on the real
/// world and written to the "measured" section of game/content/travel.json (the sim applies the factors above it: <see cref="TravelDef"/>).
///   godot --headless --path game -- --measure-travel
/// Plans, without walking or driving them, a fixed sample of trips: on foot, door to door between every two houses within 60 m
/// of each other in the same settlement (and from your room), over the walk map; by van, driveway to
/// driveway between settlements along the road map, the off-road stretches counted double (the van goes half speed there).
/// Each kind's factor is all its route metres over all the sim's own crow-flies metres for the same places (Places.DistanceM).
/// </summary>
public partial class GameRoot
{
    private async Task MeasureTravel()
    {
        await Physics(30);   // roads, jetties and every building's collision are up
        _walkMap ??= new WalkMap(GetWorld3D().DirectSpaceState, new Godot.Collections.Array<Rid> { _van.GetRid(), _player.GetRid() }, _player.SeaRadius);
        _roadNet ??= new RoadNet(_planet, _town, GetWorld3D().DirectSpaceState, new Godot.Collections.Array<Rid> { _van.GetRid(), _player.GetRid() });
        var c = Sim.Content;
        var lots = _town.Lots.Where(v => v.Lot.Kind != LotKind.Farm).ToList();

        // on foot: every door to every other door within 60 m in the same settlement (next door, across the street, round the
        // back), and your room to the houses within 60 m: the walks a player makes between jobs, the van left where it is
        const double WalkMax = 60;
        var walks = new List<(string A, string B)>();
        foreach (var v in lots)
            foreach (var n in lots.Where(o => o != v && o.Lot.Site == v.Lot.Site && Places.DistanceM(_planet, c, v.Lot.Id, o.Lot.Id) <= WalkMax))
                walks.Add((v.Lot.Id, n.Lot.Id));
        foreach (var n in lots.Where(o => o.Lot.Site == "town-start" && Places.DistanceM(_planet, c, Places.Room, o.Lot.Id) <= WalkMax))
            walks.Add((Places.Room, n.Lot.Id));
        double walkRoute = 0, walkCrow = 0; int walkN = 0, walkMissed = 0;
        foreach (var (a, b) in walks)
        {
            var from = WorldOf(a); var to = WorldOf(b);
            if (_walkMap.Route(from, to, 1.0f) is not { } route) { walkMissed++; GD.Print($"MEASURE no way on foot: {a} -> {b}"); continue; }
            double len = 0; var p = from;
            foreach (var q in route.Append(to)) { len += p.DistanceTo(q); p = q; }
            walkRoute += len; walkCrow += Places.DistanceM(_planet, c, a, b); walkN++;
            if (walkN % 40 == 0) { _walkMap.Forget(); await Physics(1); }
        }

        // by van: driveway to driveway between settlements on the same land, the first lot of each to the first of every other.
        // Timed, not just measured: the route driven the way the autoplay's driver drives it (Autoplay.Drive: full speed on the
        // road, half off it, slowing for corners and to stop), against the sim's price for the crow-flies metres (Places.DriveMinutes)
        var firsts = lots.Where(v => v.Park is not null).GroupBy(v => v.Lot.Site).Select(g => g.First()).ToList();
        double driveSecs = 0, driveCrowSecs = 0, driveRaw = 0, driveCrow = 0; int driveN = 0;
        double simSpeed = Vehicles.All["van"].SpeedMps;
        foreach (var a in firsts)
            foreach (var b in firsts)
            {
                if (a == b || Places.LandOf(_planet, c, a.Lot.Id) != Places.LandOf(_planet, c, b.Lot.Id)) continue;
                var pts = new List<Vector3> { a.Park!.Value };
                pts.AddRange(_roadNet.Route(a.Park!.Value, b.Park!.Value));
                driveSecs += DriveSeconds(pts);
                double crow = Places.DistanceM(_planet, c, a.Lot.Id, b.Lot.Id);
                driveCrowSecs += crow / simSpeed; driveCrow += crow; driveN++;
                for (int i = 1; i < pts.Count; i++) driveRaw += pts[i - 1].DistanceTo(pts[i]);
            }
        GD.Print($"MEASURE drive in detail: routes {driveRaw / Math.Max(1, driveCrow):0.00} x the crow; driven in {driveSecs:0} s against the sim's {driveCrowSecs:0} s at {simSpeed} m/s");

        // the replay runs a little faster than the real driver (2-6% on three drives, 2026-11-29: 30.3/32.2, 57.1/58.0, 61.3/62.8 s)
        const double ReplayToReal = 1.03;
        driveSecs *= ReplayToReal;
        double walkF = Math.Max(1, Math.Round(walkRoute / Math.Max(1, walkCrow), 2)), driveF = Math.Max(1, Math.Round(driveSecs / Math.Max(1, driveCrowSecs), 2));
        GD.Print($"MEASURE walk {walkF:0.00} ({walkN} trips, {walkRoute:0} m against {walkCrow:0} m; {walkMissed} with no way), drive {driveF:0.00} ({driveN} trips, {driveSecs:0} s driven against {driveCrowSecs:0} s priced)");
        // the measurement goes in its own section; the factors the sim applies are changed by hand, on purpose, once the acts'
        // hours under them are checked (applying them is TIME1's first step: docs/BUILD_PLAN.md)
        string F(double x) => x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        string json = $$"""
        {
          "_about": "Real routes against the crow's (AP1). walkFactor, driveFactor and parkMinutes are what the sim applies; 'measured' is written by: godot --headless --path game -- --measure-travel. Copy a measured value up only on purpose, with the script player's act hours checked (ScriptPlayerTests).",
          "walkFactor": {{F(c.Travel.WalkFactor)}},
          "driveFactor": {{F(c.Travel.DriveFactor)}},
          "parkMinutes": {{c.Travel.ParkMinutes}},
          "measured": {
            "walkFactor": {{F(walkF)}},
            "driveFactor": {{F(driveF)}},
            "walks": {{walkN}},
            "drives": {{driveN}},
            "how": "walks door to door between houses within 60 m in each settlement (and from your room), over the walk map; drives driveway to driveway between settlements along the road map, timed as the autoplay drives them (+3%, its replay runs a little fast)"
          }
        }

        """;
        System.IO.File.WriteAllText(ProjectSettings.GlobalizePath("res://content/travel.json"), json);
        GD.Print("MEASURE OK: wrote content/travel.json");
        GetTree().Quit();
    }

    /// <summary>
    /// How long the autoplay's driver takes over these points (its own rule, Autoplay.Drive): up to the van's road or off-road
    /// speed, no faster than lets it make the next corner (full speed under a quarter-radian turn, 11 m/s up to 0.7, else 6) and
    /// stop at the end, pulling away at 9 m/s² and braking at 16.
    /// </summary>
    private double DriveSeconds(List<Vector3> pts)
    {
        double t = 0; float v = 0;
        const float dt = 0.05f;
        for (int i = 1; i < pts.Count; i++)
        {
            bool last = i == pts.Count - 1;
            float corner = 0;
            if (!last)
            {
                var a = pts[i] - pts[i - 1]; var b = pts[i + 1] - pts[i];
                float turn = a.LengthSquared() < 1e-4f || b.LengthSquared() < 1e-4f ? 0 : a.AngleTo(b);
                corner = turn < 0.25f ? Van.MaxSpeed : turn < 0.7f ? 11f : 6f;
            }
            bool paved = _planet.IsPaved(PlanetBuilder.ToSim((pts[i - 1] + pts[i]) / 2));
            float cap = paved ? Van.MaxSpeed : Van.OffRoadSpeed;
            float dist = pts[i - 1].DistanceTo(pts[i]);
            for (int guard = 0; dist > (last ? 1.2f : 0.5f) && guard < 100000; guard++)
            {
                float want = Mathf.Min(cap, Mathf.Sqrt(corner * corner + 2 * 9f * Mathf.Max(0, dist - (last ? 1.2f : 4f))));
                v = Mathf.MoveToward(v, want, (want < v ? 16f : 9f) * dt);
                dist -= Mathf.Max(v, 0.5f) * dt;
                t += dt;
            }
        }
        return t;
    }
}
