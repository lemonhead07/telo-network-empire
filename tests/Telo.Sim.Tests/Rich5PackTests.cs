using Telo.Sim.Core;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

public class Rich5PackTests
{
    [Fact]
    public void FestivalRules_AllFourSeasons_SponsorBoost_DuplicateGuard_AndSaveV59()
    {
        var s = new GameState { Seed = 109, WorldYear = 1986, Cash = 500 };
        s.Customers.Add(new Customer { Id = "c1", Name = "Ada", LotId = "l1", Archetype = "home", Live = true, Installed = true, Satisfaction = 70 });

        // Quiet day (e.g. Feb 10) -> null festival, cannot sponsor
        s.Day = GameDate.From(1983, 2, 10).Day;
        Assert.Null(FestivalRules.Active(s));
        Assert.False(FestivalRules.Sponsor(s).Ok);

        // Verify all four seasonal windows
        Assert.Equal(FestivalKind.SpringFair, FestivalRules.Active(new GameState { Day = GameDate.From(1983, 5, 6).Day })?.Kind);
        Assert.Equal(FestivalKind.MidsummerGala, FestivalRules.Active(new GameState { Day = GameDate.From(1983, 7, 4).Day })?.Kind);
        Assert.Equal(FestivalKind.HarvestFete, FestivalRules.Active(new GameState { Day = GameDate.From(1983, 10, 10).Day })?.Kind);

        s.Day = GameDate.From(1983, 12, 20).Day;
        Assert.Equal(FestivalKind.FrostFair, FestivalRules.Active(s)?.Kind);
        Assert.False(FestivalRules.IsSponsored(s));

        // Sponsor once succeeds and boosts satisfaction +3
        var res = FestivalRules.Sponsor(s);
        Assert.True(res.Ok, res.Message);
        Assert.True(FestivalRules.IsSponsored(s));
        Assert.Equal(500 - FestivalRules.SponsorCost, s.Cash);
        Assert.Equal(73, s.Customers[0].Satisfaction);
        Assert.Equal(1, s.Festivals.TotalSponsored);

        // Duplicate sponsor refused cleanly
        Assert.False(FestivalRules.Sponsor(s).Ok);

        // Round-trip save v59
        string json = SaveCodec.ToJson(s);
        var loaded = SaveCodec.FromJson(json);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(1, loaded.Festivals.TotalSponsored);
        Assert.True(FestivalRules.IsSponsored(loaded));

        // Older v58 save migrates cleanly
        var migrated = SaveCodec.FromJson(json.Replace("\"Version\": 59", "\"Version\": 58"));
        Assert.Equal(GameState.CurrentVersion, migrated.Version);
        Assert.NotNull(migrated.Festivals);
    }

    [Fact]
    public void FestivalRules_IntegratesWithChronicleAndNeighbourGreetings()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var c = sim.Content;
        s.Day = GameDate.From(1983, 12, 20).Day;
        s.Cash = 500;

        var issue = ChronicleRules.CurrentIssue(s, c);
        Assert.Contains("Winter Frost Fair", issue.Ticker);
        Assert.Contains(issue.WireItems, w => w.Contains("FESTIVAL:") && w.Contains("Winter Frost Fair"));

        // Neighbour greeting pool stays deterministic and valid during a festival
        var lot = c.Lots.Values.First(l => l.Kind == Telo.Sim.Content.LotKind.House && l.Premise is null);
        var cust = TownRules.SignUp(s, lot);
        cust.Live = true; cust.Installed = true;
        var greet = NeighbourRules.Greet(s, c, lot);
        Assert.True(greet.Ok);
        Assert.False(string.IsNullOrWhiteSpace(greet.Line));
    }
}
