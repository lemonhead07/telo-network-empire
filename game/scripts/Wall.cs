using Godot;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Tree;

namespace Telo.Game;

/// <summary>
/// The memory wall in your room (TREE1, <c>docs/THE_WALL.md</c> §3): the tech tree as Nez's notes on a cork board opposite
/// the desk. Look at a card and PIP's phone says what it needs and costs; E on a page's card takes it off the wall and reads
/// it in your hands (G beside the wall pins it back).
/// </summary>
public partial class GameRoot
{
    private MemoryWall _wall = null!;
    private WallPageView _wallPage = null!;
    private HeldPaper _wallPaper = null!;

    /// <summary>On the south wall between the camp bed and the door, facing the desk.</summary>
    private void BuildWall(Node3D room)
    {
        _wall = new MemoryWall { Position = new Vector3(-0.53f, 0.98f, RoomBuilder.D / 2 - 0.05f), RotationDegrees = new Vector3(0, 180, 0) };
        room.AddChild(_wall);
        _wall.Lay = () => TreeView.Lay(Sim.State, _content);
        _wall.Line = k => TreeView.Line(Sim.State, _content, k);
        _wall.CanRead = TreeView.Readable;
        _wall.Dreamt = id => _content.Dreams.Any(d => d.Card == id && Sim.State.Dreamt.Contains(d.Id));   // the pencil moon (DR1)
        _wall.MaxAct = () => Telo.Sim.Town.StoryGuideRules.RevealedMaxAct(Sim.State);   // PROG1: seal future acts beyond Act+1 in kraft envelopes
        _wall.Read = k =>
        {
            _wallPage.EntryId = k.Id;
            Lift(_wallPaper);
            if (_wallPage.IsOpen) _wallPage.Rebuild();   // already in your hands: now it's this one
            _wall.Sync();
        };

        // the page you take off the wall: one card's worth of paper, kept behind the cork while every card is in its slot
        _wallPage = new WallPageView { Sim = Sim };
        var home = new Interactable { Name = "WallPageHome", CollisionLayer = 0, CollisionMask = 0, Position = new Vector3(0, MemoryWall.H / 2, 0.006f) };
        _wall.AddChild(home);
        var screen = WorldScreen.Create(_wallPage, 0.3f, glows: false);
        screen.RotationDegrees = new Vector3(0, 180, 0);   // face into the wall, out of sight
        home.AddChild(screen);
        _wallPage.Show(InterfaceTier.Paper);
        _wallPaper = Paper(home, screen, "the card", () => InterfaceTier.Paper, new Color(0.95f, 0.93f, 0.85f), 0.012f, fill: 0.44f);
        _wall.Away = () => _wallPaper.At != HeldPaper.Where.Home ? _wallPage.EntryId : null;
        _wall.Sync();
    }
}
