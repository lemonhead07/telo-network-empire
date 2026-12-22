# Session modes: Idea vs Dev

Every session is **one** of these two. A dev session also names its **lane**, geometry or gameplay, and works on that branch (`docs/BRANCHES.md`). Say which at the start (`/idea` or `/dev` in Claude Code). If the owner doesn't say, it is a dev session on the next launch-path item (owner, 2026-11-29, D64): Claude says which in one line and starts, without asking. Mixing them is how sessions sprawl and burn tokens.

| | Idea session | Dev session |
|---|---|---|
| **Goal** | Explore, decide, write it down | Ship one playable slice |
| **Touches** | `docs/` only (plus design canvases) | `src/`, `game/`, `tests/`, and the docs listed below |
| **Never touches** | `src/`, `game/`, `tests/` | `TELO_GAMEPLAY_HANDOFF.md`, `docs/TECH_TREE.md` design sections (except ticking status) |
| **New idea mid-way** | Write detailed notes to `agent-board` + docs | Push a detailed note straight to `agent-board` (`tools/board.sh post idea`), then back to the task |
| **Ends with** | Decisions recorded, board notes posted + items marked **Ready** in `BUILD_PLAN.md` | `tools/check.sh` passes, screenshot checked, `NEXT_SESSION.md` replaced, committed, pushed, and `tools/board.sh done` posted |

---

## Idea session

**Use when:** brainstorming mechanics, branches, story, tone, balance numbers, "what if" questions.

1. Read `tools/board.sh read` (inspect any relevant idea/decision notes with `tools/board.sh show <id>`), then only what the topic needs: `docs/IDEAS.md`, the relevant section of `docs/TECH_TREE.md` or `TELO_GAMEPLAY_HANDOFF.md`, and `docs/DECISIONS.md` to avoid re-arguing locked calls.
2. Talk it through with the owner. Offer 2–3 concrete options with trade-offs; let the owner pick.
3. Write results where they belong:
   - Live cross-chat notes (immediately, even before committing docs) → `tools/board.sh post idea|decision|note ...` with full detail so any concurrent chat sees them right away (`docs/BOARD.md`).
   - A locked choice → a new row in `docs/DECISIONS.md` (D17, D18…), with the why.
   - Tech tree changes → edit `docs/TECH_TREE.md` (nodes, tasks, numbers, open questions).
   - Anything else worth keeping long-term → fold board ideas into `docs/IDEAS.md` under **Shaped**.
   - A question only the owner can answer → `docs/OWNER_QUESTIONS.md`, with the default you'd build on and the date it becomes final. Never stop to wait for the answer.
4. **Promote** anything ready to build into `docs/BUILD_PLAN.md` as a task that meets the *Definition of Ready* below, under **Up next**.
5. Commit docs only: `docs: <what was decided>`.

## Dev session

**Use when:** writing code, content JSON, models, sounds, fixing bugs.

1. Check the **Git message board** (`tools/board.sh read`; auto-injected in Antigravity and printed by `tools/branches.sh start <lane>`). Inspect relevant notes with `tools/board.sh show <id>`, read `docs/NEXT_SESSION.md` and `CLAUDE.md` if not loaded, and read the relevant section of `docs/SYSTEMS.md` before changing a system. Check stranded work from `tools/branches.sh start <lane>`. Open other docs **only for the section you need** (grep for the node id), not whole files.
2. Pick **one unclaimed, non-overlapping** item: the next unclaimed item for your lane on the **launch path** at the top of `BUILD_PLAN.md`, unless the owner names another (if the owner didn't say idea or dev or which lane, take the lane whose next item is due sooner, D64). **Claim it on the board immediately** before editing code (`tools/board.sh claim <ITEM> <lane> "<title>" --touches "..."`), and state it in one line: *"This session: X. Done when: Y."*
3. **Scope fence.** Work only on that item. If you or the owner think of something else:
   - a bug that blocks the item → fix it;
   - any idea, discovery, or follow-up → push a detailed note straight to the board (`tools/board.sh post idea|note ...`) so other chats see it immediately (without creating merge conflicts in `docs/IDEAS.md`), then carry on.
4. Build the smallest slice that's playable, following CLAUDE.md (pure sim, data-driven, develop lots / test little):
   - `tools/check.sh quick` after each step (the game build; it fails on any warning);
   - `--shot` screenshot for anything visual and look at it;
   - `tools/check.sh` (tests, `--smoke`, docs) only before a commit that changes sim rules.
5. If the item turns out bigger than one session, stop at a playable point, split the rest into new **Up next** items, and say so.
6. End:
   - tick the item in the launch path and move its write-up to `docs/archive/BUILD_PLAN_DONE.md`;
   - **replace** "Where things stand" in `docs/NEXT_SESSION.md` (never add a "Newest" section) and put one short entry (about 1 KB: built, checked, **bar**, left) at the top of `docs/archive/SESSION_LOG.md`. The **Bar:** line says what the work was held to: the `DEPTH.md` rule it serves and the one it risks (gameplay), the `POLISH.md` §1 points it meets and any it doesn't yet (anything seen), new trade words and their PIP lines, and the pictures you looked at;
   - if a system changed, update its lines in `docs/SYSTEMS.md`;
   - commit with a plain message, then `tools/branches.sh finish <lane>` (pushes the session branch into its lane, never master, and prints the "Git: what to do" note for the owner);
   - `tools/done.sh <item> <lane>` (about a minute): the full check, the in-world check, the paperwork above, the push, and automatically closing your `agent-board` claim (or releasing it if split with `part`). Fix what it lists until it prints `DONE OK`. If you didn't run `done.sh`, close your claim manually with `tools/board.sh done` or `tools/board.sh release`.

### Unattended runs (`/goal`)

Claude Code's `/goal <condition>` keeps a session going turn after turn until a small model, reading only the conversation, judges the condition met. It can't see pictures or files, so the condition must end on something printed: `DONE OK`. Use auto mode, so tool calls don't wait for a click. One item or a few at a time, not the whole launch path: the owner's eye between items (the switchboard's "abacus", D71) is the check no script makes. Paste one of these, then `/dev` if nothing starts by itself (`/goal clear` stops it):

- One item: `/goal Build the next gameplay item on the launch path in docs/BUILD_PLAN.md as /dev and docs/SESSIONS.md describe, to the bar in POLISH.md and DEPTH.md. Done when tools/done.sh has printed DONE OK for that item after its last change. Or stop after 15 turns.`
- A run: `/goal Build OJ1, then DP2, then DP3, one at a time as /dev describes, each to the bar in POLISH.md and DEPTH.md. Done when tools/done.sh has printed DONE OK for each of the three, in that order, after its last change. A question only the owner can answer goes in OWNER_QUESTIONS.md with a default; carry on. Or stop after 40 turns.`

### Definition of Ready (an item a dev session can take)

- **Goal:** one sentence, player-facing ("You can hand the drop wire to Dave and he does it at 85%").
- **Where:** the sim files / content files / scenes it touches, and the TECH_TREE ids involved.
- **Done when:** what the screenshot or play-through shows, plus any rule a test should pin.
- **Not in scope:** the tempting next thing, named so it stays out.
- **Props:** every visible thing it adds, as a prop id with a brief (size, pivot, anchors, states, three takes, one charm detail), shipped as a labelled box. See `docs/MODELS_AND_VARIETY.md`.
- **In the world (D51):** how the player sees and works it under the crosshair while free to walk and look; which object shows its state; which thing delivers any message. No lean-in, free mouse, screen overlay or floating label (`docs/IN_WORLD.md`).
- **Size:** fits one session. If not, split it.

### Token-saving habits (both modes)

- Don't re-read `TELO_GAMEPLAY_HANDOFF.md` in full; it's the vision, not the task list. Grep it.
- Prefer `grep -n` + reading a range over reading whole files.
- Generate repetitive content (JSON for a branch) with a short script from the spec tables, then review it, rather than typing it out.
- One commit per finished slice; don't hold a session's work uncommitted.

### Keep the notes small (D64)

The files every session reads have budgets, checked by `tools/check.sh docs`: `CLAUDE.md` 15 KB (rules only; how systems work goes in `docs/SYSTEMS.md`), `docs/NEXT_SESSION.md` 8 KB (where things stand, nothing older), `docs/BUILD_PLAN.md` 36 KB (the launch path and its items; done items go to `docs/archive/BUILD_PLAN_DONE.md`, later ones to `docs/AFTER_LAUNCH.md`). History is moved to `docs/archive/`, never deleted. Every doc is listed in `docs/README.md`.
