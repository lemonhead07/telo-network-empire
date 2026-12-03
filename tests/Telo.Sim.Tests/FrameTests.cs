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
        Assert.Contains(SwitchRules.ToLand(sim.State, c), k => k.Code == "CL");                     // its tail lies coiled by the frame (SB2)
        while (SwitchRules.LandStep(sim.State, c, "cable-cl")) { }                                  // strip, tail, pairs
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
        var at = SwitchRules.PairOf(s, c, SwitchRules.Who(s, lost))!.Value;
        Assert.Equal(0, SwitchRules.ProbeDistance(s, c, at.Cable.Id, at.Pair));
        Assert.True(SwitchRules.ProbeDistance(s, c, at.Cable.Id, at.Pair == 1 ? 3 : at.Pair - 1) > 0);
        Assert.True(SwitchRules.FindPair(s, lost!.CustomerId));
        Assert.True(lost.TagRead);
    }

    /// <summary>A seed where one of Church Lane's homes is on a wet pair, the game, and that home's customer seated on the frame.</summary>
    private static (Simulation Sim, Customer Cust, int Wet) WetHome()
    {
        var c = TestContent.Db;
        var cl = c.Cable("cable-cl")!;
        ulong seed = Enumerable.Range(1, 500).Select(i => (ulong)i).First(x => SwitchRules.WetPairs(x, cl).Any(p => p <= cl.Lots.Count));
        int wet = SwitchRules.WetPairs(seed, cl).First(p => p <= cl.Lots.Count);
        var sim = TestContent.NewGame(seed); var s = sim.State;
        s.ProjectsDone.Add(cl.Project!);
        var cust = TownRules.SignUp(s, c.Lots[cl.Lots[wet - 1]]);
        s.Modems = 1;
        Assert.True(TownRules.FitSocket(s, cust.Id, c));
        SwitchRules.Pos(s, cust.Id)!.TagRead = true;
        return (sim, cust, wet);
    }

    [Fact]
    public void AnUntestedWetPairIsDeadAtTest_AndASparePairMakesThemLive()
    {
        var (sim, cust, wet) = WetHome();
        var s = sim.State; var c = sim.Content; var cl = c.Cable("cable-cl")!;
        var p = SwitchRules.Pos(s, cust.Id)!;
        Assert.False(SwitchRules.CableLanded(s, c, cust));                                         // the tail's coiled: no jumper yet
        while (SwitchRules.LandStep(s, c, cl.Id)) { }
        Assert.True(SwitchRules.CableLanded(s, c, cust));
        SwitchRules.Jumper(s, cust.Id, p.AssignedPort);
        Assert.Equal(ThrowResult.Dead, sim.ThrowSwitch().Single(r => r.CustomerId == cust.Id).Result);   // nobody tested the pairs
        Assert.True(SwitchRules.KnownWet(s, cl, wet));                                              // it has its red tag now
        Assert.True(SwitchRules.PairChange(s, c, cust.Id));
        int spare = SwitchRules.PairOf(s, c, cust)!.Value.Pair;
        Assert.True(spare > cl.Lots.Count);                                                         // a spare pair, past every home's own
        Assert.Equal(-1, p.Jumper);                                                                 // the jumper came off with the old pair
        SwitchRules.Jumper(s, cust.Id, p.AssignedPort);
        var r = sim.ThrowSwitch().Single(x => x.CustomerId == cust.Id).Result;
        Assert.Equal(SwitchRules.IsWet(s, cl, spare) ? ThrowResult.Dead : ThrowResult.Live, r);     // (a spare can be wet too: then once more)
    }

    [Fact]
    public void AWetPairFoundAtLandingNeverReachesACustomer_AndPunchedAnywayItCrackles()
    {
        var (sim, cust, wet) = WetHome();
        var s = sim.State; var c = sim.Content; var cl = c.Cable("cable-cl")!;
        while (SwitchRules.LandStep(s, c, cl.Id)) { }
        Assert.True(SwitchRules.TestPairs(s, c, cl.Id));
        Assert.True(SwitchRules.KnownWet(s, cl, wet));                                              // red tag before anyone's jumpered to it
        var p = SwitchRules.Pos(s, cust.Id)!;
        SwitchRules.Jumper(s, cust.Id, p.AssignedPort);                                            // punched anyway
        Assert.Equal(ThrowResult.Live, sim.ThrowSwitch().Single(r => r.CustomerId == cust.Id).Result);
        Assert.Contains(s.Defects, d => d.CustomerId == cust.Id && d.Source == "wet-pair");        // it works today, and crackles in the rain
    }

    [Fact]
    public void ASaveFromBeforeCablesWereLandedByHandHasTheBuiltOnesLanded()
    {
        var sim = TestContent.NewGame();
        sim.State.ProjectsDone.Add("proj-church-poles");
        var node = System.Text.Json.Nodes.JsonNode.Parse(Telo.Sim.Save.SaveCodec.ToJson(sim.State))!.AsObject();
        node["version"] = 24;
        node["switch"]!.AsObject().Remove("landing");
        var s = Telo.Sim.Save.SaveCodec.FromJson(node.ToJsonString(), sim.Content);
        Assert.Equal(GameState.CurrentVersion, s.Version);
        Assert.Equal(LandStage.Tested, SwitchRules.Stage(s, sim.Content.Cable("cable-cl")!));
        Assert.Null(SwitchRules.Stage(s, sim.Content.Cable("cable-eg")!));                          // not built yet: not at the frame
    }

    [Fact]
    public void AModuleIsBoughtAtSolsAndFittedFromTheBox()
    {
        var sim = TestContent.NewGame();
        var s = sim.State; s.Cash = 500;
        int before = SwitchRules.Size(s.Switch);
        Assert.True(SwitchRules.BuyModule(s));
        Assert.Equal(before, SwitchRules.Size(s.Switch));                                          // bought is not fitted
        Assert.False(SwitchRules.FitModuleBox(s, Tools.None));                                     // the box is still on the van
        Assert.True(SwitchRules.FitModuleBox(s, Tools.ModuleBox));
        Assert.Equal(before + 8, SwitchRules.Size(s.Switch));
    }
}
