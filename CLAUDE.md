# CLAUDE.md — TELO: Network Empire

**The owner is not a developer.** AI handles design, code, models, images, and sound. Explain choices in plain language, keep the game runnable, and prefer showing a screenshot over describing code.

- **Standing rule (2026-11-25):** judge every request (even the owner's) by whether it gets a good Early Access into players' hands sooner without leaving mess or slowing builds/tests. If not, say why in one line and do the better version. Keep money/save/determinism tests; CI stays manual/tag-only.
- **Standing rule (2026-12-15):** whenever the owner drops an idea or picks a direction, post a detailed note + design commentary to `agent-board` (`tools/board.sh post idea|decision ...`), then immediately claim and complete the best unclaimed next task without stalling.

## What this is
First-person, open-world telecom business sim (1983–2035) on one small planet (2.5 km radius). *The core idea: the job itself changes as you play* — manual → delegated → automated, paper → terminal → database → dashboard.
**Current goal:** polished Early Access covering Acts 0–5 (June Next Fest 14–21 Jun 2027; features freeze 1 Jun 2027; Early Access **Thu 15 Jul 2027**). Acts 6–7+ are post-EA (`docs/AFTER_LAUNCH.md`).

## Pick ONE Role Skill (prevents context rot)
Every session picks **one** role and loads **only** its skill file. Do not pull unrelated domains into context.

| Role | Skill (single source of truth) | Claude subagent | Lane | Owns |
|---|---|---|---|---|
| **Main Game** | `.agents/skills/main-game/SKILL.md` | `.claude/agents/main-game.md` | `feature/gameplay` | `src/Telo.Sim/`, `game/scripts/`, gameplay `game/content/*.json`, `tests/` |
| **Art & Models** | `.agents/skills/art-models/SKILL.md` | `.claude/agents/art-models.md` | `feature/geometry` | `tools/models/`, `tools/textures/`, `game/assets/`, `props.json`, `surfaces.json`, `shaders/` |
| **Media & Launch** | `.agents/skills/media-launch/SKILL.md` | `.claude/agents/media-launch.md` | `gameplay` / `geometry` | `game/assets/audio/`, `game/scripts/Audio/`, `tools/press/`, `docs/marketing/`, `docs/LAUNCH.md` |
| **Design & Plan** | `.agents/skills/design-plan/SKILL.md` | `.claude/agents/design-plan.md` | `feature/gameplay` | `docs/` and `agent-board` only (never edits code) |

If unspecified, take the next unclaimed item in `docs/BUILD_PLAN.md` using `main-game` (state which in one line and start). Process, branches, board, and finish steps: **`docs/WORKFLOW.md`**. Doc map: **`docs/README.md`**. Current state: **`docs/NEXT_SESSION.md`**.

## Universal Non-Negotiables
1. **`src/Telo.Sim` is pure:** no `Godot`, no file I/O, no `DateTime.Now`, no `System.Random` (`Core/DetRng` only). Same seed = same game.
2. **Rules live in `src/Telo.Sim`, never in `game/`.**
3. **Data-driven with stable IDs:** content lives in `game/content/*.json`; never rename shipped IDs.
4. **Versioned saves:** bump `GameState.CurrentVersion` and add a `SaveCodec` migration whenever state shape changes.
5. **In the world (D51):** no floating UI, lean-ins, or frozen cameras (only Esc pause & sleep dreams exempt). Crosshair is the cursor; `tools/inworld-check.sh` must print `INWORLD OK`.
6. **Tone & IP:** wry, warm, bureaucratic comedy; fictionalise trademarks ("NezTel"). Failure costs time, money, or satisfaction — never progress.

## Core Commands
```bash
tools/board.sh read | claim | post | done | show       # shared message board (agent-board)
tools/branches.sh start <lane> | finish <lane>         # sync / push lane (NEVER push master)
tools/check.sh quick                                   # game build, fails on warnings (~15 s)
tools/check.sh                                         # build + sim tests + --smoke + docs (~80 s)
tools/check.sh docs                                    # doc size budgets + link check
dotnet test tests/Telo.Sim.Tests                       # sim tests (.NET 8 SDK can't read Telo.slnx)
tools/done.sh <ITEM> <lane>                            # full end-of-session check + board close
```

## Testing Policy: develop lots, test little
- Always run `tools/check.sh quick` after edits so the game never breaks (0 warnings).
- For visuals, inspect a `--shot` screenshot (via `xvfb-run -a godot --path game -- --shot=/abs/x.png` in cloud).
- Run full `tools/check.sh` only before committing `src/Telo.Sim` rule changes, releases, or when asked. CI (`check.yml`) is manual-only; `release.yml` is tag/manual only.
