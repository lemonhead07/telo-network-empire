using Godot;
using Telo.Game.World;

namespace Telo.Game;

/// <summary>
/// --shots=demo (DEMO1, with --demo): the demo's card on the desk, propped on the answering machine, then read in your hands
/// (both sides). The card is put out by hand for the pictures; `--demo --autoplay --autoplay-until=demo` is the real check.
/// </summary>
public partial class GameRoot
{
    private async Task DemoShots(string path, Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        if (_demoCard is null || _demoPaper is null) { GD.Print("DEMO no card: run with --demo"); return; }
        _demoCard.Visible = true;
        float back = -RoomBuilder.D / 2 + 0.1f;
        Vector3 R(float x, float y, float z) => _town.Hq.ToGlobal(new Vector3(x, y, z));
        _player.PlaceAt(R(2.6f, 0.05f, 1.8f), _town.Hq.GlobalBasis * Vector3.Back);   // out of the picture
        await shot("-demo-desk", R(0.95f, 1.25f, back + 1.25f), R(0.72f, 0.8f, back + 0.5f), null);
        if (GetViewport().GetCamera3D() is not { } shotCam) return;
        shotCam.Current = false; _player.Camera.Current = true;
        _player.PlaceAt(R(0.8f, 0.05f, back + 1.2f), _town.Hq.GlobalBasis * Vector3.Forward);
        _player.Camera.Rotation = new Vector3(-0.35f, 0, 0);
        await Frames(6);
        _demoCard.OnUse!();
        await ToSignal(GetTree().CreateTimer(0.9), SceneTreeTimer.SignalName.Timeout);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-demo-read.png"));
        _demoPaper.Screen.View.OnWheel(+1);
        await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        GetViewport().GetTexture().GetImage().SavePng(path.Replace(".png", "-demo-read-2.png"));
        GD.Print($"DEMO card read={_demoRead} cap={Sim.State.ActCap}");
    }
}
