using Godot;
using Telo.Game.World;
using Telo.Sim.Net;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// --shots=hands (IW1): one eye, one hand, from the player's own eyes with everything they'd see. Run it with --from=act1 so
/// the Board's terminal is in the room:
///   xvfb-run -a godot --path game -- --shot=/abs/dir/x.png --shots=hands --from=act1
/// saves x-hands-notebook-street (the notebook in your hands on Main Street, the street round it), x-hands-notebook-work (a
/// page turned with the wheel), x-hands-notebook-ties (a street's page: who rings whom, DP1), x-hands-almanac (PIP's Almanac in your hands in the room), x-hands-terminal and
/// x-hands-terminal-2 (standing at the Board's terminal, the crosshair on a menu line and the pointer drawn there),
/// x-hands-walk (walked away mid-read: still reading, the street moving past), and x-hands-switchboard and
/// x-hands-switchboard-back (IW2: a jumper in your hand at the board, then a step back with the wire stretching after you).
/// </summary>
public partial class GameRoot
{
    private async Task HandShots(string path, Camera3D cam)
    {
        cam.Current = false; _player.Camera.Current = true;
        _holdClock = true;
        _dayClock = DayLengthSeconds * (10.5f - 6f) * 60f / SleepRules.Bedtime;   // mid-morning
        async Task Save(string suffix)
        {
            await Frames(10);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", suffix + ".png"));
            GD.Print($"HANDSHOT {suffix}: reading={Reading?.Label ?? "nothing"} page={Reading?.View.PageNo} atTerminal={_atTerminal} pointer={_boardScreen.Aimed}");
        }

        // Main Street, a few steps from the room, looking along the road: the notebook in your hands
        var stand = TownBuilder.Place(_planet, 14, TownBuilder.StreetSouth + 2.5f, 0, 0.4f);
        _player.PlaceAt(stand.Origin, TownBuilder.Place(_planet, 40, TownBuilder.StreetSouth).Origin - stand.Origin);
        _player.Camera.Transform = new Transform3D(Basis.Identity, new Vector3(0, 1.62f, 0));
        await Physics(20);
        Lift(_notebookPaper);
        await Save("-hands-notebook-street");
        _notebook.OnWheel(1);
        await Save("-hands-notebook-work");
        _notebook.ShowStreets();                // DP1: a street's page, who rings whom
        await Save("-hands-notebook-ties");
        // walk on down the street while reading: nothing holds you still
        var from = _player.GlobalPosition;
        Input.ActionPress("move_forward");
        for (int i = 0; i < 90; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        Input.ActionRelease("move_forward");
        await Save("-hands-walk");
        GD.Print($"HANDSHOT walked {(_player.GlobalPosition - from).Length():0.0} m while reading");
        PapersHome();

        // the room: PIP's Almanac from its stand
        var room = _town.Hq;
        float back = -RoomBuilder.D / 2 + 0.1f;
        _player.PlaceAt(room.ToGlobal(new Vector3(1.3f, 0.1f, back + 1.3f)), room.GlobalBasis * Vector3.Forward);
        _player.Camera.Rotation = new Vector3(-0.2f, 0, 0);
        await Physics(10);
        Lift(_almanacPaper);
        await Save("-hands-almanac");
        PapersHome();

        // standing at the Board's terminal, the crosshair on its first menu line, then on its second
        await StandAtTerminal(1);
        await Save("-hands-terminal");
        await StandAtTerminal(2);
        await Save("-hands-terminal-2");

        // the frame by eye and hand (IW2, SB1): a jumper taken off the reel and punched on a waiting customer's pair,
        // the crosshair on the number their card names; then a step back with the wire held, the whole board in view
        if (SwitchRules.Pending(Sim.State).Count == 0 && Sim.State.Switch.Positions.FirstOrDefault(p => p.Jumper >= 0) is { } wired)
            SwitchRules.Pull(Sim.State, wired.CustomerId);   // everyone's wired by Act 1: unplug one so a line is waiting (pictures only)
        _switch.Sync();
        StandAtSwitchboard(1.0f);
        await Physics(8);
        if (SwitchRules.Pending(Sim.State).FirstOrDefault() is { } todo)
        {
            SwitchRules.FindPair(Sim.State, todo.CustomerId); _switch.Sync();
            await PressOnBoard("hook");
            await PressOnBoard(_switch.PairKey(todo.CustomerId));
            LookAtPoint(_switch.WorldPointFor($"port:{todo.AssignedPort}"));
            await Physics(4);
            await Save("-hands-switchboard");
            GD.Print($"HANDSHOT switchboard: holding={_switch.HandFull} says=\"{_switch.HoverText}\" pip=\"{_phoneView.Saying}\"");
            StandAtSwitchboard(2.3f);
            await Physics(8);
            LookAtPoint(_switch.GlobalPosition - _switch.GlobalBasis.Y * 0.1f);
            await Physics(4);
            await Save("-hands-switchboard-back");
            GD.Print($"HANDSHOT switchboard back: holding={_switch.HandFull}");
            _switch.EmptyHand();
        }
        await EveningShots(Save);
        await FrameShots(Save);
    }

    /// <summary>
    /// Landing a cable (SB2): the Eastgate main cable comes in (by decree, pictures only), its tail coiled under its chalk
    /// outline; the strip mounted and the tail in your hand; then landed and tested, its wet pairs red-tagged.
    /// </summary>
    private async Task FrameShots(Func<string, Task> save)
    {
        var s = Sim.State;
        if (_content.Cable("cable-eg") is not { } eg || SwitchRules.Stage(s, eg) is not null) { GD.Print("HANDSHOT frame: no cable left to land in this save"); return; }
        _switch.EmptyHand();
        s.ProjectsDone.Add(eg.Project!);
        _switch.Sync();
        StandAtSwitchboard(1.1f, -0.45f);
        await Physics(8);
        LookAtPoint(_switch.WorldPointFor("land:EG"));
        await Physics(4);
        await save("-frame-coiled");
        GD.Print($"HANDSHOT frame coiled: says=\"{_switch.HoverText}\"");
        SwitchRules.LandStep(s, _content, eg.Id); _switch.Sync();
        await PressOnBoard("tail:EG");
        LookAtPoint(_switch.WorldPointFor("land:EG"));
        await Physics(4);
        await save("-frame-tail");
        GD.Print($"HANDSHOT frame tail: holding={_switch.HandFull} says=\"{_switch.HoverText}\"");
        await PressOnBoard("land:EG");
        SwitchRules.LandStep(s, _content, eg.Id); SwitchRules.TestPairs(s, _content, eg.Id); _switch.Sync();
        await Physics(2);
        LookAtPoint(_switch.WorldPointFor("pair:EG:5"));
        await Physics(4);
        await save("-frame-landed");
        GD.Print($"HANDSHOT frame landed: stage={SwitchRules.Stage(s, eg)} wet={string.Join(",", SwitchRules.WetPairs(s.Seed, eg))}");
    }

    /// <summary>
    /// The evening at the board (EV1): half past seven, callers lamped up, two put through with their cords in, a third
    /// ringing with a free cord in your hand and the crosshair on their flashing port; then a step back, the rack and its
    /// shelf of cords in view.
    /// </summary>
    private async Task EveningShots(Func<string, Task> save)
    {
        var s = Sim.State;
        if (EveningBoard.Who(s, _content) != Minder.You) { GD.Print("HANDSHOT evening: the board isn't answered by hand in this save"); return; }
        BoardRules.Home(s).LinesIn = Math.Max(4, BoardRules.Home(s).LinesIn);   // room for two calls and a cord in hand (pictures only)
        s.Evening = new EveningState();
        s.Minute = EveningBoard.Start - 1;
        EveningCall? waiting = null;
        while (s.Minute < EveningBoard.End)
        {
            Sim.AdvanceMinutes(1);
            int talking = EveningBoard.Tonight(s)!.Calls.Count(c => c.ThroughAt >= 0 && c.HungUpAt < 0);
            foreach (var hung in s.Evening.Cords.Keys.Where(l => EveningBoard.OnLine(s, l) is null).ToList()) EveningBoard.Pull(s, hung);
            waiting = EveningBoard.RingingNow(s).FirstOrDefault(c => SwitchRules.Pos(s, c.CustomerId) is { Jumper: >= 0 });
            if (talking >= 2 && waiting is not null && s.Minute >= EveningBoard.Start + 75) break;
            if (talking < 2 && waiting is not null && EveningBoard.FreeLine(s) is var free and >= 0) EveningBoard.Answer(s, free, waiting.CustomerId);
        }
        if (waiting is null) { GD.Print("HANDSHOT evening: nobody ringing"); return; }
        _switch.Sync();
        StandAtSwitchboard(1.0f);
        await Physics(8);
        await PressOnBoard($"cord:{EveningBoard.FreeLine(s)}");
        var port = SwitchRules.Pos(s, waiting.CustomerId)!.Jumper;
        LookAtPoint(_switch.WorldPointFor($"port:{port}"));
        await Physics(4);
        await save("-hands-evening");
        GD.Print($"HANDSHOT evening {Clock.Text(s)}: cords in={s.Evening.Cords.Count} ringing={EveningBoard.RingingNow(s).Count()} holding={_switch.HandFull} says=\"{_switch.HoverText}\"");
        StandAtSwitchboard(1.6f);
        await Physics(8);
        LookAtPoint(_switch.ToGlobal(_switch.RackAt + new Vector3(0.25f, -0.2f, 0)));   // the rack and its shelf of cords, the ports to the left
        await Physics(4);
        await save("-hands-evening-back");
        _switch.EmptyHand();
    }

    /// <summary>Stand <paramref name="back"/> metres in front of the switchboard, facing it, on the floor (the bot, checks and pictures).</summary>
    private void StandAtSwitchboard(float back = 1.0f, float across = 0f)
    {
        _player.PlaceAt(_switch.ToGlobal(new Vector3(across, -_switch.Position.Y + 0.01f, back)), -_switch.GlobalBasis.Z);
        _player.Camera.Transform = new Transform3D(Basis.Identity, new Vector3(0, 1.62f, 0));
    }

    /// <summary>Turn the crosshair onto a spot on the switchboard ("hook", "pair:MS:2", "port:5", "switch") and press E, as a player does.</summary>
    private async Task PressOnBoard(string key)
    {
        LookAtPoint(_switch.WorldPointFor(key));
        if (_clipBotOn) await Seconds(0.5f);   // in a clip, the film camera's eye catches up first, so the press is seen
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);   // the look ray finds the board
        await Frames(1);                                                                              // and the hand is aimed there
        foreach (bool down in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventAction { Action = "interact", Pressed = down });
            await Frames(2);
        }
    }

    /// <summary>Stand at the Board's terminal, just back from its table, with the crosshair on menu line <paramref name="line"/>.</summary>
    private async Task StandAtTerminal(int line)
    {
        _player.PlaceAt(_terminal.ToGlobal(new Vector3(0, 0.1f - TerminalRaise, 0.78f)), -_terminal.GlobalBasis.Z);   // on the floor, not the chests
        _player.Camera.Transform = new Transform3D(Basis.Identity, new Vector3(0, 1.62f, 0));
        await Physics(8);   // standing
        LookAtPoint(_boardScreen.GlobalPosition);
        await Physics(6);   // the look ray finds the terminal, and it logs you on
        await Frames(2);
        if (_board.ChoicePoint(line) is { } px) LookAtPoint(_boardScreen.WorldPoint(px));
        await Physics(4);
    }
}
