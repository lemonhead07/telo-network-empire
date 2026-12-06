using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>
/// Strange jobs (QU1, D69, docs/STRANGE_JOBS.md, game/content/quests.json): side quests with weird stories. One is offered at a time,
/// on a seeded day once its conditions hold; it waits on the answering machine or at the giver's door until you take it. Its parts
/// are steps in the project shape at real places (played by HO2's verbs in the game), sometimes with a question first; the last
/// thing you do is write it up in the notebook, which puts its keepsake on your shelf and its field note on the page.
///
/// Optional and side-effect free for the rest of the game: the offer draws nothing from the game's dice (its day is derived from
/// the seed), nothing here is read by Guidance, the tickets, the planner or the script player, and a quest's scripted fault is
/// kept on the quest, never in <see cref="GameState.Faults"/>, so nobody can be sent to fix it.
/// </summary>
public static class QuestRules
{
    /// <summary>Roughly one day in this many, once its conditions hold, a waiting strange job is offered.</summary>
    public const int OfferEvery = 3;
    /// <summary>Days an offer waits on the machine or at the door before it goes back in the pool.</summary>
    public const int LapseDays = 7;

    public static QuestState? StateOf(GameState s, string id) => s.Quests.TryGetValue(id, out var q) ? q : null;
    public static bool Done(GameState s, string id) => StateOf(s, id)?.Stage == QuestStage.Done;

    /// <summary>The strange job offered to you or under way (at most one at a time), or null.</summary>
    public static QuestDef? Open(GameState s, ContentDb c) =>
        c.Quests.FirstOrDefault(q => StateOf(s, q.Id) is { Stage: QuestStage.Offered or QuestStage.Under or QuestStage.WriteUp });

    /// <summary>The strange job whose message waits on the answering machine, or null.</summary>
    public static QuestDef? OnMachine(GameState s, ContentDb c) =>
        c.Quests.FirstOrDefault(q => q.Delivery == QuestDelivery.Machine && StateOf(s, q.Id) is { Stage: QuestStage.Offered });

    /// <summary>The strange job whose giver is waiting to tell you about it at this door, or null.</summary>
    public static QuestDef? AtDoor(GameState s, ContentDb c, string lotId) =>
        c.Quests.FirstOrDefault(q => q.Delivery == QuestDelivery.Door && StateOf(s, q.Id) is { Stage: QuestStage.Offered } st && Lot(q, st.Cast, "giver") == lotId);

    /// <summary>The strange job waiting to be written up in the notebook, or null.</summary>
    public static QuestDef? ToWriteUp(GameState s, ContentDb c) => c.Quests.FirstOrDefault(q => StateOf(s, q.Id) is { Stage: QuestStage.WriteUp });

    // ---- who and where ----------------------------------------------------------------------------------

    /// <summary>
    /// Is someone in this house waiting on a strange job's part under way (the one who tells it at the site, the one asked,
    /// or the house whose rug it is done on)? They stay home for it, as for a booking (QU1's IDEAS line: the figure at the
    /// site and a walk to Sol's at the same time).
    /// </summary>
    public static bool Keeping(GameState s, ContentDb c, string lotId)
    {
        foreach (var q in c.Quests)
            if (Part(s, q) is { } part
                && ((part.Person ?? part.Choice?.Who) is { } role && Lot(s, q, role) == lotId
                    || part.Indoors && part.At is { } at && Lot(s, q, at) == lotId)) return true;
        return false;
    }

    public static string Lot(QuestDef q, int cast, string role) => q.Cast[Math.Clamp(cast, 0, q.Cast.Count - 1)].GetValueOrDefault(role, "");
    public static string Lot(GameState s, QuestDef q, string role) => Lot(q, StateOf(s, q.Id)?.Cast ?? 0, role);

    /// <summary>The person a role is (the resident of their house).</summary>
    public static string Who(GameState s, ContentDb c, QuestDef q, string role) => c.Lots.TryGetValue(Lot(s, q, role), out var l) ? Telo.Sim.Town.PeopleRules.NameOf(l) : role;

    /// <summary>A line with {role} put in as names ("{giver}" → "Gus Pike").</summary>
    public static string Words(GameState s, ContentDb c, QuestDef q, string text)
    {
        foreach (var role in q.Cast.Count > 0 ? q.Cast[0].Keys : Enumerable.Empty<string>())
            text = text.Replace("{" + role + "}", Who(s, c, q, role));
        return text;
    }

    /// <summary>The part under way (null when there is none: offered, being written up, or done).</summary>
    public static QuestPartDef? Part(GameState s, QuestDef q) =>
        StateOf(s, q.Id) is { Stage: QuestStage.Under } st && st.Part < q.Parts.Count ? q.Parts[st.Part] : null;

    /// <summary>The step under way in the part, or null.</summary>
    public static ProjectStepDef? Step(GameState s, QuestDef q) =>
        Part(s, q) is { } p && StateOf(s, q.Id)!.Prog.Step < p.Steps.Count ? p.Steps[StateOf(s, q.Id)!.Prog.Step] : null;

    /// <summary>
    /// A part as the verbs see it (a project with no parts to buy, never in the project list): its steps, its place and model. Its id
    /// is <c>quest:part</c>, so a verb's held end belongs to it.
    /// </summary>
    public static ProjectDef Site(QuestDef q, QuestPartDef part, int cast) => new()
    {
        Id = $"{q.Id}:{part.Id}", Name = q.Name, Act = q.Act, Site = part.Site ?? "",
        Model = part.Model, East = part.East, South = part.South, Route = part.Route, Parts = PartsBy.None, Steps = part.Steps,
    };

    // ---- being offered one ------------------------------------------------------------------------------

    /// <summary>The first cast its conditions fit, or -1: the first hour learned, its act reached, its people where they must be.</summary>
    public static int Fits(GameState s, ContentDb c, QuestDef q)
    {
        if (!Onboarding.Reached(s, c, OnboardingStep.Free) || s.ActIndex < q.Act) return -1;
        if (q.Opens.Built.Any(b => !s.ProjectsDone.Contains(b))) return -1;
        for (int i = 0; i < q.Cast.Count; i++)
        {
            if (q.Opens.Customer is { } who && TownRules.CustomerAt(s, Lot(q, i, who)) is not { Installed: true }) continue;
            if (q.Opens.NotYours.Any(r => Yours(s, Lot(q, i, r)))) continue;
            return i;
        }
        return -1;
    }

    /// <summary>
    /// Each morning: while nothing is on offer or under way, the first strange job that fits (the latest act's first) is offered on a
    /// seeded day (one day in <see cref="OfferEvery"/>, from the seed, not the game's dice); one not taken in <see cref="LapseDays"/>
    /// goes back in the pool. Done jobs' people come back as the ending said.
    /// </summary>
    public static void Day(GameState s, ContentDb c)
    {
        foreach (var q in c.Quests) FollowUp(s, c, q);
        // an offer nobody took goes back in the pool after a week (it blocked every other strange job for good: a player who
        // never played the message heard no other for the rest of the game)
        foreach (var q in c.Quests)
            if (StateOf(s, q.Id) is { Stage: QuestStage.Offered } st && s.Day - st.OfferedDay >= LapseDays) s.Quests.Remove(q.Id);
        if (Open(s, c) is not null) return;
        // the act you're in first (its own story), then file order (QU1's IDEAS line: the party line always came first)
        foreach (var q in c.Quests.OrderByDescending(q => q.Act))
        {
            if (StateOf(s, q.Id) is not null) continue;
            int cast = Fits(s, c, q);
            if (cast < 0 || DetRng.Derive(s.Seed, $"quest:{q.Id}:{s.Day}") % OfferEvery != 0) continue;
            Offer(s, c, q, cast);
            return;
        }
    }

    /// <summary>Put it on the machine or at the giver's door (also the checks' way in).</summary>
    public static QuestState Offer(GameState s, ContentDb c, QuestDef q, int cast = 0)
    {
        var st = new QuestState { Stage = QuestStage.Offered, Cast = Math.Max(0, cast), OfferedDay = s.Day };
        s.Quests[q.Id] = st;
        return st;
    }

    /// <summary>
    /// You heard the message (or the giver at the door): it is yours, part one opens, and a scripted fault (if it has one) is on the
    /// customer's line. False if it wasn't on offer.
    /// </summary>
    public static bool Take(GameState s, ContentDb c, string id)
    {
        if (c.Quest(id) is not { } q || StateOf(s, id) is not { Stage: QuestStage.Offered } st) return false;
        st.Stage = QuestStage.Under;
        st.Part = 0; st.Prog = new ProjectProgress(); st.Heard = q.Parts[0].Person is null;
        if (q.Fault is { } text && q.Opens.Customer is { } role && TownRules.CustomerAt(s, Lot(q, st.Cast, role)) is { } cust)
            st.Fault = new Fault { Id = s.NewId("fault"), CustomerId = cust.Id, Text = text, Source = "quest", OpenedDay = s.Day, QuestId = id };
        s.Emit(EventKind.Info, $"Strange job: {q.Name}. {Words(s, c, q, q.Parts[0].Where)}.", id);
        return true;
    }

    // ---- doing it -------------------------------------------------------------------------------------

    /// <summary>The question in this part hasn't been answered yet.</summary>
    public static bool Asking(GameState s, QuestDef q) => Part(s, q) is { Choice: not null } && StateOf(s, q.Id)!.Choice is null;

    /// <summary>The part's person is waiting to tell you their side before the work.</summary>
    public static bool Listening(GameState s, QuestDef q) => Part(s, q) is { Person: not null } && !StateOf(s, q.Id)!.Heard;

    /// <summary>What stops the next click of the step under way with this kit to hand, in words; null when it can be done.</summary>
    public static string? Blocked(GameState s, ContentDb c, QuestDef q, Tools onSite)
    {
        if (Part(s, q) is not { } part) return StateOf(s, q.Id)?.Stage switch
        {
            QuestStage.Offered => "not taken on yet",
            QuestStage.WriteUp => "write it up in the notebook on your desk",
            _ => "done",
        };
        if (Listening(s, q)) return $"{Who(s, c, q, part.Person!)} wants to tell you about it first";
        if (Asking(s, q)) return $"{Who(s, c, q, part.Choice!.Who)} has a question first";
        var st = StateOf(s, q.Id)!;
        if (st.Prog.WaitUntil > s.Day) return $"not till {new GameDate(st.Prog.WaitUntil)}";
        if (Step(s, q) is not { } step) return "done";
        var missing = Build.ProjectRules.NeedsOf(step) & ~onSite;
        return missing == Tools.None ? null : $"bring the {Act.Actions.Names(missing)} from the van";
    }

    /// <summary>The game minutes the next click takes.</summary>
    public static int Minutes(GameState s, QuestDef q) => Step(s, q)?.Minutes ?? 0;

    /// <summary>Hear the part's person out: their story is told and what they hand you goes in the notebook.</summary>
    public static bool Hear(GameState s, ContentDb c, string id)
    {
        if (c.Quest(id) is not { } q || !Listening(s, q)) return false;
        StateOf(s, id)!.Heard = true;
        return true;
    }

    /// <summary>Answer the part's question: its time and goodwill now, and it decides how the job ends.</summary>
    public static bool Choose(GameState s, ContentDb c, string id, string option)
    {
        if (c.Quest(id) is not { } q || !Asking(s, q) || Part(s, q)!.Choice!.Options.FirstOrDefault(o => o.Id == option) is not { } o) return false;
        if (o.Cost > 0 && s.Cash < o.Cost) return false;   // only an answer that costs needs the money (in debt, a free one still goes)
        var st = StateOf(s, id)!;
        st.Choice = o.Id;
        s.Cash -= o.Cost;
        if (o.WaitDays > 0) st.Prog.WaitUntil = s.Day + o.WaitDays;
        foreach (var lot in o.Lots) Goodwill(s, lot, o.Goodwill);
        return true;
    }

    /// <summary>
    /// One click of the step under way (outdoors: the verbs, the work points). The part's last click opens the next part, or, after
    /// the last part, leaves it to be written up (the customer's line is right again).
    /// </summary>
    public static bool Do(GameState s, ContentDb c, string id, Tools onSite)
    {
        if (c.Quest(id) is not { } q || Part(s, q) is not { Indoors: false } part || Blocked(s, c, q, onSite) is not null) return false;
        var st = StateOf(s, id)!;
        if (++st.Prog.Click < part.Steps[st.Prog.Step].Clicks) return true;
        st.Prog.Step++; st.Prog.Click = 0;
        if (st.Prog.Step < part.Steps.Count)
        {
            if (part.Steps[st.Prog.Step].WaitDays > 0) st.Prog.WaitUntil = s.Day + part.Steps[st.Prog.Step].WaitDays;
            return true;
        }
        NextPart(s, c, q, st);
        return true;
    }

    /// <summary>An indoors part's work on the rug is done and handed back (its steps are the bench's, Minigames/OddJob).</summary>
    public static bool BenchDone(GameState s, ContentDb c, string id)
    {
        if (c.Quest(id) is not { } q || Part(s, q) is not { Indoors: true } || Listening(s, q) || Asking(s, q)) return false;
        NextPart(s, c, q, StateOf(s, id)!);
        return true;
    }

    /// <summary>The rug's steps for an indoors part (its own steps, as the odd-job bench reads them).</summary>
    public static List<Minigames.OddJob.OddStepDef> BenchSteps(QuestPartDef part) =>
        part.Steps.Select(st => new Minigames.OddJob.OddStepDef(st.Verb, st.Clicks, st.Minutes, Build.ProjectRules.NeedsOf(st))).ToList();

    private static void NextPart(GameState s, ContentDb c, QuestDef q, QuestState st)
    {
        st.Part++; st.Prog = new ProjectProgress { WaitUntil = st.Prog.WaitUntil };
        if (st.Part < q.Parts.Count)
        {
            st.Heard = q.Parts[st.Part].Person is null;
            s.Emit(EventKind.Info, $"{q.Name}: {Words(s, c, q, q.Parts[st.Part].Where)}.", q.Id);
            return;
        }
        st.Stage = QuestStage.WriteUp;
        st.Fault = null;   // the line is right again; the write-up is all that's left
    }

    /// <summary>How it ends, given the answer you gave.</summary>
    public static QuestEndingDef Ending(QuestDef q, string? choice) =>
        q.Endings.FirstOrDefault(e => e.Choice is not null && e.Choice == choice) ?? q.Endings.FirstOrDefault(e => e.Choice is null) ?? q.Endings[0];

    /// <summary>
    /// Write it up in the notebook: done. The ending's rewards (cash, the customer's satisfaction, goodwill in the cast's houses) now,
    /// the keepsake on the shelf, the field note on the page; people who'll ask for lines come later (<see cref="FollowUp"/>).
    /// </summary>
    public static QuestEndingDef? WriteUp(GameState s, ContentDb c, string id)
    {
        if (c.Quest(id) is not { } q || StateOf(s, id) is not { Stage: QuestStage.WriteUp } st) return null;
        st.Stage = QuestStage.Done; st.DoneDay = s.Day;
        var end = Ending(q, st.Choice);
        s.Cash += end.Reward.Cash;
        if (end.Reward.Satisfaction != 0 && q.Opens.Customer is { } role && TownRules.CustomerAt(s, Lot(q, st.Cast, role)) is { } cust)
            cust.Satisfaction = Math.Clamp(cust.Satisfaction + end.Reward.Satisfaction, 0, 100);
        if (end.Reward.Goodwill != 0) foreach (var lot in q.Cast[st.Cast].Values.Distinct()) Goodwill(s, lot, end.Reward.Goodwill);
        s.Emit(EventKind.Milestone, $"{q.Name}: {Words(s, c, q, end.Text)}", id);
        return end;
    }

    /// <summary>The ending's people ask for lines of their own, a few days on, if they still can (not already yours).</summary>
    private static void FollowUp(GameState s, ContentDb c, QuestDef q)
    {
        if (StateOf(s, q.Id) is not { Stage: QuestStage.Done, FollowedUp: false } st) return;
        var end = Ending(q, st.Choice);
        if (end.Reward.SignUp.Count == 0) { st.FollowedUp = true; return; }
        if (s.Day < st.DoneDay + end.Reward.SignUpDays) return;
        st.FollowedUp = true;
        foreach (var role in end.Reward.SignUp)
            if (c.Lots.TryGetValue(Lot(q, st.Cast, role), out var lot) && !Yours(s, lot.Id))
                TownRules.SignUp(s, lot);
    }

    /// <summary>Signed with you (asked without adding a household to the save: the offer is checked every morning).</summary>
    private static bool Yours(GameState s, string lotId) =>
        s.Households.TryGetValue(lotId, out var h) && h.Status == HouseholdStatus.Signed || TownRules.CustomerAt(s, lotId) is not null;

    private static void Goodwill(GameState s, string lotId, int amount)
    {
        var h = TownRules.HouseholdOf(s, lotId);
        h.Goodwill = Math.Clamp(h.Goodwill + amount, -300, 300);
    }

    /// <summary>The scripted faults of the jobs under way (QU1): on these lines, but not repair visits.</summary>
    public static IEnumerable<Fault> Faults(GameState s) => s.Quests.Values.Select(q => q.Fault).OfType<Fault>();
}
