using Godot;
using Telo.Game.UI;
using Telo.Sim.Net;

namespace Telo.Game.World;

/// <summary>
/// The line plan (MAP1, D70, <c>docs/THE_WALL.md</c>): an A0 sheet pinned to the wall above the desk, beside the line rack and
/// the frame, drawing your network as it is (the sim lays it out, <see cref="NetPlan"/>; <see cref="LinePlanView"/> draws it).
/// Read from standing (D51): look at a mark and PIP's phone says whose line it is and since when. A reported fault gets a red
/// pin. Pivot: the sheet's centre, its face toward +Z.
/// </summary>
public partial class LinePlan : Node3D
{
    public const float W = 1.19f, H = 0.84f;
    /// <summary>How near the crosshair must fall to a mark to name it, in metres on the sheet.</summary>
    private const float Reach = 0.045f;

    public Func<PlanSheet>? Lay { get; set; }
    public Func<PlanNode, string> Line { get; set; } = n => n.Label;
    public Func<string> Asof { get; set; } = () => "";

    private static readonly Color PaperC = new(0.95f, 0.93f, 0.86f), PinRed = new(0.82f, 0.08f, 0.06f), Steel = new(0.7f, 0.7f, 0.72f);

    private SubViewport _vp = null!;
    private LinePlanView _view = null!;
    private readonly Node3D _pins = new() { Name = "Pins" };
    private PlanSheet? _sheet;
    private string _shown = "";
    private double _since;

    public Interactable Hot { get; private set; } = null!;

    public LinePlan()
    {
        Name = "LinePlan";
        // the sheet itself and the four pins at its corners (the picture is drawn on top, below)
        var look = new LowPoly().Box(new Vector3(0, 0, 0.0015f), new Vector3(W + 0.01f, H + 0.01f, 0.003f), PaperC);
        foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            look.Box(new Vector3(sx * (W / 2 - 0.02f), sy * (H / 2 - 0.02f), 0.006f), new Vector3(0.014f, 0.014f, 0.006f), new Color(0.72f, 0.6f, 0.3f));
        AddChild(Props.Make("room.line-plan", () => look.Instance("room.line-plan")));
        AddChild(_pins);
    }

    public override void _Ready()
    {
        _vp = new SubViewport { Name = "Paper", Size = new Vector2I(LinePlanView.PxW, LinePlanView.PxH), TransparentBg = false,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Disable3D = true };
        AddChild(_vp);
        _view = new LinePlanView();
        _vp.AddChild(_view);
        var face = new MeshInstance3D
        {
            Name = "Drawing", Position = new Vector3(0, 0, 0.0034f),
            Mesh = new QuadMesh { Size = new Vector2(W, H) },
            MaterialOverride = new StandardMaterial3D { AlbedoTexture = _vp.GetTexture(), Roughness = 0.95f, TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear },
        };
        AddChild(face);

        // read from standing: the whole sheet is one hot spot, and the crosshair's point on it picks the mark
        Hot = new Interactable { Name = "LinePlanHot", Position = new Vector3(0, 0, 0.006f), CollisionLayer = 2, CollisionMask = 0 };
        Hot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(W, H, 0.01f) } });
        Hot.Prompt = Aimed;
        Hot.CanUse = () => false;
        AddChild(Hot);
        Sync();
    }

    public override void _Process(double delta)
    {
        _since += delta;
        if (_since < 0.5) return;   // twice a second: lines change when a house is wired or a project built
        _since = 0;
        Sync();
    }

    /// <summary>Redraw the paper when anything on it changed (where marks sit never moves, only what is drawn and how).</summary>
    public void Sync()
    {
        if (Lay is null || _vp is null) return;
        _sheet = Lay();
        string sig = Asof() + "|" + string.Join(";", _sheet.Nodes.Select(n => $"{n.Id}:{(int)n.Ink}:{n.Label}:{n.Fault}:{n.Notes?.Count}"))
                     + "|" + string.Join(";", _sheet.Links.Select(l => $"{l.From}>{l.To}:{(int)l.Ink}"));
        if (sig == _shown) return;
        _shown = sig;
        _view.Sheet = _sheet;
        _view.Asof = Asof();
        _view.QueueRedraw();
        _vp.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        foreach (var p in _pins.GetChildren()) p.QueueFree();
        foreach (var n in _sheet.Pins)
        {
            // a red map pin pushed in beside the mark, its head standing off the paper
            var pin = new LowPoly()
                .Cylinder(Vector3.Zero, 0.0012f, 0.0012f, 0.018f, 6, Steel)
                .Gem(new Vector3(0, 0.022f, 0), 0.0075f, 0.006f, 0.006f, 8, PinRed)
                .Instance("piece.red-pin");
            pin.Position = OnSheet(n.X, n.Y) + new Vector3(0.012f, 0.012f, 0.004f);
            pin.RotationDegrees = new Vector3(80, 0, -12);
            _pins.AddChild(pin);
        }
    }

    /// <summary>A mark's place (the plan's fractions) in this node's space, at the scale the paper is drawn at now.</summary>
    public Vector3 OnSheet(double x, double y)
    {
        var p = _view?.PaperAt(x, y) ?? new Vector2((float)x, (float)y);
        return new Vector3((p.X - 0.5f) * W, (0.5f - p.Y) * H, 0.004f);
    }

    /// <summary>The mark nearest the crosshair, for automated checks.</summary>
    public PlanNode? Under(Camera3D cam)
    {
        if (_sheet is null) return null;
        var plane = new Plane(GlobalBasis.Z.Normalized(), GlobalPosition);
        if (plane.IntersectsRay(cam.GlobalPosition, -cam.GlobalBasis.Z) is not { } hit) return null;
        var l = ToLocal(hit);
        float pu = l.X / W + 0.5f, pv = 0.5f - l.Y / H;
        if (pu < 0 || pu > 1 || pv < 0 || pv > 1) return null;
        var at = _view.PlanAt(new Vector2(pu, pv));
        float u = at.X, v = at.Y, k = _view.PaperAt(1, 1).X - _view.PaperAt(0, 0).X;   // marks drawn larger are easier to hit
        PlanNode? best = null; float bestD = Reach;
        foreach (var n in _sheet.Nodes)
        {
            // a cable is its whole row; anything else its mark (a home's label sits off it, so its glyph and label both count)
            float dx = n.Kind == PlanKind.Cable ? Mathf.Max(0, Mathf.Max((float)n.X - u, u - (float)n.X2)) : u - (float)n.X;
            float dy = v - (float)n.Y;
            float d = new Vector2(dx * W, dy * H).Length() * k + (n.Kind == PlanKind.Cable ? 0.012f : 0);   // a mark on the row wins over the row
            if (d < bestD) { best = n; bestD = d; }
        }
        return best;
    }

    private string Aimed()
    {
        var cam = GetViewport()?.GetCamera3D();
        if (cam is null) return "";
        return Under(cam) is { } n ? Line(n) : "The line plan: everything you've built, as built. Look at a line to see whose it is.";
    }
}
