# Next Session — start here

*Left off: 2026-11-30, after IW2 on the gameplay lane (the switchboard by eye and hand). Before it, the caller-board idea session (D66) and IW1 (paper in your hands). 96 sim tests and `--smoke` pass. Saves are v21. The game is v0.1.0. The owner is **racing to market**: read the standing rule at the top of `CLAUDE.md`.*

## Start here

1. Run `tools/branches.sh start <lane>`. Read the **Launch path** at the top of `docs/BUILD_PLAN.md`, then only your own item. Before changing a system, read its section in `docs/SYSTEMS.md`.
2. Run `tools/check.sh quick` after each change (the game build, about 15 s). Run `tools/check.sh` (build, sim tests, smoke and docs, about 80 s) before committing a rules change.
3. To finish:
   - tick the item, and move its write-up to `docs/archive/BUILD_PLAN_DONE.md`;
   - **replace** "Where things stand" below, without adding a "Newest" section, and put one short entry (about 1 KB) at the top of `docs/archive/SESSION_LOG.md`;
   - commit, then run `tools/branches.sh finish <lane>`, which prints the "Git: what to do" note for the owner.

## Where things stand

**Geometry lane:**
1. **LOOK2**, surfaces (week of 14 Dec). Then re-run `tools/press/make.sh` and offer the owner the new pictures: Steam lets them be swapped once the page is live.
2. ROOM1 and ROOM2.
3. **RD1**, roads that meet the streets (`docs/TOWNS_AND_ROADS.md`). It moves roads, so it runs the gameplay checks.
4. MK2, clips and the trailer, after IW1. Started: `--clip` (`Dev/Clips.cs`) and `tools/press/make_clip.sh` made the owner's reel. `Dev/PressShots.cs`'s stagings (the switchboard mid-patch, an install, Main Street's busiest moment, the half-built pole line) are the clips' opening frames.

**Gameplay lane:**
1. **EV1**, the evening at the board: callers lamp up and you put them through with a line's cord, then Grace minds it, then the hunt group (the owner's idea and choice, D66). It reuses IW2's hand (`SwitchboardStation.Aim`/`Press`, things kept in your hand). Ready to build: its write-up in `BUILD_PLAN.md` has the groundwork (where the evening is worked out today, how hires and the bot's "what next" work, saves v22) and the bedtime default.
2. **HO2**, verbs you can feel, Acts 0–1. Build its kit-in-hands on the one-thing-in-your-hands rule (`Cargo.MakeRoom`, `HeldPaper`, `SwitchboardStation.MakeRoom`).
3. The **owner's playtest** (late December). From TIME2: the day length (D65), idling at home after bedtime (IDEAS), the walk-off warning's distance (`DayClock.WarnAway`). From IW1/IW2: reading while walking, the Board on its tea chests on the owner's screen, the switchboard without the lean.

**Recent work, newest first** (details in `docs/archive/SESSION_LOG.md` and `docs/archive/BUILD_PLAN_DONE.md`):
- **2026-11-30, IW2, the switchboard by eye and hand:** no lean, no free mouse. Stand at the board and look at a spot: it glows faintly and the phone says what E does there. What you take (probe, test set, a jumper's end) stays in your hand as you step back; a half-run jumper stretches after you; walk off and it goes back on the shelf. Nothing leans in any more. Pictures: `--shots=hands`.
- **2026-11-30, the caller board (idea session):** the owner found the switchboard's lean out of place and asked for calls connected by hand. D66: IW2 before launch, then EV1, the evening at the board (by hand, then Grace Okafor, then the hunt group). Options A/B/C in `IDEAS.md` → Shaped; the owner chose B.
- **2026-11-30, IW1, screens under the crosshair, paper in your hands:** E picks up the notebook, PIP's Almanac and the early-access card and you read them in your hands while you walk (wheel turns pages, number keys choose, G puts it down: back on the desk if you're beside it). The Board's terminal is worked where it stands (look at a line and click, or type its number); it now stands on two tea chests so its 40 big columns read from standing. The title letter is read standing in the room. No text under the crosshair: what you look at glows faintly and PIP's phone's top line says what it is and what E does; the HUD is the crosshair dot and a hold ring. `tools/inworld-check.sh` guards the rule. Only the switchboard still leans in (IW2). Pictures: `docs/img/iw1-*.jpg`, `--shots=hands`.
- **2026-11-30, TIME2, the day runs on the timesheet (in the world):** holding E stops the clock and one-hold jobs pass their minutes when done (`Simulation.Worked`, shared with the bot). A code-built wall clock above the calendar blurs its minute hand while the clock races at home. PIP's phone warns as you walk off a job half done, says when it's called off, names the day's planned jobs in the morning, and says when they're done; the bed names the next thing. Settings' day length paces the clock (D65). `--shots=day`; `--autoplay` logs `JOB CLOCK`/`WORK CLOCK` and plays `--autoplay-until=planned`. The first hour plays with 0 assists; over three or four days every job and hold covered its planned minutes, but walking spots past the first hour still need assists, and the bot hands a planned install to Jory (both in IDEAS).
- **2026-11-29, the owner's reel (MK2 started):** `--clip=<id>` (`game/scripts/Dev/Clips.cs`) plays a clip from the player's eye; `tools/press/make_clip.sh` records clips with Godot's Movie Maker and joins them. Seven clips, one per age, in `tools/press/clips.json`. Rendering is slow here (about 25 s a second of video, two clips at once; three ran out of memory).
- **2026-11-29, MK1, the store pictures:** `tools/press/make.sh` renders the shots listed in `tools/press/shots.json` from the real game (`--shots=press`, `Dev/PressShots.cs`) with nothing on screen but the world, then `tools/press/compose.py` cuts Steam's capsules with the name lettered on and a contact sheet: all in `docs/marketing/press/`, about 15 minutes. 11 screenshots, 7 capsules (the pole line left out until its wire meets the pole tops). Waiting on the owner's pick (Q12) for the store page, due Fri 11 Dec. Which file goes in which Steamworks slot: `docs/marketing/STEAM_PAGE.md` → Pictures.
- **2026-11-29, TIME1, the day runs on the timesheet (rules):** `Town/DayClock.cs` and `GameState.OnJob` (v21). On a job the clock follows the steps. Walk off and it runs faster; past the settlement's edge the job is called off (the missed booking's cost, the work kept). Between planned jobs it runs at 3 a second, nothing on at 2 (owner question Q11: the plan said 1), and at home 4× that. The planner plans two jobs a day. The tip is now for a booked job with no bodges. Measured travel applied. The script player counts real seconds, plans before bed and waits at home. Hours to Act 6: before 29.1 (0.8 / 4.0 / 4.6 / **8.2** / 6.0 / 5.5); **now 29.4 (1.2 / 5.2 / 3.9 / 7.3 / 5.6 / 6.2)**, every act under 8. The game calls `Sim.Live` each frame.
- **2026-11-29, AP1, the bot walks like a person:** a walk map (`World/WalkMap.cs`) asks the world where a body can stand, so the bot goes out of doors, between houses and into the data centre with no hand-written routes (`DataCentre.Route` is gone). The first hour and every Halden room: 0 assists. Pictures: `docs/img/walkmap-*.jpg`, `--shots=walkmap`. `--measure-travel` measured real trips: walks 1.00, drives 1.06 (applied in TIME1). Script player hours to Act 6: today 26.4 (0.8 / 4.6 / 3.9 / 7.5 / 4.9 / 4.7); with the measured travel 29.1 (0.8 / 4.0 / 4.6 / **8.2** / 6.0 / 5.5).
- **2026-11-29, clean-up B:** CU3, model previews are JPEG (800 px; sheets 1600 px): `docs/img` 127 → 14 MB, and rebuilds stop adding megabytes to git. CU4, the smoke test, the screenshots, `--autoplay` and `--from` moved to `game/scripts/Dev/` (still parts of `GameRoot`; `docs/SYSTEMS.md` → "Developer tools"). `GameRoot.cs` is 1,111 lines, down from 1,657. Pure moves: the `--smoke` log is identical.
- Older (clean-up A, HO1, LOOK1, EA7, the launch answers, DC2, EA6, EA3): `docs/archive/SESSION_LOG.md`.

**Useful to know:**
- **Headless autoplay** (`godot --headless --path game -- --autoplay …`, with no photo folder) runs about ten times faster than under `xvfb-run`, so use it for long checks. It ends with `HOLD BARS n` (should be 0) and `AUTOPLAY OK`.
- **Frame rates:** the cloud has no graphics card, so frame rates can only be compared Low against Low. The owner judges Medium and High on their own PC.
- **Cloud setup:** the environment's setup script installs .NET 8 and 10, Godot 4.7.1, Blender and xvfb, and pre-builds the project.
  - If `dotnet` or `godot` is missing: `apt-get install -y dotnet-sdk-8.0 libegl1 xvfb`, and Godot from its GitHub release zip.
  - Blender rebuilds a model fine here (the EGL warnings are harmless). Run `godot --headless --path game --import` afterwards, or Godot keeps the old one.
- **Rough edges:** the "Not done" lists from recent work are in the `docs/IDEAS.md` Inbox.
- **Owner questions:** `docs/OWNER_QUESTIONS.md`, each with the default being built on. Sessions don't wait for answers.
- **Master and pull requests:** the owner merges each lane into `master` through its standing PR (`docs/BRANCHES.md`). `tools/branches.sh finish` says whether one is needed and gives its link.
