using Telo.Sim.Net;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>FX1: a wet joint in a pit takes out the street below it; the trade's distance sum adds up to the whole run.</summary>
public class StreetFaultTests
{
    [Fact]
    public void Frame_and_pillar_readings_add_up_to_the_whole_run_at_every_terminal()
    {
        var c = TestContent.NewGame(1983).Content;
        int checkedTerminals = 0;
        foreach (var k in c.Cables.Where(k => k.Lots.Count > 0))
            for (int t = 0; t * NetPlan.PerTerminal < k.Lots.Count; t++, checkedTerminals++)
            {
                var (near, far) = StreetFaults.Sectionalise(c, k, t);
                Assert.Equal(StreetFaults.FarM(c, k), near + far, 6);
                Assert.Equal(StreetFaults.PitM(c, k, t), near, 6);
            }
        Assert.True(checkedTerminals > 0, "the content has cables with houses");
    }

    [Fact]
    public void Every_pit_lies_between_the_frame_and_the_farthest_house()
    {
        var c = TestContent.NewGame(1983).Content;
        foreach (var k in c.Cables.Where(k => k.Lots.Count > 0))
            for (int t = 0; t * NetPlan.PerTerminal < k.Lots.Count; t++)
            {
                double pit = StreetFaults.PitM(c, k, t);
                Assert.True(pit >= k.LengthM - 1e-9 && pit <= StreetFaults.FarM(c, k) + 1e-9, $"{k.Id} terminal {t}");
            }
    }

    [Fact]
    public void The_loop_reading_turns_back_into_the_same_distance()
    {
        var c = TestContent.NewGame(1983).Content;
        var k = c.Cables.First(x => x.Lots.Count > 0);
        foreach (double metres in new[] { 0, 250, 1234.5, 4000 })
            Assert.Equal(metres, StreetFaults.MetresFromOhms(k, StreetFaults.OhmsAt(k, metres)), 6);
    }

    [Fact]
    public void A_joint_takes_out_its_terminal_and_every_house_further_out_and_no_nearer_one()
    {
        var c = TestContent.NewGame(1983).Content;
        var k = c.Cables.First(x => x.Lots.Count > NetPlan.PerTerminal);
        var first = StreetFaults.BelowJoint(k, 0);
        Assert.Equal(k.Lots, first);                               // the first pit takes out the whole cable
        var second = StreetFaults.BelowJoint(k, 1);
        Assert.Equal(k.Lots.Skip(NetPlan.PerTerminal), second);    // a pit at the second terminal leaves the first four homes on
        Assert.Empty(StreetFaults.BelowJoint(k, k.Lots.Count));    // past the last house: nothing below it
    }
}
