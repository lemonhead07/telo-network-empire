# Next Session — start here

*Left off: 2026-12-10, after FX1 (fault finding: a wet joint in a pit takes out the street from its terminal out; found at the frame, sectionalised at the pits, re-made and proved), gameplay lane; then 2026-12-07: JOB1 (install types), FIT1 (line readings and fit), CAL1 (the catalogue and its shops) and YR1 (the world year follows progress), both gameplay lane; the calendar (D79) and the world grows (D78), both idea sessions; LAMP1 (street lamps at night), D77 (the launch moved to Thu 15 Jul 2027), DR1b and DR1 (the night and dreams), MK2 (clips and the trailer), RD1, ROOM2 and earlier. 172 sim tests and `--smoke` pass. Saves are v38. The game is v0.1.0. The owner is **racing to market**: read the standing rule at the top of `CLAUDE.md`.*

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

**Geometry lane:** every launch-path item is done (DR1, MK2, 6 Dec; LAMP1 street lamps at night).
1. **Next: AGE1**, the world ages with the acts (`BUILD_PLAN.md`): each act's cars, roofs, lamps, phone box, Sol's window and window glow, swapped after the act's dream; then CREW1, and IW3's props, the rack and the pin board as the gameplay lane needs them. New palette colours need a line in `game/content/surfaces.json`.
2. **Dreams:** hours in `dreams.json` are the game's clock (sunset 21:00); quick preview: `--shots=dreams` in `SYSTEMS.md`; four of six still to record (`make_clip.sh <dir> dream:<id>`).
3. **Clips:** `tools/press/make_clip.sh <dir> <ids>` (1920×1080; `PHONE=1` 1080×1920); about 75 s of rendering per second of video here, so split batches over ~90 s; `FPS=10 GFX=low` previews. Every visible session ends with a clip and a caption in `marketing/POSTS.md` (D55, Q7).

**Gameplay lane:** every item of the old launch path is done. D77 added the extra months' list (P8c), D78 GROW1, and D79 the calendar (`THE_CALENDAR.md`).
1. **Next: NET1**, pairs and ports (`BUILD_PLAN.md` P4f, Q33: now, before the playtest). FX1 is done (10 Dec): street faults from Act 2, found by the test set at the frame (wet, and the sum to the tenth of a km), the joint pits on the pavements (lift and test each way), re-made with the toolbox and proved (`SYSTEMS.md` → "Street faults"); `--shots=streetfault`, `--autoplay-wetjoint --autoplay-until=dry`. Each item runs the script player on seeds 1983, 7, 42: the bot must buy, choose and fit too. The run is 24.4–25.5 h with 5–7 street faults fixed per run. CAL1, FIT1 and JOB1: 99 dated things (`catalogue.json`), every line's derived reading (`Net/LineReadings.cs`), eight install types (`installs.json`). The coil pit is still a bare hold (engineering backlog). Saves are v38.
   - **For the owner (PT1):** the playtest build: Actions → Release → Run workflow, a version like 0.2.0, tick *playtest* (`Play from Act 3` sits beside the normal start, and never saves).
2. The **owner's playtest** (late December), then the fix pass: its questions are under P5 in `BUILD_PLAN.md`.
3. **Then (P8c):** IW3, GROW1 (D78), EA4 crews, DC3–DC8; the INTEREST table after each (fewer idle days in Acts 4–5).
4. **The pace** (engineering backlog, Q14): after HO4 the run is 22–24 h.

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
