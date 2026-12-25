using Godot;

namespace Telo.Game;

/// <summary>The watch mode's frame tick and keys (WATCH1, Dev/Watch.cs). Runs after the film camera, and while paused.</summary>
public partial class WatchRig : Node
{
    public Action<float>? Tick;
    public Action<Key>? Pressed;

    public override void _Ready() { ProcessPriority = 100001; ProcessMode = ProcessModeEnum.Always; }

    public override void _Process(double delta) => Tick?.Invoke((float)delta);

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k) { Pressed?.Invoke(k.PhysicalKeycode); GetViewport().SetInputAsHandled(); }
    }
}
