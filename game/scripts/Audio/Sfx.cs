using System.Collections.Concurrent;
using Godot;

namespace Telo.Game.Audio;

/// <summary>
/// Hybrid audio engine (EA7 + AUDIO2). Procedural synth from <see cref="Sounds"/> runs as the instant, zero-file
/// fallback; optional .ogg / .wav overrides placed at <c>res://assets/audio/sfx/&lt;id&gt;.ogg</c> automatically override
/// (or replace) the procedural sound — perfect for dropping in Lyria 4 hero SFX.
///
/// Five buses under Master: "Sfx", "Amb", "Music", "Radio", and "Voice".
///   - Voice/Radio gently duck Music by ~6 dB.
///   - Entering buildings applies a subtle low-pass filter to Music and Radio.
///   - Radio exposes <see cref="SetRadioFilter"/> so terrain/mast signal loss adds FM muffle wobble.
/// </summary>
public partial class Sfx : Node
{
    private static Sfx? _i;
    private static readonly ConcurrentDictionary<string, float[][]> Samples = new();
    private static readonly Dictionary<string, AudioStreamWav[]> Streams = new();
    private static readonly Dictionary<string, AudioStream?> FileOverrides = new();
    private static readonly HashSet<string> Warned = new();
    private static Task? _warming;
    private static readonly Random Pick = new();

    /// <summary>What the listener is in, set by GameRoot: footsteps, ambience, Music/Radio indoor low-pass read it.</summary>
    public static Func<bool> Indoors { get; set; } = () => false;
    /// <summary>The hour of the day, 0-24 (06:00 is 6).</summary>
    public static Func<float> Hour { get; set; } = () => 12f;
    /// <summary>The listener's position in the world (the camera that's current).</summary>
    public static Func<Vector3> Ear { get; set; } = () => Vector3.Zero;

    // Bus FX & ducking state
    private static AudioEffectLowPassFilter? _musicLpf, _radioLpf;
    private static float _musicDuckTarget, _musicDuckDb, _radioSignalCutoff = 20000f;
    private static int _duckDepth;

    private readonly List<AudioStreamPlayer3D> _pool3 = new();
    private readonly List<AudioStreamPlayer> _pool2 = new();
    private int _next3, _next2;
    private const int Pool3 = 28, Pool2 = 12;

    /// <summary>Unit size for 3D sounds: full loudness within this many metres, then falling off.</summary>
    public const float UnitSize = 3f, MaxDistance = 70f;

    public override void _EnterTree()
    {
        _i = this;
        EnsureBuses();
        Warm();
        for (int k = 0; k < Pool3; k++)
        {
            var p = new AudioStreamPlayer3D
            {
                UnitSize = UnitSize,
                MaxDistance = MaxDistance,
                AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance,
                DopplerTracking = AudioStreamPlayer3D.DopplerTrackingEnum.Disabled,
                Bus = "Sfx",
                PanningStrength = 0.7f,
            };
            AddChild(p); _pool3.Add(p);
        }
        for (int k = 0; k < Pool2; k++) { var p = new AudioStreamPlayer { Bus = "Sfx" }; AddChild(p); _pool2.Add(p); }
    }

    public override void _ExitTree() { if (_i == this) _i = null; }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        bool inside = Indoors();

        // Smooth Music ducking (~6 dB when Voice/Radio chatter plays), layered cleanly under MusicVolume slider
        _musicDuckTarget = _duckDepth > 0 ? -6.5f : 0f;
        _musicDuckDb = Mathf.MoveToward(_musicDuckDb, _musicDuckTarget, dt * 18f);
        float userMusicDb = GameSettings.MusicBusDb;
        int musicIdx = AudioServer.GetBusIndex("Music");
        if (musicIdx >= 0) AudioServer.SetBusVolumeDb(musicIdx, userMusicDb + _musicDuckDb);
        int radioIdx = AudioServer.GetBusIndex("Radio");
        if (radioIdx >= 0) AudioServer.SetBusVolumeDb(radioIdx, userMusicDb);
        float userSfxDb = GameSettings.SfxBusDb;
        int sfxIdx = AudioServer.GetBusIndex("Sfx");
        if (sfxIdx >= 0) AudioServer.SetBusVolumeDb(sfxIdx, userSfxDb);
        int voiceIdx = AudioServer.GetBusIndex("Voice");
        if (voiceIdx >= 0) AudioServer.SetBusVolumeDb(voiceIdx, userSfxDb);
        int ambIdx = AudioServer.GetBusIndex("Amb");
        if (ambIdx >= 0) AudioServer.SetBusVolumeDb(ambIdx, GameSettings.AmbBusDb);

        // Smooth indoor low-pass muffling on Music & Radio buses
        float targetMusicHz = inside ? 1150f : 19500f;
        float targetRadioHz = Mathf.Min(inside ? 1400f : 19500f, _radioSignalCutoff);
        if (_musicLpf is not null) _musicLpf.CutoffHz = Mathf.Lerp(_musicLpf.CutoffHz, targetMusicHz, Mathf.Min(1f, dt * 6f));
        if (_radioLpf is not null) _radioLpf.CutoffHz = Mathf.Lerp(_radioLpf.CutoffHz, targetRadioHz, Mathf.Min(1f, dt * 6f));
    }

    /// <summary>Push/pop ducking of the Music bus by ~6.5 dB (safe to nest across Voice + Radio).</summary>
    public static void PushDuck() => _duckDepth++;
    public static void PopDuck() => _duckDepth = Math.Max(0, _duckDepth - 1);

    /// <summary>Set FM radio low-pass cutoff (Hz) for mast/terrain signal fade realism.</summary>
    public static void SetRadioFilter(float cutoffHz) => _radioSignalCutoff = Mathf.Clamp(cutoffHz, 650f, 20000f);

    /// <summary>Start building every sound on a background thread (once per launch; samples survive world reload).</summary>
    public static void Warm()
    {
        _warming ??= Task.Run(() =>
        {
            foreach (var r in Sounds.All.OrderByDescending(x => x.Loop).ToList())
                if (!Streams.ContainsKey(r.Id) && !Samples.ContainsKey(r.Id)) Samples.TryAdd(r.Id, Build(r));
        });
    }

    private static float[][] Build(Sounds.Recipe r) => Enumerable.Range(0, r.Variants).Select(v => Sounds.Render(r, v)).ToArray();

    private static void EnsureBuses()
    {
        foreach (var name in new[] { "Sfx", "Amb", "Music", "Radio", "Voice" })
        {
            if (AudioServer.GetBusIndex(name) >= 0) continue;
            int i = AudioServer.BusCount;
            AudioServer.AddBus(i);
            AudioServer.SetBusName(i, name);
            AudioServer.SetBusSend(i, "Master");
        }
        int music = AudioServer.GetBusIndex("Music");
        if (music >= 0 && _musicLpf is null)
        {
            _musicLpf = new AudioEffectLowPassFilter { CutoffHz = 19500f, Resonance = 0.5f };
            AudioServer.AddBusEffect(music, _musicLpf);
        }
        int radio = AudioServer.GetBusIndex("Radio");
        if (radio >= 0 && _radioLpf is null)
        {
            _radioLpf = new AudioEffectLowPassFilter { CutoffHz = 19500f, Resonance = 0.55f };
            AudioServer.AddBusEffect(radio, _radioLpf);
        }
    }

    /// <summary>
    /// Safely load an optional external .ogg or .wav audio file from a <c>res://</c> path.
    /// Returns null silently when the file is absent (graceful zero-file fallback).
    /// </summary>
    public static AudioStream? LoadExternalStream(string resPath, bool loop = false)
    {
        if (ResourceLoader.Exists(resPath))
        {
            var res = ResourceLoader.Load<AudioStream>(resPath);
            if (res is AudioStreamOggVorbis ogg) ogg.Loop = loop;
            if (res is not null) return res;
        }
        string globalPath = ProjectSettings.GlobalizePath(resPath);
        if (!File.Exists(globalPath)) return null;
        if (resPath.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
        {
            var ogg = AudioStreamOggVorbis.LoadFromFile(globalPath);
            if (ogg is not null) ogg.Loop = loop;
            return ogg;
        }
        return null;
    }

    /// <summary>Check if an optional Lyria 4 / external override exists at <c>res://assets/audio/sfx/&lt;id&gt;.ogg</c> or <c>.wav</c>.</summary>
    private static AudioStream? TryOverrideFor(string id)
    {
        if (FileOverrides.TryGetValue(id, out var cached)) return cached;
        var found = LoadExternalStream($"res://assets/audio/sfx/{id}.ogg")
                 ?? LoadExternalStream($"res://assets/audio/sfx/{id}.wav");
        FileOverrides[id] = found;
        return found;
    }

    /// <summary>The streams for an id if already built or warmed, without blocking the main thread to synthesise them.</summary>
    public static AudioStreamWav[]? TryStreamsFor(string id)
    {
        if (Streams.TryGetValue(id, out var have)) return have;
        if (Sounds.Get(id) is not { } r) return null;
        if (!Samples.TryRemove(id, out var samples)) return null;
        var made = samples.Select(s => ToWav(s, r.Loop)).ToArray();
        Streams[id] = made;
        return made;
    }

    /// <summary>The streams for an id (built now if the background thread hasn't got to it yet), or null if there's no such sound.</summary>
    public static AudioStreamWav[]? StreamsFor(string id)
    {
        if (Streams.TryGetValue(id, out var have)) return have;
        if (Sounds.Get(id) is not { } r)
        {
            if (OS.IsDebugBuild() && Warned.Add(id)) GD.Print($"Sfx: no sound called \"{id}\" yet");
            return null;
        }
        if (!Samples.TryRemove(id, out var samples)) samples = Build(r);
        var made = samples.Select(s => ToWav(s, r.Loop)).ToArray();
        Streams[id] = made;
        return made;
    }

    public static AudioStreamWav ToWav(float[] s, bool loop)
    {
        var bytes = new byte[s.Length * 2];
        for (int i = 0; i < s.Length; i++)
        {
            short v = (short)Math.Clamp((int)MathF.Round(s[i] * 32767f), -32768, 32767);
            bytes[2 * i] = (byte)(v & 0xff); bytes[2 * i + 1] = (byte)((v >> 8) & 0xff);
        }
        var w = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Synth.Rate, Stereo = false, Data = bytes };
        if (loop) { w.LoopMode = AudioStreamWav.LoopModeEnum.Forward; w.LoopBegin = 0; w.LoopEnd = s.Length; }
        return w;
    }

    /// <summary>
    /// Play a sound once. Checks for an optional external override file first, then falls back seamlessly to the
    /// procedural EA7 synth recipe.
    /// </summary>
    public static void Play(string id, Vector3? at = null, float db = 0, float pitch = 1, bool vary = true)
    {
        if (_i is null) return;
        AudioStream? stream = TryOverrideFor(id);
        float baseGain = 0f;
        string bus = "Sfx";
        if (Sounds.Get(id) is { } r) { baseGain = r.GainDb; bus = r.Bus; }

        if (stream is null)
        {
            if (StreamsFor(id) is not { Length: > 0 } streams) return;
            stream = streams[Pick.Next(streams.Length)];
        }

        float p = pitch * (vary ? 1f + (float)(Pick.NextDouble() - 0.5) * 0.07f : 1f);
        if (at is { } pos)
        {
            if (pos.DistanceTo(Ear()) > MaxDistance) return;
            var pl = _i.Next3();
            pl.Stream = stream; pl.GlobalPosition = pos; pl.VolumeDb = baseGain + db; pl.PitchScale = p; pl.Bus = bus;
            pl.Play();
        }
        else
        {
            var pl = _i.Next2();
            pl.Stream = stream; pl.VolumeDb = baseGain + db; pl.PitchScale = p; pl.Bus = bus;
            pl.Play();
        }
    }

    /// <summary>Play a sound a little later (seconds): a knock then the door, a relay cascade.</summary>
    public static void PlayAfter(double seconds, string id, Vector3? at = null, float db = 0, float pitch = 1)
    {
        if (_i is null) return;
        _i.GetTree().CreateTimer(seconds).Timeout += () => Play(id, at, db, pitch);
    }

    private AudioStreamPlayer3D Next3()
    {
        for (int k = 0; k < _pool3.Count; k++) { var p = _pool3[(_next3 + k) % _pool3.Count]; if (!p.Playing) { _next3 = (_next3 + k + 1) % _pool3.Count; return p; } }
        var steal = _pool3[_next3]; _next3 = (_next3 + 1) % _pool3.Count; return steal;
    }

    private AudioStreamPlayer Next2()
    {
        for (int k = 0; k < _pool2.Count; k++) { var p = _pool2[(_next2 + k) % _pool2.Count]; if (!p.Playing) { _next2 = (_next2 + k + 1) % _pool2.Count; return p; } }
        var steal = _pool2[_next2]; _next2 = (_next2 + 1) % _pool2.Count; return steal;
    }

    /// <summary>A looping sound following a node or in your ear.</summary>
    public static SfxLoop Loop(string id, Node3D? follow = null, float db = 0)
    {
        var loop = new SfxLoop(id, follow, db);
        _i?.AddChild(loop);
        return loop;
    }
}

/// <summary>One looping sound (see <see cref="Sfx.Loop"/>). Db is on top of the sound's own level; -80 is silent.</summary>
public partial class SfxLoop : Node
{
    private readonly string _id;
    private readonly Node3D? _follow;
    private AudioStreamPlayer3D? _p3;
    private AudioStreamPlayer? _p2;
    private float _base;
    public float Db { get; set; }
    public float Pitch { get; set; } = 1f;
    /// <summary>How fast Db moves to its new value (dB per second), so loops fade rather than jump. 0 jumps.</summary>
    public float Slew { get; set; } = 40f;
    private float _db = -80f;

    private bool _attached;

    public SfxLoop() { _id = ""; }
    public SfxLoop(string id, Node3D? follow, float db) { _id = id; _follow = follow; Db = db; }

    public override void _Ready() => TryAttach();

    private void TryAttach()
    {
        if (_attached || string.IsNullOrEmpty(_id)) return;
        if (Sfx.TryStreamsFor(_id) is not { Length: > 0 } s) return;
        _attached = true;
        var r = Sounds.Get(_id)!;
        _base = r.GainDb;
        if (_follow is not null)
        {
            _p3 = new AudioStreamPlayer3D
            {
                Stream = s[0],
                UnitSize = Sfx.UnitSize * 2,
                MaxDistance = Sfx.MaxDistance * 1.5f,
                Bus = r.Bus,
                AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance,
                DopplerTracking = AudioStreamPlayer3D.DopplerTrackingEnum.Disabled,
                VolumeDb = -80,
            };
            AddChild(_p3); _p3.Play();
        }
        else { _p2 = new AudioStreamPlayer { Stream = s[0], Bus = r.Bus, VolumeDb = -80 }; AddChild(_p2); _p2.Play(); }
    }

    public override void _Process(double delta)
    {
        if (!_attached) { TryAttach(); if (!_attached) return; }
        _db = Slew <= 0 ? Db : Mathf.MoveToward(_db, Db, Slew * (float)delta);
        float vol = _db <= -79f ? -80f : _base + _db;
        if (_p3 is not null)
        {
            if (IsInstanceValid(_follow)) _p3.GlobalPosition = _follow!.GlobalPosition;
            _p3.VolumeDb = vol; _p3.PitchScale = Mathf.Max(0.05f, Pitch);
        }
        else if (_p2 is not null) { _p2.VolumeDb = vol; _p2.PitchScale = Mathf.Max(0.05f, Pitch); }
    }

    public void Stop() => QueueFree();
}
