using Godot;
using Telo.Game.World;
using Telo.Sim.Content;

namespace Telo.Game;

/// <summary>
/// --shots=surfaces (LOOK2): things up close, to see what they are made of.
///   xvfb-run -a godot --path game -- --from=act6 --shots=surfaces --shot=/abs/x.png [--look=house,street]
/// Saves x-surf-*.png: a house front, its roof, a brick house, Main Street, a living room, your room, the van, Sol's, the
/// depot, a village stone wall, and (with --from=act5 or later) the Hall and the Plant Room at Halden. Then lists every
/// model material that has no surface in content/surfaces.json ("SURFACES missing ..."; it should list none).
/// </summary>
public partial class GameRoot
{
    private async Task SurfaceShots(Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--look="))?["--look=".Length..].Split(',');
        async Task Look(string name, Vector3 from, Vector3 to)
        {
            if (only is not null && !only.Contains(name)) return;
            await shot($"-surf-{name}", from, to, null);
        }
        At(10.5f);
        LotView? House(char model) => _town.Lots.Where(l => l.Lot.Kind == LotKind.House && l.Lot.Site == "town-start")
            .FirstOrDefault(l => l.Body.FindChild($"house_{model}", true, false) is not null);
        Vector3 On(Node3D n, float x, float y, float z) => n.ToGlobal(new Vector3(x, y, z));

        if ((House('a') ?? _town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.House)) is { } a)
        {
            await Look("house", On(a.Body, 3.2f, 1.6f, 9.5f), On(a.Body, -0.8f, 2.0f, 3.5f));
            await Look("roof", On(a.Body, 6.5f, 7.5f, 12f), On(a.Body, 0f, 4.4f, 1.5f));
            await Look("living", On(a.Body, 3.2f, 1.65f, -2.6f), On(a.Body, -2.6f, 0.7f, 2.6f));
            await Look("hall", On(a.Body, 2.6f, 1.65f, 2.4f), On(a.Body, -3f, 0.9f, 0.5f));
        }
        if (House('f') is { } f) await Look("brick", On(f.Body, -3.5f, 1.6f, 7.5f), On(f.Body, 0.5f, 1.8f, 3.5f));
        if (House('b') is { } b) await Look("boards", On(b.Body, 3.5f, 1.6f, 7.5f), On(b.Body, -0.5f, 1.8f, 3.5f));
        var s = TownBuilder.StreetSouth;
        await Look("street", TownBuilder.Place(_planet, 30, s + 1.2f, 0, 1.65f).Origin, TownBuilder.Place(_planet, 46, s - 0.5f, 0, 0).Origin);
        await Look("kerb", TownBuilder.Place(_planet, -20, s + 4.3f, 0, 1.65f).Origin, TownBuilder.Place(_planet, -12, s + 2.6f, 0, 0).Origin);
        await Look("room", _town.Hq.ToGlobal(new Vector3(-2.4f, 1.75f, 2.1f)), _town.Hq.ToGlobal(new Vector3(1.2f, 0.7f, -1.9f)));
        var van = _van.GlobalTransform;
        await Look("van", van * new Vector3(3.2f, 1.5f, 3.2f), van * new Vector3(0, 0.9f, 0));
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Shop) is { } shop)
            await Look("shop", On(shop.Body, 4.5f, 1.7f, 12f), On(shop.Body, 0f, 2.2f, 3f));
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Depot) is { } depot)
            await Look("depot", On(depot.Body, -5f, 1.7f, 12f), On(depot.Body, 0f, 2.2f, 3f));
        if (_dc is { } dc)
        {
            await Look("dc-hall", dc.ToGlobal(new Vector3(5.8f, 1.7f, 3.0f)), dc.ToGlobal(new Vector3(-1f, 0.6f, -7f)));
            await Look("dc-plant", dc.ToGlobal(new Vector3(8.2f, 1.7f, 2.8f)), dc.ToGlobal(new Vector3(13f, 0.6f, -8f)));
            await Look("dc-outside", dc.ToGlobal(new Vector3(-20f, 4f, 22f)), dc.ToGlobal(new Vector3(-6f, 3f, 10f)));
        }
        var missing = Surfaces.Audit();
        GD.Print(missing.Count == 0 ? "SURFACES every model material has a surface" : $"SURFACES missing {missing.Count}: {string.Join(", ", missing)}");
    }
}
