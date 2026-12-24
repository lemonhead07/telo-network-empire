---
id: 2026-12-24T00-59-29Z-idea-ground1-softer-less-flat-ground-terr-92ea
time: 2026-12-24T00:59:29Z
kind: idea
title: GROUND1: Softer, less flat ground (terrain shader seams, micro-normal relief, grass texture & tufts)
author: antigravity
branch: gameplay/full3-5
lane: geometry
---

Owner prompt (2026-12-23): "Could we make the ground less flat? So it doesn't feel as sharp on screen?"

Visual diagnosis from current renders (install.jpg, millbrook-hill.jpg, town-gold.jpg, main-1232x706.jpg):
1. Sharp jagged triangle biome cutouts in terrain.gdshader:
   - Line 52 adds (w1, w2, 1-w1-w2) to barycentric slots (x,y,z), which differ in order across shared triangle edges, slicing sand/forest/grass borders into razor-sharp geometric polygons.
   - smoothstep(m - 0.05, m, b) snaps borders over a tiny 0.05 band, and rock slope transition (0.75..0.80) is also overly abrupt.
2. Zero normal perturbation on terrain & surfaces:
   - terrain.gdshader never perturbs NORMAL and uses specular 0.3 everywhere, making level terrain reflect flat plastic light and 16 m hill triangles show faceted shading seams (CreaseCos = 0.82).
   - surface.gdshader only multiplies ALBEDO without subtle normal relief, leaving lawns, asphalt, paving, and concrete completely flat.
3. Ruler-sharp flat town lawns & sparse ground cover:
   - surfaces.json maps "grass" to the "carpet" texture; TownDressing lawn stripes have sharp flat contrast; PlanetBuilder.Scatter places only trees/cacti/rocks with no low grass tufts or ground cover.

Design & trade-offs:
- Keep TELO's crisp low-poly 1980s charm (D57) — no photoreal muddiness, zero physics/collision changes, zero impact on ScriptPlayerTests or building positions.
- Build order (all geometry lane, built atop FULL1 on feature/geometry):
  1. Terrain shader (terrain.gdshader + earth.gdshader + PlanetBuilder.cs): biome-ID-keyed continuous world-space warping (zero triangle-edge cuts), wider organic feathering, multi-scale world-space normal perturbation (macro hillock roll + turf/soil relief), lower matte grass specular, softer rock slope blending, gentler CreaseCos (0.72).
  2. Surfaces & lawns (surface.gdshader + Surfaces.cs + surfaces.json + tools/textures/make.py + TownDressing.cs): dedicated organic grass detail texture, subtle derivative/offset micro-normal relief & gentle macro-variation in surface.gdshader, softer mown lawn stripe contrast.
  3. Ground cover silhouettes (PlanetBuilder.cs + TownDressing.cs): lightweight non-colliding MultiMesh grass/heather tufts (and verge wildflowers) with tight visibility cull range so ground-to-horizon and ground-to-fence silhouettes feel grounded and soft.
