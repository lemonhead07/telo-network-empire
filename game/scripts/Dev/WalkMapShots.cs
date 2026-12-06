using Godot;
using Telo.Game.World;
using Telo.Sim.Act;

namespace Telo.Game;

/// <summary>
/// --shots=walkmap (AP1): the walk map seen from above, for a few walks the bot used to get stuck on. Each picture shows the
/// squares the search tried (green: a body can stand there; red: it can't) and the path it chose (yellow), with the roofs cut
/// away so rooms show.
///   xvfb-run -a godot --path game -- --shot=/abs/x.png --shots=walkmap [--from=act6 for the data centre]
/// saves x-walkmap-&lt;name&gt;.png and prints each walk's squares, queries and milliseconds ("WALKMAP ...").
/// </summary>
public partial class GameRoot
{
    private async Task WalkMapShots(string path, Camera3D cam)
    {
        await Physics(30);
        _walkMap ??= new WalkMap(GetWorld3D().DirectSpaceState, new Godot.Collections.Array<Rid> { _van.GetRid(), _player.GetRid() }, _player.SeaRadius);
        var trips = new List<(string Name, Vector3 From, Vector3 To, float Within, bool Roofless)>
        {
            ("room-out", WorldOf(Places.Room), WorldOf("lot-n3"), 1.0f, true),
            ("church-lane", WorldOf("lot-cl-s3"), WorldOf("lot-n3"), 1.0f, false),
            ("main-street", WorldOf("lot-n1"), WorldOf("lot-s5"), 1.0f, false),
        };
        if (_town.Lots.FirstOrDefault(v => v.Lot.Id == "lot-n3") is { Install: not null } house)
        {
            _devDoorsOpen.Add(house.Lot.Id);
            OpenDoor(house, true);
            await Physics(4);
            trips.Add(("house", WorldOf("lot-n3"), house.Body.ToGlobal(new Vector3(0, TownBuilder.HouseFloor + 0.1f, 0.5f)), 0.8f, true));
        }
        if (_dc is not null && _dc.Inside(WorldOf("proj:proj-dc-core")) && HaldenPark("proj:proj-dc-core") is { } park)
            trips.Add(("data-centre", park, WorldOf("proj:proj-dc-core"), 1.0f, true));

        // an odd job at the Drover's Arms in Kettle Cross: from the van on its drive, in at the door, to the thing on the front-room rug
        if (_town.Lots.FirstOrDefault(v => v.Lot.Id == "lot-kx-s3") is { Install: not null, Park: { } pubPark } pub)
        {
            _devDoorsOpen.Add(pub.Lot.Id);
            OpenDoor(pub, true);
            await Physics(4);
            trips.Add(("pub-bench", pubPark + pubPark.Normalized() * 0.3f + (pub.Body.GlobalPosition - pubPark).Normalized() * 2.4f,
                pub.Body.ToGlobal(new Vector3(1.5f, TownBuilder.HouseFloor + 0.17f, -0.9f)), 1.3f, true));
        }
        // last: the van parked on Eamon Reyes's drive, the body just out of it, walking to the front door
        if (_town.Lots.FirstOrDefault(v => v.Lot.Id == "lot-s5") is { Park: { } park5 } s5)
            trips.Add(("driveway", Vector3.Zero, WorldOf("lot-s5"), 1.0f, false));
        foreach (var (name, fromAt, to, within, roofless) in trips)
        {
            var from = fromAt;
            _walkMap.Forget();
            if (name == "driveway" && _town.Lots.First(v => v.Lot.Id == "lot-s5").Park is { } pk)
            {
                var toDoor = to - pk; toDoor -= pk.Normalized() * toDoor.Dot(pk.Normalized());
                _van.PlaceAt(pk + pk.Normalized() * 0.3f, toDoor.Normalized());
                await Physics(10);
                from = _van.GlobalPosition + _van.GlobalBasis.X * -2.4f;
                _player.PlaceAt(from, _van.Forward);
                await Physics(10);
                from = _player.GlobalPosition;
                _walkMap.Route(from, from, 1f);   // lays the frame here, so the van's squares can be marked on it
                BlockVan(to, within);
            }
            long q0 = _walkMap.Queries;
            ulong t0 = Time.GetTicksUsec();
            var route = _walkMap.Route(from, to, within);
            double ms = (Time.GetTicksUsec() - t0) / 1000.0;
            GD.Print($"WALKMAP {name}: {(route is null ? "NO WAY" : $"{route.Count} corners")}, {_walkMap.Tried.Count} squares, {_walkMap.Queries - q0} queries, {ms:0} ms");
            var marks = Marks(_walkMap, from, to);
            AddChild(marks);
            // straight down on the middle of it, high enough to see every square tried; roofs clipped off for rooms
            var pts = _walkMap.Tried.Select(t => t.At).Append(from).Append(to).ToList();
            var mid = pts.Aggregate(Vector3.Zero, (a, b) => a + b) / pts.Count;
            float span = pts.Max(p => p.DistanceTo(mid)) * 2 + 6;
            var up = mid.Normalized();
            float h = Mathf.Clamp(span * 0.85f, 18f, 400f);
            var north = Vector3.Up - up * Vector3.Up.Dot(up);
            cam.Near = roofless ? Mathf.Max(0.1f, h - 2.4f) : 0.1f;
            cam.Current = true;
            cam.LookAtFromPosition(mid + up * h, mid, north.Normalized());
            await Frames(12);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", $"-walkmap-{name}.png"));
            marks.QueueFree();
        }
        cam.Near = 0.1f;
    }

    /// <summary>Little tiles on every square tried (green/red), a yellow trail along the path, and blue posts at its two ends.</summary>
    private static Node3D Marks(WalkMap map, Vector3 from, Vector3 to)
    {
        var root = new Node3D { Name = "WalkMapMarks" };
        var tiles = new List<(Vector3 At, Color C, float Size)>();
        foreach (var (at, ok) in map.Tried) tiles.Add((at, ok ? new Color(0.2f, 0.85f, 0.3f) : new Color(0.9f, 0.15f, 0.1f), 0.36f));
        var path = new List<Vector3> { from };
        path.AddRange(map.LastPath);
        for (int i = 1; i < path.Count; i++)
        {
            float len = path[i - 1].DistanceTo(path[i]);
            for (float s = 0; s < len; s += 0.25f) tiles.Add((path[i - 1].Lerp(path[i], s / len), new Color(1f, 0.85f, 0.1f), 0.22f));
        }
        foreach (var p in path.Skip(1)) tiles.Add((p, new Color(1f, 0.55f, 0f), 0.45f));
        tiles.Add((from, new Color(0.2f, 0.4f, 1f), 0.8f));
        tiles.Add((to, new Color(0.2f, 0.4f, 1f), 0.8f));
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new BoxMesh { Size = new Vector3(1, 0.05f, 1) } };
        mm.InstanceCount = tiles.Count;
        for (int i = 0; i < tiles.Count; i++)
        {
            var (at, c, size) = tiles[i];
            var up = at.Normalized();
            var x = Vector3.Up.Cross(up); if (x.LengthSquared() < 1e-4f) x = Vector3.Right; x = x.Normalized();
            var basis = new Basis(x * size, up, x.Cross(up).Normalized() * size);
            mm.SetInstanceTransform(i, new Transform3D(basis, at + up * (size > 0.5f ? 0.12f : size < 0.3f ? 0.09f : 0.06f)));
            mm.SetInstanceColor(i, c);
        }
        root.AddChild(new MultiMeshInstance3D
        {
            Multimesh = mm,
            MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        return root;
    }
}
