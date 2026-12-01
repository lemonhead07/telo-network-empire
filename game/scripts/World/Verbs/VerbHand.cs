using Godot;
using Telo.Game.Audio;
using Telo.Game.Player;

namespace Telo.Game.World.Verbs;

/// <summary>
/// What a project's verb has put in your hands (HO2): a cable end, the rods, a part, a pair's end, a card. One thing in your
/// hands at a time: taking one puts the rest down (<see cref="MakeRoom"/>), and kit, paper or the switchboard's tools put this
/// down in turn. Letting go is never a loss: the end slips back to the last clip, the part goes back by the crates, because
/// what is laid or set is the sim's progress, not this. Not saved.
/// </summary>
public sealed class VerbHand
{
    private readonly Func<FirstPersonController> _body;
    private FirstPersonController Body => _body();
    public Node3D? Item { get; private set; }
    /// <summary>"end", "rods", "part", "pair", "card".</summary>
    public string What { get; private set; } = "";
    public string Project { get; private set; } = "";
    /// <summary>The pair's tag on a pair's end; 0 otherwise.</summary>
    public int Tag { get; private set; }
    /// <summary>Called before taking: whatever else is in your hands is put down.</summary>
    public Action? MakeRoom { get; set; }

    /// <param name="player">The player (asked when needed: the sites are built before the player is).</param>
    public VerbHand(Func<FirstPersonController> player) => _body = player;

    public bool Empty => Item is null;
    public bool Holds(string project, string what) => Item is not null && Project == project && What == what;
    public bool HoldsFor(string project) => Item is not null && Project == project;
    /// <summary>Where the held thing is (for a cable trailing to your hand).</summary>
    public Vector3 Point => Item is { } i && i.IsInsideTree() ? i.GlobalPosition : Body.GlobalPosition + Body.Up * 1.1f;

    public void Take(string project, string what, int tag, Node3D item, Transform3D pose, bool twoHanded = false)
    {
        MakeRoom?.Invoke();
        LetGo(quiet: true);
        Item = item; What = what; Project = project; Tag = tag;
        Body.AddChild(item);
        item.Transform = pose;
        Body.Pace = twoHanded ? Cargo.TwoHandedPace : 1f;
        Sfx.Play(what == "part" ? "kit.crate" : "kit.pickup", item.GlobalPosition, db: -4);
    }

    /// <summary>Put it down (G, another thing taken, walked off, a night's sleep): it goes back where it came from.</summary>
    public void LetGo(bool quiet = false)
    {
        if (Item is not { } item) return;
        if (!quiet && item.IsInsideTree()) Sfx.Play("kit.putdown", item.GlobalPosition, db: -6);
        item.QueueFree();
        Item = null; What = ""; Project = ""; Tag = 0;
        Body.Pace = 1f;
    }

    /// <summary>Done with it: the end is tied off, the part set in place, the card handed over (no put-down sound).</summary>
    public void Used() => LetGo(quiet: true);

    /// <summary>Held low in front, a little to the right (one hand), or out in front in both (a part).</summary>
    public static Transform3D OneHand => new(new Basis(Vector3.Right, -1.1f).Rotated(Vector3.Up, 0.35f), new Vector3(0.24f, 1.3f, -0.62f));
    public static Transform3D BothHands => new(Basis.Identity, new Vector3(0f, 0.55f, -0.75f));
}
