---
id: 2026-12-21T02-51-05Z-done-juice1-audio2-shipped-juice1-audio2-7068
time: 2026-12-21T02:51:05Z
kind: done
title: Shipped JUICE1 + AUDIO2: pooled Juice.cs FX/camera feel, hybrid Sfx.cs buses/ducking/OGG overrides, Sounds.Hero.cs, MusicPlayer.cs (Walkman [T]), RadioStation.cs (3 van stations on [R] w/ mast static), TownVoice.cs (3D chatter), manifest.json, AUDIO_PIPELINE.md, --shots=juice & 3 Shorts clips (0 warnings, saves v54)
author: antigravity
branch: juice_audio_pass
lane: gameplay
item: JUICE1-AUDIO2
---

## Summary
- **JUICE1 (`game/scripts/World/Juice.cs`)**: lean object-pooled sparks, dust/smoke/steam/water puffs, confetti, OmniLight3D arc flashes, torus ring pulses, elastic `PopScale`, camera `PunchShake`, wall-clock `Hitstop`, `FovKick`, `LightningFlash`, and storm `SetRain` streaks.
- Wired across `SwitchboardStation.cs`, `RackStation.cs`, `Van.cs` (exhaust, off-road dust, water spray, headlights, pitch/roll squat, suspension bounce, FOV push, radio dial glow), `GrowthView.cs`, `InstallSite.cs`, `LivingWorldView.cs`, `GearView.cs`, `WorldPack2View.cs`, `MastView.cs`, `Storms.cs`/`PlanetSky.cs`, and `Walkers.cs`.
- **AUDIO2 (`game/scripts/Audio/`)**: upgraded `Sfx.cs` (`Music`/`Radio`/`Voice` buses, indoor LPF, -6.5 dB ducking, `.ogg`/`.wav` override loader), `Sounds.Hero.cs` (synth fallbacks for all 8 hero SFX + `radio.static`), `MusicPlayer.cs` (dual-deck crossfade + procedural groove fallbacks tied to Walkman `[T]`), `RadioStation.cs` (Valley Highway FM 88.7 / Copperwire Pirate 104.3 / Nocturne Relay 96.1 on `[R]` in van w/ mast/town signal static + `EventDeliveryRules` news blips), and `TownVoice.cs` (distance-attenuated 3D chatter w/ cooldowns & 2-voice cap).
- **Pipeline & Captures**: added `game/assets/audio/manifest.json`, `docs/AUDIO_PIPELINE.md`, amended `CLAUDE.md` EA7 line, added `--shots=juice` (`Dev/JuiceShots.cs`) and 3 Shorts entries (`short-frame-arc`, `short-van-drift`, `short-storm-rescue`) in `tools/press/clips.json`.

## Verification
- `tools/check.sh quick`: **0 warnings, CHECK OK**
- `godot --headless --path game --import`: clean (339 assets)
- `--shots=juice` (Vulkan): **JUICE SHOTS OK** — all 4 screenshots visually inspected & polished (crisp sparks/rings, balanced switchboard flash, open-road van dust drift, denser storm rain).
- Zero `src/Telo.Sim` changes — saves remain at **v54**.

## Next for Owner
Drop Lyria 4 `.ogg` music loops, hero SFX overrides, and pre-baked radio/voice clips into `game/assets/audio/` following `docs/AUDIO_PIPELINE.md`, then run `godot --headless --path game --import`. Zero code changes required!
