using Godot;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// The job spike on the desk (IN3): every signed sheet goes on it, the newest on top, showing its stars and its line. PIP
/// names a callback once, the first time a sheet on it has one open. The rules are `Town/JobSheets.cs`.
/// </summary>
public partial class GameRoot
{
    private JobSpike _spike = null!;
    private JobSheetPaperView? _sheetsView;
    private WorldScreen? _sheetsScreen;
    private HeldPaper? _sheetsPaper;

    private void BuildSpike(Node3D room, float back)
    {
        _spike = new JobSpike { Position = new Vector3(0.98f, 0.74f, back + 0.66f) };
        room.AddChild(_spike);
        _spike.Hot.Prompt = SpikePrompt;
        _spike.Hot.CanUse = () => Sim.State.Sheets.Count > 0;
        _spike.Hot.OnUse = () =>
        {
            if (_sheetsPaper is null || Sim.State.Sheets.Count == 0) return;
            Audio.Sfx.Play("paper.slip", _spike.GlobalPosition);
            _sheetsView?.Rebuild();
            Lift(_sheetsPaper);
        };

        _sheetsView = new JobSheetPaperView { Sim = Sim, NameOf = NameOf };
        _sheetsScreen = Screen(_spike, _sheetsView, 0.34f, new Vector3(0, 0.14f, 0), new Vector3(-90, 0, 0), glows: false);
        _sheetsPaper = Paper(_spike.Hot, _sheetsScreen, "the job sheets", () => Telo.Sim.Content.InterfaceTier.Paper, new Color(0.95f, 0.93f, 0.85f), 0.016f);
    }

    private string NameOf(string customerId) => Sim.State.Customers.FirstOrDefault(c => c.Id == customerId)?.Name ?? "someone who moved away";

    private string SpikePrompt()
    {
        var s = Sim.State;
        if (s.Sheets.Count == 0) return "";
        string open = s.Sheets.Where(x => JobSheets.Open(s, x)).Select(x => NameOf(x.CustomerId)).FirstOrDefault() is { } who
            ? $". A callback waits at {who}'s" : "";
        string under = string.Join(", ", s.Sheets.AsEnumerable().Reverse().Skip(1).Take(3).Select(x => $"{NameOf(x.CustomerId).Split(' ')[^1]} {x.Stars}"));
        return $"The job spike: {s.Sheets.Count} sheet{(s.Sheets.Count == 1 ? "" : "s")}" + (under.Length > 0 ? $". Underneath: {under}" : "") + open;
    }

    /// <summary>Twice a second, cheap: the spike catches up only when a sheet is added or changes.</summary>
    private void WatchSheets()
    {
        _spike.Show(Sim.State.Sheets, NameOf);
        if (Sim.State.Sheets.Any(x => JobSheets.Open(Sim.State, x))) _pip.Once("callback");
    }
}
