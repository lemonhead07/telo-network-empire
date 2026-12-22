using Telo.Sim.Build;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>Strange jobs (QU1): the answer you give decides how it ends, and a save in the middle comes back at the same part.</summary>
public class QuestTests
{
    private const string Ghost = "quest-ghost-church-lane";

    /// <summary>A game past the first hour with Church Lane built and Mrs. Feeney's line live: the ghost can be offered.</summary>
    private static Simulation FeeneyOnTheLine()
    {
        var sim = TestContent.NewGame(7);
        var s = sim.State; var c = sim.Content;
        while (!Onboarding.Reached(s, c, OnboardingStep.Free)) sim.GodNextStage(null);
        ProjectRules.GodBuild(s, c, c.Project("proj-church-poles")!);
        var feeney = TownRules.SignUp(s, c.Lots["lot-cl-s2"]);
        s.Modems++; TownRules.FitSocket(s, feeney.Id, c);
        TestContent.WireUp(sim);
        Assert.True(feeney.Installed);
        return sim;
    }

    /// <summary>Work every step of the part under way (answering its question with <paramref name="answer"/>), sleeping through waits.</summary>
    private static void WorkPart(Simulation sim, string id, string answer)
    {
        var s = sim.State; var q = sim.Content.Quest(id)!;
        int part = s.Quests[id].Part;
        for (int guard = 0; guard < 50 && s.Quests[id].Stage == QuestStage.Under && s.Quests[id].Part == part; guard++)
        {
            if (QuestRules.Listening(s, q)) Assert.True(sim.QuestHear(id));
            else if (QuestRules.Asking(s, q)) Assert.True(sim.QuestChoose(id, answer));
            else if (s.Quests[id].Prog.WaitUntil > s.Day) sim.Sleep();
            else Assert.True(sim.QuestStep(id, Tools.All), QuestRules.Blocked(s, sim.Content, q, Tools.All));
        }
    }

    [Fact]
    public void A_choice_changes_how_a_strange_job_ends_and_a_save_mid_quest_comes_back_at_the_same_part()
    {
        var endings = new Dictionary<string, (string Text, int Satisfaction, int LaneGoodwill, int Days)>();
        foreach (var answer in new[] { "bless", "plain" })
        {
            var sim = FeeneyOnTheLine();
            var s = sim.State; var c = sim.Content;
            // it waits until it's offered on a seeded morning; then it is on the machine, and nowhere else
            for (int d = 0; d < 30 && QuestRules.StateOf(s, Ghost) is null; d++) sim.Sleep();
            Assert.Equal(QuestStage.Offered, s.Quests[Ghost].Stage);
            Assert.Equal(Ghost, QuestRules.OnMachine(s, c)?.Id);
            Assert.True(sim.TakeQuest(Ghost));
            // the fault is real and on her line, but it's the job's: nobody can be sent to fix it
            var feeney = TownRules.CustomerAt(s, "lot-cl-s2")!;
            Assert.Equal(feeney.Id, s.Quests[Ghost].Fault?.CustomerId);
            Assert.Empty(s.Faults);

            WorkPart(sim, Ghost, answer);
            Assert.Equal(1, s.Quests[Ghost].Part);
            // the one asked at the churchyard waits there for you, and isn't off to Sol's as well; Mrs. Feeney is free again
            Assert.True(QuestRules.Keeping(s, c, "lot-cl-n1"));
            Assert.False(QuestRules.Keeping(s, c, "lot-cl-s2"));
            // saved at the churchyard, before the question: it loads back to the same part, still asking
            var back = new Simulation(c, SaveCodec.FromJson(SaveCodec.ToJson(s), c));
            Assert.Equal(1, back.State.Quests[Ghost].Part);
            Assert.Equal(QuestStage.Under, back.State.Quests[Ghost].Stage);
            Assert.True(QuestRules.Asking(back.State, c.Quest(Ghost)!));
            Assert.Equal(feeney.Id, back.State.Quests[Ghost].Fault?.CustomerId);

            int sat = feeney.Satisfaction, day = s.Day;
            WorkPart(sim, Ghost, answer);
            Assert.Equal(QuestStage.WriteUp, s.Quests[Ghost].Stage);
            Assert.Null(s.Quests[Ghost].Fault);   // the joint is re-made: her line is right again
            var end = sim.QuestWriteUp(Ghost)!;
            Assert.Equal(QuestStage.Done, s.Quests[Ghost].Stage);
            endings[answer] = (end.Text, feeney.Satisfaction - sat, TownRules.HouseholdOf(s, "lot-cl-n4").Goodwill, s.Day - day);
        }
        // the blessing costs a night and wins the lane; getting on with it is quicker and pleases her more
        Assert.NotEqual(endings["bless"].Text, endings["plain"].Text);
        Assert.True(endings["bless"].LaneGoodwill > endings["plain"].LaneGoodwill);
        Assert.True(endings["bless"].Days > endings["plain"].Days);
        Assert.True(endings["plain"].Satisfaction > endings["bless"].Satisfaction);
    }

    [Fact]
    public void An_offer_nobody_takes_goes_back_in_the_pool_and_doesn_t_block_the_others()
    {
        var sim = FeeneyOnTheLine();
        var s = sim.State; var c = sim.Content;
        for (int d = 0; d < 30 && QuestRules.Open(s, c) is null; d++) sim.Sleep();
        var first = QuestRules.Open(s, c)!;
        int offered = s.Quests[first.Id].OfferedDay;
        for (int d = 0; d < 40 && QuestRules.StateOf(s, first.Id) is { } st && st.OfferedDay == offered; d++) sim.Sleep();
        Assert.True(QuestRules.StateOf(s, first.Id) is null || s.Quests[first.Id].OfferedDay > offered);
        Assert.True(s.Day - offered >= QuestRules.LapseDays);
        for (int d = 0; d < 60 && (QuestRules.Open(s, c)?.Id ?? first.Id) == first.Id; d++) sim.Sleep();
        Assert.NotEqual(first.Id, QuestRules.Open(s, c)?.Id);   // another one gets its turn
    }

    [Fact]
    public void The_party_line_goes_to_the_pair_across_the_street_when_the_first_pair_is_yours_and_ends_with_two_new_customers()
    {
        var sim = TestContent.NewGame(9);
        var s = sim.State; var c = sim.Content;
        while (!Onboarding.Reached(s, c, OnboardingStep.Free)) sim.GodNextStage(null);
        var q = c.Quest("quest-party-line")!;
        if (TownRules.CustomerAt(s, "lot-n6") is null) TownRules.SignUp(s, c.Lots["lot-n6"]);   // Gus is yours: not his party line any more
        Assert.Equal(1, QuestRules.Fits(s, c, q));
        var st = QuestRules.Offer(s, c, q, QuestRules.Fits(s, c, q));
        Assert.Equal("quest-party-line", QuestRules.AtDoor(s, c, "lot-s5")?.Id);
        Assert.True(sim.TakeQuest(q.Id));
        WorkPart(sim, q.Id, "");
        Assert.True(sim.QuestBenchDone(q.Id));   // the rug's steps are the bench's (played in the game)
        Assert.NotNull(sim.QuestWriteUp(q.Id));
        for (int d = 0; d < 6; d++) sim.Sleep();
        Assert.NotNull(TownRules.CustomerAt(s, "lot-s5"));
        Assert.NotNull(TownRules.CustomerAt(s, "lot-s6"));
        Assert.True(st.FollowedUp);
    }

    [Fact]
    public void Gerald_s_steel_guard_is_paid_for_when_you_answer_and_can_t_be_chosen_without_the_money()
    {
        var sim = TestContent.NewGame(9);
        var s = sim.State; var c = sim.Content;
        while (!Onboarding.Reached(s, c, OnboardingStep.Free)) sim.GodNextStage(null);
        var q = c.Quest("quest-gerald")!;
        QuestRules.Offer(s, c, q, 0);
        Assert.True(sim.TakeQuest(q.Id));
        WorkPart(sim, q.Id, "guard");   // the pole: heard out, climbed, joined, tested
        Assert.True(QuestRules.Asking(s, q));
        s.Cash = -50;
        Assert.False(sim.QuestChoose(q.Id, "guard"));   // $120: not in debt
        s.Cash = 100;
        Assert.False(sim.QuestChoose(q.Id, "guard"));   // nor with $100
        Assert.Equal(100, s.Cash);
        s.Cash = 500;
        Assert.True(sim.QuestChoose(q.Id, "guard"));
        Assert.Equal(380, s.Cash);
        WorkPart(sim, q.Id, "guard");
        Assert.Contains("guard holds", sim.QuestWriteUp(q.Id)!.Text);

        // a free answer goes even in debt (the box nobody owns, with the books in the red)
        var box = c.Quest("quest-box")!;
        QuestRules.Offer(s, c, box, 0);
        Assert.True(sim.TakeQuest(box.Id));
        Assert.True(sim.QuestHear(box.Id));
        s.Cash = -5000;
        Assert.True(sim.QuestChoose(box.Id, "keep"));
        Assert.Equal(-5000, s.Cash);
    }

    [Fact]
    public void Qu3_HummingLineAndBeesInPillar_PlayCleanly()
    {
        foreach (var (qid, answer, expectedCashDelta) in new[]
        {
            ("quest-humming-line", "twist", -18L + 40L),
            ("quest-humming-line", "earth", 25L),
            ("quest-bees-pillar", "rehome", 90L),
            ("quest-bees-pillar", "seal", -25L + 65L),
        })
        {
            var sim = TestContent.NewGame(1983);
            var s = sim.State; var c = sim.Content;
            while (!Onboarding.Reached(s, c, OnboardingStep.Free)) sim.GodNextStage(null);
            s.ActIndex = 4;
            ProjectRules.GodBuild(s, c, c.Project("proj-eastgate-cabinet")!);
            var farm = TownRules.SignUp(s, c.Lots["lot-hollow-farm"]);
            var eg = TownRules.SignUp(s, c.Lots["lot-eg-n3"]);
            s.Modems += 2;
            TownRules.FitSocket(s, farm.Id, c);
            TownRules.FitSocket(s, eg.Id, c);
            TestContent.WireUp(sim);
            s.Cash = 500;

            var q = c.Quest(qid)!;
            Assert.Equal(0, QuestRules.Fits(s, c, q));
            QuestRules.Offer(s, c, q, 0);
            Assert.True(sim.TakeQuest(qid));
            Assert.NotNull(s.Quests[qid].Fault);

            long before = s.Cash;
            WorkPart(sim, qid, answer);
            Assert.Equal(QuestStage.WriteUp, s.Quests[qid].Stage);
            Assert.Null(s.Quests[qid].Fault);
            var end = sim.QuestWriteUp(qid)!;
            Assert.Equal(QuestStage.Done, s.Quests[qid].Stage);
            Assert.Equal(before + expectedCashDelta, s.Cash);
            Assert.False(string.IsNullOrWhiteSpace(end.Text));
        }
    }
}
