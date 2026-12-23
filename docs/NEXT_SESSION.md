# Next Session — start here

*Left off: 2026-12-23, after **FULL4** (Act 8 Complete — Intelligent Infrastructure, 2034 Blackout Finale & Exchange 0 Epilogue: Port Private 5G, City Sensor Mesh, Solar-Storm Safe Mode + Orbital Faraday shielding, 2034 Blackout dropping all automation to manual 1983 craft across 3 hands-on restorations, Exchange 0 weathered 1983 pedestal revealing you are Nez, 2-page `HeldPaper` Epilogue Dossier, Open Sandbox, and Era Jump Acts 0–8; saves v63, 264/264 tests, `--shots=finale`, `INWORLD OK`) on top of **FULL2–FULL3**. Game is v0.1.0.*

## Start here

1. Pick **one** role skill from `.agents/skills/` (`main-game`, `art-models`, `media-launch`, or `design-plan`) so you only load the context you need (`CLAUDE.md`).
2. Read the **Git message board** (`tools/board.sh read`, auto-injected in Antigravity and via `tools/branches.sh start <lane>`; `docs/WORKFLOW.md`) and claim your task (`tools/board.sh claim`) before editing code.
3. Check `docs/BUILD_PLAN.md` and jump to only the relevant lines of `docs/SYSTEMS.md` via its Quick Jump Index before modifying any system.
4. Run `tools/check.sh quick` after each edit (~15 s, fails on warnings). Finish via `docs/WORKFLOW.md` §3 (`tools/branches.sh finish <lane>` + `tools/done.sh <ITEM> <lane>`).

## Where things stand

**Launch schedule (D77 / D81 Option A):** Complete Full Game visuals (`FULL1`) + Acts 6–8 (`FULL2`–`FULL4`) before the Act 0 demo cut & playtest (`FULL5` / P5), ahead of **June Next Fest (14–21 Jun 2027)**, features freeze **1 Jun 2027**, and Early Access launch **Thu 15 Jul 2027** (`docs/LAUNCH.md`).

**Geometry lane (`feature/geometry`) — Launch Path (G0–G10) + World Packs + RICH1–6 + FULL1 DONE:**
- `FULL1` finished on `feature/geometry` (final 9 keepsakes → `FALLBACKS 0`, town beauty pass, 6 Act 6–8 props incl. `site.auction-board`, `tool.rf-meter`, `site.solar-dc`, `site.edge-cdn`, `site.sensor-mast`, `site.exchange-zero` with `wp-*` anchors). Ready for owner PR merge `feature/geometry → master`.

**Gameplay lane (`feature/gameplay`) — ALL 9 ACTS (0–8, 1983–2035) COMPLETE (`FULL2`–`FULL4` DONE); `FULL5` / P5 Next:**
- **Acts 0–5 Core + RICH1–6:** Full timesheet clock, hands-on verbs & work points, 1–5★ job sheets, indoor repairs, 17/17 strange jobs, two-sided frame + steel frame cutover (`SB4`), 99-item Calendar (`YR1–NET1`), zero floating marks (`IW3`), growing plots (`GROW1`), hireable crews (`EA4`), 42U/12U racks & pin board (`DC0`, `DC3–DC8`), Migration Night & Big Switch (`DC9b`), Erlang-B (`BH1`), records audit (`RC1`), `GEAR1`, `WORLD-PACK1–2`, `LIVE1`, `PROG1`, `IW4`, `CONTRACTS`, `FRONT1`, `RICH1–RICH6`.
- **Acts 6–8 Complete (`FULL2`–`FULL4`, saves v61–v63, 264/264 tests):** Act 6 Mobile Revolution (mast aiming, RF hunts, live Spectrum Auction, wholesale roaming); Act 7 Platform (Solar DC, Edge CDN, 100G ring, Halden 42U NOC Alarm Storm, Data Privacy + Regulator, NezTel Merger fork); Act 8 Intelligent Infrastructure & Finale (Port Private 5G, City Sensor Mesh, Solar-Storm Safe Mode + Orbital Faraday shield, 2034 Blackout manual craft crisis, Exchange 0 reveal & 2-page Epilogue Dossier + Open Sandbox + Era Jump Acts 0–8).
- **Next:** **`FULL5` / P5** (`main-game` + `media-launch` + Owner: automated playtest sweep & demo polish, press kit refresh + remaining dream clips, final `--demo` cut verification, and real-PC owner playtest).

**Recent work (full history in `docs/archive/SESSION_LOG.md` & `docs/archive/BUILD_PLAN_DONE.md`):**
- **2026-12-23:** `FULL4` (Act 8 Complete — Intelligent Infrastructure, 2034 Blackout Finale & Exchange 0: `FinaleRules`, `OrbitRules` solar shield, `WorkRules` blackout drop/restore, v63 saves, 4 Act 8 projects, `FinaleView`, 2-page `EpilogueDossier`, Era Jump Acts 0–8, `FinaleAct8Tests`, `--shots=finale`; 264/264 tests, `SMOKE OK`, `INWORLD OK`).
- **2026-12-23:** `FULL3` (Act 7 Complete — The Platform: `AlarmStormRules`, `PlatformRules`, v62 saves, Glasspan Solar DC / Town Edge CDN / 100G ring, `PlatformView`, `RackStation` NOC Alarm Storm, `PlatformAct7Tests`, `--shots=act7`; 259/259 tests).
- **2026-12-23:** `FULL2` (Act 6 Complete — Mobile Revolution: `SpectrumAuctionRules`, expanded `MobileRules`, v61 saves, rebalanced Act 6 economy, `MobileView`, `MobileAct6Tests`, `--shots=act6`; 254/254 tests).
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
