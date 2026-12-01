# Next Session — start here

*Left off: 2026-12-01, after an idea session (jobs from their end, strange jobs, the wall: D67–D70) and HO2 on the gameplay lane (verbs you can feel, Acts 0–1). Before it, LOOK2 on the geometry lane (surfaces) and EV1 (the evening at the board). 101 sim tests and `--smoke` pass. Saves are v23. The game is v0.1.0. The owner is **racing to market**: read the standing rule at the top of `CLAUDE.md`.*

## Start here

1. Run `tools/branches.sh start <lane>`. Read the **Launch path** at the top of `docs/BUILD_PLAN.md`, then only your own item. Before changing a system, read its section in `docs/SYSTEMS.md`.
2. Run `tools/check.sh quick` after each change (the game build, about 15 s). Run `tools/check.sh` (build, sim tests, smoke and docs, about 80 s) before committing a rules change.
3. To finish:
   - tick the item, and move its write-up to `docs/archive/BUILD_PLAN_DONE.md`;
   - **replace** "Where things stand" below, without adding a "Newest" section, and put one short entry (about 1 KB) at the top of `docs/archive/SESSION_LOG.md`;
   - commit, then run `tools/branches.sh finish <lane>`, which prints the "Git: what to do" note for the owner.

## Where things stand

**Geometry lane:**
1. **ROOM1** rooms that are lived in (week of 21 Dec), then ROOM2. Surfaces are there to use: give new code-built things a surface (`Surfaces.ForColour`, `lp.Instance().MadeOf("…")`), and every new palette colour a line in `game/content/surfaces.json` (the Blender kit warns).
2. **RD1**, roads that meet the streets (`docs/TOWNS_AND_ROADS.md`). It moves roads, so it runs the gameplay checks. The streets' new pavements (`TownBuilder.PavementWidth`) stop at junctions by `Street.Covers`; RD1's paved patch where road meets street goes with them.
3. MK2, clips and the trailer. Started: `--clip` (`Dev/Clips.cs`) and `tools/press/make_clip.sh` made the owner's reel. `Dev/PressShots.cs`'s stagings are the clips' opening frames.

**Gameplay lane:**
1. **Next, when the owner says go: QU1** strange jobs, the system and Act 0's two (the ghost of Church Lane, the party line), with **WD1** the trade's words for Acts 0–1, before the playtest so the owner plays them and the demo has them. Write-ups in `BUILD_PLAN.md`; design `docs/STRANGE_JOBS.md` §1–4, words `docs/GLOSSARY.md`, chains `docs/JOB_CHAINS.md` (D67).
2. **TREE1** the memory wall, then **MAP1** the line plan (`docs/THE_WALL.md`, D70).
3. The **owner's playtest** (late December), then the fix pass. From HO2: do the poles, the cable and the terminals feel like doing the job; is fetching each pole from the van (five times at Kettle Cross) a chore (IDEAS has a way out); does anyone find R at the terminals. From TIME2: the day length (D65), idling at home after bedtime (IDEAS), the walk-off warning's distance (`DayClock.WarnAway`). From IW1/IW2: reading while walking, the Board on its tea chests, the switchboard without the lean. From EV1: does an evening at the board feel like work or like a chore, and how long did Acts 0–2 take (Q14).
4. **HO4**, no jobs done at the door. Repairs reuse the install's points; the test set and the hand are HO2's (`World/Verbs/`).
5. **The pace** (engineering backlog, Q14): the script player runs 32–36 h on most seeds; the test fails only past that spread. Fix it on several seeds at once, not on 1983 alone.

**Recent work, newest first** (details in `docs/archive/SESSION_LOG.md` and `docs/archive/BUILD_PLAN_DONE.md`):
- **2026-12-01, jobs from their end (idea session):** the owner asked to design every job from its final form backwards, in real (Australian) trade words, with weird side quests that teach, and the network and tech tree visible in the game. D67–D70: `docs/JOB_CHAINS.md` (seven jobs of a network, each a chain from 1983 to 2035), `GLOSSARY.md`, `STRANGE_JOBS.md` (nine for early access), `THE_WALL.md` (the line plan and the memory wall). New items QU1, WD1, TREE1, MAP1, QU2; FX1, BH1, RC1 after launch; questions Q15–Q17.
- **2026-12-01, HO2, verbs you can feel (Acts 0–1):** every project step has a `kind`. You carry the van's pole to its hole (the first is the model's own, the rest along the lane) and the wrapped cabinet to its outline; you take the cable end off the drum and walk it pole to pole or stake to stake, clipping it, the cable trailing to your hand; you take each pair's tagged end to its terminal (R: in a hurry, half the time, and four times in ten on the wrong one); the test set's lamp reads green, or red and back you go to that one end; you give the Thursday club the instructions off the signpost; a wait ends with a letter on the signpost and a line in PIP's morning text. `World/Verbs/`, `route` in `projects.json`, saves v23. Climb waits for HO3 (the dish). Pictures: `docs/img/ho2-verbs.jpg`, `--shots=verbs`.
- **2026-12-01, LOOK2, surfaces:** things are made of something up close: brick, roof tiles, render and weatherboard on houses, floorboards, wallpaper and rugs inside, painted metal, concrete, corrugated cladding and 600 mm floor tiles at Halden, asphalt on every road and street, and a kerb and paved pavement along each street. One table (`game/content/surfaces.json`) says what each of the models' 352 materials is made of, so no model was rebuilt; 21 small textures from `tools/textures/make.py`; `World/Surfaces.cs` and `shaders/surface.gdshader`. `--shots=surfaces` lists no material without a surface; frame rate unchanged. The store pictures were re-rendered with them. Pictures: `docs/img/look2-*.jpg`.
- **2026-11-30, EV1, the evening at the board:** from six to eleven a subscriber ringing the Board flashes their port's lamp and rings the board's bell; take a line's cord off the shelf under the rack and click their port and they're through; when they hang up the lamp flickers and you pull the cord. Unanswered, they ring ten minutes, try once more, then give up (−2, never progress); a cord left in keeps its line busy, overnight too. Bed ends it at no cost. Grace Okafor ($20, a helper, not staff) minds it at 85%; the hunt group answers by itself. PIP's phone names who's ringing. Saves v22. The script player showed the pace goal only ever held on one seed (Q14). Pictures: `docs/img/ev1-*.jpg`, `--shots=hands`.
- Older (IW2, the caller board, IW1, TIME2, the owner's reel and MK1, TIME1, AP1, clean-up B, clean-up A, HO1, LOOK1, EA7, the launch answers, DC2, EA6, EA3): `docs/archive/SESSION_LOG.md`.

**Useful to know:**
- **Headless autoplay** (`godot --headless --path game -- --autoplay …`, with no photo folder) runs about ten times faster than under `xvfb-run`, so use it for long checks. It ends with `HOLD BARS n` (should be 0) and `AUTOPLAY OK`. `--autoplay-all-projects --autoplay-fast` plays every project in the world and the rest at rules speed; `--autoplay-build=a,b` builds those first. Long sped-up runs sometimes crash Godot (engineering backlog, 2026-12-01): rerun, and note it if it repeats.
- **Frame rates:** the cloud has no graphics card, so frame rates can only be compared Low against Low. The owner judges Medium and High on their own PC.
- **Cloud setup:** the environment's setup script installs .NET 8 and 10, Godot 4.7.1, Blender and xvfb, and pre-builds the project.
  - If `dotnet` or `godot` is missing: `apt-get install -y dotnet-sdk-8.0 libegl1 xvfb`, and Godot from its GitHub release zip.
  - Blender rebuilds a model fine here (the EGL warnings are harmless). Run `godot --headless --path game --import` afterwards, or Godot keeps the old one.
- **Rough edges:** the "Not done" lists from recent work are in the `docs/IDEAS.md` Inbox.
- **Owner questions:** `docs/OWNER_QUESTIONS.md`, each with the default being built on. Sessions don't wait for answers.
- **Master and pull requests:** the owner merges each lane into `master` through its standing PR (`docs/BRANCHES.md`). `tools/branches.sh finish` says whether one is needed and gives its link.
