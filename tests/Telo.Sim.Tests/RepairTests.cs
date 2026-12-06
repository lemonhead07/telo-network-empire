using Telo.Sim.Minigames.Install;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>Repairs at the spot (HO4): listen, follow the line, redo the part that was wrong, listen again.</summary>
public class RepairTests
{
    private static (Simulation Sim, Customer Cust, Fault Fault) Broken(InstallStep? at)
    {
        var sim = TestContent.NewGame(); var s = sim.State;
        var cust = sim.TakeEnquiry()!;
        cust.Installed = true; cust.SocketFitted = true;
        var fault = new Fault { Id = s.NewId("fault"), CustomerId = cust.Id, Text = "crackles", Source = "install", OpenedDay = s.Day, Stage = at };
        s.Faults.Add(fault);
        return (sim, cust, fault);
    }

    [Fact]
    public void A_repair_is_finished_only_when_the_part_that_was_wrong_is_redone_and_listened_to()
    {
        var (sim, cust, fault) = Broken(InstallStep.JunctionBox);
        var job = sim.StartRepair(cust.LotId!, fault.Id)!;
        Assert.Equal(InstallStep.JunctionBox, job.At);
        Assert.Null(job.Check(InstallStep.Socket));                    // listen first
        Assert.False(job.Listen());
        Assert.False(job.Check(InstallStep.Socket));                   // fine here
        Assert.True(job.Redo(InstallStep.Socket));                     // redone anyway: minutes, no cure
        Assert.False(job.Listen());
        Assert.False(sim.FinishRepair(cust.LotId!, Tools.Toolbox));
        Assert.Contains(fault, sim.State.Faults);
        Assert.True(job.Check(InstallStep.JunctionBox));
        Assert.False(job.Redo(InstallStep.JunctionBox, Tools.None));   // the toolbox is in the van
        Assert.True(job.Redo(InstallStep.JunctionBox));
        Assert.False(sim.FinishRepair(cust.LotId!, Tools.Toolbox));    // not listened to yet
        Assert.True(job.Listen());
        Assert.True(sim.FinishRepair(cust.LotId!, Tools.Toolbox));
        Assert.DoesNotContain(fault, sim.State.Faults);
        Assert.Empty(sim.Repairs);
    }

    [Fact]
    public void A_skipped_point_breaks_where_it_was_skipped_and_old_faults_still_have_a_place_and_load()
    {
        // the house needed staples along the skirting and didn't get them: the fault is in the cable
        var j = InstallJob.Generate(5, "c1", "Ada", faultPermille: 0, house: HouseNeed.Busy);
        while (j.NextStep is { } step) Assert.True(j.TerminationNext(step) ? j.Terminate(step, InstallJob.SeatAt, Tiredness.Rested) : j.Do(step));
        j.DoStandard(InstallJob.StandardIndex("screw"));
        var o = j.Evaluate();
        Assert.Equal(InstallStep.Cable, o.Stages![o.Defects.ToList().FindIndex(d => d.Contains("skirting"))]);

        var (sim, cust, old) = Broken(null);
        old.Source = StormRules.Source;
        Assert.Equal(InstallStep.DropWire, RepairJob.StageOf(old));
        var anon = new Fault { Id = "fault-77", CustomerId = cust.Id };
        Assert.Equal(RepairJob.StageOf(anon), RepairJob.StageOf(new Fault { Id = "fault-77", CustomerId = "x" }));

        var node = System.Text.Json.Nodes.JsonNode.Parse(SaveCodec.ToJson(sim.State))!.AsObject();
        node["version"] = 32;
        var loaded = SaveCodec.FromJson(node.ToJsonString(), sim.Content);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Null(loaded.Faults.Single().Stage);

        // the bot's repair follows the line the same way and takes the planned minutes' worth of work
        Assert.True(sim.RepairByTheBook(cust.LotId!, old.Id, Tools.Toolbox));
        Assert.Empty(sim.State.Faults);
        Assert.True(RepairJob.PlannedMinutes(InstallStep.Socket) < RepairJob.PlannedMinutes(InstallStep.DropWire));
    }
}
