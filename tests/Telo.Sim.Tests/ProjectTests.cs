using Telo.Sim.Almanac;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class ProjectTests
{
    private static void Build(Simulation sim, string id)
    {
        var s = sim.State; var p = sim.Content.Project(id)!;
        // EA2b: the parts first, at the Yard (a crate on the van, or a lorry load the next morning)
        if (!ProjectRules.Started(s, id) && YardRules.NeedsParts(p) && !YardRules.Bought(s, id))
            Assert.True(YardRules.Buy(s, sim.Content, p), YardRules.CantBuy(s, sim.Content, p));
        for (int guard = 0; guard < 200 && !ProjectRules.Done(s, id); guard++)
        {
            if (ProjectRules.ProgressOf(s, id).WaitUntil > s.Day || s.Parts.TryGetValue(id, out var o) && o.ArrivesDay > s.Day) { sim.Sleep(); continue; }
            Assert.True(ProjectRules.Do(s, sim.Content, p, Tools.All), ProjectRules.Blocked(s, sim.Content, p, Tools.All));
        }
        Assert.True(ProjectRules.Done(s, id));
    }

    /// <summary>
    /// No project stands inside a building (2026-12-05: Bring the valley home stood on the Yard's west wall, its work points inside
    /// the wall). Half the building's width and a little more: a house is 8 m across, the Yard's shed 16 m, the depot 9.8 m, Sol's
    /// and the farm about 8.
    /// </summary>
    [Fact]
    public void No_project_stands_inside_a_building()
    {
        var c = TestContent.Db;
        foreach (var p in c.Projects)
            foreach (var lot in c.Lots.Values.Where(l => l.Site == p.Site))
            {
                double clear = lot.Kind switch { LotKind.Yard => 9.5, LotKind.Depot => 6.0, _ => 5.0 };
                double d = Math.Sqrt((lot.East - p.East) * (lot.East - p.East) + (lot.South - p.South) * (lot.South - p.South));
                Assert.True(d >= clear, $"{p.Id} at ({p.East}, {p.South}) is {d:0.0} m from {lot.Id}'s middle, inside it");
            }
    }

    [Fact]
    public void Each_project_opens_the_next_part_of_the_game_and_nothing_comes_before_what_it_needs()
    {
        var sim = Simulation.NewGame(TestContent.Db, 11);
        var s = sim.State; var c = sim.Content;
        while (!Onboarding.Reached(s, c, OnboardingStep.Free)) sim.GodNextStage(null);
        s.Cash = 10_000;
        var church = c.Project("proj-church-poles")!;

        // locked until the farm is served and there are six subscribers; Church Lane can't be signed until it's built
        Assert.NotNull(ProjectRules.Locked(s, c, church));
        Assert.DoesNotContain(TownRules.Prospects(s, c), l => l.Id.StartsWith("lot-cl-"));
        for (int i = 0; i < 6; i++) sim.AddCustomer($"Sub {i}", "family", 20);
        Ledger.LedgerRules.Serve(s, c, "prem-adeyemi-farm", alreadyBuilt: true);   // the farm line is up
        Assert.Null(ProjectRules.Locked(s, c, church));
        Assert.Equal(church.Id, ProjectRules.Next(s, c)?.Id);

        // EA2b: it starts once its parts are bought at the Yard and the crate is at the site
        long cash = s.Cash;
        Assert.Contains("Yard", ProjectRules.Blocked(s, c, church, Tools.All)!);
        Assert.True(YardRules.Buy(s, c, church));
        Assert.Equal(cash - church.Cost, s.Cash);
        Assert.Contains("parts crate", ProjectRules.Blocked(s, c, church, Tools.Pole)!);
        Assert.True(ProjectRules.Do(s, c, church, Tools.Parts));
        // kit matters: a pole for the first step, nothing happens without it
        Assert.False(ProjectRules.Do(s, c, church, Tools.Toolbox));
        Assert.Contains("pole", ProjectRules.Blocked(s, c, church, Tools.None)!);
        Build(sim, church.Id);
        Assert.Equal(cash - church.Cost, s.Cash);
        Assert.Contains(TownRules.Prospects(s, c), l => l.Id.StartsWith("lot-cl-"));

        // the village waits for its act; the modem bank waits for its Almanac page and the depot
        var cabinet = c.Project("proj-eastgate-cabinet")!;
        for (int i = 0; i < 6; i++) sim.AddCustomer($"More {i}", "family", 20);
        Assert.Contains("not until", ProjectRules.Locked(s, c, cabinet)!);
        s.ActIndex = 1;
        Build(sim, cabinet.Id);
        Assert.Contains(TownRules.Prospects(s, c), l => l.Id.StartsWith("lot-eg-"));

        var bank = c.Project("proj-modem-bank")!;
        s.ActIndex = 2;
        Assert.Contains("Almanac", ProjectRules.Locked(s, c, bank)!);
        s.Entries["alm-14k"] = EntryStatus.Recalled;
        Assert.Contains("depot", ProjectRules.Locked(s, c, bank)!);
        s.HasDepot = true;   // the lease (StaffRules.LeaseDepot) wants staff first; only the depot itself matters here
        int lines = Net.BoardRules.Home(s).LinesIn;
        Build(sim, bank.Id);
        Assert.Equal(lines + 8, Net.BoardRules.Home(s).LinesIn);

        // the leased line: a form, then NezTel's engineer in ten days; it brings income and a bill
        var leased = c.Project("proj-leased-line")!;
        int start = s.Day;
        Build(sim, leased.Id);
        Assert.True(s.Day - start >= 10);
        Assert.Equal(5L * s.LiveSubscribers, ProjectRules.MonthlyRevenue(s, c));
        Assert.Equal(120L, ProjectRules.MonthlyCost(s, c));

        // your own microwave hop ends NezTel's bill
        for (int i = 0; i < 14; i++) sim.AddCustomer($"Later {i}", "family", 20);
        Build(sim, "proj-microwave");
        Assert.Equal(0L, ProjectRules.MonthlyCost(s, c));
        Assert.NotNull(ProjectRules.Locked(s, c, c.Project("proj-cold-store")!));   // the datacentre is the boom's (Act 3)
    }
    [Fact]
    public void A_crossed_pair_is_found_by_the_test_and_costs_a_revisit_never_progress()
    {
        // HO2: the Eastgate pillar is dug, stood and its main cable run; "Wire the main pairs into the pillar" (connect, two ends) is next, then "Test every pair"
        var sim = Simulation.NewGame(TestContent.Db, 11);
        var s = sim.State; var c = sim.Content;
        s.ActIndex = 1;
        var cab = c.Project("proj-eastgate-cabinet")!;
        int wire = cab.Steps.FindIndex(x => x.Kind == StepKind.Connect), test = cab.Steps.FindIndex(x => x.Kind == StepKind.Test);
        Assert.True(wire >= 0 && test > wire);
        s.Projects[cab.Id] = new ProjectProgress { Step = wire };

        // a hurry takes half the time; the first end goes on the wrong terminal, and nothing says so
        Assert.True(ProjectRules.CanHurry(s, cab));
        Assert.Equal((cab.Steps[wire].Minutes + 1) / 2, ProjectRules.Minutes(s, cab, hurry: true));
        Assert.True(ProjectRules.Do(s, c, cab, Tools.All, crosses: true));
        Assert.True(ProjectRules.Do(s, c, cab, Tools.All));
        Assert.Equal(test, ProjectRules.ProgressOf(s, cab.Id).Step);
        int events = s.Log.Count;

        // the test finds it: back to that one end (the rest of the wiring stands), with a word why
        Assert.True(ProjectRules.Do(s, c, cab, Tools.All));
        var prog = ProjectRules.ProgressOf(s, cab.Id);
        Assert.Equal(wire, prog.Step);
        Assert.Equal(cab.Steps[wire].Clicks - 1, prog.Click);
        Assert.True(ProjectRules.Revisiting(s, cab));
        Assert.False(ProjectRules.CanHurry(s, cab));   // put right carefully
        Assert.Equal(events + 1, s.Log.Count);
        Assert.Contains("crossed", s.Log[^1].Text);
        Assert.Contains("pair 1", ProjectRules.NextVerb(s, cab));

        // one end put right, then the test again, and it's built: what was done stayed done
        Assert.True(ProjectRules.Do(s, c, cab, Tools.All));
        Assert.Equal(test, ProjectRules.ProgressOf(s, cab.Id).Step);
        Assert.True(ProjectRules.Do(s, c, cab, Tools.All));
        Assert.True(ProjectRules.Done(s, cab.Id));

        // careful work draws nothing from the seed (the script player's runs don't move); a hurry does, the same on every run
        var a = Simulation.NewGame(TestContent.Db, 5); var b = Simulation.NewGame(TestContent.Db, 5);
        foreach (var sm in new[] { a, b }) { sm.State.ActIndex = 1; sm.State.Projects[cab.Id] = new ProjectProgress { Step = wire }; }
        ulong before = a.State.RngState;
        a.ProjectStep(cab, Tools.All);
        Assert.Equal(before, a.State.RngState);
        b.ProjectStep(cab, Tools.All, hurry: true);
        Assert.NotEqual(before, b.State.RngState);
    }

    [Fact]
    public void The_core_ends_when_the_board_is_lit_masts_wait_for_it_and_old_mobile_saves_move_up_an_act()
    {
        var sim = Simulation.NewGame(TestContent.Db, 11);
        var s = sim.State; var c = sim.Content;
        Assert.Equal("act5-core", c.Acts[5].Id);
        Assert.Equal("act5-mobile", c.Acts[6].Id);   // ids are labels: mobile keeps its id at index 6 (D46)
        var mast = c.Project("proj-first-mast")!;
        Assert.Equal(6, mast.Act);
        Assert.Contains("proj-dc-lit", mast.RequiresProjects);

        // every project but the finale built: still in The Core (it ends on the lit board, not a count)
        s.ActIndex = 5;
        s.FiredAnnouncements.Add("ann-smartphone");
        foreach (var p in c.Projects.Where(p => p.Act <= 5 && p.Id != "proj-dc-lit")) ProjectRules.Finish(s, c, p);
        Assert.False(ActRules.TryAdvance(s, c));
        ProjectRules.Finish(s, c, c.Project("proj-dc-lit")!);
        Assert.True(ActRules.TryAdvance(s, c));
        Assert.Equal(6, s.ActIndex);

        // a v18 save made in mobile (then index 5) is in mobile still; one made in Act 4 stays there
        var node = System.Text.Json.Nodes.JsonNode.Parse(Save.SaveCodec.ToJson(s))!;
        node["version"] = 18; node["actIndex"] = 5;
        Assert.Equal(6, Save.SaveCodec.FromJson(node.ToJsonString(), c).ActIndex);
        node["actIndex"] = 4;
        Assert.Equal(4, Save.SaveCodec.FromJson(node.ToJsonString(), c).ActIndex);
    }

    [Fact]
    public void A_project_cant_start_until_its_parts_are_bought_at_the_yard_and_on_site()
    {
        var sim = Simulation.NewGame(TestContent.Db, 11);
        var s = sim.State; var c = sim.Content;
        var gen = new Planet.PlanetGen(1983);
        while (!Onboarding.Reached(s, c, OnboardingStep.Free)) sim.GodNextStage(null);
        for (int i = 0; i < 6; i++) sim.AddCustomer($"Sub {i}", "family", 20);
        Ledger.LedgerRules.Serve(s, c, "prem-adeyemi-farm", alreadyBuilt: true);
        s.Cash = 5_000;
        var church = c.Project("proj-church-poles")!;
        var yard = YardRules.Lot(c)!;
        var me = new Act.ActorState { Place = yard.Id, VanAt = yard.Id, IgnoreHours = true };
        var site = Act.Places.Project(church.Id);

        // the site won't start without the parts (the script player follows the "what next" line there and back)
        Assert.Contains("Yard", Act.Actions.WhyNot(sim, new Act.ActorState { Place = site, VanAt = site, Holding = Tools.Pole }, gen, "project:do")!);

        // buy them at the counter: paid there, and a crate rides on the van
        long cash = s.Cash;
        Assert.True(Act.Actions.Perform(sim, me, gen, $"yard:buy:{church.Id}"));
        Assert.Equal(cash - church.Cost, s.Cash);
        Assert.DoesNotContain(Act.Actions.For(sim, me, gen), a => a.Id == $"yard:buy:{church.Id}");   // bought once

        // drive to the site with empty hands: still nothing until the crate is off the van and at the site
        Assert.True(Act.Actions.Perform(sim, me, gen, $"go:{site}"));
        Assert.Contains("parts crate", Act.Actions.WhyNot(sim, me, gen, "project:do")!);
        Assert.True(Act.Actions.Perform(sim, me, gen, "take:Parts"));
        Assert.True(Act.Actions.Perform(sim, me, gen, "project:do"));
        Assert.True(ProjectRules.Started(s, church.Id));
        Assert.Equal(Tools.None, me.Holding);                                        // the crate stays at the site
        Assert.DoesNotContain(Act.Actions.For(sim, me, gen), a => a.Id == "take:Parts");   // and none left on the van
        Assert.Empty(s.Parts);

        // big parts come on the Yard's lorry the next working morning (never a Sunday); a parts order survives a save
        var millbrook = c.Project("proj-millbrook")!;
        Assert.Equal(PartsBy.Lorry, millbrook.Parts);
        s.ActIndex = 2;
        foreach (var r in millbrook.RequiresProjects) ProjectRules.GodBuild(s, c, c.Project(r)!);
        for (int i = 0; i < 30; i++) sim.AddCustomer($"More {i}", "family", 20);
        Assert.Null(ProjectRules.Locked(s, c, millbrook));
        Assert.True(YardRules.Buy(s, c, millbrook));
        var loaded = Save.SaveCodec.FromJson(Save.SaveCodec.ToJson(s), c);
        Assert.True(loaded.Parts[millbrook.Id].Lorry);
        Assert.Contains("lorry", ProjectRules.Blocked(s, c, millbrook, Tools.All)!);
        Assert.NotEqual(DayOfWeek.Sunday, Clock.Weekday(s.Parts[millbrook.Id].ArrivesDay));
        while (s.Day < s.Parts[millbrook.Id].ArrivesDay) sim.Sleep();
        Assert.Null(ProjectRules.Blocked(s, c, millbrook, Tools.None));             // no crate to carry: it's at the site
        Assert.True(ProjectRules.Do(s, c, millbrook, Tools.None));

        // paperwork has nothing to buy: the leased line is paid for when you start it
        var leased = c.Project("proj-leased-line")!;
        Assert.Equal(PartsBy.None, leased.Parts);
        Assert.NotNull(YardRules.CantBuy(s, c, leased));

        // the Yard keeps trade hours: shut on Sundays
        while (Clock.Weekday(s.Day) != DayOfWeek.Sunday) sim.Sleep();
        Assert.NotNull(HomeRules.WhyNot(s, c, yard));
    }

    [Fact]
    public void A_street_box_plan_is_the_same_for_the_same_seed_and_sends_every_street_pair_to_a_free_dry_one()
    {
        var c = TestContent.Db;
        var p = c.Project("proj-eastgate-cabinet")!;
        var a = ProjectRules.Box(Simulation.NewGame(c, 7).State, p)!;
        var b = ProjectRules.Box(Simulation.NewGame(c, 7).State, p)!;
        Assert.Equal(a.To, b.To); Assert.Equal(a.Taken, b.Taken); Assert.Equal(a.Wet, b.Wet);
        Assert.Equal(a.To.Count, a.To.Distinct().Count());
        Assert.All(a.To, m => { Assert.InRange(m, 1, a.Pairs); Assert.DoesNotContain(m, a.Taken); Assert.DoesNotContain(m, a.Wet); });
        Assert.Null(ProjectRules.Box(Simulation.NewGame(c, 7).State, c.Project("proj-church-poles")!));   // a pole line has no box
    }
}
