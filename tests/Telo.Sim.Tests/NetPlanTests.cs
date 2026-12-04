using Telo.Sim.Build;
using Telo.Sim.Net;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class NetPlanTests
{
    [Fact]
    public void A_new_customer_adds_one_lead_in_under_the_right_terminal_and_the_plan_agrees_with_the_frame()
    {
        var sim = Simulation.NewGame(TestContent.Db, 7);
        var s = sim.State; var c = sim.Content;
        var before = NetPlan.Lay(s, c);
        Assert.NotNull(before.Node("cable-ms"));
        Assert.Null(before.Node("cable-cl"));   // not on the plan until its poles are up

        // Main Street pair 5: the second terminal (pairs 5-8). Signed, nothing in the ground yet
        var cust = TownRules.SignUp(s, c.Lots["lot-n3"]);
        Assert.Equal(before.Links, NetPlan.Lay(s, c).Links);
        cust.SocketFitted = true;
        SwitchRules.Seat(s, cust);
        var after = NetPlan.Lay(s, c);
        var added = after.Links.Except(before.Links).ToList();
        Assert.Single(added);
        Assert.Equal((NetPlan.TerminalId(c.Cable("cable-ms")!, 1), "lot-n3"), (added[0].From, added[0].To));
        Assert.Contains("number", NetPlan.Line(s, c, after.Node("lot-n3")!));
        // a mark never moves
        Assert.Equal(before.Nodes.Select(n => (n.Id, n.X, n.Y)), after.Nodes.Where(n => before.Node(n.Id) is not null).Select(n => (n.Id, n.X, n.Y)));

        // everything built: every line joins two marks, and every number on the frame is on the plan at its home and pair
        foreach (var p in c.Projects) ProjectRules.GodBuild(s, c, p);
        s.Switch.Stage = SwitchRules.MaxStage(s.Switch);
        foreach (var lot in c.Lots.Values.Where(l => l.Kind == Content.LotKind.House && c.PairOf(l.Id) is not null).Take(30))
        {
            if (s.Customers.Any(x => x.LotId == lot.Id)) continue;
            var x = TownRules.SignUp(s, lot); x.SocketFitted = true; SwitchRules.Seat(s, x);
        }
        var all = NetPlan.Lay(s, c);
        Assert.All(all.Links, l => { Assert.NotNull(all.Node(l.From)); Assert.NotNull(all.Node(l.To)); });
        Assert.Equal(all.Nodes.Count, all.Nodes.Select(n => n.Id).Distinct().Count());
        Assert.All(all.Nodes, n => { Assert.InRange(n.X, 0, 1); Assert.InRange(n.Y, 0, 1); });
        Assert.True(s.Switch.Positions.Count > 20);
        foreach (var p in s.Switch.Positions)
        {
            var who = SwitchRules.Who(s, p)!;
            var home = all.Node(who.LotId!)!;
            Assert.Equal(p.AssignedPort, home.Port);
            Assert.Equal(SwitchRules.PairOf(s, c, who)!.Value.Pair, home.Pair);
        }
        Assert.All(all.Nodes, n => Assert.False(string.IsNullOrWhiteSpace(NetPlan.Line(s, c, n))));
    }
}
