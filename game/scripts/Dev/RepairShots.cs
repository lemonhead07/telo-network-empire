using Godot;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// --shots=repair (HO4, with --from=act1): a repair mid-way. A customer's line goes dead at the junction box; the handset is
/// lifted and the line followed out: the socket and the skirting cable checked fine (green), the junction box found (red).
/// Then an odd job set out on Sol's counter. Prints a REPAIR line per step.
/// </summary>
public partial class GameRoot
{
    private async Task RepairShots(Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var s = Sim.State;
        var home = _town.Lots.FirstOrDefault(l => l.Install is not null && l.Lot.Kind == LotKind.House && TownRules.CustomerAt(s, l.Lot.Id) is { Installed: true });
        if (home is null) { GD.Print("REPAIR no customer's house"); return; }
        var cust = TownRules.CustomerAt(s, home.Lot.Id)!;
        home.Install!.ShowFitted();
        var fault = new Fault { Id = s.NewId("fault"), CustomerId = cust.Id, Text = "a damp terminal in the junction box", Source = "install", OpenedDay = s.Day, Stage = InstallStep.JunctionBox };
        s.Faults.Add(fault);
        _kitEverywhere = true;
        StartRepairAt(home, fault, cust);
        var site = home.Install;
        var job = Sim.Repairs[home.Lot.Id];
        site.Phone.OnUse!();
        foreach (var step in RepairJob.Line) { if (job.Found) break; site.CheckSpotFor(step)!.OnUse!(); GD.Print($"REPAIR checked {step}: {(step == job.At ? "here" : "fine")}"); }
        var basis = site.GlobalBasis;
        var socket = site.CheckSpotFor(InstallStep.Socket)!.GlobalPosition;
        _player.PlaceAt(site.ToGlobal(new Vector3(3.0f, 0.3f, -2.4f)), basis.Z);   // indoors (or the door shuts), out of the picture
        await Frames(4);
        if (home.Resident is not null) home.Resident.Visible = false;   // they stand by the window; out of the picture
        await shot("-repair-inside", site.ToGlobal(new Vector3(-1.9f, 1.45f, -0.9f)), site.ToGlobal(new Vector3(-3.7f, 0.3f, 1.4f)), null);
        var jb = site.CheckSpotFor(InstallStep.JunctionBox)!.GlobalPosition;
        await shot("-repair-box", jb + basis * new Vector3(0.9f, 0.35f, 1.4f), jb + basis * new Vector3(0, -0.15f, 0), null);
        GD.Print($"REPAIR fault still open after finding it: {s.Faults.Contains(fault)}");
        site.CheckSpotFor(InstallStep.JunctionBox)!.OnUse!();
        site.Phone.OnUse!();
        GD.Print($"REPAIR redone and listened: fixed={job.Fixed} faultClosed={!s.Faults.Contains(fault)}");

        // an odd job on Sol's counter
        var shop = _town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Shop && BenchAt(l) is not null);
        if (shop is not null)
        {
            var odd = new OddJob { Id = s.NewId("job"), LotId = shop.Lot.Id, Title = "Repair the shop's telex machine", Pay = 45, Hours = 2, ExpiresDay = s.Day + 5 };
            s.Jobs.Add(odd);
            StartOddJob(shop, odd);
            await Frames(3);
            if (_oddJobs.TryGetValue(shop.Lot.Id, out var b))
            {
                var at = b.Bench.GlobalPosition; var sb = shop.Body.GlobalBasis;
                _player.PlaceAt(at + sb * new Vector3(0, -0.6f, 3.0f), -sb.Z);
                await Frames(3);
                await shot("-repair-counter", at + sb * new Vector3(-0.6f, 0.75f, 1.6f), at, null);
            }
        }
    }
}
