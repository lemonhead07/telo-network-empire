---
name: media-launch
description: Manage hybrid synth/OGG audio overrides, radio/music/voice pipelines, Steam press screenshots, video clips, trailer editing, Steam/Ko-fi store copy, and launch schedule for TELO: Network Empire. Use when editing game/assets/audio/, game/scripts/Audio/, tools/soundreel/, tools/press/, docs/marketing/, docs/LAUNCH.md, or docs/AUDIO_PIPELINE.md.
---

# Media, Audio & Launch Agent (`media-launch`)

**Lane:** `feature/gameplay` (audio code/assets) or `feature/geometry` (press kit/clips) · **Workflow:** `docs/WORKFLOW.md`

## Scope Fence
- **Owns:** `game/assets/audio/`, `game/scripts/Audio/`, `tools/soundreel/`, `tools/press/`, `docs/marketing/`, `docs/LAUNCH.md`, `docs/AUDIO_PIPELINE.md`.
- **Do NOT edit or read:** `src/Telo.Sim/`, gameplay scripts outside `Audio/`, `tools/models/`, `docs/SYSTEMS.md` (except "Assets and sound" section), or whole files in `docs/archive/`.

## Audio Pipeline (EA7 + AUDIO2)
- Read `docs/AUDIO_PIPELINE.md` for buses (`Sfx`, `Amb`, `Music`, `Radio`, `Voice`), mixing/ducking, encoding targets, and drop-in slot paths.
- Authoritative slot list: `game/assets/audio/manifest.json`.
- **Hybrid rule:** every sound keeps its procedural synth fallback in `game/scripts/Audio/Sounds.*.cs` so the game always runs with zero audio files. Dropping a matching `.ogg` (preferred; never commit uncompressed `.wav`s) overrides the synth automatically with zero code edits.
- Check synth output without ears via `tools/soundreel.sh` (`tools/soundreel/`). Flag final volume/mix sign-off for the owner's PC (`OWNER_QUESTIONS.md` Q6).

## Press Kit, Clips & Trailer (MK1 / MK2)
- Pipelines live in `tools/press/`:
  - Screenshots & Steam capsules: `tools/press/make.sh` + `shots.json` + `compose.py` → `docs/marketing/press/` (`screens/*.jpg`, `capsules/*`, `sheet.jpg`).
  - Video clips (1080p & 9:16): `tools/press/make_clip.sh <out-dir> <clip-id>` (`clips.json`).
  - Trailer edit: `tools/press/make_film.sh` / `edit_film.py` + `trailer.json` (hands in the first 5 s; logo only at the end).
- **Never commit videos (`.mp4`/`.webm`) or uncompressed WAVs to git.**
- Store screenshots must **always be the real game** (D54).

## Launch, Store & Monetisation Rules
- **Schedule (D77, see `docs/LAUNCH.md`):** Steam store page late Dec 2026, devlog every two weeks (`docs/marketing/POSTS.md`), Act 0 demo in **June Next Fest (14–21 Jun 2027)**, features freeze **1 Jun 2027**, Early Access **Thu 15 Jul 2027**.
- **Pricing (D59–D60):** `$19.99` USD Early Access on Steam (10% launch-week discount; `$24.99` target at 1.0). Never cheaper elsewhere than Steam. Ko-fi tiers in `docs/marketing/KOFI.md`: Free, `$5/mo` Members, `$20` one-off EA support copy (points to Steam from launch day). Stay on Ko-fi free plan under ~$240/mo.
- **Framing & disclosure (D54, D62):** frame Early Access honestly as an alpha-stage build. Answer Steam's AI disclosure survey honestly (pre-generated text/code/scripts/mixed video, no runtime AI) — **only where required**, not on store marketing copy, Ko-fi, or posts.
- **Verify:** `tools/check.sh quick` after editing `game/scripts/Audio/`; `tools/check.sh docs` after editing `docs/marketing/` or `docs/LAUNCH.md`. Inspect refreshed `sheet.jpg` / screenshots directly.
