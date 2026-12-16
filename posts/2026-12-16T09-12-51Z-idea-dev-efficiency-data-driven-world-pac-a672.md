---
id: 2026-12-16T09-12-51Z-idea-dev-efficiency-data-driven-world-pac-a672
time: 2026-12-16T09:12:51Z
kind: idea
title: Dev efficiency, data-driven world packs & multi-axis game pace boosts
author: antigravity
branch: cleanup_docs_and_todos
lane: gameplay
---

Audit takeaways from DOC-CLEANUP (2026-12-16):

1. Dev-speed architecture boosts (fill out the world 5-10x faster):
   - Data-driven World Pack placements (`game/content/world_props.json` + generic `WorldPropSpawner.cs`): WorldPackView (954 lines) + WorldPack2View (503 lines) + GearView (482 lines) currently hardcode coordinates/colliders/prompts in C#. Moving static landmarks, wonder plaques, tea-vans, salvage spots, and town-investment visuals into JSON cuts new world packs from ~1,000 lines of C# to pure JSON + Blender models.
   - Decompose `GameRoot.cs` (1,338 lines) + `partial class GameRoot` sprawl (35+ partials sharing private fields) into a tiny `GameContext` + clean feature controllers so parallel lanes/agents stop colliding on hot files.
   - Unify Blender asset pipeline (`tools/models/town.py` is 2,361 lines; 19 separate scripts): add a single `tools/models/pack_builder.py` CLI that validates `props.json` + `surfaces.json` + runs Blender + `godot --import` in one command, catching missing surface colours automatically before opening Godot.
   - Fast targeted test loop: `dotnet test --filter <TestClass>` (~3s vs full suite) during inner loops; reserve `ScriptPlayerTests` for pre-commit.

2. Filling out the world with high-leverage "things to do":
   - Noticeboard Micro-Contracts / Daily Errands (data-driven JSON template: deliver a spare reel, tune an aerial, check a pub jukebox, drop off leaflets) — 100% data, reuses existing verbs/NPCs/wonders, gives every drive a side stop.
   - Ambient Living World Loops: scheduled Route 42 bus / post van / milk float moving along `RoadNet` splines (already modelled in WORLD-PACK1!), seasonal/weekly Market Day & Village Fete toggle (fete tent & stalls already modelled!), and interactive street chatter with `Walkers` (poach NezTel lines, book visits on the spot).
   - Collectible/Trophy Loops tied to existing props: 80s cassette tapes hidden at Wonders/shops for the Walkman (`GEAR1`), vintage phone/modem museum shelf in the HQ/Data Centre, and photo/survey spots at the Highmoor telescope & viewpoints.

3. Accelerating game pace in different ways (player-controlled, zero-chore):
   - Travel acceleration ladder: Walk/Run (+Gym/Shoes) -> BMX (Act 0) -> Van + Alf's Tune-Up + 4x4 Hill Rig -> Harbour Motor Launch (instant crossing) -> **Remote Dispatch & Fast Loops** (use Brick Mobile/Pager/Phone Boxes to check answering machine remotely, dispatch crews/Jory from the road, and fax/phone parts orders to Gorse's Yard so Act 3-5 stops forcing return drives home).
   - Work acceleration ladder: Personal skill (Steady Hand `Shift+E` 2x speed, Cherry-Picker Truck -18% holds, Gym + Morning Pump + Coffee buffs) -> **Batching & Overtime** (multi-job van loadout via rear shelving; `[R]` Overtime Surge on hired crews to halve wait days at extra cash + storm defect risk; "Auto-assign morning rail" toggle for trusted staff).
   - Progression acceleration: Loosen linear `requiresProjects` chains into parallel branches (choose village order or side contracts to fund big builds faster) + explicit Fast-Forward / "Skip to next booking or morning" watch/desk interaction so slow Act 4-5 stretches never drag.
