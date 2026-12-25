using Godot;
using Telo.Sim.Content;
using Telo.Sim.Town;

namespace Telo.Game.World.Verbs;

/// <summary>
/// Carry (HO2): pick the part up where it was left, walk it to its outline, set it down. A pole step carries the van's pole
/// to its hole (the first is the model's own pole, the rest stand along the route) and planting it puts the next pole on the
/// van's rack; any other carry picks the part up by the crates (two hands, you walk slower) and sets it in the model's ghost.
/// </summary>
public partial class CarryVerb : Verb
{
    public override StepKind Kind => StepKind.Carry;
    public override bool Owns(string what) => what == "part";

    private readonly Interactable _setDown, _pickUp;
    private readonly Dictionary<(int Step, int Spot), Node3D> _poles = new();
    private Node3D? _part;
    private int _step;
    private bool _live;

    public CarryVerb(VerbSite site) : base(site)
    {
        _setDown = VerbKit.Hot("SetDown", new Vector3(0.9f, 2.0f, 0.9f));
        _pickUp = VerbKit.Hot("PickUp", new Vector3(0.9f, 0.9f, 0.9f));
        AddChild(_setDown); AddChild(_pickUp);

        _setDown.Prompt = () =>
        {
            var st = StepDef(_step);
            if (PoleStep(_step))
                return !HoldingPole ? $"{st.Verb}: bring a pole from the van {Of}" : WhyNot is { } why ? $"{Def.Name}: {why}" : $"Set the pole in its hole {Of}";
            return !W.Hand.Holds(Def.Id, "part") ? $"{st.Verb}: it's by the crates" : WhyNot is { } w ? $"{Def.Name}: {w}" : $"{st.Verb}: set it down in its place";
        };
        _setDown.CanUse = () => _live && (PoleStep(_step) ? HoldingPole : W.Hand.Holds(Def.Id, "part")) && WhyNot is null;
        _setDown.HoldSeconds = () => _setDown.CanUse() ? HoldNow : 0f;
        _setDown.StartSound = () => PoleStep(_step) ? "kit.drum" : "kit.crate";
        _setDown.HoldSound = () => PoleStep(_step) ? "tool.dig" : "work.tick";
        _setDown.DoneSound = () => PoleStep(_step) ? "tool.hammer" : "kit.crate";
        _setDown.OnHold = SettingDown;
        _setDown.OnUse = () =>
        {
            bool pole = PoleStep(_step);
            if (!W.Done(Def, false)) return;
            if (pole) W.StowPole(); else W.Hand.Used();
        };

        _pickUp.Prompt = () => $"{StepDef(_step).Verb}: pick it up (two hands: you walk slower)";
        _pickUp.CanUse = () => _live && W.Hand.Empty;
        _pickUp.OnUse = () => W.Hand.Take(Def.Id, "part", 0, PartMesh(0.7f), VerbHand.BothHands, twoHanded: true);
    }

    /// <summary>The work shows on the thing (no bar, HO1): the pole sinks into its hole and stands solid; a part's ghost turns solid.</summary>
    private void SettingDown(float t)
    {
        if (!_live) return;
        int click = Click;
        if (PoleStep(_step) && click > 0 && _poles.TryGetValue((_step, click), out var pole))
        {
            pole.Position = Spot(click) + new Vector3(0, 0.5f * (1 - t), 0);
            foreach (var gi in pole.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().Append(pole as GeometryInstance3D).OfType<GeometryInstance3D>())
                gi.Transparency = 0.6f * (1 - t);
        }
        else Site.View.FadeStage(Site.View.StageOf(_step), t);
    }

    private bool PoleStep(int i) => i >= 0 && i < Def.Steps.Count && Def.Steps[i].Kind == StepKind.Carry && Def.Steps[i].Needs.Contains("pole");
    private bool HoldingPole => W.Holding() == Tools.Pole || W.KitEverywhere();

    /// <summary>Where spot k of a pole step is: the model's own pole first, then along the route.</summary>
    private Vector3 Spot(int k) => k == 0 ? Site.PoleFoot : Site.RouteAt(k - 1);

    public override void Sync(int step, int click, bool live)
    {
        _step = step; _live = live;
        // the poles a pole step plants along the route (the model shows its own): standing once planted, a ghost in the hole you're on
        for (int j = 0; j < Def.Steps.Count; j++)
        {
            if (!PoleStep(j)) continue;
            for (int k = 1; k < Def.Steps[j].Clicks; k++)
            {
                if (!_poles.TryGetValue((j, k), out var pole))
                {
                    pole = VerbKit.Pole();
                    pole.Position = Spot(k);
                    AddChild(pole);
                    _poles[(j, k)] = pole;
                }
                bool planted = j < step || j == step && k < click;
                bool ghost = !planted && j == step && k == click && live;
                pole.Visible = planted || ghost;
                VerbKit.Ghost(pole, ghost);
            }
        }
        bool poleNow = live && PoleStep(step);
        bool partNow = live && !PoleStep(step);
        // where it goes: the hole, or the model's ghost of this stage
        if (poleNow) _setDown.Position = Spot(click) + new Vector3(0, 1.0f, 0);
        else if (partNow) _setDown.Position = Destination(step);
        VerbKit.Live(_setDown, poleNow || partNow);
        // the part, by the crates, until it's in your hands
        bool lying = partNow && !W.Hand.Holds(Def.Id, "part");
        if (partNow && _part is null)
        {
            _part = PartMesh(1f);
            AddChild(_part);
        }
        if (_part is not null)
        {
            _part.Position = Lying;
            _part.Visible = lying;
        }
        _pickUp.Position = Lying + new Vector3(0, 0.4f, 0);
        VerbKit.Live(_pickUp, lying);
    }

    public override Interactable? Next()
    {
        if (!_live) return null;
        if (PoleStep(_step)) return HoldingPole ? _setDown : W.Pole();
        return W.Hand.Holds(Def.Id, "part") ? _setDown : _pickUp;
    }

    public override void Tick(double delta)
    {
        // the part goes back by the crates the moment it leaves your hands
        if (_part is not null && _live && !PoleStep(_step))
        {
            bool lying = !W.Hand.Holds(Def.Id, "part");
            if (_part.Visible != lying) { _part.Visible = lying; VerbKit.Live(_pickUp, lying); }
        }
    }

    private Vector3 Lying => Site.View.CrateAt + new Vector3(0.2f, 0, 1.1f);

    private Vector3 Destination(int step)
    {
        var b = Site.View.StageBounds(Site.View.StageOf(step));
        return b is { } box ? box.GetCenter() with { Y = Mathf.Clamp(box.GetCenter().Y, 0.5f, 1.2f) } : new Vector3(0, 0.8f, Site.View.Front - 0.3f);
    }

    /// <summary>The part, wrapped for the road: a box the size of what it becomes (a cabinet, a terminal), with the Yard's docket.</summary>
    private Node3D PartMesh(float scale)
    {
        var b = Site.View.StageBounds(Site.View.StageOf(_step));
        var size = b is { } box ? new Vector3(Mathf.Clamp(box.Size.X, 0.3f, 1.1f), Mathf.Clamp(box.Size.Y, 0.3f, 1.2f), Mathf.Clamp(box.Size.Z, 0.25f, 0.6f)) : new Vector3(0.6f, 0.6f, 0.4f);
        size *= scale;
        if (Props.HasModel("piece.wrapped-part"))
        {
            var parcel = Props.Make("piece.wrapped-part");
            parcel.Scale = size;
            return parcel;
        }
        var card = new Color(0.66f, 0.52f, 0.34f);
        var lp = new LowPoly().Box(new Vector3(0, size.Y / 2, 0), size, card)
            .Box(new Vector3(0, size.Y * 0.62f, size.Z / 2 + 0.003f), new Vector3(size.X * 0.4f, size.Y * 0.18f, 0.005f), VerbKit.Paper)
            .Box(new Vector3(0, size.Y / 2, 0), new Vector3(size.X + 0.01f, 0.05f, size.Z + 0.01f), card * 0.75f);   // the strapping
        return lp.Instance("Part");
    }
}
