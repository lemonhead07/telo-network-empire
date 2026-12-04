using Godot;
using Telo.Game.Player;
using Telo.Game.World;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// HO4, no jobs done at the door: a fault and a job sheet's callback are mended inside the house, at the part of the line that's
/// wrong (<see cref="InstallSite"/>'s repair marks and the sheet's pale mark). The sim judges (`RepairJob`, `JobSheets`).
/// </summary>
public partial class GameRoot
{
    /// <summary>Houses with a callback under way (the door stays open; not saved: a load puts the callback back at the door).</summary>
    private readonly HashSet<string> _callingBack = new();

    private void StartRepairAt(LotView view, Fault fault, Customer cust)
    {
        if (Sim.StartRepair(view.Lot.Id, fault.Id) is not { } job) return;
        string lotId = view.Lot.Id;
        OpenDoor(view, true);
        _pip.Once("repair");
        view.Install!.BeginRepair(job, fault.Text,
            listen: () =>
            {
                bool tone = job.Listen();
                Sim.RepairWorked(lotId);
                view.Install.NoteListen(tone);
                if (!tone) return;
                if (Sim.FinishRepair(lotId, KitOnSite()))
                {
                    view.Install.EndRepair();
                    _pip.Once("repair-done");
                }
            },
            check: step =>
            {
                if (job.Check(step, KitOnSite()) is { } here) { Sim.RepairWorked(lotId); if (here) _pip.Once("repair-found"); }
            },
            redo: step => { if (job.Redo(step, KitOnSite())) Sim.RepairWorked(lotId); },
            KitOnSite, Cargo.Names);
    }

    private void StartCallbackAt(LotView view, JobSheet sheet, Customer cust)
    {
        string lotId = view.Lot.Id;
        _callingBack.Add(lotId);
        OpenDoor(view, true);
        view.Install!.BeginCallback(sheet.Callback!, sheet.CallbackMinutes, () =>
        {
            if (!Sim.CallBack(sheet.Id, KitOnSite())) return;
            Worked(sheet.CallbackMinutes);
            _callingBack.Remove(lotId);
            view.Install.EndCallback();
        }, KitOnSite, Cargo.Names);
    }

    /// <summary>Twice a second: a repair or callback whose fault or sheet has gone another way (a lineman, a storm) is put away.</summary>
    private void WatchRepairs()
    {
        foreach (var v in _town.Lots)
        {
            if (v.Install is not { } site) continue;
            if (site.Repairing && (!Sim.Repairs.TryGetValue(v.Lot.Id, out var r) || !Sim.State.Faults.Any(f => f.Id == r.FaultId)))
            {
                Sim.Repairs.Remove(v.Lot.Id);
                site.EndRepair();
            }
            if (site.CallingBack && JobSheets.CallbackAt(Sim.State, v.Lot.Id) is null)
            {
                _callingBack.Remove(v.Lot.Id);
                site.EndCallback();
            }
        }
    }
}
