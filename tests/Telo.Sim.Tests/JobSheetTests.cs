using Telo.Sim.Minigames.Install;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Tests;

/// <summary>The job sheet (IN3, D76): the customer judges only what they can see; a callback in time takes its defect away.</summary>
public class JobSheetTests
{
    private static InstallJob Done(HouseNeed house, int seat, params string[] standard)
    {
        var j = InstallJob.Generate(5, "c1", "Ada", faultPermille: 0, house: house);
        while (j.NextStep is { } step)
        {
            if (j.TerminationNext(step)) Assert.True(j.Terminate(step, seat, Tiredness.Rested));
            else Assert.True(j.Do(step));
            foreach (var id in standard) j.DoStandard(InstallJob.StandardIndex(id));
        }
        Assert.True(j.Test().DialTone);
        return j;
    }

    [Fact]
    public void The_verdict_never_mentions_what_is_in_the_wall()
    {
        // wet, and the box done badly: a loose termination, no drip loop, no seal. Nothing a customer can see.
        var hidden = Done(HouseNeed.Wet, 500, "spare").Evaluate();
        Assert.Equal(4, hidden.Defects.Count);                                // two loose terminations, no drip loop, no seal
        var v = JobSheets.Verdict(hidden.Seen!);
        Assert.Equal(5, v.Stars);
        Assert.Null(v.Callback);
        Assert.All(hidden.Defects, d => Assert.DoesNotContain(d, v.Line));

        // a busy house left without its second screw or staples: that they can see, and say
        var busy = Done(HouseNeed.Busy, InstallJob.SeatAt, "spare").Evaluate();
        var b = JobSheets.Verdict(busy.Seen!);
        Assert.Equal(3, b.Stars);
        Assert.Equal("screw", b.Callback);
        Assert.Equal(DefectKind.Wear, busy.KindOf(b.Defect));
        Assert.Contains("wobbles", b.Line);

        // untested and late cost a star each, never below one
        Assert.Equal(1, JobSheets.Verdict(new Seen(busy.Seen!.Skipped, false, 90)).Stars);
    }

    [Fact]
    public void A_callback_made_in_time_takes_its_defect_away_and_a_star_comes_back_and_the_sheet_survives_a_save()
    {
        var sim = TestContent.NewGame(42); var s = sim.State;
        var gen = new Telo.Sim.Planet.PlanetGen(1983);
        for (int i = 0; i < 60 && Onboarding.Current(s, sim.Content) != OnboardingStep.Free; i++) sim.GodNextStage(gen);
        var cust = s.Customers.Last(x => x.Live && x.LotId is not null);
        cust.Installed = false; cust.SocketFitted = false; s.Modems = Math.Max(1, s.Modems);
        Assert.True(JobSheets.Started(s, sim.Content));
        var screw = InstallJob.Standard[InstallJob.StandardIndex("screw")];
        var seen = new Seen(new[] { ("screw", 0) }, true, 0);
        Assert.True(sim.ApplyInstallOutcome(new InstallOutcome(cust.Id, true, true, 60, 0, false, new[] { screw.Defect }, new[] { screw.Kind }, Seen: seen)));
        var sheet = sim.LastSheet!;
        Assert.Equal(4, sheet.Stars);
        Assert.True(JobSheets.Open(s, sheet));
        Assert.Same(sheet, JobSheets.CallbackAt(s, cust.LotId!));

        // a save keeps the sheet; one from before IN3 loads with none
        var json = SaveCodec.ToJson(s);
        Assert.Equal(sheet.CallbackDefect, SaveCodec.FromJson(json).Sheets.Single(x => x.Id == sheet.Id).CallbackDefect);
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        node["version"] = 31; node.Remove("sheets");
        Assert.Empty(SaveCodec.FromJson(node.ToJsonString(), sim.Content).Sheets);

        Assert.False(sim.CallBack(sheet.Id, Tools.None));                        // the toolbox is in the van
        Assert.True(sim.CallBack(sheet.Id, Tools.Toolbox));
        Assert.DoesNotContain(s.Defects, d => d.Id == sheet.CallbackDefect);
        Assert.Equal(5, sheet.Stars);
        Assert.Null(JobSheets.CallbackAt(s, cust.LotId!));
        Assert.False(sim.CallBack(sheet.Id, Tools.Toolbox));                     // once
    }
}
