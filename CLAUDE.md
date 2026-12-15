# CLAUDE.md — TELO: Network Empire

**The owner is not a developer.** Claude does all design, code, models, images and sound. Explain choices in plain language, keep the game runnable at all times, and prefer showing a screenshot over describing code.

**Owner's standing rule (2026-11-25): do what is good for the game and the codebase, not just what is asked.** The owner is racing to market (more games in this category are appearing). Judge every request, the owner's included, by one test: does it get a good early access into players' hands sooner, without leaving mess that slows the next session? If a request would hurt the game, the code, or the speed of builds and tests (CI or the local loop), don't do it as asked: say in one line why, then do the better version. Cut or defer scope rather than cut corners: the tests that guard money, saves and determinism stay; polish, models and nice-to-haves wait until after launch. CI stays cheap: manual or tag-only, never on every push.

**Update (owner, 2026-11-26, D56): polished before anything goes out.** Looking finished (light, land, surfaces, furnished rooms) and real hands-on tasks ("doing something is actually doing something") are now launch work, not after-launch polish: the bar is `docs/POLISH.md`. Models of far places and nice-to-haves still wait. Launch (D77, 2026-12-06, after Valve cancelled February's Next Fest): store page in late December, a devlog every two weeks, the Act 0 demo in the June Next Fest (14–21 Jun 2027), features frozen 1 Jun, early access on Thu 15 Jul 2027, both lanes working at once; the order is "Launch path" at the top of `BUILD_PLAN.md`, the dates and the owner's Steam jobs in `docs/LAUNCH.md`.

**Owner, 2026-12-06 (D78): when you think of gameplay, think of the world visibly developing.** More people in the towns and newer things every act (cars, roofs, shop windows, lamps), shown by crews and animations you can watch, following progress, not the date: `docs/THE_WORLD_GROWS.md`. **And (D79, 2026-12-07) lots to choose from that doesn't all fit:** a calendar of kit, appliances, cables, tools and stores, lines with readings and kit with specs, every job a procedure on things in the world: `docs/THE_CALENDAR.md`.

First-person, open-world telecom business sim, 1983–2035, set on **one small planet** (2.5 km radius, ~16 km lap) that you walk, drive, sail and fly around, and eventually launch satellites from. You start alone wiring a frame in a rented room and end up running infrastructure millions depend on. **The core idea: the job itself changes as you play.** Verbs you do by hand become delegated, then automated, and the interface you see goes from paper to terminal to database to dashboard.

**Every session is either an idea or dev session (`docs/SESSIONS.md`, `/idea` or `/dev` in Claude Code).** If unspecified, take the next unclaimed launch-path item in `docs/BUILD_PLAN.md` (due-sooner lane, `docs/LAUNCH.md` §4; gameplay if undated): claim it on the board, say which in one line, and start (D64). Idea sessions change `docs/` and the board; dev sessions build one item and push new ideas straight to the board (`tools/board.sh post idea ...`). **Standing habit (owner, 2026-12-15):** whenever the owner drops an idea or picks directions, always note it on `agent-board`, add design commentary, then immediately claim and complete the best next task in the order you decide.

**Starting a session:** read the **Git message board** (`tools/board.sh read`, auto-injected in Antigravity and via `tools/branches.sh start`; `docs/BOARD.md`) — respect active claims, inspect relevant notes (`tools/board.sh show <id>`), and claim your task with `tools/board.sh claim` before editing code. Then read `docs/NEXT_SESSION.md`, the **Launch path** in `docs/BUILD_PLAN.md`, and your item. **Before changing a system, read its section in `docs/SYSTEMS.md`** (grep). Index: `docs/README.md`. Open questions (never wait): `docs/OWNER_QUESTIONS.md`. Locked decisions: `docs/DECISIONS.md`. Later acts: `docs/AGES.md` §6.

**Current goal:** early access covering Acts 0–5 on Thu 15 Jul 2027. Act 5 is The Core, a data centre that ends early access (`docs/DATA_CENTRE_DESIGN.md`); mobile is Act 6. Progress past the first hour runs on **projects** (`game/content/projects.json`, `Build/ProjectRules.cs`): gated builds that open streets, villages, services and whole regions; the "what next" line (`Guidance`) points at the next one or at what it waits on. **Never add a project, page or act gate without checking the Act 5 script player still passes** (`ScriptPlayerTests`, run by `tools/check.sh`).

**Branches (2026-11-19): two lanes into `master`, plus `agent-board` (`docs/BRANCHES.md`, `docs/BOARD.md`):** `feature/geometry` for models/looks, `feature/gameplay` for rules/systems, `agent-board` for live claims, ideas and handoffs. Start with `tools/branches.sh start <lane>` and `tools/board.sh claim`; end with `tools/branches.sh finish <lane>` and `tools/board.sh done`. Sessions may push their lane and `agent-board`, never `master`.

## Layout

```
src/Telo.Sim/          Pure C# simulation (net8.0). ALL game rules live here.
tests/Telo.Sim.Tests/  xUnit tests for the sim. Loads the real game/content JSON.
game/                  Godot 4.7 .NET project. The presentation layer: it shows the sim and drives it, but holds no rules.
  content/*.json       Data: acts, announcements, almanac, work (automation stages), premises (Last Mile), lots, products (the catalogue)
  content/tree/*.json  (planned, TECH_TREE.md) One file per tech-tree branch: nodes → tasks → hand-off stages. Replaces work.json
  shaders/*.gdshader   The ground (terrain) and worn earth (earth), LOOK1
  scripts/GameRoot.cs  Composition root: loads content, owns Simulation, builds room, wires views
  scripts/UI/          HUD + in-world screens (the Board's terminal, Almanac, Notebook). TierStyle = paper/terminal/db/dashboard look
  scripts/World/       PlanetBuilder (terrain/ocean/trees), PlanetSky, TownBuilder, RoomBuilder, LowPoly (code-built models), Interactable
  scripts/Player/      SphereBody (planet gravity) → FirstPersonController, Van
  scripts/Dev/         Developer tools, never seen by players: --smoke, --shot(s), --autoplay, --from (parts of GameRoot), the Showroom
docs/                  Design, decisions, build plan, launch; every doc in docs/README.md
```

## Commands

```bash
tools/board.sh read | claim | post | done | show       # shared Git message board (agent-board, docs/BOARD.md)
tools/check.sh quick                                    # the game build, fails on any warning (~15 s): after every change
tools/check.sh                                          # build + sim tests + headless --smoke + docs check (~80 s): before committing a rules change
tools/check.sh docs                                     # the notes' size budgets and links (also: nosmoke, for no Godot)
dotnet test tests/Telo.Sim.Tests                        # sim unit tests alone (the .NET 8 SDK can't read Telo.slnx)
dotnet build game/Telo.Game.csproj                      # compile the game scripts
godot --headless --path game --import                   # first run / after adding assets
godot --headless --path game -- --smoke                 # walk + drive + install + 700 days + save; prints "WORLD OK" and "SMOKE OK", exit 0
godot --path game -- --shot=/abs/path/x.png             # saves x-town, x-install, x-house, x-aerial, x-orbit, x-room ... .png, then quits
xvfb-run -a godot --path game -- --shot=/abs/path/x.png # the same in a cloud session (no screen or graphics card there)
godot --path game                                       # play
godot --editor --path game                              # open editor
blender -b --factory-startup --python tools/models/batch.py -- all   # build every model (or name ids): game/assets/models/<id>.glb, docs/img/props/<id>.jpg, briefs in props.json (then --import)
# more model, look and sound commands: docs/SYSTEMS.md → "Assets and sound" and "The planet"
```

## Testing policy: develop lots, test little

The owner wants fast iteration. **Do not run the test suite or the smoke test after every change.**

- Always: `tools/check.sh quick` (the game build, about 15 s) so the game is never left broken. It fails on any warning: fix warnings as they appear.
- For anything visual: take a `--shot` screenshot and look at it. That is the main check.
- Run `tools/check.sh` (sim tests, `--smoke` and the docs check) only: before a commit that changed rules in `src/Telo.Sim`, before a release/tag, or when asked.
- GitHub Actions: `check.yml` (it runs `tools/check.sh`) is **manual-trigger only**; `release.yml` runs only on a `v*` tag or by hand (Actions → Release → Run workflow → a version like `0.2.0`) and leaves a **draft** release with Linux and Windows zips for the owner to try and publish. Never add `on: push` for branches.
- Add new tests sparingly: one or two per new sim system, for the rules that would be painful to get wrong (determinism, saves, money).

## Non-negotiables

- **`src/Telo.Sim` is pure.** No `Godot` references, no file I/O, no `DateTime.Now`, no `System.Random`; use `Core/DetRng`. Same seed means the same game. There's a test that checks this.
- **Rules live in the sim, never in `game/`.** If a script in `game/` decides an outcome, move that logic into `Telo.Sim` and test it.
- **Data-driven.** New acts, tech, automation stages and Last Mile people go in `game/content/*.json` with stable string IDs. `ContentDb.Validate()` must catch broken references. Never rename a shipped ID, because saves reference them.
- **Every improvement creates a new problem.** Every work stage after the first must set `newProblem` (a test enforces it).
- **Failure costs time, money or satisfaction, never progress.** Minigames use soft clocks with no fail screens. Chaos options (fast, cheap, wrong) leave *latent defects* that surface later.
- **Delegation is 80–90% accurate.** Mistakes are hidden until they surface as defects.
- **Saves are versioned JSON of `GameState` only.** Bump `GameState.CurrentVersion` and add a migration step in `SaveCodec` whenever the shape changes. Derived state is recomputed on load.
- **Notifications are for milestones and errors only.** Use `state.Emit(...)`.
- **Tone:** wry, warm, bureaucratic comedy. Cynical about institutions, never about the people who need the network. Piracy is folk comedy, never instruction. The Last Mile is named people, not a score. Crime is abstract: no real hacking, frequencies or evasion techniques.
- **Don't recreate existing games** or use real company or product trademarks in content. Fictionalise them ("the touchscreen phone", "the national phone monopoly").

## The planet

- `src/Telo.Sim/Planet/PlanetGen.cs` is the truth: `Height(dir)`, `BiomeAt(dir)`, `Sites` (flattened ground for buildings), `SurfaceDistance`. Pure maths, no trig (determinism). Positions in the sim are **directions on the unit sphere** (`V3`).
- **"Down" is toward the world origin.** Anything that moves derives from `SphereBody` (`MoveOnPlanet`, `AlignToPlanet`, `PlaceAt`). Never assume +Y is up outside a building's local space.
- Place things on the surface one by one with `TownBuilder.Place(gen, eastM, southM, yawDeg, lift)`: a long flat object would float off the curve (2 cm at 10 m, 1.3 m at 80 m).
- A new town needs a `Site` in `PlanetGen` (flattens terrain) before buildings go on it.
- One fixed world for now: seed 1983 (`GameRoot.DefaultSeed`). The planet is rebuilt from the save's seed on load.
- Planet size is `PlanetGen.DefaultRadiusM`. The owner chose it for travel time (5 min flight, 12–20 min drive per lap); don't change it casually.
- How the planet is meshed and drawn (cube-sphere chunks, the ground shader, worn earth, the light, graphics settings): `docs/SYSTEMS.md` → "The planet".

## No floating menus: screens live in the world

The owner wants to avoid GUIs. Anything you read or click is the surface of an object in the world.

**Direction (D51, owner 2026-11-26): everything in the world, under the crosshair.** The camera is always the player's (no lean-in, no frozen walk), the crosshair is the only cursor (the centre ray's hit on a fixed screen is the pointer; small paper things like the Notebook and Almanac are picked up and read in your hands, wheel for pages, number keys to choose), the clock never stops for an interface, things show their own state and PIP's words go on the phone (no bubbles, no text under the crosshair, no floating markers), and story arrives as events delivered by things. Only the pause (Esc) is exempt. The rule, a review of every screen and the conversion items IW1–IW4: `docs/IN_WORLD.md`. Since IW1 and IW2 (2026-11-30) paper is read in your hands and the Board's terminal, the title letter and the switchboard are worked by the crosshair; nothing leans in, and only the ▼ $ ! marks still float (IW3). `tools/inworld-check.sh` lists what still breaks the rule. **Anything new is built the new way**, the rack and the pin board included.

- **Placeholders are fine.** The owner wants gameplay first and polish later: boxes with labels are acceptable for new buildings and props.
- How screens work (`WorldScreen`, `HeldPaper`, `Hands.cs`, `ModalView`, the crosshair, the switchboard): `docs/SYSTEMS.md` → "In the world: today's screens".

## Systems

Every built system and how it works (the town and the first hour, the Board and the switchboard, time and people, tickets and staff, installs, kit and faults, pole lines and projects, the Yard, villages, far towns, the ferry, the front door, Halden and the data centre), the sim architecture cheatsheet, and the recipes for adding a tech-tree node or a building minigame are in **`docs/SYSTEMS.md`**, one heading per area. Read the section for what you are about to change before changing it, and update it in the same commit when the system changes.

## Assets: visual-first in Blender, then wire in-game

Decision D80 (2026-12-14, amends D15): **brief → models + preview → implement in-game.**

- **Plan & model first.** Lock the feature's prop list and interaction anchors (`wp-` empties, moving parts) in `props.json`, generate the `.glb` models in **Blender from Python scripts** (`blender -b --python tools/<name>.py`) and show the owner the preview sheet, then wire gameplay straight onto the real models (`godot --headless --path game --import`). Small textures (128–512 px) allowed. **Surfaces** (LOOK2): `game/content/surfaces.json`, keyed by palette colour name; new colours need a line there. Textures: `tools/textures/make.py`. Asset order: `docs/ASSET_LIST.md`.
- **Sim-test escape hatch:** if a risky rule's pace or fun is uncertain, prove it in a quick `Telo.Sim` test before modelling. `LowPoly` boxes remain fine for quick internal scaffolding.
- Style: low-poly, early-1980s small town, a few colours per object, small readable details (nameplate, dial, sticker).
- **Sound is synthesised in code** (EA7): no sound files. How sounds are made, played and checked without ears, and how models line up with code (`tools/models/town.py` in Godot coordinates; collision stays code-built): `docs/SYSTEMS.md` → "Assets and sound".

## Gotchas

- Godot C# classes that derive from Godot types must be `partial`.
- A class named `Sky` clashes with `Godot.Sky`; ours is `PlanetSky`.
- Vertex colours need `VertexColorIsSrgb = true` or everything looks washed out.
- `LookAt` fails when the up vector is parallel to the view direction (e.g. looking straight down at the planet).
- Use `SetAnchorsAndOffsetsPreset`, not `SetAnchorsPreset`, for full-screen Controls (the latter left modals collapsed).
- Content JSON is camelCase and enums are camelCase strings (`"mode": "delegated"`).
- Exported builds need `include_filter="content/*.json"` (already in `export_presets.cfg`).
- The economy has had one rough pass (a test checks a fully connected town with a technician turns a modest profit). Prices, wages and fees are still first guesses.
- `--smoke` and `--shot` set `GameRoot._ignoreHours` and `_kitEverywhere`; a check that depends on the time of day or on kit must set them back itself.
