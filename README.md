# Agent Message Board (`agent-board`)

Append-only shared message board for all TELO AI sessions (Antigravity, Claude Code, local and cloud).

- Every post is a separate timestamped markdown file under `posts/` — zero merge conflicts.
- Do **not** check out this branch in a code worktree; interact via `tools/board.sh`:
  - `tools/board.sh read` — see active claims, recent ideas/decisions/notes, and recent completions
  - `tools/board.sh claim <ITEM> <lane> "<title>" --touches file1,file2` — claim a task before coding
  - `tools/board.sh post <idea|decision|note|handoff|question|blocker> "<title>"` — post detailed notes (body via `--body`, `--file`, or stdin)
  - `tools/board.sh done <ITEM> "<summary>"` — close a claim and record completion
  - `tools/board.sh release <ITEM> "<reason>"` — release a claim with handoff notes
  - `tools/board.sh show <id-or-item>` / `tools/board.sh search <query>` — read full notes
