using Telo.Sim.Build;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>Old towns (DP6, D74): a town left on dial-up when broadband comes loses lines to NezTel until you upgrade it.</summary>
public class OldTownsTests
{
    /// <summary>Act 4, Millbrook built and full, broadband in the exchange and on sale for <paramref name="daysOut"/> days.</summary>
    private static Simulation Act4(int daysOut)
    {
        var sim = TestContent.NewGame(42);
        var s = sim.State;
        s.ActIndex = 4;
        s.ProjectsDone.Add("proj-millbrook");
        s.ProjectsDone.Add("proj-dslam");
        s.RegionSigned["proj-millbrook"] = 150;
        s.RegionFull.Add("proj-millbrook");
        s.Arrived["prod-broadband"] = s.Day - daysOut;
        return sim;
    }

    private static void Days(Simulation sim, int n)
    {
        for (int i = 0; i < n; i++) { sim.State.Day++; OldTowns.Day(sim.State, sim.Content); ProjectRules.Day(sim.State, sim.Content); }
    }

    [Fact]
    public void A_town_two_behind_loses_lines_each_week_until_its_upgrade_stops_it_and_pays_more()
    {
        var sim = Act4(daysOut: 10); var s = sim.State; var c = sim.Content;
        var town = c.Project("proj-millbrook")!;
        Assert.False(OldTowns.Restless(s, c, town));                       // broadband only just out: nobody's restless yet
        Days(sim, 18);
        Assert.True(OldTowns.Restless(s, c, town));
        Assert.Contains("proj-millbrook", s.Leafleted);                     // NezTel's leaflets, once
        Assert.Equal("proj-up-millbrook", OldTowns.Offer(s, c)?.Id);         // the "what next" line offers its upgrade
        Assert.Contains("dial-up: losing lines", Telo.Sim.Net.NetPlan.Lay(s, c).Nodes.First(n => n.Id == "proj-millbrook").Notes!);   // pencilled on the line plan
        Days(sim, 28);
        int left = s.RegionSigned["proj-millbrook"];
        Assert.InRange(left, 150 - 5 * 6, 150 - 4 * 6);                     // four or five weeks of 6 lines (4% of 150)
        long feeBefore = ProjectRules.MonthlyRevenue(s, c);

        s.ProjectsDone.Add("proj-up-millbrook");
        Assert.False(OldTowns.Restless(s, c, town));
        Assert.Null(OldTowns.Offer(s, c));
        Days(sim, 1);
        Assert.True(s.RegionSigned["proj-millbrook"] > left);                // the lost ones come back by word of mouth
        Assert.True(ProjectRules.MonthlyRevenue(s, c) > feeBefore);
        Days(sim, 60);
        Assert.Equal(150, s.RegionSigned["proj-millbrook"]);
        Assert.Equal(3, OldTowns.Generation(s, c, town));
    }

    [Fact]
    public void An_upgrade_opens_no_act_and_no_project_waits_on_it()
    {
        var sim = Act4(daysOut: 40); var s = sim.State; var c = sim.Content;
        long before = ActRules.Measure(s, Telo.Sim.Content.ConditionKind.ProjectsDone);
        s.ProjectsDone.Add("proj-up-millbrook");
        Assert.Equal(before, ActRules.Measure(s, Telo.Sim.Content.ConditionKind.ProjectsDone));
        Assert.DoesNotContain(c.Projects, p => p.RequiresProjects.Any(r => r.StartsWith(ProjectRules.UpgradePrefix)));
        Assert.NotEqual("proj-up-millbrook", ProjectRules.Next(s, c)?.Id);
    }

    [Fact]
    public void A_save_from_before_old_towns_loads_and_a_full_town_is_remembered_as_full()
    {
        var sim = Act4(daysOut: 0);
        var node = System.Text.Json.Nodes.JsonNode.Parse(SaveCodec.ToJson(sim.State))!.AsObject();
        node["version"] = 27;
        node.Remove("regionFull"); node.Remove("leafleted");
        var s = SaveCodec.FromJson(node.ToJsonString(), sim.Content);
        Assert.Equal(GameState.CurrentVersion, s.Version);
        Assert.Contains("proj-millbrook", s.RegionFull);
        Assert.Empty(s.Leafleted);
    }
}
