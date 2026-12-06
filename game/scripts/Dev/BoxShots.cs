using Godot;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Planet;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// ROOM2, the last boxes: <c>--shots=boxes</c> photographs everything ROOM2 modelled, where you first meet it (Sol's from the
/// street and inside, the Yard and its counter, the bay and a crate on the van, Hollow Farm, the ferry, a member of staff at
/// your door, a NezTel plaque), then prints a <c>FALLBACK</c> line for every prop built this run without a model.
/// </summary>
public partial class GameRoot
{
    private async Task BoxShots(string path, Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        RefreshViews();
        await Frames(4);
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Shop) is { } sol)
        {
            Vector3 L(float x, float y, float z) => sol.Body.ToGlobal(new Vector3(x, y, z));
            await shot("-sol", L(-1.2f, 1.65f, 11.0f), L(-0.5f, 1.6f, 4f), null);
            await shot("-sol-door", L(0.2f, 1.65f, 6.2f), L(0.6f, 1.2f, -2f), null);       // in the doorway, looking in
            await shot("-sol-inside", L(-3.6f, 1.65f, 2.6f), L(2.6f, 1.1f, -2.2f), null);  // from the window corner: counter, shelves, the card display
            await shot("-sol-counter", L(1.0f, 1.65f, 1.4f), L(2.6f, 1.15f, -1.3f), null); // where you stand to buy
        }
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Yard) is { } yard)
        {
            _showBay = true;
            if (yard.Bay is not null) yard.Bay.Visible = true;
            await shot("-yard", yard.Body.ToGlobal(new Vector3(-6f, 5.5f, 24f)), yard.Body.ToGlobal(new Vector3(-1.5f, 2.2f, 0f)), null);
            await shot("-yard-counter", yard.Body.ToGlobal(new Vector3(1.2f, 1.65f, 9.0f)), yard.Body.ToGlobal(new Vector3(0f, 1.2f, 5f)), null);
            await shot("-yard-bay", yard.Body.ToGlobal(new Vector3(-2f, 3.0f, 12f)), yard.Body.ToGlobal(new Vector3(-13.5f, 1.2f, -0.5f)), null);
            _showBay = false;
            Sim.State.Parts["shot"] = new PartsOrder();
            _cargo.Refresh();
            await shot("-crate", _van.ToGlobal(new Vector3(3.6f, 3.4f, 2.2f)), _van.ToGlobal(new Vector3(0, 1.6f, -0.2f)), null);
            Sim.State.Parts.Remove("shot");
            _cargo.Refresh();
        }
        if (_planet.SiteById("farm-hollow") is { } farm)
        {
            var f = TownBuilder.Place(_planet, farm, 0, 0).Origin;
            await shot("-farm", TownBuilder.Place(_planet, farm, -25, 45, 0, 9).Origin, f + f.Normalized() * 2, null);
            await shot("-farm-yard", TownBuilder.Place(_planet, farm, -9, 16, 0, 1.7f).Origin, TownBuilder.Place(_planet, farm, 6, -2, 0, 2).Origin, null);
        }
        _showFerry = true; SyncQuays();
        if (_quayViews.FirstOrDefault(v => v.Quay.Land == PlanetGen.Mainland) is { } quay)
        {
            await shot("-ferry", quay.Node.ToGlobal(new Vector3(13f, 9f, -26f)), quay.Node.ToGlobal(new Vector3(-3f, 0f, quay.Length * 0.55f)), null);
            await shot("-ferry-hut", quay.Hut.GlobalPosition + quay.Hut.GetParent<Node3D>().GlobalBasis.Z * 4.5f + quay.Hut.GlobalPosition.Normalized() * 0.4f, quay.Hut.GlobalPosition, null);
            await shot("-ferry-boat", quay.Node.ToGlobal(new Vector3(-16f, 4f, quay.Length + 2f)), quay.Boat.GlobalPosition + quay.Boat.GlobalPosition.Normalized() * 1.5f, null);
        }
        _showFerry = false; SyncQuays();

        // a member of staff waiting at your door for tickets (made up for the picture, then taken away)
        var fig = new StaffFigure("Jory", new Color(0.25f, 0.4f, 0.6f));
        AddChild(fig);
        fig.GlobalTransform = _town.Hq.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(RoomBuilder.DoorX + 2.4f, -0.1f, RoomBuilder.D / 2 + 1.1f));
        await shot("-staff", fig.ToGlobal(new Vector3(0.8f, 1.6f, 3.2f)), fig.ToGlobal(new Vector3(0, 1.1f, 0)), null);
        fig.QueueFree();

        // a house NezTel took: its plaque by the door
        if (_town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.House && TownBuilder.StreetOf(l.Lot)?.Name == "Main Street") is { } nez)
        {
            bool had = Sim.State.NezLots.Contains(nez.Lot.Id);
            Sim.State.NezLots.Add(nez.Lot.Id);
            SyncNez();
            Vector3 L(float x, float y, float z) => nez.Body.ToGlobal(new Vector3(x, y, z));
            await shot("-nez-plaque", L(2.4f, 1.6f, 7.0f), L(0.9f, 1.3f, 3.6f), null);
            if (!had) Sim.State.NezLots.Remove(nez.Lot.Id);
        }
        PrintFallbacks();
    }
}
