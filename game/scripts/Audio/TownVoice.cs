using Godot;

namespace Telo.Game.Audio;

/// <summary>
/// AUDIO2: Distance-attenuated 3D ambient town chatter on the "Voice" bus.
/// Plays short pre-baked offline OGG clips from <c>res://assets/audio/voice/&lt;group&gt;/</c>:
///   greet/, install_ok/, fault_grumble/, shop_sol/, market/, neztel_gripe/
/// Guardrails: ~18 m MaxDistance, 12–25 s cluster cooldown, max 2 simultaneous voices, gentle Music ducking.
/// Completely silent-safe when no voice clips are dropped in yet.
/// </summary>
public partial class TownVoice : Node3D
{
    private static TownVoice? _i;
    private static readonly Dictionary<string, List<AudioStream>> GroupClips = new();
    private static readonly Dictionary<string, double> GroupCooldown = new();
    private static int _activeVoices;
    private const int MaxSimultaneous = 2;

    private readonly List<AudioStreamPlayer3D> _pool = new();
    private readonly RandomNumberGenerator _rng = new();

    private static readonly string[] DefaultFileNames =
    {
        "01.ogg", "02.ogg", "03.ogg", "04.ogg", "05.ogg",
    };

    public override void _Ready()
    {
        Name = "TownVoice";
        _i = this;
        _rng.Randomize();
        for (int k = 0; k < MaxSimultaneous; k++)
        {
            var p = new AudioStreamPlayer3D
            {
                Bus = "Voice",
                UnitSize = 2.8f,
                MaxDistance = 18f,
                AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance,
                DopplerTracking = AudioStreamPlayer3D.DopplerTrackingEnum.Disabled,
            };
            p.Finished += () => { _activeVoices = Math.Max(0, _activeVoices - 1); Sfx.PopDuck(); };
            AddChild(p);
            _pool.Add(p);
        }
    }

    public override void _ExitTree() { if (_i == this) _i = null; }

    /// <summary>Trigger a short warm/wry town voice line at a world position (cooldown- and cap-guarded).</summary>
    public static void SayAt(string group, Vector3 pos, float cooldownMin = 12f, float cooldownMax = 25f)
    {
        if (_i is not { } tv || _activeVoices >= MaxSimultaneous) return;
        if (pos.DistanceTo(Sfx.Ear()) > 18f) return;

        double now = Time.GetTicksMsec() * 0.001;
        if (GroupCooldown.TryGetValue(group, out double nextOk) && now < nextOk) return;

        var clips = LoadGroup(group);
        if (clips.Count == 0)
        {
            // Keep cooldown so absent folders don't re-check every frame
            GroupCooldown[group] = now + 30.0;
            return;
        }

        var free = tv._pool.FirstOrDefault(p => !p.Playing);
        if (free is null) return;

        GroupCooldown[group] = now + tv._rng.RandfRange(cooldownMin, cooldownMax);
        free.Stream = clips[tv._rng.RandiRange(0, clips.Count - 1)];
        free.GlobalPosition = pos;
        free.PitchScale = tv._rng.RandfRange(0.95f, 1.05f);
        free.VolumeDb = -2f;
        _activeVoices++;
        Sfx.PushDuck();
        free.Play();
    }

    private static List<AudioStream> LoadGroup(string group)
    {
        if (GroupClips.TryGetValue(group, out var cached)) return cached;
        var list = new List<AudioStream>();
        foreach (var file in DefaultFileNames)
        {
            if (Sfx.LoadExternalStream($"res://assets/audio/voice/{group}/{file}") is { } stream)
                list.Add(stream);
        }
        GroupClips[group] = list;
        return list;
    }
}
