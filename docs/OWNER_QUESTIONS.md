# Questions for the owner

*Every open question in one place (CU6, D64). Each has the default being built on meanwhile, so no session ever waits for an answer. Answer any time in a few words ("Q30: call it Halden"). When answered, record the decision in `DECISIONS.md` and move the row to "Answered & settled" below.*

## Open (10)

| # | Question | Where it came from | Default being built on | Final when |
|---|---|---|---|---|
| Q2 | **How many new towns, and when?** | `TOWNS_AND_ROADS.md` §7 | None before early access. First new towns arrive with Act 6 (when mobile masts need more places to cover). | After launch (Act 6) |
| Q4 | **The Ring Highway** (`AGES.md`, Act 5): a road you drive, or a project you build? | `TOWNS_AND_ROADS.md` §7 | Not in early access; decide with RD2. | After launch (RD2) |
| Q5 | **How does the lighting look on your PC at Medium and High?** Cloud sessions have no GPU, so only Low was compared there (`img/look1.jpg`). | LOOK1 (2026-11-26) | Ship as built; tune from your playtest notes. | Your playtest |
| Q6 | **How are the sounds?** Levels are tuned in `gainDb` in `game/scripts/Audio/Sounds.*.cs`. | EA7 (2026-11-26) | Keep today's levels; tune from your playtest notes. | Your playtest |
| Q8 | **Nez and the spine** (D29 proposed, D34 provisional): actions anyone can perform, Nez as the opponent, §9's recommendations. | `NEZ_AND_THE_SPINE.md` | Carry on as built since 2026-11-15. | Say if you want it changed |
| Q11 | **Idle clock pace: 2 game minutes per real second?** At 2/s (8-minute day; 12 and 16 in Settings) the day moves briskly while on-job time follows work minutes and home runs 4× faster. | TIME1 (2026-11-29) | Keep 2/s; tune from how the day feels. | Your playtest |
| Q12 | **Which store pictures?** Check the refreshed `docs/marketing/press/sheet.jpg` (10 shots + 7 capsules, re-rendered 2026-12-15 post-AGE1/IW3/SHOP1/DC3–DC8) and pick 5+ screenshots and the main capsule, or commission capsule art. | MK1 (2026-11-29; refreshed 2026-12-15) | Use the rendered order (planet, switchboard, town-gold, install, jory, main-street-dusk, van, ferry, cold-aisle, dc-night) and generated capsules. Swap any later. | Store page submission |
| Q14 | **Real-player pace vs bot pace?** The bot finishes Acts 0–5 in ~24–26 h across seeds (`ScriptPlayerTests` enforces ≤36 h total, ≤12 h/act). | EV1 / DP2 / JOB1 | Keep 20–30 h target; re-tune from how Acts 0–3 actually feel in your playtest. | Your playtest |
| Q27 | **How do you want to be listed in the credits?** The 1983 phone-book directory on the title letter lists makers (`game/content/directory.json`). | LK1 (2026-12-04) | `LEMONHEAD07 ..... the game, the town, the telephone company` | First public/Ko-fi build |
| Q30 | **What is the home town called?** Road signs currently point back to `"TOWN"`, and PIP says "the town". | 2026-12-05 (road signs) | Keep `"TOWN"` (unnamed town). Give a name anytime and it updates in one line (`Fingerposts.NameOf`). | Store page submission |

## Answered & settled by default

*Questions either explicitly answered by the owner or settled automatically because their milestone/feature shipped on the default.*

- **2026-12-16, settled by shipped features (Q1, Q9, Q15–Q16, Q18–Q21, Q23–Q26, Q28–Q29, Q31–Q33):**
  - **Q1** (winding roads): straight roads with clean street joins shipped in **RD1**; winding/graded roads deferred to post-launch **RD2**.
  - **Q9** (delete old branches): automated via `tools/branches.sh cleanup [--apply]` (only 2 merged session branches + 4 legacy `claude/*` branches left).
  - **Q15 & Q16** (nine strange jobs & 1961 handwriting hint): all 9 shipped in **QU1 + QU2** with the 1961 hint kept subtle.
  - **Q18, Q19, Q20, Q21** (frame order, SB4 cutover, Main St cable landed at start, street box cross-connects): **SB1–SB3**, **TREE1**, **MAP1**, **HO3**, **FX1**, and **SB4** (steel frame & cutover night) all shipped.
  - **Q23** (late-act length): **DP3–DP6**, **EA4**, **DC3–DC9b**, **SB4/BH1/RC1**, **GEAR1**, and **WORLD-PACK1/2** filled out the mid/late game cleanly.
  - **Q24** (dreams as see-through ghosts): shipped in **DR1 + DR1b**.
  - **Q25 & Q26** (install standards, steady hand, stars travelling along word-of-mouth ties): shipped in **IN1–IN3**.
  - **Q28** (IW3 physical tells): shipped in **IW3** (letterbox flag, door note, fault tag, TELO lawn board, zero floating marks).
  - **Q29** (Early Access languages): English-only for demo & EA; localisation tables deferred post-launch.
  - **Q31, Q32, Q33** (world year, calendar order, GROW1 before EA4): **YR1–NET1**, **SHOP1**, **GROW1/CREW1**, **EA4**, and **DC3–DC8** all shipped.
- **2026-12-15, owner standing habit + GEAR1/WORLD packs** (`agent-board`): always record owner ideas on `agent-board` with trade-offs/build order, then autonomously claim and build. Shipped **GEAR1** (Pillars 1–3) + **WORLD-PACK1** + **WORLD-PACK2** (84+ models, fitness, street life, landmarks, fleet, exploration).
- **2026-12-06, the world grows (D78, Q3):** towns grow visibly with animated crews and decade-swapping models (`THE_WORLD_GROWS.md`, AGE1/GROW1/CREW1).
- **2026-12-06, the launch date (D77, Q7):** February Next Fest cancelled → June Next Fest (14–21 Jun 2027), Early Access Thu 15 Jul 2027, devlog every two weeks + weekly clip (`LAUNCH.md`).
- **2026-12-04, the late game (D74, Q22):** "keep it running first" (OJ1, DP2–DP6, PT1) over contracts/founder's desk.
- **2026-12-03, Q17 (memory wall):** cork wall of cards and string shipped in TREE1; terminal/dashboard upgrades in WALL2.
- **2026-11-30, Q13 (caller board):** Option B chosen ("Perfect") — evening calls at the board → Grace Okafor → hunt group (D66, EV1).
- **2026-11-29, Q10 (Act 3 time limit):** limit kept at 8 h; TIME1 brought Act 3 to 7.3 h.
- **2026-11-29, clean-up plan (D64):** CU1–CU6 approved with defaults (`docs/archive/CLEANUP_PLAN.md`).
- **2026-11-26:** `IN_WORLD.md` Q1–Q4 (paper in hands, crosshair hand, phone lines, IW1) and `LAUNCH.md` §9 (D54, D59–D62).
