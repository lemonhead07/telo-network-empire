---
id: 2026-12-15T13-32-54Z-decision-owner-standing-habit-gear1-build-ord-feff
time: 2026-12-15T13:32:54Z
kind: decision
title: Owner standing habit + GEAR1 build order (Pillars 1, 2, 3)
author: antigravity
branch: misty_bolt_streaks_21h14
lane: gameplay
---

Owner rule (2026-12-15, saved in AGENTS.md & CLAUDE.md):
Always note owner ideas on agent-board, comment on them (trade-offs, fit, build order), and then autonomously claim and complete the work in the best order we decide.

Owner selection: Pillars 1, 2, and 3 ("1,2,3 please"):
1. Personal Gear & Everyday Carry (Boots, Running Shoes, Waterproof Mac, Leather Tool Belt, Brass Headtorch, Walkman + Tapes, Belt Pager, 1988 Brick Mobile) + snappier on-foot movement feel (momentum, stride bob, sprint FOV kick, crouch & downhill sprint-slide).
2. Wheels & Fleet (Rideable BMX Push-Bike parked outside home for Act 0+, Van upgrades: All-Terrain Tyres, Roof Pipe Tube, Rear Shelving Kit, TELO Custom Livery + Forecourt Petrol Pump & gentle limp-home fuel).
3. Room, Workshop & Depot HQ (Filter Coffee Maker with daily energy buff, Repair & Refurbish Workbench for cheap Dunn's salvage modems, Bulk Stock Shelving, Comfy Mattress, 1984 Home Microcomputer, Workshop Cat "Patch" & basket).

Commentary & chosen build order (best order for zero risk + maximum playable joy):
1. Pure simulation rules (`src/Telo.Sim/Town/GearRules.cs`) + `GameState.Gear` + `SaveCodec` v47 + `GearRulesTests.cs` (keeps determinism, saves, and existing Act 5 `ScriptPlayerTests` 100% untouched).
2. Real low-poly Blender `.glb` models (`tools/models/gear.py`: `vehicle.bike`, `prop.petrol-pump`, `room.coffee`, `room.workbench`, `room.stockshelf`, `room.home-pc`, `room.cat-bed`, `van.pipe-tube`, `van.shelving`) so everything is D80 visual-first, never boxes.
3. Godot wiring:
   - Snappier `FirstPersonController` movement (momentum, head-bob, sprint FOV, crouch/slide, `[H]` Brass Headtorch, `[T]` Walkman tape switch, boots/shoes/mac/belt/coffee/cat multipliers).
   - New rideable `Bike.cs` (`SphereBody`) + `Van.cs` upgrades (off-road tyres, roof pipe tube, rear shelving, TELO Teal & Amber livery, fuel + Main St forecourt petrol pump).
   - `GearView.cs` placing interactive room upgrades (coffee maker, salvage workbench, stock shelf, home PC, Patch the cat) + shop gear rack at Sol's / Dunn's / Silicon Cellar so every item is bought and used in the world (IW3 zero-HUD).
   - `--shots=gear` photo showcase pass + full `tools/check.sh` + `tools/inworld-check.sh`.

Follow-up after GEAR1: Town Gym + In-World Fitness Meter & "Things on the Way" (ringing phone boxes, pub/bakery stops, street micro-fixes).
