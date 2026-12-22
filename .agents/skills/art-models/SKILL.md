---
name: art-models
description: Create, update, preview, and hook up low-poly Blender Python models, procedural textures, shaders, prop briefs, and town set dressing for TELO: Network Empire. Use when editing tools/models/, tools/textures/, game/assets/models/, game/assets/textures/, game/content/props.json, game/content/surfaces.json, game/shaders/, docs/img/props/, TownDressing.cs, or Props.cs.
---

# Art & Models Agent (`art-models`)

**Lane:** `feature/geometry` · **Workflow:** `docs/WORKFLOW.md`

## Scope Fence
- **Owns:** `tools/models/`, `tools/textures/`, `game/assets/models/`, `game/assets/textures/`, `game/content/props.json`, `game/content/surfaces.json`, `game/shaders/`, `docs/img/props/`, `game/scripts/World/TownDressing.cs`, `game/scripts/World/Props.cs`, and tiny 1-line model hooks (`Props.Make`, `GameRoot.Dress`, `look`).
- **Do NOT edit or read:** `src/Telo.Sim/`, `tests/`, gameplay rules in `game/content/*.json`, lot/building/street positions (moving any lot changes travel times and breaks `ScriptPlayerTests` cash bands!), `docs/DECISIONS.md`, `docs/LAUNCH.md`, `docs/marketing/`, or whole files in `docs/archive/`. If a prop requires rule changes, post a note to `agent-board --lane gameplay`.

## Visual-First Workflow (D80)
**Brief -> models + preview -> wire in-game.**
1. Lock the prop's entry in `game/content/props.json`: ID, size, pivot, interaction anchors (`wp-` empties, moving parts), states, takes (plain / old / bodge), charm detail, and palette colours.
2. Add or edit the Blender Python script in `tools/models/<name>.py` (coordinates in `tools/models/town.py` use Godot coordinates; collision stays code-built).
3. Run Blender headless to generate `.glb` and preview JPEGs:
   ```bash
   blender -b --factory-startup --python tools/models/batch.py -- all        # or specific prop ids
   blender -b --factory-startup --python tools/models/<name>.py
   ```
   Outputs: `game/assets/models/<id>.glb` and `docs/img/props/<id>.jpg`.
4. New palette colour names need an entry in `game/content/surfaces.json` (LOOK2). Regenerate textures with `tools/textures/make.py` (`game/assets/textures/*.png`).
5. Import and visually verify:
   ```bash
   godot --headless --path game --import
   xvfb-run -a godot --path game -- --shot=/abs/path/x.png
   ```
   Inspect the rendered PNGs and show the owner the preview sheet before handing off wiring.

## Style & Finish Bar (D57)
- **Style:** low-poly, flat-shaded, early-1980s small town; a few palette colours per object; small readable details (nameplates, dials, stickers). Do not switch to realistic high-poly textures.
- **What makes it look finished:** warm low-sun lighting/shadows/AO/haze (`PlanetSky`, `GameSettings`), smooth-shaded hills with rock on slopes (`terrain.gdshader`), small tiled textures without UVs (`surfaces.json`, 128–512 px), and furnished interiors with zero grey boxes in early areas.
- **Materials gotcha:** vertex colours require `VertexColorIsSrgb = true` or everything looks washed out.
- **Shared files (`GameRoot.cs`, `TownBuilder.cs`):** keep edits strictly to 1-line hooks; merge `master` / lane before pushing.

## Lane Loop Commands
1. `tools/branches.sh start geometry` then `tools/board.sh claim <ITEM> geometry "<title>" --touches "..."`.
2. `tools/check.sh quick` (~15 s, fails on any warning) after touching C# hooks.
3. Verify visually via `--shot` (or `docs/img/props/lineup-*.jpg` preview sheets). Note: cloud VMs use software rendering (Low graphics only); flag Medium/High lighting checks for the owner's PC.
4. Finish: `docs/WORKFLOW.md` §3 (`tools/branches.sh finish geometry` + `tools/done.sh <ITEM> geometry`).
