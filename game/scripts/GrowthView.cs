using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// GROW1 + CREW1 (D78, docs/THE_WORLD_GROWS.md): visual construction stages for building plots
/// (<c>plot.for-sale</c>, <c>plot.pegs</c>, <c>plot.footings</c>, <c>plot.frame</c>, <c>plot.scaffold</c>, <c>plot.sold</c>)
/// and simple code-driven looping animations + EA7 synth sounds for active crews (<c>crew.builder</c>,
/// <c>crew.mixer</c>, <c>crew.cherry-picker</c>, <c>crew.removal-van</c>) within 80 m of the player.
/// </summary>
public partial class GameRoot
{
    private sealed class PlotVisual
    {
        public required LotView Lot { get; init; }
        public required Node3D Host { get; init; }
        public PlotStage Rendered { get; set; } = (PlotStage)(-1);
        public List<Node3D> Mixers { get; } = new();
        public List<(Node3D Root, Vector3 BasePos, float Phase)> Builders { get; } = new();
        public List<(Node3D Boom, Node3D? Bucket)> Pickers { get; } = new();
        public List<Node3D> Tailgates { get; } = new();
        public string? CrewSound { get; set; }
        public double SoundTimer { get; set; }
    }

    private readonly Dictionary<string, PlotVisual> _plotViews = new();
    private Dictionary<string, PlotStage>? _plotStageOverride;
    private double _crewTime;

    private void BuildPlots()
    {
        foreach (var lot in _town.Lots)
        {
            if (!lot.Lot.Plot) continue;
            var host = new Node3D { Name = $"Plot-{lot.Lot.Id}", Transform = lot.Body.Transform };
            _town.Root.AddChild(host);
            _plotViews[lot.Lot.Id] = new PlotVisual { Lot = lot, Host = host };
        }
        SyncPlots();
    }

    private PlotStage PlotStageNow(string lotId) =>
        _plotStageOverride is not null && _plotStageOverride.TryGetValue(lotId, out var ov)
            ? ov
            : Growth.StageOf(Sim.State, lotId);

    private void SyncPlots()
    {
        foreach (var (id, pv) in _plotViews)
        {
            var stage = PlotStageNow(id);
            if (stage == pv.Rendered) continue;
            bool wasBuilt = pv.Rendered >= PlotStage.Empty;
            pv.Rendered = stage;
            RebuildPlot(pv, stage);
            if (wasBuilt && stage > PlotStage.Empty && pv.Host.IsInsideTree())
            {
                var pos = pv.Host.GlobalPosition;
                var up = pv.Host.GlobalBasis.Y;
                Juice.PopScale(stage == PlotStage.MovedIn ? pv.Lot.Body : pv.Host, 1.12f, 0.34f);
                Juice.DustPuff(pos + up * 0.6f, 2.2f, 8, new Color(0.82f, 0.76f, 0.66f, 0.56f));
                if (stage == PlotStage.MovedIn)
                {
                    Juice.RingPulse(pos + up * 0.25f, new Color(1.0f, 0.80f, 0.22f), 5.5f, 0.7f, up);
                    Juice.ConfettiBurst(pos + up * 3.0f, 24);
                    Sfx.Play("build.complete.pop", pos + up * 1.5f);
                }
            }
        }
    }

    private static void RebuildPlot(PlotVisual pv, PlotStage stage)
    {
        foreach (var c in pv.Host.GetChildren()) c.QueueFree();
        pv.Mixers.Clear();
        pv.Builders.Clear();
        pv.Pickers.Clear();
        pv.Tailgates.Clear();
        pv.CrewSound = null;

        // House body is shown once Roofed (inside scaffold), Sold, or MovedIn; door is usable only once MovedIn
        bool showHouse = stage >= PlotStage.Roofed;
        bool solidHouse = stage >= PlotStage.Sold;
        pv.Lot.Body.Visible = showHouse;
        pv.Lot.Door.CollisionLayer = stage == PlotStage.MovedIn ? 2u : 0u;
        foreach (var cs in pv.Lot.Body.GetChildren().OfType<CollisionShape3D>())
            cs.SetDeferred(CollisionShape3D.PropertyName.Disabled, !solidHouse);

        Node3D AddProp(string propId, Vector3 pos, float yawDeg = 0f)
        {
            var n = Props.Make(propId);
            n.Position = pos;
            n.RotationDegrees = new Vector3(0, yawDeg, 0);
            pv.Host.AddChild(n);
            return n;
        }

        void AddBuilder(Vector3 pos, float yawDeg, float phase)
        {
            var b = AddProp("crew.builder", pos, yawDeg);
            pv.Builders.Add((b, pos, phase));
        }

        void AddMixer(Vector3 pos, float yawDeg)
        {
            var m = AddProp("crew.mixer", pos, yawDeg);
            if (FindPart(m, "drum-pivot") is { } drum) pv.Mixers.Add(drum);
        }

        switch (stage)
        {
            case PlotStage.Empty:
                AddProp("plot.for-sale", new Vector3(-2.0f, 0f, 4.9f), 8f);
                break;

            case PlotStage.Pegged:
                AddProp("plot.pegs", Vector3.Zero);
                AddProp("plot.for-sale", new Vector3(-2.8f, 0f, 5.2f), 10f);
                AddBuilder(new Vector3(2.4f, 0f, 3.6f), -35f, 0.3f);
                pv.CrewSound = "crew.hammer";
                break;

            case PlotStage.Footings:
                AddProp("plot.footings", Vector3.Zero);
                AddMixer(new Vector3(4.2f, 0f, 3.8f), -28f);
                AddBuilder(new Vector3(2.6f, 0f, 3.9f), 55f, 0.0f);
                AddBuilder(new Vector3(-2.4f, 0f, 3.2f), 25f, 1.7f);
                pv.CrewSound = "crew.mixer";
                break;

            case PlotStage.Frame:
                AddProp("plot.frame", Vector3.Zero);
                AddMixer(new Vector3(4.5f, 0f, 3.6f), -20f);
                AddBuilder(new Vector3(-1.8f, 0f, 4.1f), 165f, 0.4f);
                AddBuilder(new Vector3(2.1f, 0f, 4.0f), -160f, 2.2f);
                pv.CrewSound = "crew.hammer";
                break;

            case PlotStage.Roofed:
                AddProp("plot.scaffold", Vector3.Zero);
                var picker = AddProp("crew.cherry-picker", new Vector3(5.6f, 0f, 4.8f), -35f);
                if (FindPart(picker, "boom-pivot") is { } boom)
                    pv.Pickers.Add((boom, FindPart(picker, "bucket-pivot")));
                AddBuilder(new Vector3(-2.3f, 0f, 4.5f), 175f, 1.0f);
                pv.CrewSound = "crew.hammer";
                break;

            case PlotStage.Sold:
                AddProp("plot.sold", new Vector3(-2.1f, 0f, 5.0f), 6f);
                var van = AddProp("crew.removal-van", new Vector3(4.9f, 0f, 5.8f), 180f);
                if (FindPart(van, "tailgate-pivot") is { } gate) pv.Tailgates.Add(gate);
                AddBuilder(new Vector3(3.1f, 0f, 4.4f), -145f, 0.6f);
                pv.CrewSound = "crew.tailgate";
                break;

            case PlotStage.MovedIn:
                // Finished house active; all construction props & crews cleared
                break;
        }
    }

    private static Node3D? FindPart(Node root, string name)
    {
        if (root is Node3D n3 && root.Name.ToString().Equals(name, StringComparison.OrdinalIgnoreCase)) return n3;
        foreach (var c in root.GetChildren())
            if (FindPart(c, name) is { } found) return found;
        return null;
    }

    /// <summary>CREW1: lightweight code-driven looping tweens + distance-gated EA7 foley (within 80 m).</summary>
    private void TickCrews(double delta)
    {
        if (_plotViews.Count == 0) return;
        _crewTime += delta;
        float t = (float)_crewTime;
        var eye = _player.GlobalPosition;
        bool force = _plotStageOverride is not null;

        foreach (var pv in _plotViews.Values)
        {
            if (pv.Rendered is PlotStage.Empty or PlotStage.MovedIn) continue;
            float distSq = force ? 0f : pv.Host.GlobalPosition.DistanceSquaredTo(eye);
            if (distSq > 80f * 80f) continue;

            // Cement mixer drum spins continuously around its tilted local Y axis
            foreach (var drum in pv.Mixers)
                drum.RotateY((float)delta * 2.6f);

            // Builders bob & lean rhythmically while hammering/working
            foreach (var (root, basePos, phase) in pv.Builders)
            {
                float s = Mathf.Sin(t * 6.5f + phase);
                root.Position = basePos + new Vector3(0, Mathf.Abs(s) * 0.045f, 0);
                root.Rotation = new Vector3(0.08f * s, root.Rotation.Y, 0.04f * Mathf.Cos(t * 3.2f + phase));
            }

            // Cherry picker boom slowly elevates & lowers, bucket stays level
            foreach (var (boom, bucket) in pv.Pickers)
            {
                float angle = -0.18f + 0.16f * Mathf.Sin(t * 0.85f);
                boom.Rotation = new Vector3(angle, boom.Rotation.Y, boom.Rotation.Z);
                if (bucket is not null) bucket.Rotation = new Vector3(-angle, bucket.Rotation.Y, bucket.Rotation.Z);
            }

            // Removal van tailgate gently cycles down for unloading
            foreach (var gate in pv.Tailgates)
            {
                float open = 0.55f + 0.25f * Mathf.Sin(t * 0.9f);
                gate.Rotation = new Vector3(open, gate.Rotation.Y, gate.Rotation.Z);
            }

            // Distance-gated EA7 synth foley (< 45 m, daytime interactive play)
            if (!force && !GameSettings.Automated && !_night && pv.CrewSound is { } sfx && distSq < 45f * 45f)
            {
                pv.SoundTimer -= delta;
                if (pv.SoundTimer <= 0)
                {
                    pv.SoundTimer = sfx == "crew.mixer" ? 2.4 : 3.6;
                    Sfx.Play(sfx, pv.Host.GlobalPosition);
                    if (sfx == "crew.hammer")
                        Juice.Sparks(pv.Host.GlobalPosition + pv.Host.GlobalBasis.Y * 1.4f, pv.Host.GlobalBasis.Y, 4, new Color(1.0f, 0.84f, 0.42f));
                    else if (sfx == "crew.mixer")
                        Juice.DustPuff(pv.Host.GlobalPosition + pv.Host.GlobalBasis.Y * 0.8f, 0.85f, 2);
                }
            }
        }
    }
}
