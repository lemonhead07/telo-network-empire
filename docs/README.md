# The docs: what each one is for

*Written 2026-11-29 (clean-up CU2). One line per document. When you add, archive or replace a doc, change its line here.*

**Which wins when two disagree:**
1. The owner's words in the current session.
2. A locked row in `DECISIONS.md`.
3. The newer dated doc on that topic.

Known cases:
- `NEZ_AND_THE_SPINE.md` is newer than `EXPANSION_DESIGN.md` and `DESK_AND_DAY_DESIGN.md`.
- `THE_FRAME.md` (D71) replaces the switchboard's stages 0 and 1 in `DESK_AND_DAY_DESIGN.md`.
- D51 (`IN_WORLD.md`) replaces every lean-in and overlay.
- D63 (the timesheet) replaces D23's real-time day and Shop Days' clock.
- `AGES.md` gives way to the docs it reads with.

## Read at the start of every session

| Doc | What it is |
|---|---|
| `../CLAUDE.md` | The rules: owner's rules, layout, commands, testing policy, non-negotiables, gotchas. Loaded automatically. |
| `../AGENTS.md` | Antigravity rules pointing to `CLAUDE.md` and enforcing the shared Git message board workflow. |
| `BOARD.md` | The shared Git message board (`agent-board` branch, `tools/board.sh`): live task claims, instant timestamped ideas/notes, and handoffs across all chats. |
| `NEXT_SESSION.md` | Short snapshot of lane state; live claims, ideas and handoffs live on `agent-board` (`tools/board.sh read`). |
| `BUILD_PLAN.md` | The launch path (the order of work) and each launch item written out. Read the path, then only your item. |

## Live: read the part you need

| Doc | What it is |
|---|---|
| `SYSTEMS.md` | How every built system works and where its code is. Read a system's section before changing it. |
| `DECISIONS.md` | Every locked decision, D1 onwards, with the why. Check before re-arguing anything. |
| `OWNER_QUESTIONS.md` | Open questions for the owner, each with the default being built on. Sessions never wait for an answer. |
| `IDEAS.md` | Curated/shaped backlog. New raw ideas go straight to `agent-board` (`tools/board.sh post idea`) and are folded in during idea sessions. |
| `AFTER_LAUNCH.md` | Genuine unbuilt post-Early Access roadmap (RD2–RD3, Act 6–7, IW4, WALL2, SB5, QU3, Contracts, Spine/Tech Tree, Shop Days). |
| `SESSIONS.md` | Idea and dev sessions: what each does, the Definition of Ready, ending a session. |
| `BRANCHES.md` | The two lanes into `master`, `tools/branches.sh`, pull requests. |
| `LAUNCH.md` | Launch dates, the owner's Steam jobs, price, Ko-fi, money and tax pointers. |
| `POLISH.md` | The polish bar for launch (D56–D58): looks finished, every task hands-on. |
| `IN_WORLD.md` | Everything in the world under the crosshair (D51): the screen review, IW1–IW4. |
| `DEPTH.md` | What keeps every hour interesting (D73): ten rules from game design and game theory, what's built, the depth items DP1–DP6 and OJ1, and the late game measured (§5, D74). Check new gameplay against it. |
| `JOB_CHAINS.md` | Every job designed from its end (D67): the seven jobs of a network and each one's chain from 1983 to 2035. Start here before designing any new step. |
| `GLOSSARY.md` | The trade's words, Australian (D68): each with the plain line the player is told once. |
| `STRANGE_JOBS.md` | Side quests with weird stories (D69): what a strange job is, its rules and data, the nine for early access, more for after. |
| `THE_WALL.md` | Seeing the network and the tech tree (D70): the line plan and the memory wall on your room's walls. |
| `THE_CALENDAR.md` | What the world sells you year by year (D79): the world year, about 90 items, stores and stock, fit for purpose, the technician's procedures, what you have to manage; YR1–NET1, SHOP1. |
| `THE_WORLD_GROWS.md` | More people and newer things every act, and you watch it happen (D78): the act-by-act table, the gameplay in it, AGE1, GROW1, CREW1. |
| `DREAMS.md` | The night on every sleep and a dream of the age ahead once per act (D75): the seven dreams, how they're built (DR1). |
| `THE_FRAME.md` | The switchboard becomes the frame (D71): street pairs on one side, numbers on the other, jumpers between; clues that say what's next; landing cables, fitting modules, the cutover. Items SB1–SB5. |
| `WORK_POINTS.md` | How a held step becomes 2–5 work points on the thing (HO1). |
| `TOWNS_AND_ROADS.md` | Roads that meet the streets (RD1–RD3), and new towns from a recipe. |
| `ASSET_LIST.md` | Original Nov 2026 asset wishlist & trailer shot list (mostly shipped across `tools/models/`; kept with completion status). |
| `MODELS_AND_VARIETY.md` | Props by name: each feature carries its model requests; variety for the same job. |
| `marketing/` | Text to paste: the Steam page, Ko-fi, posts. |
| `img/`, `props/` | Pictures for the docs, model previews (`img/props/`), and the switchboard's prop spec. |

## Design: the vision (grep the section you need; never read whole)

| Doc | What it is |
|---|---|
| `../TELO_GAMEPLAY_HANDOFF.md` | The original full vision (canon, 2026-11-11). It names files from an older repository. |
| `AGES.md` | The whole game at planet scale, Acts 0–7, and every job type. Check §6 before designing a new system. |
| `TECH_TREE.md` | The planned tech tree: nodes, tasks, the hand-off ladder (not built yet; TT1+ in `AFTER_LAUNCH.md`). |
| `EXPANSION_DESIGN.md` | What the game is after the first hour: the five-job loop, the Board, rounds and phases A–J (mostly built). |
| `DESK_AND_DAY_DESIGN.md` | Panels become objects, time is lived, tickets handed to staff in person (D23–D27). |
| `NEZ_AND_THE_SPINE.md` | Actions anyone can perform, Nez the opponent, one plot line, the phone, the day planner (first slice built 2026-11-15). |
| `BOOKINGS_AND_NEZTEL.md` | The story: you are Nez, living time backwards; NezTel is your worse future (D35–D39). |
| `DATA_CENTRE_DESIGN.md` | Act 5, The Core: the data centre that ends early access (DC0–DC9b all built). |
| `SHOP_DAYS.md` | Shop days (D45, provisional): its clock was replaced by D63; SD3+ are in `AFTER_LAUNCH.md`. |
| `BUSINESS_PLAN.md` | The first business plan: Steam's cut and per-copy figures. `LAUNCH.md` replaces its plans. |

## Archive: history, kept for searching

| Doc | What it is |
|---|---|
| `archive/SESSION_LOG.md` | What each session did, newest first (the old body of `NEXT_SESSION.md`). |
| `archive/BUILD_PLAN_DONE.md` | Finished and dropped build items, and the November milestones, word for word. |
| `archive/CLEANUP_PLAN.md` | The completed 2026-11-29 clean-up plan (CU1–CU6); archived 2026-12-16. |
| `archive/REVIEW.md` | The first review of the vision (2026-11-11): "cut the first release down". Its advice became the launch plan. |
