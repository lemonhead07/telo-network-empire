using Godot;
using Telo.Game.World;
using Telo.Sim.Core;
using Telo.Sim.Net;

namespace Telo.Game;

/// <summary>
/// The line plan in your room (MAP1, <c>docs/THE_WALL.md</c>): your network as built, on an A0 sheet pinned above the desk,
/// between the line rack and the Board's terminal. Look at a mark and PIP's phone says whose line it is and since when.
/// </summary>
public partial class GameRoot
{
    private LinePlan _plan = null!;

    private void BuildLinePlan(Node3D room)
    {
        // flat on the north wall's face, over the desk; the title letter's cork board covers it until the game begins
        _plan = new LinePlan { Position = new Vector3(1.3f, 1.6f, -RoomBuilder.D / 2 + 0.052f) };
        _plan.Lay = () => NetPlan.Lay(Sim.State, _content);
        _plan.Line = n => NetPlan.Line(Sim.State, _content, n);
        _plan.Asof = () => $"as at {new GameDate(Sim.State.Day)}";
        room.AddChild(_plan);
    }
}
