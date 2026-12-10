using Godot;
using Telo.Sim.Net;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// --shots=streetfault (FX1), best with --from=act3: a wet joint on the busiest landed cable, then x-fault-frame (the test set
/// on a dead pair, the needle on the loop to the water, the reading and the sum on PIP's phone), x-fault-pit-shut (the pit on
/// the pavement, lid down), x-fault-pit-wrong (a pit lifted on the wrong side: what testing each way said), x-fault-pit-wet
/// (the right one: the sleeve in water) and x-fault-plan (the dead homes pinned on the line plan).
/// </summary>
public partial class GameRoot
{
    private async Task FaultShots(string path, Camera3D cam)
    {
        cam.Current = false; _player.Camera.Current = true;
        _holdClock = true;
        var s = Sim.State;
        async Task Save(string suffix, string what)
        {
            await Frames(10);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", suffix + ".png"));
            GD.Print($"FAULTSHOT {suffix}: {what} | phone=\"{_player.Focus?.Prompt() ?? ""}\"");
        }
        // the cable with the most live lines, and the joint at its second terminal (so a pit nearer the frame reads the other way)
        var k = SwitchRules.Landed(s, _content).Where(x => StreetFaults.Terminals(x) >= 2)
            .OrderByDescending(x => s.Customers.Count(cu => cu.Live && SwitchRules.PairOf(s, _content, cu)?.Cable.Id == x.Id)).FirstOrDefault();
        if (k is null) { GD.Print("FAULTSHOT: no landed cable with two terminals (try --from=act3)"); return; }
        s.StreetFault = new StreetFault { CableId = k.Id, Terminal = 1, Day = s.Day };
        GD.Print($"FAULTSHOT: wet joint at {StreetFaults.PitName(k, 1)}, {StreetFaults.Dead(s, _content).Count} dead, guidance \"{Telo.Sim.Town.Guidance.Next(s, _content).Text}\"");

        // the frame: the test set on a dead pair
        if (StreetFaults.Dead(s, _content).FirstOrDefault(cu => SwitchRules.PairOf(s, _content, cu) is not null) is { } dead && SwitchRules.PairOf(s, _content, dead) is { } at)
        {
            StandAtSwitchboard(0.75f);
            await Physics(8);
            await PressOnBoard("testset");
            var spot = _switch.WorldPointFor($"pair:{at.Cable.Code}:{at.Pair}");
            StandAtSwitchboard(0.55f, _switch.ToLocal(spot).X + 0.12f);
            await Physics(6);
            LookAtPoint(spot);
            for (int i = 0; i < 40; i++) await Frames(1);   // the needle swings over
            await Save("-fault-frame", StreetFaults.Words(s, _content));
            await PressOnBoard($"pair:{at.Cable.Code}:{at.Pair}");   // written on the job card
            _switch.EmptyHand();
        }
        GD.Print($"FAULTSHOT: after the frame, guidance \"{Telo.Sim.Town.Guidance.Next(s, _content).Text}\"");

        async Task AtPit(int t, string suffix, string what)
        {
            var p = _joints[Telo.Sim.Act.Places.Joint(k.Id, t)];
            WatchJoints();
            var stand = p.Body.ToGlobal(new Vector3(-1.1f, 0.3f, 1.3f));   // from the kerb side, looking down into it past the lid
            _player.PlaceAt(stand, p.Body.GlobalPosition - stand);
            _player.Camera.Transform = new Transform3D(Basis.Identity, new Vector3(0, 1.62f, 0));
            await Physics(12);
            LookAtPoint(p.Body.ToGlobal(new Vector3(0.75f, -0.35f, -0.35f)));   // past it, so its hover glow doesn't tint it and the phone doesn't cover it
            await Physics(4);
            await Save(suffix, what);
        }
        await AtPit(1, "-fault-pit-shut", "the wet pit, lid down");
        StreetFaults.OpenPit(s, k.Id, 0);
        await AtPit(0, "-fault-pit-wrong", StreetFaults.SideWords(JointSide.Further));
        StreetFaults.OpenPit(s, k.Id, 1);
        await AtPit(1, "-fault-pit-wet", StreetFaults.SideWords(JointSide.Here));

        // the line plan: the dead homes pinned
        PapersHome();
        _plan.Sync();
        var room = _town.Hq;
        _player.PlaceAt(room.ToGlobal(new Vector3(1.3f, 0.1f, -0.75f)), room.GlobalBasis * Vector3.Forward);
        await Physics(10);
        LookAtPoint(_plan.ToGlobal(Vector3.Zero));
        await Physics(5);
        await Save("-fault-plan", $"pins={NetPlan.Lay(s, _content).Pins.Count()}");
    }
}
