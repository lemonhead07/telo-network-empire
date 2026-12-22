---
description: Start a focused dev session using the right role skill (main-game or art-models).
---
Start a **dev session** for TELO following `docs/WORKFLOW.md` and `CLAUDE.md`:

1. Pick the matching skill — **`.agents/skills/main-game/SKILL.md`** for gameplay/sim/scripts (`gameplay` lane) or **`.agents/skills/art-models/SKILL.md`** for models/textures/looks (`geometry` lane) — and stay inside its scope fence.
2. Run `tools/branches.sh start <lane>`, read `tools/board.sh read` and `docs/NEXT_SESSION.md`, claim the task with `tools/board.sh claim <ITEM> <lane> "<title>" --touches "..."`.
3. Task: $ARGUMENTS (if blank, take the next unclaimed item in `docs/BUILD_PLAN.md`).
4. Finish with `tools/branches.sh finish <lane>` and `tools/done.sh <ITEM> <lane>`.
