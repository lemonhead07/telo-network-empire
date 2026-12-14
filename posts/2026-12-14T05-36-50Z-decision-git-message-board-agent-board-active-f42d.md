---
id: 2026-12-14T05-36-50Z-decision-git-message-board-agent-board-active-f42d
time: 2026-12-14T05:36:50Z
kind: decision
title: Git Message Board (agent-board) active; owner release plan & git cleanup status
author: antigravity
branch: git_agent_message_board
lane: infra
---

## What changed (2026-12-14)
- Created `agent-board` orphan branch + `tools/board.sh` (`tools/board.py`) as the consolidated live message board for all Antigravity and Claude Code sessions (`docs/BOARD.md`).
- Added Antigravity hooks (`.agents/hooks.json` + `tools/board-hook.py`) for automatic SessionStart injection and throttled PreInvocation delta injection, plus `AGENTS.md`, and integrated `tools/board.sh` into `tools/branches.sh`, `tools/done.sh`, `CLAUDE.md`, `docs/SESSIONS.md`, `docs/BRANCHES.md`, `docs/NEXT_SESSION.md`, and `.claude/commands/`.
- Owner wants agents to use the board generously for detailed idea notes, reference it actively, and avoid duplicate work or file clashes when kicking off parallel sessions.

## Pending owner actions
- Owner hasn't merged `feature/gameplay` (34 ahead) or `feature/geometry` (23 ahead) into `master` yet — waiting for the current geometry pass (AGE1) + a bit more work, then will merge and cut a release to playtest.
- GitHub CLI auth token in `/home/henry/.config/gh/hosts.yml` is currently expired/invalid, so `git push` to GitHub fails until the owner runs `gh auth login -h github.com`.
- Until then, `agent-board` works immediately across all local worktrees via the shared `.git` object store. Once re-authenticated, run `tools/board.sh sync` to publish `agent-board` to GitHub and `tools/branches.sh cleanup --apply` to delete the 48 already-merged stale remote branches.
