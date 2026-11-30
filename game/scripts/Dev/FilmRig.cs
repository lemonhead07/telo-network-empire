using Godot;

namespace Telo.Game;

/// <summary>Runs one callback after every other node's frame update (--film, Dev/Film.cs), so the camera it moves is drawn this frame.</summary>
public partial class FilmRig : Node
{
    public Action<float>? Tick;

    public override void _Ready() => ProcessPriority = 100000;   // lower runs first: this goes last

    public override void _Process(double delta) => Tick?.Invoke((float)delta);
}
