using Godot;

namespace Telo.Game.Audio;

/// <summary>
/// AUDIO2: Seamless dual-deck crossfading music engine on the "Music" bus.
/// Plays optional <c>res://assets/audio/music/&lt;trackId&gt;.ogg</c> files (Cyberpunk × Daft Punk × Country-Road Electric Driving).
/// When an .ogg file isn't dropped in yet, synthesizes a warm, loopable retro driving synth-groove fallback matching each
/// track's BPM &amp; key so players can immediately hear Walkman [T] switching, storm urgency, and act progression!
/// </summary>
public partial class MusicPlayer : Node
{
    public sealed record TrackMeta(string Id, string Title, float Bpm, double RootHz, bool Stormy = false, bool Bright = false);

    public static readonly IReadOnlyList<TrackMeta> Tracks = new TrackMeta[]
    {
        new("tape_01_copper_highway",  "Copper Highway",   114f, 82.41,  Bright: true),  // E minor
        new("tape_02_valley_cruise",   "Valley Cruise",    120f, 110.00, Bright: true),  // A minor
        new("tape_03_neon_switchboard","Neon Switchboard", 124f, 73.42),                 // D minor
        new("tape_04_storm_bypass",    "Storm Bypass",     132f, 65.41,  Stormy: true),  // C minor
        new("tape_05_coastal_horizon", "Coastal Horizon",  116f, 98.00,  Bright: true),  // G major
        new("station_pirate_drift",    "Pirate Drift",     122f, 87.31),                 // F minor
    };

    private static readonly Dictionary<string, TrackMeta> MetaById = Tracks.ToDictionary(t => t.Id, StringComparer.Ordinal);
    private readonly Dictionary<string, AudioStream> _cache = new();

    private AudioStreamPlayer _deckA = null!, _deckB = null!;
    private bool _useA = true;
    private float _fade = 1f;
    private float _crossfadeDur = 1.6f;
    private float _masterDb = -9f;

    public string CurrentTrackId { get; private set; } = "";
    public bool IsPlaying { get; private set; }

    public override void _Ready()
    {
        Name = "MusicPlayer";
        _deckA = new AudioStreamPlayer { Bus = "Music", VolumeDb = -80f };
        _deckB = new AudioStreamPlayer { Bus = "Music", VolumeDb = -80f };
        AddChild(_deckA);
        AddChild(_deckB);
    }

    /// <summary>Map an act index + storm flag + optional Walkman tape index to a track id.</summary>
    public static string PickContextTrack(int actIndex, bool stormOrNight, bool walkmanOn, int walkmanTapeIndex)
    {
        if (walkmanOn)
        {
            int idx = Math.Abs(walkmanTapeIndex) % 5;
            return Tracks[idx].Id;
        }
        if (stormOrNight) return "tape_04_storm_bypass";
        return actIndex switch
        {
            <= 1 => "tape_01_copper_highway",
            2 or 3 => "tape_02_valley_cruise",
            4 => "tape_03_neon_switchboard",
            _ => "tape_05_coastal_horizon",
        };
    }

    /// <summary>Crossfade smoothly to a track id (no-op if already playing that track).</summary>
    public void PlayTrack(string trackId, float crossfadeSeconds = 1.6f, float volumeDb = -9f)
    {
        _masterDb = volumeDb;
        if (trackId == CurrentTrackId && IsPlaying) return;
        if (string.IsNullOrEmpty(trackId)) { Stop(crossfadeSeconds); return; }

        var stream = LoadOrSynth(trackId);
        if (stream is null) return;

        CurrentTrackId = trackId;
        IsPlaying = true;
        _crossfadeDur = Mathf.Max(0.15f, crossfadeSeconds);
        _fade = 0f;
        _useA = !_useA;

        var active = _useA ? _deckA : _deckB;
        active.Stream = stream;
        active.VolumeDb = -80f;
        active.Play();
    }

    public void Stop(float fadeSeconds = 1.2f)
    {
        CurrentTrackId = "";
        IsPlaying = false;
        _crossfadeDur = Mathf.Max(0.15f, fadeSeconds);
        _fade = 0f;
    }

    public override void _Process(double delta)
    {
        if (_fade >= 1f) return;
        _fade = Mathf.Min(1f, _fade + (float)delta / _crossfadeDur);
        float inGain = Mathf.Sin(_fade * Mathf.Pi * 0.5f);
        float outGain = Mathf.Cos(_fade * Mathf.Pi * 0.5f);

        var active = _useA ? _deckA : _deckB;
        var prev = _useA ? _deckB : _deckA;

        active.VolumeDb = IsPlaying ? (_masterDb + Mathf.LinearToDb(Mathf.Max(0.0001f, inGain))) : -80f;
        if (prev.Playing)
        {
            prev.VolumeDb = _masterDb + Mathf.LinearToDb(Mathf.Max(0.0001f, outGain));
            if (_fade >= 1f) prev.Stop();
        }
        if (!IsPlaying && _fade >= 1f) active.Stop();
    }

    private AudioStream? LoadOrSynth(string id)
    {
        if (_cache.TryGetValue(id, out var cached)) return cached;
        var ext = Sfx.LoadExternalStream($"res://assets/audio/music/{id}.ogg", loop: true);
        if (ext is not null) { _cache[id] = ext; return ext; }

        if (!MetaById.TryGetValue(id, out var meta)) meta = Tracks[0];
        var synth = BuildFallbackGroove(meta);
        _cache[id] = synth;
        return synth;
    }

    /// <summary>
    /// Lightweight procedural 4-bar driving synth groove (kick + bassline + warm country-synth arp shimmer)
    /// so every track &amp; station feels distinct even before Lyria 4 .ogg files are dropped in.
    /// </summary>
    private static AudioStreamWav BuildFallbackGroove(TrackMeta meta)
    {
        double beat = 60.0 / meta.Bpm;
        double bar = beat * 4.0;
        double dur = bar * 2.0; // crisp seamless 2-bar loop (~4 s)
        var x = Synth.Silence(dur);

        // Chord root progression ratios (subtle country-synth lift)
        double[] barRoots = meta.Bright ? new[] { 1.0, 1.333 } : new[] { 1.0, 1.189 };
        double[] arpRatios = meta.Stormy ? new[] { 1.0, 1.189, 1.498, 2.0 } : new[] { 1.0, 1.498, 1.888, 2.0 };

        for (int b = 0; b < 8; b++)
        {
            double t = b * beat;
            double root = meta.RootHz * barRoots[b / 4];

            // Soft four-on-the-floor kick pulse
            x.MixAt(Synth.Sweep(0.16, meta.Stormy ? 115 : 98, 42).Env(0.002, 0.08), t, meta.Stormy ? 0.48 : 0.36);

            // Rubbery off-beat synth bass
            x.MixAt(Synth.Saw(beat * 0.44, root).LowPass(meta.Stormy ? 520 : 380).Env(0.012, 0.14), t + beat * 0.5, 0.34);

            // Crisp analog hat shimmer
            x.MixAt(Synth.Noise(0.045, (ulong)(0xB000 + b)).HighPass(4200).Env(0.001, 0.022), t + beat * 0.5, 0.12);

            // Two shimmering arp/twang plucks per beat
            for (int s = 0; s < 2; s++)
            {
                double note = root * 2.0 * arpRatios[(b * 2 + s) % arpRatios.Length];
                x.MixAt(Synth.Triangle(beat * 0.36, note).Env(0.004, 0.12), t + s * beat * 0.5, 0.18);
            }
        }

        return Sfx.ToWav(x.LowPass(2600).Normalize(0.55f), loop: true);
    }
}
