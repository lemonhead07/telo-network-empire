using Godot;
using Telo.Game.World;
using Telo.Sim.Net;
using Telo.Sim.Planet;
using Telo.Sim.Town;

namespace Telo.Game.Audio;

/// <summary>
/// AUDIO2: In-world Valley Highway FM Van Radio (D51 zero floating UI).
/// While driving the Van, [R] powers on and cycles between 3 era-aware stations:
///   1. Valley Highway FM (88.7) — warm country-synth + cheerful DJ "Reg" + live bulletins + spoof ads
///   2. Copperwire Pirate (104.3) — gritty Daft-Punk-meets-garage-twang + wry monopoly commentary
///   3. Nocturne Relay (96.1) — instrumental night-cruise cyberpunk electro-country
///
/// Signal realism: reads distance to nearest town site / hilltop mast, softly blending FM static and
/// low-pass cutoff wobble when driving out over wild ridges!
/// </summary>
public partial class RadioStation : Node
{
    public sealed record StationDef(int Id, string Name, string Freq, string TrackId, Color DialColor, string VoiceFolder);

    public static readonly IReadOnlyList<StationDef> Stations = new StationDef[]
    {
        new(1, "Valley Highway FM",  "88.7",  "tape_02_valley_cruise",    new(1.00f, 0.72f, 0.22f), "valley"),
        new(2, "Copperwire Pirate",  "104.3", "station_pirate_drift",     new(0.24f, 0.94f, 0.78f), "pirate"),
        new(3, "Nocturne Relay",     "96.1",  "tape_03_neon_switchboard", new(0.68f, 0.48f, 1.00f), "nocturne"),
    };

    private MusicPlayer _music = null!;
    private AudioStreamPlayer _voicePlayer = null!;
    private SfxLoop? _staticLoop;
    private int _stationIndex; // 0 = off, 1..3 = Stations
    private float _segmentTimer = 18f;
    private bool _duckedByRadio;
    private List<MastSite>? _cachedMasts;
    private readonly RandomNumberGenerator _rng = new();

    public bool IsOn => _stationIndex > 0;
    public StationDef? Current => _stationIndex > 0 ? Stations[_stationIndex - 1] : null;
    public float SignalQuality { get; private set; } = 1f;

    public Func<bool> InVan { get; set; } = () => false;
    public Func<Vector3> VanPos { get; set; } = () => Vector3.Zero;
    public Func<PlanetGen> Planet { get; set; } = null!;
    public Func<string?> LiveBulletin { get; set; } = () => null;
    public Func<int> ActIndex { get; set; } = () => 0;
    public Func<bool> IsStorm { get; set; } = () => false;
    public Action<bool, Color>? SetDialGlow { get; set; }
    public Action<string>? Blip { get; set; }

    public void Init(MusicPlayer music) => _music = music;

    public override void _Ready()
    {
        Name = "VanRadio";
        _rng.Randomize();
        _voicePlayer = new AudioStreamPlayer { Bus = "Radio", VolumeDb = -2f };
        _voicePlayer.Finished += OnVoiceFinished;
        AddChild(_voicePlayer);
        _staticLoop = Sfx.Loop("radio.static", db: -80f);
        if (_staticLoop is not null) _staticLoop.Slew = 18f;
    }

    public override void _ExitTree()
    {
        ReleaseDuck();
        _staticLoop?.Stop();
    }

    /// <summary>Cycle Off -> 88.7 -> 104.3 -> 96.1 -> Off.</summary>
    public void CycleStation()
    {
        _stationIndex = (_stationIndex + 1) % (Stations.Count + 1);
        Sfx.Play("radio.tune", db: -4, pitch: 0.94f + _stationIndex * 0.06f);
        if (_stationIndex == 0)
        {
            SetDialGlow?.Invoke(false, Colors.Black);
            ReleaseDuck();
            _voicePlayer.Stop();
            Blip?.Invoke("Van radio clicked off.");
            return;
        }
        var st = Current!;
        SetDialGlow?.Invoke(true, st.DialColor);
        _segmentTimer = 10f; // play first DJ sting quickly so switching feels alive!
        string track = IsStorm() ? "tape_04_storm_bypass" : st.TrackId;
        _music?.PlayTrack(track, crossfadeSeconds: 0.8f, volumeDb: -8f);
        Blip?.Invoke($"FM {st.Freq}  ·  {st.Name}");
    }

    /// <summary>Yield cleanly when the player switches on their Walkman [T].</summary>
    public void YieldToWalkman()
    {
        if (!IsOn) return;
        _stationIndex = 0;
        SetDialGlow?.Invoke(false, Colors.Black);
        ReleaseDuck();
        _voicePlayer.Stop();
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        bool active = IsOn && InVan();
        if (!active)
        {
            if (_staticLoop is not null) _staticLoop.Db = -80f;
            Sfx.SetRadioFilter(20000f);
            ReleaseDuck();
            return;
        }

        // Compute distance-based FM reception from town sites & hilltop masts
        SignalQuality = ComputeSignal(VanPos());
        float wobble = Mathf.Sin((float)Time.GetTicksMsec() * 0.007f) * (1f - SignalQuality) * 900f;
        Sfx.SetRadioFilter(Mathf.Lerp(920f, 19500f, SignalQuality * SignalQuality) + wobble);
        if (_staticLoop is not null)
            _staticLoop.Db = SignalQuality > 0.88f ? -80f : Mathf.Lerp(-2f, -34f, SignalQuality);

        // Rotate DJ stings / spoof ads / live-state bulletins between tracks
        if (_voicePlayer.Playing) return;
        _segmentTimer -= dt;
        if (_segmentTimer <= 0f)
        {
            _segmentTimer = _rng.RandfRange(28f, 48f);
            PlayNextBreak();
        }
    }

    private float ComputeSignal(Vector3 worldPos)
    {
        var p = Planet();
        var simDir = PlanetBuilder.ToSim(worldPos.Normalized());
        double bestDist = double.MaxValue;
        foreach (var site in p.Sites)
        {
            double d = p.SurfaceDistance(simDir, site.Dir);
            if (d < bestDist) bestDist = d;
        }
        _cachedMasts ??= MastCoverage.FindHilltops(p);
        foreach (var mast in _cachedMasts)
        {
            double d = p.SurfaceDistance(simDir, mast.Dir);
            if (d < bestDist) bestDist = d;
        }
        // Full clarity within 350 m of a town/mast; gentle static creeping in out to 1400 m
        return Mathf.Clamp(1f - (float)((bestDist - 350.0) / 1100.0), 0.18f, 1f);
    }

    private void PlayNextBreak()
    {
        var st = Current;
        if (st is null) return;

        // First try a pre-baked OGG sting/ad clip from res://assets/audio/radio/<station>/
        var candidates = new[]
        {
            $"res://assets/audio/radio/{st.VoiceFolder}/dj_01.ogg",
            $"res://assets/audio/radio/{st.VoiceFolder}/dj_02.ogg",
            "res://assets/audio/radio/ads/ad_sols_radio.ogg",
            "res://assets/audio/radio/ads/ad_betty_pie.ogg",
            "res://assets/audio/radio/ads/ad_alfs_garage.ogg",
            "res://assets/audio/radio/ads/ad_neztel_spoof.ogg",
        };
        var available = candidates.Where(path => Sfx.LoadExternalStream(path) is not null).ToList();
        if (available.Count > 0)
        {
            var picked = available[_rng.RandiRange(0, available.Count - 1)];
            if (Sfx.LoadExternalStream(picked) is { } clip)
            {
                _voicePlayer.Stream = clip;
                _voicePlayer.Play();
                AcquireDuck();
            }
        }

        // Pull live-state bulletin (EventDeliveryRules / Storms) as a brief wry status blip
        if (LiveBulletin() is { Length: > 0 } news)
            Blip?.Invoke($"{st.Freq} NEWS: {news}");
    }

    private void OnVoiceFinished() => ReleaseDuck();
    private void AcquireDuck() { if (!_duckedByRadio) { _duckedByRadio = true; Sfx.PushDuck(); } }
    private void ReleaseDuck() { if (_duckedByRadio) { _duckedByRadio = false; Sfx.PopDuck(); } }
}
