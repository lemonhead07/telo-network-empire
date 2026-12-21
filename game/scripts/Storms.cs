using Godot;
using Telo.Game.World;
using Telo.Game.World.Verbs;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Town;
using Telo.Sim.World;
using Telo.Game.Audio;

namespace Telo.Game;

/// <summary>
/// Storm days in the world (DP5, D74; the rules are Town/StormRules). The sky greys and the gale rises from the afternoon of a
/// storm day and blows through the night; the radio on the shelf of radio parts gives the forecast in the evening (its dial lit);
/// a town the storm cut off has its damage at its site, mended as a strange job's part is (test, find it and make it good, test).
/// </summary>
public partial class GameRoot
{
    /// <summary>How stormy it is now, 0..1, eased toward <see cref="StormTarget"/>: the sky and the gale follow it.</summary>
    private float _stormLevel;
    /// <summary>Screenshots: a storm whatever the day.</summary>
    private float? _stormForced;
    /// <summary>The day the radio last gave the evening forecast.</summary>
    private int _radioDay = -1;
    private Node3D? _radioDial;
    private readonly Dictionary<string, (ProjectDef Repair, ProjectSiteView View, VerbSite Verbs)> _stormSites = new();
    private VerbWorld? _stormVerbs;

    /// <summary>How stormy it should be at this hour: rising from two in the afternoon of a storm day, full from six till dawn, gone by nine.</summary>
    private float StormTarget()
    {
        if (_stormForced is { } f) return f;
        var s = Sim.State; float h = Hour;
        if (StormRules.Tonight(s, _content))
            return h < 6f ? 1f : Mathf.Clamp((h - 14f) / 4f, 0f, 1f);
        if (StormRules.StormOn(s, _content, s.Day - 1))
            return h < 6f ? 0f : Mathf.Clamp(1f - (h - 6f) / 3f, 0f, 1f);   // the morning after: blowing itself out
        return 0f;
    }

    /// <summary>Every frame: the sky and the gale ease toward the storm (a few seconds either way), plus rain streaks and lightning flashes.</summary>
    private float _nextLightning = 6f;
    private readonly RandomNumberGenerator _stormRng = new();
    private void UpdateStorm(float delta)
    {
        _stormLevel = Mathf.MoveToward(_stormLevel, StormTarget(), delta * 0.25f);
        _sky.Storm = _stormLevel;
        _sky.Lightning = Juice.LightningLevel;
        var cam = GetViewport()?.GetCamera3D();
        if (cam is not null && !PlayerIndoors(cam.GlobalPosition))
            Juice.SetRain(_stormLevel, cam.GlobalPosition, cam.GlobalPosition.Normalized(), delta);
        else
            Juice.SetRain(0f, Vector3.Zero, Vector3.Up, delta);

        if (_stormLevel > 0.45f)
        {
            _nextLightning -= delta;
            if (_nextLightning <= 0f)
            {
                _nextLightning = _stormRng.RandfRange(5.5f, 14f);
                Juice.LightningFlash(_stormRng.RandfRange(0.85f, 1.35f));
                if (cam is not null)
                    Juice.ArcFlash(cam.GlobalPosition + cam.GlobalPosition.Normalized() * 14f, new Color(0.82f, 0.92f, 1.0f), 8f, 0.25f, 45f);
                Sfx.PlayAfter(_stormRng.RandfRange(0.15f, 0.65f), "storm.thunder.close");
                Juice.PunchShake(0.06f, 0.22f);
            }
        }
    }

    /// <summary>The radio on the top shelf of radio parts (room.shell): a dial that lights while it gives a forecast.</summary>
    private void BuildRadio(Node3D room)
    {
        float ix = RoomBuilder.W / 2 - 0.05f, top = 2.14f + 0.0125f;
        _radioDial = new Node3D { Name = "RadioDial", Position = new Vector3(ix - 0.215f, top + 0.05f, 1.86f), Visible = false };
        _radioDial.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.004f, 0.05f, 0.12f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.8f, 0.45f), EmissionEnabled = true, Emission = new Color(1f, 0.72f, 0.35f), EmissionEnergyMultiplier = 1.6f },
        });
        _radioDial.AddChild(new OmniLight3D { LightColor = new Color(1f, 0.75f, 0.4f), LightEnergy = 0.35f, OmniRange = 0.9f, Position = new Vector3(-0.08f, 0, 0), DistanceFadeEnabled = true, DistanceFadeBegin = 10f, DistanceFadeLength = 3f });
        room.AddChild(_radioDial);
    }

    /// <summary>
    /// Twice a second: the radio's evening forecast (once, from five on a storm day; the dial stays lit till the storm is over),
    /// PIP's first words on storms, and the storm sites.
    /// </summary>
    private void WatchStorms()
    {
        var s = Sim.State;
        bool tonight = StormRules.Tonight(s, _content);
        if (tonight && Hour >= 17f && _radioDay != s.Day && StormRules.Forecast(s, _content) is { } forecast)
        {
            _radioDay = s.Day;
            _pip.Say("On the radio: " + forecast, "pip.beep");
            _pip.Once("storm");
        }
        if (_radioDial is not null) _radioDial.Visible = _stormForced is not null || tonight && (Hour >= 17f || Hour < 6f);
        if (StormRules.StormOn(s, _content, s.Day - 1)) _pip.Once("stormafter");
        if (s.Down.Count > 0) _pip.Once("towncut");
        if (s.StaffMembers.Any(m => m.Does.Contains(Telo.Sim.Work.TicketKind.Repair))) _pip.Once("lineman");
        SyncStorms();
    }

    private VerbWorld StormVerbs() => _stormVerbs ??= new VerbWorld
    {
        State = () => Sim.State, Hand = _verbHand,
        Blocked = def => StormRules.Of(_content, def.Id) is { } p ? StormRules.Blocked(Sim.State, p, StormKit(def)) : "done",
        Hold = minutes => Hold(minutes),
        Done = (def, _) => StormDone(def),
        Holding = () => _cargo.Held?.Tool ?? Tools.None,
        StowPole = () => { },
        Pole = () => null,
        Feet = () => _player.GlobalPosition,
        KitEverywhere = () => _kitEverywhere,
        ProgressOf = def => StormRules.Of(_content, def.Id) is { } p && Sim.State.Down.TryGetValue(p.Id, out var down) ? down.Prog : null,
        BuiltOf = def => StormRules.Of(_content, def.Id) is not { } p || !StormRules.IsDown(Sim.State, p.Id),
        MinutesOf = def => StormRules.Of(_content, def.Id) is { } p && StormRules.Step(Sim.State, p) is { } st ? st.Minutes : 0,
    };

    /// <summary>The kit to hand at a storm site: what's in reach, and the step's own while you hold its end.</summary>
    private Tools StormKit(ProjectDef repair)
    {
        var kit = KitOnSite();
        if (_verbHand.HoldsFor(repair.Id) && StormRules.Of(_content, repair.Id) is { } p && StormRules.Step(Sim.State, p) is { } st) kit |= ProjectRules.NeedsOf(st);
        return kit;
    }

    /// <summary>One click of a storm repair: the rules, the minutes, what the test set reads, and the town back on at the end.</summary>
    private bool StormDone(ProjectDef repair)
    {
        if (StormRules.Of(_content, repair.Id) is not { } p) return false;
        var step = StormRules.Step(Sim.State, p);
        if (step is null || !Sim.StormStep(p.Id, StormKit(repair))) return false;
        Worked(step.Minutes);
        if (step is { Kind: StepKind.Test, Reads: { } reads }) _pip.Say($"The test set reads {reads}.");
        _pip.Spot(step.Verb);
        if (!StormRules.IsDown(Sim.State, p.Id)) { Sfx.Play("work.done"); RefreshIdleScreens(); }
        SyncStorms();
        return true;
    }

    /// <summary>A site for each town the storm has cut off (built the first time, kept and hidden once mended).</summary>
    private void SyncStorms()
    {
        var s = Sim.State;
        foreach (var id in s.Down.Keys)
            if (!_stormSites.ContainsKey(id) && _content.Project(id) is { } p) BuildStormSite(p);
        foreach (var (id, site) in _stormSites)
        {
            bool down = s.Down.TryGetValue(id, out var d);
            var prog = d?.Prog ?? new ProjectProgress();
            int clicks = site.Repair.Steps.Sum(x => x.Clicks);
            int done = site.Repair.Steps.Take(prog.Step).Sum(x => x.Clicks) + prog.Click;
            site.View.Sync(down, prog.Step, started: down, built: !down, waiting: false, clicks == 0 ? 0 : (float)done / clicks, "", "",
                partsHere: false, verb: down && StormVerbs().Live(site.Repair));
            site.View.Visible = down;
            site.Verbs.Sync();
        }
    }

    private void BuildStormSite(ProjectDef p)
    {
        if (_planet.SiteById(p.Site) is not { } place) return;
        var repair = StormRules.RepairDef(p);
        var view = new ProjectSiteView(repair, quest: true, stands: StormPit) { Transform = TownBuilder.Place(_planet, place, (float)repair.East, (float)repair.South) };
        _town.Root.AddChild(view);
        var s = Sim.State;
        view.Spot.Prompt = () => StormRules.Blocked(s, p, StormKit(repair)) is { } why ? $"{repair.Name}: {why}"
            : StormRules.Step(s, p) is { } st ? $"{st.Verb} ({s.Down[p.Id].Prog.Click + 1} of {st.Clicks})" : repair.Name;
        view.Spot.CanUse = () => StormRules.IsDown(s, p.Id) && !StormVerbs().Live(repair) && StormRules.Blocked(s, p, StormKit(repair)) is null;
        view.Spot.HoldSeconds = () => StormRules.IsDown(s, p.Id) && !StormVerbs().Live(repair) && StormRules.Step(s, p) is { } st ? Hold(st.Minutes) : 0f;
        view.Spot.HoldSound = () => StormRules.Step(s, p) is { } st ? SoundCue.ForStep(st.Verb).Hold : "work.tick";
        view.Spot.DoneSound = () => StormRules.Step(s, p) is { } st ? SoundCue.ForStep(st.Verb).Done : "work.done";
        view.Spot.OnUse = () => StormDone(repair);
        WorkPoints.Attach(view.Spot, view.Places);
        var verbs = new VerbSite(view, StormVerbs(), new List<Vector3>());
        view.AddChild(verbs);
        _stormSites[p.Id] = (repair, view, verbs);
    }

    /// <summary>
    /// site.storm-pit as boxes until it is modelled: the town's cable pit with its lid dragged off, the incoming cable's joint
    /// (black and split, gone once made good), the new sleeve (there once made good), a branch across it (cleared with the
    /// damage), and where the hands go: the test set clips on the terminal block, the joint is cut, taped and screwed down.
    /// </summary>
    private static Node3D StormPit()
    {
        var root = new Node3D { Name = "site_storm-pit" };
        var concrete = new Color(0.58f, 0.57f, 0.53f);
        root.AddChild(new LowPoly()
            .Box(new Vector3(0, 0.08f, -0.55f), new Vector3(1.3f, 0.16f, 0.12f), concrete)
            .Box(new Vector3(0, 0.08f, 0.55f), new Vector3(1.3f, 0.16f, 0.12f), concrete)
            .Box(new Vector3(-0.6f, 0.08f, 0), new Vector3(0.12f, 0.16f, 1.0f), concrete)
            .Box(new Vector3(0.6f, 0.08f, 0), new Vector3(0.12f, 0.16f, 1.0f), concrete)
            .Box(new Vector3(0, 0.01f, 0), new Vector3(1.1f, 0.03f, 1.0f), new Color(0.36f, 0.33f, 0.27f))       // muddy water in the bottom
            .Instance("Pit").MadeOf("concrete"));
        var lid = new LowPoly().Box(new Vector3(0, 0.03f, 0), new Vector3(1.2f, 0.06f, 0.9f), concrete * 0.92f)
            .Box(new Vector3(0, 0.065f, 0), new Vector3(0.5f, 0.01f, 0.08f), new Color(0.3f, 0.3f, 0.3f)).Instance("Lid").MadeOf("concrete");
        lid.Position = new Vector3(1.55f, 0, 0.15f); lid.Rotation = new Vector3(0, 0.35f, 0.08f);
        root.AddChild(lid);
        // the incoming cable along the bottom, the terminal block on the back wall where the test set clips on
        root.AddChild(new LowPoly().Box(new Vector3(0, 0.08f, -0.1f), new Vector3(1.3f, 0.06f, 0.06f), new Color(0.1f, 0.1f, 0.1f))
            .Box(new Vector3(-0.25f, 0.22f, -0.47f), new Vector3(0.34f, 0.16f, 0.05f), new Color(0.82f, 0.8f, 0.7f))
            .Box(new Vector3(-0.25f, 0.22f, -0.44f), new Vector3(0.28f, 0.03f, 0.02f), new Color(0.72f, 0.56f, 0.24f)).Instance("Cable"));
        root.AddChild(new LowPoly().Box(new Vector3(0.15f, 0.1f, -0.1f), new Vector3(0.22f, 0.1f, 0.1f), new Color(0.06f, 0.06f, 0.05f))
            .Box(new Vector3(0.15f, 0.16f, -0.06f), new Vector3(0.08f, 0.04f, 0.04f), new Color(0.75f, 0.45f, 0.25f)).Instance("hidden-after-1-joint"));
        root.AddChild(new LowPoly().Box(new Vector3(0.15f, 0.1f, -0.1f), new Vector3(0.3f, 0.12f, 0.12f), new Color(0.2f, 0.21f, 0.23f))
            .Box(new Vector3(0.15f, 0.1f, -0.1f), new Vector3(0.04f, 0.13f, 0.13f), new Color(0.85f, 0.75f, 0.2f)).Instance("shown-after-1-sleeve"));
        // the branch the wind put across it (a gum limb with a few leaves left on)
        var branch = Props.Make("piece.storm-branch", () => new LowPoly()
            .Box(new Vector3(0, 0.12f, 0), new Vector3(2.4f, 0.12f, 0.12f), new Color(0.42f, 0.34f, 0.26f))
            .Box(new Vector3(0.7f, 0.18f, 0.25f), new Vector3(0.7f, 0.06f, 0.06f), new Color(0.42f, 0.34f, 0.26f))
            .Box(new Vector3(1.1f, 0.22f, 0.4f), new Vector3(0.5f, 0.18f, 0.4f), new Color(0.3f, 0.42f, 0.26f))
            .Box(new Vector3(-0.9f, 0.2f, -0.2f), new Vector3(0.4f, 0.16f, 0.35f), new Color(0.32f, 0.44f, 0.27f)).Instance("Branch"));
        branch.Name = "hidden-after-1-branch";
        branch.Position = new Vector3(-0.2f, 0, 0.35f); branch.Rotation = new Vector3(0, 0.4f, 0);
        root.AddChild(branch);
        foreach (var (name, at) in new[] { ("wp-s0-01-clip", new Vector3(-0.25f, 0.22f, -0.42f)),
                                           ("wp-s1-01-cut", new Vector3(0.05f, 0.14f, -0.04f)), ("wp-s1-02-tape", new Vector3(0.2f, 0.14f, -0.04f)), ("wp-s1-03-screw", new Vector3(0.3f, 0.12f, -0.04f)),
                                           ("wp-s2-01-clip", new Vector3(-0.25f, 0.22f, -0.42f)) })
            root.AddChild(new Node3D { Name = name, Position = at });
        return root;
    }

    /// <summary>--shots=storm (DP5): the town in a gale, the radio's dial lit, a town's cable pit as the storm left it and as mended.</summary>
    private async Task StormShots(Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var hq = _town.Centre;
        await shot("-storm-clear", TownBuilder.Place(_planet, 22, 40, 0, 7).Origin, hq + hq.Normalized() * 2, null);
        _stormForced = 1f; _stormLevel = 1f; _sky.Storm = 1f;
        _slowTick = 0; await Frames(6);
        await shot("-storm-town", TownBuilder.Place(_planet, 22, 40, 0, 7).Origin, hq + hq.Normalized() * 2, null);
        await shot("-storm-radio", _town.Hq.ToGlobal(new Vector3(1.6f, 1.95f, 1.5f)), _town.Hq.ToGlobal(new Vector3(2.85f, 2.2f, 1.8f)), null);
        var s = Sim.State;
        var p = _content.Project("proj-millbrook")!;
        s.Down[p.Id] = new SiteDown { Day = s.Day, Damage = "a tree came down across the cable route" };
        SyncStorms();
        await Frames(4);
        var view = _stormSites[p.Id].View;
        GD.Print($"STORM site {p.Id}: {view.Spot.Prompt()} | guidance: {Guidance.Next(s, _content).Text}");
        await shot("-storm-pit", view.ToGlobal(new Vector3(-1.2f, 1.75f, 2.8f)), view.ToGlobal(new Vector3(0.1f, 0.1f, 0)), null);
        int clicks = StormRules.RepairDef(p).Steps.Sum(x => x.Clicks);
        for (int i = 0; i < clicks; i++) StormRules.Do(s, _content, p, Tools.All);
        _stormForced = 0f; _stormLevel = 0f; _sky.Storm = 0f;
        _stormSites[p.Id].View.Visible = true;   // shown once more, mended, for the picture
        s.Down[p.Id] = new SiteDown { Day = s.Day, Prog = new ProjectProgress { Step = 2 } };
        SyncStorms();
        await Frames(4);
        await shot("-storm-mended", view.ToGlobal(new Vector3(-1.2f, 1.75f, 2.8f)), view.ToGlobal(new Vector3(0.1f, 0.1f, 0)), null);
        s.Down.Remove(p.Id);
        GD.Print("STORM log: " + string.Join(" | ", s.Log.TakeLast(2).Select(e => e.Text)));
    }
}
