using Godot;
using Telo.Game.Player;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Net;

namespace Telo.Game;

/// <summary>
/// One eye, one hand (IW1, D51): screens under the crosshair and paper in your hands. Nothing here leans the camera in or
/// stops your feet; you stop using a thing by looking or walking away.
///   Fixed screens (the Board's terminal, the title letter) are worked where they stand: each frame the centre of the view
///   is aimed at them, the pointer is drawn on the glass where it lands, E or the left button presses the line under it,
///   and typed number keys go to the screen you are looking at.
///   Paper (the company notebook, PIP's Almanac handset, the early-access card) is picked up with E and read in your hands
///   while you walk (<see cref="HeldPaper"/>): the wheel turns pages, number keys choose, G puts it down.
/// Only the pause (Esc, PIP's handset raised) stops the world and frees the mouse: the one exception.
/// </summary>
public partial class GameRoot
{
    private readonly List<HeldPaper> _papers = new();
    private HeldPaper _notebookPaper = null!, _almanacPaper = null!;
    private HeldPaper? _cardPaper;
    /// <summary>Seconds since the crosshair left the Board's terminal: after a few, you have walked away and it logs you off.</summary>
    private float _boardAway;
    /// <summary>The Board's terminal is under the crosshair: its screen gets the number keys and the clicks.</summary>
    private bool _atTerminal;
    public const float BoardReach = 2.6f, BoardLogOff = 3f;

    /// <summary>The paper in your hands, if any.</summary>
    private HeldPaper? Reading => _papers.FirstOrDefault(p => p.Held);
    /// <summary>Busy with something in the room: reading, at the Board's terminal, at the switchboard (the clock at home doesn't race then).</summary>
    private bool Busy => Reading is not null || _board.IsOpen || _switch.InUse;
    /// <summary>The screen that has the pointer on it now (the title letter, the Board), for presses.</summary>
    private WorldScreen? Pointed => _frontDoor ? _titleScreen : _atTerminal && _boardScreen.Aimed is not null ? _boardScreen : null;

    /// <summary>Make a page that lives on <paramref name="prop"/> one you pick up: E on the prop lifts it.</summary>
    private HeldPaper Paper(Interactable prop, WorldScreen screen, string label, Func<InterfaceTier> tier, Color cover, float border, float fill = 0.42f)
    {
        screen.Backing(cover, border);
        var paper = new HeldPaper(prop, screen, label, tier) { Fill = fill, Lift = Lift };
        _papers.Add(paper);
        return paper;
    }

    /// <summary>Pick it up: whatever is in your hands is put down first (paper back where it lives if you're by it, kit at your feet).</summary>
    private void Lift(HeldPaper paper)
    {
        if (_van.Driven) return;
        if (Reading is { } other && other != paper) PutDownPaper(other);
        if (_cargo.Held is not null) _cargo.Drop();
        _switch.EmptyHand();   // the probe or a jumper goes back on the shelf
        _verbHand.LetGo();     // a project's cable end, part or pair (HO2)
        paper.PickUp(_player.Camera);
    }

    private void PutDownPaper(HeldPaper paper)
    {
        var feet = _player.GlobalTransform;
        feet.Origin += _player.Forward * 0.7f;
        paper.PutDown(feet, _town.Root);
    }

    /// <summary>A sleep or a load: every page is back where it lives.</summary>
    private void PapersHome() { foreach (var p in _papers) p.GoHome(); }

    /// <summary>Each frame: aim the crosshair at the screen it is on, log off the Board once you have walked away, and say who gets typed keys.</summary>
    private void UpdateHands(float delta)
    {
        var cam = _player.Camera;
        if (_frontDoor && _titleScreen is not null)
        {
            _titleScreen.Aim(_titleScreen.CentreOn(cam));
            _hud.SetCrosshair(_titleScreen.Aimed is null);
            return;
        }
        bool free = _player.Active && !_deviceUp;
        _switch.Aim(cam, free && _player.Focus == _switch.Use, _player.GlobalPosition);   // the switchboard by eye and hand (IW2)
        _atTerminal = free && _terminal.Visible && _player.Focus == _terminalUse;
        if (_atTerminal)
        {
            if (!_board.IsOpen) { _board.Open(InterfaceTier.Terminal); if (BoardService.NewFiles(Sim.State).Count > 0) _pip.Once("files"); }
            _boardAway = 0;
            _boardScreen.Aim(_boardScreen.CentreOn(cam, BoardReach));
        }
        else
        {
            _boardScreen.Aim(null);
            if (_board.IsOpen && (_boardAway += delta) > BoardLogOff) _board.Close();   // walked off: logged off, back to its first page next time
        }
        _boardScreen.Keys = _atTerminal;
        foreach (var p in _papers)
        {
            p.Screen.Keys = p.Held && !_atTerminal && _player.Active;   // keys go to the screen you look at, else the page in your hands (not while driving)
        }
        _hud.SetCrosshair(free && !_van.Driven && _boardScreen.Aimed is null);   // on a screen, its own pointer is the crosshair
    }

    // ---- ui.highlight (IW1, Q3a): the thing the crosshair is on glows faintly; the phone says what it is and what E does ----
    private Interactable? _lit;
    private readonly List<GeometryInstance3D> _litMeshes = new();
    private static readonly StandardMaterial3D Glow = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new Color(1f, 0.9f, 0.6f, 0.16f),
    };

    /// <summary>Glow on the meshes of what the crosshair is on (not the person in the street, not a thing that says nothing).</summary>
    private void Highlight(Interactable? on)
    {
        if (on is not null && (on.CollisionLayer & FirstPersonController.LookLayer) != 0) on = null;
        if (on is not null && on.Prompt().Length == 0) on = null;
        if (on == _lit) return;
        foreach (var m in _litMeshes) if (IsInstanceValid(m)) m.MaterialOverlay = null;
        _litMeshes.Clear();
        _lit = on;
        if (on is null) return;
        void Walk(Node n, int depth)
        {
            if (_litMeshes.Count >= 24 || depth > 4) return;
            foreach (var c in n.GetChildren())
            {
                if (c is WorldScreen or Interactable) continue;   // a page shows itself; a part with its own focus glows on its own
                if (c is MeshInstance3D g && g.Visible && g.MaterialOverlay is null) { g.MaterialOverlay = Glow; _litMeshes.Add(g); }
                Walk(c, depth + 1);
            }
        }
        Walk(on, 0);
    }

    /// <summary>Turn the player (body and head) so the crosshair is on a point in the world. For the title's start and automated checks.</summary>
    private void LookAtPoint(Vector3 p)
    {
        _player.FaceTowards(p - _player.GlobalPosition);
        var up = _player.Up;
        var v = p - (_player.GlobalPosition + up * _player.Camera.Position.Y);
        float vertical = v.Dot(up), horiz = (v - up * vertical).Length();
        _player.Camera.Rotation = new Vector3(Mathf.Clamp(Mathf.Atan2(vertical, horiz), -1.4f, 1.4f), 0, 0);
    }

    /// <summary>E or the left button with the pointer on a screen presses the line under it (down and up, so a slider can be dragged).</summary>
    public override void _Input(InputEvent e)
    {
        if (NightInput(e)) return;   // asleep, a key wakes you and the mouse only turns your head in a dream (TheNight.cs)
        if (Pointed is not { } screen || screen.Aimed is null) return;
        if (e.IsActionPressed("interact")) { screen.Press(true); GetViewport().SetInputAsHandled(); }
        else if (e.IsActionReleased("interact")) { screen.Press(false); GetViewport().SetInputAsHandled(); }
    }
}
