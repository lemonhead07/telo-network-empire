# Next Session — start here

*Left off: 2026-12-16, after **WORLD-PACK1 + WORLD-PACK2** (**84 new Blender models** across 6 packs: Ironworks Gym & Fitness, Living Street/Roadside Life, World Skyline Landmarks, Civic Buildings & 1980s Vehicles, Specialist Fleet & Coastal Quays, Wilderness Wonders & Wildlife + `ExploreRules`, saves v49, 216 sim tests, `--smoke`, `--shots=world` & `--shots=world2`, `INWORLD OK`) — on top of **GEAR1** and ALL Early Access Launch Path items (G0–G10, P0–P8c)! The game is v0.1.0.*

## Start here

1. Check the **Git message board** (`tools/board.sh read`, auto-injected in Antigravity and printed by `tools/branches.sh start <lane>`; full guide `docs/BOARD.md`) so you see live claims, fresh ideas/notes, and in-flight work across other chats. Claim your task with `tools/board.sh claim` before editing code. Then read the **Launch path** at the top of `docs/BUILD_PLAN.md` and only your own item; before changing a system, read its section in `docs/SYSTEMS.md`.
2. Run `tools/check.sh quick` after each change (the game build, about 15 s). Run `tools/check.sh` (build, sim tests, smoke and docs, about 50 s) before committing a rules change.
3. To finish:
   - tick the item, and move its write-up to `docs/archive/BUILD_PLAN_DONE.md`;
   - **replace** "Where things stand" below, without adding a "Newest" section, and put one short entry (about 1 KB) at the top of `docs/archive/SESSION_LOG.md`;
   - commit, then run `tools/branches.sh finish <lane>`, which prints the "Git: what to do" note for the owner;
   - then `tools/done.sh <item> <lane>` until it prints `DONE OK` (the log entry needs its **Bar:** line: `SESSIONS.md` step 6). Unattended runs with `/goal`: `SESSIONS.md`.

## Where things stand

**The launch moved (D77, 2026-12-06):** Valve cancelled February's Next Fest, so the demo goes to June's (14–21 Jun 2027), features freeze 1 Jun, and early access opens **Thu 15 Jul 2027**. Until then a devlog every two weeks builds the following (`LAUNCH.md` §4 and §6, `marketing/POSTS.md`). The store page goes in during 14–25 Dec.

**The world grows (D78, owner 2026-12-06):** gameplay includes the world visibly developing: more people and newer things every act, shown by crews and animations, keyed to progress. Plan: `THE_WORLD_GROWS.md`; items AGE1 and CREW1 (geometry), GROW1 (gameplay).

**Geometry lane:** **All Launch Path geometry items (G0–G10, including AGE1, CREW1, and SHOP1) are done!** SHOP1 wired 2026-12-14 (`Shops.cs` + `ShopShots.cs`): Sol's two `shop.shelf` bays stocked with real `box.*` cartons, `room.catalogue` + `room.order-form` + `room.magazine` + `room.parcel`, plus Dunn's Disposals (Act 1), Silicon Cellar & Millbrook Trade Counter (Act 2), and Warehouse 9 (Act 4) with paved forecourts (`--shots=shops`). Data-centre `dc.*` models are also already built in `game/assets/models/`.
1. **Next:** support any extra visual polish or props requested by EA4 / DC3–DC8. New palette colours need a line in `game/content/surfaces.json`.
2. **Dreams:** hours in `dreams.json` are the game's clock (sunset 21:00); quick preview: `--shots=dreams` in `SYSTEMS.md`; four of six still to record (`make_clip.sh <dir> dream:<id>`).
3. **Clips:** `tools/press/make_clip.sh <dir> <ids>` (1920×1080; `PHONE=1` 1080×1920); about 75 s of rendering per second of video here, so split batches over ~90 s; `FPS=10 GFX=low` previews. Every visible session ends with a clip and a caption in `marketing/POSTS.md` (D55, Q7).

**Gameplay lane:** **Every Launch Path gameplay item (P0–P8c: Calendar YR1–NET1, IW3, GROW1, EA4, and Data Centre DC3–DC8) is now DONE!**
1. **Done 2026-12-14–15:**
   - **EA4** (hand projects to crews: Line Crew, Riggers, DC Team, saves v41);
   - **DC3** (42U/12U interactive `RackStation` on `dc.rack-42u`, A/B power, generator test, dressed vs spaghetti, saves v42, `--shots=rack`);
   - **DC4** (interactive `PinBoardView` on `dc.pinboard`, 2-edge-connected dual-homing, cuts & fairy lights, saves v43, `--shots=pinboard`);
   - **DC5** (Crossed Patches minigame + rack chaos re-label bodge) & **DC6** (Follow the Lights 7-cause fault trace + dual-homed shield);
   - **DC7** (Dana Wilke, Moss Achebe, Night Shift NOC in `work.json`) & **DC8** (colo, $30/mo cross-connects, remote hands, live rotating `dc.load-dial` needle & 2nd standby generator, saves v44, `--shots=dc-plant`).
2. **Next:** The **owner's playtest** (P5) and fix pass, then Steam demo submission and Act 6 / post-launch updates (`AFTER_LAUNCH.md`).
   - **For the owner (PT1):** the playtest build: Actions → Release → Run workflow, a version like 0.2.0, tick *playtest* (`Play from Act 3` sits beside the normal start, and never saves).

**Recent work, newest first** (details in `docs/archive/SESSION_LOG.md` and `docs/archive/BUILD_PLAN_DONE.md`):
- **2026-12-07, JOB1, install types:** eight procedures as data; key systems, alarm lines, data lines, ISDN and ringer boosters to fit; what's being fitted on the rug.
- **2026-12-07, FIT1, line readings and fit:** every line reads its length, ohms and what's on it; a box's spec checked when it's fitted (a slow line or a callback); the test set's needle, the cables' tags, the coil pit.
- Older (CAL1 the catalogue and its shops, YR1 the world year, the calendar D79, the world grows D78, LAMP1 street lamps at night, D77 the launch date, DR1b the dreams staged, MK2 clips and the trailer, DR1 the night and dreams, RD1 roads that meet the streets, ROOM2 the last boxes, things that did nothing and the words, the inbox, the walking stops and the phone pass, HO3 every project hands-on, QU2 the other seven strange jobs, DEMO1 the demo, LK1 the launch kit, HO4 repairs at the spot, IN3 the job sheet, IN2 terminations, IN1 the standard and the house, DP4 NezTel answers back, DP6 old towns, DP5 storm days, DP3 old kit, OJ1 and DP2, the late game idea session, DP1 who calls whom, dreams, ROOM1 furnished rooms, MAP1 the line plan, TREE1 the memory wall, the depth idea session, SB3 the frame's models, SB1 the frame, the frame's idea session, WD1, QU1, jobs from their end, HO2, LOOK2, EV1, IW2, the caller board, IW1, TIME2, the owner's reel and MK1, TIME1, AP1, clean-up B, clean-up A, HO1, LOOK1, EA7, the launch answers, DC2, EA6, EA3): `docs/archive/SESSION_LOG.md`.

**Useful to know:**
- **Headless autoplay** (`godot --headless --path game -- --autoplay …`, with no photo folder) runs about ten times faster than under `xvfb-run`, so use it for long checks. It ends with `HOLD BARS n` (should be 0) and `AUTOPLAY OK`. `--autoplay-all-projects --autoplay-fast` plays every project in the world and the rest at rules speed; `--autoplay-build=a,b` builds those first. There is no `--autoplay-speed` (removed 2026-12-05): start a later part with `--from=actN`. If a long run crashes, note it in the engineering backlog.
- **Frame rates:** the cloud has no graphics card, so frame rates can only be compared Low against Low. The owner judges Medium and High on their own PC.
- **Cloud setup:** the environment's setup script installs .NET 8 and 10, Godot 4.7.1, Blender and xvfb, and pre-builds the project.
  - If `dotnet` or `godot` is missing: `apt-get install -y dotnet-sdk-8.0 libegl1 xvfb`, and Godot's release zip.
  - Blender rebuilds a model fine here (the EGL warnings are harmless). Run `godot --headless --path game --import` afterwards, or Godot keeps the old one.
  - When `tools/branches.sh start` brings in new models or textures, run `godot --headless --path game --import` before the first `--shot` (the setup script imports only what the container started with); without it shots log ERR_CANT_OPEN and look wrong.
- **Live claims, fresh ideas & rough edges:** on the shared Git message board (`tools/board.sh read` / `show <id>` / `search <q>`, `docs/BOARD.md`); older "Not done" lists are in `docs/IDEAS.md`.
- **Owner questions:** `docs/OWNER_QUESTIONS.md`, each with the default being built on. Sessions don't wait for answers.
- **Master and pull requests:** the owner merges each lane into `master` through its standing PR (`docs/BRANCHES.md`). `tools/branches.sh finish` says whether one is needed and gives its link.
