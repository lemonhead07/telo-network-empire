using Telo.Sim.Build;
using Telo.Sim.Tree;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class TreeTests
{
    [Fact]
    public void The_memory_wall_shows_every_page_and_project_once_and_every_string_joins_two_cards()
    {
        var sim = Simulation.NewGame(TestContent.Db, 7);
        var s = sim.State; var c = sim.Content;
        var wall = TreeView.Lay(s, c);

        foreach (var p in c.Projects) Assert.Single(wall.Cards, k => k.Id == p.Id && k.Kind == CardKind.Project);
        foreach (var e in c.Almanac.Values) Assert.Single(wall.Cards, k => k.Id == e.Id && k.Kind == CardKind.Page);
        Assert.Equal(wall.Cards.Count, wall.Cards.Select(k => k.Id).Distinct().Count());
        // one card to a slot (a product hangs under its page), all on the board
        var slots = wall.Cards.Where(k => k.Hang == 0 && k.Kind != CardKind.Act).Select(k => (k.Col, k.Row)).ToList();
        Assert.Equal(slots.Count, slots.Distinct().Count());
        Assert.All(wall.Cards, k => Assert.InRange(k.Col, 0, wall.Columns - 1));
        Assert.All(wall.Cards, k => Assert.InRange(k.Row, -1, wall.Rows - 1));
        Assert.All(wall.Strings, t => { Assert.NotNull(wall.Card(t.From)); Assert.NotNull(wall.Card(t.To)); });
        Assert.Contains(wall.Strings, t => t.From == "proj-church-poles" && t.To == "proj-eastgate-cabinet");
        Assert.Contains(wall.Strings, t => t.From == "alm-14k" && t.To == "proj-modem-bank");

        // a new game: the first build is open, the far right is already written, the rest is blank cards
        Assert.Equal(CardState.Open, wall.Card("proj-church-poles")!.State);
        Assert.Equal(CardState.Ahead, wall.Card("proj-eastgate-cabinet")!.State);
        Assert.All(wall.Cards.Where(k => k.Act == c.Acts.Count - 1), k => Assert.Equal(CardState.Foreseen, k.State));
        Assert.Contains("remember", TreeView.Line(s, c, wall.Card("proj-dc-slab")!));

        // built: ticked, and what it opens gets the red pin once its act has begun; where a card sits never moves
        ProjectRules.GodBuild(s, c, c.Project("proj-church-poles")!);
        Assert.Equal(CardState.Ahead, TreeView.Lay(s, c).Card("proj-eastgate-cabinet")!.State);
        s.ActIndex = 1;
        var after = TreeView.Lay(s, c);
        Assert.Equal(CardState.Done, after.Card("proj-church-poles")!.State);
        Assert.Equal(CardState.Open, after.Card("proj-eastgate-cabinet")!.State);
        Assert.Equal(wall.Cards.Select(k => (k.Id, k.Col, k.Row)), after.Cards.Select(k => (k.Id, k.Col, k.Row)));
    }
}
