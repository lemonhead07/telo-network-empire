# Next Session — start here

*Left off: 2026-12-23, after **GROUND1** (`feature/geometry`: softer, less flat ground — fixed OpenGL3 `CUSTOM0` terrain checkerboard bug via `UV/UV2` biome IDs, seamless 2-frequency biome blending, multi-scale world-space normal relief & matte specular in `terrain.gdshader`/`earth.gdshader`, `CreaseCos` 0.68 for smoother rolling hills, organic `grass` & softened `paving` textures, cotangent-frame micro-bump & macro tonal variation in `surface.gdshader`/`Surfaces.cs`/`surfaces.json`, softly dappled `TownDressing` lawns + fence/path edge tufts, and region-culled countryside grass/meadow `MultiMesh` tufts) on top of **FULL1** (`FALLBACKS 0`). Game is v0.1.0.*

## Start here

1. Pick **one** role skill from `.agents/skills/` (`main-game`, `art-models`, `media-launch`, or `design-plan`) so you only load the context you need (`CLAUDE.md`).
2. Read the **Git message board** (`tools/board.sh read`, auto-injected in Antigravity and via `tools/branches.sh start <lane>`; `docs/WORKFLOW.md`) and claim your task (`tools/board.sh claim`) before editing code.
3. Check `docs/BUILD_PLAN.md` and jump to only the relevant lines of `docs/SYSTEMS.md` via its Quick Jump Index before modifying any system.
4. Run `tools/check.sh quick` after each edit (~15 s, fails on warnings). Finish via `docs/WORKFLOW.md` §3 (`tools/branches.sh finish <lane>` + `tools/done.sh <ITEM> <lane>`).

## Where things stand

**Launch schedule (D77 / D81):** Complete Acts 6–8 gameplay (`FULL2–FULL4`) with zero-fallback visuals already in place (`FULL1` + `GROUND1`), then run Owner Playtest (`P5`) + Act 0 Demo Polish & Press Refresh (`FULL5`), June Next Fest (**14–21 Jun 2027**), features freeze **1 Jun 2027**, Early Access launch **Thu 15 Jul 2027** (`docs/LAUNCH.md`).

**Geometry lane — Launch Path (G0–G10) + World Packs + RICH1–6 + FULL1 (`FALLBACKS 0`) + GROUND1 DONE:**
- Over 375 low-poly Blender `.glb` models across town, rooms, shops (`SHOP1`), decade swaps (`AGE1`), animated crews (`CREW1`), Data Centre (`dc.py`), personal gear & HQ (`GEAR1`), 84 world/gym/street/civic/fleet/wilderness models (`WORLD-PACK1–2`), `RICH1–RICH6`, and **`FULL1`** (`tools/models/full1.py`, `lineup-full1.jpg`: final 9 keepsakes -> **`FALLBACKS 0 (0 labelled boxes)`** + 6 Act 6–8 props w/ locked `wp-*` anchors for `FULL2–FULL4`).
- Town Beauty & Soft Ground passes (`FULL1` + **`GROUND1`**): seamless terrain biome blending (`UV`/`UV2` fixing OpenGL3 checkerboard + 2-frequency continuous warp), multi-scale world-space normal relief & matte shading on hills/plains/verges, cotangent-frame micro-bump + macro-variation on `surface.gdshader`, organic `grass` & softened `paving` textures, dappled `TownDressing` lawns + edge grass tufts, region-culled countryside meadow tufts, Hollow Farm 3D tilled paddock, Halden coastal stone sea wall, and brass/enamel door plaques.
- **Next (geometry / media):** Merge `feature/geometry` + `feature/gameplay` PRs into `master` and optionally re-run `tools/press/make.sh millbrook-hill,hero` so store capsules pick up the seamless `GROUND1` coastline/hills.

**Gameplay lane — Acts 0–5 Core + RICH1–6 DONE; Acts 6–8 Queued (`FULL2–FULL4`):**
- **Early Access Core (Acts 0–5):** Full timesheet day clock, hands-on verbs & work points, 1–5★ job sheets & steady-hand installs, indoor repairs, 17/17 strange jobs (all 17 modelled keepsakes!), two-sided frame + steel frame cutover (`SB4`), 99-item Calendar (`YR1–NET1`), zero floating marks (`IW3`), visible growing plots (`GROW1`), hireable crews (`EA4`), interactive 42U/12U racks & pin board (`DC0`, `DC3–DC8`), Migration Night & Big Switch (`DC9b`), Erlang-B (`BH1`), records audit (`RC1`), plus Act 6 hilltop masts/phone shop (`RICH3`) & Act 7 orbital launch pad (`RICH4`).
- **World & Progression Life:** `GEAR1`, `WORLD-PACK1–2`, `LIVE1`, `IW4`/`CONTRACTS`/`FRONT1`, `RICH1–RICH6` (Bank Ledger, *Halden Chronicle*, Road Atlas, Crew Morale, Seasonal Festivals, Trade Guild Certificates, Desk Fax Courier, save overwrite confirmation, Act 7 Era Jump, SFX/Amb sliders).
- **Next:** **`FULL2`** (`main-game`, `feature/gameplay`): Act 6 Complete — Mobile Revolution (`site.auction-board` & `tool.rf-meter` already modelled w/ `wp-*` anchors!), then `FULL3` (Act 7 Platform/Alarm Storm) → `FULL4` (Act 8 2034 Blackout Finale & Exchange 0) → `FULL5` / `P5` (Owner playtest + press refresh + `--demo` cut).

**Recent work (full history in `docs/archive/SESSION_LOG.md` & `docs/archive/BUILD_PLAN_DONE.md`):**
- **2026-12-23:** `GROUND1` (`feature/geometry`: softer, less flat ground — fixed OpenGL3 `CUSTOM0` terrain biome checkerboard via `UV/UV2`, seamless 2-frequency biome feathering, multi-scale world-space normal relief & matte specular in `terrain.gdshader`/`earth.gdshader`, `CreaseCos` 0.68, micro-bump/macro in `surface.gdshader`/`Surfaces.cs`/`surfaces.json`, organic `grass` + softened `paving` textures, dappled `TownDressing` lawns + edge tufts, and region-culled countryside meadow tufts; before/after verified, 0 warnings, `FALLBACKS 0`, `SMOKE OK`, `INWORLD OK`).
- **2026-12-23:** `FULL1` (`feature/geometry`: 15 Blender models `full1.py` + `lineup-full1.jpg`, **`FALLBACKS 0`**, 6 Act 6–8 props w/ `wp-*` empties, `keep.party-bell` wall conduit hook, split LOOK2 garden surfaces, `furrows` texture & Hollow Farm tilled paddock, Halden coastal sea wall + tide gauge, brass/enamel door plaques; `--shots=full1`, 0 warnings, `SMOKE OK`, `INWORLD OK`).
- **2026-12-23:** `D81-BRIEF` + `PLAN-FULL` (locked D81 Option A, authored `docs/props/full1.json`, promoted `FULL1–FULL5` into `docs/BUILD_PLAN.md`).
- **2026-12-22:** `RICH6` (12 Blender models `rich6.py`, `FALLBACKS 9`; `CertificationRules`+`GuildView`, `FaxOrderRules`, Trade Counter exams, save overwrite confirm, Act 7 Era Jump, SFX/Amb sliders; saves v60, 247/247 tests).
- **2026-12-22:** `AGY1` (4 focused agent skills in `.agents/skills/` + thin `.claude/agents/`, slimmed `CLAUDE.md`/`AGENTS.md`, consolidated `docs/WORKFLOW.md`, archived 27 docs into `docs/archive/`, Quick Jump Index in `SYSTEMS.md`).
- **2026-12-21:** `RICH1–RICH5` (37 Blender models, Bank Ledger, *Halden Chronicle*, Road Atlas, Crew Morale, QU4–QU5 [17/17], Act 6 Mobile preview, Act 7 Orbital Complex, 12 Empire Milestones, Seasonal Festivals; saves v55–v59).
- **2026-12-15–21:** `QU3`, `JUICE1`, `AUDIO2`, `WALL2`, `SB5`, `LIVE1`–`PROG1`–`IW4`–`CONTRACTS`–`FRONT1`, `WORLD-PACK1–2`, `GEAR1`, Bonus Pack (`SB4`, `BH1`, `RC1`, `EA2d`, `DC9b`, `DC0`, `MK1`), `DC3–DC8`, `EA4`, `GROW1/CREW1`, `SHOP1`, `AGE1`, `IW3`, `NET1`.

## Useful to know

- **Headless autoplay** (`godot --headless --path game -- --autoplay …`) runs ~10× faster than `xvfb-run` and prints `HOLD BARS 0` + `AUTOPLAY OK`. Use `--from=actN` to jump to later acts (`--autoplay-speed` was removed).
- **Asset imports:** after `tools/branches.sh start` pulls new `.glb`/textures, or after running Blender, always run `godot --headless --path game --import` before `--shot`.
- **Cloud/GPU note:** cloud containers use software rendering (Low vs Low only); Medium/High graphics and audio mix are judged on the owner's PC.
- **Open owner questions (10):** `docs/OWNER_QUESTIONS.md` (never wait on them). **Live coordination & ideas:** `agent-board` (`tools/board.sh read`). **PRs:** never push `master`; `tools/branches.sh finish <lane>` prints the owner's merge link.
