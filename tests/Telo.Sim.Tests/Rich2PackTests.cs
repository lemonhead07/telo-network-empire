using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.Work;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>RICH2: QU4 strange jobs (Speaking Clock &amp; Twins on One Pair), weekly trade bulletins &amp; warranty credits, crew ranks/treats &amp; saves v56.</summary>
public class Rich2PackTests
{
    [Fact]
    public void Qu4_SpeakingClockAndTwinsOnOnePair_ValidateAndPlayCleanly()
    {
        var sim = TestContent.NewGame(1983);
        var c = sim.Content;

        Assert.True(c.Quests.Count >= 13);
        var clockQ = c.Quest("quest-speaking-clock");
        var twinsQ = c.Quest("quest-twins-one-pair");
        Assert.NotNull(clockQ);
        Assert.NotNull(twinsQ);
        Assert.Equal("keep.brass-bell", clockQ!.Keepsake);
        Assert.Equal("keep.split-plug", twinsQ!.Keepsake);

        // Play Speaking Clock end-to-end with the local voice choice
        var s = sim.State;
        s.ActIndex = 2;
        var dot = TownRules.SignUp(s, c.Lots["lot-n1"]);
        s.Modems++; TownRules.FitSocket(s, dot.Id, c);
        TestContent.WireUp(sim);
        QuestRules.Offer(s, c, clockQ, 0);
        Assert.True(sim.TakeQuest(clockQ.Id));

        for (int guard = 0; guard < 25 && s.Quests[clockQ.Id].Stage == QuestStage.Under; guard++)
        {
            if (QuestRules.Listening(s, clockQ)) Assert.True(sim.QuestHear(clockQ.Id));
            else if (QuestRules.Asking(s, clockQ)) Assert.True(sim.QuestChoose(clockQ.Id, "local"));
            else if (s.Quests[clockQ.Id].Prog.WaitUntil > s.Day) sim.Sleep();
            else Assert.True(sim.QuestStep(clockQ.Id, Tools.All), QuestRules.Blocked(s, c, clockQ, Tools.All));
        }
        Assert.Equal(QuestStage.WriteUp, s.Quests[clockQ.Id].Stage);
        Assert.NotNull(sim.QuestWriteUp(clockQ.Id));
        Assert.True(QuestRules.Done(s, clockQ.Id));
    }

    [Fact]
    public void MarketEventsRules_WeeklyBulletin_AndWarrantyCredit_Deterministic()
    {
        var simA = TestContent.NewGame(7);
        var simB = TestContent.NewGame(7);
        Assert.Equal(MarketKind.Normal, MarketEventsRules.Current(simA.State).Kind);

        simA.State.ActIndex = 2;
        simB.State.ActIndex = 2;
        var bA = MarketEventsRules.Current(simA.State);
        var bB = MarketEventsRules.Current(simB.State);
        Assert.Equal(bA, bB);

        // Warranty batch credit once per act from Act 2+
        Assert.True(MarketEventsRules.HasPendingWarranty(simA.State));
        long before = simA.State.Cash;
        var res = MarketEventsRules.ClaimWarrantyBatch(simA.State);
        Assert.True(res.Ok, res.Message);
        Assert.Equal(before + MarketEventsRules.WarrantyCreditAmount(simA.State), simA.State.Cash);
        Assert.False(MarketEventsRules.HasPendingWarranty(simA.State));
        Assert.False(MarketEventsRules.ClaimWarrantyBatch(simA.State).Ok);
    }

    [Fact]
    public void CrewMoraleRules_Ranks_WeeklyTreat_AndSaveV56RoundTrip()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var c = sim.Content;

        Assert.Equal("Apprentice", CrewMoraleRules.RankName(0));
        Assert.Equal("Journeyman", CrewMoraleRules.RankName(8));
        Assert.Equal("Master", CrewMoraleRules.RankName(20));
        Assert.False(CrewMoraleRules.BuyCrewTreat(s).Ok);

        var staff = new StaffMember { Id = "tech-1", Name = "Dana", Does = new() { TicketKind.Install }, AccuracyPermille = 820 };
        s.StaffMembers.Add(staff);
        for (int i = 0; i < 9; i++) CrewMoraleRules.RecordJobDone(s, staff.Id);
        Assert.Equal("Journeyman", CrewMoraleRules.RankName(CrewMoraleRules.JobsBy(s, staff.Id)));
        Assert.Equal(860, CrewMoraleRules.EffectiveAccuracyPermille(s, staff));

        s.Cash = 200;
        Assert.True(CrewMoraleRules.BuyCrewTreat(s).Ok);
        Assert.True(CrewMoraleRules.HasTreatThisWeek(s));
        Assert.Equal(910, CrewMoraleRules.EffectiveAccuracyPermille(s, staff));
        Assert.False(CrewMoraleRules.BuyCrewTreat(s).Ok);

        // Save v56 round-trip
        s.ActIndex = 2;
        Assert.True(MarketEventsRules.ClaimWarrantyBatch(s).Ok);
        var loaded = SaveCodec.FromJson(SaveCodec.ToJson(s), c);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(9, CrewMoraleRules.JobsBy(loaded, staff.Id));
        Assert.True(CrewMoraleRules.HasTreatThisWeek(loaded));
        Assert.False(MarketEventsRules.HasPendingWarranty(loaded));
    }
}
