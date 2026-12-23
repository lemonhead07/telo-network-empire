---
id: 2026-12-23T07-37-27Z-idea-plan-full-full-game-acts-6-8-0-fallb-27a1
time: 2026-12-23T07:37:27Z
kind: idea
title: Full-Game Acts 6-8 + 0-Fallback Visuals before Demo Cut (PLAN-FULL)
author: antigravity
branch: docs/full-game-roadmap
lane: gameplay
item: PLAN-FULL
---

## Owner Direction (2026-12-23)
> "We should complete the full game, and then make a demo from it, its already a demo, let's complete the gameplay implementation for the rest of the acts and visuals, then make the smaller demo, is that right?"

## Reality Audit (post-RICH6, saves v60, 247/247 tests, FALLBACKS 9)
- **Demo architecture (`DEMO1`):** Already cut directly from the full game via a single build feature (`demo` / `--demo` sets `GameState.ActCap = 0`, unsaved). Every fix, model, and audio improvement to the full game upgrades the Act 0 demo automatically, and demo saves carry straight into the full game.
- **Acts 0–5 (`act0-cover` .. `act5-core`, 1983–2010):** Fully implemented (~20–26 h, 38 projects, 17/17 strange jobs, Halden DC, Migration Night, Big Switch, Peering).
- **Act 6 (`act5-mobile`, 2010–15):** ~40% built (`proj-first-mast`, `proj-cell-sites`, `proj-backhaul`, `MobileRules`/`MobileView` 5 hilltop masts + LOS rings + Main St Phone Shop + handover tune). Missing: Spectrum Auction vs NezTel, hands-on tower azimuth/tilt aim & RF interference hunt, roaming/wholesale deal, Act 6 economy rebalance (bot at $297,319 vs $300k cap).
- **Act 7 (`act6-platform`, 2015–20):** ~15% built (`OrbitRules`/`OrbitView` Halden launch pad/dish/3 sats + Act 7 Era Jump). Zero Act 7 projects in `projects.json`; missing Glasspan Solar DC / Edge CDN cabinets / 100G ring swap, hands-on `alarm-storm` NOC triage minigame, privacy data decision, and NezTel merger/Nadir fork.
- **Act 8 (`act7-intelligent`, 2020–35):** 0% built (empty slot in `acts.json`, zero projects, no exit milestone). Missing: 5G/Edge/Sensor Mesh & solar-storm safe mode, **The 2034 Blackout** manual finale (automation drops to rung 1 -> Act 0 hands-on craft saves the planet), and **Exchange 0** (PIP's final Almanac page revealing you are Nez + Ledger/Milestone epilogue).
- **Visuals:** Only 9 code stand-ins remain (`keep.*`: `branch-slice`, `child-drawing`, `crest-feather`, `crew-thermos`, `joint-jar`, `logbook-page`, `name-plate`, `party-bell`, `shark-tooth`), plus town environment polish (`TownDressing.Garden` split surfaces, furrowed farm fields, Halden sea wall, door plaques) and new Act 6–8 props.

## Design Commentary & Trade-offs (Standing Rule 2026-11-25, D77, D80)
- **Option A — Full Game Acts 6–8 + 0-Fallback Visuals first, then Demo Polish (Recommended if aiming for complete 1983–2035 arc before Jun 1 features freeze):**
  - *Serves:* R2 (moving bottlenecks through every era), R8 (full 1983->2035 climax returning to Act 0 craft in the 2034 Blackout), R9 (NezTel auction/merger/Nadir/Exchange 0 arc), R10 (epilogue reading your ledger & past choices).
  - *Risks:* Could starve Act 0–2 demo polish or P5 human playtest if late-act scope drifts; must stay strictly visual-first (D80), hands-on/in-world (D51/D58), and never regress Acts 0–5 tests or cash bands.
- **Option B — Playtest & Polish Acts 0–5 + Demo first for Jul 2027 EA (original D77 split; Acts 7–8 post-EA):**
  - *Serves:* Fastest path to rock-solid Act 0 Next Fest demo & lowest risk to `ScriptPlayerTests` 20–30 h pace.
  - *Risks:* Players reaching Act 6+ in EA hit stub eras instead of the full 2035 ending.
- **Option C — Hybrid:** Ship `FULL1` (0 fallbacks + town beauty + Act 6–8 props) + `FULL2` (Act 6 complete) + P5 owner playtest before June Next Fest; ship `FULL3`–`FULL4` (Acts 7–8 + 2034 Blackout Finale) between Next Fest and Jul 15 EA.

## Visual-First Build Order (D80 — promoted into `docs/BUILD_PLAN.md`)
1. **FULL1** `[art-models]` Zero Fallbacks (final 9 `keep.*` keepsakes) + Town Beauty Pass + Act 6–8 Landmark & Tool Props (`tools/models/full1.py` + `TownDressing`).
2. **FULL2** `[main-game]` Act 6 Complete — Mobile Revolution (hands-on tower aim/RF interference hunt, in-world Spectrum Auction vs NezTel, roaming settlement, Act 6 economy rebalance).
3. **FULL3** `[main-game]` Act 7 Complete — The Platform (Glasspan Solar DC / Edge CDN / 100G ring projects, Alarm Storm NOC root-cause minigame, Data Privacy dilemma, NezTel merger vs Nadir contest).
4. **FULL4** `[main-game]` Act 8 Complete — Intelligent Infrastructure & 2034 Blackout Finale (5G/Edge/Sensor Mesh + Solar-Storm shield, timed manual Blackout crisis using Act 0 skills, Exchange 0 Nez reveal & Ledger Epilogue).
5. **FULL5** `[Owner + main-game + media-launch]` Owner Playtest (P5) + Act 0 Demo Polish & Press Kit Refresh (`--demo` cut, fresh `MK1/MK2` shots & 4 remaining dream clips).
