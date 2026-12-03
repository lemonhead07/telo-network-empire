using Godot;
using Telo.Game.World;
using Telo.Sim.Town;
using Telo.Sim.Tree;

namespace Telo.Game;

/// <summary>
/// --shots=wall (TREE1): the memory wall in your room, from the player's own eyes. Run it at a new game and with --from=act2
/// and --from=act5 to see it fill in:
///   xvfb-run -a godot --path game -- --shot=/abs/dir/x.png --shots=wall [--from=act2]
/// saves x-wall (the whole board from the middle of the room), x-wall-left and x-wall-right (close on each half), x-wall-aim
/// (the crosshair on the open project's card, PIP's phone saying what it needs) and x-wall-page (a page's card off the wall,
/// read in your hands). Prints a WALLSHOT line for each, with the counts of cards done, open, ahead and foreseen.
/// </summary>
public partial class GameRoot
{
    private async Task WallShots(string path)
    {
        _player.Camera.Current = true;
        _holdClock = true;
        _dayClock = DayLengthSeconds * (10.5f - 6f) * 60f / SleepRules.Bedtime;   // mid-morning, the room's lamps on
        var wall = TreeView.Lay(Sim.State, _content);
        string counts = string.Join(" ", Enum.GetValues<CardState>().Select(st => $"{st.ToString().ToLowerInvariant()}={wall.Cards.Count(k => k.State == st)}"));
        async Task Save(string suffix)
        {
            await Frames(10);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", suffix + ".png"));
            GD.Print($"WALLSHOT {suffix}: act={Sim.State.ActIndex} {counts} phone=\"{_player.Focus?.Prompt() ?? ""}\" reading={Reading?.Label ?? "nothing"}");
        }
        var room = _town.Hq;
        PapersHome();
        _wall.Sync();
        // the middle of the room, looking at the board
        Vector3 centre = _wall.ToGlobal(new Vector3(0, MemoryWall.H / 2, 0));
        _player.PlaceAt(room.ToGlobal(new Vector3(-0.53f, 0.1f, 0.1f)), room.GlobalBasis * Vector3.Back);
        await Physics(10);
        LookAtPoint(centre);
        await Save("-wall");
        foreach (var (side, x) in new[] { ("-wall-left", -0.6f), ("-wall-right", 0.6f) })
        {
            var at = _wall.ToGlobal(new Vector3(x, MemoryWall.H * 0.55f, 0));
            _player.PlaceAt(room.ToGlobal(new Vector3(-0.53f - x, 0.1f, 1.25f)), room.GlobalBasis * Vector3.Back);
            await Physics(10);
            LookAtPoint(at);
            await Save(side);
        }
        // the crosshair on the open build (or the first open card), then a page's card read in your hands
        var open = wall.Cards.FirstOrDefault(k => k.State == CardState.Open && k.Kind == CardKind.Project)
                   ?? wall.Cards.FirstOrDefault(k => k.State == CardState.Open && k.Kind != CardKind.Act);
        if (open is not null && _wall.CardAt(open.Id) is { } spot)
        {
            _player.PlaceAt(room.ToGlobal(new Vector3(-0.53f, 0.1f, 1.2f)), room.GlobalBasis * Vector3.Back);
            await Physics(10);
            LookAtPoint(spot);
            await Physics(5);
            await Save("-wall-aim");
        }
        var page = wall.Cards.LastOrDefault(k => k.Kind == CardKind.Page && TreeView.Readable(k) && k.State != CardState.Foreseen)
                   ?? wall.Cards.First(k => k.Kind == CardKind.Page && TreeView.Readable(k));
        if (_wall.CardAt(page.Id) is { } pageAt)
        {
            LookAtPoint(pageAt);
            await Physics(5);
            _wall.Read?.Invoke(page);
            await Save("-wall-page");
        }
        PapersHome();
    }
}
