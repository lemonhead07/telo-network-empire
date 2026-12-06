using Godot;
using Telo.Game.Audio;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Town;

namespace Telo.Game.World;

/// <summary>
/// HO4, no jobs done at the door: a repair and a callback happen at the part of the line that's wrong, not by holding E on the
/// front door. **A repair:** lift their handset (dead), then follow the line out from the socket: each part (the socket, the
/// skirting cable, the junction box, the lead-in) has a mark to check it; the one at fault says so; redo it; listen again,
/// and the dial tone closes the fault. **A callback** (IN3): the job sheet named the spot, so its pale mark is the only one:
/// hold E there for the callback's minutes. The sim judges both (`RepairJob`, `JobSheets.CallBack`); this only shows them.
/// </summary>
public partial class InstallSite
{
    private sealed record CheckSpot(InstallStep Step, Interactable Hotspot, MeshInstance3D Ghost, StandardMaterial3D Mat);
    private readonly List<CheckSpot> _checks = new();
    private RepairJob? _repair;
    private string _faultText = "";
    private Action<InstallStep>? _check, _redo;
    private Action? _listen;
    private InstallStep? _redoHold;
    private float _redoT;
    /// <summary>A callback (IN3): the standard's point the sheet complained of, its minutes, and what doing it calls.</summary>
    private int? _callbackIndex;
    private int _callbackMinutes;
    private Action? _callback;

    private static readonly Color Unchecked = new(1f, 0.82f, 0.15f), Fine = new(0.45f, 0.85f, 0.45f), AtFault = new(0.95f, 0.3f, 0.2f);

    public bool Repairing => _repair is not null;
    public bool CallingBack => _callbackIndex is not null;
    /// <summary>The check mark on this part of the line (for automated checks), or null.</summary>
    public Interactable? CheckSpotFor(InstallStep step) => _checks.FirstOrDefault(c => c.Step == step)?.Hotspot;

    /// <summary>Called once from the constructor: a check mark on each part of the line, where a repairer would open it up.</summary>
    private void BuildChecks(IReadOnlyDictionary<InstallStep, Vector3> at)
    {
        foreach (var step in RepairJob.Line)
        {
            var mat = new StandardMaterial3D { AlbedoColor = Unchecked, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            var ghost = new MeshInstance3D { Position = at[step], Mesh = new SphereMesh { Radius = 0.06f, Height = 0.12f, RadialSegments = 8, Rings = 4 },
                MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(ghost);
            var hot = Hotspot(at[step], Vector3.One * 0.36f);
            var spot = new CheckSpot(step, hot, ghost, mat);
            hot.Prompt = () => CheckPrompt(spot);
            hot.CanUse = () => CheckReady(spot);
            hot.HoldSeconds = () => !CheckReady(spot) ? 0f : HoldFor(_repair!.Checked(step) ? RepairJob.RedoMinutes(step) : RepairJob.CheckMinutes);
            hot.OnUse = () =>
            {
                if (!CheckReady(spot)) return;
                if (_repair!.Checked(step)) _redo?.Invoke(step); else _check?.Invoke(step);
                SyncRepair();
            };
            hot.OnHold = t =>
            {
                _redoHold = t > 0 && _repair is { } r && r.Checked(step) ? step : null; _redoT = t;
                if (_redoHold is not null) PoseRedo(step, t); else ResetRedo(step);
            };
            hot.HoldSound = () => _repair is { } r && r.Checked(step) ? ToolFor(_spots.First(s => s.Step == step && !s.Twist)) : "work.tick";
            hot.DoneSound = () => _repair is { } r && r.Checked(step) ? "work.done" : step == _repair?.At ? "sw.test.bad" : "sw.test.ok";
            _checks.Add(spot);
        }
    }

    // ---- driven by GameRoot -----------------------------------------------------------------------
    /// <summary>A repair under way here: the handset first, then the line.</summary>
    public void BeginRepair(RepairJob job, string faultText, Action listen, Action<InstallStep> check, Action<InstallStep> redo, Func<Tools> onSite, Func<Tools, string> kitNames)
    {
        _repair = job; _faultText = faultText; _listen = listen; _check = check; _redo = redo; _onSite = onSite; _kitNames = kitNames; _testNote = "";
        SyncRepair();
    }

    public void EndRepair() { _repair = null; _testNote = ""; SyncRepair(); }

    /// <summary>A callback here (IN3): the one pale mark the sheet complained of.</summary>
    public void BeginCallback(string pointId, int minutes, Action done, Func<Tools> onSite, Func<Tools, string> kitNames)
    {
        _callbackIndex = InstallJob.StandardIndex(pointId); _callbackMinutes = minutes; _callback = done; _onSite = onSite; _kitNames = kitNames;
        Sync();
    }

    public void EndCallback()
    {
        if (_callbackIndex is { } i) _stdKept.Add(i);   // put right: it shows from now on
        _callbackIndex = null; _callback = null;
        Sync();
    }

    /// <summary>What their handset said (the sounds; the words are the handset's prompt).</summary>
    public void NoteListen(bool dialTone)
    {
        _testNote = dialTone ? "Dial tone. Clear as a bell." : _repair is { Heard: true } r && r.Redone ? "" : "Dead. Follow the line out from the socket.";
        if (dialTone) { SoundCue.PlayFor("line.dial", _phone, 1.4); Sfx.PlayAfter(1.5, "line.modem", _phone.GlobalPosition, db: -4); }
        else Sfx.Play("line.dead", _phone.GlobalPosition);
        Sfx.PlayAfter(dialTone ? 1.45 : 1.2, "line.hook", _phone.GlobalPosition);
        SyncRepair();
    }

    // ---- what each mark says and does ----------------------------------------------------------------
    private bool CheckReady(CheckSpot c) => _repair is { Heard: true, Fixed: false } r && (_onSite() & RepairJob.Needs) == RepairJob.Needs
        && (!r.Checked(c.Step) || (c.Step == r.At && !r.Redone));

    private string CheckPrompt(CheckSpot c)
    {
        if (_repair is not { } r) return "";
        var title = Telo.Sim.Core.Words.Mid(InstallJob.Def(c.Step).Title);
        if (!r.Heard) return $"The {title}. Listen at their handset first: is the line dead?";
        if ((_onSite() & RepairJob.Needs) != RepairJob.Needs) return $"Check the {title}: you need {_kitNames(RepairJob.Needs & ~_onSite())} here (from the van)";
        if (!r.Checked(c.Step)) return $"Check the {title}: open it up and meter it ({RepairJob.CheckMinutes} min)";
        if (c.Step != r.At) return r.WasRedone(c.Step) ? $"The {title}: redone, and it was fine before" : $"The {title}: fine";
        if (!r.Redone) return $"Here: {_faultText}. Redo the {title} ({RepairJob.RedoMinutes(c.Step)} min)";
        return $"The {title}: redone. Listen at their handset";
    }

    private string? RepairPhonePrompt() => _repair is not { } r ? null
        : r.Fixed ? "Dial tone. The line's mended"
        : !r.Heard ? $"Lift {Telo.Sim.Town.PeopleRules.Whose(r.CustomerName)} handset and listen"
        : r.Redone ? "Lift the handset and listen for dial tone"
        : _testNote.Length > 0 ? _testNote : "Dead. Follow the line out from the socket";

    /// <summary>The handset in a repair: before the line is followed, and after the part is redone.</summary>
    private bool RepairPhoneReady() => _repair is { Fixed: false } r && (!r.Heard || r.Redone);

    private void SyncRepair()
    {
        foreach (var c in _checks)
        {
            bool on = _repair is { Heard: true, Fixed: false } && !DevNoMarks;
            c.Ghost.Visible = on && !(_repair!.Redone && c.Step == _repair.At) && _redoHold != c.Step;
            c.Mat.AlbedoColor = _repair is { } r && r.Checked(c.Step) ? (c.Step == r.At ? AtFault : Fine) : Unchecked;
            c.Hotspot.CollisionLayer = _repair is { Fixed: false } ? 2u : 0u;
        }
        if (_repair is not null) _phone.CollisionLayer = 2u;
        else if (_job is null) _phone.CollisionLayer = 0u;
    }

    /// <summary>The part being redone comes off and goes back on as you hold (no bar: HO1).</summary>
    private void PoseRedo(InstallStep step, float t)
    {
        float e = t < 0.5f ? t * 2 : 2 - t * 2;   // out, then back home
        foreach (var piece in _pieces.Where(p => p.Step == step))
            foreach (var child in piece.Node.GetChildren().OfType<Node3D>())
                if (_square.TryGetValue(child, out var square))
                    child.Transform = new Transform3D(square.Basis, square.Origin + new Vector3(0, 0.08f * e, 0.04f * e));
        foreach (var c in _checks.Where(c => c.Step == step)) c.Ghost.Visible = false;
    }

    private void ResetRedo(InstallStep step)
    {
        foreach (var piece in _pieces.Where(p => p.Step == step))
            foreach (var child in piece.Node.GetChildren().OfType<Node3D>())
                if (_square.TryGetValue(child, out var square)) child.Transform = _crooked.Contains(step) ? child.Transform : square;
        SyncRepair();
    }

    /// <summary>The marks breathe; the part at fault pulses once it's found.</summary>
    private void ProcessRepair()
    {
        if (_repair is not { } r) return;
        foreach (var c in _checks)
            c.Ghost.Scale = Vector3.One * (r.Checked(c.Step) && c.Step == r.At ? 1.2f + 0.35f * (float)Math.Sin(_t * 7) : r.Checked(c.Step) ? 0.8f : 0.9f + 0.1f * (float)Math.Sin(_t * 2.5 + (int)c.Step));
    }
}
