using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Save;
using Telo.Sim.Work;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

public class CrewTests
{
    [Fact]
    public void Crew_requires_first_build_and_hire_and_refuses_flagships()
    {
        var sim = TestContent.NewGame(1983);
        var Content = sim.Content;
        var s = sim.State;
        s.ActIndex = 5;
        s.Cash = 50000;

        // Flagship builds can never be delegated
        var lit = Content.Project("proj-dc-lit")!;
        Assert.Null(CrewRules.CrewKindOf(lit));
        Assert.NotNull(CrewRules.CanHandOver(s, Content, lit));

        // Find two projects handled by linecrew
        var lineProjects = Content.Projects.Where(p => CrewRules.CrewKindOf(p) == CrewRules.LineCrewWork).Take(2).ToList();
        Assert.Equal(2, lineProjects.Count);

        // Start second project before building any of its kind yourself -> refused
        s.Projects[lineProjects[1].Id] = new ProjectProgress();
        Assert.Equal("build one of these yourself first", CrewRules.CanHandOver(s, Content, lineProjects[1]));

        // Complete first project of that kind by hand -> now asks to hire crew
        s.ProjectsDone.Add(lineProjects[0].Id);
        Assert.Contains("hire", CrewRules.CanHandOver(s, Content, lineProjects[1])!, StringComparison.OrdinalIgnoreCase);

        // Hire linecrew via WorkRules -> now handover succeeds
        Assert.Equal(UpgradeResult.Ok, WorkRules.Upgrade(s, Content, CrewRules.LineCrewWork));
        Assert.Null(CrewRules.CanHandOver(s, Content, lineProjects[1]));
        Assert.True(CrewRules.HandOver(s, Content, lineProjects[1].Id));
        Assert.True(CrewRules.IsDelegated(s, lineProjects[1].Id));
    }

    [Fact]
    public void Crew_finishes_a_project_step_overnight_and_completes_build()
    {
        var sim = TestContent.NewGame(1983);
        var Content = sim.Content;
        var s = sim.State;
        s.ActIndex = 2;
        s.Cash = 50000;

        var lineProjects = Content.Projects.Where(p => CrewRules.CrewKindOf(p) == CrewRules.LineCrewWork).Take(2).ToList();
        s.ProjectsDone.Add(lineProjects[0].Id);
        Assert.Equal(UpgradeResult.Ok, WorkRules.Upgrade(s, Content, CrewRules.LineCrewWork));

        var target = lineProjects[1];
        s.Projects[target.Id] = new ProjectProgress { Step = 0, Click = 0 };
        Assert.True(CrewRules.HandOver(s, Content, target.Id));

        // One overnight tick advances by 1 step
        sim.AdvanceDay();
        Assert.True(ProjectRules.Done(s, target.Id) || ProjectRules.ProgressOf(s, target.Id).Step >= 1);

        // Enough nights finishes the whole project and clears delegation
        for (int i = 0; i < 20 && !ProjectRules.Done(s, target.Id); i++) sim.AdvanceDay();
        Assert.True(ProjectRules.Done(s, target.Id));
        Assert.False(CrewRules.IsDelegated(s, target.Id));
    }

    [Fact]
    public void Crew_mistake_plants_latent_defect_that_surfaces_as_a_fault()
    {
        var sim = TestContent.NewGame(42);
        var Content = sim.Content;
        var s = sim.State;
        s.ActIndex = 2;
        s.Cash = 50000;

        // Add a live customer at a real lot so surfaced defects become real faults
        var lot = Content.Lots.Values.First(l => l.Kind == LotKind.House && !l.Plot);
        s.Customers.Add(new Customer
        {
            Id = "cust-crew-test", Name = lot.Resident, Archetype = lot.Archetype,
            LotId = lot.Id, Live = true, Installed = true, SocketFitted = true, MonthlyFee = 20,
        });

        var lineProjects = Content.Projects.Where(p => CrewRules.CrewKindOf(p) == CrewRules.LineCrewWork).ToList();
        s.ProjectsDone.Add(lineProjects[0].Id);
        Assert.Equal(UpgradeResult.Ok, WorkRules.Upgrade(s, Content, CrewRules.LineCrewWork));

        // Run enough delegated crew steps across seeds/projects to guarantee at least one 15% miss
        var target = lineProjects[1];
        for (int run = 0; run < 25 && !s.Defects.Any(d => d.Source == CrewRules.LineCrewWork); run++)
        {
            s.ProjectsDone.Remove(target.Id);
            s.Projects[target.Id] = new ProjectProgress { Step = 0, Click = 0 };
            s.DelegatedProjects.Add(target.Id);
            CrewRules.Night(s, Content, new DetRng(DetRng.Derive(1983, $"crew-miss-{run}")));
        }

        var defect = s.Defects.FirstOrDefault(d => d.Source == CrewRules.LineCrewWork);
        Assert.NotNull(defect);
        Assert.Equal("cust-crew-test", defect!.CustomerId);

        // Advance past SurfaceDay -> becomes a real Fault on the customer's line
        int days = defect.SurfaceDay - s.Day + 1;
        for (int i = 0; i < days; i++) sim.AdvanceDay();
        Assert.Contains(s.Faults, f => f.Source == CrewRules.LineCrewWork && f.CustomerId == "cust-crew-test");
    }

    [Fact]
    public void Save_v41_roundtrip_preserves_delegated_projects()
    {
        var sim = TestContent.NewGame(7);
        var Content = sim.Content;
        sim.State.DelegatedProjects.Add("proj-church-poles");
        var json = SaveCodec.ToJson(sim.State);
        var loaded = SaveCodec.FromJson(json, Content);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Contains("proj-church-poles", loaded.DelegatedProjects);
    }
}
