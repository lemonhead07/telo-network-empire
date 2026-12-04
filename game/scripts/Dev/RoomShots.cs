using Godot;
using Telo.Game.World;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// --shots=rooms (ROOM1): the rooms you walk into, furnished. Your room from three sides; the front room of one town house of
/// each of the four layouts, from the door and from the far corner; and, when Halden is on the map (--from=act5), its rooms
/// with every project built:
///   xvfb-run -a godot --path game -- --shot=/abs/dir/x.png --shots=rooms [--from=act5]
/// saves x-room-desk, x-room-window, x-room-bed, x-house-a … x-house-d (and -corner each), x-dc-planning, x-dc-plant,
/// x-dc-meetme, x-dc-hall. Prints a ROOMSHOT line for each house (its lot, layout and wallpaper).
/// </summary>
public partial class GameRoot
{
    private async Task RoomShots(Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var hq = _town.Hq;
        Vector3 R(float x, float y, float z) => hq.ToGlobal(new Vector3(x, y, z));
        _player.PlaceAt(R(RoomBuilder.DoorX + 3f, 0.3f, RoomBuilder.D / 2 + 3f), hq.GlobalBasis.Z);   // you (and PIP's phone) out of the pictures
        await Frames(4);
        await shot("-room-desk", R(-0.7f, 1.65f, 2.15f), R(0.9f, 1.15f, -2.4f), null);     // in at the door: the frame, the plan, the desk
        await shot("-room-window", R(-2.5f, 1.6f, -1.9f), R(2.9f, 1.2f, 1.3f), null);     // the window, the cabinet and kettle, the door
        await shot("-room-bed", R(2.4f, 1.6f, -1.2f), R(-2.7f, 0.8f, 1.7f), null);        // the bed, the left wall's paper

        for (int layout = 0; layout < HouseRooms.Layouts; layout++)
        {
            var home = _town.Lots.Where(l => l.Lot.Kind == LotKind.House && l.Lot.Site == "town-start" && HouseRooms.Layout(l.Lot.Id) == layout)
                .OrderBy(l => l.Lot.Id).FirstOrDefault();
            if (home is null) continue;
            char v = (char)('a' + layout);
            GD.Print($"ROOMSHOT house-{v}: {home.Lot.Id} ({home.Lot.Resident}) paper {HouseRooms.Paper(home.Lot.Id)}");
            Vector3 H(float x, float y, float z) => home.Body.ToGlobal(new Vector3(x, y, z));
            await shot($"-house-{v}", H(-0.4f, 1.7f, 3.0f), H(2.0f, 0.9f, -2.4f), null);         // from the door: the living end
            await shot($"-house-{v}-corner", H(2.5f, 1.7f, -2.2f), H(-2.6f, 0.9f, 1.6f), null);  // from the far corner: the hall table, the door
        }

        if (_dc is null) return;
        foreach (var p in _content.Projects.Where(p => p.Site == "halden" && !ProjectRules.Done(Sim.State, p.Id)))
            ProjectRules.GodBuild(Sim.State, _content, p);
        SyncProjects();
        await Frames(10);
        Vector3 L(float x, float y, float z) => _dc.ToGlobal(new Vector3(x, y, z));
        await shot("-dc-planning", L(-1f, 1.7f, 10.5f), L(-12f, 1.2f, 5f), null);
        await shot("-dc-plant", L(8.2f, 1.7f, 2.8f), L(13f, 1.0f, -8f), null);
        await shot("-dc-meetme", L(-7.8f, 1.7f, -0.6f), L(-15f, 1.0f, -8.5f), null);
        await shot("-dc-hall", L(5.8f, 1.7f, 3.0f), L(-1f, 1.0f, -7f), null);
    }
}
