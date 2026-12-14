using Godot;
using Telo.Game.World;
using Telo.Sim.Content;

namespace Telo.Game;

/// <summary>
/// --shots=ages (AGE1): pictures Main Street (day & night), Sol's window + phone box, and a village
/// across Acts 0-5 so every decade's swaps (cars, roofs, lamps, phone box, NezTel van, Sol's display,
/// and night window router glow) can be verified in one combined contact sheet.
/// </summary>
public partial class GameRoot
{
    private async Task AgeShots(string path, Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var sol = _town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Shop);
        // Ensure NezTel's van is present so Acts 0-1 vs Acts 2-5 livery swap is visible on Main Street
        if (_nezVan is null)
        {
            _nezVan = new Node3D { Name = "NezVan", Transform = TownBuilder.Place(_planet, -34, 11.5f, 90, 0.05f) };
            _town.Root.AddChild(_nezVan);
        }

        // Capture Acts 0..5 in one single run (day Main Street + Sol's window/phone box, plus Act 0 vs Act 5 night)
        for (int act = 0; act <= 5; act++)
        {
            _ageShotAct = act;
            _ages.Sync(act, _nezVan);
            foreach (var l in _town.Lots) if (l.Car is not null) l.Car.Visible = true;
            _sky.SetHour(13.5f);
            SyncNightLights();

            await shot($"-ages-act{act}-street",
                TownBuilder.Place(_planet, -46f, 21f, 0, 3.8f).Origin,
                TownBuilder.Place(_planet, -4f, 8f, 0, 2.5f).Origin, null);

            if (sol is not null)
                await shot($"-ages-act{act}-sol",
                    sol.Body.ToGlobal(new Vector3(0.4f, 1.85f, 11.6f)),
                    sol.Body.ToGlobal(new Vector3(0.2f, 1.35f, 3.6f)), null);
        }

        // Night shots: Act 0 (warm windows + sodium lamps) vs Act 5 (router LEDs + cool white LED lamps)
        foreach (int act in new[] { 0, 5 })
        {
            _ageShotAct = act;
            _ages.Sync(act, _nezVan);
            _nightHour = 22.5f;
            _sky.SetHour(22.5f);
            SyncNightLights();
            await shot($"-ages-act{act}-night",
                TownBuilder.Place(_planet, -22f, 20f, 0, 2.8f).Origin,
                TownBuilder.Place(_planet, 22f, 8f, 0, 2.0f).Origin, null);
        }
        _nightHour = null;
        _ageShotAct = null;
        GD.Print("AGES SHOTS OK");
    }
}
