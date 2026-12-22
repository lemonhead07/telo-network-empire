using Telo.Sim.Build;
using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>RICH1: Founder's bank loans &amp; credit rating, Halden Chronicle, street neighbours, multi-kind faults &amp; TDR, save v55.</summary>
public class RichPackTests
{
    [Fact]
    public void FinanceRules_Draw_MonthlyRepay_EarlyPayoff_AndCreditPromotion()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;

        // Locked in Act 0 before any project
        Assert.False(FinanceRules.IsUnlocked(s));
        Assert.False(FinanceRules.DrawLoan(s, "loan-overdraft").Ok);
        Assert.Equal(0, FinanceRules.MonthlyInstalment(s));

        // Unlock via Act 1
        s.ActIndex = 1;
        Assert.True(FinanceRules.IsUnlocked(s));
        long cashBefore = s.Cash;

        var draw = FinanceRules.DrawLoan(s, "loan-overdraft");
        Assert.True(draw.Ok, draw.Message);
        Assert.Equal(cashBefore + 400, s.Cash);
        Assert.NotNull(s.Finance.Loan);
        Assert.Equal(2, s.Finance.Loan!.MonthsLeft);
        Assert.Equal(440, s.Finance.Loan.RemainingTotal); // 10% flat on $400

        // Second loan refused while one is active
        Assert.False(FinanceRules.DrawLoan(s, "loan-overdraft").Ok);

        // First month instalment
        FinanceRules.ApplyMonthEnd(s);
        Assert.Equal(1, s.Finance.Loan!.MonthsLeft);
        Assert.Equal(220, s.Finance.Loan.RemainingTotal);

        // Early settlement clears loan and promotes credit standing Good -> Prime
        s.Cash = 500;
        long payoff = FinanceRules.EarlyPayoffAmount(s);
        Assert.True(payoff > 0 && payoff <= 220);
        var settled = FinanceRules.EarlyPayoff(s);
        Assert.True(settled.Ok, settled.Message);
        Assert.Null(s.Finance.Loan);
        Assert.Equal(1, s.Finance.LoansRepaid);
        Assert.Equal(CreditRating.Prime, s.Finance.Rating);

        // Prime rating grants -3% interest discount
        Assert.Equal(7, FinanceRules.EffectiveInterestPct(s, FinanceRules.Find("loan-overdraft")!));
    }

    [Fact]
    public void ChronicleRules_GeneratesContextualIssue_AndWeeklyAd()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var c = sim.Content;

        var issue0 = ChronicleRules.CurrentIssue(s, c);
        Assert.Equal(1, issue0.IssueNo);
        Assert.NotEmpty(issue0.LeadHeadline);
        Assert.NotEmpty(issue0.WireItems);
        Assert.NotEmpty(issue0.Letters);
        Assert.Null(issue0.PaidAdCopy);

        // Act 1 weekly advert boosts live satisfaction & prints in paper
        s.ActIndex = 1;
        s.Cash = 200;
        var lot = c.Lots.Values.First(l => l.Kind == Telo.Sim.Content.LotKind.House && l.Premise is null);
        var cust = TownRules.SignUp(s, lot);
        int satBefore = cust.Satisfaction;

        var ad = ChronicleRules.BuyLocalAd(s);
        Assert.True(ad.Ok, ad.Message);
        Assert.True(ChronicleRules.HasAdThisWeek(s));
        Assert.Equal(satBefore + ChronicleRules.LocalAdSatBoost, cust.Satisfaction);
        Assert.False(ChronicleRules.BuyLocalAd(s).Ok);

        var issue1 = ChronicleRules.CurrentIssue(s, c);
        Assert.NotNull(issue1.PaidAdCopy);
    }

    [Fact]
    public void NeighbourRules_GreetAndPitch_AreDeterministic_AndDailyCapped()
    {
        var simA = TestContent.NewGame(42);
        var simB = TestContent.NewGame(42);
        while (!Onboarding.Reached(simA.State, simA.Content, OnboardingStep.Free)) simA.GodNextStage(null);
        while (!Onboarding.Reached(simB.State, simB.Content, OnboardingStep.Free)) simB.GodNextStage(null);

        var lot = simA.Content.Lots.Values
            .Where(l => l.Kind == Telo.Sim.Content.LotKind.House && l.Premise is null && !l.Business)
            .First(l => TownRules.CustomerAt(simA.State, l.Id) is not { Live: true });

        Assert.True(NeighbourRules.CanGreet(simA.State, lot));
        var gA = NeighbourRules.Greet(simA.State, simA.Content, lot);
        var gB = NeighbourRules.Greet(simB.State, simB.Content, lot);
        Assert.True(gA.Ok);
        Assert.Equal(gA.Line, gB.Line);
        Assert.Equal(gA.Tip, gB.Tip);
        Assert.False(NeighbourRules.CanGreet(simA.State, lot));

        Assert.True(NeighbourRules.CanPitch(simA.State, simA.Content, lot));
        var pA = NeighbourRules.Pitch(simA.State, simA.Content, lot);
        var pB = NeighbourRules.Pitch(simB.State, simB.Content, lot);
        Assert.True(pA.Ok);
        Assert.Equal(pA.Won, pB.Won);
        Assert.Equal(pA.Line, pB.Line);
        Assert.False(NeighbourRules.CanPitch(simA.State, simA.Content, lot));
    }

    [Fact]
    public void StreetFaults_MultiKind_TdrReading_AndSaveV55RoundTrip()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var c = sim.Content;

        s.ActIndex = 2;
        var cable = c.Cables.First(k => k.Lots.Count >= 4);
        s.StreetFault = new StreetFault
        {
            CableId = cable.Id,
            Terminal = 0,
            Day = s.Day,
            Kind = StreetFaultKind.ShortCircuit,
        };
        Assert.Equal("short", StreetFaults.KindCode(s.StreetFault.Kind));
        Assert.Contains("SHORT", StreetFaults.Words(s, c));
        Assert.DoesNotContain("TDR echo", StreetFaults.Words(s, c));

        // Buying TDR unlocks exact metre echo
        s.Cash = 500;
        Assert.True(GearRules.Buy(s, "gear.tdr").Ok);
        Assert.Contains("TDR echo", StreetFaults.Words(s, c));

        // Round-trip save v55 preserves Finance, Neighbours, Gear.OdometerKm, and StreetFault.Kind
        Assert.True(FinanceRules.DrawLoan(s, "loan-overdraft").Ok);
        s.Gear.OdometerKm = 14.7f;
        s.Neighbours.TotalChats = 3;
        s.Neighbours.TipsEarned = 11;

        var json = SaveCodec.ToJson(s);
        var loaded = SaveCodec.FromJson(json, c);

        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(StreetFaultKind.ShortCircuit, loaded.StreetFault!.Kind);
        Assert.Equal(14.7f, loaded.Gear.OdometerKm);
        Assert.NotNull(loaded.Finance.Loan);
        Assert.Equal("loan-overdraft", loaded.Finance.Loan!.OfferId);
        Assert.Equal(3, loaded.Neighbours.TotalChats);
        Assert.Equal(11, loaded.Neighbours.TipsEarned);
    }
}
