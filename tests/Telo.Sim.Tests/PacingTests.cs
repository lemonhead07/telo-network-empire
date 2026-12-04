using Telo.Sim.Minigames.OddJob;
using Telo.Sim.Town;
using Telo.Sim.Work;

namespace Telo.Sim.Tests;

public class PacingTests
{
    [Fact]
    public void GodKeysWalkTheWholeGame_StageByStageThenActByAct()
    {
        var sim = TestContent.NewGame();
        var gen = new Telo.Sim.Planet.PlanetGen(1983);
        var seen = new List<OnboardingStep>();
        for (int i = 0; i < 60 && sim.State.ActIndex < sim.Content.Acts.Count - 1; i++)
        {
            seen.Add(Onboarding.Current(sim.State, sim.Content));
            Assert.False(string.IsNullOrWhiteSpace(sim.GodNextStage(gen)));
        }
        Assert.Equal(new[] { OnboardingStep.Enquiry, OnboardingStep.Install, OnboardingStep.Frame, OnboardingStep.OddJob, OnboardingStep.Knock }, seen.Take(5));
        Assert.True(sim.State.Staff > 0);
        Assert.Contains(sim.State.Customers, c => c.PremiseId == "prem-adeyemi-farm");
        Assert.Equal(sim.Content.Acts.Count - 1, sim.State.ActIndex);
        sim.AdvanceDays(40); // and the world still runs afterwards
    }

    [Fact]
    public void ALineGoingLivePaysAConnectionFeeToday_AndQuietDaysCanBeSleptThrough()
    {
        var sim = TestContent.NewGame();
        var cust = sim.TakeEnquiry()!;
        Town.TownRules.FitSocket(sim.State, cust.Id);
        long before = sim.State.Cash;
        TestContent.WireUp(sim);
        Assert.Equal(before + World.Simulation.ConnectionFee(cust), sim.State.Cash);

        int day = sim.State.Day;
        int slept = sim.RestUntilNeeded();
        Assert.InRange(slept, 1, 30);
        Assert.Equal(day + slept, sim.State.Day);
    }

    [Fact]
    public void OddJobsAreDoneByHand_AndAThumpCostsGoodwill()
    {
        var sim = TestContent.NewGame();
        var job = sim.OfferJob()!;
        var task = sim.NewOddJobTask(job.Id)!;
        if (task.Steps[0].Needs != Tools.None) Assert.False(task.Do(Tools.None));   // kit first (usually the toolbox to open it up)
        while (!task.Done) Assert.True(task.Do());
        Assert.True(task.ElapsedMinutes >= 15 && !task.Bodged && task.Steps.Count is >= 2 and <= 5);   // D31: five steps at most
        Assert.NotNull(TownRules.CompleteJob(sim.State, sim.Content, job.Id));
        int good = TownRules.HouseholdOf(sim.State, job.LotId).Goodwill;
        Assert.True(good > 0);

        var second = sim.OfferJob()!;
        var thump = sim.NewOddJobTask(second.Id)!;
        Assert.True(thump.Bodge() && thump.Done);
        long cash = sim.State.Cash;
        TownRules.CompleteJob(sim.State, sim.Content, second.Id, thump.Bodged);
        Assert.Equal(cash + second.Pay, sim.State.Cash);
        Assert.True(TownRules.HouseholdOf(sim.State, second.LotId).Goodwill < 0 || second.LotId == job.LotId);
    }
}

public class SolTests
{
    /// <summary>
    /// OJ1: from Act 3 the town takes its repairs to Sol's counter. Nobody offers you an odd job, the ones still on offer go to
    /// him, the "what next" line never names one, and about once a fortnight one of his repairs comes back as a fault on your line.
    /// </summary>
    [Fact]
    public void From_act_3_odd_jobs_go_to_Sols_counter_and_his_repairs_come_back_as_faults()
    {
        List<int> Run()
        {
            var sim = TestContent.NewGame();
            var s = sim.State;
            var gen = new Telo.Sim.Planet.PlanetGen(1983);
            for (int i = 0; i < 80 && s.ActIndex < 3; i++)
            {
                if (s.ActIndex == 2 && s.Jobs.Count == 0) { sim.OfferJob(); sim.OfferJob(); }
                sim.GodNextStage(gen);
            }
            Assert.Equal(3, s.ActIndex);
            sim.AdvanceDay();
            Assert.Empty(s.Jobs);                                    // the leftovers went to Sol
            Assert.Null(sim.OfferJob());
            var sol = new List<int>();
            for (int d = 0; d < 120; d++)
            {
                sim.AdvanceDay();
                Assert.Empty(s.Jobs);
                Assert.DoesNotContain("odd job", Guidance.Next(s, sim.Content).Text, StringComparison.OrdinalIgnoreCase);
                Assert.StartsWith(Guidance.QuietPrefix, Guidance.Quiet(s, sim.Content));
                foreach (var f in s.Faults.Where(f => f.Source == TownRules.SolSource).ToList())
                {
                    sol.Add(s.Day);
                    Assert.True(TownRules.Repair(s, f.Id, Tools.Toolbox));
                }
            }
            return sol;
        }
        var days = Run();
        Assert.InRange(days.Count, 3, 16);                           // about one a fortnight over four months
        Assert.Equal(days, Run());                                   // seeded: the same game, the same comebacks
    }
}
