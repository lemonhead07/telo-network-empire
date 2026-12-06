using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>EV1, the evening at the board: callers lamp up and a line's cord puts them through, by hand, then Grace.</summary>
public class EveningBoardTests
{
    /// <summary>The whole town connected (Jory hired, the board still answered by hand), at 17:59 on a weekday.</summary>
    private static Simulation AtDusk(ulong seed = 42)
    {
        var sim = TestContent.NewGame(seed);
        var gen = new Telo.Sim.Planet.PlanetGen(1983);
        for (int i = 0; i < 8; i++) sim.GodNextStage(gen);
        var s = sim.State;
        Assert.Equal(Minder.You, EveningBoard.Who(s, sim.Content));
        s.Faults.Clear(); s.Defects.Clear();
        foreach (var c in s.Customers) c.Satisfaction = 80;
        s.Minute = EveningBoard.Start - 1;
        return sim;
    }

    /// <summary>Live to <paramref name="minute"/> a minute at a time, putting callers through when <paramref name="hands"/> says so.</summary>
    private static void LiveTo(Simulation sim, int minute, Func<int, bool>? hands = null)
    {
        while (sim.State.Minute < minute)
        {
            sim.AdvanceMinutes(1);
            if (hands?.Invoke(sim.State.Minute) == true) EveningBoard.PutThrough(sim.State);
        }
    }

    [Fact]
    public void TheSameSeedAndTheSamePlugsPlayTheSameEvening_AndASaveCarriesIt()
    {
        string Play(bool saveHalfway)
        {
            var sim = AtDusk();
            LiveTo(sim, EveningBoard.Start + 120, m => m % 7 == 0);
            if (saveHalfway)
            {
                var json = SaveCodec.ToJson(sim.State);
                sim = new Simulation(sim.Content, SaveCodec.FromJson(json, sim.Content));
            }
            LiveTo(sim, EveningBoard.End, m => m % 7 == 0);
            EveningBoard.Bed(sim.State);
            BoardRules.ApplyEvening(sim.State, sim.Content, sim.State.Day);
            var r = sim.State.LastEvening!;
            Assert.True(r.Through > 0, "some callers got through");
            return $"{SaveCodec.ToJson(sim.State)}";
        }
        Assert.Equal(Play(false), Play(false));
        Assert.Equal(Play(false), Play(true));
    }

    [Fact]
    public void AnUnansweredCallerRedialsOnce_ThenGivesUpWithMinusTwo_AndStaysASubscriber()
    {
        var sim = AtDusk();
        var s = sim.State;
        LiveTo(sim, EveningBoard.Start + 1);
        var call = EveningBoard.Tonight(s)!.Calls.First();
        var who = s.Customers.First(c => c.Id == call.CustomerId);
        LiveTo(sim, call.RangAt);
        Assert.Equal(Lamp.Ringing, EveningBoard.LampOf(s, who.Id));
        Assert.True(EveningBoard.Ringing(s) && Telo.Sim.Town.Guidance.Next(s, sim.Content).Text == Telo.Sim.Town.Guidance.RingingText);
        LiveTo(sim, call.RangAt + EveningBoard.RingMinutes);
        Assert.True(call.Redialled && !call.GaveUp, "rang out once: they'll try again");
        Assert.Equal(Lamp.Off, EveningBoard.LampOf(s, who.Id));
        LiveTo(sim, call.RangAt + EveningBoard.RedialAfter);
        Assert.Equal(Lamp.Ringing, EveningBoard.LampOf(s, who.Id));
        LiveTo(sim, call.RangAt + EveningBoard.RedialAfter + EveningBoard.RingMinutes);
        Assert.True(call.GaveUp && call.Missed, "nobody answered, with a line free");

        EveningBoard.Bed(s);
        BoardRules.ApplyEvening(s, sim.Content, s.Day);
        Assert.Contains(who.Id, s.LastEvening!.Missed);
        Assert.DoesNotContain(who.Id, s.LastEvening.GaveUp);   // not the engaged tone: no line card to buy for it
        Assert.Equal(80 - BoardRules.GaveUpPenalty, who.Satisfaction);
        Assert.True(who.Live && who.Installed);
    }

    [Fact]
    public void ACordLeftInADeadPortKeepsItsLineBusy()
    {
        var sim = AtDusk();
        var s = sim.State;
        Assert.Equal(2, EveningBoard.Lines(s));
        var quiet = s.Customers.Where(c => c.Live && c.Installed).Select(c => c.Id).ToList();
        Assert.Equal(PlugResult.Quiet, EveningBoard.Answer(s, 0, quiet[0]));   // nobody ringing: the cord just sits in their port
        Assert.Equal(PlugResult.Quiet, EveningBoard.Answer(s, 1, quiet[1]));
        Assert.Equal(PlugResult.CordIn, EveningBoard.Answer(s, 0, quiet[2]));
        Assert.Equal(PlugResult.NoLine, EveningBoard.Answer(s, 2, quiet[2]));

        LiveTo(sim, EveningBoard.Start + 90);
        var ringing = EveningBoard.RingingNow(s).FirstOrDefault() ?? EveningBoard.Tonight(s)!.Calls.First(c => c.RingingSince < 0 && !c.GaveUp);
        Assert.Equal(-1, EveningBoard.FreeLine(s));
        Assert.True(EveningBoard.CanPutThrough(s) || !EveningBoard.Ringing(s), "the dead cords can be pulled");
        LiveTo(sim, EveningBoard.End + 60);
        EveningBoard.Bed(s);
        BoardRules.ApplyEvening(s, sim.Content, s.Day);
        var r = s.LastEvening!;
        Assert.Equal(0, r.Through);
        Assert.Empty(r.Missed);                                   // never a free line: every give-up was the engaged tone
        Assert.NotEmpty(r.GaveUp);
        Assert.True(r.Engaged >= r.GaveUp.Count * 2);
        Assert.Equal(2, s.Evening.Cords.Count);                   // still in the next morning, until someone pulls them
        Assert.Contains("2 cords in last night", EveningBoard.Forgotten(s, sim.Content));   // and the morning text says so

        Assert.Equal(quiet[0], EveningBoard.Pull(s, 0));
        Assert.Equal(0, EveningBoard.FreeLine(s));
        _ = ringing;
    }

    [Fact]
    public void GraceMindsTheBoard_AtHerAccuracy_WithoutCountingAsStaff()
    {
        var sim = AtDusk();
        var s = sim.State; var c = sim.Content;
        s.Cash += 100;
        int staff = s.Staff;
        Assert.Equal(UpgradeResult.Ok, WorkRules.Upgrade(s, c, EveningBoard.WorkId));
        Assert.Equal(staff, s.Staff);                              // a helper, not staff: she opens nothing
        Assert.Contains(s.StaffMembers, m => m.Name == "Grace Okafor" && m.WeeklyWage > 0);
        Assert.Equal(Minder.Grace, EveningBoard.Who(s, c));

        int through = 0, forgotten = 0;
        for (int d = 0; d < 20; d++)
        {
            sim.AdvanceDay();                                      // slept through: Grace minds it all the same
            through += s.LastEvening!.Through;
            Assert.Empty(s.LastEvening.Missed);                    // she answers every ring she has a cord for
            forgotten += s.Evening.Cords.Count;
        }
        Assert.True(through > 100, $"{through} calls put through in 20 evenings");
        Assert.True(forgotten > 0, "now and then a cord stays in after the call");

        // the hunt group: Grace goes back to her crossword and the overnight rules answer
        s.Entries[BoardRules.HuntGroupEntry] = EntryStatus.Recalled;
        s.Cash += 1000;
        Assert.Equal(UpgradeResult.Ok, WorkRules.Upgrade(s, c, EveningBoard.WorkId));
        Assert.DoesNotContain(s.StaffMembers, m => m.Name == "Grace Okafor");
        Assert.Equal(Minder.Auto, EveningBoard.Who(s, c));
    }
}
