using Godot;
using Telo.Sim.Content;

namespace Telo.Game.World.Verbs;

/// <summary>
/// Run (HO2): take the cable end off the drum (or the rods from the toolbox, to rod a conduit) and walk the route point to point;
/// the cable lays behind you, and holding E at each point clips it there (one click of the step). On a pole line the points
/// are the poles you planted; elsewhere marker stakes along the verge or the trench. Let go and the end slips back to the last
/// clip, where you pick it up again. Once the step is done a pole line's wire is pulled up to the crossarms.
/// </summary>
public partial class RunVerb : Verb
{
    public override StepKind Kind => StepKind.Run;
    public override bool Owns(string what) => what is "end" or "rods";

    private readonly Interactable _take, _clip;
    private readonly MeshInstance3D _trail;
    private readonly Dictionary<int, List<MeshInstance3D>> _laid = new();
    private readonly Dictionary<int, Node3D> _stakes = new();
    private Node3D? _clipMark;
    private int _step, _click;
    private bool _live;

    public RunVerb(VerbSite site) : base(site)
    {
        _take = VerbKit.Hot("TakeEnd", new Vector3(0.5f, 0.5f, 0.5f));
        _clip = VerbKit.Hot("Clip", new Vector3(0.6f, 0.7f, 0.6f));
        AddChild(_take); AddChild(_clip);
        _trail = VerbKit.Strand(VerbKit.Cable, 0.018f);
        AddChild(_trail);

        _take.Prompt = () => _click > 0 ? $"Pick up the {Thing} at the last clip"
            : WhyNot is { } why ? $"{Def.Name}: {why}"
            : Rods(_step) ? "Take the rods from the toolbox and push them into the conduit" : "Take the cable end off the drum";
        _take.CanUse = () => _live && !Holding && (_click > 0 || WhyNot is null);
        _take.OnUse = () => W.Hand.Take(Def.Id, Rods(_step) ? "rods" : "end", 0, VerbKit.End(Rods(_step)), VerbHand.OneHand);
        _take.DoneSound = () => "kit.pickup";

        _clip.Prompt = () => !Holding ? $"{StepDef(_step).Verb}: take the {Thing} first {Of}"
            : WhyNot is { } why ? $"{Def.Name}: {why}"
            : Rods(_step) ? $"Push the rods on to here {Of}" : $"Clip the cable here {Of}";
        _clip.CanUse = () => _live && Holding && WhyNot is null;
        _clip.HoldSeconds = () => _clip.CanUse() ? HoldNow : 0f;
        _clip.HoldSound = () => Rods(_step) ? "tool.thump" : "tool.cable";
        _clip.DoneSound = () => "tool.clip";
        _clip.OnHold = t =>
        {
            // the work shows on the thing (no bar, HO1): the clip slides home on the pole or the stake
            if (_clipMark is null) return;
            _clipMark.Position = Point(_click) + new Vector3(0, 0, 0.1f * (1 - t));
            foreach (var gi in _clipMark.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().Append(_clipMark as GeometryInstance3D).OfType<GeometryInstance3D>())
                gi.Transparency = 0.6f * (1 - t);
        };
        _clip.OnUse = () =>
        {
            bool last = _click + 1 >= StepDef(_step).Clicks;
            if (W.Done(Def, false) && last) W.Hand.Used();   // the end is tied off at the last clip
        };
    }

    private bool Holding => W.Hand.Holds(Def.Id, "end") || W.Hand.Holds(Def.Id, "rods");
    private bool Rods(int i) => !StepDef(i).Needs.Contains("cableDrum");
    private string Thing => Rods(_step) ? "rods" : "cable end";

    /// <summary>A pole stands at route point k (planted by the project's carry step).</summary>
    private bool PoleAt(int k) => Site.PoleLine && k < Site.RoutePoles;

    /// <summary>Clip k of any run step: on the pole at hand height, else on its stake.</summary>
    private Vector3 Point(int k) => Site.RouteAt(k) + new Vector3(0, PoleAt(k) ? 2.0f : 0.86f, PoleAt(k) ? 0.16f : 0.04f);

    /// <summary>Where a finished pole line's wire is: the crossarm on a pole, the hook on a stake (the drop down to the lane).</summary>
    private Vector3 Top(int k) => PoleAt(k) ? Site.RouteAt(k) + new Vector3(0, 5.72f, 0) : Point(k);

    /// <summary>Where the run starts: the model's pole on a pole line, else the model's first point for the stage (the cabinet's foot).</summary>
    private Vector3 Start(int step) =>
        Site.PoleLine ? Site.PoleFoot + new Vector3(0, 2.0f, 0.16f)
        : Site.View.ModelPoint(Site.View.StageOf(step)) ?? new Vector3(0, 0.5f, Site.View.Front + 0.05f);

    public override void Sync(int step, int click, bool live)
    {
        _step = step; _click = live ? click : 0; _live = live;
        for (int j = 0; j < Def.Steps.Count; j++)
        {
            if (StepDef(j).Kind != StepKind.Run) continue;
            int clicks = StepDef(j).Clicks;
            int laid = j < step ? clicks : j == step ? click : 0;
            bool up = j < step && Site.PoleLine && !Rods(j);   // a finished pole run: the wire pulled up to the crossarms
            if (!_laid.TryGetValue(j, out var strands))
            {
                strands = Enumerable.Range(0, clicks).Select(_ => VerbKit.Strand(Rods(j) ? VerbKit.Rod : VerbKit.Cable, Rods(j) ? 0.012f : 0.018f)).ToList();
                foreach (var st in strands) AddChild(st);
                _laid[j] = strands;
            }
            for (int k = 0; k < clicks; k++)
            {
                var strand = strands[k];
                if (k >= laid) { strand.Visible = false; continue; }
                var a = k == 0 ? Start(j) : Point(k - 1);
                var b = Point(k);
                if (up) { a = k == 0 ? Site.PoleFoot + new Vector3(0, 5.72f, 0) : Top(k - 1); b = Top(k); }
                VerbKit.Stretch(strand, a, b);
            }
            // a finished rodding run leaves nothing to see but the conduit; the cable pulled through it does
            if (j < step && Rods(j)) foreach (var st in strands) st.Visible = false;
            // marker stakes where there's no pole: out from the moment this run starts
            for (int k = 0; k < clicks; k++)
            {
                if (PoleAt(k)) continue;
                if (!_stakes.TryGetValue(k, out var stake))
                {
                    stake = VerbKit.Stake();
                    stake.Position = Site.RouteAt(k);
                    AddChild(stake);
                    _stakes[k] = stake;
                }
                if (j <= step) stake.Visible = true;
            }
        }
        foreach (var (k, stake) in _stakes)
            if (!Def.Steps.Select((st, i) => (st, i)).Any(x => x.st.Kind == StepKind.Run && x.i <= step && k < x.st.Clicks)) stake.Visible = false;

        _take.Position = _click == 0 ? Start(step) : Point(_click - 1);
        _clip.Position = Point(_click);
        VerbKit.Live(_take, live && !Holding);
        VerbKit.Live(_clip, live);
        // the next clip shows where it goes: a bright clip on the pole or the stake
        _clipMark ??= MakeClipMark();
        _clipMark.Position = Point(_click);
        _clipMark.Visible = live;
        if (!live) _trail.Visible = false;
    }

    private Node3D MakeClipMark()
    {
        var mark = new LowPoly().Box(Vector3.Zero, new Vector3(0.07f, 0.05f, 0.05f), VerbKit.Mark).Instance("ClipMark");
        VerbKit.Ghost(mark, true);
        AddChild(mark);
        return mark;
    }

    public override Interactable? Next() => !_live ? null : Holding ? _clip : _take;

    public override void Tick(double delta)
    {
        // the cable pays out behind you, from the last clip to your hand
        bool holding = _live && Holding;
        _trail.Visible = holding;
        if (holding)
        {
            if (_trail.MaterialOverride is StandardMaterial3D m) m.AlbedoColor = Rods(_step) ? VerbKit.Rod : VerbKit.Cable;
            VerbKit.Stretch(_trail, _click == 0 ? Start(_step) : Point(_click - 1), Site.HandHere);
        }
        bool takeOn = _live && !holding;
        if ((_take.CollisionLayer != 0) != takeOn) VerbKit.Live(_take, takeOn);
    }
}
