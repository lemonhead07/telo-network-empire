using Telo.Sim.Act;
using Telo.Sim.Almanac;
using Telo.Sim.Save;

namespace Telo.Sim.Tests;

/// <summary>YR1: the world year follows the acts' progress, never goes back, and survives a save.</summary>
public class WorldYearTests
{
    [Fact]
    public void Year_follows_the_acts_builds_and_never_goes_back()
    {
        var sim = TestContent.NewGame();
        var s = sim.State; var c = TestContent.Db;
        Assert.Equal(1983, s.WorldYear);
        var act0 = c.Projects.Where(p => p.Act == 0 && !p.Id.StartsWith(Build.ProjectRules.UpgradePrefix, StringComparison.Ordinal)).ToList();
        foreach (var p in act0) s.ProjectsDone.Add(p.Id);
        WorldYear.Refresh(s, c);
        Assert.Equal(1984, s.WorldYear);   // capped a year short of the next act's first: the next act brings that
        s.ActIndex = 1;
        WorldYear.Refresh(s, c);
        Assert.Equal(1985, s.WorldYear);
        s.ProjectsDone.Clear(); s.ActIndex = 0;
        WorldYear.Refresh(s, c);
        Assert.Equal(1985, s.WorldYear);   // never backwards
        Assert.Equal(1985, s.Date.Year);
    }

    [Fact]
    public void New_Years_Day_adds_one_and_announcements_come_by_the_world_year()
    {
        var sim = TestContent.NewGame();
        var s = sim.State; var c = TestContent.Db;
        int before = AlmanacRules.DaysUntilPublic(s, c, "ann-www");
        s.WorldYear = 1990;
        Assert.Equal(before - (new DateOnly(1990, 1, 3).DayNumber - new DateOnly(1983, 1, 3).DayNumber), AlmanacRules.DaysUntilPublic(s, c, "ann-www"));
        s.Day = Core.GameDate.From(1983, 12, 31).Day;
        sim.AdvanceDay();
        Assert.Equal(1991, s.WorldYear);
        Assert.Equal("01 Jan 1991", s.Date.ToString());
    }

    [Fact]
    public void World_year_survives_a_save_and_an_old_save_gets_the_clocks()
    {
        var sim = TestContent.NewGame();
        sim.State.WorldYear = 1987;
        var back = SaveCodec.FromJson(SaveCodec.ToJson(sim.State), TestContent.Db);
        Assert.Equal(1987, back.WorldYear);

        var node = System.Text.Json.Nodes.JsonNode.Parse(SaveCodec.ToJson(sim.State))!.AsObject();
        node.Remove("worldYear");
        node["version"] = 34;
        var old = node.ToJsonString();
        Assert.Equal(1983, SaveCodec.FromJson(old, TestContent.Db).WorldYear);
    }
}
