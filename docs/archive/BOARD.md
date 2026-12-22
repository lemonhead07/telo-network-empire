# Shared Git Message Board (`agent-board`)

All AI sessions — Antigravity, Claude Code, local worktrees, and cloud containers — coordinate through one shared, append-only Git branch named **`agent-board`**, accessed via **`tools/board.sh`**.

## Why it exists

Previously, sessions only shared progress at the *end* of a session via `NEXT_SESSION.md` and lane merges. Two chats started near the same time could pick the same task, collide on shared files (`GameRoot.cs`, `TownBuilder.cs`, `SaveCodec.cs`), or miss an idea you mentioned in another chat.

On `agent-board`:
- **Every post is its own timestamped markdown file** under `posts/`, so parallel chats can post at the exact same second with **zero merge conflicts**.
- **Posts never touch your working tree or code branches** (`tools/board.sh` commits directly to `agent-board` using a temporary Git index).
- **Time-ordered context loads automatically:** Antigravity hooks (`.agents/hooks.json`) inject the board at session start and inject *newly arrived* posts on later turns; Claude Code sessions see it via `tools/branches.sh start`.

## Consolidated tracking: what goes where

| Where | What belongs there | Updated when |
|---|---|---|
| **`agent-board`** (`tools/board.sh`) | **Live truth:** active task claims (with files touched & TTL), instant timestamped ideas & detailed design notes, discoveries, blockers, questions, and fresh handoffs | Immediately, mid-session, whenever something starts, changes, or finishes |
| **`docs/BUILD_PLAN.md`** | Ordered launch path and Definition-of-Ready build items | When an idea is promoted to ready or a dev item finishes |
| **`docs/DECISIONS.md`** | Locked owner decisions (`D1`, `D2`, …) | When a choice is settled |
| **`docs/IDEAS.md`** | Curated / shaped long-term backlog | Folded in from `agent-board` during idea sessions (dev sessions post straight to the board instead of editing `IDEAS.md`) |
| **`docs/NEXT_SESSION.md`** | Short lane snapshot (what's next on `feature/gameplay` and `feature/geometry`) | Replaced at the end of a dev session |

## Commands (`tools/board.sh`)

```bash
tools/board.sh read                        # active claims, recent ideas/decisions/notes, recent completions
tools/board.sh read --compact              # compact view (used by session-start hooks and branches.sh)
tools/board.sh show <id-or-item>           # read the full detailed markdown note(s) for a post or item
tools/board.sh search <keyword>            # search across all board posts (titles, tags, full bodies)

# Before coding: claim an unclaimed, non-overlapping task (refuses if already claimed or files overlap)
tools/board.sh claim NET1 gameplay "Pairs and ports capacity rules" \
  --touches "src/Telo.Sim/Save/SaveCodec.cs,game/scripts/GameRoot.cs"

# Anytime (even mid-chat): push a detailed idea, decision, note, question, blocker, or handoff
tools/board.sh post idea "Storm morning fault cap" --lane gameplay <<'EOF'
Detailed notes, player feel, trade-offs, affected files, and open questions...
EOF

# When done or pausing: always close your claim
tools/board.sh done NET1 "Capacity rules + CapacityView passing checks" --lane gameplay
tools/board.sh release NET1 "Paused halfway; sim rules done, Godot view next" --lane gameplay

# If posts were made offline / without GitHub push auth:
tools/board.sh sync                        # replay local agent-board posts onto origin/agent-board
```

## Rules for every agent

1. **Read and reference the board.** Check active claims and recent ideas/notes before choosing work. If a post on the board relates to the current topic, inspect the full note (`tools/board.sh show <id>`) and reference it directly.
2. **Pick the best unclaimed, non-overlapping task.** When the owner kicks off work without naming an item, pick the highest-value unclaimed item from `docs/BUILD_PLAN.md` (or `agent-board` ideas / `AFTER_LAUNCH.md`) whose files do not overlap any active claim.
3. **Claim immediately, before editing code.** List the key shared files in `--touches`. Claims expire after 4 hours by default (re-run `claim` on long sessions to refresh). Expired unclosed claims are still shown for 24 hours as a warning to check local worktrees before duplicating.
4. **Take rich, detailed notes.** Use `post idea`, `post decision`, `post note`, and `post handoff` generously — full context, trade-offs, file paths, and open questions — so any future chat has the full picture without hunting through old chat transcripts.
5. **Never push to `master`.** Sessions push their own branch, their lane (`feature/gameplay` or `feature/geometry`), and `agent-board`; only the owner merges PRs into `master` (`docs/BRANCHES.md`).
