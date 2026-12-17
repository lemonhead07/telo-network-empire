using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class ContractTests
{
    [Fact]
    public void Commercial_Tenders_Unlock_Accept_Commission_With_Early_Bonus_And_Monthly_Sla()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;

        // Day 1 Act 0: locked to keep Day 1 focused
        Assert.False(ContractRules.IsUnlocked(s));
        Assert.Empty(ContractRules.OpenTenders(s));

        // Act 1 with 6+ subscribers -> up to 2 tenders offered at once
        s.ActIndex = 1;
        s.RegionSigned["main"] = 8;
        Assert.True(ContractRules.IsUnlocked(s));
        var open = ContractRules.OpenTenders(s);
        Assert.Equal(2, open.Count);

        long cashBefore = s.Cash;
        var first = open[0];
        var (accepted, _) = ContractRules.Accept(s, first.Id);
        Assert.True(accepted);
        Assert.Single(s.Contracts.Active);

        // Commissioning before the soft deadline awards lump sum + 25% early bonus + monthly SLA
        var (ok, _, paid) = ContractRules.Commission(s, first.Id);
        Assert.True(ok);
        Assert.Equal(first.LumpSum + first.LumpSum / 4, paid);
        Assert.Equal(cashBefore + paid, s.Cash);
        Assert.Equal(1, s.Contracts.OnTimeBonuses);
        Assert.Equal(first.MonthlySla, ContractRules.MonthlyRevenue(s));

        // Monthly billing includes SLA retainer
        long billedClean = Simulation.MonthBilled(s, sim.Content);
        Assert.True(billedClean >= first.MonthlySla);

        // Open surfaced fault applies a 25% SLA rebate until fixed
        s.Faults.Add(new Fault { Id = "f-sla", CustomerId = "c-1", Text = "Wet drop wire" });
        Assert.Equal((first.MonthlySla * 3) / 4, ContractRules.MonthlyRevenue(s));
    }

    [Fact]
    public void Contracts_RoundTrip_Through_SaveCodec_v52()
    {
        var sim = TestContent.NewGame(7);
        sim.State.ActIndex = 2;
        sim.State.RegionSigned["main"] = 14;
        var open = ContractRules.OpenTenders(sim.State);
        Assert.NotEmpty(open);
        ContractRules.Accept(sim.State, open[0].Id);
        ContractRules.Commission(sim.State, open[0].Id);
        if (open.Count > 1) ContractRules.Accept(sim.State, open[1].Id);

        var loaded = SaveCodec.FromJson(SaveCodec.ToJson(sim.State));
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Single(loaded.Contracts.Completed);
        Assert.Single(loaded.Contracts.Active);
        Assert.Equal(ContractRules.MonthlyRevenue(sim.State), ContractRules.MonthlyRevenue(loaded));
    }
}
