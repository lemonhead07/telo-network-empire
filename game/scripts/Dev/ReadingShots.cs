using Godot;
using Telo.Sim.Net;

namespace Telo.Game;

/// <summary>
/// --shots=readings (FIT1), best with --from=act4: x-reading-frame (the test set in hand on a loaded pair at the frame, its
/// needle on the loop's ohms and the meter's words on PIP's phone), x-reading-gain (a pair-gained line), x-reading-tags (the
/// cables' tags where they come up through the shelf) and x-reading-pit (a loaded cable's coil pit by the road).
/// </summary>
public partial class GameRoot
{
    private async Task ReadingShots(string path, Camera3D cam)
    {
        cam.Current = false; _player.Camera.Current = true;
        _holdClock = true;
        var s = Sim.State;
        async Task Save(string suffix, string what)
        {
            await Frames(10);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", suffix + ".png"));
            GD.Print($"READSHOT {suffix}: {what}");
        }
        // the frame's pairs with a reading, most on the line first
        var lines = s.Switch.Positions.Select(p => SwitchRules.Who(s, p)).Where(x => x is not null)
            .Select(x => (Who: x!, R: LineReadings.For(s, _content, x)))
            .Where(x => x.R is not null).Select(x => (x.Who, R: x.R!)).ToList();
        int Busy(LineReading r) => (r.Coil ? 4 : 0) + (r.PairGain ? 2 : 0) + (r.BridgeTap ? 1 : 0) + (r.Wet ? 1 : 0);
        WatchPits();
        StandAtSwitchboard(0.75f);
        await Physics(8);
        await PressOnBoard("testset");
        foreach (var (suffix, pick) in new[] { ("-reading-frame", lines.OrderByDescending(l => l.R.Coil).ThenByDescending(l => Busy(l.R)).FirstOrDefault()),
                                               ("-reading-gain", lines.FirstOrDefault(l => l.R.PairGain)) })
        {
            if (pick.Who is null || SwitchRules.PairOf(s, _content, pick.Who) is not { } at) { GD.Print($"READSHOT {suffix}: no such line on the frame"); continue; }
            var spot = _switch.WorldPointFor($"pair:{at.Cable.Code}:{at.Pair}");
            StandAtSwitchboard(0.55f, _switch.ToLocal(spot).X + 0.12f);   // in front of the pair, close enough to read the needle
            await Physics(6);
            LookAtPoint(spot);
            for (int i = 0; i < 40; i++) await Frames(1);   // the needle swings over
            await Save(suffix, $"{pick.Who.Name}: {LineReadings.Words(pick.R)}");
        }
        _switch.EmptyHand();
        if (_content.Cables.LastOrDefault(k => SwitchRules.Stage(s, k) is not null) is { } shown)
        {
            StandAtSwitchboard(0.45f, _switch.ToLocal(_switch.WorldPointFor($"pair:{shown.Code}:{Math.Min(10, shown.Pairs)}")).X);
            await Physics(6);
            LookAtPoint(_switch.WorldPointFor($"pair:{shown.Code}:{Math.Min(10, shown.Pairs)}") + _switch.GlobalBasis.Y * -0.45f);
            await Physics(4);
            await Save("-reading-tags", string.Join(" | ", _content.Cables.Where(k => SwitchRules.Stage(s, k) is not null).Select(LineReadings.Tag)));
        }
        foreach (var (id, pit) in _pits)
        {
            if (!pit.Visible) { GD.Print($"READSHOT -reading-pit: the {id} pit isn't in service"); continue; }
            _player.PlaceAt(pit.ToGlobal(new Vector3(-1.4f, 0.3f, 1.6f)), pit.GlobalPosition - pit.ToGlobal(new Vector3(-1.4f, 0.3f, 1.6f)));
            _player.Camera.Transform = new Transform3D(Basis.Identity, new Vector3(0, 1.62f, 0));
            await Physics(12);
            LookAtPoint(pit.ToGlobal(new Vector3(0.15f, 0.25f, 0)));
            await Physics(4);
            await Save("-reading-pit", PitPrompt(_content.Cable(id)!));
            break;
        }
    }
}
