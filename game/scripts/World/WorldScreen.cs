using Godot;
using Telo.Game.UI;
using Telo.Sim.Content;

namespace Telo.Game.World;

/// <summary>
/// A screen that exists in the world: the UI is drawn onto the surface of an object (a handset, a notebook page,
/// the Board's terminal). There are no floating menus: if you can read it, it is somewhere (D51).
/// The crosshair is the hand (IW1): GameRoot aims the centre of the view at a fixed screen each frame (<see cref="CentreOn"/>,
/// <see cref="Aim"/>), the pointer is drawn on the glass where it lands, and E or a click presses what is under it
/// (<see cref="Press"/>). Paper is carried in your hands instead (<see cref="HeldPaper"/>). Only PIP's handset raised at the
/// pause is worked with the system mouse (<see cref="MouseHand"/>), the one exception.
/// </summary>
public partial class WorldScreen : Node3D
{
    public const int PxW = 1280, PxH = 800;

    public ModalView View { get; private set; } = null!;
    private SubViewport _vp = null!;
    private ScreenCursor _cursor = null!;
    private StandardMaterial3D _mat = null!;
    private MeshInstance3D? _backing;
    private float _w, _h;

    /// <summary>Worked with the system mouse (PIP's handset raised at the pause, the one exception). Otherwise the crosshair is the hand.</summary>
    public bool MouseHand { get; set; }
    /// <summary>Typed keys (and the wheel) go to this screen now: it is under the crosshair, in your hands, or the title is up.</summary>
    public bool Keys { get; set; }
    /// <summary>Esc goes back a page here (the title letter, the pause handset). Elsewhere Esc is the pause.</summary>
    public bool EscBack { get; set; }
    /// <summary>Where the crosshair is on the screen, in its pixels (null: it isn't on it).</summary>
    public Vector2? Aimed { get; private set; }
    private bool _down;
    public float WidthM => _w;
    /// <summary>How big the pointer is drawn on this screen (the Board's big letters want a big block).</summary>
    public float PointerScale { set => _cursor.PointerSize = value; }

    public static WorldScreen Create(ModalView view, float widthM, bool glows, bool onTop = false)
    {
        var s = new WorldScreen { View = view, _w = widthM, _h = widthM * PxH / PxW };
        s._vp = new SubViewport { Size = new Vector2I(PxW, PxH), RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Disable3D = true, HandleInputLocally = true, GuiDisableInput = false, TransparentBg = false };
        s.AddChild(s._vp);
        view.InWorld = true;
        s._vp.AddChild(view);
        s._cursor = new ScreenCursor();   // the pointer is drawn on the screen itself, on top of the view
        s._vp.AddChild(s._cursor);

        var tex = s._vp.GetTexture();
        var mat = new StandardMaterial3D { AlbedoTexture = tex, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
        // Unshaded keeps text crisp and readable in any light. (Later: paper that takes the room's lighting.)
        mat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        if (!glows) mat.AlbedoColor = new Color(0.9f, 0.88f, 0.84f);
        s._mat = mat;
        s.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(s._w, s._h) }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        s.OnTop = onTop;
        return s;
    }

    /// <summary>Drawn over everything: a thing in your hand is never behind a wall (PIP's phone, paper you are reading).</summary>
    public bool OnTop
    {
        get => _mat.NoDepthTest;
        set
        {
            _mat.NoDepthTest = value; _mat.RenderPriority = value ? 10 : 0;
            if (_backing?.MaterialOverride is StandardMaterial3D b) { b.NoDepthTest = value; b.RenderPriority = value ? 9 : 0; }
        }
    }

    /// <summary>A cover behind the page, <paramref name="border"/> metres wider all round (a notebook's boards, a handset's case),
    /// seen while it is in your hands. Hidden on the desk, where the prop's own model is.</summary>
    public void Backing(Color colour, float border)
    {
        var m = new StandardMaterial3D { AlbedoColor = colour, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        _backing = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(_w + border * 2, _h + border * 2) }, MaterialOverride = m,
            Position = new Vector3(0, 0, -0.002f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
        AddChild(_backing);
        OnTop = OnTop;
    }

    /// <summary>Show the cover (in your hands) or not (lying where it lives).</summary>
    public bool ShowBacking { set { if (_backing is not null) _backing.Visible = value; } }

    // ---- the crosshair as the hand (IW1) ---------------------------------------------------------------------------------
    /// <summary>
    /// Where the centre of the camera's view meets this screen, in the screen's pixels: null if it misses the screen, is
    /// behind it, or is further than <paramref name="reach"/> metres.
    /// </summary>
    public Vector2? CentreOn(Camera3D cam, float reach = float.MaxValue)
    {
        var origin = cam.GlobalPosition;
        var dir = -cam.GlobalBasis.Z.Normalized();
        var normal = GlobalBasis.Z.Normalized();
        float denom = dir.Dot(normal);
        if (denom > -1e-4f) return null;   // edge on, or from behind
        float t = (GlobalPosition - origin).Dot(normal) / denom;
        if (t < 0 || t > reach) return null;
        var px = PixelAt(origin + dir * t);
        return px.X >= 0 && px.X <= PxW && px.Y >= 0 && px.Y <= PxH ? px : null;
    }

    private Vector2 PixelAt(Vector3 world)
    {
        var local = GlobalTransform.AffineInverse() * world;
        var sx = GlobalBasis.X.Length(); var sy = GlobalBasis.Y.Length();   // a scaled screen (none today) still maps right
        return new Vector2((local.X * sx / _w + 0.5f) * PxW, (0.5f - local.Y * sy / _h) * PxH);
    }

    /// <summary>
    /// The crosshair is on this screen at <paramref name="px"/>, or has left it (null). The view hears the hand move (its
    /// lines light up under it) and the pointer is drawn there in the era's style (<see cref="ScreenCursor"/>).
    /// </summary>
    public void Aim(Vector2? px)
    {
        if (px is not { } at)
        {
            if (Aimed is null) return;
            if (_down) Press(false);
            Aimed = null;
            _vp.PushInput(new InputEventMouseMotion { Position = new Vector2(-50, -50), GlobalPosition = new Vector2(-50, -50) }, true);   // nothing hovered
            _cursor.Visible = false;
            MarkDirty();
            return;
        }
        if (Aimed is { } was && was.DistanceSquaredTo(at) < 0.25f && _cursor.Visible) return;
        var moved = Aimed is { } r ? at - r : Vector2.Zero;
        Aimed = at;
        _vp.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at, ButtonMask = _down ? MouseButtonMask.Left : 0, Relative = moved }, true);
        _cursor.Tier = View.Tier;
        _cursor.MoveTo(at, _vp.GuiGetHoveredControl());
        MarkDirty();
    }

    /// <summary>E or the left button, down or up, at the pointer: press what is under it (a line, a button, a slider).</summary>
    public void Press(bool down)
    {
        if (Aimed is not { } at || down == _down) return;
        _down = down;
        _vp.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = at, GlobalPosition = at,
            ButtonMask = down ? MouseButtonMask.Left : 0 }, true);
        MarkDirty();
    }

    /// <summary>How far in front of a camera this screen fills that share of its view.</summary>
    public float FitDistance(float fovDeg, float aspect, float fill)
    {
        float tan = Mathf.Tan(Mathf.DegToRad(fovDeg) / 2);
        return Mathf.Max(_h / 2 / tan, _w / 2 / (tan * aspect)) / fill;
    }

    // ---- one screen, several pages: a view shown over another, and the way back -------------------
    private readonly Stack<(ModalView View, InterfaceTier Tier)> _under = new();
    /// <summary>A view shown over another has closed and the one under it is back (it may be one nobody is using).</summary>
    public event Action? Uncovered;

    /// <summary>
    /// Show another view on this screen, over the one it has now. When that view closes (Esc, or its own way out), the one
    /// under it comes back as it was. PIP's handset uses this for the pause page and whatever the pause page opens.
    /// </summary>
    public void Push(ModalView view, InterfaceTier tier)
    {
        if (view == View) { view.Open(tier); return; }
        _under.Push((View, View.Tier));
        Host(view);
        Action? back = null;
        back = () =>
        {
            view.Closed -= back;
            if (View != view || _under.Count == 0) return;
            var (was, wasTier) = _under.Pop();
            Host(was);
            was.Show(wasTier);
            if (was.IsOpen) was.Rebuild();
            if (was.IsOpen && MouseHand) Input.MouseMode = Input.MouseModeEnum.Visible;   // still in use at the pause: the pointer stays free
            Uncovered?.Invoke();
        };
        view.Closed += back;
        view.Open(tier);
    }

    private void Host(ModalView view)
    {
        if (View.GetParent() == _vp) _vp.RemoveChild(View);
        view.GetParent()?.RemoveChild(view);
        view.InWorld = true;
        View = view;
        _vp.AddChild(view);
        _vp.MoveChild(_cursor, -1);   // the pointer stays on top
        MarkDirty();
    }

    /// <summary>Where a pixel of this screen is in the world (to turn the crosshair onto it: automated checks, the bot).</summary>
    public Vector3 WorldPoint(Vector2 px) => GlobalTransform * new Vector3((px.X / PxW - 0.5f) * _w, (0.5f - px.Y / PxH) * _h, 0);

    /// <summary>Where on the player's display a pixel of this screen currently appears.</summary>
    public Vector2 DisplayPointFor(Vector2 px, Camera3D cam) => cam.UnprojectPosition(WorldPoint(px));

    private bool _dirty = true;

    /// <summary>Schedule a single redraw of this screen's 2D SubViewport (idle/hidden screens render zero pixels per frame).</summary>
    public void MarkDirty()
    {
        _dirty = true;
        if (IsInsideTree() && IsVisibleInTree() && _vp.RenderTargetUpdateMode != SubViewport.UpdateMode.Always)
            _vp.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }

    public override void _Process(double delta)
    {
        if (!View.IsOpen && _cursor.Visible && Aimed is null) { _cursor.Visible = false; _dirty = true; }
        bool live = IsVisibleInTree() && (MouseHand || Aimed is not null);
        if (live)
        {
            if (_vp.RenderTargetUpdateMode != SubViewport.UpdateMode.Always) _vp.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
            _dirty = false;
        }
        else if (_dirty && IsVisibleInTree())
        {
            _vp.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            _dirty = false;
        }
        else if (_vp.RenderTargetUpdateMode == SubViewport.UpdateMode.Always)
        {
            _vp.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }
    }

    /// <summary>The screen a view is drawn on, if it is drawn in the world.</summary>
    public static WorldScreen? Of(ModalView view) => view.GetParent()?.GetParent() as WorldScreen;

    /// <summary>Draw the pointer at a pixel of this screen without touching the system mouse (screenshots).
    /// With <paramref name="onButton"/>, it goes to the middle of the first button that can be pressed instead.</summary>
    public void ShowPointer(Vector2 px, bool onButton = false)
    {
        if (onButton && FirstButton(View) is { } b) px = b.GetGlobalRect().GetCenter();
        _cursor.Tier = View.Tier;
        _cursor.MoveTo(px, onButton ? FirstButton(View) : null);
        MarkDirty();
    }

    private static BaseButton? FirstButton(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is BaseButton { Disabled: false, Visible: true } b) return b;
            if (FirstButton(c) is { } found) return found;
        }
        return null;
    }

    /// <summary>Hide the system pointer while it is over this screen (the screen draws its own), show it again off the edge.</summary>
    private void PointerOnScreen(bool on, Vector2 px)
    {
        if (on)
        {
            _cursor.Tier = View.Tier;
            _cursor.MoveTo(px, _vp.GuiGetHoveredControl());
        }
        else _cursor.Visible = false;
        var want = on ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
        if (Input.MouseMode != want && Input.MouseMode != Input.MouseModeEnum.Captured) Input.MouseMode = want;
    }

    public override void _Input(InputEvent e)
    {
        if (!View.IsOpen || !(Keys || MouseHand)) return;
        if (e.IsActionPressed("cancel"))
        {
            if (!(EscBack || MouseHand)) return;   // reading or at the terminal, Esc is the pause as anywhere else
            Telo.Game.Audio.Sfx.Play("ui.back"); if (!View.OnCancel()) View.Close(); GetViewport().SetInputAsHandled(); return;
        }
        if (e is InputEventKey { Pressed: true, Echo: false } key && View.OnKey(key)) { GetViewport().SetInputAsHandled(); return; }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel && !MouseHand
            && View.OnWheel(wheel.ButtonIndex == MouseButton.WheelDown ? 1 : -1)) { GetViewport().SetInputAsHandled(); return; }
        if (!MouseHand || e is not InputEventMouse m) return;
        var cam = GetViewport().GetCamera3D();
        if (cam is null) return;

        // Where does the cursor's ray meet the screen's surface?
        var origin = cam.ProjectRayOrigin(m.Position);
        var dir = cam.ProjectRayNormal(m.Position);
        var normal = GlobalBasis.Z.Normalized();
        float denom = dir.Dot(normal);
        if (Mathf.Abs(denom) < 1e-5f) return;
        float t = (GlobalPosition - origin).Dot(normal) / denom;
        if (t < 0) return;
        var local = GlobalTransform.AffineInverse() * (origin + dir * t);
        var px = new Vector2((local.X / _w + 0.5f) * PxW, (0.5f - local.Y / _h) * PxH);
        bool on = px.X >= 0 && px.X <= PxW && px.Y >= 0 && px.Y <= PxH;

        var copy = (InputEventMouse)m.Duplicate();
        copy.Position = px;
        copy.GlobalPosition = px;
        _vp.PushInput(copy, true);
        if (m is InputEventMouseMotion) PointerOnScreen(on, px);
        GetViewport().SetInputAsHandled();
    }
}
