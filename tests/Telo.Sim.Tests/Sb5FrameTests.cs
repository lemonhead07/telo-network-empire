using Telo.Sim.Core;
using Telo.Sim.Net;
using Telo.Sim.Save;
using Telo.Sim.Work;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public sealed class Sb5FrameTests
{
    [Fact]
    public void DeadJumpers_Twists_ExhaustionAlerts_And_StaffLanding_Work_And_RoundTrip()
    {
        var sim = TestContent.NewGame(1983);
        var s = sim.State;
        var c = sim.Content;

        // 1. Churned customer leaves a recoverable dead jumper (+$3 scrap copper) without blocking BoardPosition capacity
        s.Customers.Add(new Customer
        {
            Id = "c-churn",
            Name = "Arthur Bell",
            Archetype = "family",
            Live = true,
            Installed = true,
            SocketFitted = true,
            LotId = c.Cables[0].Lots.First(),
        });
        SwitchRules.Seat(s, s.Customers[0], c);
        var pos = SwitchRules.Pos(s, "c-churn")!;
        pos.Jumper = pos.AssignedPort;
        s.Customers[0].Live = false;

        SwitchRules.Tidy(s, c);
        Assert.Empty(s.Switch.Positions);
        Assert.Single(s.Switch.DeadJumpers);
        long cashBefore = s.Cash;
        Assert.True(SwitchRules.RecoverDeadJumper(s, s.Switch.DeadJumpers[0].Id));
        Assert.Empty(s.Switch.DeadJumpers);
        Assert.Equal(cashBefore + SwitchRules.ScrapCopperValue, s.Cash);

        // 2. Frame twists (MouseNest & BlownLampPort) clear cleanly
        s.Switch.MouseNest = true;
        s.Defects.Add(new LatentDefect { Id = "d-mouse", SurfaceDay = s.Day + 5, Source = "mouse-nest", Text = "chewed" });
        Assert.True(SwitchRules.ClearMouseNest(s));
        Assert.False(s.Switch.MouseNest);
        Assert.DoesNotContain(s.Defects, d => d.Source == "mouse-nest");

        s.Switch.BlownLampPort = 2;
        Assert.True(SwitchRules.ReplaceLamp(s, 2));
        Assert.Equal(-1, s.Switch.BlownLampPort);

        // 3. Cable capacity exhaustion alert fires once when pillar approaches full (>=85%)
        var cable = c.Cables[0];
        int cap = CapacityRules.PairCapacity(s, cable);
        for (int i = 0; i < cap; i++)
        {
            s.Customers.Add(new Customer
            {
                Id = $"c-fill-{i}",
                Name = $"Sub {i}",
                Archetype = "family",
                Live = true,
                Installed = true,
                SocketFitted = true,
                LotId = cable.Lots[i % cable.Lots.Count],
            });
        }
        SwitchRules.FrameDailyTick(s, c, new DetRng(99));
        Assert.Contains($"{cable.Id}:100", s.Switch.ExhaustionAlerts);
        int alertCount = s.Log.Count(e => e.Text.Contains("FULL"));
        SwitchRules.FrameDailyTick(s, c, new DetRng(99));
        Assert.Equal(alertCount, s.Log.Count(e => e.Text.Contains("FULL")));

        // 4. Staff cable landing step advances an arrived coiled cable on a depot workday
        var projCable = c.Cables.FirstOrDefault(k => k.Project is not null);
        if (projCable is not null)
        {
            s.HasDepot = true;
            s.ProjectsDone.Add(projCable.Project!);
            s.StaffMembers.Add(new StaffMember
            {
                Id = "st-test",
                Name = "Jory",
                Does = new() { TicketKind.Install },
                JobsPerDay = 2,
                AccuracyPermille = 950,
            });
            Assert.Equal(LandStage.Coiled, SwitchRules.Stage(s, projCable));
            StaffRules.EndOfDay(s, c, new DetRng(7), dayEnded: 2); // weekday
            Assert.True(SwitchRules.Stage(s, projCable) >= LandStage.Mounted);
        }

        // 5. SaveCodec v54 round-trips dead jumpers, twists & exhaustion alerts cleanly
        s.Switch.MouseNest = true;
        s.Switch.BlownLampPort = 4;
        s.Switch.DeadJumpers.Add(new DeadJumper { Id = "dead-rt", Port = 1, CableCode = "MS", Pair = 2, CustomerName = "Test", RemovedDay = s.Day });
        var loaded = SaveCodec.FromJson(SaveCodec.ToJson(s));
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.True(loaded.Switch.MouseNest);
        Assert.Equal(4, loaded.Switch.BlownLampPort);
        Assert.Single(loaded.Switch.DeadJumpers);
        Assert.Contains($"{cable.Id}:100", loaded.Switch.ExhaustionAlerts);

        // 6. Terminal readout formats cleanly
        var lines = SwitchRules.FrameTerminalLines(loaded, c);
        Assert.Contains(lines, l => l.Contains("MOUSE NEST"));
        Assert.Contains(lines, l => l.Contains("LAMP BLOWN"));
    }
}
