# TELO: Network Empire

*Start by wiring one phone line in 1983. End up running the network a country depends on. The job changes as you play.*

A first-person telecom business sim built in **Godot 4.7 (C#)** on a pure, tested simulation core.

## Play

```bash
godot --path game
```

| Key | Action |
|---|---|
| WASD / mouse | Move / look |
| Shift | Sprint |
| E | Use what you're looking at. **Hold E** for anything that takes time |
| R | The quick, wrong way: bodge a step, thump a repair |
| G | Put down what you're carrying |
| W/S, A/D in the van | Drive / steer. E gets out |
| 0–9 | Work the Board's terminal / held-paper choices |
| Esc | Pause handset (or back a page) |
| F5 / F9 | Save / load |
| F1 | Lists god keys (testing): F2 cash, F3 next day, F4 finish step, F6 next act |
| F | Survey flight on/off (developer tool) |

**The world** is one small planet (2.5 km radius): walk out of your room, take the van down Main Street, drive out to Hollow Farm.

**First minutes:** check PIP's phone and the Story Board in your room, play the answering machine, drive to your first customer, carry the kit from the van, install the line hands-on, then return to your room to jumper them in at the switchboard and throw the test switch.

**After that:** odd jobs, knocking on doors, line cards, hiring Jory and handing over job tickets, the depot, the Board's terminal, catalogue orders, pole lines, upgrades, storms, the Halden data centre, and more (`docs/SYSTEMS.md`).

## Develop

Day to day, run `tools/check.sh quick` (fails on any warning). Before committing sim-rule changes or releases, run the full check (build, sim tests, headless smoke test, and docs check):

```bash
tools/check.sh
```

The same check runs manually on GitHub: Actions tab → **Check** → **Run workflow**.

## Documents & Agent Roles

| File / Folder | What it is |
|---|---|
| [CLAUDE.md](CLAUDE.md) | Universal rules & 4-role agent router (`main-game`, `art-models`, `media-launch`, `design-plan`). Start here |
| [AGENTS.md](AGENTS.md) | Shared Git message board habits & role pointers for AI sessions |
| [.agents/skills/](.agents/skills/) | Focused role skills (single source of truth; wrapped by thin subagents in `.claude/agents/`) |
| [docs/WORKFLOW.md](docs/WORKFLOW.md) | Branches, `agent-board`, session finish checklist, and `tools/done.sh` |
| [docs/NEXT_SESSION.md](docs/NEXT_SESSION.md) | Current lane snapshot and what to do next |
| [docs/BUILD_PLAN.md](docs/BUILD_PLAN.md) | Launch path and open engineering backlog |
| [docs/SYSTEMS.md](docs/SYSTEMS.md) | How every built system works (use its Quick Jump Index) |
| [docs/README.md](docs/README.md) | Map of the 12 active docs by agent role (plus `docs/archive/` index) |
| [docs/archive/TELO_GAMEPLAY_HANDOFF.md](docs/archive/TELO_GAMEPLAY_HANDOFF.md) | Original full vision document (archived for reference/grep) |
