# Next Session — start here

*Left off: 2026-12-23, after **FULL2** (Act 6 Mobile Revolution complete: hilltop mast azimuth/downtilt cranks + `tool.rf-meter`, valley RF interference hunts, live Spectrum Auction vs NezTel with `site.auction-board` + desk faxed bids + 850 MHz fallback, Phone Shop wholesale roaming settlement, Act 6 → Act 7 progression, and Act 6 economy rebalance; saves v61, 254/254 tests, `--shots=act6`, `INWORLD OK`) on top of **PLAN-FULL**, **RICH6**, and **AGY1**. Game is v0.1.0.*

## Start here

1. Pick **one** role skill from `.agents/skills/` (`main-game`, `art-models`, `media-launch`, or `design-plan`) so you only load the context you need (`CLAUDE.md`).
2. Read the **Git message board** (`tools/board.sh read`, auto-injected in Antigravity and via `tools/branches.sh start <lane>`; `docs/WORKFLOW.md`) and claim your task (`tools/board.sh claim`) before editing code.
3. Check `docs/BUILD_PLAN.md` and jump to only the relevant lines of `docs/SYSTEMS.md` via its Quick Jump Index before modifying any system.
4. Run `tools/check.sh quick` after each edit (~15 s, fails on warnings). Finish via `docs/WORKFLOW.md` §3 (`tools/branches.sh finish <lane>` + `tools/done.sh <ITEM> <lane>`).

## Where things stand

**Launch schedule (D77 / D81 Option A):** Complete Full Game visuals (`FULL1`) + Acts 6–8 (`FULL2`–`FULL4`) before the Act 0 demo cut & playtest (`FULL5` / P5), ahead of **June Next Fest (14–21 Jun 2027)**, features freeze **1 Jun 2027**, and Early Access launch **Thu 15 Jul 2027** (`docs/LAUNCH.md`).

**Geometry lane (`feature/geometry`) — Launch Path (G0–G10) + World Packs + RICH1–6 + FULL1 DONE:**
- `FULL1` finished on `feature/geometry` (final 9 keepsakes → `FALLBACKS 0`, town beauty pass, 6 Act 6–8 props incl. `site.auction-board` & `tool.rf-meter` with `wp-*` anchors). Ready for owner PR merge `feature/geometry → master`.

**Gameplay lane (`feature/gameplay`) — Acts 0–6 Complete (`FULL2` DONE); Acts 7–8 Queued (`FULL3–FULL4`):**
- **Acts 0–5 Core + RICH1–6:** Full timesheet clock, hands-on verbs & work points, 1–5★ job sheets, indoor repairs, 17/17 strange jobs, two-sided frame + steel frame cutover (`SB4`), 99-item Calendar (`YR1–NET1`), zero floating marks (`IW3`), growing plots (`GROW1`), hireable crews (`EA4`), 42U/12U racks & pin board (`DC0`, `DC3–DC8`), Migration Night & Big Switch (`DC9b`), Erlang-B (`BH1`), records audit (`RC1`), `GEAR1`, `WORLD-PACK1–2`, `LIVE1`, `PROG1`, `IW4`, `CONTRACTS`, `FRONT1`, `RICH1–RICH6`.
- **Act 6 Mobile Revolution (`FULL2`, saves v61, 254/254 tests):** Hilltop mast commissioning + azimuth/downtilt cranks + `tool.rf-meter` peak lock, valley RF interference hunts, live Spectrum Auction vs NezTel (`site.auction-board` + desk faxed rival bids + 850 MHz fallback), TELO Mobile Shop wholesale roaming settlement, rebalanced Act 6 economy (`$44,955` cash / `10,880` subs a year into Act 6; Acts 0–5 untouched across seeds 1983/7/42), and full Act 6 → Act 7 advance (`MobileAct6Tests`, `--shots=act6`).
- **Next:** **`FULL3`** (`main-game`, Act 7 Complete — The Platform: Glasspan Solar DC, Town Edge CDN, Halden NOC Alarm Storm minigame, Data Privacy dilemma, NezTel merger vs contest-Nadir fork), then **`FULL4`** (Act 8 + 2034 Blackout Finale + Exchange 0), then **`FULL5` / P5** (Owner playtest + press refresh + Act 0 demo cut).

**Recent work (full history in `docs/archive/SESSION_LOG.md` & `docs/archive/BUILD_PLAN_DONE.md`):**
- **2026-12-23:** `FULL2` (Act 6 Mobile Revolution complete: `SpectrumAuctionRules`, expanded `MobileRules`, v61 saves, rebalanced Act 6 projects/economy, `MobileView` cranks/`tool.rf-meter`/`site.auction-board`/RF culprit/roaming counter, `NezPaperView` Act 6 `HeldPaper` modes, `MobileAct6Tests`, `--shots=act6`; 254/254 tests, `SMOKE OK`, `INWORLD OK`).
- **2026-12-23:** `PLAN-FULL` & `D81-BRIEF` (locked D81 Option A, promoted `FULL1–FULL5` roadmap into `docs/BUILD_PLAN.md`, authored `docs/props/full1.json`).
- **2026-12-22:** `RICH6` (12 Blender models `rich6.py`, `FALLBACKS 9` — zero `piece.*`/`house.*`/`shop.*`/`site.storm-pit` stand-ins left; `CertificationRules`+`GuildView`, `FaxOrderRules`, Trade Counter exams, save overwrite confirm, Act 7 Era Jump, SFX/Amb sliders; saves v60, 247/247 tests).
- **2026-12-22:** `AGY1` (4 focused agent skills in `.agents/skills/` + thin `.claude/agents/`, slimmed `CLAUDE.md`/`AGENTS.md`, consolidated `docs/WORKFLOW.md`, archived 27 docs into `docs/archive/`, Quick Jump Index in `SYSTEMS.md`, tighter `check.sh docs` budgets).
- **2026-12-21:** `RICH5` (7 stand-in models `rich5.py`, `FestivalRules`+`FestivalView` 4 seasonal Main St garlands & banner post, `WallCalendar` fix; saves v59, 244/244 tests).
- **2026-12-21:** `RICH4` (6 Act 0 stand-in models `rich4.py`, `OrbitRules`+`OrbitView` pad/dish/3 sats at `(126,-66)`/`(152,-58)`, `MilestoneRules` 12 milestones on Ledger Page 2; saves v58, 242/242 tests).
- **2026-12-21:** `RICH3` (8 Blender models `rich3.py`, QU5 [17/17!], `MobileRules`+`MobileView` masts & `shop.phone-shop`, `NezPaperView`, caller gossip; saves v57, 240/240 tests).
- **2026-12-21:** `RICH2` (8 Blender models `rich2.py`, QU4 [13 total], `MarketEventsRules`, `CrewMoraleRules`, Sol's plaque; saves v56, 237/237 tests).
- **2026-12-21:** `RICH1` (8 Blender models `rich1.py`, Bank Ledger, *Halden Chronicle*, Road Atlas, Job Sheets spike, `Walkers`, `Van` odo, `StreetFaults`+TDR, storm weather; saves v55, 234/234 tests).
- **2026-12-19–21:** `QU3`, `JUICE1`, `AUDIO2`, `WALL2`, `SB5` (11th strange job + 4 models; pooled `Juice.cs` FX, hybrid `Sfx.cs`/`MusicPlayer`/`RadioStation`/`TownVoice`; terminal `LINE PLAN`/`MEMORY WALL`/`FRAME CARDS`, Halden copies, dead jumpers, nest, blown lamp; saves v54, 230 tests).
- **2026-12-15–17:** `LIVE1`–`PROG1`–`IW4`–`CONTRACTS`–`FRONT1`, `WORLD-PACK1–2`, `GEAR1`, Bonus Pack (`SB4`, `BH1`, `RC1`, `EA2d`, `DC9b`, `DC0`, `MK1`), `DC3–DC8`, `EA4`, `GROW1/CREW1`, `SHOP1`, `AGE1`, `IW3`, `NET1` (saves v39–v53).

## Useful to know

- **Headless autoplay** (`godot --headless --path game -- --autoplay …`) runs ~10× faster than `xvfb-run` and prints `HOLD BARS 0` + `AUTOPLAY OK`. Use `--from=actN` to jump to later acts (`--autoplay-speed` was removed).
- **Asset imports:** after `tools/branches.sh start` pulls new `.glb`/textures, or after running Blender, always run `godot --headless --path game --import` before `--shot`.
- **Cloud/GPU note:** cloud containers use software rendering (Low vs Low only); Medium/High graphics and audio mix are judged on the owner's PC.
- **Open owner questions (10):** `docs/OWNER_QUESTIONS.md` (never wait on them). **Live coordination & ideas:** `agent-board` (`tools/board.sh read`). **PRs:** never push `master`; `tools/branches.sh finish <lane>` prints the owner's merge link.
