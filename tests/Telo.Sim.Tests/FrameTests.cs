using Telo.Sim.Net;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>The frame (SB1, D71): pairs come from where you live, numbers from when you joined, dead numbers from the module.</summary>
public class FrameTests
{
    [Fact]
    public void EveryHomeHasAPairInStreetOrder_AndACableIsOnTheFrameOnceItsProjectIsBuilt()
    {
        var sim = TestContent.NewGame();
        var c = sim.Content;
        Assert.Equal(("MS", 1), c.PairOf("lot-n1") is { } a ? (a.Cable.Code, a.Pair) : default);
        Assert.Equal(("MS", 2), c.PairOf("lot-s1") is { } b ? (b.Cable.Code, b.Pair) : default);   // across the road is the next pair
        Assert.Null(c.PairOf("lot-fl-n1"));                                                         // across the water: wired at the beach hut
        Assert.DoesNotContain(SwitchRules.Landed(sim.State, c), k => k.Code == "CL");
        sim.State.ProjectsDone.Add("proj-church-poles");
        Assert.Contains(SwitchRules.Landed(sim.State, c), k => k.Code == "CL");
    }

    [Fact]
    public void ADeadNumberStaysDeadUntilMended_AndTheModuleKnewAllAlong()
    {
        // a game whose first module has a dead number: it's dead from the start, before anyone is on it
        ulong seed = Enumerable.Range(1, 500).Select(i => (ulong)i).First(x => SwitchRules.DeadNumber(x, 0) is not null);
        int dead = SwitchRules.DeadNumber(seed, 0)!.Value;
        Assert.InRange(dead, 2, 7);                                                                  // never No. 1 or 2
        var sim = TestContent.NewGame(seed);
        var s = sim.State;
        Assert.Contains(dead, s.Switch.FaultyPorts);
        s.Modems = dead + 1;
        var custs = new List<Customer>();
        for (int i = 0; i <= dead; i++) { var cu = sim.TakeEnquiry()!; Assert.True(TownRules.FitSocket(s, cu.Id)); custs.Add(cu); }
        var unlucky = SwitchRules.Pending(s).Single(p => p.AssignedPort == dead);
        SwitchRules.Jumper(s, unlucky.CustomerId, dead);
        Assert.Equal(ThrowResult.Dead, sim.ThrowSwitch().Single(r => r.CustomerId == unlucky.CustomerId).Result);
        Assert.False(SwitchRules.TestPort(s, dead));
        Assert.True(SwitchRules.Mend(s, dead));
        Assert.True(SwitchRules.KnownGood(s, dead));
        Assert.Equal(ThrowResult.Live, sim.ThrowSwitch().Single(r => r.CustomerId == unlucky.CustomerId).Result);
    }

    [Fact]
    public void ThePairNobodyWroteDownIsFoundByTheProbe()
    {
        var sim = TestContent.NewGame();
        var s = sim.State; var c = sim.Content;
        s.Modems = 12;
        for (int i = 0; i < 12; i++) { var cu = sim.TakeEnquiry(); if (cu is not null) TownRules.FitSocket(s, cu.Id); }
        var lost = SwitchRules.Pending(s).FirstOrDefault(p => !p.TagRead);
        Assert.NotNull(lost);                                                                        // about one house in three has NezTel's old lead-in
        var at = SwitchRules.PairOf(c, SwitchRules.Who(s, lost))!.Value;
        Assert.Equal(0, SwitchRules.ProbeDistance(s, c, at.Cable.Id, at.Pair));
        Assert.True(SwitchRules.ProbeDistance(s, c, at.Cable.Id, at.Pair == 1 ? 3 : at.Pair - 1) > 0);
        Assert.True(SwitchRules.FindPair(s, lost!.CustomerId));
        Assert.True(lost.TagRead);
    }
}
