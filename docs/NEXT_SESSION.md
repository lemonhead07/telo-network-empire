# Next Session — start here

*Left off: 2026-12-22, after **RICH6** (12 Blender models via `tools/models/rich6.py`, `FALLBACKS 9`, Trade Guild Certificates, Desk Fax Courier, save overwrite confirm, Act 7 Era Jump, SFX/Amb sliders; saves v60, 247/247 tests) and **AGY1** (4 focused agent skills in `.agents/skills/`, slimmed `CLAUDE.md`/`AGENTS.md`, `docs/WORKFLOW.md`, archived 27 docs). Game is v0.1.0.*

## Start here

1. Pick **one** role skill from `.agents/skills/` (`main-game`, `art-models`, `media-launch`, or `design-plan`) so you only load the context you need (`CLAUDE.md`).
2. Read the **Git message board** (`tools/board.sh read`, auto-injected in Antigravity and via `tools/branches.sh start <lane>`; `docs/WORKFLOW.md`) and claim your task (`tools/board.sh claim`) before editing code.
3. Check `docs/BUILD_PLAN.md` and jump to only the relevant lines of `docs/SYSTEMS.md` via its Quick Jump Index before modifying any system.
4. Run `tools/check.sh quick` after each edit (~15 s, fails on warnings). Finish via `docs/WORKFLOW.md` §3 (`tools/branches.sh finish <lane>` + `tools/done.sh <ITEM> <lane>`).

## Where things stand

**Launch schedule (D77):** Steam store page submission in mid-to-late Dec, devlog every two weeks (`docs/marketing/POSTS.md`), Act 0 demo in **June Next Fest (14–21 Jun 2027)**, features freeze **1 Jun 2027**, Early Access launch **Thu 15 Jul 2027** (`docs/LAUNCH.md`).

**Geometry lane — Launch Path (G0–G10) + World Packs DONE:**
- Over 360 low-poly Blender `.glb` models across town, rooms, shops (`SHOP1`), decade swaps (`AGE1`), animated crews (`CREW1`), Data Centre (`dc.py`), personal gear & HQ (`GEAR1`), 84 world/gym/street/civic/fleet/wilderness models (`WORLD-PACK1` + `WORLD-PACK2`), and `RICH1–RICH6` (only 9 `keep.*` keepsakes remain as code fallbacks), all registered in `props.json` and `surfaces.json`.
- Steam press kit (`docs/marketing/press/`: 10 shots + 7 capsules + `sheet.jpg`) refreshed 2026-12-15.
- **Next (optional):** record remaining 4 of 6 dream clips (`tools/press/make_clip.sh <dir> dream:<id>`), replace the 9 remaining `keep.*` code stand-ins, or build models for owner playtest feedback / Act 6.

**Gameplay lane — Launch Path (P0–P8c) + Bonus Pack + GEAR1 + WORLD-PACK1–2 DONE:**
- **Early Access Core (Acts 0–5):** Full timesheet day clock, hands-on verbs & work points, 1–5★ job sheets & steady-hand installs, indoor repairs, 17 strange jobs, two-sided frame + steel frame cutover (`SB4`), 99-item dated Calendar (`YR1–NET1`), zero floating marks (`IW3`), visible growing plots (`GROW1`), hireable project crews (`EA4`), interactive 42U/12U racks & pin board (`DC0`, `DC3–DC8`), timed Migration Night & live Finale (`DC9b`), Erlang-B busy hour (`BH1`), records audit (`RC1`), and live Act 6 hilltop mobile masts & Act 7 orbital launch complex.
- **World & Progression Life:** `GEAR1` (movement/gear/BMX/van upgrades/HQ), `WORLD-PACK1–2` (Ironworks Gym, street life, town investments, 12 Wonders, Alf's Garage, specialist fleet, Harbour Motor Launch), `LIVE1` (traffic, Route 42 bus, daily errands, Saturday market, Walkman tapes, remote machine check, crew overtime), `IW4`/`CONTRACTS`/`FRONT1`, and `RICH1–RICH6` (Bank Ledger, *Halden Chronicle*, Road Atlas, Crew Morale, Seasonal Festivals, Trade Guild Certificates, Desk Fax Courier, save overwrite confirmation, Act 7 Era Jump, SFX/Amb sliders).
- **Next:** **P5 — Owner playtest & fix pass** (Acts 0–2 + Act 3 `PT1` build via Actions → Release → tick *playtest*), then Steam store page & Devlog 1, followed by data-driven world-pack refactoring (`docs/AFTER_LAUNCH.md`).

**Recent work (full history in `docs/archive/SESSION_LOG.md` & `docs/archive/BUILD_PLAN_DONE.md`):**
- **2026-12-22:** `RICH6` (12 Blender models `rich6.py`, `FALLBACKS 9` — zero `piece.*`/`house.*`/`shop.*`/`site.storm-pit` stand-ins left; `CertificationRules`+`GuildView`, `FaxOrderRules`, Trade Counter exams, save overwrite confirm, Act 7 Era Jump, SFX/Amb sliders; saves v60, 247/247 tests).
- **2026-12-22:** `AGY1` (4 focused agent skills in `.agents/skills/` + thin `.claude/agents/`, slimmed `CLAUDE.md`/`AGENTS.md`, consolidated `docs/WORKFLOW.md`, archived 27 docs into `docs/archive/`, Quick Jump Index in `SYSTEMS.md`, tighter `check.sh docs` budgets).
- **2026-12-21:** `RICH5` (7 stand-in models `rich5.py`, `FestivalRules`+`FestivalView` 4 seasonal Main St garlands & banner post, `WallCalendar` fix; saves v59, 244/244 tests).
- **2026-12-21:** `RICH4` (6 Act 0 stand-in models `rich4.py`, `OrbitRules`+`OrbitView` pad/dish/3 sats at `(126,-66)`/`(152,-58)`, `MilestoneRules` 12 milestones on Ledger Page 2; saves v58, 242/242 tests).
- **2026-12-21:** `RICH3` (8 Blender models `rich3.py`, QU5 [17/17!], `MobileRules`+`MobileView` masts & `shop.phone-shop`, `NezPaperView`, caller gossip; saves v57, 240/240 tests).
- **2026-12-21:** `RICH2` (8 Blender models `rich2.py`, QU4 [13 total], `MarketEventsRules`, `CrewMoraleRules`, Sol's plaque; saves v56, 237/237 tests).
- **2026-12-21:** `RICH1` (8 Blender models `rich1.py`, Bank Ledger, *Halden Chronicle*, Road Atlas, Job Sheets spike, `Walkers`, `Van` odo, `StreetFaults`+TDR, storm weather; saves v55, 234/234 tests).
- **2026-12-19–21:** `QU3`, `JUICE1`, `AUDIO2`, `WALL2`, `SB5` (11th strange job + 4 models; pooled `Juice.cs` FX, hybrid `Sfx.cs`/`MusicPlayer`/`RadioStation`/`TownVoice`; terminal `LINE PLAN`/`MEMORY WALL`/`FRAME CARDS`, Halden copies, dead jumpers, nest, blown lamp; saves v54, 230 tests).
- **2026-12-15–17:** `LIVE1`–`PROG1`–`IW4`–`CONTRACTS`–`FRONT1`, `WORLD-PACK1–2`, `GEAR1`, Bonus Pack (`SB4`, `BH1`, `RC1`, `EA2d`, `DC9b`, `DC0`, `MK1`), `DC3–DC8`, `EA4`, `GROW1/CREW1`, `SHOP1`, `AGE1`, `IW3`, `NET1` (saves v39–v53).

## Useful to know

- **Headless autoplay** (`godot --headless --path game -- --autoplay …`) runs ~10× faster than `xvfb-run` and prints `HOLD BARS 0` + `AUTOPLAY OK`. Use `--from=actN` to jump to later acts (`--autoplay-speed` was removed).
- **Asset imports:** after `tools/branches.sh start` pulls new `.glb`/textures, or after running Blender, always run `godot --headless --path game --import` before `--shot`.
- **Cloud/GPU note:** cloud containers use software rendering (Low vs Low only); Medium/High graphics and audio mix are judged on the owner's PC.
- **Open owner questions (10):** `docs/OWNER_QUESTIONS.md` (never wait on them). **Live coordination & ideas:** `agent-board` (`tools/board.sh read`). **PRs:** never push `master`; `tools/branches.sh finish <lane>` prints the owner's merge link.
