# Next Session — start here

*Left off: 2026-11-29, after clean-up session B (CU4 on the gameplay lane, CU3 on the geometry lane). The clean-up plan is finished, bar the owner deleting old branches (Q9). No game rule changed. 93 sim tests and `--smoke` pass. Saves are v20. The game is v0.1.0. The owner is **racing to market**: read the standing rule at the top of `CLAUDE.md`.*

## Start here

1. Run `tools/branches.sh start <lane>`. Read the **Launch path** at the top of `docs/BUILD_PLAN.md`, then only your own item. Before changing a system, read its section in `docs/SYSTEMS.md`.
2. Run `tools/check.sh quick` after each change (the game build, about 15 s). Run `tools/check.sh` (build, sim tests, smoke and docs, about 80 s) before committing a rules change.
3. To finish:
   - tick the item, and move its write-up to `docs/archive/BUILD_PLAN_DONE.md`;
   - **replace** "Where things stand" below, without adding a "Newest" section, and put one short entry (about 1 KB) at the top of `docs/archive/SESSION_LOG.md`;
   - commit, then run `tools/branches.sh finish <lane>`, which prints the "Git: what to do" note for the owner.

## Where things stand

**Geometry lane:**
1. **MK1**, the store pictures, due with the Steam page on **Fri 11 Dec**. `--shots=look` (`game/scripts/Dev/LookShots.cs`) is a good starting point for `--shots=press`: it already sets the hour, stands on real ground and finds a hill with a view.
2. LOOK2, ROOM1 and ROOM2.
3. **RD1**, roads that meet the streets (`docs/TOWNS_AND_ROADS.md`). It moves roads, so it runs the gameplay checks.

**Gameplay lane:**
1. **AP1**, the bot walks like a person. It gets a walk map instead of the van's road map, then the sim's travel times are measured from real routes, so the hours estimate is honest. Expect Act 3 to go past its 8-hour limit: it is 7.5 real hours today.
2. **TIME1** and **TIME2**, the day runs on the timesheet (D63). Work points already keep each step's minutes, so the clock can follow them.
3. **IW1**, screens under the crosshair and paper in your hands. Its hold "ring round the crosshair" is now only for the Yard, the ferry, the ladder and jobs at a door.
4. The **owner's playtest**.
5. **HO2**, verbs you can feel.

**Recent work, newest first** (details in `docs/archive/SESSION_LOG.md` and `docs/archive/BUILD_PLAN_DONE.md`):
- **2026-11-29, clean-up B:** CU3, model previews are JPEG (800 px; sheets 1600 px): `docs/img` 127 → 14 MB, and rebuilds stop adding megabytes to git. CU4, the smoke test, the screenshots, `--autoplay` and `--from` moved to `game/scripts/Dev/` (still parts of `GameRoot`; `docs/SYSTEMS.md` → "Developer tools"). `GameRoot.cs` is 1,111 lines, down from 1,657. Pure moves: the `--smoke` log is identical. CU4 went into both lanes, so MK1 adds `--shots=press` to the moved `Dev/Shots.cs`, not the old place.
- **2026-11-29, clean-up A:**
  - `tools/check.sh` replaces three commands, and the manual CI check runs again;
  - the game build has no warnings, and new warnings fail the check;
  - the notes are split into `CLAUDE.md` (rules), `docs/SYSTEMS.md` (how each system works), `docs/AFTER_LAUNCH.md` and `docs/archive/`;
  - every doc is listed in `docs/README.md`, every open question in `docs/OWNER_QUESTIONS.md`.
- **2026-11-26:**
  - HO1, no more progress bars (work points, `docs/WORK_POINTS.md`);
  - LOOK1, light and land (the ground shader, `--shots=look`, `--graphics=`);
  - EA7, the sound pass (`tools/soundreel.sh`);
  - the owner's launch answers, D59–D63 (price, Ko-fi, Australia, alpha, the timesheet).
- **2026-11-25:**
  - DC2 and a minimal DC9: the data centre grows, and the early-access card;
  - EA6, the front door: title, saves, settings and release builds.
- **2026-11-24:** EA3, the far towns and the ferry.

**Useful to know:**
- **Headless autoplay** (`godot --headless --path game -- --autoplay …`, with no photo folder) runs about ten times faster than under `xvfb-run`, so use it for long checks. It ends with `HOLD BARS n` (should be 0) and `AUTOPLAY OK`.
- **Frame rates:** the cloud has no graphics card, so frame rates can only be compared Low against Low. The owner judges Medium and High on their own PC.
- **Cloud setup:** the environment's setup script installs .NET 8 and 10, Godot 4.7.1, Blender and xvfb, and pre-builds the project.
  - If `dotnet` or `godot` is missing: `apt-get install -y dotnet-sdk-8.0 libegl1 xvfb`, and Godot from its GitHub release zip.
  - Blender rebuilds a model fine here (the EGL warnings are harmless). Run `godot --headless --path game --import` afterwards, or Godot keeps the old one.
- **Rough edges:** the "Not done" lists from recent work are in the `docs/IDEAS.md` Inbox.
- **Owner questions:** `docs/OWNER_QUESTIONS.md`, each with the default being built on. Sessions don't wait for answers.
- **Master and pull requests:** the owner merges each lane into `master` through its standing PR (`docs/BRANCHES.md`). `tools/branches.sh finish` says whether one is needed and gives its link.
