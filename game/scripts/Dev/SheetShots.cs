using Godot;
using Telo.Game.World;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// --shots=sheets (IN3, with --from=act1): an install signed off with the visible points skipped, the signed sheet on the
/// board by the door; then a few more sheets, the spike on the desk. Prints a SHEET line per sheet with its stars and line.
/// </summary>
public partial class GameRoot
{
    private async Task SheetShots(Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var s = Sim.State;
        var houses = _town.Lots.Where(l => l.Install is not null && l.Lot.Kind == Telo.Sim.Content.LotKind.House && !s.Customers.Any(c => c.LotId == l.Lot.Id) && !s.NezLots.Contains(l.Lot.Id))
            .OrderBy(l => (Sim.HouseOf(l.Lot.Id) & HouseNeed.Busy) != 0 ? 0 : 1).ToList();   // the first one shown has children: a socket wants its second screw
        if (houses.Count == 0) { GD.Print("SHEET no unsigned house"); return; }
        _kitEverywhere = true;
        LotView? first = null;
        foreach (var (home, skip) in houses.Take(4).Select((h, i) => (h, i)))
        {
            var cust = Sim.AddCustomer(home.Lot.Resident, "family", 60, installed: false);
            cust.LotId = home.Lot.Id; cust.SocketFitted = false;
            s.Modems = Math.Max(s.Modems, 1);
            StartInstall(home, cust);
            if (!Sim.Installs.TryGetValue(home.Lot.Id, out var job)) continue;
            for (int guard = 0; guard < 60 && job.NextStep is { } step; guard++)
            {
                bool ok = job.TerminationNext(step) ? job.Terminate(step, InstallJob.SeatAt, Tiredness.Rested) : job.Do(step);
                if (!ok) { GD.Print($"SHEET stuck at {step} ({home.Lot.Resident})"); break; }
                // the first house: nothing of the standard; the others, everything
                if (skip > 0) for (int i = 0; i < InstallJob.Standard.Count; i++) job.DoStandard(i);
            }
            if (skip != 2) job.Test();
            if (skip == 0 && home.Install is { } blank)
            {
                // the sheet before it is signed: JOB SHEET above the printed lines
                var bat = blank.Sheet.GlobalPosition; var bb = blank.GlobalBasis;
                _player.PlaceAt(bat + bb * new Vector3(-1.2f, -1.2f, -1.6f), bb.Z);
                await Frames(3);
                await shot("-sheet-blank", bat + bb * new Vector3(0.12f, 0.02f, -0.62f), bat, null);
            }
            home.Install!.Sheet.OnUse!();   // sign off, as E on the board does
            if (home.Install.Fitted && Sim.LastSheet is { } sheet) GD.Print($"SHEET {cust.Name}: {sheet.Stars} stars, \"{sheet.Line}\" callback={sheet.Callback ?? "-"} (house {job.House})");
            first ??= home;
        }
        if (first?.Install is { } site)
        {
            var at = site.Sheet.GlobalPosition;
            var basis = site.GlobalBasis;
            _player.PlaceAt(at + basis * new Vector3(-1.2f, -1.2f, -1.6f), basis.Z);   // indoors, or the door shuts and the sheet is taken
            await Frames(3);
            await shot("-sheet", at + basis * new Vector3(0.12f, 0.02f, -0.62f), at, null);
        }
        _spike.Show(s.Sheets, NameOf);
        var hq = _town.Hq;
        Vector3 R(float x, float y, float z) => hq.ToGlobal(new Vector3(x, y, z));
        _player.PlaceAt(R(RoomBuilder.DoorX + 3f, 0.3f, RoomBuilder.D / 2 + 3f), hq.GlobalBasis.Z);
        await Frames(4);
        var spike = _spike.GlobalPosition;
        await shot("-spike", spike + hq.GlobalBasis * new Vector3(0.02f, 0.32f, 0.3f), spike + hq.GlobalBasis * new Vector3(0, 0.03f, 0), null);
        GD.Print($"SHEET spike: {SpikePrompt()}");
    }
}
