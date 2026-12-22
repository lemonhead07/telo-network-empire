---
name: main-game
description: Develop, debug, test, and wire gameplay features, pure C# simulation rules, Godot 4.7 C# presentation scripts, content JSON, and xUnit tests for TELO: Network Empire. Use when editing src/Telo.Sim/, game/scripts/, game/content/ (except props/surfaces), or tests/Telo.Sim.Tests/.
---

# Main Game Agent (`main-game`)

**Lane:** `feature/gameplay` · **Workflow:** `docs/WORKFLOW.md`

## Scope Fence
- **Owns:** `src/Telo.Sim/`, `game/scripts/` (except `Audio/`, `World/TownDressing.cs`, `World/Props.cs`), `game/content/*.json` (gameplay data), `tests/Telo.Sim.Tests/`.
- **Do NOT edit or read:** `tools/models/`, `tools/textures/`, `tools/press/`, `docs/marketing/`, `docs/LAUNCH.md`, `docs/AUDIO_PIPELINE.md`, or whole files inside `docs/archive/`. If a feature needs a new `.glb` model or audio override, use a placeholder/synth fallback and post a note to `agent-board` for `art-models` or `media-launch`.

## Codebase Layout
```text
src/Telo.Sim/          Pure C# net8.0 sim. ALL rules live here (Simulation.cs facade, GameState.cs).
tests/Telo.Sim.Tests/  xUnit tests loading real game/content/*.json (incl. ScriptPlayerTests, PurityTests).
game/content/*.json    Data: acts, ages, announcements, almanac, assemblies, cables, catalogue, directory,
                       dreams, installs, lots, places, plot, premises, products, projects, quests, travel, work.
game/scripts/
  GameRoot.cs          Composition root (hot shared file — keep edits minimal & scoped).
  UI/                  WorldScreen / HeldPaper views, TierStyle (paper/terminal/db/dashboard), Hud, PhoneView, PipTips.
  World/               PlanetBuilder, PlanetSky, TownBuilder (hot file), RoomBuilder, SwitchboardStation, WalkMap.
  Player/              SphereBody (planet gravity) -> FirstPersonController, Van.
  Dev/                 Dev-only tools: --smoke, --shot(s), --autoplay, --from, Showroom.
```

## Pure Sim & Architecture Non-Negotiables
- **`src/Telo.Sim` is pure:** no `Godot`, no file I/O, no `DateTime.Now`, no `System.Random` — use `Core/DetRng` (same seed = same game; `PurityTests` enforces).
- **Rules in sim, never in `game/`:** Godot scripts show state and send actions; outcomes live in `Telo.Sim`.
- **Data-driven & stable IDs:** new acts, tech, stages, products, quests, and people go in `game/content/*.json` with stable camelCase string IDs. `ContentDb.Validate()` must catch bad refs. Never rename shipped IDs (saves reference them).
- **Every improvement creates a new problem:** every work stage after the first sets `newProblem` (test-enforced).
- **Failure never blocks progress:** costs time, money, or satisfaction — never fail screens. Chaos/hurried options leave latent defects. Delegation is 80–90% accurate (mistakes surface later).
- **Saves:** versioned JSON of `GameState` only. Bump `GameState.CurrentVersion` and add a migration in `SaveCodec` whenever the shape changes. Derived state is recomputed on load.
- **Act gates:** never add a project, page, or act gate without verifying `ScriptPlayerTests` still passes (checked by `tools/check.sh`).
- **Notifications:** milestones and errors only (`state.Emit(...)`).

## Planet & In-World Rules (D51)
- **Sphere truth:** `src/Telo.Sim/Planet/PlanetGen.cs` (`Height`, `BiomeAt`, `Sites`, `SurfaceDistance`). Pure maths, no trig. Sim positions are unit-sphere directions (`V3`). Seed `1983` (`GameRoot.DefaultSeed`), radius `PlanetGen.DefaultRadiusM` (2.5 km — don't change casually).
- **Gravity:** "down" is toward world origin. Movers derive from `SphereBody` (`MoveOnPlanet`, `AlignToPlanet`, `PlaceAt`). Never assume `+Y` is up outside a building's local space. Place surface items one-by-one via `TownBuilder.Place(gen, eastM, southM, yawDeg, lift)`. New towns need a `Site` in `PlanetGen`.
- **No floating menus (D51):** camera is always the player's (no lean-in, no frozen walk), crosshair is the only cursor, clock never stops for UI (except Esc pause & sleep dreams). Fixed screens use `WorldScreen`; portable reading uses `HeldPaper` (`Hands.cs`); words go on PIP's phone (`PipTips.cs`). Zero floating markers (`tools/inworld-check.sh` must print `INWORLD OK`).

## Godot 4.7 C# Gotchas
- Godot-derived C# classes must be `partial`.
- A class named `Sky` clashes with `Godot.Sky` (ours is `PlanetSky`).
- Vertex colours need `VertexColorIsSrgb = true` or meshes wash out.
- `LookAt` fails when up vector is parallel to view direction.
- Use `SetAnchorsAndOffsetsPreset`, not `SetAnchorsPreset`, for full-screen `Control`s.
- Content JSON & enum strings are camelCase (`"mode": "delegated"`).
- Exported builds require `include_filter="content/*.json"` (already in `export_presets.cfg`).
- `--smoke` and `--shot` set `GameRoot._ignoreHours` and `_kitEverywhere`; tests needing real time-of-day or kit rules must reset them.
- Economy prices/wages/fees are first passes; keep a fully connected town profitable.

## Compact Quality Bar
- **Depth rules (R1–R10):** (R1) real daily choice; (R2) one visible moving bottleneck; (R3) snowball brakes + player levers; (R4) old kit scales but ages; (R5) network worth > its lines (call ties); (R6) wave demand; (R7) new kit dear then cheap; (R8) rhythm at every scale; (R9) readable rival counter-moves; (R10) choices show later as named people.
- **Hands-on craft:** do it where it happens · thing in your hands · verb on a part (`fasten`, `run`, `test`, `connect`, `carry`, `wait`, `hand over`, `climb`, `remove`) · visible lasting change · tests tell you something · waits are visible · zero bare progress bars.
- **Tone & trade words:** wry, warm, bureaucratic comedy; fictionalise trademarks ("NezTel", "the touchscreen phone"). Use Australian trade words from `docs/GLOSSARY.md` (pillar, pit, lead-in, easement, A/B legs), adding a one-line `PipTips.Words` tip for each new term.

## Dev Loop Commands
1. `tools/branches.sh start gameplay` then `tools/board.sh claim <ITEM> gameplay "<title>" --touches "..."`.
2. State one line: `"This session: X. Done when: Y. Serves: R?."` Read only the needed section of `docs/SYSTEMS.md` via its Quick Jump Index (use `view_file` line range — never load the whole file).
3. Build step-by-step: `tools/check.sh quick` (~15 s, fails on any warning) after edits.
4. Visual check: `xvfb-run -a godot --path game -- --shot=/abs/path/x.png` (or without `xvfb-run` locally) and inspect the PNG.
5. Before committing sim-rule changes: `tools/check.sh` (~80 s: build + `dotnet test tests/Telo.Sim.Tests` + `--smoke` + docs check). Note: .NET 8 SDK cannot read `Telo.slnx`.
6. Finish: `docs/WORKFLOW.md` §3 (`tools/branches.sh finish gameplay` + `tools/done.sh <ITEM> gameplay`).
