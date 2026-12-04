# Next Session — start here

*Left off: 2026-12-03, after MAP1 (the line plan over the desk), TREE1 (the memory wall), the depth idea session (D72, D73, `DEPTH.md`) and SB1–SB3 (the switchboard is a frame that grows). 112 sim tests and `--smoke` pass. Saves are v25. The game is v0.1.0. The owner is **racing to market**: read the standing rule at the top of `CLAUDE.md`.*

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
1. **Next: ROOM1** rooms that are lived in (now; we're two weeks ahead), then ROOM2 (14 Dec), then RD1 (21 Dec). Keep the memory wall's (TREE1: the south wall between the bed and the door, room x −1.68 to +0.62, 0.98–2.34 m up), the line plan's (MAP1: over the desk, x 0.7 to 1.9, 1.18–2.02 m up) and the switchboard's wall clear: the frame (now modelled, SB3) grows to about 2.25 m, from the corner to the line rack (x −1.56 to +0.86 in its own space, world −2.96 to −0.54 in the room). Surfaces are there to use: give new code-built things a surface (`Surfaces.ForColour`, `lp.Instance().MadeOf("…")`), and every new palette colour a line in `game/content/surfaces.json` (the Blender kit warns). QU1's keepsake shelf is under the window (`Quests.cs` `BuildShelf`); its four props are boxes (IDEAS).
2. **RD1**, roads that meet the streets (`docs/TOWNS_AND_ROADS.md`). It moves roads, so it runs the gameplay checks. The streets' new pavements (`TownBuilder.PavementWidth`) stop at junctions by `Street.Covers`; RD1's paved patch where road meets street goes with them.
3. **DR1**, the night and dreams (`docs/DREAMS.md`, D74): the spare week of 11 Jan, before MK2. It adds a save field, so it runs the gameplay checks.
4. MK2, clips and the trailer. Started: `--clip` (`Dev/Clips.cs`) and `tools/press/make_clip.sh` made the owner's reel. `Dev/PressShots.cs`'s stagings are the clips' opening frames.

**Gameplay lane:**
1. **Next: DP1** who calls whom and **DP2** the interest meter (14 Dec), then **DP3** waves and wear (21 Dec, Q22): the depth items, `docs/DEPTH.md` (D72, D73). Check new gameplay against `DEPTH.md`'s ten rules. Ties between households (DP1) could be drawn on the line plan later (IDEAS if wanted). A new project needs a `plan` hint in `projects.json` (where it sits on the line plan) unless it brings a cable; `ContentDb.Validate` says so. Name anything new in the trade's words (`GLOSSARY.md`) and give PIP a line for a new word (`PipTips.Words`).
2. The **owner's playtest** (late December), then the fix pass. From WD1: are PIP's word lines one too many during the first install (install, the clock, the step, the lead-in in a row). From QU1: do the strange jobs feel like a break or a chore; does anyone find the party line's giver at their door (PIP says it once); is Father Roe's question clear with E and R. From HO2: poles, cable, terminals; fetching each pole from the van (IDEAS); R at the terminals. From TIME2: the day length (D65), idling at home after bedtime (IDEAS), the walk-off warning (`DayClock.WarnAway`). From IW1/IW2: reading while walking, the Board on its tea chests, the switchboard. From EV1: the evening at the board, and how long Acts 0–2 took (Q14). From SB1/SB2: the frame (is the card enough to know what's next after the three taught connections; the probe sweep; landing Church Lane; red tags). From TREE1/MAP1: does anyone look at the wall and the plan, and can the plan be read from the desk.
3. **HO4**, no jobs done at the door. Repairs reuse the install's points; the test set and the hand are HO2's (`World/Verbs/`).
4. **The pace** (engineering backlog, Q14): the script player runs 32–36 h on most seeds; fix it on several seeds at once.
5. **QU2**, the other seven strange jobs, beside HO3 in February: data on QU1's system (`SYSTEMS.md` → Strange jobs). HO3 names Acts 2–5's steps in the trade's words (WD1 did Acts 0–1).

**Recent work, newest first** (details in `docs/archive/SESSION_LOG.md` and `docs/archive/BUILD_PLAN_DONE.md`):
- **2026-12-04, dreams (idea session):** `docs/DREAMS.md` (D74): every sleep shows a short night, each act's first night a dream of the age ahead; DR1 ready for 11 Jan; Q23.
- **2026-12-03, MAP1, the line plan:** an A0 sheet over the desk draws your network as built (`Net/NetPlan.cs` lays it out from the game, `World/LinePlan.cs` and `UI/LinePlanView.cs` draw it): every street a row of its homes with their numbers, terminals and lead-ins, the farm's pole line, the pillar, Millbrook's hop, the sea cable, struck-through leased line; ink for yours, pencil for waiting; a red pin on a fault. Look at a mark and PIP's phone says whose line it is and since when. `--shots=plan`.
- **2026-12-03, TREE1, the memory wall:** a cork board on the south wall of your room with every Almanac page and project from 1983 to 2035 as index cards and string (`Tree/TreeView.cs` lays it out, `World/MemoryWall.cs` draws it): ticked in red when done, a red pin when open, one remembered word when ahead, the 2035 column written from the start. PIP's phone says what a card needs and costs; E takes a page's card off the wall to read (and recall). The coat and hat moved right of the door. `--shots=wall`.
- **2026-12-03, depth (idea session):** `docs/DEPTH.md`, ten rules from game design and game theory (D73), and the owner's balance rule (D72: grow at the edge of what's modern); DP1–DP3 ready; the street boxes get the frame too (`THE_FRAME.md` §6.5, Q21).
- Older (SB3 the frame's models, SB1 the frame, the frame's idea session, WD1, QU1, jobs from their end, HO2, LOOK2, EV1, IW2, the caller board, IW1, TIME2, the owner's reel and MK1, TIME1, AP1, clean-up B, clean-up A, HO1, LOOK1, EA7, the launch answers, DC2, EA6, EA3): `docs/archive/SESSION_LOG.md`.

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
