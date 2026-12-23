using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Game.World.Verbs;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>Projects in the world: each site's view, wired to the rules (Build/ProjectRules). The sim decides; this only shows and forwards.</summary>
public partial class GameRoot
{
    private readonly Dictionary<string, ProjectSiteView> _projects = new();
    /// <summary>EA4: visible crew figures (crew.builder / crew.cherry-picker) standing at handed-over project sites.</summary>
    private readonly Dictionary<string, Node3D> _projectCrews = new();
    /// <summary>Each site's verbs (HO2): how the step under way plays when it isn't worked at points.</summary>
    private readonly Dictionary<string, VerbSite> _verbSites = new();
    /// <summary>What a project's verb has put in your hands (a cable end, a part, a pair, a card).</summary>
    private VerbHand _verbHand = null!;
    private VerbWorld? _verbWorld;

    /// <summary>The kit to hand for a project: what's in reach, and while you hold its cable end (or part, or pair) the step's own kit, brought with it.</summary>
    private Tools ProjectKit(ProjectDef def)
    {
        var kit = KitOnSite();
        if (_verbHand.HoldsFor(def.Id) && ProjectRules.Step(Sim.State, def) is { } st) kit |= ProjectRules.NeedsOf(st);
        return kit;
    }

    /// <summary>
    /// One click of a project done, at the spot or by a verb: the rules (a hurry may cross a pair), then the step's minutes pass
    /// (TIME2, as the bot's Pace.Work does: judged before the work moves on), then the views.
    /// </summary>
    private bool ProjectDone(ProjectDef def, bool hurry)
    {
        var s = Sim.State;
        bool crate = !ProjectRules.Started(s, def.Id) && def.Parts == PartsBy.Van;
        int minutes = ProjectRules.Minutes(s, def, hurry);
        string verb = ProjectRules.Step(s, def)?.Verb ?? "";
        if (!Sim.ProjectStep(def, ProjectKit(def), hurry)) return false;
        Worked(minutes);
        // the crate is unloaded at the site: it leaves your hands (the next crate, if you bought another, is on the van)
        if (crate && _cargo.Items.FirstOrDefault(i => i.Tool == Tools.Parts && i.Where != Player.Carryable.Place.Van) is { } used) _cargo.Stow(used);
        _cargo.Refresh();
        _pip.Once("project");
        _pip.Spot(verb);   // the step's own words ("Stand the pillar"), which a verb's prompt may not repeat
        SyncProjects();
        RefreshIdleScreens();
        return true;
    }

    private VerbWorld VerbWorld() => _verbWorld ??= new VerbWorld
    {
        State = () => Sim.State, Hand = _verbHand,
        Blocked = def => ProjectRules.Blocked(Sim.State, _content, def, ProjectKit(def)),
        Hold = minutes => Hold(minutes),
        Done = ProjectDone,
        Holding = () => _cargo.Held?.Tool ?? Tools.None,
        StowPole = () => { if (_cargo.Held is { Tool: Tools.Pole } pole) _cargo.Stow(pole); },
        Pole = () => _cargo.Items.FirstOrDefault(i => i.Tool == Tools.Pole),
        Feet = () => _player.GlobalPosition,
        KitEverywhere = () => _kitEverywhere,
        Body = () => _player,
    };

    private void BuildProjects()
    {
        _verbHand ??= new VerbHand(() => _player)
        {
            // one thing in your hands: a verb's end or part puts down paper, kit and the switchboard's tools
            MakeRoom = () => { if (Reading is { } page) PutDownPaper(page); _switch?.EmptyHand(); if (_cargo?.Held is not null) _cargo.Drop(); },
        };
        foreach (var def in _content.Projects)
        {
            if (_planet.SiteById(def.Site) is not { } site) continue;
            // on Halden Flats the data centre itself shows the work (Halden.cs); Act 7-8 custom sites show dedicated operational views (PlatformView.cs / FinaleView.cs)
            bool dc = def.Site == "halden";
            bool customVisual = dc || def.Id is "proj-solar-dc" or "proj-edge-cdn" or "proj-port-5g" or "proj-sensor-mesh" or "proj-exchange-zero";
            var view = new ProjectSiteView(def, frame: !customVisual) { Transform = TownBuilder.Place(_planet, site, (float)def.East, (float)def.South, dc ? DataCentre.Yaw : 0) };
            _town.Root.AddChild(view);
            _projects[def.Id] = view;
            var s = Sim.State;
            view.Spot.Prompt = () => ProjectRules.Step(s, def) is not null
                ? ProjectRules.Blocked(s, _content, def, KitOnSite()) is { } why ? $"{def.Name}: {why}" : ProjectRules.NextVerb(s, def)!
                : $"{def.Name}: built";
            view.Spot.CanUse = () => ProjectRules.Blocked(s, _content, def, KitOnSite()) is null && !VerbSite.IsLive(s, def);
            // the step's time while there is work here you could do: the points stay out (with the reason) when only kit is
            // missing; none while the project is locked, the parts aren't bought or delivered, or the step waits on someone
            view.Spot.HoldSeconds = () => ProjectRules.Step(s, def) is not { } st || ProjectRules.Locked(s, _content, def) is not null || VerbSite.IsLive(s, def) ? 0f
                : !ProjectRules.Started(s, def.Id) ? (YardRules.NotOnSite(s, _content, def, Telo.Sim.Town.Tools.Parts) is null ? Hold(YardRules.UnloadMinutes) : 0f)
                : ProjectRules.ProgressOf(s, def.Id).WaitUntil > s.Day ? 0f : Hold(st.Minutes);
            // unloading the parts starts the job (a crate set down, or the paperwork for a project with no parts); then each step sounds like what it says
            view.Spot.HoldSound = () => ProjectRules.Started(s, def.Id) && ProjectRules.Step(s, def) is { } st ? SoundCue.ForStep(st.Verb).Hold : "work.tick";
            view.Spot.DoneSound = () => !ProjectRules.Started(s, def.Id) ? (def.Parts == Telo.Sim.Content.PartsBy.None ? "paper.page" : "kit.crate")
                : ProjectRules.Step(s, def) is { } st ? SoundCue.ForStep(st.Verb).Done : "work.done";
            view.Spot.OnUse = () => ProjectDone(def, false);
            view.Spot.AltPrompt = () =>
                CrewRules.IsDelegated(Sim.State, def.Id) ? $"Take {def.Name} back from {CrewRules.CrewName(Sim.State, _content, def)} (finish by hand)"
                : CrewRules.CanHandOver(Sim.State, _content, def) is null ? $"Hand {def.Name} to {CrewRules.CrewName(Sim.State, _content, def)} (one step a night, 85–88% accuracy)"
                : null;
            view.Spot.OnAlt = () =>
            {
                if (CrewRules.IsDelegated(Sim.State, def.Id))
                {
                    CrewRules.TakeBack(Sim.State, def.Id);
                    _pip.Say($"Took {def.Name} back to finish by hand.");
                }
                else if (CrewRules.HandOver(Sim.State, _content, def.Id))
                {
                    Sfx.Play("paper.page", view.GlobalPosition);
                    _pip.Say($"Handed {def.Name} to {CrewRules.CrewName(Sim.State, _content, def)}. They'll work a step a night.");
                }
                SyncProjects();
            };
            // EA4: on-site crew prop (builder + cherry picker for riggers), visible whenever handed over to a crew
            var crewNode = new Node3D { Name = "DelegatedCrew", Visible = false };
            if (Props.HasModel("crew.builder"))
            {
                var b1 = Props.Make("crew.builder"); b1.Position = new Vector3(2.2f, 0, 1.4f); b1.RotationDegrees = new Vector3(0, -35, 0);
                var b2 = Props.Make("crew.builder"); b2.Position = new Vector3(-2.1f, 0, 1.8f); b2.RotationDegrees = new Vector3(0, 42, 0);
                crewNode.AddChild(b1); crewNode.AddChild(b2);
            }
            if (CrewRules.CrewKindOf(def) == CrewRules.RiggerWork && Props.HasModel("crew.cherry-picker"))
            {
                var cp = Props.Make("crew.cherry-picker"); cp.Position = new Vector3(3.4f, 0, -0.6f); cp.RotationDegrees = new Vector3(0, -110, 0);
                crewNode.AddChild(cp);
            }
            // LIVE1: interactive crew foreman — pay $75 overtime for a double shift tonight (cuts waits, slight extra rush risk)
            var foreman = new Interactable
            {
                Name = $"Overtime_{def.Id}", Position = new Vector3(2.2f, 1.1f, 1.4f),
                CollisionLayer = 2, CollisionMask = 0,
                CanUse = () => CrewRules.IsDelegated(Sim.State, def.Id),
                Prompt = () => CrewRules.CanPayOvertime(Sim.State, _content, def.Id) is { } why
                    ? $"{CrewRules.CrewName(Sim.State, _content, def)} foreman ({why})"
                    : $"Pay {CrewRules.CrewName(Sim.State, _content, def)} overtime (${CrewRules.OvertimeCost}): double shift tonight & halve waits (slight rush risk)",
                OnUse = () =>
                {
                    var (ok, msg) = CrewRules.PayOvertime(Sim.State, _content, def.Id);
                    Sfx.Play(ok ? "work.done" : "ui.click", view.GlobalPosition + view.GlobalBasis.Y);
                    _pip.Say(msg);
                    SyncProjects();
                },
            };
            foreman.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.1f, 1.9f, 1.1f) } });
            crewNode.AddChild(foreman);
            view.AddChild(crewNode);
            _projectCrews[def.Id] = crewNode;
            // no bar (HO1): each click of a step is worked at points on the thing (the model's wp-s<stage>-… empties)
            WorkPoints.Attach(view.Spot, view.Places);
            // the verbs (HO2): carry, run, connect, test, hand over, wait; the route laid on the ground in the site's space
            var route = def.Route.Select(r => view.ToLocal(Ground(site, (float)(def.East + r[0]), (float)(def.South + r[1])))).ToList();
            var verbs = new VerbSite(view, VerbWorld(), route);
            view.AddChild(verbs);
            _verbSites[def.Id] = verbs;
        }
        BuildHalden();
        SyncProjects();
    }

    /// <summary>The ground (the terrain's own height) at metres east and south of a site's centre, in world space.</summary>
    private Vector3 Ground(Telo.Sim.Planet.Site site, float east, float south)
    {
        var dir = TownBuilder.Place(_planet, site, east, south).Origin.Normalized();
        return dir * (float)(_planet.RadiusM + _planet.Height(PlanetBuilder.ToSim(dir)));
    }

    private void SyncProjects()
    {
        if (_dreamShown) return;   // a dream shows its own sites until you wake (Dream.cs)
        var s = Sim.State;
        foreach (var (id, view) in _projects)
        {
            var def = view.Def;
            bool built = ProjectRules.Done(s, id);
            bool open = built || ProjectRules.Started(s, id) || ProjectRules.Available(s, _content, def);
            int clicks = def.Steps.Sum(x => x.Clicks);
            var prog = ProjectRules.ProgressOf(s, id);
            int done = built ? clicks : def.Steps.Take(prog.Step).Sum(x => x.Clicks) + prog.Click;
            bool started = ProjectRules.Started(s, id);
            string line = built ? $"{def.Name} (built)"
                : !started ? $"{def.Name}\n{YardRules.NotOnSite(s, _content, def, Telo.Sim.Town.Tools.Parts) ?? ProjectRules.StartVerb(def)}"
                : prog.WaitUntil > s.Day ? $"{def.Name}\n{def.Steps.ElementAtOrDefault(prog.Step)?.WaitText ?? "waiting"}"
                : $"{def.Name}\n{ProjectRules.Step(s, def)?.Verb}";
            bool waiting = started && !built && prog.WaitUntil > s.Day;
            // the signboard: what it waits on and until when, else the step you are on
            bool delegated = CrewRules.IsDelegated(s, id);
            string board = built ? $"{def.Name}\nBUILT"
                : delegated ? $"{def.Name}\nCREW: {CrewRules.CrewName(s, _content, def)}\nStep {prog.Step + 1} of {def.Steps.Count} (overnight)"
                : waiting ? $"{def.Name}\n{ProjectRules.Blocked(s, _content, def, Telo.Sim.Town.Tools.All)}"
                : started ? $"{def.Name}\nStep {prog.Step + 1} of {def.Steps.Count}: {ProjectRules.Step(s, def)?.Verb}"
                : $"{def.Name}\n{YardRules.NotOnSite(s, _content, def, Telo.Sim.Town.Tools.Parts) ?? ProjectRules.StartVerb(def)}";
            if (_projectCrews.TryGetValue(id, out var crewNode)) crewNode.Visible = open && delegated && !built;
            // crates stand at the site once the parts are there: unloaded, or left by the Yard's lorry
            view.Sync(open, built ? def.Steps.Count : prog.Step, started, built, waiting, clicks == 0 ? 0 : (float)done / clicks, line, board,
                started || YardRules.LorryArrived(s, id), verb: VerbSite.IsLive(s, def), stageSet: VerbSite.StageSet(s, def));
            if (_verbSites.TryGetValue(id, out var verbs)) verbs.Sync();
        }
        SyncHalden();
    }
}
