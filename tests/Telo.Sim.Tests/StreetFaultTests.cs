using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>FX1: a wet joint in a pit takes out the street below it, and the trade's procedure finds and fixes it.</summary>
public class StreetFaultTests
{
    /// <summary>A game with a live line in every house on the cable, and a wet joint at terminal <paramref name="t"/>.</summary>
    private static Simulation WetAt(string cableId, int t)
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        foreach (var lot in sim.Content.Cable(cableId)!.Lots)
            s.Customers.Add(new Customer { Id = s.NewId("cust"), Name = lot, Archetype = "family", LotId = lot, Satisfaction = 60 });
        s.StreetFault = new StreetFault { CableId = cableId, Terminal = t, Day = s.Day };
        return sim;
    }

    [Fact]
    public void The_frame_reading_points_at_the_wet_pit_and_the_trade_finds_it_in_a_few_lifts()
    {
        var c = TestContent.Db;
        foreach (var k in c.Cables.Where(k => k.Lots.Count > 0))
            for (int t = 0; t < StreetFaults.Terminals(k); t++)
            {
                var s = WetAt(k.Id, t).State;
                // the sum: the needle's ohms ÷ ohms per km is the pit's distance, to the tenth of a kilometre the needle reads
                var r = StreetFaults.Reading(s, c)!.Value;
                Assert.Equal(StreetFaults.OhmsAt(k, StreetFaults.PitM(c, k, t)), r.Ohms);
                Assert.InRange(r.Km * 1000, StreetFaults.PitM(c, k, t) - 51, StreetFaults.PitM(c, k, t) + 51);
                // every lift says which way, so following the tests it's found in no more lifts than halving the pits takes
                StreetFaults.TestAtFrame(s);
                int lifts = 0;
                while (!StreetFaults.Found(s))
                {
                    int next = StreetFaults.NextPit(s, c)!.Value;
                    var side = StreetFaults.OpenPit(s, k.Id, next)!.Value;
                    Assert.Equal(next < t ? JointSide.Further : next > t ? JointSide.Nearer : JointSide.Here, side);
                    Assert.True(++lifts <= StreetFaults.Terminals(k), $"{k.Id} terminal {t}: lost");
                }
                Assert.True(lifts <= 1 + (int)Math.Ceiling(Math.Log2(StreetFaults.Terminals(k))), $"{k.Id} terminal {t}: {lifts} lifts");
            }
    }

    [Fact]
    public void A_joint_takes_out_its_terminal_and_every_house_further_out_until_it_is_remade_and_proved()
    {
        var sim = WetAt("cable-cl", 1);
        var s = sim.State; var c = sim.Content;
        var k = c.Cable("cable-cl")!;
        var dead = StreetFaults.Dead(s, c);
        Assert.Equal(k.Lots.Skip(NetPlan.PerTerminal).OrderBy(x => x), dead.Select(x => x.LotId!).OrderBy(x => x));   // the first four homes stay on
        Assert.DoesNotContain(s.Customers.Where(x => x.LotId == k.Lots[0]), x => StreetFaults.IsDead(s, c, x));

        // a day dead is remembered; the homes nearer the frame don't notice
        int before = dead[0].Satisfaction;
        StreetFaults.Day(s, c);
        Assert.Equal(before - StreetFaults.DeadDayCost, dead[0].Satisfaction);

        // no re-making a joint you haven't found, nor without the toolbox
        Assert.False(StreetFaults.Remake(s, Tools.Toolbox));
        Assert.Equal(JointSide.Here, StreetFaults.OpenPit(s, k.Id, 1));
        Assert.False(StreetFaults.Remake(s, Tools.None));
        Assert.False(StreetFaults.Prove(s, c));
        Assert.True(StreetFaults.Remake(s, Tools.Toolbox));
        Assert.True(StreetFaults.Prove(s, c));
        Assert.Null(s.StreetFault);
        Assert.Empty(StreetFaults.Dead(s, c));
        Assert.Equal(1, s.StreetFaultsFixed);
    }

    [Fact]
    public void A_street_fault_half_found_survives_a_save()
    {
        var sim = WetAt("cable-eg", 2);
        var s = sim.State;
        StreetFaults.TestAtFrame(s);
        StreetFaults.OpenPit(s, "cable-eg", 0);
        var back = SaveCodec.FromJson(SaveCodec.ToJson(s), sim.Content);
        Assert.Equal("cable-eg", back.StreetFault!.CableId);
        Assert.Equal(2, back.StreetFault.Terminal);
        Assert.True(back.StreetFault.Tested);
        Assert.Equal(new[] { 0 }, back.StreetFault.Opened);
        Assert.Equal(StreetFaults.Dead(s, sim.Content).Count, StreetFaults.Dead(back, sim.Content).Count);
    }

    [Fact]
    public void Wet_joints_come_from_the_seed_from_Act_2_and_never_in_the_demo()
    {
        static List<(int, string, int)> Faults(int act)
        {
            var sim = WetAt("cable-cl", 0);
            var s = sim.State;
            s.StreetFault = null;
            while (!Onboarding.Reached(s, sim.Content, OnboardingStep.Free)) sim.GodNextStage(null);
            s.ActIndex = act;
            foreach (var k in sim.Content.Cables) { if (k.Project is { } p && !s.ProjectsDone.Contains(p)) s.ProjectsDone.Add(p); s.Switch.Landing[k.Id] = LandStage.Tested; }
            var seen = new List<(int, string, int)>();
            for (int d = 0; d < 400; d++)
            {
                s.Day++;
                StreetFaults.Morning(s, sim.Content);
                if (s.StreetFault is not { } f) continue;
                Assert.True(StreetFaults.Dead(s, sim.Content).Count >= StreetFaults.MinDead);   // only where there are homes to take out
                seen.Add((s.Day, f.CableId, f.Terminal));
                s.StreetFault = null; s.StreetFaultClosedDay = s.Day;
            }
            return seen;
        }
        Assert.Empty(Faults(0));
        Assert.Empty(Faults(1));
        var a = Faults(2);
        Assert.InRange(a.Count, 2, 12);               // about one every five or six weeks, with three weeks' rest after each
        Assert.Equal(a, Faults(2));                    // the same seed, the same wet joints
    }
}
