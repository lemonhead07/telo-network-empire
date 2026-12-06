using Telo.Sim.Build;
using Telo.Sim.Nez;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>NezTel answers back (DP4, D74): the pole fee, the price cut, the loyalty offer.</summary>
public class NezMovesTests
{
    /// <summary>The town wired and the round learned (as UpgradeTests), then set in <paramref name="act"/>.</summary>
    private static Simulation Town(int act, ulong seed = 42)
    {
        var sim = TestContent.NewGame(seed);
        var s = sim.State; var c = sim.Content;
        var gen = new Telo.Sim.Planet.PlanetGen(1983);
        for (int i = 0; i < 60 && Onboarding.Current(s, c) != OnboardingStep.Free; i++) sim.GodNextStage(gen);
        for (int i = 0; i < 12 && TownRules.Prospects(s, c).Any(); i++) sim.GodNextStage(gen);
        s.Faults.Clear(); s.Orders.Clear(); s.Jobs.Clear(); s.Defects.Clear();
        s.ActIndex = act;
        return sim;
    }

    /// <summary>Morning after morning of NezTel alone, until <paramref name="until"/> holds (at most a year).</summary>
    private static void Until(Simulation sim, Func<bool> until)
    {
        for (int i = 0; i < 365 && !until(); i++) { sim.State.Day++; NezMoves.Day(sim.State, sim.Content); }
    }

    [Fact]
    public void Each_move_comes_on_a_day_from_the_seed_and_the_same_seed_gives_the_same_day()
    {
        var a = Town(5); var b = Town(5);
        NezMoves.Day(a.State, a.Content); NezMoves.Day(b.State, b.Content);
        Assert.Equal(3, a.State.Campaign.Due.Count);
        Assert.Equal(a.State.Campaign.Due, b.State.Campaign.Due);
        Assert.All(a.State.Campaign.Due.Values, d => Assert.InRange(d - a.State.Day, 7, 49));
    }

    [Fact]
    public void The_pole_fee_is_thrown_out_by_contented_councillors_and_passed_when_they_have_grumbles()
    {
        var sim = Town(3); var s = sim.State; var c = sim.Content;
        // Wrenfold reached: its stores, school and B&B sit on the council; two are yours, one isn't
        s.ProjectsDone.Add("proj-wrenfold-poles");
        foreach (var lot in new[] { "lot-wf-n1", "lot-wf-n5" }) { var x = sim.AddCustomer(c.Lots[lot].Resident, "family", 20); x.LotId = lot; x.Satisfaction = 80; }
        Until(sim, () => s.Campaign.PoleVote > 0);
        Assert.True(s.Campaign.PoleVote > s.Day);
        var seats = NezMoves.Council(s, c).Select(l => l.Id).ToHashSet();
        Assert.NotEmpty(seats);
        // every councillor yours and content: thrown out
        var (against, total) = NezMoves.Vote(s, c);
        var councillors = s.Customers.Where(x => x.Live && x.LotId is { } l && seats.Contains(l)).ToList();
        Assert.Equal(councillors.Count, against);

        // a grumble on every councillor's line: it stands, and the month's bills carry it
        foreach (var x in councillors) x.Satisfaction = 30;
        Until(sim, () => s.Day > s.Campaign.PoleVote);
        Assert.True(s.Campaign.PoleFee);
        Assert.Equal(NezMoves.PoleFeePerMonth, NezMoves.Bills(s));
        // put right, the next month's review drops it
        foreach (var x in councillors) x.Satisfaction = 80;
        if (NezMoves.Vote(s, c) is var v && v.Against * 2 > v.Seats)
        {
            NezMoves.Month(s, c);
            Assert.False(s.Campaign.PoleFee);
            Assert.Equal(0, NezMoves.Bills(s));
        }
    }

    [Fact]
    public void Holding_your_price_loses_lines_matching_costs_fees_and_ends_the_cut_sooner()
    {
        Simulation Cut()
        {
            var sim = Town(4); var s = sim.State;
            s.ProjectsDone.Add("proj-millbrook");
            s.RegionSigned["proj-millbrook"] = 150; s.RegionFull.Add("proj-millbrook");
            Until(sim, () => s.Campaign.CutTown is not null);
            Assert.Equal("proj-millbrook", s.Campaign.CutTown);
            return sim;
        }
        var held = Cut(); var hs = held.State;
        long fullFee = ProjectRules.MonthlyRevenue(hs, held.Content);
        Assert.True(NezMoves.Taking(hs, "proj-millbrook"));
        for (int d = 0; d < 28; d++) { hs.Day++; NezMoves.Day(hs, held.Content); ProjectRules.Day(hs, held.Content); }
        Assert.InRange(hs.RegionSigned["proj-millbrook"], 150 - 5 * 6, 150 - 4 * 6);   // 4% of 150 a week, and nobody signs

        var matched = Cut(); var ms = matched.State;
        fullFee = ProjectRules.MonthlyRevenue(ms, matched.Content);
        int cutEnds = ms.Campaign.CutUntil, signedAtMatch = ms.RegionSigned["proj-millbrook"];
        Assert.True(NezMoves.Match(ms, matched.Content));
        Assert.False(NezMoves.CanMatch(ms));
        Assert.Equal(fullFee - ms.RegionSigned["proj-millbrook"] * NezMoves.CutPerLine, ProjectRules.MonthlyRevenue(ms, matched.Content));
        Assert.True(ms.Campaign.CutUntil < cutEnds);                                   // tit for tat: they give up sooner
        Until(matched, () => ms.Campaign.CutTown is null);
        Assert.Equal(signedAtMatch, ms.RegionSigned["proj-millbrook"]);                // matched: nobody went
        Assert.Equal(fullFee, ProjectRules.MonthlyRevenue(ms, matched.Content));
    }

    [Fact]
    public void The_loyalty_offer_takes_the_unhappiest_on_its_street_and_nobody_from_a_contented_one()
    {
        var sim = Town(5); var s = sim.State; var c = sim.Content;
        foreach (var x in s.Customers) x.Satisfaction = 80;
        Until(sim, () => s.Campaign.LoyalCable is not null);
        var street = NezMoves.VanStreet(s, c)!;
        var mine = s.Customers.Where(x => x.Live && x.LotId is { } l && street.Lots.Contains(l)).ToList();
        Assert.NotEmpty(mine);
        int live = s.Customers.Count(x => x.Live);
        Until(sim, () => s.Day % 7 == 0);
        Assert.Equal(live, s.Customers.Count(x => x.Live));                          // contented: nobody listens

        var grumbler = mine[0];
        grumbler.Satisfaction = 40;
        s.Day++;
        Until(sim, () => s.Day % 7 == 0);
        Assert.False(grumbler.Live);
        Assert.Contains(grumbler.LotId!, s.NezLots);
    }

    [Fact]
    public void A_save_from_before_nez_moves_loads_and_the_moves_are_set_the_next_morning()
    {
        var sim = Town(3);
        var node = System.Text.Json.Nodes.JsonNode.Parse(SaveCodec.ToJson(sim.State))!.AsObject();
        node["version"] = 28;
        node.Remove("campaign");
        var s = SaveCodec.FromJson(node.ToJsonString(), sim.Content);
        Assert.Equal(GameState.CurrentVersion, s.Version);
        Assert.Empty(s.Campaign.Due);
        NezMoves.Day(s, sim.Content);
        Assert.True(s.Campaign.Due.ContainsKey(NezMoves.Pole));
    }
}
