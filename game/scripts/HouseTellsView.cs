using Godot;
using Telo.Game.World;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// The house's tells (IN1): what each house needs of the standard shows on the house itself (a bent aerial, a green stain
/// down the wall, cracked render, a trike by the door), so reading the house is the skill. None in the first hour, when every
/// house is plain (<c>Simulation.HouseOf</c>); after that, what the seed says. The rules are `InstallJob.HouseNeeds`.
/// </summary>
public partial class GameRoot
{
    private bool? _tellsFor;

    /// <summary>Twice a second, cheap: only does anything the moment the first hour ends (or a game loads).</summary>
    private void WatchHouseTells()
    {
        bool on = Onboarding.Reached(Sim.State, _content, OnboardingStep.Free);
        if (_tellsFor == on) return;
        _tellsFor = on;
        foreach (var lot in _town.Lots.Where(l => l.Install is not null))
            lot.Install!.ShowHouse(Sim.HouseOf(lot.Lot.Id));
    }
}

/// <summary>
/// --shots=house (IN1, with --from=act1): one house for each tell, from the street; then a house mid-install with every point of
/// the standard open, and with it done. Prints a HOUSE line per lot shown with what it needs.
/// </summary>
public partial class GameRoot
{
    private async Task HouseShots(Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        WatchHouseTells();
        var houses = _town.Lots.Where(l => l.Install is not null).ToList();
        foreach (var need in new[] { HouseNeed.Exposed, HouseNeed.Wet, HouseNeed.Render, HouseNeed.Busy })
        {
            var lot = houses.FirstOrDefault(l => (Sim.HouseOf(l.Lot.Id) & need) != 0);
            if (lot is null) { GD.Print($"HOUSE none needs {need}"); continue; }
            GD.Print($"HOUSE {lot.Lot.Id} {lot.Lot.Resident}: {Sim.HouseOf(lot.Lot.Id)}");
            Vector3 L(float x, float y, float z) => lot.Body.ToGlobal(new Vector3(x, y, z));
            // each tell from where you'd stand to notice it, a few metres off
            var (from, at) = need switch
            {
                HouseNeed.Exposed => (L(1.5f, 1.7f, 9f), L(3.6f, 3.2f, 3.6f)),
                HouseNeed.Wet => (L(0.6f, 1.7f, 7.5f), L(-1.1f, 1.6f, 3.6f)),
                HouseNeed.Render => (L(0.2f, 1.7f, 7f), L(1.4f, 1.6f, 3.6f)),
                _ => (L(2.5f, 1.7f, 8.5f), L(0, 0.6f, 2.5f)),
            };
            await shot($"-house-{need.ToString().ToLowerInvariant()}", from, at, null);
        }
        // an install with the standard open on every stage (all stages begun), from the wall outside and inside
        // a house that needs nothing yet signs, so every pale mark is there for the camera
        var home = houses.FirstOrDefault(h => !Sim.State.Customers.Any(c => c.LotId == h.Lot.Id) && !Sim.State.NezLots.Contains(h.Lot.Id));
        if (home is null) { GD.Print($"HOUSE no unsigned house of {houses.Count}"); return; }
        var cust = Sim.AddCustomer(home.Lot.Resident, "family", 20, installed: false);
        cust.LotId = home.Lot.Id; cust.SocketFitted = false;
        Sim.State.Modems = Math.Max(Sim.State.Modems, 1);
        _kitEverywhere = true;
        StartInstall(home, cust);
        GD.Print($"HOUSE install at {home.Lot.Id}: job {(Sim.Installs.ContainsKey(home.Lot.Id) ? "started" : "not started")}, modems {Sim.State.Modems}");
        if (Sim.Installs.TryGetValue(home.Lot.Id, out var job))
        {
            while (job.NextStep is { } st && job.Do(st)) { }   // the job's own work done, the standard not yet
            home.Install!.Sync();
            await Frames(3);
            Vector3 L(float x, float y, float z) => home.Body.ToGlobal(new Vector3(x, y, z));
            await shot("-standard-open", L(-2.6f, 1.4f, 5.6f), L(-3.6f, 1.3f, 3.5f), null);
            for (int i = 0; i < InstallJob.Standard.Count; i++) job.DoStandard(i);
            home.Install.Sync();
            await Frames(3);
            await shot("-standard-done", L(-2.6f, 1.4f, 5.6f), L(-3.6f, 1.3f, 3.5f), null);
            await shot("-standard-inside", L(-2.2f, 1.2f, 1.7f), L(-3.77f, 0.3f, 1.5f), null);
            GD.Print($"HOUSE install at {home.Lot.Id}: standard done {string.Join(",", Enumerable.Range(0, InstallJob.Standard.Count).Where(job.StandardDone).Select(i => InstallJob.Standard[i].Id))}");
        }
    }
}
