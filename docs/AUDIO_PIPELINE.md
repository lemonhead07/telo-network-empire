# Audio Pipeline (AUDIO2 — Hybrid Synth + Lyria 4 OGG Overrides)

TELO uses a **100% offline, deterministic hybrid audio engine** (`game/scripts/Audio/`):
- Every sound has a built-in procedural synth fallback (EA7) so the game always runs with zero audio files.
- Dropping a matching `.ogg` (or `.wav`) file into `game/assets/audio/` automatically overrides the procedural fallback — **zero code changes required**.

The authoritative slot list is **`game/assets/audio/manifest.json`**.

## Buses & Mixing
Five buses live under `Master` (`Audio/Sfx.cs`):
- **`Sfx`** — footsteps, tools, switchboard relays, hero sparks & slams
- **`Amb`** — wind, birds, crickets, sea, room tone, data centre fans, gale
- **`Music`** — driving tracks & Walkman cassettes (low-passed gently to ~1.15 kHz indoors; ducked **-6.5 dB** whenever `Voice` or `Radio` chatter plays)
- **`Radio`** — Van FM DJ stings, ads & static (low-passed dynamically based on distance from towns/hilltop masts)
- **`Voice`** — 3D spatial townfolk chatter (~18 m `MaxDistance`, 12–25 s cooldown, max 2 concurrent voices)

## Encoding Target (OGG Vorbis)
Keep commits light — never commit uncompressed WAVs:
- **Sample rate:** `44100 Hz`
- **Music loops:** Stereo, **96–128 kbps** VBR (`ffmpeg -i in.wav -ar 44100 -ac 2 -c:a libvorbis -b:a 112k out.ogg`)
- **SFX overrides:** Mono, **64–96 kbps** (`ffmpeg -i in.wav -ar 44100 -ac 1 -c:a libvorbis -b:a 80k out.ogg`)
- **Radio & Town Voices:** Mono, **64–96 kbps** (`ffmpeg -i in.wav -ar 44100 -ac 1 -c:a libvorbis -b:a 64k out.ogg`)

## Folder Layout & Drop-In Naming

| Slot | Path | Notes |
| --- | --- | --- |
| Driving music loops | `game/assets/audio/music/<id>.ogg` | Seamless loopable; see `manifest.json` |
| Hero SFX overrides | `game/assets/audio/sfx/<id>.ogg` | Automatically overrides procedural synth of same `<id>` |
| Radio DJ stings | `game/assets/audio/radio/<valley\|pirate\|nocturne>/dj_01.ogg` | 4–10 s short friendly stings (`dj_01`, `dj_02`) |
| Radio spoof ads | `game/assets/audio/radio/ads/ad_<name>.ogg` | `ad_sols_radio`, `ad_betty_pie`, `ad_alfs_garage`, `ad_neztel_spoof` |
| Town voices | `game/assets/audio/voice/<group>/01.ogg` .. `05.ogg` | Groups: `greet`, `install_ok`, `fault_grumble`, `shop_sol`, `market`, `neztel_gripe` |

## Music Tracks (Cyberpunk × Daft Punk × Country-Road Electric Driving)
Master Lyria 4 prompt template:
> *"Upbeat retro-futuristic driving instrumental blending Daft Punk French-house synth grooves, cyberpunk analog arpeggiators, and dusty 1980s country-road electric guitar twang. Sidechained warm bassline, crisp punchy drum machine, subtle tape saturation, talkbox/vocoder synth hooks, slide guitar lead flourishes, seamless loopable highway cruise energy, 118–124 BPM, clean punchy mix with big low-end headroom, no lyrics."*

- `tape_01_copper_highway.ogg` (114 BPM, E minor) — Act 0–1 / Tape 1
- `tape_02_valley_cruise.ogg` (120 BPM, A minor) — Act 2–3 / Tape 2 / Valley Highway FM
- `tape_03_neon_switchboard.ogg` (124 BPM, D minor) — Exchange/Data Centre / Tape 3 / Nocturne Relay
- `tape_04_storm_bypass.ogg` (132 BPM, C minor) — Storm days & Migration Night / Tape 4
- `tape_05_coastal_horizon.ogg` (116 BPM, G major) — Late Act 4–5 / Tape 5
- `station_pirate_drift.ogg` (122 BPM, F minor) — Copperwire Pirate van loop

## Hero SFX Override List
Drop into `game/assets/audio/sfx/`:
- `switch.throw.big.ogg` — steel knife-switch slam + relay cascade + warm hum
- `fault.short.arc.ogg` — crackling electrical arc + sizzling spark tail + breaker pop
- `fault.mend.success.ogg` — crisp metallic click + warm analog triad chime
- `van.start.beefy.ogg` — 1983 carburetted engine crank, exhaust cough, low rumble
- `van.boost.whoosh.ogg` — electric turbo-whine swell + gravel spray rush
- `build.complete.pop.ogg` — hydraulic thud + bright rising analog arpeggio hit
- `pickup.tape.sparkle.ogg` — cassette clack + glittering synth shimmer
- `storm.thunder.close.ogg` — sharp lightning crack into rolling sub-bass boom

## After Dropping Files
Run:
```bash
godot --headless --path game --import
```
No C# changes needed — `Sfx.cs`, `MusicPlayer.cs`, `RadioStation.cs`, and `TownVoice.cs` pick up new `.ogg` files automatically.
