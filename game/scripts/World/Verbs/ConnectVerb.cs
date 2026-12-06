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
    /// <summary>In a street box (HO3, THE_FRAME §6.5 B): the street's pairs cross to the main cable's free, dry ones.</summary>
    private ProjectRules.BoxPlan? _box;
    private readonly List<Interactable> _streets = new();

    public ConnectVerb(VerbSite site) : base(site) { }

    private int StreetPairs => Def.Steps.Where(x => x.Kind == StepKind.Connect).Select(x => x.Clicks).DefaultIfEmpty(1).Max();
    private int Terminals => _box?.Pairs ?? Math.Max(MinTerminals, StreetPairs);
    /// <summary>The terminal street pair k's end goes on: its own number, or in a box the exchange pair on the job card.</summary>
    private int Target(int k) => _box is { } b ? b.To[Math.Clamp(k, 1, b.To.Count) - 1] : k;
    private float StripPitch => _box is null ? Pitch : 0.062f;
    private Vector3 StreetAt(int k) => _strip + new Vector3((k - 1 - (StreetPairs - 1) / 2f) * StripPitch, -0.17f, 0.03f);
    private int Pair => W.PairTag(Def);
    private bool HoldingPair => W.Hand.Holds(Def.Id, "pair");
    private Vector3 TermAt(int n) => _strip + new Vector3((n - 1 - (Terminals - 1) / 2f) * StripPitch, 0, 0.03f);
    /// <summary>Where a pair's wire starts: the bundle, or in a box the street pair's own terminal.</summary>
    private Vector3 From(int k) => _box is null ? BundleAt + new Vector3(0, 0.04f, 0.02f) : StreetAt(k) + new Vector3(0, 0.012f, 0.012f);
    private Vector3 BundleAt => _strip + new Vector3(-(Terminals / 2f) * StripPitch - 0.14f, -0.14f, 0.05f);

    /// <summary>The strip, its tags, the bundle and the hot spots: built the first time the site is laid out (inside the tree).</summary>
    private void Build(int step)
    {
        int connect = Enumerable.Range(0, Def.Steps.Count).First(i => Def.Steps[i].Kind == StepKind.Connect);
        _strip = (Site.View.ModelPoint(Site.View.StageOf(connect)) ?? new Vector3(0, 1.0f, Site.View.Front)) + new Vector3(0, 0.12f, 0.05f);
        _box = ProjectRules.Box(S, Def);
        if (_box is not null) { BuildBox(); return; }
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
            hot.AltPrompt = () => _live && HoldingPair && WhyNot is null && W.CanHurry(Def) ? "In a hurry: on it goes, near enough (half the time)" : null;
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

    /// <summary>
    /// A street box (HO3): the exchange side's strip (the main cable's pairs, numbered) above, the street side's below. Some
    /// exchange pairs already carry jumpers away to other streets, a wet one wears a red tag, and the job card in the clip says
    /// where each street pair goes: take the jumper at street pair k and screw it down on the exchange pair the card names.
    /// </summary>
    private void BuildBox()
    {
        var box = _box!;
        float w = Terminals * StripPitch + 0.06f, sw = StreetPairs * StripPitch + 0.06f;
        var lp = new LowPoly().Box(_strip, new Vector3(w, 0.11f, 0.02f), VerbKit.Grey)
            .Box(_strip + new Vector3(0, -0.17f, 0), new Vector3(sw, 0.11f, 0.02f), VerbKit.Grey * 0.9f);
        for (int n = 1; n <= Terminals; n++) lp.Cylinder(TermAt(n) + new Vector3(0, 0.01f, -0.02f), 0.012f, 0.012f, 0.03f, 6, VerbKit.Brass);
        for (int k = 1; k <= StreetPairs; k++) lp.Cylinder(StreetAt(k) + new Vector3(0, 0.01f, -0.02f), 0.012f, 0.012f, 0.03f, 6, VerbKit.Brass);
        // a wet pair's red tag; the jumpers already on, running off sideways to other streets' strips
        foreach (int n in box.Wet) lp.Box(TermAt(n) + new Vector3(0, -0.035f, 0.004f), new Vector3(0.03f, 0.02f, 0.004f), VerbKit.Bad);
        AddChild(lp.Instance("BoxStrips"));
        foreach (int n in box.Taken)
        {
            var old = VerbKit.Strand(new Color(0.9f, 0.85f, 0.4f), 0.004f);
            AddChild(old);
            VerbKit.Stretch(old, TermAt(n) + new Vector3(0, 0.012f, 0.012f), TermAt(n) + new Vector3(n % 2 == 0 ? 0.05f : -0.05f, 0.1f, 0.02f));
        }
        var exch = VerbKit.Tag("EXCHANGE SIDE (main cable)", 0.0008f);
        exch.Position = _strip + new Vector3(-w / 2 + 0.12f, 0.075f, 0.012f);
        AddChild(exch);
        var str = VerbKit.Tag("STREET SIDE", 0.0008f);
        str.Position = _strip + new Vector3(-sw / 2 + 0.07f, -0.245f, 0.012f);
        AddChild(str);
        for (int n = 1; n <= Terminals; n++)
        {
            var tag = VerbKit.Tag(n.ToString(), 0.001f);
            tag.Position = TermAt(n) + new Vector3(0, -0.04f, 0);
            AddChild(tag);
            int m = n;
            var hot = VerbKit.Hot($"Terminal{n}", new Vector3(StripPitch * 0.95f, 0.1f, 0.08f));
            hot.Position = TermAt(n);
            string What() => box.Taken.Contains(m) ? "jumpered to another street already" : box.Wet.Contains(m) ? "red-tagged: it tested wet" : Taken(m) ? "a jumper is on it" : "free";
            hot.Prompt = () => !HoldingPair ? $"Exchange pair {m}: {What()}"
                : Target(W.Hand.Tag) != m ? $"Exchange pair {m} is {What()}; the job card says street pair {W.Hand.Tag} goes to exchange pair {Target(W.Hand.Tag)}"
                : WhyNot is { } why ? $"{Def.Name}: {why}" : $"Jumper street pair {W.Hand.Tag} to exchange pair {m}";
            hot.CanUse = () => _live && HoldingPair && Target(W.Hand.Tag) == m && WhyNot is null;
            hot.HoldSeconds = () => hot.CanUse() ? HoldNow : 0f;
            hot.HoldSound = () => "tool.screw";
            hot.DoneSound = () => "tool.clip";
            hot.OnHold = t =>
            {
                if (t <= 0 || !HoldingPair) { Sync(_step, Click, _live); return; }
                int k = W.Hand.Tag;
                VerbKit.Stretch(_leads[k - 1], From(k), From(k).Lerp(TermAt(m) + new Vector3(0, 0.012f, 0.012f), t));
            };
            hot.OnUse = () => { if (W.Done(Def, false)) W.Hand.Used(); };
            hot.AltPrompt = () => _live && HoldingPair && WhyNot is null && W.CanHurry(Def) ? "In a hurry: on it goes, near enough (half the time)" : null;
            hot.OnAlt = () => { if (W.Done(Def, true)) W.Hand.Used(); };
            AddChild(hot);
            _terms.Add(hot);
        }
        for (int k = 1; k <= StreetPairs; k++)
        {
            var tag = VerbKit.Tag(k.ToString(), 0.001f);
            tag.Position = StreetAt(k) + new Vector3(0, -0.04f, 0);
            AddChild(tag);
            int sk = k;
            var hot = VerbKit.Hot($"Street{k}", new Vector3(StripPitch * 0.95f, 0.1f, 0.08f));
            hot.Position = StreetAt(k);
            hot.Prompt = () => HoldingPair ? $"Street pair {W.Hand.Tag}'s jumper is in your hand: exchange pair {Target(W.Hand.Tag)}, by the job card"
                : WhyNot is { } why ? $"{Def.Name}: {why}"
                : sk != Pair ? $"Street pair {sk}" + (OnTerminals().ContainsKey(sk) ? ": jumpered" : ": the card has pair " + Pair + " next")
                : $"Take a jumper from street pair {sk} {Of}";
            hot.CanUse = () => _live && !HoldingPair && sk == Pair && WhyNot is null;
            hot.OnUse = () => W.Hand.Take(Def.Id, "pair", sk, PairEnd(sk), VerbHand.OneHand);
            AddChild(hot);
            _streets.Add(hot);
            var lead = VerbKit.Strand(k % 2 == 0 ? new Color(0.25f, 0.35f, 0.7f) : new Color(0.85f, 0.8f, 0.7f), 0.005f);
            AddChild(lead);
            _leads.Add(lead);
        }
        // the job card in the box's clip: which street pair goes to which exchange pair, and why the numbers jump
        var card = new LowPoly().Box(Vector3.Zero, new Vector3(0.16f, 0.2f, 0.003f), VerbKit.Paper).Instance("JobCard");
        card.Position = _strip + new Vector3(w / 2 + 0.12f, -0.06f, 0.01f);
        AddChild(card);
        string lines = string.Join("\n", Enumerable.Range(1, StreetPairs).Select(k => $"ST {k}  →  EX {Target(k)}"));
        var text = VerbKit.Tag($"JOB CARD\n{lines}\nskip: {string.Join(", ", box.Taken.Concat(box.Wet).OrderBy(x => x))}", 0.0006f);
        text.Position = card.Position + new Vector3(0, 0, 0.003f);
        AddChild(text);
    }

    /// <summary>The pairs on terminals now, and which terminal each went on (a crossed one on its neighbour's).</summary>
    private Dictionary<int, int> OnTerminals()
    {
        var on = new Dictionary<int, int>();
        var prog = W.Prog(Def);
        bool built = W.Built(Def);
        for (int j = 0; j < Def.Steps.Count; j++)
        {
            if (Def.Steps[j].Kind != StepKind.Connect) continue;
            int clicks = Def.Steps[j].Clicks;
            bool done = built || j < prog.Step;
            int n = done ? clicks : j == prog.Step ? (W.Revisiting(Def) ? clicks : prog.Click) : 0;
            for (int p = 1; p <= n; p++)
            {
                if (j == prog.Step && W.Revisiting(Def) && p == prog.CrossedPair) continue;   // pulled off, to go on right
                bool crossed = !built && prog.Crossed == j && prog.CrossedPair == p;
                on[p] = _box is null ? (crossed ? p % Terminals + 1 : p) : Target(crossed ? p % StreetPairs + 1 : p);
            }
        }
        return on;
    }

    private bool Taken(int terminal) => OnTerminals().ContainsValue(terminal);

    public override void Sync(int step, int click, bool live)
    {
        _step = step; _live = live;
        bool started = W.Started(Def) || W.Built(Def);
        int first = Enumerable.Range(0, Def.Steps.Count).First(i => Def.Steps[i].Kind == StepKind.Connect);
        if (_terms.Count == 0)
        {
            if (!started || step < first) return;   // nothing to see until the wiring starts
            Build(step);
        }
        var on = OnTerminals();
        MeshInstance3D lead(int n) => _leads[n - 1];
        for (int n = 1; n <= Terminals; n++)
        {
            if (n <= _leads.Count)
            {
                if (on.TryGetValue(n, out int t)) VerbKit.Stretch(lead(n), From(n), TermAt(t) + new Vector3(0, 0.012f, 0.012f));
                else lead(n).Visible = false;
            }
            VerbKit.Live(_terms[n - 1], live);
        }
        foreach (var st in _streets) VerbKit.Live(st, live);
        if (_bundle is not null) VerbKit.Live(_bundle, live);
    }

    public override Interactable? Next() => !_live || _terms.Count == 0 ? null
        : HoldingPair ? _terms[Math.Clamp(Target(W.Hand.Tag), 1, _terms.Count) - 1]
        : _box is null ? _bundle : _streets[Math.Clamp(Pair, 1, _streets.Count) - 1];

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
