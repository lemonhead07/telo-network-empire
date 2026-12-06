using Telo.Sim.Act;
using Telo.Sim.Planet;
using Telo.Sim.Plan;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class AppointmentTests
{
    [Fact]
    public void Planning_asks_them_to_be_in_overnight_they_agree_they_are_home_for_it_and_a_missed_visit_is_remembered()
    {
        var sim = Simulation.NewGame(TestContent.Db, 11);
        var gen = TestContent.Planet(11);
        var s = sim.State; var c = sim.Content;
        s.Modems = 20;
        sim.AddCustomer("Ada Firth", "family", 30); sim.AddCustomer("Bo Wren", "family", 30);   // past the first hour: people keep hours
        for (int i = 0; i < 12; i++) { s.MessagesWaiting = 1; sim.TakeEnquiry(); }
        int tomorrow = s.Day + 1;
        while (Clock.IsWeekend(tomorrow)) tomorrow++;

        // a household that is out at work, wanted at eleven on a weekday
        var away = Work.StaffRules.Tickets(s, c).First(t => t.LotId is { } l && HomeRules.HasCar(c.Lots[l]));
        var lot = c.Lots[away.LotId!];
        Assert.NotNull(PlanRules.AwayAt(s, c, lot, tomorrow, 5 * 60));
        var sheet = PlanRules.PlanFor(s, tomorrow);
        sheet.Slots.Clear();
        sheet.Slots.Add(new PlanSlot { TicketKey = away.Key });
        PlanRules.Lay(s, c, gen, sheet);
        sheet.Slots[0].Start = 5 * 60;
        AppointmentRules.Sync(s, c, sheet, Work.StaffRules.Tickets(s, c).ToDictionary(t => t.Key));
        var appt = AppointmentRules.For(s, away.Key)!;
        Assert.Equal(AppointmentStatus.Asked, appt.Status);

        // they ring back overnight: agreed (eleven, or the evening if they can't get off work)
        while (s.Day < tomorrow) sim.Sleep();
        Assert.Equal(AppointmentStatus.Confirmed, appt.Status);
        Assert.Contains(appt.Start, new[] { 5 * 60, AppointmentRules.EveningStart });
        s.Minute = appt.Start + 10;
        Assert.Null(HomeRules.WhyNot(s, c, lot));                         // home for it
        Assert.StartsWith("Booked", Guidance.Next(s, c).Text);            // and it's what to do now

        // nobody came: they remember (no job was ever on the clock)
        Assert.Null(s.OnJob);
        sim.Sleep();
        Assert.Null(AppointmentRules.For(s, away.Key));
        Assert.Contains(s.Log, e => e.Text.Contains("nobody came"));
    }

    private static (Simulation Sim, Minigames.Install.InstallJob Job, string Lot, Appointment Booked) BookedInstall()
    {
        var sim = Simulation.NewGame(TestContent.Db, 11);
        var s = sim.State; var c = sim.Content;
        s.Modems = 20;
        sim.AddCustomer("Ada Firth", "family", 30);
        for (int i = 0; i < 4; i++) { s.MessagesWaiting = 1; sim.TakeEnquiry(); }
        var t = Work.StaffRules.Tickets(s, c).First(x => x.Kind == Work.TicketKind.Install && x.LotId is not null);
        var a = new Appointment { TicketKey = t.Key, LotId = t.LotId!, Day = s.Day, Start = 3 * 60, End = 3 * 60 + AppointmentRules.Window, Status = AppointmentStatus.Confirmed };
        s.Appointments.Add(a);
        s.Minute = a.Start;
        var job = sim.NewInstallJob(s.Customers.First(x => $"install:{x.Id}" == t.Key).Id)!;
        sim.StartJob(t.LotId!, job);
        return (sim, job, t.LotId!, a);
    }

    /// <summary>TIME1 (D63): on a job the clock moves with your progress, so a slow hand and a quick one end at the same minute.</summary>
    [Fact]
    public void A_jobs_clock_covers_exactly_its_planned_minutes_whatever_real_time_it_takes_and_a_tidy_booked_job_is_tipped()
    {
        var ends = new List<int>();
        foreach (double pause in new[] { 0.5, 240.0 })   // real seconds between steps: brisk, and four minutes of dithering
        {
            var (sim, job, lot, a) = BookedInstall();
            var s = sim.State;
            int start = s.Minute;
            Assert.Equal(start, a.Begun);   // started inside the window
            long before = s.Cash;
            while (job.NextStep is { } step)
            {
                sim.Live(pause, default);    // at the job: the clock creeps, but never past the step in hand
                Assert.True(s.Minute <= DayClock.Mark(s.OnJob!, s.OnJob!.Done + 1));
                job.Do(step);
                sim.RecordInstall(job);
            }
            sim.Live(pause, default);
            job.Test(); sim.RecordInstall(job);
            Assert.True(sim.ApplyInstallOutcome(job.Evaluate()));
            Assert.Null(s.OnJob);
            Assert.Equal(start + job.PlannedMinutes, s.Minute);
            Assert.Equal(before + AppointmentRules.BonusPay, s.Cash);
            ends.Add(s.Minute);
        }
        Assert.Single(ends.Distinct());

        // a slip: the job still takes its time, but no tip
        var (sim2, job2, _, _) = BookedInstall();
        long cash = sim2.State.Cash;
        while (job2.NextStep is { } st) { job2.Do(st); sim2.RecordInstall(job2); }
        job2.Slip(Telo.Sim.Minigames.Install.InstallStep.DropWire);
        job2.Test(); sim2.RecordInstall(job2);
        Assert.True(sim2.ApplyInstallOutcome(job2.Evaluate()));
        Assert.Equal(cash, sim2.State.Cash);
    }

    /// <summary>TIME1 (D63): walk away and the clock runs faster; past the job's settlement it is called off. It costs goodwill, never the work.</summary>
    [Fact]
    public void Walking_off_past_the_settlement_calls_the_job_off_and_keeps_the_work_done()
    {
        var (sim, job, lot, a) = BookedInstall();
        var s = sim.State; var c = sim.Content;
        var gen = TestContent.Planet(11);
        var cust = s.Customers.First(x => x.Id == job.CustomerId);
        int sat = cust.Satisfaction;
        for (int i = 0; i < 2; i++) { job.Do(job.NextStep!.Value); sim.RecordInstall(job); }
        int done = job.StepsDone;

        // where you stand: at the house you're at the job; in another settlement you've left it
        Assert.Equal(0, DayClock.Where(s, c, gen, Places.Dir(gen, c, lot)).Away);
        var elsewhere = c.Lots.Values.First(l => l.Site != c.Lots[lot].Site);
        Assert.True(DayClock.Where(s, c, gen, Places.Dir(gen, c, elsewhere.Id)).Left);

        int m = s.Minute;
        sim.Live(10, new DayContext(Away: 0.5));   // half way to the edge: half way from the cruise to the fastest
        Assert.Equal(m + (int)(10 * (DayClock.Cruise + DayClock.AwayMax) / 2), s.Minute);
        Assert.NotNull(s.OnJob);
        sim.Live(1, new DayContext(Away: 1, Left: true));
        Assert.Null(s.OnJob);
        Assert.Null(AppointmentRules.For(s, a.TicketKey));                          // counts as the missed visit, not twice
        Assert.Equal(sat - AppointmentRules.MissedSatisfaction, cust.Satisfaction);
        Assert.Contains(s.Log, e => e.Text.Contains("gave up on today's visit"));
        Assert.Contains(Work.StaffRules.Tickets(s, c), t => t.Key == a.TicketKey);   // back on the rail
        Assert.Equal(done, sim.NewInstallJob(cust.Id)!.StepsDone);                    // and the work is still on the wall
    }
    /// <summary>
    /// TIME2: holding E stops the clock and a one-hold job's minutes pass when it's done; walking off warns before it calls
    /// off; the player's day length (D65) slows what the clock does by itself, but never the wait at home.
    /// </summary>
    [Fact]
    public void Held_work_passes_its_minutes_when_done_and_the_day_length_slows_the_clock_but_not_the_wait_at_home()
    {
        var (sim, _, _, _) = BookedInstall();
        var s = sim.State; var c = sim.Content;
        Assert.Equal(0, DayClock.Rate(s, c, new DayContext(Working: true)));
        Assert.False(DayClock.Leaving(s, new DayContext(Away: DayClock.WarnAway / 2)));
        Assert.True(DayClock.Leaving(s, new DayContext(Away: DayClock.WarnAway)));
        string? said = null;
        sim.CalledOff += text => said = text;
        sim.Live(1, new DayContext(Away: 1, Left: true));
        Assert.Contains("gave up on today's visit", said);

        int m = s.Minute;
        sim.Worked(45);
        Assert.Equal(m + 45, s.Minute);
        s.Appointments.Clear(); s.Plans.Clear(); s.MessagesWaiting = 0;
        Assert.Equal(DayClock.Cruise / 2, DayClock.Rate(s, c, default, pace: 0.5));
        Assert.Equal(DayClock.HomeSpeedUp, DayClock.Rate(s, c, new DayContext(AtHome: true), pace: 0.5));
        Assert.True(DayClock.SpeedingUp(s, new DayContext(AtHome: true)));
        Assert.False(DayClock.SpeedingUp(s, new DayContext(AtHome: true, AtDesk: true)));
    }
}
