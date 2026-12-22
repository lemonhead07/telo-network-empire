# Next Session — start here

*Left off: 2026-12-22, after **AGY1** (separated 4 focused agent roles under `.agents/skills/` + thin `.claude/agents/`, slimmed `CLAUDE.md`/`AGENTS.md`, consolidated `docs/WORKFLOW.md`, archived 27 stale/built docs so active `docs/` drops 37→12) — right on top of `RICH5` (saves v59, 244/244 tests), `RICH1–4`, `QU3`, `JUICE1 + AUDIO2`, `WALL2`, `SB5`, `FRONT1`, `CONTRACTS`, `IW4`, `PROG1`, `LIVE1`, `WORLD-PACK1–2`, `GEAR1`, and Early Access. Game is v0.1.0.*

## Start here

1. Pick **one** role skill from `.agents/skills/` (`main-game`, `art-models`, `media-launch`, or `design-plan`) so you only load the context you need (`CLAUDE.md`).
2. Read the **Git message board** (`tools/board.sh read`, auto-injected in Antigravity and via `tools/branches.sh start <lane>`; `docs/WORKFLOW.md`) and claim your task (`tools/board.sh claim`) before editing code.
3. Check `docs/BUILD_PLAN.md` and jump to only the relevant lines of `docs/SYSTEMS.md` via its Quick Jump Index before modifying any system.
4. Run `tools/check.sh quick` after each edit (~15 s, fails on warnings). Finish via `docs/WORKFLOW.md` §3 (`tools/branches.sh finish <lane>` + `tools/done.sh <ITEM> <lane>`).

## Where things stand

**Launch schedule (D77):** Steam store page submission in mid-to-late Dec, devlog every two weeks (`docs/marketing/POSTS.md`), Act 0 demo in **June Next Fest (14–21 Jun 2027)**, features freeze **1 Jun 2027**, Early Access launch **Thu 15 Jul 2027** (`docs/LAUNCH.md`).

**Geometry lane — Launch Path (G0–G10) + World Packs DONE:**
- Over 100+ low-poly Blender `.glb` models across town, rooms, shops (`SHOP1`), decade swaps (`AGE1`), animated crews (`CREW1`), Data Centre (`dc.py`), personal gear & HQ (`GEAR1`), and 84 world/gym/street/civic/fleet/wilderness models (`WORLD-PACK1` + `WORLD-PACK2`), all registered in `props.json` and `surfaces.json`.
- Steam press kit (`docs/marketing/press/`: 10 shots + 7 capsules + `sheet.jpg`) refreshed 2026-12-15.
- **Next (optional):** record remaining 4 of 6 dream clips (`tools/press/make_clip.sh <dir> dream:<id>`), replace remaining `FALLBACK code` stand-ins listed in `docs/IDEAS.md`, or build models for owner playtest feedback / Act 6.

**Gameplay lane — Launch Path (P0–P8c) + Bonus Pack + GEAR1 + WORLD-PACK1–2 DONE:**
- **Early Access Core (Acts 0–5):** Full timesheet day clock, hands-on verbs & work points, 1–5★ job sheets & steady-hand installs, indoor repairs, 9 strange jobs, two-sided frame + steel frame cutover (`SB4`), 99-item dated Calendar (`YR1–NET1`), zero floating marks (`IW3`), visible growing plots (`GROW1`), hireable project crews (`EA4`), interactive 42U/12U racks & pin board (`DC0`, `DC3–DC8`), timed Migration Night & live Finale (`DC9b`), Erlang-B busy hour (`BH1`), records audit (`RC1`), and Act 6 hilltop mobile masts preview (`EA2d`).
- **World & Progression Life:** `GEAR1` (snappier movement, boots/mac/belt/torch/Walkman/pager/brick mobile, rideable BMX, van upgrades & petrol pump, HQ coffee/workbench/stock shelf/PC/Patch the cat), `WORLD-PACK1` (walkable Ironworks Gym & fitness stats, ringing phone box, Betty's Tea & Pie vans, Barnaby the dog, Local Mile sprint, salvage crates, loose cabinets, town investments), `WORLD-PACK2` (`ExploreRules`: 12 Planet Wonders, Alf's Garage tune-ups, 4x4 Hill Rig, Cherry-Picker Truck, instant Harbour Motor Launch, Rex Cinema, Carnegie Library), and **`LIVE1`** (`LivingWorldRules`: moving Route 42 bus / Royal Post van / Milk Float traffic, catchable `$2` Route 42 bus stops across 6 mainland settlements, 12 daily noticeboard errands, Saturday Village Market bargains, 5 collectible Walkman cassette tapes, remote answering-machine check from Red Phone Box `[R]` or Brick Mobile `[P]`, and Crew Overtime Surge `$75` double shifts).
- **Next:** **P5 — Owner playtest & fix pass** (Acts 0–2 + Act 3 `PT1` build via Actions → Release → tick *playtest*), then Steam store page & Devlog 1, followed by data-driven world-pack refactoring / Act 6 (`docs/AFTER_LAUNCH.md`).

**Recent work (full history in `docs/archive/SESSION_LOG.md` & `docs/archive/BUILD_PLAN_DONE.md`):**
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
