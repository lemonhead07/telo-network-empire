using Godot;
using Telo.Game.Audio;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Game.World.Verbs;
using Telo.Sim.Content;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// Strange jobs in the world (QU1, D69, docs/STRANGE_JOBS.md; the rules are Town/QuestRules). Each part outdoors is a site built from
/// HO2's verb sites (World/Verbs/): what stands there (a labelled box until modelled), its steps played by the same verbs and work
/// points as a project's, and the person who tells their side or asks the question standing beside it (E on them, R for the other
/// answer). A part indoors is the odd-job rug in that house. The message waits on the answering machine, or the giver at their door;
/// the notebook's Strange jobs page says what's open and where; writing it up there puts its keepsake on the shelf under the window.
/// Nothing floats and nothing stops the clock (D51).
/// </summary>
public partial class GameRoot
{
    /// <summary>One outdoor part's site, built once its job is taken (its cast decides where).</summary>
    private sealed class QuestSite
    {
        public required QuestDef Quest { get; init; }
        public required int Index { get; init; }
        public required ProjectDef Def { get; init; }
        public required ProjectSiteView View { get; init; }
        public required VerbSite Verbs { get; init; }
        public Node3D? Person { get; init; }
        public Interactable? PersonHot { get; init; }
        public LotView? PersonsHouse { get; init; }
        public QuestPartDef Part => Quest.Parts[Index];
    }

    private readonly Dictionary<string, QuestSite> _questSites = new();
    private readonly List<(QuestDef Quest, Node3D Thing, Interactable Hot)> _keepsakes = new();
    private VerbWorld? _questVerbs;
    /// <summary>The door job PIP last mentioned (said once each time one is offered).</summary>
    private string? _questMentioned;

    private QuestDef? QuestOf(ProjectDef def) => _content.Quest(def.Id[..Math.Max(0, def.Id.IndexOf(':'))]);
    private int PartOf(QuestDef q, ProjectDef def) => q.Parts.FindIndex(p => def.Id == $"{q.Id}:{p.Id}");

    /// <summary>This part is the one under way, its person heard and its question answered: the verbs and points may play it.</summary>
    private bool QuestPartLive(QuestDef q, int index) =>
        QuestRules.StateOf(Sim.State, q.Id) is { Stage: QuestStage.Under } st && st.Part == index && !QuestRules.Listening(Sim.State, q) && !QuestRules.Asking(Sim.State, q);

    private VerbWorld QuestVerbs() => _questVerbs ??= new VerbWorld
    {
        State = () => Sim.State, Hand = _verbHand,
        Blocked = def => QuestOf(def) is { } q ? QuestRules.Blocked(Sim.State, _content, q, QuestKit(def)) : "done",
        Hold = minutes => Hold(minutes),
        Done = (def, _) => QuestDone(def),
        Holding = () => _cargo.Held?.Tool ?? Tools.None,
        StowPole = () => { },
        Pole = () => null,
        Feet = () => _player.GlobalPosition,
        KitEverywhere = () => _kitEverywhere,
        Body = () => _player,   // the climb (QU2: Gerald's pole, the mast in the Tree in the Way)
        // a part's progress is the job's while it is the part under way; earlier parts are finished, later ones not begun
        ProgressOf = def => QuestOf(def) is { } q && QuestPartLive(q, PartOf(q, def)) ? Sim.State.Quests[q.Id].Prog : null,
        BuiltOf = def => QuestOf(def) is { } q && QuestRules.StateOf(Sim.State, q.Id) is { } st
            && (st.Stage is QuestStage.WriteUp or QuestStage.Done || st.Part > PartOf(q, def)),
        MinutesOf = def => QuestOf(def) is { } q ? QuestRules.Minutes(Sim.State, q) : 0,
    };

    /// <summary>The kit to hand for a strange job's step: what's in reach, and the step's own kit while you hold its end.</summary>
    private Tools QuestKit(ProjectDef def)
    {
        var kit = KitOnSite();
        if (_verbHand.HoldsFor(def.Id) && QuestOf(def) is { } q && QuestRules.Step(Sim.State, q) is { } st) kit |= Telo.Sim.Build.ProjectRules.NeedsOf(st);
        return kit;
    }

    /// <summary>
    /// One click of a strange job's step, at its points or by a verb: the rules, then its minutes pass (TIME2), then PIP says what a
    /// test read and, when the part is done, where the job goes next.
    /// </summary>
    private bool QuestDone(ProjectDef def)
    {
        if (QuestOf(def) is not { } q) return false;
        var s = Sim.State;
        var step = QuestRules.Step(s, q);
        int part = s.Quests[q.Id].Part, minutes = QuestRules.Minutes(s, q);
        if (!Sim.QuestStep(q.Id, QuestKit(def))) return false;
        Worked(minutes);
        if (step is { Kind: StepKind.Test, Reads: { } reads }) _pip.Say($"The {(reads.StartsWith("high") || reads.StartsWith("low") ? "insulation tester" : "test set")} reads {QuestRules.Words(s, _content, q, reads)}.");
        if (step is not null) _pip.Spot(step.Verb);
        QuestMoved(q, part);
        return true;
    }

    /// <summary>After a step: the next part's story on the phone, or "write it up".</summary>
    private void QuestMoved(QuestDef q, int partBefore)
    {
        var s = Sim.State;
        if (QuestRules.StateOf(s, q.Id) is not { } st) return;
        if (st.Stage == QuestStage.WriteUp) { _pip.Say($"{q.Name}: that's it put right. Last thing: write it up in the notebook on your desk."); _pip.Once("questwrite"); }
        else if (st.Part != partBefore && QuestRules.Part(s, q) is { } next) _pip.Say(QuestRules.Words(s, _content, q, next.Person is null ? next.Story : $"Next: {next.Where}."));
        SyncQuests();
    }

    /// <summary>The answering machine has a strange job's message waiting, besides any enquiries.</summary>
    private int MessagesOnMachine => Sim.State.MessagesWaiting + (QuestRules.OnMachine(Sim.State, _content) is null ? 0 : 1);

    /// <summary>Play the strange job's message first, if there is one: you've heard it, so it's yours (it waits in the notebook too).</summary>
    private bool PlayQuestMessage()
    {
        if (QuestRules.OnMachine(Sim.State, _content) is not { } q) return false;
        Sfx.Play("am.beep", _answering?.GlobalPosition);
        if (!Sim.TakeQuest(q.Id)) return false;
        _pip.Say(QuestRules.Words(Sim.State, _content, q, q.Message), "am.beep");
        _pip.Once("quest");
        SyncQuests();
        return true;
    }

    /// <summary>
    /// A strange job at this door (LotAction, before the ordinary work): the giver waiting to tell you about it, or an indoors part
    /// on their rug. Null when there's none here.
    /// </summary>
    private (string Prompt, Action? Use)? QuestAtDoor(LotDef lot)
    {
        var s = Sim.State;
        if (QuestRules.AtDoor(s, _content, lot.Id) is { } offered)
            return ($"{Telo.Sim.Town.PeopleRules.NameOf(lot)} wants a word: a strange job ({offered.Name}). Hear them out", () =>
            {
                Sfx.Play("door.knock", DoorAt(lot));
                if (!Sim.TakeQuest(offered.Id)) return;
                _pip.Say(QuestRules.Words(s, _content, offered, offered.Message));
                _pip.Once("quest");
                SyncQuests();
            });
        if (QuestRules.Open(s, _content) is not { } q || QuestRules.Part(s, q) is not { Indoors: true } part || QuestRules.Lot(s, q, part.At!) != lot.Id) return null;
        if (_oddJobs.TryGetValue(lot.Id, out var doing))
            return ($"{q.Name}: {(doing.Task.Next is { } n ? Telo.Sim.Core.Words.Mid(n.Verb) : "hand it back")} (indoors, on the rug)", null);
        if (_town.Lots.FirstOrDefault(l => l.Lot.Id == lot.Id) is not { Install: not null } home) return null;
        return ($"{q.Name}: {Telo.Sim.Town.PeopleRules.NameOf(lot)} lets you in. Bring the toolbox", () => StartQuestBench(home, q, part));
    }

    /// <summary>An indoors part: its steps on the rug in their front room (the odd-job bench), handed back to finish the part.</summary>
    private void StartQuestBench(LotView view, QuestDef q, QuestPartDef part)
    {
        var task = new Telo.Sim.Minigames.OddJob.OddJobTask(q.Id, q.Name, 1,
            QuestRules.BenchSteps(part).Select(st => st with { Verb = QuestRules.Words(Sim.State, _content, q, st.Verb) }).ToList());
        int index = Sim.State.Quests[q.Id].Part;
        StartBenchJob(view, task, "quest", q.Id, new Color(0.86f, 0.8f, 0.64f), $"Hand it back to {view.Lot.Resident}",
            _ => { int before = Sim.State.Quests[q.Id].Part; if (Sim.QuestBenchDone(q.Id)) QuestMoved(q, before); },
            () => QuestRules.Open(Sim.State, _content)?.Id == q.Id && Sim.State.Quests[q.Id].Part == index, "questrug", thump: false);
        _pip.Say(QuestRules.Words(Sim.State, _content, q, part.Story));
    }

    // ---- the sites ---------------------------------------------------------------------------------------

    /// <summary>Build the outdoor parts of every job taken (once, where its cast puts them), and lay out each from the rules.</summary>
    private void SyncQuests()
    {
        var s = Sim.State;
        foreach (var q in _content.Quests)
        {
            if (QuestRules.StateOf(s, q.Id) is not { } st) continue;
            if (st.Stage == QuestStage.Offered)
            {
                // a giver at their door: PIP mentions it once, the morning it happens
                if (q.Delivery == QuestDelivery.Door && _questMentioned != q.Id)
                {
                    _questMentioned = q.Id;
                    _pip.Say($"{QuestRules.Who(s, _content, q, "giver")} was asking after you in the street. Something odd about their phone. They're at home.");
                }
                continue;
            }
            for (int i = 0; i < q.Parts.Count; i++)
                if (!q.Parts[i].Indoors && !_questSites.ContainsKey($"{q.Id}:{q.Parts[i].Id}")) BuildQuestSite(q, i, st.Cast);
        }
        foreach (var site in _questSites.Values) SyncQuestSite(site);
        SyncShelf();
    }

    private void BuildQuestSite(QuestDef q, int index, int cast)
    {
        var part = q.Parts[index];
        var def = QuestRules.Site(q, part, cast);
        var view = new ProjectSiteView(def, quest: true, stands: QuestModel(part.Model));
        if (part.Model == "keep.party-bell" && Props.HasModel("keep.party-bell") && view.Model is { } bell)
        {
            // FULL1 dual-use pivot: shelf model rests at y=0, rear z=-0.04; mount flush on front wall conduit here
            bell.Position = new Vector3(0, 1.37f, 0.54f);
            view.AddChild(new LowPoly().Box(new Vector3(0, 0.90f, 0.52f), new Vector3(0.014f, 0.94f, 0.014f), new Color(0.1f, 0.1f, 0.1f)).Instance("BellConduit"));
        }
        LotView? house = part.At is { } at ? _town.Lots.FirstOrDefault(l => l.Lot.Id == QuestRules.Lot(q, cast, at)) : null;
        if (house is not null)
        {
            // in the house's own space: east and south from its middle, +south out of its front door
            view.Transform = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad((float)part.Yaw)), new Vector3((float)part.East, 0, (float)part.South));
            house.Body.AddChild(view);
        }
        else if (_planet.SiteById(part.Site ?? "") is { } site)
        {
            view.Transform = TownBuilder.Place(_planet, site, (float)part.East, (float)part.South, (float)part.Yaw);
            _town.Root.AddChild(view);
        }
        else { view.Free(); return; }

        var s = Sim.State;
        view.Spot.Prompt = () => QuestRules.Blocked(s, _content, q, QuestKit(def)) is { } why ? $"{q.Name}: {why}"
            : QuestRules.Step(s, q) is { } st ? $"{QuestRules.Words(s, _content, q, st.Verb)} ({s.Quests[q.Id].Prog.Click + 1} of {st.Clicks})" : q.Name;
        view.Spot.CanUse = () => QuestPartLive(q, index) && !QuestVerbs().Live(def) && QuestRules.Blocked(s, _content, q, QuestKit(def)) is null;
        view.Spot.HoldSeconds = () => QuestPartLive(q, index) && !QuestVerbs().Live(def) && s.Quests[q.Id].Prog.WaitUntil <= s.Day && QuestRules.Step(s, q) is { } st ? Hold(st.Minutes) : 0f;
        view.Spot.HoldSound = () => QuestRules.Step(s, q) is { } st ? SoundCue.ForStep(st.Verb).Hold : "work.tick";
        view.Spot.DoneSound = () => QuestRules.Step(s, q) is { } st ? SoundCue.ForStep(st.Verb).Done : "work.done";
        view.Spot.OnUse = () => QuestDone(def);
        WorkPoints.Attach(view.Spot, view.Places);
        var verbs = new VerbSite(view, QuestVerbs(), def.Route.Select(r => new Vector3((float)r[0], 0, (float)r[1])).ToList());
        view.AddChild(verbs);

        // who stands there: the part's person (heard out with E) or the one with a question (E for one answer, R for the other)
        Node3D? person = null;
        Interactable? personHot = null;
        string? role = part.Person ?? part.Choice?.Who;
        LotView? theirs = null;
        if (role is not null)
        {
            string lotId = QuestRules.Lot(q, cast, role);
            theirs = _town.Lots.FirstOrDefault(l => l.Lot.Id == lotId);
            var lot = _content.Lots.GetValueOrDefault(lotId);
            person = Props.Make($"person.res-{lot?.Archetype ?? "family"}", () => Figure(new Color(0.4f, 0.36f, 0.5f)));
            person.Name = "QuestPerson";
            person.Position = new Vector3(1.3f, 0, view.Front + 1.0f);
            person.Rotation = new Vector3(0, -0.5f, 0);   // turned to you as you work, and to the thing
            view.AddChild(person);
            var hot = new Interactable { Name = "Hear", Position = new Vector3(0, 0.95f, 0), CollisionLayer = 0, CollisionMask = 0 };
            hot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.7f, 1.8f, 0.6f) } });
            person.AddChild(hot);
            personHot = hot;
            string Name() => QuestRules.Who(s, _content, q, role);
            bool Mine() => QuestRules.StateOf(s, q.Id) is { Stage: QuestStage.Under } st && st.Part == index;
            hot.Prompt = () => !Mine() ? Name()
                : QuestRules.Listening(s, q) ? $"Hear {Name()} out"
                : QuestRules.Asking(s, q) ? $"{QuestRules.Words(s, _content, q, part.Choice!.Question)} → {Offer(part.Choice.Options[0])}"
                : $"{Name()}, watching you work";
            hot.CanUse = () => Mine() && (QuestRules.Listening(s, q) || QuestRules.Asking(s, q));
            hot.DoneSound = () => "paper.page";   // one press: their story passes its minutes when heard (no bar, HO1)
            hot.OnUse = () =>
            {
                if (!Mine()) return;
                if (QuestRules.Listening(s, q) && Sim.QuestHear(q.Id))
                {
                    Worked(10);
                    _pip.Say(QuestRules.Words(s, _content, q, part.Story));
                    if (part.Gives.Length > 0) _pip.Once("questlist");
                }
                else if (QuestRules.Asking(s, q)) Answer(q, part, 0);
                SyncQuests();
            };
            hot.AltPrompt = () => Mine() && QuestRules.Asking(s, q) && part.Choice!.Options.Count > 1 ? Offer(part.Choice.Options[1]) : null;
            hot.OnAlt = () => { if (Mine() && QuestRules.Asking(s, q)) { Answer(q, part, 1); SyncQuests(); } };
        }
        _questSites[def.Id] = new QuestSite { Quest = q, Index = index, Def = def, View = view, Verbs = verbs, Person = person, PersonHot = personHot, PersonsHouse = theirs };
    }

    /// <summary>An answer as the phone's top line offers it: with its price, and why not when you can't pay it.</summary>
    private string Offer(QuestOptionDef o) => o.Cost <= 0 ? o.Text : Sim.State.Cash >= o.Cost ? $"{o.Text} (${o.Cost})" : $"{o.Text} (${o.Cost}: you haven't got it)";

    private void Answer(QuestDef q, QuestPartDef part, int option)
    {
        var o = part.Choice!.Options[option];
        if (!Sim.QuestChoose(q.Id, o.Id)) return;
        Sfx.Play("paper.page");
        _pip.Say(QuestRules.Words(Sim.State, _content, q, o.Says));
        _pip.Once("questchoice");
    }

    private void SyncQuestSite(QuestSite site)
    {
        var s = Sim.State; var q = site.Quest;
        var st = QuestRules.StateOf(s, q.Id);
        bool open = st is { Stage: not QuestStage.Offered };
        bool built = st is { Stage: QuestStage.WriteUp or QuestStage.Done } || st is not null && st.Part > site.Index;
        bool current = st is { Stage: QuestStage.Under } && st.Part == site.Index;
        bool live = current && QuestPartLive(q, site.Index);
        var prog = current ? st!.Prog : new ProjectProgress();
        int clicks = site.Def.Steps.Sum(x => x.Clicks);
        int done = built ? clicks : current ? site.Def.Steps.Take(prog.Step).Sum(x => x.Clicks) + prog.Click : 0;
        site.View.Sync(open, built ? site.Def.Steps.Count : prog.Step, started: live, built, waiting: current && prog.WaitUntil > s.Day,
            clicks == 0 ? 0 : (float)done / clicks, "", "", partsHere: false, verb: live && QuestVerbs().Live(site.Def));
        site.Verbs.Sync();
        // the person stands there while they've something to say or ask, and while you work the part they gave you
        bool there = current && (QuestRules.Listening(s, q) || QuestRules.Asking(s, q) || !built);
        bool showPerson = there && open;
        if (site.Person is not null) site.Person.Visible = showPerson;
        if (site.PersonHot is not null) site.PersonHot.CollisionLayer = showPerson ? 2u : 0u;
        if (site.PersonsHouse?.Resident is { } inside) inside.Visible = !showPerson;   // not in two places at once
    }

    /// <summary>What a strange job's place has standing there until it is modelled (boxes first, D15).</summary>
    private static Func<Node3D>? QuestModel(string? id) => id switch
    {
        "site.churchyard-terminal" => ChurchyardTerminal,
        "keep.party-bell" => () =>
        {
            // NezTel's bell box on the front wall, and where the test set clips on
            var n = new Node3D { Name = "BellBox" };
            n.AddChild(new LowPoly().Box(new Vector3(0, 1.45f, 0.54f), new Vector3(0.22f, 0.16f, 0.08f), new Color(0.86f, 0.82f, 0.68f))
                .Box(new Vector3(-0.055f, 1.45f, 0.6f), new Vector3(0.07f, 0.07f, 0.03f), new Color(0.78f, 0.62f, 0.25f))
                .Box(new Vector3(0.055f, 1.45f, 0.6f), new Vector3(0.07f, 0.07f, 0.03f), new Color(0.78f, 0.62f, 0.25f))
                .Box(new Vector3(0, 0.95f, 0.52f), new Vector3(0.012f, 0.95f, 0.012f), new Color(0.1f, 0.1f, 0.1f)).Instance("keep.party-bell"));
            n.AddChild(new Node3D { Name = "wp-s0-01-clip", Position = new Vector3(0, 1.32f, 0.6f) });
            return n;
        },
        "site.chewed-pole" => ChewedPole,
        "site.gum-tree" => () => new LowPoly()
            .Cylinder(new Vector3(0, 0, 0), 0.26f, 0.16f, 5.2f, 6, new Color(0.78f, 0.74f, 0.66f))   // pale gum bark
            .Box(new Vector3(0.8f, 4.3f, 0), new Vector3(1.7f, 0.16f, 0.16f), new Color(0.74f, 0.7f, 0.62f))
            .Gem(new Vector3(0, 6.3f, 0), 2.0f, 1.6f, 1.2f, 7, new Color(0.34f, 0.47f, 0.32f))
            .Gem(new Vector3(1.5f, 4.9f, 0.3f), 1.2f, 0.9f, 0.7f, 6, new Color(0.42f, 0.56f, 0.36f))   // the new leaves, into the beam
            .Gem(new Vector3(-1.1f, 5.4f, -0.4f), 1.1f, 0.8f, 0.7f, 6, new Color(0.3f, 0.43f, 0.29f))
            .Box(new Vector3(-0.6f, 1.6f, 0.6f), new Vector3(0.5f, 0.05f, 0.18f), new Color(0.45f, 0.32f, 0.2f)).Instance("site.gum-tree"),   // and the swing
        "site.phone-box" => () => new LowPoly()
            .Box(new Vector3(0, 1.2f, 0), new Vector3(0.95f, 2.4f, 0.95f), new Color(0.72f, 0.16f, 0.14f))
            .Box(new Vector3(0, 1.4f, 0.48f), new Vector3(0.7f, 1.3f, 0.02f), new Color(0.75f, 0.85f, 0.9f))
            .Box(new Vector3(0, 2.3f, 0.49f), new Vector3(0.6f, 0.12f, 0.02f), new Color(0.95f, 0.95f, 0.9f))
            .Box(new Vector3(0.2f, 1.1f, 0.5f), new Vector3(0.16f, 0.1f, 0.01f), new Color(0.98f, 0.92f, 0.5f)).Instance("site.phone-box"),   // the DIAL-A-STORY card
        "site.buoy" => () => new LowPoly()
            .Cylinder(new Vector3(0, 0, 0), 0.32f, 0.32f, 0.5f, 8, new Color(0.8f, 0.18f, 0.14f))
            .Cylinder(new Vector3(0, 0.5f, 0), 0.32f, 0.3f, 0.14f, 8, new Color(0.95f, 0.95f, 0.92f))
            .Cylinder(new Vector3(0, 0.64f, 0), 0.3f, 0.08f, 0.3f, 8, new Color(0.8f, 0.18f, 0.14f))
            .Cylinder(new Vector3(0.55f, 0, 0.1f), 0.22f, 0.22f, 0.08f, 8, new Color(0.75f, 0.66f, 0.45f)).Instance("site.buoy"),   // its line, coiled
        "site.beige-box" => () => new LowPoly()
            .Box(new Vector3(-0.36f, 0.68f, -0.2f), new Vector3(0.05f, 1.36f, 0.05f), new Color(0.36f, 0.27f, 0.18f))   // two posts at the back
            .Box(new Vector3(0.36f, 0.68f, -0.2f), new Vector3(0.05f, 1.36f, 0.05f), new Color(0.36f, 0.27f, 0.18f))
            .Box(new Vector3(0, 0.9f, 0), new Vector3(0.8f, 0.04f, 0.4f), new Color(0.45f, 0.34f, 0.22f))   // its shelf
            .Box(new Vector3(0, 1.36f, 0), new Vector3(0.95f, 0.05f, 0.6f), new Color(0.6f, 0.62f, 0.62f))   // the tin roof, below the eye so you see it
            .Box(new Vector3(0, 1.02f, 0), new Vector3(0.42f, 0.2f, 0.34f), new Color(0.82f, 0.77f, 0.64f))   // the box
            .Box(new Vector3(0.12f, 1.0f, 0.172f), new Vector3(0.03f, 0.03f, 0.01f), new Color(0.2f, 0.9f, 0.3f))   // its lamp, on since 1987
            .Box(new Vector3(-0.06f, 1.06f, 0.172f), new Vector3(0.2f, 0.05f, 0.006f), new Color(0.95f, 0.95f, 0.9f))   // DO NOT TURN OFF, T.O.
            .Box(new Vector3(-0.1f, 0.96f, -0.3f), new Vector3(0.03f, 0.03f, 0.4f), new Color(0.08f, 0.08f, 0.08f)).Instance("site.beige-box"),   // its leads, into the wall
        "site.pit-lid" => () =>
        {
            var n = new Node3D { Name = "PitLid" };
            n.AddChild(new LowPoly().Box(new Vector3(0, 0.04f, 0), new Vector3(0.8f, 0.08f, 0.6f), new Color(0.3f, 0.3f, 0.3f))
                .Box(new Vector3(0, 0.085f, 0), new Vector3(0.7f, 0.02f, 0.5f), new Color(0.24f, 0.24f, 0.25f)).Instance("hidden-after-0-lid").MadeOf("metal"));
            n.AddChild(new LowPoly().Box(new Vector3(0.6f, 0.03f, 0.1f), new Vector3(0.7f, 0.06f, 0.5f), new Color(0.24f, 0.24f, 0.25f))
                .Box(new Vector3(-0.1f, 0.1f, 0), new Vector3(0.26f, 0.2f, 0.18f), new Color(0.2f, 0.17f, 0.14f)).Instance("shown-after-0-coil-out"));
            n.AddChild(new Node3D { Name = "wp-s0-01-cut", Position = new Vector3(0, 0.1f, 0.1f) });
            return n;
        },
        _ => null,
    };

    /// <summary>site.chewed-pole as boxes: the pole outside the Drover's Arms, its crossarm, the chewed cable and Gerald on top.</summary>
    private static Node3D ChewedPole()
    {
        var root = new Node3D { Name = "site_chewed-pole" };
        var wood = new Color(0.36f, 0.27f, 0.18f);
        root.AddChild(new LowPoly().Box(new Vector3(0, 2.5f, 0), new Vector3(0.22f, 5.0f, 0.22f), wood)
            .Box(new Vector3(0, 4.6f, 0), new Vector3(1.2f, 0.12f, 0.12f), wood).Instance("Pole").MadeOf("wood"));
        root.AddChild(new LowPoly().Box(new Vector3(0, 4.45f, 0.14f), new Vector3(2.6f, 0.05f, 0.05f), new Color(0.08f, 0.08f, 0.08f))
            .Box(new Vector3(0.25f, 4.45f, 0.14f), new Vector3(0.12f, 0.06f, 0.06f), new Color(0.72f, 0.45f, 0.2f)).Instance("Cable"));   // copper showing where he's been
        root.AddChild(new LowPoly().Box(new Vector3(0.4f, 4.77f, 0), new Vector3(0.12f, 0.22f, 0.14f), new Color(0.95f, 0.95f, 0.92f))
            .Box(new Vector3(0.4f, 4.93f, 0.02f), new Vector3(0.09f, 0.1f, 0.1f), new Color(0.96f, 0.96f, 0.93f))
            .Box(new Vector3(0.4f, 5.02f, -0.02f), new Vector3(0.03f, 0.1f, 0.08f), new Color(0.98f, 0.85f, 0.2f)).Instance("Gerald"));
        root.AddChild(new LowPoly().Box(new Vector3(0.25f, 4.45f, 0.14f), new Vector3(0.16f, 0.09f, 0.09f), new Color(0.15f, 0.15f, 0.16f)).Instance("shown-after-1-sleeve"));
        return root;
    }

    /// <summary>
    /// site.churchyard-terminal as boxes: a stretch of churchyard wall, a pole leaning by it with NezTel's old cast terminal, the
    /// joint (out once opened), the frog (there once opened), the new sleeve (there once re-made), and where the hands go.
    /// </summary>
    private static Node3D ChurchyardTerminal()
    {
        var root = new Node3D { Name = "site_churchyard-terminal" };
        var stone = new Color(0.55f, 0.53f, 0.48f);
        root.AddChild(new LowPoly().Box(new Vector3(0, 0.55f, -0.35f), new Vector3(4.0f, 1.1f, 0.45f), stone)
            .Box(new Vector3(0, 1.14f, -0.35f), new Vector3(4.1f, 0.1f, 0.55f), stone * 0.9f)
            .Box(new Vector3(-1.3f, 1.25f, -0.35f), new Vector3(0.9f, 0.25f, 0.5f), new Color(0.22f, 0.38f, 0.2f)).Instance("Wall").MadeOf("stone"));
        var pole = new LowPoly().Box(new Vector3(0, 1.7f, 0), new Vector3(0.2f, 3.4f, 0.2f), new Color(0.36f, 0.27f, 0.18f))
            .Box(new Vector3(0, 3.1f, 0), new Vector3(0.9f, 0.1f, 0.1f), new Color(0.36f, 0.27f, 0.18f)).Instance("Pole").MadeOf("wood");
        pole.Rotation = new Vector3(0, 0, 0.07f);   // leaning, like it's listening
        root.AddChild(pole);
        root.AddChild(new LowPoly().Box(new Vector3(0.1f, 1.45f, 0.16f), new Vector3(0.3f, 0.36f, 0.14f), new Color(0.4f, 0.42f, 0.42f))
            .Box(new Vector3(0.1f, 1.66f, 0.16f), new Vector3(0.34f, 0.06f, 0.18f), new Color(0.35f, 0.37f, 0.37f))
            .Box(new Vector3(0.1f, 0.8f, 0.14f), new Vector3(0.025f, 1.0f, 0.025f), new Color(0.08f, 0.08f, 0.08f)).Instance("Terminal").MadeOf("metal"));
        var joint = new LowPoly().Box(new Vector3(0.1f, 1.18f, 0.26f), new Vector3(0.08f, 0.16f, 0.08f), new Color(0.06f, 0.06f, 0.05f)).Instance("hidden-after-0-joint");
        root.AddChild(joint);
        var frog = new LowPoly().Box(new Vector3(0.55f, 1.24f, -0.25f), new Vector3(0.1f, 0.05f, 0.12f), new Color(0.3f, 0.5f, 0.22f))
            .Box(new Vector3(0.55f, 1.28f, -0.21f), new Vector3(0.06f, 0.04f, 0.05f), new Color(0.32f, 0.54f, 0.24f)).Instance("shown-after-0-frog");
        root.AddChild(frog);
        root.AddChild(new LowPoly().Box(new Vector3(0.1f, 1.18f, 0.26f), new Vector3(0.07f, 0.22f, 0.07f), new Color(0.15f, 0.15f, 0.16f)).Instance("shown-after-1-sleeve"));
        foreach (var (name, at) in new[] { ("wp-s0-01-screw", new Vector3(0.1f, 1.45f, 0.25f)), ("wp-s0-02-cut", new Vector3(0.1f, 1.2f, 0.32f)),
                                           ("wp-s1-01-cut", new Vector3(0.05f, 1.22f, 0.32f)), ("wp-s1-02-tape", new Vector3(0.14f, 1.16f, 0.32f)), ("wp-s1-03-screw", new Vector3(0.1f, 1.45f, 0.25f)),
                                           ("wp-s2-01-check", new Vector3(0.1f, 1.4f, 0.26f)) })
            root.AddChild(new Node3D { Name = name, Position = at });
        return root;
    }

    /// <summary>A plain standing person, for a role whose household has no model yet.</summary>
    private static Node3D Figure(Color coat) => new LowPoly()
        .Box(new Vector3(-0.1f, 0.42f, 0), new Vector3(0.16f, 0.84f, 0.2f), new Color(0.25f, 0.24f, 0.28f))
        .Box(new Vector3(0.1f, 0.42f, 0), new Vector3(0.16f, 0.84f, 0.2f), new Color(0.25f, 0.24f, 0.28f))
        .Box(new Vector3(0, 1.14f, 0), new Vector3(0.46f, 0.62f, 0.26f), coat)
        .Box(new Vector3(0, 1.6f, 0), new Vector3(0.24f, 0.26f, 0.24f), new Color(0.8f, 0.62f, 0.5f)).Instance("Person");

    // ---- the notebook and the shelf ---------------------------------------------------------------------

    /// <summary>E on the notebook: a job waiting to be written up is written up first, and the notebook opens at its page.</summary>
    private void UseNotebook()
    {
        if (QuestRules.ToWriteUp(Sim.State, _content) is { } q && Sim.QuestWriteUp(q.Id) is { } end)
        {
            Sfx.Play("paper.page");
            _notebook.ShowQuest(q.Id);
            _pip.Say(QuestRules.Words(Sim.State, _content, q, end.Text));
            _pip.Once("keepsake");
            SyncShelf();
        }
        Lift(_notebookPaper);
    }

    /// <summary>The keepsake shelf under the window (room.keepsake-shelf): each job's keepsake stands there once it's written up.</summary>
    private void BuildShelf(Node3D room)
    {
        var shelf = new Node3D { Name = "KeepsakeShelf", Position = new Vector3(RoomBuilder.W / 2 - 0.06f, 1.0f, 0.8f), RotationDegrees = new Vector3(0, -90, 0) };
        room.AddChild(shelf);
        shelf.AddChild(Props.Make("room.keepsake-shelf", () => new LowPoly()
            .Box(new Vector3(0, 0, 0.1f), new Vector3(0.9f, 0.03f, 0.2f), new Color(0.72f, 0.58f, 0.38f))
            .Box(new Vector3(-0.35f, -0.08f, 0.03f), new Vector3(0.03f, 0.14f, 0.04f), new Color(0.12f, 0.12f, 0.12f))
            .Box(new Vector3(0.35f, -0.08f, 0.03f), new Vector3(0.03f, 0.14f, 0.04f), new Color(0.12f, 0.12f, 0.12f))
            .Box(new Vector3(0, 0.002f, 0.199f), new Vector3(0.86f, 0.02f, 0.004f), new Color(0.3f, 0.24f, 0.16f)).Instance("room.keepsake-shelf")));
        int total = _content.Quests.Count;
        int backCount = (total + 1) / 2;
        int frontCount = total - backCount;
        int k = 0;
        foreach (var q in _content.Quests)
        {
            var thing = Props.Make(q.Keepsake, () => Keepsake(q.Keepsake));
            // RICH2: stagger across two balanced rows fitting 13+ keepsakes cleanly inside the 1.16 m oak shelf ([-0.49, +0.49])
            bool back = k < backCount;
            int rowCount = back ? backCount : frontCount;
            int col = back ? k : k - backCount; k++;
            float span = rowCount <= 1 ? 0f : 1.04f;
            float x = rowCount <= 1 ? 0f : -span * 0.5f + span * col / (rowCount - 1);
            if (!back && frontCount < backCount) x = rowCount <= 1 ? 0f : -(span * 0.86f) * 0.5f + (span * 0.86f) * col / (rowCount - 1);
            thing.Position = new Vector3(x, 0.015f, back ? 0.06f : 0.15f);
            thing.Visible = false;
            shelf.AddChild(thing);
            var hot = new Interactable { Name = "Keepsake", Position = new Vector3(0, 0.08f, 0), CollisionLayer = 0, CollisionMask = 0 };
            hot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.24f, 0.2f, 0.2f) } });
            hot.Prompt = () => $"{Props.Catalog.Get(q.Keepsake)?.Name ?? q.Keepsake}: {q.Name}. Read the field note";
            hot.OnUse = () => { _notebook.ShowQuest(q.Id); Lift(_notebookPaper); };
            thing.AddChild(hot);
            _keepsakes.Add((q, thing, hot));
        }
    }

    private void SyncShelf()
    {
        foreach (var (q, thing, hot) in _keepsakes)
        {
            bool done = QuestRules.Done(Sim.State, q.Id);
            thing.Visible = done;
            hot.CollisionLayer = done ? 2u : 0u;
        }
    }

    /// <summary>The keepsakes as boxes until modelled: the jam jar with the joint in it, NezTel's twin-gong bell.</summary>
    private static Node3D Keepsake(string id) => id switch
    {
        "keep.joint-jar" => new LowPoly().Box(new Vector3(0, 0.06f, 0), new Vector3(0.09f, 0.12f, 0.09f), new Color(0.75f, 0.85f, 0.85f))
            .Box(new Vector3(0, 0.125f, 0), new Vector3(0.095f, 0.02f, 0.095f), new Color(0.75f, 0.2f, 0.2f))
            .Box(new Vector3(0, 0.045f, 0), new Vector3(0.04f, 0.07f, 0.04f), new Color(0.06f, 0.06f, 0.05f)).Instance(id),
        "keep.party-bell" => new LowPoly().Box(new Vector3(0, 0.08f, 0), new Vector3(0.22f, 0.16f, 0.08f), new Color(0.86f, 0.82f, 0.68f))
            .Box(new Vector3(-0.055f, 0.08f, 0.045f), new Vector3(0.07f, 0.07f, 0.03f), new Color(0.78f, 0.62f, 0.25f))
            .Box(new Vector3(0.055f, 0.08f, 0.045f), new Vector3(0.07f, 0.07f, 0.03f), new Color(0.78f, 0.62f, 0.25f)).Instance(id),
        "keep.crest-feather" => new LowPoly().Box(new Vector3(0, 0.08f, 0), new Vector3(0.025f, 0.16f, 0.01f), new Color(0.98f, 0.85f, 0.2f))
            .Box(new Vector3(0, 0.005f, 0), new Vector3(0.05f, 0.01f, 0.05f), new Color(0.3f, 0.24f, 0.16f)).Instance(id),
        "keep.child-drawing" => new LowPoly().Box(new Vector3(0, 0.06f, 0), new Vector3(0.16f, 0.12f, 0.012f), new Color(0.95f, 0.93f, 0.86f))
            .Box(new Vector3(0, 0.06f, 0.008f), new Vector3(0.1f, 0.06f, 0.004f), new Color(0.3f, 0.45f, 0.75f))
            .Box(new Vector3(-0.02f, 0.07f, 0.011f), new Vector3(0.015f, 0.015f, 0.003f), new Color(0.9f, 0.2f, 0.2f))
            .Box(new Vector3(0.02f, 0.07f, 0.011f), new Vector3(0.015f, 0.015f, 0.003f), new Color(0.9f, 0.2f, 0.2f)).Instance(id),
        "keep.logbook-page" => new LowPoly().Box(new Vector3(0, 0.08f, 0), new Vector3(0.12f, 0.16f, 0.01f), new Color(0.82f, 0.84f, 0.95f))
            .Box(new Vector3(0, 0.155f, 0.006f), new Vector3(0.05f, 0.02f, 0.008f), new Color(0.6f, 0.6f, 0.62f)).Instance(id),
        "keep.branch-slice" => new LowPoly().Box(new Vector3(0, 0.06f, 0), new Vector3(0.12f, 0.12f, 0.03f), new Color(0.7f, 0.55f, 0.38f))
            .Box(new Vector3(0, 0.06f, 0.016f), new Vector3(0.08f, 0.08f, 0.002f), new Color(0.82f, 0.68f, 0.5f)).Instance(id),
        "keep.shark-tooth" => new LowPoly().Box(new Vector3(0, 0.02f, 0), new Vector3(0.16f, 0.035f, 0.035f), new Color(0.08f, 0.08f, 0.08f))
            .Box(new Vector3(0.02f, 0.045f, 0), new Vector3(0.025f, 0.03f, 0.012f), new Color(0.95f, 0.94f, 0.88f)).Instance(id),
        "keep.crew-thermos" => new LowPoly().Box(new Vector3(0, 0.09f, 0), new Vector3(0.075f, 0.18f, 0.075f), new Color(0.6f, 0.15f, 0.15f))
            .Box(new Vector3(0, 0.11f, 0), new Vector3(0.078f, 0.025f, 0.078f), new Color(0.15f, 0.35f, 0.2f))
            .Box(new Vector3(0, 0.19f, 0), new Vector3(0.065f, 0.03f, 0.065f), new Color(0.6f, 0.6f, 0.62f)).Instance(id),
        "keep.name-plate" => new LowPoly().Box(new Vector3(0, 0.025f, 0), new Vector3(0.12f, 0.05f, 0.012f), new Color(0.8f, 0.64f, 0.28f))
            .Box(new Vector3(0, 0.025f, 0.007f), new Vector3(0.08f, 0.012f, 0.003f), new Color(0.3f, 0.24f, 0.12f)).Instance(id),
        _ => Props.Box(id),
    };
}
