# Next Session — start here

*Left off: 2026-12-06, after the world grows (D78, idea session), LAMP1 (street lamps at night), D77 (the launch moved to Thu 15 Jul 2027), DR1b and DR1 (the night and dreams), MK2 (clips and the trailer), RD1, ROOM2 and, on the gameplay lane, the inbox passes, HO3, QU2, DEMO1 (the demo), LK1, HO4, IN1–IN3, DP4, DP6, DP5 with PT1, DP3 and earlier. 157 sim tests and `--smoke` pass. Saves are v34. The game is v0.1.0. The owner is **racing to market**: read the standing rule at the top of `CLAUDE.md`.*

## Start here

1. Run `tools/branches.sh start <lane>`. Read the **Launch path** at the top of `docs/BUILD_PLAN.md`, then only your own item. Before changing a system, read its section in `docs/SYSTEMS.md`.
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

**Gameplay lane:** every item of the old launch path is done. D77 adds the extra months' list (`BUILD_PLAN.md` P8c), and D78 puts GROW1 (towns grow) in it before EA4 (Q32).
1. **Next:** the IDEAS inbox until the playtest. The demo: a `demo` build stops at the end of Act 0 (`--demo` plays it here); the owner submits it in early May. The run is 21.8–23.5 h on seeds 1983, 42 and 7; a year into Act 6 the test seed has $298.9k against the $300k cap: anything that adds money needs a lever. Saves are v34 (DR1).
   - **For the owner (PT1):** to make the playtest build, Actions → Release → Run workflow, a version like 0.2.0, tick *playtest*. The draft has `Play from Act 3.bat` / `play-from-act3.sh` beside the normal start; that start never saves.
2. The **owner's playtest** (late December), then the fix pass. From WD1: are PIP's word lines one too many during the first install (install, the clock, the step, the lead-in in a row). From QU1 and QU2: do the strange jobs feel like a break or a chore; does anyone find the party line's giver at their door (PIP says it once); is Father Roe's question clear with E and R. From HO2 and HO3: poles, cable, terminals, the ladder, the street box's job card; fetching each pole from the van (IDEAS); R at the terminals. From TIME2: the day length (D65), idling at home after bedtime (IDEAS), the walk-off warning (`DayClock.WarnAway`). From IW1/IW2: reading while walking, the switchboard. From EV1: the evening at the board, and how long Acts 0–2 took (Q14). From SB1/SB2: the frame (is the card enough to know what's next after the three taught connections; the probe sweep; landing Church Lane; red tags). From TREE1/MAP1: does anyone look at the wall and the plan, and can the plan be read from the desk. From the Act 3 hour (PT1): do upgrades and storm mornings feel like the job, and does the quiet line say clearly what you're waiting for. From OJ1: is Sol's card noticed, and do his comeback faults read as funny or unfair. From DP5: does a storm's morning feel like a rush or a wall (the first can bring 18 faults, IDEAS), and is the radio's warning heard. From DP6/DP4: are the leaflet and the council notice noticed, and is matching NezTel a real choice. From IN1–IN3: are the house's tells read, do the pale marks feel like care or chores, is the screw's moment fair (Steady hands: generous), do the stars sting or shrug, and is following the line to a fault satisfying or a chore (HO4).
3. **Then, in order (P8c):** IW3 no floating marks, GROW1 towns grow (D78, `THE_WORLD_GROWS.md`), EA4 crews, DC3 the rack, DC4 the pin board, DC5–DC8. Each first checks its `AFTER_LAUNCH.md` write-up against today's game, and runs the script player's INTEREST table after: the aim is fewer idle days in Acts 4–5.
4. **The pace** (engineering backlog, Q14): after HO4 the run is 22–24 h.

**Recent work, newest first** (details in `docs/archive/SESSION_LOG.md` and `docs/archive/BUILD_PLAN_DONE.md`):
- **2026-12-06, the world grows (D78, idea session):** more people and newer things every act, seen happening; AGE1, GROW1, CREW1 written up.
- **2026-12-06, LAMP1, street lamps at night:** every lamp's lens glows sodium orange and throws a pool on the road from dusk to dawn (and in dreams); Sol's goes dim when he shuts.
- **2026-12-06, the launch date (D77):** February's Next Fest was cancelled; June's festival, then early access on Thu 15 Jul 2027; MK2 before DR1; IW3, EA4 and DC3–DC8 before launch.
- Older (DR1b the dreams staged, MK2 clips and the trailer, DR1 the night and dreams, RD1 roads that meet the streets, ROOM2 the last boxes, things that did nothing and the words, the inbox, the walking stops and the phone pass, HO3 every project hands-on, QU2 the other seven strange jobs, DEMO1 the demo, LK1 the launch kit, HO4 repairs at the spot, IN3 the job sheet, IN2 terminations, IN1 the standard and the house, DP4 NezTel answers back, DP6 old towns, DP5 storm days, DP3 old kit, OJ1 and DP2, the late game idea session, DP1 who calls whom, dreams, ROOM1 furnished rooms, MAP1 the line plan, TREE1 the memory wall, the depth idea session, SB3 the frame's models, SB1 the frame, the frame's idea session, WD1, QU1, jobs from their end, HO2, LOOK2, EV1, IW2, the caller board, IW1, TIME2, the owner's reel and MK1, TIME1, AP1, clean-up B, clean-up A, HO1, LOOK1, EA7, the launch answers, DC2, EA6, EA3): `docs/archive/SESSION_LOG.md`.

**Useful to know:**
- **Headless autoplay** (`godot --headless --path game -- --autoplay …`, with no photo folder) runs about ten times faster than under `xvfb-run`, so use it for long checks. It ends with `HOLD BARS n` (should be 0) and `AUTOPLAY OK`. `--autoplay-all-projects --autoplay-fast` plays every project in the world and the rest at rules speed; `--autoplay-build=a,b` builds those first. There is no `--autoplay-speed` (removed 2026-12-05): start a later part with `--from=actN`. If a long run crashes, note it in the engineering backlog.
- **Frame rates:** the cloud has no graphics card, so frame rates can only be compared Low against Low. The owner judges Medium and High on their own PC.
- **Cloud setup:** the environment's setup script installs .NET 8 and 10, Godot 4.7.1, Blender and xvfb, and pre-builds the project.
  - If `dotnet` or `godot` is missing: `apt-get install -y dotnet-sdk-8.0 libegl1 xvfb`, and Godot's release zip.
  - Blender rebuilds a model fine here (the EGL warnings are harmless). Run `godot --headless --path game --import` afterwards, or Godot keeps the old one.
  - When `tools/branches.sh start` brings in new models or textures, run `godot --headless --path game --import` before the first `--shot` (the setup script imports only what the container started with); without it shots log ERR_CANT_OPEN and look wrong.
- **Rough edges:** the "Not done" lists from recent work are in the `docs/IDEAS.md` Inbox.
- **Owner questions:** `docs/OWNER_QUESTIONS.md`, each with the default being built on. Sessions don't wait for answers.
- **Master and pull requests:** the owner merges each lane into `master` through its standing PR (`docs/BRANCHES.md`). `tools/branches.sh finish` says whether one is needed and gives its link.
