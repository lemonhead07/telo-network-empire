---
id: 2026-12-17T12-12-36Z-idea-visual-readability-pass-progressive-aa11
time: 2026-12-17T12:12:36Z
kind: idea
title: Visual readability pass & progressive story/gameplay discovery lifecycle (PROG1)
author: antigravity
branch: cleanup_docs_and_todos
lane: gameplay
---

Owner direction (2026-12-17):
"I would like a visual pass, so things the player can read, and gain instructions from to complete tasks or gameplay items, we need to creatively show whats next, instead of having the whole game in from day 1, it would be cool to discover/uncover/progress through the plot/story/tasks in the game, so the gameplay lifecycle is active"

Design commentary & trade-offs:
- Right now Day 1 dumps every room wall tool (Ticket Rail, Calendar, Timesheet, Line Plan, full 7-Act Memory Wall) and every town side-system (Gym, Errands, Bus Stops, Saturday Market, Civic Fund, Tapes) onto the player before they've even played their first answering machine message.
- Meanwhile `plot.json` already has 16 story chapters, but players never see a readable chapter/instruction board or an in-world manual that grows with them.
- Trade-off to guard: never break `ScriptPlayerTests`, `TreeTests`, or save compatibility. All progressive discovery gates derive purely from `Plot.Index(s, c)` and `s.ActIndex` (no mandatory save migration needed, works on old & new saves), and core Act 0-5 bot actions stay completely unblocked.

Chosen build order (PROG1):
1. D80 Blender models (`tools/models/story.py`): `room.story-board` (door-side corkboard + brass lamp), `room.field-manual` (desk ring-binder), `room.guide-plaque` (laminated station quick-ref card).
2. Pure C# sim (`src/Telo.Sim/Town/StoryGuideRules.cs` + `StoryGuideTests.cs`): step-by-step plain-English chapter guides for all 16 chapters, progressive room/world unlock queries (`IsRoomToolVisible`, `IsWorldFeatureUnlocked`), and progressive `UnlockedManualPages` that never spoil future acts.
3. Godot in-world visual pass (`game/scripts/StoryBoardView.cs` + `MemoryWall.cs` + `WorldPackView.cs` + `LivingWorldView.cs` + `GameRoot.cs`):
   - Crisp readable live "WHAT'S NEXT" Story & Instruction Board by the front door (`[E]` read/flip unlocked Field Manual pages, `[R]` get a plain hint).
   - Progressive reveal of room tools (Answering Machine -> Switchboard Quick-Ref -> Ticket Rail & Calendar -> Line Plan, Timesheet & Memory Wall) + Memory Wall fog-of-discovery (`???` sealed envelopes for acts > Act+1).
   - Warm diegetic guidance lamp (`NextBeacon`) highlighting whichever station in your room needs attention right now (zero floating HUD, INWORLD OK).
   - Laminated Quick-Ref plaques at the Switchboard & Van Tailboard.
   - Town side-systems (Gym, Bus, Errands, Market, Civic Fund, Tapes) unlock smoothly at Ch 6 (The Round) and Act 1+, with `--shots=story` visual verification.
