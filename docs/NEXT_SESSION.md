# Next Session — start here

*Left off: 2026-12-21, after **QU3** (2 new data-driven strange jobs: *The Humming Line* & *Bees in the Pillar*, 4 Blender models in `tools/models/qu3.py`, keepsake shelf balanced for 11+ items, `QuestTests.Qu3_HummingLineAndBeesInPillar_PlayCleanly`, saves stay v54) — right on top of **JUICE1 + AUDIO2**, `WALL2`, `SB5`, `FRONT1`, `CONTRACTS`, `IW4`, `PROG1`, `LIVE1`, `WORLD-PACK1–2`, `GEAR1`, and ALL Early Access Launch Path items. Game is v0.1.0.*

## Start here

1. Read the **Git message board** (`tools/board.sh read`, auto-injected in Antigravity and via `tools/branches.sh start <lane>`; `docs/BOARD.md`) and claim your task (`tools/board.sh claim`) before editing code.
2. Check `docs/BUILD_PLAN.md` and read the relevant section of `docs/SYSTEMS.md` before modifying any system.
3. Run `tools/check.sh quick` after each edit (~15 s, fails on warnings). Run `tools/check.sh` (build + sim tests + `--smoke` + docs, ~60–80 s) before committing sim rule changes.
4. To finish: update `docs/NEXT_SESSION.md` ("Where things stand"), add one short entry (~1 KB, with a `**Bar:**` line) to the top of `docs/archive/SESSION_LOG.md`, commit, run `tools/branches.sh finish <lane>`, then `tools/done.sh <ITEM> <lane>` (or `tools/board.sh done`).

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
- **2026-12-21:** `QU3` (2 new strange jobs in `quests.json`: *The Humming Line* at Hollow Farm & *Bees in the Pillar* at Eastgate High Street; 4 Blender models `site.electric-fence`, `site.bee-pillar`, `keep.fence-insulator`, `keep.honey-jar` via `tools/models/qu3.py` + `lineup-qu3.jpg`; balanced keepsake shelf layout for 11+ items in `Quests.cs`; `QuestTests` coverage; saves stay v54).
- **2026-12-21:** `JUICE1` + `AUDIO2` (pooled `World/Juice.cs` FX & camera feel wired across switchboard, rack, van, builds, pickups, coffee/garage, masts, storms & walkers; hybrid `Sfx.cs` buses/ducking/indoor LPF/OGG overrides; `Sounds.Hero.cs` fallbacks; `MusicPlayer.cs` + Walkman `[T]`; `RadioStation.cs` 3 stations on `[R]` in van w/ mast signal static; `TownVoice.cs` 3D chatter; `manifest.json`; `docs/AUDIO_PIPELINE.md`; `--shots=juice` & 3 Shorts clip entries; saves stay v54).
- **2026-12-19:** `WALL2` + `SB5` (green-text terminal `LINE PLAN`/`MEMORY WALL`/`FRAME CARDS`, Halden Planning Room copies, DC4 Pin Board live `NetPlan` sync, dead jumpers `+$3`, mouse nest & blown lamp twists, cable exhaustion alerts, staff cable landing & pair changes, Act 2–4 switch plates; saves v54, 229 tests).
- **2026-12-17:** `FRONT1` (Opening Scene & Esc Pause Handset pass: 4 Difficulty modes Easy/Standard/Hard/Sandbox, Era/Age Selector Acts 0–6 on Title Letter & Esc handset, warm TitleLamp, live chapter/next-step pause header & God Mode playtest toolkit; saves v53, 227 tests, `TITLE OK`).
- **2026-12-17:** `CONTRACTS` (Commercial Contracts & Tenders: 2 Blender models `room.tender-clip` & `prop.contract-box`, 10 Acts 1–5 tenders, Brass Tender Clipboard, in-hand `[1]`/`[2]` bidding, world NTU cabinet commissioning, +25% early bonus & monthly SLA retainers; saves v52, 225 tests, `--shots=contracts`).
- **2026-12-17:** `IW4` (Story Events Delivered By Things: 3 Blender models `room.mail-tray`, `room.fax-machine`, `room.desk-radio`, `EventDeliveryRules` + saves v51 `DeliveryInbox`, in-hand `DeliveryPaperView` letter/fax/radio readers, `mail.drop`/`fax.whir`/`radio.tune` foley; 223 tests, `--shots=delivery`).
- **2026-12-17:** `PROG1` (Visual Readability & Progressive Story Discovery: 3 Blender models, live "WHAT'S NEXT" Story & Instruction Board, growing in-hand Field Manual, Switchboard/Van plaques, warm diegetic `NextBeacon`, Memory Wall sealed `???` envelopes, progressive room & world unlocks; 221 tests, `--shots=story`).
- **2026-12-17:** `LIVE1` (Living World & Pace Pack: 4 Blender models, moving road traffic, catchable Route 42 bus stops, 12 daily errands, Saturday market bargains, 5 Walkman cassette tapes, remote machine check `[R]`/`[P]`, Crew Overtime double shifts; saves v50, 219 tests, `--shots=live`).
- **2026-12-16:** `DOC-CLEANUP` (archived `CLEANUP_PLAN.md`, pruned 16 settled owner questions, 15 shipped items from `AFTER_LAUNCH.md`, cleaned `BUILD_PLAN.md` & `IDEAS.md`, synced `SYSTEMS.md`, `LAUNCH.md`, `ASSET_LIST.md`, `CLAUDE.md`).
- **2026-12-15–16:** `WORLD-PACK2` (28 models + `ExploreRules`, saves v49), `WORLD-PACK1` (56 models + Fitness/StreetLife/TownInvest, saves v48), `GEAR1` (9 models + 19 upgrades + movement/BMX/HQ, saves v47), Bonus Pack (`SB4`, `BH1`, `RC1`, `EA2d`, `DC9b`, `DC0`, `MK1` refresh + Devlog 1, saves v45–46), `DC3–DC8`, `EA4`, `GROW1/CREW1`, `SHOP1`, `AGE1`, `IW3`, `NET1`.

## Useful to know

- **Headless autoplay** (`godot --headless --path game -- --autoplay …`) runs ~10× faster than `xvfb-run` and prints `HOLD BARS 0` + `AUTOPLAY OK`. Use `--from=actN` to jump to later acts (`--autoplay-speed` was removed).
- **Asset imports:** after `tools/branches.sh start` pulls new `.glb`/textures, or after running Blender, always run `godot --headless --path game --import` before `--shot`.
- **Cloud/GPU note:** cloud containers use software rendering (Low vs Low only); Medium/High graphics and audio mix are judged on the owner's PC.
- **Open owner questions (10):** `docs/OWNER_QUESTIONS.md` (never wait on them). **Live coordination & ideas:** `agent-board` (`tools/board.sh read`). **PRs:** never push `master`; `tools/branches.sh finish <lane>` prints the owner's merge link.
