# Next Session — start here

*Left off: 2026-12-23, after **PLAN-FULL** (promoted Definition-of-Ready Full-Game Acts 6–8 + 0-fallback visuals + Demo Cut roadmap `FULL1–FULL5` into `docs/BUILD_PLAN.md`) on top of **RICH6** (12 Blender models, `FALLBACKS 9`, Trade Guild Certificates, Desk Fax Courier, save overwrite confirm, Act 7 Era Jump, SFX/Amb sliders; saves v60, 247/247 tests) and **AGY1**. Game is v0.1.0.*

## Start here

1. Pick **one** role skill from `.agents/skills/` (`main-game`, `art-models`, `media-launch`, or `design-plan`) so you only load the context you need (`CLAUDE.md`).
2. Read the **Git message board** (`tools/board.sh read`, auto-injected in Antigravity and via `tools/branches.sh start <lane>`; `docs/WORKFLOW.md`) and claim your task (`tools/board.sh claim`) before editing code.
3. Check `docs/BUILD_PLAN.md` and jump to only the relevant lines of `docs/SYSTEMS.md` via its Quick Jump Index before modifying any system.
4. Run `tools/check.sh quick` after each edit (~15 s, fails on warnings). Finish via `docs/WORKFLOW.md` §3 (`tools/branches.sh finish <lane>` + `tools/done.sh <ITEM> <lane>`).

## Where things stand

**Launch schedule (D77):** Steam store page submission in mid-to-late Dec, devlog every two weeks (`docs/marketing/POSTS.md`), Act 0 demo in **June Next Fest (14–21 Jun 2027)**, features freeze **1 Jun 2027**, Early Access launch **Thu 15 Jul 2027** (`docs/LAUNCH.md`).

**Geometry lane — Launch Path (G0–G10) + World Packs + RICH1–6 DONE:**
- Over 360 low-poly Blender `.glb` models across town, rooms, shops (`SHOP1`), decade swaps (`AGE1`), animated crews (`CREW1`), Data Centre (`dc.py`), personal gear & HQ (`GEAR1`), 84 world/gym/street/civic/fleet/wilderness models (`WORLD-PACK1` + `WORLD-PACK2`), and `RICH1–RICH6` (only 9 `keep.*` keepsakes remain as code fallbacks), all registered in `props.json` and `surfaces.json`.
- **Next:** **`FULL1`** (`art-models`, D80 visual-first): replace the final 9 `keep.*` stand-ins (`FALLBACKS 0`), town beauty pass (split garden surfaces, Halden sea wall, door plaques), and Act 6–8 landmark/tool models (`docs/BUILD_PLAN.md`).

**Gameplay lane — Acts 0–5 Core + RICH1–6 DONE; Acts 6–8 Queued (`FULL2–FULL4`):**
- **Early Access Core (Acts 0–5):** Full timesheet day clock, hands-on verbs & work points, 1–5★ job sheets & steady-hand installs, indoor repairs, 17/17 strange jobs, two-sided frame + steel frame cutover (`SB4`), 99-item Calendar (`YR1–NET1`), zero floating marks (`IW3`), visible growing plots (`GROW1`), hireable crews (`EA4`), interactive 42U/12U racks & pin board (`DC0`, `DC3–DC8`), Migration Night & Big Switch (`DC9b`), Erlang-B (`BH1`), records audit (`RC1`), plus Act 6 hilltop masts/phone shop (`RICH3`) & Act 7 orbital launch pad (`RICH4`).
- **World & Progression Life:** `GEAR1`, `WORLD-PACK1–2`, `LIVE1`, `IW4`/`CONTRACTS`/`FRONT1`, `RICH1–RICH6` (Bank Ledger, *Halden Chronicle*, Road Atlas, Crew Morale, Seasonal Festivals, Trade Guild Certificates, Desk Fax Courier, save overwrite confirmation, Act 7 Era Jump, SFX/Amb sliders).
- **Next:** Complete Acts 6–8 in order (`FULL2` Act 6 Mobile → `FULL3` Act 7 Platform/Alarm Storm → `FULL4` Act 8 2034 Blackout Finale & Exchange 0), then **`FULL5` / P5** (Owner playtest + fix pass + refreshed press kit + final `--demo` cut).

**Recent work (full history in `docs/archive/SESSION_LOG.md` & `docs/archive/BUILD_PLAN_DONE.md`):**
- **2026-12-23:** `PLAN-FULL` (promoted Definition-of-Ready `FULL1–FULL5` Full-Game Acts 6–8 + 0-fallback visuals + Demo Cut queue into `docs/BUILD_PLAN.md`, synced `AFTER_LAUNCH.md` & `NEXT_SESSION.md`).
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
