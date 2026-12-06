using Telo.Sim.Core;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>Who calls whom (DP1): derived from the seed, never saved, and word of mouth runs along it.</summary>
public class TiesTests
{
    [Fact]
    public void The_same_seed_gives_the_same_ties_and_a_save_keeps_them_without_storing_them()
    {
        var c = TestContent.Db;
        var a = Simulation.NewGame(c, 1983).State;
        var b = Simulation.NewGame(c, 1983).State;
        var other = Simulation.NewGame(c, 7).State;
        var lots = c.Lots.Values.Where(Ties.Rings).Select(l => l.Id).ToList();
        Assert.All(lots, id => Assert.Equal(Ties.Of(a, c, id), Ties.Of(b, c, id)));
        Assert.Contains(lots, id => !Ties.Of(a, c, id).SequenceEqual(Ties.Of(other, c, id)));   // another seed, another town

        // everyone rings someone on their own site, a tie goes both ways, and the shop is rung more than a home
        foreach (var id in lots)
        {
            Assert.NotEmpty(Ties.Of(a, c, id));
            Assert.All(Ties.Of(a, c, id), t => { Assert.Equal(c.Lots[id].Site, c.Lots[t].Site); Assert.Contains(id, Ties.Of(a, c, t)); });
        }
        Assert.True(Ties.Of(a, c, "lot-shop").Count > lots.Where(id => c.Lots[id].Site == "town-start").Average(id => Ties.Of(a, c, id).Count));
        Assert.Contains("lot-n5", Ties.Of(a, c, "lot-cl-s2"));   // Mrs. Feeney's own list, from lots.json

        // derived, not stored: a save says nothing of them, and the loaded game has the same web
        string json = SaveCodec.ToJson(a);
        Assert.DoesNotContain("ties", json, StringComparison.OrdinalIgnoreCase);
        var loaded = SaveCodec.FromJson(json, c);
        Assert.All(lots, id => Assert.Equal(Ties.Of(a, c, id), Ties.Of(loaded, c, id)));
    }

    [Fact]
    public void A_happy_customers_people_enquire_first_and_their_line_is_happier_for_it()
    {
        var c = TestContent.Db;
        var s = Simulation.NewGame(c, 1983).State;
        // a happy customer, someone they ring, and someone on the same street whom no customer rings
        var home = c.Lots.Values.First(l => l.Site == "town-start" && l.Kind == Content.LotKind.House && !l.Business && Ties.Of(s, c, l.Id).Count > 0);
        var cust = TownRules.SignUp(s, home);
        cust.Installed = true; cust.SocketFitted = true; cust.Satisfaction = 80;
        var tied = c.Lots[Ties.Of(s, c, home.Id).First(t => !c.Lots[t].Business && c.Lots[t].Kind == Content.LotKind.House)];
        var untied = c.Lots.Values.First(l => l.Site == "town-start" && l.Kind == Content.LotKind.House && l.Id != home.Id && !Ties.Tied(s, c, home.Id, l.Id));

        int tiedFirst = 0;
        for (ulong seed = 1; seed <= 600; seed++)
            if (Ties.PickProspect(s, c, new[] { untied, tied }, new DetRng(seed)) == tied) tiedFirst++;
        Assert.InRange(tiedFirst, 420, 580);   // 5 to 1: 500 of 600 expected

        // the week on the phone: down while everyone they ring is on NezTel's, up once most of them are yours
        Assert.Equal(-1, Ties.WeeklyMood(s, c, cust));
        foreach (var t in Ties.Of(s, c, home.Id))
        {
            var x = TownRules.SignUp(s, c.Lots[t]);
            x.Installed = true; x.SocketFitted = true;
        }
        Assert.Equal(1, Ties.WeeklyMood(s, c, cust));
        Assert.StartsWith("rings ", Ties.Line(s, c, home.Id));
    }

    /// <summary>The "what next" line's names (found 2026-11-23: "Sol's Electronics's", "The Adebayos's").</summary>
    [Fact]
    public void Names_take_the_right_possessive()
    {
        var c = TestContent.Db;
        Assert.Equal("Hilde Moss's", PeopleRules.At(c.Lots["lot-n5"]));
        Assert.Equal("the Lindqvists'", PeopleRules.At(c.Lots["lot-n3"]));
        Assert.Equal("Sol's Electronics", PeopleRules.At(c.Lots["lot-shop"]));
        Assert.Equal("Sol's Electronics'", PeopleRules.Possessive(c.Lots["lot-shop"]));
        Assert.Equal("the vet's surgery", PeopleRules.At(c.Lots["lot-hm-s6"]));
    }
}
