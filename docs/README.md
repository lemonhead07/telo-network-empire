# Docs Map (12 Active Files)

*Trimmed 2026-12-22 (AGY1) from 37 active docs down to 12 so dev models never drown in stale design prose. Every built or superseded doc was moved intact to `docs/archive/`.*

**Precedence when two docs disagree:**
1. The owner's words in the current session.
2. A locked row in `DECISIONS.md`.
3. The newer dated doc on that topic.

## Which Docs Each Agent Reads

| File | What it is | `main-game` | `art-models` | `media-launch` | `design-plan` |
|---|---|---|---|---|---|
| `NEXT_SESSION.md` | Current lane snapshot & what's next (≤ 8 KB) | Read first | Read first | Optional | Read first |
| `BUILD_PLAN.md` | Launch path & open engineering backlog (≤ 36 KB) | Read item | Read item | — | Edit |
| `SYSTEMS.md` | How every built system works (**grep/jump via index**, never whole) | Jump only | Assets only | Assets only | Jump only |
| `WORKFLOW.md` | Branches, `agent-board`, finish checklist, doc budgets (≤ 6 KB) | When syncing | When syncing | When syncing | When syncing |
| `GLOSSARY.md` | Australian trade words & plain meanings (D68) | New terms | — | Copy check | New terms |
| `DECISIONS.md` | Locked decisions `D1`–`D80+` (grep by number/topic) | Only if needed | — | D54/D59–62 | Read/update |
| `OWNER_QUESTIONS.md` | Open questions with defaults (never wait for answers) | Only if asked | — | Q12/Q6 | Read/update |
| `IDEAS.md` | Curated long-term backlog (raw ideas go on `agent-board`) | Skip | Stand-ins only | — | Read/update |
| `AFTER_LAUNCH.md` | Genuine unbuilt post-Early Access roadmap | Skip | Skip | — | Read/update |
| `LAUNCH.md` | Release schedule, Steam jobs, Ko-fi, AU tax pointers | **Skip** | **Skip** | Primary | Only launch |
| `AUDIO_PIPELINE.md` | Hybrid synth/OGG buses, encoding, drop-in slots | **Skip** | **Skip** | Primary | — |
| `README.md` | This map | — | — | — | Update |

**Supporting folders:** `docs/marketing/` (Steam/Ko-fi/posts + press kit — `media-launch` only) · `docs/img/` (doc screenshots & `img/props/` model previews) · `docs/props/` (switchboard spec JSON).

## Archive (`docs/archive/` — grep on demand, never read whole)

All history and completed/superseded design specs live safely in `docs/archive/`:
- **Logs & completed work:** `SESSION_LOG.md`, `BUILD_PLAN_DONE.md`, `CLEANUP_PLAN.md`, `REVIEW.md`.
- **Moved workflow docs (replaced by `WORKFLOW.md`):** `BOARD.md`, `BRANCHES.md`, `SESSIONS.md`.
- **Original vision & design specs (built or post-EA):** `TELO_GAMEPLAY_HANDOFF.md`, `AGES.md`, `ASSET_LIST.md`, `BOOKINGS_AND_NEZTEL.md`, `BUSINESS_PLAN.md`, `DATA_CENTRE_DESIGN.md`, `DEPTH.md`, `DESK_AND_DAY_DESIGN.md`, `DREAMS.md`, `EXPANSION_DESIGN.md`, `IN_WORLD.md`, `JOB_CHAINS.md`, `MODELS_AND_VARIETY.md`, `NEZ_AND_THE_SPINE.md`, `POLISH.md`, `SHOP_DAYS.md`, `STRANGE_JOBS.md`, `TECH_TREE.md`, `THE_CALENDAR.md`, `THE_FRAME.md`, `THE_WALL.md`, `THE_WORLD_GROWS.md`, `TOWNS_AND_ROADS.md`, `WORK_POINTS.md`.
