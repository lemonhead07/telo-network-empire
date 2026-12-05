using Godot;
using Telo.Game.World;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Net;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// --shots=quests (QU1): every part of every strange job, from the player's own eyes:
///   xvfb-run -a godot --path game -- --shot=/abs/dir/x.png --shots=quests
/// Sets the town up by decree (the first hour, Church Lane's poles, Mrs. Feeney on the line), then for each job: the message on the
/// machine (or the giver at the door), each part's site with its person or question, each step's points or verb with the test
/// set's reading, the write-up in the notebook in your hands, and the keepsakes on the shelf. Saves x-quest-*.png.
/// The other seven (QU2) go through one walk: their projects built by decree, the job taken, each place photographed as you
/// arrive, its question (answered E), every test's reading, and the field note.
/// </summary>
public partial class GameRoot
{
    private async Task QuestShots(string path)
    {
        _player.Camera.Current = true;
        _holdClock = true; _ignoreHours = true; _kitEverywhere = true;
        _dayClock = DayLengthSeconds * (10.5f - 6f) * 60f / SleepRules.Bedtime;   // mid-morning
        var s = Sim.State; var c = _content;
        int shots = 0;
        while (!Onboarding.Reached(s, c, OnboardingStep.Free)) Sim.GodNextStage(_planet);
        ProjectRules.GodBuild(s, c, c.Project("proj-church-poles")!);
        if (TownRules.CustomerAt(s, "lot-cl-s2") is not { } feeney) feeney = TownRules.SignUp(s, c.Lots["lot-cl-s2"]);
        if (!feeney.SocketFitted) { s.Modems++; TownRules.FitSocket(s, feeney.Id, c); }
        SwitchRules.AutoWire(s, c, feeney, sloppy: false, decree: true);
        God("Church Lane and Mrs. Feeney's line");
        SyncProjects(); SyncHouses(_player.GlobalPosition); SyncQuests();
        await Physics(4);

        async Task Save(string name, string? note = null)
        {
            await Frames(12);
            GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", $"-quest-{name}.png"));
            var focus = _player.Focus;
            GD.Print($"QUESTSHOT {name}: looking at {focus?.Name ?? "nothing"}: {focus?.Prompt() ?? ""}{(note is null ? "" : $" | {note}")}");
            shots++;
        }

        // stand at a point and look at another, both in a node's space (a quest site, the room)
        async Task Look(Node3D space, Vector3 stand, Vector3 look)
        {
            var feet = space.ToGlobal(stand);
            var target = space.ToGlobal(look);
            _player.PlaceAt(feet + space.GlobalBasis.Y * 0.3f, target - feet);
            await Physics(10);
            var eye = _player.Camera.GlobalPosition;
            var v = target - eye;
            float vertical = v.Dot(_player.Up), horiz = (v - _player.Up * vertical).Length();
            _player.Camera.Rotation = new Vector3(Mathf.Clamp(Mathf.Atan2(vertical, horiz), -1.4f, 1.4f), 0, 0);
            await Physics(4);
        }

        QuestSite Site(string quest, string part) => _questSites[$"{quest}:{part}"];
        Interactable? Hot(QuestSite site, string name) => site.Person?.FindChild(name, true, false) as Interactable;
        void Sync() { SyncQuests(); RefreshIdleScreens(); }
        var room = _town.Hq;
        float back = -RoomBuilder.D / 2 + 0.1f;

        // ---- the Ghost of Church Lane ----
        var ghost = c.Quest("quest-ghost-church-lane")!;
        QuestRules.Offer(s, c, ghost, 0);
        Sync();
        await Look(room, new Vector3(0.75f, 0.1f, back + 1.25f), new Vector3(0.72f, 0.8f, back + 0.4f));
        await Save("ghost-machine", $"machine: {MessagesOnMachine} waiting");
        PlayMessages();
        Sync();
        await Physics(4);
        // her list: Mrs. Feeney at her front wall, to be heard out
        var list = Site(ghost.Id, "her-list");
        await Look(list.View, new Vector3(1.6f, 0, list.View.Front + 3.4f), new Vector3(1.0f, 1.2f, list.View.Front + 0.6f));
        await Save("ghost-her-list");
        Hot(list, "Hear")?.OnUse?.Invoke();
        Sync();
        await Physics(3);
        // the insulation tester on her pair where the lead-in comes in: reads low
        await Look(list.View, new Vector3(0.3f, 0, list.View.Front + 1.3f), new Vector3(0, 1.0f, list.View.Front));
        await Save("ghost-test-at-her-wall");
        list.Verbs.Next()?.OnUse?.Invoke();   // the reading: red, and on to the churchyard
        await Save("ghost-test-reads-low", $"part now {s.Quests[ghost.Id].Part}");
        // the churchyard terminal, Father Roe with his question
        var joint = Site(ghost.Id, "the-joint");
        await Look(joint.View, new Vector3(2.6f, 0, 4.0f), new Vector3(0.6f, 1.2f, 0.4f));
        await Save("ghost-churchyard-question");
        Hot(joint, "Hear")?.OnAlt?.Invoke();   // R: thank him, and get on with it
        Sync();
        await Physics(3);
        await Look(joint.View, new Vector3(0.6f, 0, 1.6f), new Vector3(0.1f, 1.3f, 0.2f));
        await Save("ghost-open-the-joint");
        joint.View.Spot.OnUse?.Invoke();   // the old joint out: water, and a frog
        Sync();
        await Physics(2);
        await Save("ghost-frog", $"step {s.Quests[ghost.Id].Prog.Step + 1}");
        joint.View.Spot.OnUse?.Invoke(); joint.View.Spot.OnUse?.Invoke();   // the new joint, in its sleeve
        Sync();
        await Physics(2);
        joint.Verbs.Next()?.OnUse?.Invoke();   // the test again: dry
        Sync();
        await Save("ghost-tests-dry", $"stage {s.Quests[ghost.Id].Stage}");
        // home: write it up in the notebook, read in your hands
        await Look(room, new Vector3(1.85f, 0.1f, back + 1.3f), new Vector3(1.85f, 0.75f, back + 0.5f));
        await Save("ghost-write-it-up");
        UseNotebook();
        await Save("ghost-field-note", $"stage {s.Quests[ghost.Id].Stage}");
        PapersHome();

        // ---- Two Longs and a Short ----
        var party = c.Quest("quest-party-line")!;
        int cast = Math.Max(0, QuestRules.Fits(s, c, party));
        QuestRules.Offer(s, c, party, cast);
        Sync();
        var gus = _town.Lots.First(l => l.Lot.Id == QuestRules.Lot(party, cast, "giver"));
        await Look(gus.Body, new Vector3(0.3f, 0, 5.3f), new Vector3(0, 1.2f, 3.4f));
        await Save("party-at-his-door");
        if (QuestAtDoor(gus.Lot) is { Use: { } take }) take();
        Sync();
        await Physics(3);
        var bell = Site(party.Id, "his-bell");
        await Look(bell.View, new Vector3(-0.3f, 0, bell.View.Front + 1.4f), new Vector3(0, 1.35f, bell.View.Front - 0.05f));
        await Save("party-his-bell");
        bell.Verbs.Next()?.OnUse?.Invoke();   // both bells ring for his ring: red
        await Save("party-his-bell-reads-bad", $"part now {s.Quests[party.Id].Part}");
        // her front room: the bell box on the rug
        var hilde = _town.Lots.First(l => l.Lot.Id == QuestRules.Lot(party, cast, "other"));
        if (QuestAtDoor(hilde.Lot) is { Use: { } inside }) inside();
        await Physics(4);
        await Look(hilde.Body, new Vector3(0.4f, 0.2f, 1.2f), new Vector3(1.5f, 0.3f, -0.9f));
        await Save("party-on-her-rug");
        if (_oddJobs.TryGetValue(hilde.Lot.Id, out var rug))
        {
            while (!rug.Task.Done) rug.Task.Do(Tools.All);
            rug.Bench.OnUse?.Invoke();   // handed back
        }
        Sync();
        UseNotebook();
        await Save("party-field-note", $"stage {s.Quests[party.Id].Stage}");
        PapersHome();

        // ---- the other seven (QU2): each job taken, each place worked through, every test's reading ----
        s.Cash = Math.Max(s.Cash, 5000);   // the answers that cost (a steel guard, a line card, a mast section)
        foreach (var q in c.Quests.Where(q => q.Id is not ("quest-ghost-church-lane" or "quest-party-line")))
        {
            string tag = q.Id["quest-".Length..];
            foreach (var b in q.Opens.Built) if (c.Project(b) is { } pb && !ProjectRules.Done(s, b)) ProjectRules.GodBuild(s, c, pb);
            s.ActIndex = Math.Max(s.ActIndex, q.Act);
            QuestRules.Offer(s, c, q, 0);
            SyncProjects(); Sync();
            await Physics(3);
            var giver = _town.Lots.FirstOrDefault(l => l.Lot.Id == QuestRules.Lot(q, 0, "giver"));
            if (q.Delivery == QuestDelivery.Machine) PlayMessages();
            else if (giver is not null && QuestAtDoor(giver.Lot) is { Use: { } hearIt }) hearIt();
            Sync();
            await Physics(3);
            for (int i = 0; i < q.Parts.Count && s.Quests[q.Id].Stage == QuestStage.Under; i++)
            {
                var part = q.Parts[i];
                if (part.Indoors)
                {
                    var house = _town.Lots.First(l => l.Lot.Id == QuestRules.Lot(q, 0, part.At!));
                    if (QuestAtDoor(house.Lot) is { Use: { } goIn }) goIn();
                    await Physics(4);
                    await Look(house.Body, new Vector3(0.4f, 0.2f, 1.2f), new Vector3(1.5f, 0.3f, -0.9f));
                    await Save($"{tag}-{part.Id}");
                    if (_oddJobs.TryGetValue(house.Lot.Id, out var bench))
                    {
                        while (!bench.Task.Done) bench.Task.Do(Tools.All);
                        bench.Bench.OnUse?.Invoke();
                    }
                    Sync();
                    continue;
                }
                var site = Site(q.Id, part.Id);
                float high = part.Model is "site.chewed-pole" or "site.gum-tree" ? 3.2f : part.Model is "site.pit-lid" ? 0.2f : 1.1f;
                float away = part.Model is "site.gum-tree" ? 9f : part.Model is "site.chewed-pole" ? 6f : 3.4f;
                await Look(site.View, new Vector3(1.4f, 0, site.View.Front + away), new Vector3(0, high, site.View.Front));
                await Save($"{tag}-{part.Id}");
                for (int guard = 0; guard < 60 && s.Quests[q.Id] is { Stage: QuestStage.Under } st && st.Part == i; guard++)
                {
                    if (QuestRules.Listening(s, q)) Hot(site, "Hear")?.OnUse?.Invoke();
                    else if (QuestRules.Asking(s, q))
                    {
                        await Save($"{tag}-{part.Id}-question");
                        Hot(site, "Hear")?.OnUse?.Invoke();   // E: the first answer
                    }
                    else if (st.Prog.WaitUntil > s.Day) Sim.Sleep();
                    else if (QuestRules.Step(s, q) is { } step)
                    {
                        if (site.Verbs.Next() is { } hot) hot.OnUse?.Invoke(); else site.View.Spot.OnUse?.Invoke();
                        if (step.Kind == StepKind.Test) { Sync(); await Save($"{tag}-{part.Id}-reads", step.Reads); }
                    }
                    Sync();
                    await Physics(1);
                }
            }
            UseNotebook();
            await Save($"{tag}-field-note", $"stage {s.Quests[q.Id].Stage}");
            PapersHome();
        }

        // the shelf under the window, every keepsake on it
        SyncShelf();
        await Look(room, new Vector3(1.9f, 0.1f, 0.8f), new Vector3(2.9f, 1.05f, 0.8f));
        await Save("shelf");
        GD.Print($"QUESTSHOTS OK {shots}");
    }
}
