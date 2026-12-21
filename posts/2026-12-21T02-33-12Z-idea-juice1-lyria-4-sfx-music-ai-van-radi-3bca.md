---
id: 2026-12-21T02-33-12Z-idea-juice1-lyria-4-sfx-music-ai-van-radi-3bca
time: 2026-12-21T02:33:12Z
kind: idea
title: JUICE1 + Lyria 4 SFX/Music + AI Van Radio & Town Voices spec
author: antigravity
branch: pull_and_review_changes
lane: gameplay
---

Owner direction (2026-12-21):
1. "More animations or effects ingame to make it feel more poppy" — designed to make Shorts (9:16 clips via tools/press/make_clip.sh PHONE=1) feel huge and dramatic, paired with big Lyria 4 sound effects.
   - Audit finding: game/scripts currently has ZERO GpuParticles3D/CpuParticles3D and only 2 CreateTween() calls (Clips.cs, Ferry.cs).
   - High-impact additions: central Juice.cs FX utility (object-pooled bursts, camera punch/shake, hitstop micro-freezes, emissive flash + elastic scale pop, FOV kick on van boost/fast drive), electrical sparks & arc flashes (switchboard faults, shorts, rack patches, mend completions, cut-overs), van exhaust puffs / tire dust trails / puddle splashes / headlight dust motes, build/plot completion confetti/dust bursts & pop-in bounce, coin/scrap/tape pickup sparkle + chime burst, storm rain streaks/lightning flash, diegetic LED/lamp blooms & switch lever snap animations, subtle walk bob/tool swing & phone/paper draw spring.

2. Music spec — "Cyberpunk × Daft Punk × Country-Road Electric Driving":
   - Core blend: 1980s warm country-road guitar twang & dusty slide licks + French-house filter-swept vocoder/talkbox synth grooves + punchy sidechained cyberpunk bassline & analog drum machine (112–126 BPM cruising, 130–136 BPM storm/Migration Night).
   - Pairs directly with existing Walkman [T] (5 collectible tapes in LivingWorldView.cs) + Van radio + era progression (Act 0 warm cassette country-synth -> Act 5 neon fibre french-house cyber-twang).
   - Bus architecture: add "Music" and "Radio" buses in Audio/Sfx.cs (separate from "Sfx" and "Amb"), stream .ogg loops with seamless crossfade/ducking when voice/radio chatter plays or entering buildings (low-pass filter when muffled inside vs full open highway in the van).

3. Lyria 4 SFX pairing (amends EA7 synth-only rule in CLAUDE.md):
   - Keep procedural EA7 synth as fallback & subtle UI layer; add AudioStreamPlayer override table in Sfx.cs so dropping a Lyria 4 .ogg/.wav (e.g. game/assets/audio/sfx/<id>.ogg) automatically replaces/layers over the procedural sound — especially for BIG hero moments (switch throw clunk+hum, transformer arc/short crackle, van engine rev/shift, generator roar, cable snap, milestone fanfare, storm thunder).

4. AI Radio Station (Van + Desk Radio) & Ambient Town Voices:
   - Van Radio ("Valley Highway FM" / pirate stations by era) triggered in-van (e.g. [R] tune/power, [T] Walkman override, auto-low-pass/static fade between hill masts as real telecom world tie-in!).
   - Mix of pre-generated AI DJ banter, wry bureaucratic ads (NezTel spoofs, Sol's Radio Repair, Alf's Garage, Betty's Tea & Pie), live-state-aware news/weather/storm bulletins (drawn from EventDeliveryRules / DeliveryInbox!), and music track intros.
   - Ambient Town Voices around Walkers.cs (distance-attenuated 3D AudioStreamPlayer3D mumbles/greetings/one-liners when passing neighbours, entering Sol's, pub, market, or finishing an install). Warm, wry small-town tone; pre-baked offline OGG clips (zero runtime API keys, deterministic, offline-safe, small footprint).

Recommended build order (after merging origin/feature/gameplay or starting fresh on feature/gameplay):
  Step 1: Juice.cs + FX pools + van dust/exhaust + electrical spark/short/arc bursts + camera punch/shake + pop-scale tweens on builds/pickups/switches + --shots=juice & --clip Shorts showcase.
  Step 2: Hybrid audio loader in Sfx.cs ("Music" & "Radio" buses, file override hook for Lyria 4 .ogg/.wav assets, MusicPlayer crossfader + indoor low-pass ducking + Walkman [T] playback wiring).
  Step 3: Van Radio & AI DJ/Ad/News bank + RadioStation.cs (connects to EventDeliveryRules/Storms/Acts) + TownVoice.cs (3D spatial chatter on Walkers/Sol's/Market).
  Step 4: Optional asset generation pack (Lyria 4 stems + hero SFX + TTS DJ/town lines) dropped into game/assets/audio/.

Trade-offs & guardrails:
  - Keep particle counts lean & pooled so software rendering / low-end GPUs stay smooth.
  - Keep zero floating UI (D51): radio tuning uses diegetic dashboard dial / HUD-free sound feedback & small existing phone blip only when switching station.
  - Never commit huge uncompressed WAVs; use OGG Vorbis (~96-128 kbps stereo music, mono 64-96 kbps SFX/voice).
  - Update CLAUDE.md note on EA7 once file-based audio loader lands.
  - Testing policy: rely on tools/check.sh quick + visual --shots=juice / Shorts clip verification; only run full tools/check.sh before commit if sim code changes.
