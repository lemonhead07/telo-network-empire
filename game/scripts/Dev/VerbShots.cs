using Godot;
using Telo.Game.World;
using Telo.Game.World.Verbs;
using Telo.Sim.Build;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// --shots=verbs (HO2): each verb mid-way, from the player's own eyes with the thing in their hands:
///   xvfb-run -a godot --path game -- --shot=/abs/dir/x.png --shots=verbs
/// saves x-verb-carry-pole (a pole in your hands, its hole's ghost along the Wrenfold lane), x-verb-carry-part (the Eastgate
/// cabinet, wrapped, carried to its outline), x-verb-run-poles (the cable end in hand between two poles, the cable paying
/// out behind you), x-verb-run-back (the same, looking back at the clip), x-verb-run-verge (the second main cable along Eastgate's verge, stakes ahead), x-verb-connect (pair 2's
/// end held to the strip, pair 1 already on), x-verb-test (the test set clipped on, needle swinging) and x-verb-test-bad (the
/// red lamp: a pair crossed in a hurry), x-verb-handover (the instructions in hand, the Thursday club waiting) and
/// x-verb-wait (the letter pinned to the signboard once the wait is over), x-verb-climb (the ladder against the microwave mast)
/// and x-verb-climb-top (up it, the dish going on; HO3), x-verb-climb-hall (the ladder onto Halden's frame). Each project is put at that point by decree, as
/// the god keys do, and put back after.
/// </summary>
public partial class GameRoot
{
    private async Task VerbShots(string path, Camera3D cam)
    {
        cam.Current = false; _player.Camera.Current = true;
        _holdClock = true; _ignoreHours = true; _kitEverywhere = true;   // the kit is all to hand (the pole is still picked up for its picture)
        _dayClock = DayLengthSeconds * (10.5f - 6f) * 60f / SleepRules.Bedtime;   // mid-morning
        var s = Sim.State;
        s.ActIndex = Math.Max(s.ActIndex, 1);
        int shots = 0;

        async Task Shot(string name, string project, int step, int click, Func<VerbSite, Task> setUp, Func<VerbSite, (Vector3 Stand, Vector3 Look)> where, int waitUntil = 0)
        {
            var def = _content.Project(project)!;
            var view = _projects[project];
            var verbs = _verbSites[project];
            s.ProjectsDone.Remove(project);
            s.Projects[project] = new ProjectProgress { Step = step, Click = click, WaitUntil = waitUntil };
            SyncProjects();
            await Physics(3);
            var (stand, look) = where(verbs);
            var feet = view.ToGlobal(stand);
            var target = view.ToGlobal(look);
            _player.PlaceAt(feet + view.GlobalBasis.Y * 0.3f, target - feet);
            await Physics(12);
            await setUp(verbs);
            // aim the eye at the thing, as a person standing there would look at it
            var eye = _player.Camera.GlobalPosition;
            var v = target - eye;
            float vertical = v.Dot(_player.Up), horiz = (v - _player.Up * vertical).Length();
            _player.Camera.Rotation = new Vector3(Mathf.Clamp(Mathf.Atan2(vertical, horiz), -1.4f, 1.4f), 0, 0);
            await Frames(12);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", $"-verb-{name}.png"));
            GD.Print($"VERBSHOT {name}: {def.Name}, step {step + 1} click {click + 1}, live={verbs.Live?.Kind.ToString() ?? "none"}, " +
                     $"hand={(_verbHand.Empty ? _cargo.Held?.Label ?? "empty" : _verbHand.What)}, next={verbs.Next()?.Name ?? "none"}: {verbs.Next()?.Prompt() ?? ""}");
            shots++;
            _verbHand.LetGo(quiet: true);
            _cargo.StowHeld();
            s.Projects.Remove(project);
            SyncProjects();
            await Physics(2);
        }

        Task Take(VerbSite v) { if (v.Next() is { } it && it.CanUse() && it.HoldSeconds() <= 0) it.OnUse?.Invoke(); return Task.CompletedTask; }

        // carry: the van's pole in your hands, the next hole's ghost along the Wrenfold lane
        await Shot("carry-pole", "proj-wrenfold-poles", 0, 1, v =>
        {
            if (_cargo.Items.FirstOrDefault(i => i.Tool == Tools.Pole) is { } pole) _cargo.PickUp(pole);
            return Task.CompletedTask;
        }, v => (v.RouteAt(0) + new Vector3(3.5f, 0, 2.5f), v.RouteAt(0) + new Vector3(0, 1.2f, 0)));
        // carry: the cabinet, wrapped, in both hands, its ghost on the plinth
        await Shot("carry-part", "proj-eastgate-cabinet", 1, 0, Take, v => (new Vector3(0.6f, 0, v.View.Front + 2.6f), new Vector3(0, 0.8f, 0)));
        // run: the cable end in hand on the Wrenfold pole line, one pole clipped, the next ahead
        await Shot("run-poles", "proj-wrenfold-poles", 1, 1, Take, v => (v.RouteAt(0) + new Vector3(-3.5f, 0, 1.8f), v.RouteAt(1) + new Vector3(0, 2.0f, 0)));
        // run: looking back along the same line from the next pole, the cable from the last clip to your hand
        await Shot("run-back", "proj-wrenfold-poles", 1, 1, Take, v => (v.RouteAt(0) + new Vector3(-4.5f, 0, 1.5f), v.RouteAt(0) + new Vector3(0, 2.0f, 0)));
        // run: the second main cable along Eastgate's verge, two stakes clipped, the cable trailing back
        await Shot("run-verge", "proj-eastgate-trunk", 2, 2, Take, v => (v.RouteAt(1) + new Vector3(3.5f, 0, 1.2f), v.RouteAt(2) + new Vector3(0, 0.8f, 0)));
        // connect: pair 1 on its terminal, pair 2's end in your hand at the strip
        await Shot("connect", "proj-eastgate-cabinet", 3, 1, Take, v => (new Vector3(0.1f, 0, v.View.Front + 0.9f), (v.View.ModelPoint(v.View.StageOf(3)) ?? new Vector3(0, 1, 0)) + new Vector3(0, 0.1f, 0)));
        // test: the set clipped on, the needle swinging
        await Shot("test", "proj-eastgate-cabinet", 4, 0, v =>
        {
            if (v.Next() is { } point) point.OnHold?.Invoke(0.55f);
            return Task.CompletedTask;
        }, v => (new Vector3(0.2f, 0, v.View.Front + 0.95f), (v.View.ModelPoint(v.View.StageOf(4)) ?? new Vector3(0, 1, 0))));
        // test: a pair crossed in a hurry; the lamp reads red and the work goes back to it
        var cab = _content.Project("proj-eastgate-cabinet")!;
        await Shot("test-bad", "proj-eastgate-cabinet", 4, 0, v =>
        {
            s.Projects[cab.Id].Crossed = 3; s.Projects[cab.Id].CrossedPair = 2;
            if (v.Next() is { } point) point.OnUse?.Invoke();
            return Task.CompletedTask;
        }, v => (new Vector3(0.2f, 0, v.View.Front + 0.95f), (v.View.ModelPoint(v.View.StageOf(4)) ?? new Vector3(0, 1, 0))));
        // hand over: the instructions in your hand, one of the Thursday club shown, the next waiting
        await Shot("handover", "proj-wrenfold-room", 3, 1, Take, v => (new Vector3(-2.2f, 0, v.View.Front + 4.2f), new Vector3(0.5f, 1.4f, v.View.Front + 2.4f)));
        // wait: the council's letter pinned to the signboard, the wait over
        await Shot("wait", "proj-wrenfold-poles", 2, 0, _ => Task.CompletedTask, v => (v.View.SignAt with { Y = 0 } + new Vector3(0.6f, 0, 1.6f), v.View.SignAt), waitUntil: s.Day);
        // climb (HO3): the ladder against the microwave mast; then halfway through the hold, up at the dish, bolting it on
        Vector3 LadderAt(VerbSite v) => v.Next() is { } l ? v.View.ToLocal(l.GlobalPosition) : new Vector3(0, 2, v.View.Front);
        if (_projects.ContainsKey("proj-microwave"))
        {
            await Shot("climb", "proj-microwave", 1, 0, _ => Task.CompletedTask, v => (LadderAt(v) with { Y = 0 } + new Vector3(2.6f, 0, 5.5f), LadderAt(v)));
            await Shot("climb-top", "proj-microwave", 1, 0, v =>
            {
                if (v.Next() is { } ladder) ladder.OnHold?.Invoke(0.6f);
                return Task.CompletedTask;
            }, v => (LadderAt(v) with { Y = 0 } + new Vector3(0, 0, 1.5f), (v.View.StageBounds(v.View.StageOf(1))?.GetCenter() ?? LadderAt(v) + new Vector3(0, 2, 0))));
            _player.HeadLift = 0;
        }
        // the climb where there's no model to lean on (Halden's hall: the ladder leans out from the spot onto the frame)
        if (_projects.ContainsKey("proj-dc-shell"))
            await Shot("climb-hall", "proj-dc-shell", 0, 0, _ => Task.CompletedTask, v => (LadderAt(v) with { Y = 0 } + new Vector3(3.5f, 0, -4.5f), LadderAt(v)));
        GD.Print($"VERBSHOTS OK {shots}");
    }
}
