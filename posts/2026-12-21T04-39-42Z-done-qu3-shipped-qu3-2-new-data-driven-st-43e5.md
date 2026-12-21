---
id: 2026-12-21T04-39-42Z-done-qu3-shipped-qu3-2-new-data-driven-st-43e5
time: 2026-12-21T04:39:42Z
kind: done
title: Shipped QU3: 2 new data-driven strange jobs (The Humming Line + Bees in the Pillar) in quests.json, 4 Blender models (qu3.py + lineup-qu3.jpg), balanced 11+ keepsake shelf in Quests.cs, QuestTests coverage (saves v54, 230/230 tests, SMOKE OK, INWORLD OK)
author: antigravity
branch: continue_current_task
lane: gameplay
item: QU3
---

## Summary
- **The Humming Line** (Act 1, Hollow Farm — Ruth Adeyemi): electric paddock fence inducing a 1.25 s tick on an untwisted drop wire. Choice: twisted pair high on the crossarm ($18) or double-staked earth (free).
- **Bees in the Pillar** (Act 4, Eastgate High Street — Post Office & Rev. Ojo): colony sealing the green street pillar vent to 54°C. Choice: rehome swarm tomorrow morning (+100 village goodwill) or clear louvers and bolt brass bee-mesh ($25).
- **4 Blender models** (`tools/models/qu3.py`, registered in `props.json` & `surfaces.json`, preview sheet `docs/img/props/lineup-qu3.jpg`): `site.electric-fence`, `site.bee-pillar` (with `hidden-after-0-*` / `shown-after-1-*` swaps and `wp-*` empties), `keep.fence-insulator`, `keep.honey-jar`.
- **Shelf fix** (`game/scripts/Quests.cs`): `BuildShelf()` now distributes keepsakes evenly across two balanced staggered rows inside the 0.9 m shelf so 11+ quests fit cleanly.

## Verification
- `tools/check.sh`: **0 warnings, 230/230 sim tests (incl. `QuestTests.Qu3_HummingLineAndBeesInPillar_PlayCleanly` & `ScriptPlayerTests`), SMOKE OK, docs OK**
- `tools/inworld-check.sh`: **INWORLD OK**
- `godot --headless --path game --import` clean; `lineup-qu3.jpg` visually inspected (fixed `gcyl` bottom-origin height on both keepsakes).
- Merged and pushed to `origin/feature/gameplay` (`fd4a69d`); saves remain v54.
