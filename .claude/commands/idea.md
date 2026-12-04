---
description: Start an idea (design) session. Docs only, no code.
---
This is an **idea session** for TELO. Follow `docs/SESSIONS.md` → "Idea session".

- Do not edit anything in `src/`, `game/` or `tests/`.
- Read only what the topic needs: `docs/IDEAS.md`, `docs/DECISIONS.md`, and the relevant section of `docs/TECH_TREE.md` or `TELO_GAMEPLAY_HANDOFF.md` (grep, don't read whole files).
- Give 2–3 concrete options with trade-offs and let the owner choose. For each, name the `docs/DEPTH.md` rule (R1–R10) it serves and the one it risks, and what it looks like at the `docs/POLISH.md` bar.
- Record locked choices in `docs/DECISIONS.md`, tree changes in `docs/TECH_TREE.md`, everything else in `docs/IDEAS.md`.
- A question only the owner can answer goes in `docs/OWNER_QUESTIONS.md`, with the default you'd build on.
- Promote anything build-ready into `docs/BUILD_PLAN.md` "Up next", written to the Definition of Ready.
- Start with `tools/branches.sh start gameplay` (design docs ride the gameplay lane). Commit docs only, then `tools/branches.sh finish gameplay`.

Topic: $ARGUMENTS
