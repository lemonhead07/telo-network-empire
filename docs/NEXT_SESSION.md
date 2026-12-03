# Next Session — start here

*Left off: 2026-12-03, after SB1 (the switchboard is now a frame: street pairs on one side, numbers on the other). Before it, the frame's idea session (D71, `THE_FRAME.md`), WD1 (the trade's words for Acts 0–1), QU1 (strange jobs), HO2 (verbs you can feel) and LOOK2 on the geometry lane (surfaces). 106 sim tests and `--smoke` pass. Saves are v24. The game is v0.1.0. The owner is **racing to market**: read the standing rule at the top of `CLAUDE.md`.*

## Start here

1. Run `tools/branches.sh start <lane>`. Read the **Launch path** at the top of `docs/BUILD_PLAN.md`, then only your own item. Before changing a system, read its section in `docs/SYSTEMS.md`.
2. Run `tools/check.sh quick` after each change (the game build, about 15 s). Run `tools/check.sh` (build, sim tests, smoke and docs, about 80 s) before committing a rules change.
3. To finish:
   - tick the item, and move its write-up to `docs/archive/BUILD_PLAN_DONE.md`;
   - **replace** "Where things stand" below, without adding a "Newest" section, and put one short entry (about 1 KB) at the top of `docs/archive/SESSION_LOG.md`;
   - commit, then run `tools/branches.sh finish <lane>`, which prints the "Git: what to do" note for the owner.

## Where things stand

**Geometry lane:**
1. **SB3** the frame's models (SB1 has laid the frame out in boxes, `SwitchboardStation.cs`): `docs/THE_FRAME.md` §9, then re-shoot the switchboard press picture for the 4 Jan swap. The frame runs from x −1.56 to +0.86 in its own space (world −2.96 to −0.54 in the room): the corner to the line rack's shelf.
2. **ROOM1** rooms that are lived in (week of 21 Dec), then ROOM2. Keep the switchboard's wall clear: the frame grows to about 2.25 m, from the corner to the line rack. Surfaces are there to use: give new code-built things a surface (`Surfaces.ForColour`, `lp.Instance().MadeOf("…")`), and every new palette colour a line in `game/content/surfaces.json` (the Blender kit warns). QU1's keepsake shelf is under the window (`Quests.cs` `BuildShelf`); its four props are boxes (IDEAS).
3. **RD1**, roads that meet the streets (`docs/TOWNS_AND_ROADS.md`). It moves roads, so it runs the gameplay checks. The streets' new pavements (`TownBuilder.PavementWidth`) stop at junctions by `Street.Covers`; RD1's paved patch where road meets street goes with them.
4. MK2, clips and the trailer. Started: `--clip` (`Dev/Clips.cs`) and `tools/press/make_clip.sh` made the owner's reel. `Dev/PressShots.cs`'s stagings are the clips' opening frames.

**Gameplay lane:**
1. **Next: SB2** growing the frame (`docs/THE_FRAME.md` §6 and §8, D71): landing cables by hand, modules from Sol's, wet pairs, and the jumper whose street end can be on a neighbour's pair (the hurried cross SB1 left out). It brings saves v25 (`THE_FRAME.md` §8, "What SB1 built"). Then **TREE1** the memory wall and **MAP1** the line plan (`docs/THE_WALL.md`, D70), which draws the frame's cables and pairs. TREE1's cork wall goes opposite the desk; QU1's keepsake shelf is under the window (`Quests.cs` `BuildShelf`). Name anything new in the trade's words (`GLOSSARY.md`) and give PIP a line for a new word (`PipTips.Words`).
2. The **owner's playtest** (late December), then the fix pass. From WD1: are PIP's word lines one too many during the first install (install, the clock, the step, the lead-in in a row). From QU1: do the strange jobs feel like a break or a chore; does anyone find the party line's giver at their door (PIP says it once); is Father Roe's question clear with E and R. From HO2: poles, cable, terminals; fetching each pole from the van (IDEAS); R at the terminals. From TIME2: the day length (D65), idling at home after bedtime (IDEAS), the walk-off warning (`DayClock.WarnAway`). From IW1/IW2: reading while walking, the Board on its tea chests, the switchboard. From EV1: the evening at the board, and how long Acts 0–2 took (Q14).
3. **HO4**, no jobs done at the door. Repairs reuse the install's points; the test set and the hand are HO2's (`World/Verbs/`).
4. **The pace** (engineering backlog, Q14): the script player runs 32–36 h on most seeds; fix it on several seeds at once.
5. **QU2**, the other seven strange jobs, beside HO3 in February: data on QU1's system (`SYSTEMS.md` → Strange jobs). HO3 names Acts 2–5's steps in the trade's words (WD1 did Acts 0–1).

**Recent work, newest first** (details in `docs/archive/SESSION_LOG.md` and `docs/archive/BUILD_PLAN_DONE.md`):
- **2026-12-03, SB1, the frame:** the switchboard is a wall frame in boxes: each landed street cable's pairs on 10-pair strips with its colour band (`game/content/cables.json`), numbers on modules of eight, rings and a trough, so jumpers cross. The card in the job clip says the pair (or "?": the tone probe's buzz rises as you near it) and the number; the first three connections glow the pair, then the number. A module may have a dead number (the test set finds it; a spare, or hold E to mend it); R hurries a jumper straight across. No save change.
- **2026-12-02, the frame (idea session):** the owner called the switchboard an abacus (row 3 to port 3, then two faults to the spares). D71, `docs/THE_FRAME.md`, mock-up `docs/img/frame-plan.jpg`: a real wall frame, street pairs on one side and numbers on the other, so jumpers cross; twists that belong to things; clues on the things; landing cables and fitting modules from Sol's; the cutover after launch. Items SB1–SB3 before TREE1; Q18–Q20.
- **2026-12-02, WD1, the trade's words (Acts 0–1):** Eastgate's street cabinet is the Eastgate pillar with a main cable back to town; the second trunk is a second main cable in NezTel's old conduit, asked of their easements office; Wrenfold waits on an easement; the villages have pole terminals; the install clips the lead-in and screws on the main socket. PIP explains each word once, the first time you do something named with it (`PipTips.Words`, `Spot`, fed by `FirstPersonController.Did`); the switchboard's first tip names the frame. Ids unchanged. How to Play's stale lines (leaning in, the bar) fixed.
- **2026-12-01, QU1, strange jobs (Act 0's two):** Mrs. Feeney's phone rings at three when it rains: her message on the machine, her list at her front wall, the insulation tester reads low, the 1977 joint by the churchyard (water and a frog), Father Roe's question (E bless it first: a night lost, the lane's goodwill; R get on with it), a sealed sleeve, a dry test. Gus Pike and Hilde Moss's party line (or the pair across the street): Gus at his door, both bells on the A leg, her bell moved to the B leg on her rug, two new customers a week later. Written up by picking up the notebook (a Strange jobs page, the field note), keepsakes on a shelf under the window. Sim `Town/QuestRules.cs`, data `quests.json`, saves v24; HO2's verbs now take any progress source. Pictures: `docs/img/qu1-quests.jpg`, `--shots=quests`.
- Older (jobs from their end, HO2, LOOK2, EV1, IW2, the caller board, IW1, TIME2, the owner's reel and MK1, TIME1, AP1, clean-up B, clean-up A, HO1, LOOK1, EA7, the launch answers, DC2, EA6, EA3): `docs/archive/SESSION_LOG.md`.

**Useful to know:**
- **Headless autoplay** (`godot --headless --path game -- --autoplay …`, with no photo folder) runs about ten times faster than under `xvfb-run`, so use it for long checks. It ends with `HOLD BARS n` (should be 0) and `AUTOPLAY OK`. `--autoplay-all-projects --autoplay-fast` plays every project in the world and the rest at rules speed; `--autoplay-build=a,b` builds those first. Long sped-up runs sometimes crash Godot (engineering backlog, 2026-12-01): rerun, and note it if it repeats.
- **Frame rates:** the cloud has no graphics card, so frame rates can only be compared Low against Low. The owner judges Medium and High on their own PC.
- **Cloud setup:** the environment's setup script installs .NET 8 and 10, Godot 4.7.1, Blender and xvfb, and pre-builds the project.
  - If `dotnet` or `godot` is missing: `apt-get install -y dotnet-sdk-8.0 libegl1 xvfb`, and Godot from its GitHub release zip.
  - Blender rebuilds a model fine here (the EGL warnings are harmless). Run `godot --headless --path game --import` afterwards, or Godot keeps the old one.
  - In a new container run `godot --headless --path game --import` once before the first `--shot`: the setup script doesn't import LOOK2's textures, and shots without them log ERR_CANT_OPEN and look wrong.
- **Rough edges:** the "Not done" lists from recent work are in the `docs/IDEAS.md` Inbox.
- **Owner questions:** `docs/OWNER_QUESTIONS.md`, each with the default being built on. Sessions don't wait for answers.
- **Master and pull requests:** the owner merges each lane into `master` through its standing PR (`docs/BRANCHES.md`). `tools/branches.sh finish` says whether one is needed and gives its link.
