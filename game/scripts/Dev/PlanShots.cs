using Godot;
using Telo.Game.World;
using Telo.Sim.Net;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// --shots=plan (MAP1): the line plan above the desk, from the player's own eyes. Run it after the first hour and in later acts
/// to see it fill in:
///   xvfb-run -a godot --path game -- --shot=/abs/dir/x.png --shots=plan [--from=free | --from=act1 | --from=act3]
/// saves x-plan (the whole sheet from behind the desk chair), x-plan-left and x-plan-right (close on each half) and x-plan-aim
/// (the crosshair on a home that is yours, PIP's phone naming whose line it is). If no fault is open, one is reported on that
/// line first so its red pin shows. Prints a PLANSHOT line for each.
/// </summary>
public partial class GameRoot
{
    private async Task PlanShots(string path)
    {
        _player.Camera.Current = true;
        _holdClock = true;
        _dayClock = DayLengthSeconds * (10.5f - 6f) * 60f / SleepRules.Bedtime;   // mid-morning, the room's lamps on
        var s = Sim.State;
        var sheet = NetPlan.Lay(s, _content);
        var mine = sheet.Nodes.Where(n => n.Kind == PlanKind.Home && n.Ink == PlanInk.Ink).ToList();
        // a home of yours with a number, for the aim (the middle one, so it isn't the first house on the street)
        var aim = mine.Where(n => n.Port >= 0).Skip(mine.Count(n => n.Port >= 0) / 2).FirstOrDefault() ?? mine.FirstOrDefault();
        if (s.Faults.Count == 0 && aim is not null && s.Customers.FirstOrDefault(c => c.Live && c.LotId == aim.Id) is { } cust)
            s.Faults.Add(new Fault { Id = s.NewId("fault"), CustomerId = cust.Id, Text = "Crackle on the line when it rains", Source = "shots", OpenedDay = s.Day });
        PapersHome();
        _plan.Sync();
        sheet = NetPlan.Lay(s, _content);
        string counts = $"homes ink={sheet.Nodes.Count(n => n.Kind == PlanKind.Home && n.Ink == PlanInk.Ink)} pencil={sheet.Nodes.Count(n => n.Kind == PlanKind.Home && n.Ink == PlanInk.Pencil)} "
                        + $"faint={sheet.Nodes.Count(n => n.Kind == PlanKind.Home && n.Ink == PlanInk.Faint)} places={sheet.Nodes.Count(n => n.Kind == PlanKind.Place)} links={sheet.Links.Count} pins={sheet.Pins.Count()}";
        async Task Save(string suffix)
        {
            await Frames(10);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", suffix + ".png"));
            GD.Print($"PLANSHOT {suffix}: act={s.ActIndex} {counts} under=\"{_plan.Under(_player.Camera)?.Id ?? "nothing"}\" phone=\"{_player.Focus?.Prompt() ?? ""}\"");
        }
        var room = _town.Hq;
        async Task From(Vector3 stand, Vector3 lookAt)
        {
            _player.PlaceAt(room.ToGlobal(stand), room.GlobalBasis * Vector3.Forward);
            await Physics(10);
            LookAtPoint(lookAt);
            await Physics(5);
        }
        // the whole sheet, from behind the desk chair
        await From(new Vector3(1.3f, 0.1f, -0.75f), _plan.ToGlobal(Vector3.Zero));
        await Save("-plan");
        foreach (var (side, x) in new[] { ("-plan-left", -0.3f), ("-plan-right", 0.3f) })
        {
            await From(new Vector3(1.3f + x, 0.1f, -1.35f), _plan.ToGlobal(new Vector3(x, 0, 0)));
            await Save(side);
        }
        // the crosshair on one of your homes: PIP's phone names whose line it is
        if (aim is not null)
        {
            var spot = _plan.ToGlobal(_plan.OnSheet(aim.X, aim.Y));
            await From(new Vector3(1.3f + (float)(aim.X - 0.5) * LinePlan.W * 0.6f, 0.1f, -1.3f), spot);
            await Save("-plan-aim");
        }
    }
}
