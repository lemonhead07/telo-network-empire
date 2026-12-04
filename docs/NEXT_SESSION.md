# Next Session — start here

*Left off: 2026-12-04, after OJ1 (odd jobs to Sol's counter) and DP2 (the interest meter), the late game's idea session (D74, `DEPTH.md` §5), DP1 (who calls whom), ROOM1 (furnished rooms), MAP1 (the line plan), TREE1 (the memory wall) and SB1–SB3 (the frame). 116 sim tests and `--smoke` pass. Saves are v25. The game is v0.1.0. The owner is **racing to market**: read the standing rule at the top of `CLAUDE.md`.*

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
1. **Next: DP3** old kit, houses (14 Dec), then **DP5** storm days with **PT1** the playtest's Act 3 hour (21 Dec), and **DP6** old towns with DP4 at the 4 Jan fix pass (D74). OJ1 and DP2 are done: from Act 3 Sol takes the town's repairs, and the run is now 15.2–17.4 h on seeds 1983, 7 and 42 (was 31–32 h). Act 4 is 0.3–0.4 h over 123–157 days, 117–148 of them idle; Act 5 0.8–1.0 h with 80–105 idle days; Act 3 2.8–6.9 h, about half on catalogue orders. So DP3, DP5 and DP6 must put back 4–6 hours of real work in Acts 4–5 (`DEPTH.md` §5; Q23 says shorter and honest, never padded). When they do, put `ScriptPlayerTests.MinRunHours` back to 20 and Act 4's cash floor back to $1,500 (both lowered on 2026-12-04, D41). Measure with `TELO_SEEDS=1983,7,42 dotnet test tests/Telo.Sim.Tests --filter ScriptPlayer`: its `INTEREST` lines (DP2, `Act/Interest.cs`) give each act's hours by purpose, quiet and idle days, choices a day and the dullest stretch (FLAG over 15 min). DP1's ties (`Town/Ties.cs`) are there for DP3's restless customers and DP4's NezTel; Sol's comeback faults (`TownRules.SolComeback`) are one example of a fault with a story. Age is counted from the day a step arrives in your world, never by the year. Check new gameplay against `DEPTH.md`'s ten rules. A new project needs a `plan` hint in `projects.json` unless it brings a cable. Name anything new in the trade's words (`GLOSSARY.md`) and give PIP a line for a new word (`PipTips.Words`).
2. The **owner's playtest** (late December), then the fix pass. From WD1: are PIP's word lines one too many during the first install (install, the clock, the step, the lead-in in a row). From QU1: do the strange jobs feel like a break or a chore; does anyone find the party line's giver at their door (PIP says it once); is Father Roe's question clear with E and R. From HO2: poles, cable, terminals; fetching each pole from the van (IDEAS); R at the terminals. From TIME2: the day length (D65), idling at home after bedtime (IDEAS), the walk-off warning (`DayClock.WarnAway`). From IW1/IW2: reading while walking, the Board on its tea chests, the switchboard. From EV1: the evening at the board, and how long Acts 0–2 took (Q14). From SB1/SB2: the frame (is the card enough to know what's next after the three taught connections; the probe sweep; landing Church Lane; red tags). From TREE1/MAP1: does anyone look at the wall and the plan, and can the plan be read from the desk. From the Act 3 hour (PT1): do upgrades and storm mornings feel like the job, and does the quiet line say clearly what you're waiting for. From OJ1: is Sol's card noticed, and do his comeback faults read as funny or unfair.
3. **HO4**, no jobs done at the door. Repairs reuse the install's points; the test set and the hand are HO2's (`World/Verbs/`).
4. **The pace** (engineering backlog, Q14): after OJ1 the run is 15–17 h; re-measure after DP3, DP5 and DP6.
5. **QU2**, the other seven strange jobs, beside HO3 in February: data on QU1's system (`SYSTEMS.md` → Strange jobs). HO3 names Acts 2–5's steps in the trade's words (WD1 did Acts 0–1).

**Recent work, newest first** (details in `docs/archive/SESSION_LOG.md` and `docs/archive/BUILD_PLAN_DONE.md`):
- **2026-12-04, OJ1 and DP2:** from Act 3 the odd jobs go to Sol's counter (a REPAIRS card in his window; now and then his bodge comes back as a fault on a customer's line), quiet days say what you're waiting for, and the interest meter (`Act/Interest.cs`) prints where each act's hours go. The run fell from 31–32 h to 15–17 h: DP3–DP6 fill it back.
- **2026-12-04, dreams (idea session):** `docs/DREAMS.md` (D75): every sleep shows a short night, each act's first night a dream of the age ahead; DR1 ready for 11 Jan; Q24.
- **2026-12-04, the late game (idea session):** the owner asked how the loop feels; a harness over the bot on three seeds showed Acts 3–5 run on payday and odd jobs (`DEPTH.md` §5). The owner chose "keep it running" (D74): OJ1, DP2, DP3 re-keyed to progress, DP5 forward, PT1, DP6; contracts and the founder's desk shaped in `IDEAS.md`; Q23.
- **2026-12-04, DP1, who calls whom:** every household rings a few others on its street (`Town/Ties.cs`, from the seed, never saved); word of mouth runs along them, a line is happier when the people it rings are yours, walkers visit them, and the notebook has a page per street. Fixed on the way: a technician holding tickets nobody could do froze the game in Act 1 (`StaffRules.Waits`).
- Older (ROOM1 furnished rooms, MAP1 the line plan, TREE1 the memory wall, the depth idea session, SB3 the frame's models, SB1 the frame, the frame's idea session, WD1, QU1, jobs from their end, HO2, LOOK2, EV1, IW2, the caller board, IW1, TIME2, the owner's reel and MK1, TIME1, AP1, clean-up B, clean-up A, HO1, LOOK1, EA7, the launch answers, DC2, EA6, EA3): `docs/archive/SESSION_LOG.md`.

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
