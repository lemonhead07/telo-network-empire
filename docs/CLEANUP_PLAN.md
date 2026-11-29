# Clean-up plan (CU1–CU6)

*Idea session, 2026-11-29, at the owner's request: "review all files and procedures in the codebase … plan for a comprehensive clean up for safer, faster, more optimised development, so we can keep developing this game with little input". **The owner said "Go" on 2026-11-29, with the defaults (D64). Session A is done: ✅ CU1, ✅ CU2, ✅ CU6. Session B: ✅ CU4 (gameplay lane, 2026-11-29); CU3 (geometry lane, G0 on the launch path) is next. CU5's list was given to the owner (Q9 in `OWNER_QUESTIONS.md`).***

## The short version

The game's code is in good shape. The slowdown is everything around it. The checks are fast and they pass, the rules stay in the sim, and there is no dead code. What slows sessions down, and what keeps needing your input, is this:

- the notes every session reads before it starts (about 180 KB, growing every session);
- 115 MB of model preview pictures;
- 26 old branches;
- a manual CI check that stops at its first step;
- owner questions scattered over several files.

Six items fix that in about two sessions, without touching a game rule.

Under the standing rule this is **not** a rewrite. It does not restructure the game code, rename ids, rewrite git history or add new tests. Those would take weeks before launch and give players nothing they'd see. The six items below are the part that pays back from the very next session.

## What was checked (2026-11-29)

| Area | Found | Verdict |
|---|---|---|
| Build, tests, smoke | Game build 15 s (3 warnings). 93 sim tests in 27 s, 14 s of which is the Act 5 script player. `--smoke` 32 s. All pass. | Fast enough. Keep. |
| Rules stay in the sim | Scanned `game/scripts` for randomness and direct writes to the game state. The only hits are the seeded tree scatter and the test-harness code. | The rule holds. Keep. |
| Dead code | Every type in `src/` and `game/scripts` is used somewhere. | Nothing to delete. |
| Test harness inside the game file | `GameRoot.cs` is 1,657 lines. About 550 of them are the smoke test and the screenshot code, sitting beside the game. Both lanes edit this file, so it is where they clash (`BRANCHES.md` rule 4). | Move (CU4). |
| Start-up reading | `CLAUDE.md` (39 KB) stays in context all session. Then `NEXT_SESSION.md` (54 KB, twelve "Newest" sections going back to 18 Nov) and `BUILD_PLAN.md` (85 KB, much of it done items and November milestones). That is about 45,000 tokens before any work starts, and it grows every session. | Biggest win (CU2). |
| Design docs | 22 files, 530 KB. Some status lines are stale (`NEZ_AND_THE_SPINE.md` says "nothing built", `TECH_TREE.md` says "not built yet"). Some docs were replaced: `SHOP_DAYS.md`'s clock by D63, and `REVIEW.md` dates from 11 Nov. | Index them and archive the replaced ones (CU2). |
| Repo size | `.git` is 143 MB, and 142 MB of that is `docs/img`. The 146 model previews are PNGs: single props are 960×640 at about 570 KB each, contact sheets are 2400 px at 3–5 MB each. Every model rebuild adds another copy to the history for good. The game's own models are only 14 MB. | Shrink them (CU3). |
| CI | `check.yml` runs `dotnet test Telo.slnx` on .NET 8, which can't read `.slnx` files (tried here: error MSB4068). So the manual Check stops at its first step. `release.yml` is fine, because it uses the test project directly. | Fix (CU1). |
| Branches | 29 on GitHub. 21 of them, plus `main`, are fully merged into `master`. 4 hold old work that looks superseded. | List them for deleting (CU5). |
| Procedures | Idea and dev sessions, the two lanes, `tools/branches.sh` and the standing PRs all work. Each session still asks you "idea or dev?" and "which PR?". Open questions sit in `NEXT_SESSION.md`, `TOWNS_AND_ROADS.md` and `LAUNCH.md`. | Fewer questions (CU6). |

## The items

Each item is written to the Definition of Ready (`SESSIONS.md`). None changes a game rule, so the Act 5 script player and saves are untouched. Every item ends with `tools/check.sh` passing.

### CU1. ✅ One check command, and a CI check that runs

- **Goal:** one command tells a session (or you) whether the game is healthy. `tools/check.sh` prints `CHECK OK`, or the first thing that failed.
- **Where:**
  - New `tools/check.sh`, with three modes. `quick`: the game build, with a warning count. The default: build, sim tests and headless `--smoke`, about 80 s. `docs`: the size budgets from CU2.
  - `check.yml` calls it. That fixes the `.slnx` failure.
  - Fix the 3 nullable warnings in `GameRoot.cs`.
  - Update the test project's packages: the old `Microsoft.NET.Test.Sdk` prints a warning on every test run.
  - `CLAUDE.md` "Commands" and `SESSIONS.md` point at the new command.
- **Done when:** `tools/check.sh` prints CHECK OK in a cloud session; the game build has 0 warnings; the Check workflow passes when you run it by hand on GitHub.
- **Not in scope:** running CI on every push (it stays manual, the owner's rule); new tests.

### CU2. ✅ A diet for the notes: start-up reading from ~180 KB to ~53 KB

- **Goal:** a session learns where things stand and what to build next from three short files. The history and design detail stay in the repo, and sessions find them by searching when they need them.
- **Where:**
  - **`CLAUDE.md`, under 15 KB.** It keeps the owner's rules, the layout, commands, testing policy, non-negotiables, the in-world rule and the gotchas.
    - The per-system notes move word for word into a new `docs/SYSTEMS.md`: the 17 KB "Town gameplay" section, the planet, assets and the sim cheatsheet.
    - `SYSTEMS.md` has one heading per system, naming its files, so a session can jump straight to one, for example `grep -n "## The switchboard" docs/SYSTEMS.md`.
    - `CLAUDE.md` gets one line: "before changing a system, read its section in `SYSTEMS.md`".
  - **`NEXT_SESSION.md`, under 8 KB:** where each lane stands, the next item, rough edges, and a pointer to the owner's questions. The twelve "Newest" sections move unchanged to `docs/archive/SESSION_LOG.md`, newest first.
  - **`BUILD_PLAN.md`, under 36 KB:** "Up next", the launch path, the launch items and the backlog. Done items and the M0–M3 milestones move to `docs/archive/BUILD_PLAN_DONE.md`, and plans for after launch to `docs/AFTER_LAUNCH.md`. *(Was "under 30 KB": the sixteen launch items alone are 28 KB, and shortening them would mean rewriting them, which this plan rules out.)*
  - **A new `docs/README.md`:** one line per doc, saying what it is, whether it is live, design or archived, and when to read it. Stale status lines get corrected.
  - **Archiving rule:** a doc moves to `docs/archive/` only if its decisions are in `DECISIONS.md` and no open `BUILD_PLAN` item points at it. Candidates: `REVIEW.md`, `SHOP_DAYS.md`, `EXPANSION_DESIGN.md`, `BUSINESS_PLAN.md`. Docs are moved, never deleted.
  - **Keeping it small:**
    - `SESSIONS.md`'s end-of-session step changes: *replace* the state in `NEXT_SESSION.md` instead of adding to it, and add at most 1 KB to the log.
    - `tools/check.sh docs` warns when a file goes over its budget.
- **Done when:**
  - the three start-up files total about 53 KB (from about 180 KB; the 40 KB aimed for was missed because of the launch items' length, see above). What a session actually reads at the start (the rules, `NEXT_SESSION.md`, the launch path and its own item) is about 25 KB;
  - a script confirms every non-blank line of the old files is still in one of the new files, so nothing was lost in the move;
  - every link still works;
  - `tools/check.sh docs` passes.
- **Not in scope:** rewriting or shortening what the design docs say, or changing any decision.

### CU3. Lighter pictures

- **Goal:** model previews stop adding megabytes to the repo with every pass.
- **Where:**
  - The model scripts in `tools/models/` (`batch.py`, `lineup.py`, `room.py`, `vehicle.van.py`, and wherever the others save previews) write JPEG at quality 85: single props 800 px wide, contact sheets 1600 px.
  - The 146 existing previews are converted once. A dry run here took them from **115 MB to 2.8 MB**.
  - The ~60 picture links in the docs are updated.
- **Done when:** `docs/img` is under 15 MB on disk; `lineup.py` still makes a sheet you can read; no picture link is broken.
- **Not in scope:** rewriting git history to drop the old PNGs. That would break every branch and the open PRs. The clone stays at about 140 MB, but it stops growing.

### CU4. ✅ Test harness out of the game file

- **Goal:** `GameRoot.cs` holds the game. The smoke test and screenshot code live in `game/scripts/Dev/`, still as parts of the same class. The file both lanes edit shrinks by a third.
- **Where:**
  - `RunSmoke`, `QuickCustomers` and `TakeScreenshot` (with its people, Millbrook and Farland shots) move from `GameRoot.cs` to `Dev/Smoke.cs` and `Dev/Shots.cs`.
  - `Autoplay.cs`, `DevStart.cs`, `ProjectShots.cs`, `SettingsShots.cs` and `LookShots.cs` move into `Dev/`. Git keeps their history.
  - These are pure moves: not one line of logic changes.
- **Done when:** `GameRoot.cs` is about 1,100 lines; `--smoke` prints the same lines as today's log (compared line by line); one `--shot` matches today's.
- **Not in scope:** splitting up the game logic in `GameRoot.cs`. That is worth doing, but after launch.
- **When:** now. Both lanes are level with `master` and nothing is in flight, so the move clashes with nobody. MK1 will add one line to the screenshot code, and it picks up the moved file when it runs `branches.sh start`.

### CU5. Tidy the branches

- **Goal:** `branches.sh` shows only work that matters.
- **Where:** a list for you in the session's end note:
  - **The 22 fully merged branches** (the 21 plus `main`). They are safe to delete, because all their work is in `master`.
  - **The 4 with old work**, each checked against `master` first:
    - `claude/eager-noether-d2g6ag`: the EA1 economy pass, since built in master;
    - `claude/zen-keller-e0i2s3`: bookings, since built as `BookingRules`;
    - `claude/design-system-extraction-41odl2`: seven Godot id files;
    - `claude/world-building-system-fmjwd3`: ported in HO1.
  - Sessions never delete branches themselves (`BRANCHES.md` rule 5). You press delete, or say "delete them".
- **Done when:** after your OK, GitHub holds `master`, the two lanes and the session branches still in use.

### CU6. ✅ Less waiting on the owner

- **Goal:** sessions never stop to wait for an answer, and you answer when it suits you.
- **Where:**
  - A new `docs/OWNER_QUESTIONS.md` holds every open question in one place (today they are in `NEXT_SESSION.md`, `TOWNS_AND_ROADS.md` and `LAUNCH.md`). Each question has the default Claude builds on and the date that default becomes final. `NEXT_SESSION.md`'s "Ask the owner" points there.
  - `branches.sh finish` prints the "Git: what to do" note itself (which PR to merge, with its link), so every session ends the same way.
- **Your call (question 2 below):** when you don't say idea or dev, the session takes the next launch-path item in the lane that is furthest behind its date, instead of asking.
- **Done when:** one file holds every open question with its default, and `CLAUDE.md` and `SESSIONS.md` say so.

## Order and cost

Both lanes are level with `master` today, so now is the cheapest time to do this.

| Session | Items | Lane | Size |
|---|---|---|---|
| A | CU1, CU2, CU6 | gameplay (docs and tools) | one session |
| B | CU3, CU4, the CU5 list | CU3 geometry, CU4 gameplay | one session (CU3 could ride along with MK1 instead) |

That is about a day of sessions in all. MK1 (the store pictures, due Fri 11 Dec) starts after session A and still has ten days. No game rule changes, so there is no risk to the playtest or the balance.

**After launch (to go in the IDEAS inbox):** split up the game logic in `GameRoot.cs` by feature; move strings into localisation tables (already in the engineering backlog); trim the git history once no PRs are open.

## Questions for the owner (defaults in brackets)

1. Run the clean-up now, before MK1? [yes: sessions A and B]
2. When you don't say idea or dev, should the session take the next launch-path item instead of asking? [yes]
3. Delete the 22 merged branches, and the 4 old ones once they are checked? [Claude lists them, you delete them]
4. Move replaced design docs to `docs/archive/`? They stay in the repo and can still be searched. [yes]
