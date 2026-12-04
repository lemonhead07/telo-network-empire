# Next Session — start here

*Left off: 2026-12-04, after IN1 (the standard and the house), DP4 (NezTel answers back), DP6 (old towns), DP5 (storm days) with PT1 (the playtest's Act 3 start), the installs idea session (D76), DP3 (old kit, houses), OJ1 and DP2, DP1, ROOM1, MAP1, TREE1 and SB1–SB3. 137 sim tests and `--smoke` pass. Saves are v30. The game is v0.1.0. The owner is **racing to market**: read the standing rule at the top of `CLAUDE.md`.*

## Start here

1. Run `tools/branches.sh start <lane>`. Read the **Launch path** at the top of `docs/BUILD_PLAN.md`, then only your own item. Before changing a system, read its section in `docs/SYSTEMS.md`.
2. Run `tools/check.sh quick` after each change (the game build, about 15 s). Run `tools/check.sh` (build, sim tests, smoke and docs, about 50 s) before committing a rules change.
3. To finish:
   - tick the item, and move its write-up to `docs/archive/BUILD_PLAN_DONE.md`;
   - **replace** "Where things stand" below, without adding a "Newest" section, and put one short entry (about 1 KB) at the top of `docs/archive/SESSION_LOG.md`;
   - commit, then run `tools/branches.sh finish <lane>`, which prints the "Git: what to do" note for the owner;
   - then `tools/done.sh <item> <lane>` until it prints `DONE OK` (the log entry needs its **Bar:** line: `SESSIONS.md` step 6). Unattended runs with `/goal`: `SESSIONS.md`.

## Where things stand

**Geometry lane:**
1. **Next: ROOM2** the last boxes (14 Dec; we're a week ahead), then RD1 (21 Dec). Keep the room's walls as ROOM1 left them: the memory wall (south wall, room x −1.68 to +0.62), the line plan (over the desk, x 0.7 to 1.9), the frame (to about 2.25 m, room x −2.96 to −0.54), QU1's keepsake shelf under the window, the radio-parts shelf on the east wall. New palette colours need a line in `game/content/surfaces.json` (the Blender kit warns). `--shots=rooms` (with `--from=act5`) photographs every furnished room.
2. **RD1**, roads that meet the streets (`docs/TOWNS_AND_ROADS.md`). It moves roads, so it runs the gameplay checks. The streets' new pavements (`TownBuilder.PavementWidth`) stop at junctions by `Street.Covers`; RD1's paved patch where road meets street goes with them.
3. **DR1**, the night and dreams (`docs/DREAMS.md`, D75): the spare week of 11 Jan, before MK2. It adds a save field, so it runs the gameplay checks.
4. MK2, clips and the trailer. Started: `--clip` (`Dev/Clips.cs`) and `tools/press/make_clip.sh` made the owner's reel. `Dev/PressShots.cs`'s stagings are the clips' opening frames.

**Gameplay lane:**
1. **Next: IN2** a steady hand at the terminations, then IN3 the job sheet's stars and callbacks (`BUILD_PLAN.md`, D76; Q25 stars travel gently). IN1 is done (`SYSTEMS.md` → Installs): pale marks for the standard beside the job's yellow ones, each house's needs shown by its tells (bent aerial, damp stain, cracked render, trike) and none in the first hour (`Simulation.HouseOf`); storms find only `weather` defects. IN3's stars can read the pieces a customer sees (`InstallJob.StandardDone`). The run is 22.1–23.2 h on seeds 42, 1983 and 7; Acts 4–5 are still mostly idle (`IDEAS.md`). Saves are v30 (DR1 takes the next). The test's floor is 20 h, Act 4's band $1,500, and a year into Act 6 the cash cap $300k (the test seed reaches $282k). Measure with `TELO_SEEDS=1983,7,42 dotnet test tests/Telo.Sim.Tests --filter ScriptPlayer` (`INTEREST` lines). Check new gameplay against `DEPTH.md`'s ten rules; name anything new in the trade's words (`GLOSSARY.md`) with a PIP line.
   - **For the owner (PT1):** to make the playtest build, Actions → Release → Run workflow, a version like 0.2.0, tick *playtest*. The draft has `Play from Act 3.bat` / `play-from-act3.sh` beside the normal start; that start never saves.
2. The **owner's playtest** (late December), then the fix pass. From WD1: are PIP's word lines one too many during the first install (install, the clock, the step, the lead-in in a row). From QU1: do the strange jobs feel like a break or a chore; does anyone find the party line's giver at their door (PIP says it once); is Father Roe's question clear with E and R. From HO2: poles, cable, terminals; fetching each pole from the van (IDEAS); R at the terminals. From TIME2: the day length (D65), idling at home after bedtime (IDEAS), the walk-off warning (`DayClock.WarnAway`). From IW1/IW2: reading while walking, the Board on its tea chests, the switchboard. From EV1: the evening at the board, and how long Acts 0–2 took (Q14). From SB1/SB2: the frame (is the card enough to know what's next after the three taught connections; the probe sweep; landing Church Lane; red tags). From TREE1/MAP1: does anyone look at the wall and the plan, and can the plan be read from the desk. From the Act 3 hour (PT1): do upgrades and storm mornings feel like the job, and does the quiet line say clearly what you're waiting for. From OJ1: is Sol's card noticed, and do his comeback faults read as funny or unfair. From DP5: does a storm's morning feel like a rush or a wall (the first can bring 18 faults, IDEAS), and is the radio's warning heard. From DP6/DP4: are the leaflet and the council notice noticed, and is matching NezTel a real choice. From IN1: are the house's tells read before the job, and do the pale marks feel like care or chores.
3. **HO4**, no jobs done at the door. Repairs reuse the install's points; the test set and the hand are HO2's (`World/Verbs/`).
4. **The pace** (engineering backlog, Q14): after IN1 the run is 22–23 h; re-measure after IN3.
5. **QU2**, the other seven strange jobs, beside HO3 in February: data on QU1's system (`SYSTEMS.md` → Strange jobs). HO3 names Acts 2–5's steps in the trade's words (WD1 did Acts 0–1).

**Recent work, newest first** (details in `docs/archive/SESSION_LOG.md` and `docs/archive/BUILD_PLAN_DONE.md`):
- **2026-12-04, IN1 the standard and the house:** R no longer hurries an install; pale marks are the standard (more clips, a drip loop, a sealed box, wall plugs, the spare pair), each house shows what it needs, and skipping a needed one breaks later; storms find only the weather's mistakes. Saves v30.
- **2026-12-04, DP4 NezTel answers back:** the council votes on a pole fee (win the businesses and it's thrown out), NezTel cuts its price in a town (match in the notebook or hold), and its van works your best street. Saves v29.
- **2026-12-04, DP6 old towns:** a town left on dial-up when broadband comes gets NezTel's leaflet (on your floor) and loses lines each week until you build its upgrade at the exchange; upgraded, it pays more and its lines drift back. Saves v28.
- **2026-12-04, DP5 storm days and PT1:** a few storms an act; the radio warns, the sky greys and the gale rises; that night bodged work and old modems break first, and from Act 3 a town can be cut off until you mend its cable pit. Merv the lineman takes house faults. The release workflow can make a playtest build that starts in Act 3. Saves v27.
- Older (DP3 old kit, OJ1 and DP2, the late game idea session, DP1 who calls whom, dreams, ROOM1 furnished rooms, MAP1 the line plan, TREE1 the memory wall, the depth idea session, SB3 the frame's models, SB1 the frame, the frame's idea session, WD1, QU1, jobs from their end, HO2, LOOK2, EV1, IW2, the caller board, IW1, TIME2, the owner's reel and MK1, TIME1, AP1, clean-up B, clean-up A, HO1, LOOK1, EA7, the launch answers, DC2, EA6, EA3): `docs/archive/SESSION_LOG.md`.

**Useful to know:**
- **Headless autoplay** (`godot --headless --path game -- --autoplay …`, with no photo folder) runs about ten times faster than under `xvfb-run`, so use it for long checks. It ends with `HOLD BARS n` (should be 0) and `AUTOPLAY OK`. `--autoplay-all-projects --autoplay-fast` plays every project in the world and the rest at rules speed; `--autoplay-build=a,b` builds those first. Long sped-up runs sometimes crash Godot (engineering backlog, 2026-12-01): rerun, and note it if it repeats.
- **Frame rates:** the cloud has no graphics card, so frame rates can only be compared Low against Low. The owner judges Medium and High on their own PC.
- **Cloud setup:** the environment's setup script installs .NET 8 and 10, Godot 4.7.1, Blender and xvfb, and pre-builds the project.
  - If `dotnet` or `godot` is missing: `apt-get install -y dotnet-sdk-8.0 libegl1 xvfb`, and Godot from its GitHub release zip.
  - Blender rebuilds a model fine here (the EGL warnings are harmless). Run `godot --headless --path game --import` afterwards, or Godot keeps the old one.
  - When `tools/branches.sh start` brings in new models or textures, run `godot --headless --path game --import` before the first `--shot` (the setup script imports only what the container started with); without it shots log ERR_CANT_OPEN and look wrong.
- **Rough edges:** the "Not done" lists from recent work are in the `docs/IDEAS.md` Inbox.
- **Owner questions:** `docs/OWNER_QUESTIONS.md`, each with the default being built on. Sessions don't wait for answers.
- **Master and pull requests:** the owner merges each lane into `master` through its standing PR (`docs/BRANCHES.md`). `tools/branches.sh finish` says whether one is needed and gives its link.
