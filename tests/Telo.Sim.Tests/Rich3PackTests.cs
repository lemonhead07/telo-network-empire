using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>RICH3: Act 6 Mobile Network live, Number Please caller gossip, final 4 strange jobs QU5 (17/17 total) &amp; saves v57.</summary>
public class Rich3PackTests
{
    [Fact]
    public void Qu5_FinalFourStrangeJobs_ValidateAndPlayCleanly()
    {
        var sim = TestContent.NewGame(1983);
        var c = sim.Content;

        Assert.Equal(17, c.Quests.Count);
        foreach (var (qid, lotId, choice, expectedCash) in new[]
        {
            ("quest-wedding-line", "lot-fl-s1", "direct", -20L + 110L),
            ("quest-the-lighthouse", "lot-fl-n4", "armour", -40L + 165L),
        })
        {
            var s = TestContent.NewGame(1983);
            s.State.ActIndex = 4;
            s.State.Cash = 500;
            var cust = TownRules.SignUp(s.State, s.Content.Lots[lotId]);
            s.State.Modems++;
            TownRules.FitSocket(s.State, cust.Id, s.Content);
            TestContent.WireUp(s);

            var q = s.Content.Quest(qid)!;
            QuestRules.Offer(s.State, s.Content, q, 0);
            Assert.True(s.TakeQuest(qid));
            long before = s.State.Cash;
            for (int guard = 0; guard < 25 && s.State.Quests[qid].Stage == QuestStage.Under; guard++)
            {
                if (QuestRules.Listening(s.State, q)) Assert.True(s.QuestHear(qid));
                else if (QuestRules.Asking(s.State, q)) Assert.True(s.QuestChoose(qid, choice));
                else if (s.State.Quests[qid].Prog.WaitUntil > s.State.Day) s.Sleep();
                else Assert.True(s.QuestStep(qid, Tools.All), QuestRules.Blocked(s.State, s.Content, q, Tools.All));
            }
            Assert.Equal(QuestStage.WriteUp, s.State.Quests[qid].Stage);
            Assert.NotNull(s.QuestWriteUp(qid));
            Assert.True(QuestRules.Done(s.State, qid));
            Assert.Equal(before + expectedCash, s.State.Cash);
        }
    }

    [Fact]
    public void MobileRules_CommissionMasts_PhoneShop_MonthlyRevenue_AndSaveV57()
    {
        var sim = TestContent.NewGame(1983);
        var gen = new Telo.Sim.Planet.PlanetGen(1983);
        var s = sim.State;

        Assert.Equal(0, MobileRules.MonthlyRevenue(s));
        Assert.False(MobileRules.IsUnlocked(s));
        var masts = MastCoverage.FindHilltops(gen);
        Assert.NotEmpty(masts);

        s.ActIndex = 6;
        s.Cash = 5000;
        Assert.True(MobileRules.CommissionMast(s, gen, masts[0].Id).Ok);
        Assert.True(MobileRules.IsCommissioned(s, masts[0].Id));
        int subsWithoutShop = s.Mobile.MobileSubscribers;
        Assert.True(subsWithoutShop > 0);
        Assert.Equal(MobileRules.MonthlyRevenuePerMast, MobileRules.MonthlyRevenue(s));

        Assert.True(MobileRules.OpenPhoneShop(s, gen).Ok);
        Assert.True(s.Mobile.MobileSubscribers > subsWithoutShop);
        Assert.True(MobileRules.MonthlyRevenue(s) > MobileRules.MonthlyRevenuePerMast);

        var loaded = SaveCodec.FromJson(SaveCodec.ToJson(s), sim.Content);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.True(MobileRules.IsCommissioned(loaded, masts[0].Id));
        Assert.True(loaded.Mobile.PhoneShopOpen);
    }

    [Fact]
    public void EveningBoard_CallSnippet_IsDeterministic_AndWarm()
    {
        var sim = TestContent.NewGame(42);
        var cust = TownRules.SignUp(sim.State, sim.Content.Lots["lot-n1"]);
        string a = EveningBoard.CallSnippet(sim.State, sim.Content, cust.Id);
        string b = EveningBoard.CallSnippet(sim.State, sim.Content, cust.Id);
        Assert.Equal(a, b);
        Assert.Contains(cust.Name, a);
    }
}
