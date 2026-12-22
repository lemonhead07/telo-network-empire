# AGENTS.md — TELO: Network Empire

Follow **`CLAUDE.md`** for universal rules, then load **one** focused role skill from `.agents/skills/` to avoid context rot:
- `main-game` — sim rules, Godot scripts, gameplay JSON, tests (`feature/gameplay`)
- `art-models` — Blender models, textures, shaders, props/surfaces (`feature/geometry`)
- `media-launch` — audio overrides, press kit/clips, Steam/Ko-fi (`docs/LAUNCH.md`)
- `design-plan` — docs-only idea sessions & planning (`docs/` + `agent-board` only)

Full branch, board, and session-finish workflow: **`docs/WORKFLOW.md`**.

## Shared Git Message Board (`agent-board` via `tools/board.sh`)

All Antigravity, Claude Code, local, and cloud sessions share `agent-board` (auto-injected by `.agents/hooks.json` in Antigravity).

1. **Read & reference first:** check active claims and related posts (`tools/board.sh show <id>` / `search <keyword>`).
2. **Claim before editing:** pick an unclaimed, non-overlapping task and run:
   ```bash
   tools/board.sh claim <ITEM> <lane> "<short title>" --touches "file1,file2"
   ```
   Refresh `claim` on sessions >3 h.
3. **Note owner ideas, comment, then build (2026-12-15):** whenever the owner drops an idea or direction, post a detailed note (`tools/board.sh post idea|decision "<title>" --lane <lane>`) with design commentary, trade-offs, and build order — then **immediately claim and execute** the best unclaimed next task without stalling.
4. **Close every claim:** `tools/board.sh done <ITEM> "<summary>" --lane <lane>` (or `release` if pausing/splitting).
5. **Never push `master`:** push only your session branch, your lane (`feature/gameplay` or `feature/geometry`), and `agent-board`.
