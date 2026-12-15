---
id: 2026-12-15T13-19-12Z-idea-movement-feel-overhaul-town-gym-prog-7a7c
time: 2026-12-15T13:19:12Z
kind: idea
title: Movement feel overhaul & Town Gym progression
author: antigravity
branch: misty_bolt_streaks_21h14
lane: gameplay
---

Owner idea (2026-12-15): Walking currently feels a bit flat ("if walking is a little lame per say? ... maybe a gym?").

Current state (FirstPersonController.cs / SphereBody.cs):
- Flat binary speed (WalkSpeed 2.8, SprintSpeed 5.2, JumpVelocity 3.8), no acceleration/momentum curve, no head-bob/FOV kick, no crouch/slide/vault/mantle.
- Carrying heavy items (Cargo.cs) already lowers FirstPersonController.Pace — natural hook for strength progression.
- Van arrives later (22 m/s paved / 11 m/s off-road); early game and every last-20m yard/rooftop/hall job is on foot.

Design directions to explore with owner:
1. Immediate movement feel (free baseline for everyone):
   - Momentum/accel curve, subtle stride head-bob, sprint FOV kick, soft landing dip.
   - Crouch, Sprint-Slide (especially fun on sloped town streets/hills on the 2.5km sphere), and Mantle/Vault over low garden fences, kerbs, and porch railings.
2. The Town Gym (1980s small-town weights & athletics room — e.g. Main Street or Community Hall):
   - 100% in-world (IW3): chalkboard Personal Bests on the wall, no HUD bars or RPG menus.
   - Quick tactile rhythm-hold reps (reusing IN2 let-go timing) on 4 stations, capped at ~1-2 sets/day, permanent unlocks (no decay punishment):
     * Treadmill / Track -> faster sprint, Momentum Stride Boost, hill-sprint stamina.
     * Barbell / Deadlift -> Cargo.Pace boost (jog while carrying ladders/cable drums) and carrying 2 items at once.
     * Pull-up Bar / Rope -> faster ladder climbs (HeadLift), higher ledge mantling, snappier wrench/fasten holds.
     * Plyo Box -> stronger jump, fence-hurdle vault, downhill Sprint-Slide boost.
   - Fits TELO world: cheap drop-in coin box or monthly membership, ages across decades (1983 iron plates + cassette deck -> 2000s LED treadmills), neighbours/crew NPCs visit during their daily hours.
3. Optional early-game personal wheels (bridging foot -> Van):
   - Second-hand Push-Bike / BMX (Dunn's Disposals / Act 0-1) or 80s Skateboard for carving paved town streets before/between van stops.

Open questions for owner:
- Preferred tone: grounded & punchy (vaulting fences, carrying two drums, hill slides, BMX) vs arcade-parkour (big jumps, slides everywhere)?
- Should the gym sit right on Main Street in Act 0/1 so players discover it immediately?
