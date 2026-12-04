using Godot;
using Telo.Game.World;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// --shots=screw (IN2, with --from=act1): the junction box's terminal screw from close up, half seated, seated, and left
/// loose (standing proud) after an early let-go. Prints a SCREW line with each judgement.
/// </summary>
public partial class GameRoot
{
    private async Task ScrewShots(Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var houses = _town.Lots.Where(l => l.Install is not null).ToList();
        var home = houses.FirstOrDefault(h => !Sim.State.Customers.Any(c => c.LotId == h.Lot.Id) && !Sim.State.NezLots.Contains(h.Lot.Id));
        if (home is null) { GD.Print("SCREW no unsigned house"); return; }
        var cust = Sim.AddCustomer(home.Lot.Resident, "family", 20, installed: false);
        cust.LotId = home.Lot.Id; cust.SocketFitted = false;
        Sim.State.Modems = Math.Max(Sim.State.Modems, 1);
        _kitEverywhere = true;
        StartInstall(home, cust);
        if (!Sim.Installs.TryGetValue(home.Lot.Id, out var job)) return;
        while (job.NextStep == InstallStep.DropWire && job.Do(InstallStep.DropWire)) { }
        while (job.TwistNext(InstallStep.JunctionBox) && job.Do(InstallStep.JunctionBox)) { }
        var site = home.Install!;
        site.Sync();
        Vector3 L(float x, float y, float z) => home.Body.ToGlobal(new Vector3(x, y, z));
        var eye = L(-3.42f, 0.98f, 3.86f);
        foreach (var (name, t) in new[] { ("half", 0.4f), ("seated", 0.75f) })
        {
            var at = site.DevHold(InstallStep.JunctionBox, t);
            await Frames(2);
            if (at is { } a) await shot($"-screw-{name}", eye, a, null);
            GD.Print($"SCREW {name}: t={t} judged {InstallJob.Judge((int)(t * 1000), Tiredness.Rested)}");
        }
        site.DevHold(InstallStep.JunctionBox, 0);
        job.Terminate(InstallStep.JunctionBox, 450, Tiredness.Rested);
        site.Sync();
        await Frames(2);
        InstallSite.DevNoMarks = true;
        await Frames(2);
        await shot("-screw-loose", L(-3.36f, 0.93f, 3.72f), L(-3.6f, 0.89f, 3.59f), null);   // from the side: it stands proud
        InstallSite.DevNoMarks = false;
        GD.Print($"SCREW loose: {job.SeatOf(InstallStep.JunctionBox)}; defects {string.Join("; ", job.Evaluate().Defects)}");
    }
}
