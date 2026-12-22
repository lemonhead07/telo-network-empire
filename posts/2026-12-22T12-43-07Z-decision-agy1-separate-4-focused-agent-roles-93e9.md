---
id: 2026-12-22T12-43-07Z-decision-agy1-separate-4-focused-agent-roles-93e9
time: 2026-12-22T12:43:07Z
kind: decision
title: AGY1: Separate 4 focused agent roles & cut active docs to stop context rot
author: antigravity
branch: agy/agent-roles-context-trim
lane: gameplay
---

Owner request (2026-12-22):
"Can I separate out different agents in this report for different this, like for the main pain to reduce context rot for development models, can you thi just about what you need and reduce it down to less files"

Design decision & commentary:
1. Why 4 roles instead of splitting Sim vs Godot?
   - Every gameplay feature edits `src/Telo.Sim/` + `game/scripts/` + `game/content/*.json` + `tests/Telo.Sim.Tests/` together. Splitting those two would double handoffs and break feature coherence.
   - Instead, we separate the truly orthogonal domains that cause context rot during normal dev sessions:
     - `main-game`: `src/Telo.Sim/`, `game/scripts/`, `game/content/*.json` (gameplay), `tests/Telo.Sim.Tests/`
     - `art-models`: `tools/models/`, `tools/textures/`, `game/assets/models/`, `game/assets/textures/`, `props.json`, `surfaces.json`, `game/shaders/`, `docs/img/props/`, `TownDressing.cs`, `Props.cs`
     - `media-launch`: `game/assets/audio/`, `game/scripts/Audio/`, `tools/soundreel/`, `tools/press/`, `docs/marketing/`, `docs/LAUNCH.md`, `docs/AUDIO_PIPELINE.md`
     - `design-plan`: `docs/` and `agent-board` ONLY (never edits code)

2. Progressive disclosure + zero duplication:
   - Single source of truth lives in `.agents/skills/<role>/SKILL.md` (Antigravity auto-discovers and only loads the skill description until activated).
   - Thin `.claude/agents/<role>.md` subagent wrappers + slimmed `.claude/commands/dev.md` and `idea.md` route Claude Code directly to those exact skill files with zero duplicated prose.
   - Each skill explicitly includes a "Scope / Do NOT read" fence.

3. Drastic doc reduction without deleting history:
   - Always-loaded `CLAUDE.md` drops from 15.4 KB -> <= 4.5 KB (hard budget 6 KB).
   - Always-loaded `AGENTS.md` drops from 3.1 KB -> <= 2 KB (hard budget 4 KB).
   - Active `docs/*.md` drops from 36 files (after feature/gameplay's `AUDIO_PIPELINE.md`) -> 12 files by `git mv`-archiving 27 built/superseded/redundant docs (including `TELO_GAMEPLAY_HANDOFF.md`) into `docs/archive/` and consolidating `BOARD.md` + `BRANCHES.md` + `SESSIONS.md` into `docs/WORKFLOW.md`.
   - `docs/SYSTEMS.md` keeps 100% of its system docs intact plus a compact Quick Jump Index so `main-game` reads only the section line range it needs.
   - `tools/check.sh docs` enforces the new tight budgets (`CLAUDE.md` 6 KB, `AGENTS.md` 4 KB, `docs/WORKFLOW.md` 6 KB, `docs/NEXT_SESSION.md` 8 KB, `docs/BUILD_PLAN.md` 36 KB).

Trade-offs:
- Moving 26 `docs/*.md` + `TELO_GAMEPLAY_HANDOFF.md` to `docs/archive/` keeps git history and every filename intact for `tools/check.sh docs` and on-demand grep, while eliminating accidental whole-file reads.
- Root `CLAUDE.md` stays short and universal; domain rules (Godot gotchas, Blender flags, audio/press/Steam, idea-session checklists) only enter context when their role activates.
