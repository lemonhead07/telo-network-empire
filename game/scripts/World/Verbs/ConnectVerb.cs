using Godot;
using Telo.Sim.Build;
using Telo.Sim.Content;

namespace Telo.Game.World.Verbs;

/// <summary>
/// Connect (HO2): each pair's end goes on its terminal by its tag. Take the next end from the bundle (its tag says "PAIR 2"),
/// look along the strip and hold E on terminal 2. In a hurry (R, on any terminal) it goes on at once, in half the time, and
/// sometimes on the wrong one: the sim decides, nothing says so, and the wire is drawn where it really went, so a careful eye
/// can spot it before the project's test step finds it and sends you back to that one end.
/// </summary>
public partial class ConnectVerb : Verb
{
    public override StepKind Kind => StepKind.Connect;
    public override bool Owns(string what) => what == "pair";

    private const int MinTerminals = 4;
    private const float Pitch = 0.08f;
    private readonly List<Interactable> _terms = new();
    private readonly List<MeshInstance3D> _leads = new();
    private Interactable? _bundle;
    private Vector3 _strip;
    private int _step;
    private bool _live;

    public ConnectVerb(VerbSite site) : base(site) { }

    private int Terminals => Math.Max(MinTerminals, Def.Steps.Where(x => x.Kind == StepKind.Connect).Select(x => x.Clicks).DefaultIfEmpty(1).Max());
    private int Pair => ProjectRules.PairTag(S, Def);
    private bool HoldingPair => W.Hand.Holds(Def.Id, "pair");
    private Vector3 TermAt(int n) => _strip + new Vector3((n - 1 - (Terminals - 1) / 2f) * Pitch, 0, 0.03f);
    private Vector3 BundleAt => _strip + new Vector3(-(Terminals / 2f) * Pitch - 0.14f, -0.14f, 0.05f);

    /// <summary>The strip, its tags, the bundle and the hot spots: built the first time the site is laid out (inside the tree).</summary>
    private void Build(int step)
    {
        int connect = Enumerable.Range(0, Def.Steps.Count).First(i => Def.Steps[i].Kind == StepKind.Connect);
        _strip = (Site.View.ModelPoint(Site.View.StageOf(connect)) ?? new Vector3(0, 1.0f, Site.View.Front)) + new Vector3(0, 0.12f, 0.05f);
        float w = Terminals * Pitch + 0.06f;
        var lp = new LowPoly().Box(_strip, new Vector3(w, 0.12f, 0.02f), VerbKit.Grey)
            .Box(BundleAt, new Vector3(0.06f, 0.1f, 0.05f), VerbKit.Cable);   // the cable's sheath, ends fanned out of it
        for (int n = 1; n <= Terminals; n++) lp.Cylinder(TermAt(n) + new Vector3(0, 0.01f, -0.02f), 0.012f, 0.012f, 0.03f, 6, VerbKit.Brass);
        AddChild(lp.Instance("TerminalStrip"));
        for (int n = 1; n <= Terminals; n++)
        {
            var tag = VerbKit.Tag(n.ToString(), 0.0011f);
            tag.Position = TermAt(n) + new Vector3(0, -0.04f, 0.0f);
            AddChild(tag);
            int k = n;
            var hot = VerbKit.Hot($"Terminal{n}", new Vector3(Pitch * 0.95f, 0.1f, 0.08f));
            hot.Position = TermAt(n);
            hot.Prompt = () => !HoldingPair ? $"Terminal {k}" + (Taken(k) ? ": a pair is on it" : "")
                : W.Hand.Tag != k ? $"Terminal {k} is for pair {k}; pair {W.Hand.Tag} goes on {W.Hand.Tag}"
                : WhyNot is { } why ? $"{Def.Name}: {why}" : $"Put pair {k} on terminal {k}";
            hot.CanUse = () => _live && HoldingPair && W.Hand.Tag == k && WhyNot is null;
            hot.HoldSeconds = () => hot.CanUse() ? HoldNow : 0f;
            hot.HoldSound = () => "tool.screw";
            hot.DoneSound = () => "tool.clip";
            // the work shows on the thing (no bar, HO1): the pair's wire reaches across to its terminal as you screw it down
            hot.OnHold = t =>
            {
                var lead = _leads[k - 1];
                if (t <= 0) { Sync(_step, Click, _live); return; }
                VerbKit.Stretch(lead, BundleAt + new Vector3(0, 0.04f, 0.02f), (BundleAt + new Vector3(0, 0.04f, 0.02f)).Lerp(TermAt(k) + new Vector3(0, 0.012f, 0.012f), t));
            };
            hot.OnUse = () => { if (W.Done(Def, false)) W.Hand.Used(); };
            // the chaos option: on it goes, near enough, in half the time (the rules decide where it really went)
            hot.AltPrompt = () => _live && HoldingPair && WhyNot is null && ProjectRules.CanHurry(S, Def) ? "In a hurry: on it goes, near enough (half the time)" : null;
            hot.OnAlt = () => { if (W.Done(Def, true)) W.Hand.Used(); };
            AddChild(hot);
            _terms.Add(hot);
            var lead = VerbKit.Strand(n % 2 == 0 ? new Color(0.25f, 0.35f, 0.7f) : new Color(0.85f, 0.8f, 0.7f), 0.005f);
            AddChild(lead);
            _leads.Add(lead);
        }
        _bundle = VerbKit.Hot("Bundle", new Vector3(0.16f, 0.16f, 0.12f));
        _bundle.Position = BundleAt;
        _bundle.Prompt = () => HoldingPair ? $"Pair {W.Hand.Tag} is in your hand: it goes on terminal {W.Hand.Tag}"
            : WhyNot is { } why ? $"{Def.Name}: {why}" : $"Take the end of pair {Pair} {Of}";
        _bundle.CanUse = () => _live && !HoldingPair && WhyNot is null;
        _bundle.OnUse = () => W.Hand.Take(Def.Id, "pair", Pair, PairEnd(Pair), VerbHand.OneHand);
        AddChild(_bundle);
    }

    /// <summary>The pairs on terminals now, and which terminal each went on (a crossed one on its neighbour's).</summary>
    private Dictionary<int, int> OnTerminals()
    {
        var on = new Dictionary<int, int>();
        var prog = ProjectRules.ProgressOf(S, Def.Id);
        bool built = ProjectRules.Done(S, Def.Id);
        for (int j = 0; j < Def.Steps.Count; j++)
        {
            if (Def.Steps[j].Kind != StepKind.Connect) continue;
            int clicks = Def.Steps[j].Clicks;
            bool done = built || j < prog.Step;
            int n = done ? clicks : j == prog.Step ? (ProjectRules.Revisiting(S, Def) ? clicks : prog.Click) : 0;
            for (int p = 1; p <= n; p++)
            {
                if (j == prog.Step && ProjectRules.Revisiting(S, Def) && p == prog.CrossedPair) continue;   // pulled off, to go on right
                bool crossed = !built && prog.Crossed == j && prog.CrossedPair == p;
                on[p] = crossed ? p % Terminals + 1 : p;
            }
        }
        return on;
    }

    private bool Taken(int terminal) => OnTerminals().ContainsValue(terminal);

    public override void Sync(int step, int click, bool live)
    {
        _step = step; _live = live;
        bool started = ProjectRules.Started(S, Def.Id) || ProjectRules.Done(S, Def.Id);
        int first = Enumerable.Range(0, Def.Steps.Count).First(i => Def.Steps[i].Kind == StepKind.Connect);
        if (_bundle is null)
        {
            if (!started || step < first) return;   // nothing to see until the wiring starts
            Build(step);
        }
        var on = OnTerminals();
        for (int n = 1; n <= Terminals; n++)
        {
            var lead = _leads[n - 1];
            if (on.TryGetValue(n, out int t)) VerbKit.Stretch(lead, BundleAt + new Vector3(0, 0.04f, 0.02f), TermAt(t) + new Vector3(0, 0.012f, 0.012f));
            else lead.Visible = false;
            VerbKit.Live(_terms[n - 1], live);
        }
        VerbKit.Live(_bundle!, live);
    }

    public override Interactable? Next() => !_live || _bundle is null ? null : HoldingPair ? _terms[Math.Clamp(W.Hand.Tag, 1, _terms.Count) - 1] : _bundle;

    /// <summary>A pair's end in your hand, its paper tag on it.</summary>
    private static Node3D PairEnd(int pair)
    {
        var end = VerbKit.End(false);
        var tag = new LowPoly().Box(new Vector3(0.035f, 0.08f, 0), new Vector3(0.05f, 0.03f, 0.002f), VerbKit.Paper).Instance("Tag");
        end.AddChild(tag);
        var text = VerbKit.Tag($"PAIR {pair}", 0.0006f);
        text.Position = new Vector3(0.035f, 0.08f, 0.0015f);
        end.AddChild(text);
        return end;
    }
}
