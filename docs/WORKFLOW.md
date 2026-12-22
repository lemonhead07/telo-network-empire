# Workflow: Branches, Message Board & Session Lifecycle

*Single operational guide replacing `BOARD.md`, `BRANCHES.md`, and `SESSIONS.md` (archived in `docs/archive/`).*

## 1. Branches & Lanes

Two standing lanes feed **`master`** (GitHub default). **Sessions never push to `master`** — only the owner merges PRs into `master`.

| Lane | Branch | Role | Owns | Leaves alone |
|---|---|---|---|---|
| **Gameplay** | `feature/gameplay` | `main-game` / `design-plan` | `src/Telo.Sim/`, `tests/`, `game/content/*.json`, `game/scripts/`, `docs/` | `tools/models/`, `game/assets/models/` (use placeholders if needed) |
| **Geometry** | `feature/geometry` | `art-models` | `tools/models/`, `tools/textures/`, `game/assets/`, `game/shaders/`, `docs/img/props/`, `props.json`, `surfaces.json`, `TownDressing.cs`, `Props.cs` | `src/Telo.Sim/`, `tests/`, gameplay rules, lot/project positions |
| **Board** | `agent-board` | All sessions | Append-only `posts/*.md` via `tools/board.sh` | Working tree and code branches |

- **Shared hot files:** `game/scripts/GameRoot.cs`, `game/scripts/World/TownBuilder.cs`, `src/Telo.Sim/Save/SaveCodec.cs`, `game/content/props.json`. Keep geometry hooks minimal; never move a building/street/lot on the geometry lane (breaks `ScriptPlayerTests` cash bands).
- **Topic/session branches:** branch off the lane or use your session branch, start with `tools/branches.sh start <lane>`, and end with `tools/branches.sh finish <lane>`.
- **Stranded check:** `tools/branches.sh start` lists unmerged remote branches — check before rebuilding finished work.
- **Cleanup:** `tools/branches.sh cleanup` lists already-merged remote branches; `--apply` deletes them safely (never touches `master`, active lanes, `agent-board`, or unmerged work).
- **Subagents:** work on local branches that are never pushed; the lead session merges, checks, and pushes only its branch and lane.

## 2. Shared Git Message Board (`agent-board`)

All Antigravity, Claude Code, local, and cloud sessions share one conflict-free board (`agent-board` branch, auto-injected by `.agents/hooks.json` in Antigravity and printed by `tools/branches.sh start` in Claude Code).

```bash
tools/board.sh read [--compact]                # active claims, recent ideas/decisions/notes, recent done
tools/board.sh show <id-or-item>               # full markdown note(s)
tools/board.sh search <keyword>                # search all posts
tools/board.sh claim <ITEM> <lane> "<title>" --touches "file1,file2"
tools/board.sh post idea|decision|note|question|blocker "<title>" --lane <lane>   # body on stdin
tools/board.sh done <ITEM> "<summary>" --lane <lane>
tools/board.sh release <ITEM> "<where you left off>" --lane <lane>
tools/board.sh sync                            # replay offline local posts onto origin/agent-board
```

- **Claim before editing:** `claim` refuses overlapping items/files. Default TTL is 4 h (re-run `claim` on long sessions).
- **Owner rule (2026-12-15):** whenever the owner drops an idea or direction, post a detailed note (`tools/board.sh post idea|decision ...`) with design commentary, trade-offs, and build order — then **immediately claim and execute** the best unclaimed next task without stalling.
- **Where things live:** live claims/ideas/handoffs → `agent-board`; ordered build items → `docs/BUILD_PLAN.md`; locked choices → `docs/DECISIONS.md`; curated long-term backlog → `docs/IDEAS.md`; current lane snapshot → `docs/NEXT_SESSION.md`.

## 3. Session Finish Checklist & `tools/done.sh`

1. Update docs only where changed: tick `docs/BUILD_PLAN.md` (move done write-up to `docs/archive/BUILD_PLAN_DONE.md`), **replace** "Where things stand" in `docs/NEXT_SESSION.md`, prepend ~1 KB entry with a `- **Bar:**` line to `docs/archive/SESSION_LOG.md`, update only the changed section of `docs/SYSTEMS.md`.
2. Verify: `tools/check.sh quick` after edits; `--shot` for visuals; `tools/check.sh` (build + tests + `--smoke` + docs) before committing sim-rule changes; `tools/inworld-check.sh` when changing player-facing UI.
3. Commit cleanly, push your branch + lane via `tools/branches.sh finish <lane>`, and paste the printed **`Git: what to do`** PR link to the owner (one standing PR per lane: `feature/gameplay → master`, `feature/geometry → master`).
4. Run `tools/done.sh <ITEM> <lane>` (or `part` if split). It runs `tools/check.sh`, `tools/inworld-check.sh`, paperwork checks, push check, and closes/releases your `agent-board` claim automatically. Fix anything listed until it prints `DONE OK`.

## 4. Unattended Runs (`/goal`) & Doc Budgets

- **One item (Claude Code):** `/goal Build the next unclaimed item in docs/BUILD_PLAN.md using .agents/skills/main-game/SKILL.md and docs/WORKFLOW.md. Done when tools/done.sh prints DONE OK after its last change. Or stop after 15 turns.`
- **Doc budgets (enforced by `tools/check.sh docs`):** `CLAUDE.md` ≤ 6 KB · `AGENTS.md` ≤ 4 KB · `docs/WORKFLOW.md` ≤ 6 KB · `docs/NEXT_SESSION.md` ≤ 8 KB · `docs/BUILD_PLAN.md` ≤ 36 KB. All relative links and backticked doc names must resolve. History moves to `docs/archive/`, never deleted.
