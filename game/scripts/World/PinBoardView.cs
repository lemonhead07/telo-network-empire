using Godot;
using Telo.Game.Audio;
using Telo.Sim.Net;
using Telo.Sim.World;

namespace Telo.Game.World;

/// <summary>
/// Interactive cork Pin Board in Halden's Planning Room (DC4, DATA_CENTRE_DESIGN.md §3).
/// Mounted directly on <c>dc.pinboard</c> and worked standing under the crosshair (D51, zero floating UI):
/// - Real brass Core pin + site pins (steady green = dual-homed, blinking amber = single-homed, dark red = offline/cut).
/// - Real 3D strings by link kind (brown copper, white dashed microwave, yellow fibre, blue ocean, pencil-grey planned, dark red cut).
/// - Glowing warm fairy-light bulbs threaded along every Lit string AND around the cork frame when the Big Switch is thrown!
/// - Click a string reel on the shelf -> click Pin A -> click Pin B to plan a new ring string and print a work order on the clip rail.
/// </summary>
public partial class PinBoardView : Node3D
{
    private readonly Node3D _dynamic = new() { Name = "PinBoardDynamic" };
    private readonly StandardMaterial3D _pinBrass, _pinGreen, _pinAmber, _pinRed;
    private readonly StandardMaterial3D _strCopper, _strMicrowave, _strFibre, _strOcean, _strPlanned, _strCut;
    private readonly StandardMaterial3D _bulbLit, _bulbOff, _bulbChase;

    private GameState? _state;
    private Telo.Sim.Content.ContentDb? _content;
    private Action<string>? _say;
    private Action? _onChanged;

    private LinkKind _selectedKind = LinkKind.Fibre;
    private string? _pendingFromPin;
    private double _clock;

    public PinBoardView()
    {
        Name = "InteractivePinBoard";
        _pinBrass = Glow(new Color(0.95f, 0.78f, 0.28f), 1.4f);
        _pinGreen = Glow(new Color(0.22f, 0.96f, 0.36f), 2.4f);
        _pinAmber = Glow(new Color(1.00f, 0.68f, 0.14f), 2.2f);
        _pinRed   = Glow(new Color(0.96f, 0.18f, 0.14f), 2.2f);

        _strCopper    = Mat(new Color(0.56f, 0.32f, 0.16f));
        _strMicrowave = Mat(new Color(0.94f, 0.94f, 0.92f));
        _strFibre     = Mat(new Color(0.98f, 0.84f, 0.14f));
        _strOcean     = Mat(new Color(0.18f, 0.48f, 0.96f));
        _strPlanned   = Mat(new Color(0.56f, 0.58f, 0.60f));
        _strCut       = Glow(new Color(0.88f, 0.12f, 0.10f), 1.2f);

        _bulbLit   = Glow(new Color(1.00f, 0.90f, 0.45f), 3.2f);
        _bulbChase = Glow(new Color(1.00f, 0.82f, 0.30f), 4.0f);
        _bulbOff   = new StandardMaterial3D { AlbedoColor = new Color(0.26f, 0.25f, 0.22f), Roughness = 0.7f };

        // Load real dc.pinboard model and hide its static placeholder strings & pins so our live ones take over cleanly
        var board = Props.Make("dc.pinboard");
        foreach (var part in Props.Parts(board, "string")) part.Visible = false;
        foreach (var part in Props.Parts(board, "pin-")) part.Visible = false;
        AddChild(board);

        // 4 clickable string reels on the shelf below the board (matching dc_pinboard's shelf reels)
        var reels = new (LinkKind Kind, string Label, float X)[]
        {
            (LinkKind.Copper,    "Brown Copper reel (60 subs)",    -0.90f),
            (LinkKind.Microwave, "White Microwave reel (140 subs)",-0.65f),
            (LinkKind.Fibre,     "Yellow Fibre reel (400 subs)",   -0.40f),
            (LinkKind.Ocean,     "Blue Ocean reel (600 subs)",     -0.15f),
        };
        foreach (var (kind, label, x) in reels)
        {
            var k = kind;
            var spot = Spot($"Reel-{k}", new Vector3(x, -0.81f, 0.09f), new Vector3(0.18f, 0.14f, 0.16f));
            spot.Prompt = () => _selectedKind == k ? $"Selected: {label}" : $"Take {label}";
            spot.OnUse = () => { _selectedKind = k; _pendingFromPin = null; Sfx.Play("tool.clip", spot.GlobalPosition); _say?.Invoke($"Selected {label}. Click two pins to plan a link."); Rebuild(); };
            AddChild(spot);
        }

        // Big Red Switch on the right of the board (throw when all pins are dual-homed!)
        var bigSwitch = Spot("BigSwitchSpot", new Vector3(1.40f, -0.28f, 0.09f), new Vector3(0.22f, 0.32f, 0.18f));
        bigSwitch.Prompt = () => _state is null ? ""
            : _state.Topology.BigSwitchThrown ? "THE BIG SWITCH: ALL FAIRY LIGHTS LIT!"
            : TopologyRules.AllDualHomed(_state) ? "THROW THE BIG SWITCH — every pin is dual-homed and lit!"
            : "The Big Switch (needs every site dual-homed on at least two lit strings first)";
        bigSwitch.OnUse = () =>
        {
            if (_state is null) return;
            if (!TopologyRules.AllDualHomed(_state))
            {
                _say?.Invoke("Not yet — blinking amber pins are still single-homed. Run a second string to make a ring!");
                return;
            }
            _state.Topology.BigSwitchThrown = true;
            Sfx.Play("switch.throw", bigSwitch.GlobalPosition);
            _say?.Invoke("Every light on the board is on. For one night, nothing is broken.");
            Rebuild();
            _onChanged?.Invoke();
        };
        AddChild(bigSwitch);

        AddChild(_dynamic);
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        // Blink amber pins slowly so single-homed sites stand out without text (DATA_CENTRE_DESIGN §3)
        float pulse = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin((float)_clock * 3.6f));
        _pinAmber.EmissionEnergyMultiplier = 2.6f * pulse;
        float chase = 0.65f + 0.35f * (0.5f + 0.5f * Mathf.Sin((float)_clock * 6.0f));
        _bulbChase.EmissionEnergyMultiplier = 4.2f * chase;
    }

    public void Bind(GameState state, Action<string> say, Action onChanged, Telo.Sim.Content.ContentDb? content = null)
    {
        _state = state;
        _content = content;
        _say = say;
        _onChanged = onChanged;
        TopologyRules.EnsureBoard(state);
        if (content is not null) TopologyRules.SyncFromNetPlan(state, content);
        Rebuild();
    }

    public void Rebuild()
    {
        foreach (var c in _dynamic.GetChildren()) { _dynamic.RemoveChild(c); c.QueueFree(); }
        if (_state is null) return;
        var topo = TopologyRules.EnsureBoard(_state);

        // Board status banner above the shelf (WALL2: live NetPlan subscriber & fault telemetry)
        int dual = topo.Pins.Count(p => p.Built && p.Id != TopologyRules.CorePinId && TopologyRules.IsDualHomed(_state, p.Id));
        int total = topo.Pins.Count(p => p.Built && p.Id != TopologyRules.CorePinId);
        int dark = TopologyRules.DarkPins(_state).Count;
        string netTag = "";
        if (_content is not null)
        {
            var (subs, cables, faults, _, _) = TopologyRules.SyncFromNetPlan(_state, _content);
            netTag = $"  ·  {subs} SUBS/{cables} CAB" + (faults > 0 ? $"  ·  {faults} FLT!" : "");
        }
        string summary = topo.BigSwitchThrown
            ? $"ALL PINS DUAL-HOMED · FAIRY LIGHTS LIT{netTag}"
            : $"REEL: {_selectedKind.ToString().ToUpperInvariant()}  ·  DUAL {dual}/{total}{(dark > 0 ? $"  ·  {dark} DOWN!" : "")}{netTag}";
        AddLabel(summary, new Vector3(0.32f, -0.82f, 0.14f), topo.BigSwitchThrown ? new Color(1f, 0.92f, 0.45f) : (dark > 0 ? new Color(1f, 0.35f, 0.3f) : new Color(0.95f, 0.95f, 0.90f)), 0.00125f);

        // 1. Draw every string + threaded glowing fairy-light bulbs
        foreach (var str in topo.Strings)
        {
            var a = topo.Pins.FirstOrDefault(p => p.Id == str.FromPin);
            var b = topo.Pins.FirstOrDefault(p => p.Id == str.ToPin);
            if (a is null || b is null) continue;
            var p0 = new Vector3(a.X, a.Y, 0.032f);
            var p1 = new Vector3(b.X, b.Y, 0.032f);
            var mat = str.Cut ? _strCut
                : str.Stage == StringStage.Planned ? _strPlanned
                : str.Kind switch
                {
                    LinkKind.Copper => _strCopper,
                    LinkKind.Microwave => _strMicrowave,
                    LinkKind.Fibre => _strFibre,
                    _ => _strOcean,
                };
            bool dashed = str.Kind == LinkKind.Microwave || str.Stage == StringStage.Planned;
            DrawString(p0, p1, mat, dashed);

            // Fairy-light bulbs threaded along every Built/Lit string (glowing when Lit & uncut, dark when Cut/Built!)
            if (str.Stage != StringStage.Planned)
            {
                bool glowing = str.Stage == StringStage.Lit && !str.Cut;
                const int bulbs = 5;
                for (int i = 1; i <= bulbs; i++)
                {
                    float t = i / (float)(bulbs + 1);
                    var bp = p0.Lerp(p1, t) + new Vector3(0, 0, 0.009f);
                    _dynamic.AddChild(new MeshInstance3D
                    {
                        Mesh = new SphereMesh { Radius = glowing ? 0.011f : 0.008f, Height = glowing ? 0.022f : 0.016f, RadialSegments = 6, Rings = 4 },
                        Position = bp,
                        MaterialOverride = glowing ? (topo.BigSwitchThrown ? _bulbChase : _bulbLit) : _bulbOff,
                        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    });
                }
            }

            // Clickable midpoint for Planned (build/approve) or Cut (splice!) strings
            if (str.Stage == StringStage.Planned || str.Cut)
            {
                var sRef = str;
                var mid = p0.Lerp(p1, 0.5f);
                var sp = Spot($"Str-{sRef.Id}", mid, new Vector3(0.14f, 0.10f, 0.08f));
                sp.Prompt = () => sRef.Cut
                    ? $"Splice cut {sRef.Kind} link {a.Name} ↔ {b.Name} ({sRef.CutReason})"
                    : $"Dispatch crew to build planned {sRef.Kind} link {a.Name} ↔ {b.Name}";
                sp.OnUse = () =>
                {
                    if (_state is null) return;
                    if (sRef.Cut)
                    {
                        TopologyRules.RepairCut(_state, sRef.Id);
                        Sfx.Play("tool.clip", sp.GlobalPosition);
                        _say?.Invoke($"Spliced {a.Name} ↔ {b.Name} back together — lights back on!");
                    }
                    else
                    {
                        TopologyRules.BuildString(_state, sRef.Id, autoLight: true);
                        Sfx.Play("work.done", sp.GlobalPosition);
                        _say?.Invoke($"Built & lit {sRef.Kind} link {a.Name} ↔ {b.Name}.");
                    }
                    Rebuild(); _onChanged?.Invoke();
                };
                _dynamic.AddChild(sp);
            }
        }

        // 2. Draw every site pin with live dual-homed / single-homed / offline status glow + nameplate
        foreach (var pin in topo.Pins.Where(p => p.Built))
        {
            bool isCore = pin.Id == TopologyRules.CorePinId;
            bool up = TopologyRules.IsReachable(_state, pin.Id);
            bool dualHomed = TopologyRules.IsDualHomed(_state, pin.Id);
            var pinMat = isCore ? _pinBrass : !up ? _pinRed : dualHomed ? _pinGreen : _pinAmber;
            float r = isCore ? 0.032f : 0.022f;

            var head = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = r, Height = r * 2f, RadialSegments = 8, Rings = 6 },
                Position = new Vector3(pin.X, pin.Y, 0.042f),
                MaterialOverride = pinMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            _dynamic.AddChild(head);

            string tag = isCore ? "HALDEN CORE" : !up ? $"{pin.Name} [DOWN]" : dualHomed ? pin.Name : $"{pin.Name} [1-HOME]";
            AddLabel(tag, new Vector3(pin.X, pin.Y + (isCore ? 0.068f : 0.055f), 0.048f),
                isCore ? new Color(1f, 0.88f, 0.38f) : !up ? new Color(1f, 0.25f, 0.22f) : dualHomed ? new Color(0.62f, 1f, 0.68f) : new Color(1f, 0.82f, 0.30f),
                0.00125f);

            var pRef = pin;
            var pSpot = Spot($"Pin-{pRef.Id}", new Vector3(pRef.X, pRef.Y, 0.045f), new Vector3(0.11f, 0.11f, 0.08f));
            pSpot.Prompt = () =>
            {
                if (_pendingFromPin is { } from)
                {
                    if (from == pRef.Id) return $"Cancel {_selectedKind} string from {pRef.Name}";
                    return $"Pin {_selectedKind} string to {pRef.Name} (prints work order on clip rail)";
                }
                string status = isCore ? "Core hub" : !up ? "OFFLINE (cut!)" : dualHomed ? "Dual-homed (resilient)" : "Single-homed (blinking — needs 2nd path)";
                return $"{pRef.Name} ({status}) — press E to start a {_selectedKind} string";
            };
            pSpot.OnUse = () =>
            {
                if (_state is null) return;
                if (_pendingFromPin is { } from)
                {
                    if (from == pRef.Id) { _pendingFromPin = null; return; }
                    var wo = TopologyRules.PlanString(_state, from, pRef.Id, _selectedKind);
                    _pendingFromPin = null;
                    if (wo is not null)
                    {
                        Sfx.Play("paper.page", pSpot.GlobalPosition);
                        _say?.Invoke($"Work order printed on clip rail: {wo.Title} (${wo.Cost}, {wo.Days}d).");
                        Rebuild(); _onChanged?.Invoke();
                    }
                    else _say?.Invoke("Cannot run that cable kind there (Farland requires Blue Ocean cable).");
                    return;
                }
                _pendingFromPin = pRef.Id;
                Sfx.Play("tool.clip", pSpot.GlobalPosition);
                _say?.Invoke($"String pinned at {pRef.Name} — click another site pin to plan a {_selectedKind} link.");
            };
            _dynamic.AddChild(pSpot);
        }

        // 3. When the Big Switch is thrown, light up the golden fairy-light border all around the cork frame!
        if (topo.BigSwitchThrown)
        {
            const float bw = 2.4f, bh = 1.5f;
            for (int i = 0; i <= 16; i++)
            {
                float x = -bw / 2 + i * bw / 16f;
                foreach (float y in new[] { bh / 2 + 0.06f, -bh / 2 - 0.06f })
                    AddBorderBulb(new Vector3(x, y, 0.025f));
            }
            for (int i = 1; i < 10; i++)
            {
                float y = -bh / 2 + i * bh / 10f;
                foreach (float x in new[] { -bw / 2 - 0.06f, bw / 2 + 0.06f })
                    AddBorderBulb(new Vector3(x, y, 0.025f));
            }
        }
    }

    private void AddBorderBulb(Vector3 pos) => _dynamic.AddChild(new MeshInstance3D
    {
        Mesh = new SphereMesh { Radius = 0.014f, Height = 0.028f, RadialSegments = 6, Rings = 4 },
        Position = pos, MaterialOverride = _bulbChase, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    });

    private void DrawString(Vector3 a, Vector3 b, Material mat, bool dashed)
    {
        var diff = b - a;
        float len = diff.Length();
        if (len < 0.005f) return;
        int parts = dashed ? Math.Max(3, (int)(len / 0.06f)) : 1;
        for (int i = 0; i < parts; i++)
        {
            if (dashed && i % 2 == 1) continue;
            var p0 = a.Lerp(b, i / (float)parts);
            var p1 = a.Lerp(b, (i + 1) / (float)parts);
            var d = p1 - p0;
            float l = d.Length();
            if (l < 0.002f) continue;
            var seg = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.0045f, BottomRadius = 0.0045f, Height = l, RadialSegments = 6 },
                MaterialOverride = mat,
                Position = (p0 + p1) * 0.5f,
            };
            var dir = d / l;
            var up = Mathf.Abs(dir.Y) > 0.98f ? Vector3.Right : Vector3.Up;
            var xAxis = up.Cross(dir).Normalized();
            var zAxis = xAxis.Cross(dir).Normalized();
            seg.Basis = new Basis(xAxis, dir, zAxis);
            _dynamic.AddChild(seg);
        }
    }

    private void AddLabel(string text, Vector3 pos, Color col, float px) => _dynamic.AddChild(new Label3D
    {
        Text = text, Position = pos, FontSize = 32, PixelSize = px, Modulate = col, OutlineSize = 5, OutlineModulate = Colors.Black,
    });

    private static Interactable Spot(string name, Vector3 pos, Vector3 size)
    {
        var i = new Interactable { Name = name, Position = pos, CollisionLayer = 2, CollisionMask = 0 };
        i.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        return i;
    }

    private static StandardMaterial3D Glow(Color c, float energy) => new()
    {
        AlbedoColor = c, EmissionEnabled = true, Emission = c, EmissionEnergyMultiplier = energy,
    };

    private static StandardMaterial3D Mat(Color c) => new()
    {
        AlbedoColor = c, Roughness = 0.55f,
    };
}
