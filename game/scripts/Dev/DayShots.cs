using Godot;
using Telo.Game.World;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// --shots=day (TIME2): the clock racing at home, seen on the wall clock and in the sky through the door, an ordinary moment
/// for comparison, then PIP's warning on the phone as you walk off a job half done. The clock runs live for these.
///   xvfb-run -a godot --path game -- --shot=/abs/dir/x.png --shots=day
/// saves x-clock-race-1/-2 and x-sky-race-1/-2 (a few real seconds apart, the player at home with nothing due), x-clock-still
/// (the player out in the street: no blur), x-phone-leaving (the player's own view, an install left half done behind them).
/// </summary>
public partial class GameRoot
{
    private async Task DayShots(string path, Camera3D cam)
    {
        var s = Sim.State;
        async Task Save(string suffix)
        {
            await Frames(3);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", suffix + ".png"));
            GD.Print($"DAYSHOT {suffix}: {Clock.Text(s)} racing={_speedingUp}");
        }
        async Task Real(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

        // at home with nothing due and no message waiting, late in the afternoon: the clock races by itself (D63)
        s.MessagesWaiting = 0;
        _holdClock = false;
        _dayClock = DayLengthSeconds * (19.2f - 6f) * 60f / SleepRules.Bedtime;   // the evening light, where the sky's change shows most
        var room = _town.Hq;
        _player.PlaceAt(room.ToGlobal(new Vector3(0.3f, 0.3f, 0.6f)), _player.Forward);
        var face = _wallClock.GlobalPosition;
        var inFront = face + _wallClock.GlobalBasis.Z * 1.25f - _wallClock.GlobalBasis.Y * 0.35f;
        var door = room.ToGlobal(new Vector3(RoomBuilder.DoorX, 1.55f, RoomBuilder.D / 2 - 0.6f));
        var street = room.ToGlobal(new Vector3(RoomBuilder.DoorX - 6f, 3f, RoomBuilder.D / 2 + 40f));
        for (int i = 1; i <= 2; i++)
        {
            cam.LookAtFromPosition(inFront, face, room.GlobalBasis.Y);
            await Real(1.2);   // the hand's blur builds up over a second of racing
            await Save($"-clock-race-{i}");
            cam.LookAtFromPosition(door, street, room.GlobalBasis.Y);
            await Save($"-sky-race-{i}");
            if (i == 1) await Real(5);
        }

        // out in the street at an ordinary pace: the same clock, no blur
        _player.PlaceAt(room.ToGlobal(new Vector3(RoomBuilder.DoorX, 0.3f, RoomBuilder.D / 2 + 6f)), _player.Forward);
        cam.LookAtFromPosition(inFront, face, room.GlobalBasis.Y);
        await Real(2.5);
        await Save("-clock-still");

        // an install started and left half done: walk off down the street until PIP warns (the player's own eyes, phone in hand)
        _dayClock = DayLengthSeconds * (10f - 6f) * 60f / SleepRules.Bedtime;
        s.Modems += 2;
        if (Sim.TakeEnquiry() is { LotId: { } lotId } cust && _town.Lots.FirstOrDefault(l => l.Lot.Id == lotId) is { Install: not null } house)
        {
            StartInstall(house, cust);
            var job = Sim.Installs[lotId];
            job.Do(job.NextStep!.Value); Sim.RecordInstall(job); Sim.JobStep(lotId);
            // along the street from the house, to a third of the way to the settlement's edge (warned, not yet called off)
            var from = house.Position;
            var away = (from - _town.Centre).Normalized().Slide(from.Normalized()).Normalized();
            if (away.LengthSquared() < 0.5f) away = room.GlobalBasis.X;
            Vector3 at = from;
            for (float m = 20; m < 900; m += 10)
            {
                var p = from + away * m;
                p = p.Normalized() * (float)(_planet.RadiusM + _planet.Height(PlanetBuilder.ToSim(p).Normalized()) + 1.2);
                var ctx = DayClock.Where(s, _content, _planet, PlanetBuilder.ToSim(p).Normalized());
                if (ctx.Left) break;
                at = p;
                if (ctx.Away >= DayClock.WarnAway + 0.1) break;
            }
            _player.PlaceAt(at, -away);   // looking back at the house you walked off from
            _player.Camera.Current = true;
            _hud.Visible = true;
            // the warning arrives on the next frame, after whatever PIP was already saying (the install's tip)
            for (int k = 0; k < 40 && _phoneView.Saying?.StartsWith("You're leaving") != true; k++) await Real(0.5);
            await Real(0.8);   // the phone shows it at its half-second refresh
            await Save("-phone-leaving");
            GD.Print($"DAYSHOT leaving: away={DayClock.Where(s, _content, _planet, PlanetBuilder.ToSim(_player.GlobalPosition).Normalized()).Away:0.00} onJob={s.OnJob?.Title}");
        }
        else GD.Print("DAYSHOT leaving: no house to start an install at");
    }
}
