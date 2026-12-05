using Godot;
using Telo.Game.Player;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.World.Verbs;

/// <summary>What the verbs need from the game: the state, the rules with the kit to hand, time, and the hands.</summary>
public sealed class VerbWorld
{
    public required Func<GameState> State { get; init; }
    public required VerbHand Hand { get; init; }
    /// <summary>What stops the next action on the project, with the kit to hand (a verb's held end counts its step's kit as brought).</summary>
    public required Func<ProjectDef, string?> Blocked { get; init; }
    /// <summary>Real seconds to hold for so many game minutes of work.</summary>
    public required Func<float, float> Hold { get; init; }
    /// <summary>One click of the step done (hurried or not): the rules, the minutes, the views. False if the rules said no.</summary>
    public required Func<ProjectDef, bool, bool> Done { get; init; }
    /// <summary>The van's kit in your hands.</summary>
    public required Func<Tools> Holding { get; init; }
    /// <summary>The pole you are holding is planted: it leaves your hands and the next one is on the van's rack.</summary>
    public required Action StowPole { get; init; }
    /// <summary>The van's pole (on the van, on the ground or in your hands): the bot fetches it for a pole step.</summary>
    public required Func<Carryable?> Pole { get; init; }
    /// <summary>Where you stand.</summary>
    public required Func<Vector3> Feet { get; init; }
    /// <summary>Screenshots and the smoke test: every piece of kit counts as in your hands.</summary>
    public required Func<bool> KitEverywhere { get; init; }
    /// <summary>The player's body (a climb stands it at a ladder's foot and lifts its head).</summary>
    public Func<Player.FirstPersonController>? Body { get; init; }

    // ---- whose progress the verbs play: a project's (the default), or a strange job's part (QU1, Quests.cs) ----
    /// <summary>The progress of the work the verbs play (null: not started). Unset: the project's own, in the state.</summary>
    public Func<ProjectDef, ProjectProgress?>? ProgressOf { get; init; }
    /// <summary>The work is finished. Unset: the project is built.</summary>
    public Func<ProjectDef, bool>? BuiltOf { get; init; }
    /// <summary>The game minutes of the next click. Unset: the project's (half in a hurry).</summary>
    public Func<ProjectDef, int>? MinutesOf { get; init; }

    public ProjectProgress? Progress(ProjectDef d) => ProgressOf is { } f ? f(d) : State().Projects.GetValueOrDefault(d.Id);
    public ProjectProgress Prog(ProjectDef d) => Progress(d) ?? new ProjectProgress();
    public bool Started(ProjectDef d) => Progress(d) is not null;
    public bool Built(ProjectDef d) => BuiltOf is { } f ? f(d) : ProjectRules.Done(State(), d.Id);
    /// <summary>The step under way (the first before it starts), or null once finished.</summary>
    public ProjectStepDef? Step(ProjectDef d) => Built(d) || d.Steps.Count == 0 ? null : Prog(d).Step < d.Steps.Count ? d.Steps[Prog(d).Step] : null;
    public int Minutes(ProjectDef d) => MinutesOf is { } f ? f(d) : ProjectRules.Minutes(State(), d);
    /// <summary>A connection can be made in a hurry (projects only: a strange job's are done carefully).</summary>
    public bool CanHurry(ProjectDef d) => ProgressOf is null && ProjectRules.CanHurry(State(), d);
    /// <summary>Putting a crossed pair right (as <see cref="ProjectRules.Revisiting"/>).</summary>
    public bool Revisiting(ProjectDef d) => Started(d) && Prog(d).Back is not null;
    /// <summary>The tag of the end the next connect click puts on (as <see cref="ProjectRules.PairTag"/>).</summary>
    public int PairTag(ProjectDef d) => Prog(d).Back is not null ? Prog(d).CrossedPair : Prog(d).Click + 1;
    /// <summary>
    /// The step under way is played by a verb right now: started, not finished, and not still waiting on someone (as
    /// <see cref="VerbSite.IsLive"/>, for whichever progress this is).
    /// </summary>
    public bool Live(ProjectDef d) => Started(d) && Step(d) is { } st && VerbSite.Plays(st.Kind) && Prog(d).WaitUntil <= State().Day;
}

/// <summary>
/// One verb: how a kind of step plays in the world (HO2, docs/POLISH.md §2). It lays out what its finished steps left behind
/// (planted poles, laid cable, ends on their terminals) and, while its step is under way, the things to work: always under the
/// crosshair, the thing in your hands, nothing floating. The sim keeps the outcome and the minutes (ProjectRules); a verb only
/// decides which thing you press and when it counts as one click.
/// </summary>
public abstract partial class Verb : Node3D
{
    protected VerbSite Site { get; }
    protected VerbWorld W => Site.World;
    protected ProjectDef Def => Site.Def;
    protected GameState S => W.State();
    public abstract StepKind Kind { get; }
    /// <summary>What it puts in your hands ("end", "part" …): the hand keeps it only while this verb is live.</summary>
    public virtual bool Owns(string what) => false;

    protected Verb(VerbSite site) { Site = site; Name = GetType().Name; }

    /// <param name="step">The step under way (the step count once built).</param>
    /// <param name="click">The click under way in it.</param>
    /// <param name="live">This verb's step is under way and can be worked now.</param>
    public abstract void Sync(int step, int click, bool live);
    /// <summary>The next thing a person would press for the click under way (the bot follows it); null when there's none.</summary>
    public abstract Interactable? Next();
    public virtual void Tick(double delta) { }

    protected ProjectStepDef StepDef(int i) => Def.Steps[Math.Clamp(i, 0, Def.Steps.Count - 1)];
    protected ProjectStepDef? Now => W.Step(Def);
    protected string? WhyNot => W.Blocked(Def);
    /// <summary>The hold for the click under way (0 when it can't be done now, so the phone just says why).</summary>
    protected float HoldNow => W.Hold(W.Minutes(Def));
    protected int Clicks => Now?.Clicks ?? 1;
    protected int Click => W.Prog(Def).Click;
    protected string Of => $"({Click + 1} of {Clicks})";
}

/// <summary>
/// The verbs at one project site (HO2): built for the kinds its steps use, synced from the sim's progress, and the one whose
/// step is under way is <see cref="Live"/>. While a verb is live the site's own work spot steps aside (ProjectSiteView), so only
/// the verb's things are under the crosshair. The route (projects.json <c>route</c>: metres east and south of the project, looks
/// only) is where poles go and cable runs; its first point is the one nearest the site.
/// </summary>
public partial class VerbSite : Node3D
{
    public const float LetGoM = 45f;
    public ProjectDef Def { get; }
    public VerbWorld World { get; }
    public ProjectSiteView View { get; }
    private readonly IReadOnlyList<Vector3> _route;
    private readonly List<Verb> _verbs = new();
    public Verb? Live { get; private set; }

    /// <summary>The kinds a verb plays (climb since HO3); the rest are worked at points (fasten, remove) as before.</summary>
    public static bool Plays(StepKind k) => k is StepKind.Carry or StepKind.Run or StepKind.Connect or StepKind.Test or StepKind.HandOver or StepKind.Wait or StepKind.Climb;

    /// <summary>The step under way is played by a verb right now: started, not built, and not still waiting on someone.</summary>
    public static bool IsLive(GameState s, ProjectDef def) =>
        ProjectRules.Started(s, def.Id) && ProjectRules.Step(s, def) is { } st && Plays(st.Kind) && ProjectRules.ProgressOf(s, def.Id).WaitUntil <= s.Day;

    /// <summary>
    /// The model's stage for the step under way already stands: a pole line's first pole is the model's own, planted with the
    /// first click, and the rest of the step goes on along the route.
    /// </summary>
    public static bool StageSet(GameState s, ProjectDef def) =>
        ProjectRules.Started(s, def.Id) && ProjectRules.Step(s, def) is { Kind: StepKind.Carry } st && st.Needs.Contains("pole") && ProjectRules.ProgressOf(s, def.Id).Click > 0;

    public VerbSite(ProjectSiteView view, VerbWorld world, IReadOnlyList<Vector3> route)
    {
        View = view; Def = view.Def; World = world; _route = route; Name = "Verbs";
        var kinds = Def.Steps.Select(x => x.Kind).Where(Plays).Distinct().ToList();
        foreach (var k in kinds)
        {
            Verb v = k switch
            {
                StepKind.Carry => new CarryVerb(this), StepKind.Run => new RunVerb(this), StepKind.Connect => new ConnectVerb(this),
                StepKind.Test => new TestVerb(this), StepKind.HandOver => new HandOverVerb(this), StepKind.Climb => new ClimbVerb(this), _ => new WaitVerb(this),
            };
            _verbs.Add(v);
            AddChild(v);
        }
    }

    /// <summary>Lay everything out for the sim's progress; let go of a held end that no live verb wants any more.</summary>
    public void Sync()
    {
        if (!IsInsideTree()) return;
        var s = World.State();
        bool built = World.Built(Def);
        var prog = World.Prog(Def);
        int step = built ? Def.Steps.Count : prog.Step;
        bool live = !built && View.Visible && World.Live(Def);
        Live = null;
        foreach (var v in _verbs)
        {
            bool mine = live && Def.Steps[step].Kind == v.Kind;
            v.Sync(step, built ? 0 : prog.Click, mine);
            if (mine) Live = v;
        }
        if (World.Hand.HoldsFor(Def.Id) && (Live is null || !Live.Owns(World.Hand.What))) World.Hand.LetGo(quiet: true);
    }

    /// <summary>The next thing a person would press here (the bot follows it).</summary>
    public Interactable? Next() => Live?.Next();

    public override void _Process(double delta)
    {
        foreach (var v in _verbs) v.Tick(delta);
        // walked off with an end in hand: it slips back to the last clip (nothing laid is lost)
        if (World.Hand.HoldsFor(Def.Id) && (World.Feet() - GlobalPosition).Length() > LetGoM) World.Hand.LetGo();
    }

    // ---- where things go -----------------------------------------------------------------------------

    /// <summary>The route's k-th point on the ground (site space), carried on straight past its last point if a step needs more.</summary>
    public Vector3 RouteAt(int k)
    {
        if (_route.Count == 0) return new Vector3(-7f * (k + 1), 0, View.Front + 1.5f);
        if (k < _route.Count) return _route[k];
        var last = _route[^1];
        var prev = _route.Count > 1 ? _route[^2] : Vector3.Zero;
        var stride = last - prev;
        return last + stride * (k - _route.Count + 1);
    }

    /// <summary>A pole line (a carry step plants poles): its first pole is the model's own; the rest stand on the route.</summary>
    public bool PoleLine => Def.Steps.Any(x => x.Kind == StepKind.Carry && x.Needs.Contains("pole"));

    /// <summary>Poles stand at route points 0 … this − 1 (the carry step's clicks less the model's own pole).</summary>
    public int RoutePoles => Def.Steps.Where(x => x.Kind == StepKind.Carry && x.Needs.Contains("pole")).Select(x => x.Clicks - 1).DefaultIfEmpty(0).Max();

    /// <summary>Where the model's own pole stands (its <c>standing-pole</c>), on the ground.</summary>
    public Vector3 PoleFoot
    {
        get
        {
            if (View.Model is { } m && m.IsInsideTree() && Props.Parts(m, "standing-pole").FirstOrDefault() is { } pole)
                return View.ToLocal(pole.GlobalPosition) with { Y = 0 };
            return new Vector3(-1.2f, 0, 0.3f);
        }
    }

    /// <summary>The thing in your hands, in this site's space (for a cable trailing to it).</summary>
    public Vector3 HandHere => ToLocal(World.Hand.Point);
}
