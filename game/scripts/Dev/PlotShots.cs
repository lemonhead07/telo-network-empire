using Godot;
using Telo.Game.World;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// --shots=plots (GROW1 + CREW1): showcases all 6 plot growth stages (Empty FOR SALE, Pegged,
/// Footings + spinning mixer, Frame + builders, Roofed + scaffold + cherry-picker, Sold + removal van)
/// across the 6 town-start building plots for one combined verification contact sheet.
/// </summary>
public partial class GameRoot
{
    private async Task PlotShots(string path, Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var showcase = new (string Id, PlotStage Stage, string Tag)[]
        {
            ("lot-plot-ms1", PlotStage.Empty,    "0-empty-forsale"),
            ("lot-plot-ms2", PlotStage.Pegged,   "1-pegged"),
            ("lot-plot-cl1", PlotStage.Footings, "2-footings-mixer"),
            ("lot-plot-cl2", PlotStage.Frame,    "3-frame-builders"),
            ("lot-plot-cl3", PlotStage.Roofed,   "4-roofed-picker"),
            ("lot-plot-cl4", PlotStage.Sold,     "5-sold-van"),
        };

        _plotStageOverride = showcase.ToDictionary(x => x.Id, x => x.Stage);
        SyncPlots();
        TickCrews(1.2);
        _sky.SetHour(13.5f);
        SyncNightLights();

        foreach (var (id, _, tag) in showcase)
        {
            if (!_plotViews.TryGetValue(id, out var pv)) continue;
            var host = pv.Host;
            await shot($"-plots-{tag}",
                host.ToGlobal(new Vector3(4.5f, 3.8f, 12.8f)),
                host.ToGlobal(new Vector3(0.6f, 1.5f, 1.5f)), null);
        }

        _plotStageOverride = null;
        SyncPlots();
        GD.Print("PLOTS SHOTS OK");
    }
}
