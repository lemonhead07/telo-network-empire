using Telo.Sim.Minigames.Install;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>A steady hand at the terminations (IN2, D76): let go as the screw seats; early is loose, late a nicked wire.</summary>
public class TerminationTests
{
    private static InstallJob ToTheBox()
    {
        var j = InstallJob.Generate(5, "c1", "Ada", faultPermille: 0);
        while (j.NextStep == InstallStep.DropWire) Assert.True(j.Do(InstallStep.DropWire));
        Assert.True(j.TerminationNext(InstallStep.JunctionBox));
        return j;
    }

    [Fact]
    public void The_judgement_is_pure_and_tiredness_narrows_the_window_and_generous_doubles_it()
    {
        int w = InstallJob.Window(Tiredness.Rested, false);
        Assert.Equal(Seat.Seated, InstallJob.Judge(InstallJob.SeatAt, Tiredness.Wrecked));
        Assert.Equal(Seat.Seated, InstallJob.Judge(InstallJob.SeatAt - w, Tiredness.Rested));
        Assert.Equal(Seat.Loose, InstallJob.Judge(InstallJob.SeatAt - w - 1, Tiredness.Rested));
        Assert.Equal(Seat.Nicked, InstallJob.Judge(InstallJob.SeatAt + w + 1, Tiredness.Rested));
        Assert.Equal(Seat.Nicked, InstallJob.Judge(1000, Tiredness.Rested, generous: true));            // held right through
        Assert.Equal(Seat.Loose, InstallJob.Judge(InstallJob.SeatAt - 40, Tiredness.Wrecked));          // a rested hand's seat, shaking
        Assert.Equal(Seat.Seated, InstallJob.Judge(InstallJob.SeatAt - 40, Tiredness.Wrecked, generous: true));
        Assert.All(Enumerable.Range(0, 1001), r => Assert.Equal(InstallJob.Judge(r, Tiredness.Tired), InstallJob.Judge(r, Tiredness.Tired)));
        Assert.True(InstallJob.Window(Tiredness.Tired, false) < w && InstallJob.Window(Tiredness.Rested, true) == 2 * w);
    }

    [Fact]
    public void A_nicked_wire_fails_the_test_and_is_done_again_and_a_loose_one_passes_today_and_breaks_later()
    {
        var nicked = ToTheBox();
        Assert.True(nicked.Terminate(InstallStep.JunctionBox, 900, Tiredness.Rested));
        Assert.Equal(Seat.Nicked, nicked.SeatOf(InstallStep.JunctionBox));
        while (nicked.NextStep is { } st) nicked.Do(st);
        var r = nicked.Test();
        Assert.False(r.DialTone);
        Assert.Equal(InstallStep.JunctionBox, r.FaultAt);
        Assert.True(nicked.TerminationNext(InstallStep.JunctionBox));
        Assert.True(nicked.Terminate(InstallStep.JunctionBox, InstallJob.SeatAt, Tiredness.Rested));
        while (nicked.NextStep is { } st) nicked.Do(st);
        Assert.True(nicked.Test().DialTone);
        Assert.Empty(nicked.Evaluate().Defects);

        var loose = ToTheBox();
        Assert.True(loose.Terminate(InstallStep.JunctionBox, 500, Tiredness.Rested));
        while (loose.NextStep is { } st) loose.Do(st);
        Assert.True(loose.Test().DialTone);
        var o = loose.Evaluate();
        Assert.Single(o.Defects);
        Assert.Equal(DefectKind.Hidden, o.KindOf(0));
    }

    [Fact]
    public void Shift_E_takes_half_the_minutes_and_a_termination_survives_a_save()
    {
        var slow = ToTheBox(); var fast = ToTheBox();
        int before = slow.ElapsedMinutes;
        slow.Terminate(InstallStep.JunctionBox, InstallJob.SeatAt, Tiredness.Rested);
        fast.Terminate(InstallStep.JunctionBox, InstallJob.SeatAt, Tiredness.Rested, fast: true);
        Assert.Equal((slow.ElapsedMinutes - before + 1) / 2, fast.ElapsedMinutes - before);

        var sim = TestContent.NewGame();
        var cust = sim.TakeEnquiry()!;
        var job = sim.NewInstallJob(cust.Id)!;
        while (job.NextStep == InstallStep.DropWire) job.Do(InstallStep.DropWire);
        job.Terminate(InstallStep.JunctionBox, 100, Tiredness.Rested);
        sim.RecordInstall(job);
        var again = new Simulation(sim.Content, SaveCodec.FromJson(SaveCodec.ToJson(sim.State))).NewInstallJob(cust.Id)!;
        Assert.Equal(Seat.Loose, again.SeatOf(InstallStep.JunctionBox));

        // a save from before IN2 loads, its terminations seated
        var node = System.Text.Json.Nodes.JsonNode.Parse(SaveCodec.ToJson(sim.State))!.AsObject();
        node["version"] = 30;
        foreach (var i in node["installs"]!.AsObject()) i.Value!.AsObject().Remove("seats");
        var old = SaveCodec.FromJson(node.ToJsonString(), sim.Content);
        Assert.Equal(GameState.CurrentVersion, old.Version);
        Assert.Equal(Seat.Seated, new Simulation(sim.Content, old).NewInstallJob(cust.Id)!.SeatOf(InstallStep.JunctionBox));
    }
}
