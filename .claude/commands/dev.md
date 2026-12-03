---
description: Start a focused dev session on one build-plan item.
---
This is a **dev session** for TELO. Follow `docs/SESSIONS.md` → "Dev session" and `CLAUDE.md`.

1. Read `docs/NEXT_SESSION.md`. Name the lane (gameplay or geometry) and run `tools/branches.sh start <lane>`: it merges master and the lane in and lists stranded work on other branches. If your item is already done on one of them, merge that instead of rebuilding it.
2. Take the item named here, or else the next item for the lane on the launch path at the top of `docs/BUILD_PLAN.md` (no lane named: the one whose next item is due sooner). Before changing a system, read its section in `docs/SYSTEMS.md`: $ARGUMENTS
3. Know the bar before you build: `docs/POLISH.md` §1 (it looks finished; doing something is doing something), `docs/DEPTH.md` §1 for gameplay (name the rule R1–R10 the item serves and the one it risks), nothing floats (`docs/IN_WORLD.md`), and the trade's words (`docs/GLOSSARY.md`, a PIP line for each new one). State it in one line: "This session: X. Done when: Y. Serves: R?." Then start; don't wait for approval.
4. Scope fence: anything not needed for this item goes as one line into `docs/IDEAS.md` Inbox (bugs: BUILD_PLAN engineering backlog). Then carry on.
5. For tech tree work, read only the needed parts of `docs/TECH_TREE.md`: §1–§2, then grep the node ids you're touching.
6. `tools/check.sh quick` after each step, screenshot anything visual, `tools/check.sh` (tests, smoke, docs) only before committing sim-rule changes. A question only the owner can answer goes in `docs/OWNER_QUESTIONS.md` with your default; build on the default, don't wait.
7. Finish: tick the launch path and move the item's write-up to `docs/archive/BUILD_PLAN_DONE.md`; replace "Where things stand" in `NEXT_SESSION.md` and add a short entry at the top of `docs/archive/SESSION_LOG.md`, with its **Bar:** line (`docs/SESSIONS.md` step 6); update `docs/SYSTEMS.md` if a system changed; commit, then `tools/branches.sh finish <lane>` (pushes your branch and the lane, never master, and prints the "Git: what to do" note); then `tools/done.sh <item> <lane>` and fix whatever it lists until it prints `DONE OK`. If the item didn't fit, stop at a playable point, split the remainder into new "Up next" items, and end with `tools/done.sh <item> <lane> part`.
