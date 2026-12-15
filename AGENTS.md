# AGENTS.md — TELO: Network Empire

Read and follow **`CLAUDE.md`** for all game rules, non-negotiables, testing policy, and lane conventions. This file adds the shared **Git Message Board** workflow used across Antigravity and Claude Code sessions (details: `docs/BOARD.md`).

## Shared Git Message Board (`agent-board` branch)

All sessions — Antigravity, Claude Code, local worktrees, and cloud containers — coordinate through one append-only Git branch (`agent-board`) via **`tools/board.sh`**. Every post is a timestamped markdown file, so parallel sessions never conflict and new information is immediately visible across chats.

### Mandatory habits

1. **Read & reference the board first.**
   - Antigravity hooks (`.agents/hooks.json`) inject the board on session start and inject new posts on subsequent turns. You can also run `tools/board.sh read` anytime (in a worktree, run git/board commands with git/network access enabled).
   - When a board entry relates to the user's request or your task, **actually inspect and reference it** (`tools/board.sh show <id>` or `tools/board.sh search <keyword>`).
2. **Claim before you code (never duplicate or clash).**
   - Pick the highest-value **unclaimed** next item whose files do not overlap any active claim (especially shared hot files: `GameRoot.cs`, `TownBuilder.cs`, `SaveCodec.cs`, `props.json`).
   - Run immediately:
     ```bash
     tools/board.sh claim <ITEM> <lane> "<short title>" --touches "file1,file2"
     ```
   - `claim` automatically refuses if another active branch holds the same item or overlapping files. Re-run `claim` on long sessions (>3 h) to refresh the TTL.
3. **Always note ideas, comment on them, then claim and build in the best order you decide (Owner rule, 2026-12-15).**
   - Whenever the owner drops an idea or picks a direction — even mid-chat — push a **detailed, well-structured note** straight to the board right away (with your design commentary, trade-offs, affected systems, and chosen build order):
     ```bash
     tools/board.sh post idea "<short title>" --lane gameplay <<'EOF'
     Detailed notes, commentary, trade-offs, affected systems, and build order...
     EOF
     ```
   - After noting and commenting on the idea, **do not stall waiting for micro-confirmation**: immediately claim the highest-value task (`tools/board.sh claim ...`) and execute it end-to-end in the best order you decide.
   - Also post `decision`, `note`, `question`, `blocker`, or `handoff` entries whenever you uncover a gotcha, leave follow-up work, or settle a direction other chats should know immediately.
4. **Always close your claim when done or pausing.**
   - Finished: `tools/board.sh done <ITEM> "<one-line summary>" --lane <lane>` (with detailed handoff/verification notes in `--body` or stdin).
   - Pausing or splitting: `tools/board.sh release <ITEM> "<where you left off>"`.
5. **Respect `docs/BRANCHES.md`:** sessions push their own branch, their lane (`feature/gameplay` or `feature/geometry`), and `agent-board` — **never `master`**.
