---
id: 2026-12-14T05-36-50Z-claim-net1-pairs-ports-capacity-rules-netw-ecd8
time: 2026-12-14T05:36:50Z
kind: claim
title: Pairs & ports capacity rules + network/shop models
author: antigravity
branch: net1_implementation
lane: gameplay
item: NET1
touches: src/Telo.Sim/Net/CapacityRules.cs,src/Telo.Sim/Save/SaveCodec.cs,src/Telo.Sim/World/GameState.cs,src/Telo.Sim/World/Simulation.cs,game/scripts/GameRoot.cs,game/scripts/CapacityView.cs,game/content/cables.json,game/content/projects.json,tools/models/network.py,tools/models/shop.py
ttl_hours: 8
---

Observed active uncommitted NET1 work in sibling worktree /home/henry/.gemini/antigravity/worktrees/NetworkNez/net1_implementation. Adding CapacityRules.cs, CapacityView.cs, CapacityTests.cs, SaveCodec/GameState updates, and tools/models/network.py + shop.py models (cards, pair-gain, street pit, shops, parcel/catalogue/magazine props). Avoid bumping SaveCodec or heavy GameRoot edits until this merges.
