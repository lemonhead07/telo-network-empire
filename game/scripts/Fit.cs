using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Net;

namespace Telo.Game;

/// <summary>
/// Lines have readings, kit has a spec (FIT1; the rules are <see cref="LineReadings"/>). In the world: a loaded cable's coil
/// pit by the road at its far end, a concrete box with a stencilled lid. Hold E there to cut the loading coil out of the next
/// pair that needs it (an order waiting for broadband first) and joint it through. The test set's needle and the cables' tags
/// are at the frame (<see cref="SwitchboardStation"/>).
/// </summary>
public partial class GameRoot
{
    /// <summary>Each loaded cable's coil pit (the autoplay presses these too).</summary>
    private readonly Dictionary<string, Interactable> _pits = new();

    private void BuildPits()
    {
        foreach (var k in _content.Cables.Where(k => k.Loaded))
        {
            var (site, east, south) = Telo.Sim.Act.Places.PitSpot(_planet, _content, k);
            var pit = new Interactable { Name = $"CoilPit-{k.Code}", CollisionLayer = 2, CollisionMask = 0, Visible = false };
            var concrete = new Color(0.62f, 0.61f, 0.58f);
            var pitModel = Props.Make("street.pit", () => new LowPoly()
                .Box(new Vector3(0, 0.06f, 0), new Vector3(0.9f, 0.12f, 0.7f), concrete)                                  // the pit's rim
                .Box(new Vector3(0, 0.125f, 0), new Vector3(0.78f, 0.012f, 0.58f), new Color(0.3f, 0.33f, 0.3f))          // the iron lid
                .Box(new Vector3(-0.3f, 0.135f, 0), new Vector3(0.06f, 0.01f, 0.1f), new Color(0.22f, 0.24f, 0.22f))      // its lifting keyhole
                .Instance("Pit"));
            pit.AddChild(pitModel);
            pit.AddChild(new LowPoly()
                .Box(new Vector3(0.62f, 0.45f, 0), new Vector3(0.05f, 0.9f, 0.05f), new Color(0.85f, 0.85f, 0.82f))       // the marker post
                .Box(new Vector3(0.62f, 0.84f, 0.03f), new Vector3(0.14f, 0.1f, 0.006f), new Color(0.95f, 0.75f, 0.15f))  // its plate
                .Instance("MarkerPost"));
            pit.AddChild(new Label3D
            {
                Text = $"LC\n{k.Code}", Position = new Vector3(0.62f, 0.84f, 0.035f), FontSize = 40, PixelSize = 0.0016f,
                Modulate = new Color(0.12f, 0.1f, 0.08f), OutlineSize = 0, Shaded = true,
            });
            pit.AddChild(new Label3D
            {
                Text = "LOADING COILS", Position = new Vector3(0.05f, 0.133f, 0), Rotation = new Vector3(-Mathf.Pi / 2, 0, 0), FontSize = 40,
                PixelSize = 0.0022f, Modulate = new Color(0.55f, 0.57f, 0.52f), OutlineSize = 0, Shaded = true,
            });
            pit.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.9f, 0.3f, 0.7f) }, Position = new Vector3(0, 0.15f, 0) });
            pit.Prompt = () => PitPrompt(k);
            pit.CanUse = () => LineReadings.NextToDeload(Sim.State, _content, k) is not null;
            pit.HoldSeconds = () => pit.CanUse() ? LineReadings.DeloadMinutes / (float)Telo.Sim.Act.Places.MinutesPerSecond : 0f;
            pit.StartSound = () => "tool.clip";
            pit.OnUse = () =>
            {
                if (LineReadings.NextToDeload(Sim.State, _content, k) is not { } who || !LineReadings.Deload(Sim.State, _content, who)) return;
                Sfx.Play("sw.jumper.in", pit.GlobalPosition);
                _pip.Once("deload");
            };
            // FIT1 + HO1: work points on the coil pit (lift lid -> cut coil -> joint through), no bare progress bar
            WorkPoints.Attach(pit, _ => new[]
            {
                new WorkPlace(new Vector3(-0.22f, 0.14f, 0.12f), "lift"),
                new WorkPlace(new Vector3(0.0f, 0.15f, 0.0f), "cut"),
                new WorkPlace(new Vector3(0.20f, 0.15f, -0.06f), "solder"),
            });
            AddChild(pit);
            pit.GlobalTransform = TownBuilder.Place(_planet, site, (float)east, (float)south);
            _pits[k.Id] = pit;
        }
    }

    private string PitPrompt(CableDef k)
    {
        var s = Sim.State;
        if (LineReadings.NextToDeload(s, _content, k) is not { } who) return $"The {k.Name} cable's loading coil pit: every pair in use is de-loaded";
        int left = s.Customers.Count(x => x.Live && LineReadings.For(s, _content, x) is { Coil: true } r && r.Cable.Id == k.Id);
        return $"The {k.Name} cable's loading coil pit ({left} pair{(left == 1 ? "" : "s")} still loaded): hold E to cut the coil out of {who.Name}'s pair ({LineReadings.DeloadMinutes} minutes)";
    }

    /// <summary>The slow tick: a pit shows once its cable is in service.</summary>
    private void WatchPits()
    {
        foreach (var (id, pit) in _pits)
            pit.Visible = _content.Cable(id) is { } k && (k.Project is null || Telo.Sim.Build.ProjectRules.Done(Sim.State, k.Project));
    }
}
