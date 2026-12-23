# After launch (Post-Early Access Roadmap)

*Genuine unbuilt post-Early Access work. Shipped items (`IW3`, `IW4`, `CONTRACTS`, `WALL2`, `SB5`, `EA4`, `DC3–DC9b`, `DC0`, `FX1`, `SB4`, `BH1`, `RC1`, `EA2d`, `GEAR1`, `WORLD-PACK1–2`, `LIVE1`, `PROG1`, `QU3–QU5`, `RICH1–RICH6`) live in `docs/archive/BUILD_PLAN_DONE.md` and `docs/archive/SESSION_LOG.md`. Acts 6–8 gameplay & 0-fallback visuals were promoted into `docs/BUILD_PLAN.md` (`FULL1–FULL4`, 2026-12-23).*

## 1. World, Roads & New Towns Expansion

- **RD2** `[Idea → Dev, gameplay lane]` **Roads that follow the land.** Deterministic graded road routing (max 10% grade: Highmoor gets hairpins) and proper junctions so new settlements join the network rather than running spokes from town centre. Plan: `docs/archive/TOWNS_AND_ROADS.md` §4C. Check Q1/Q4.
- **RD3** `[Idea → Dev]` **Places from a recipe.** Data-driven towns (placement rule + street template + named households in `lots.json` + project) to populate extra regions (Meridian, new coastal/hill settlements). Plan: `docs/archive/TOWNS_AND_ROADS.md` §4D & §6. Check Q2/Q4.

## 2. Deepening Existing Craft (Free Updates)

- **CRAFT-POLISH** `[Dev]` **Wall-mounted installs & indoor business repairs.** Remaining `JOB1`/`HO4`/`FIT1` leftovers from `docs/IDEAS.md`: wall/socket install steps instead of rug boxes, pub/surgery/Sol's indoor repairs, mid-repair save persistence, and test set at house sockets & street pillars.

## 3. Tech Tree & Unified Spine Track

*Replaces `work.json` with a full data-driven tech tree (`docs/TECH_TREE.md`) and unifies player/bot/Nez actions (`docs/NEZ_AND_THE_SPINE.md`).*

- **SPINE-1** `[Dev]` **Doors through `Actions`** (`GameRoot.LotAction` delegates to `Actions.For` so player, bot and Nez share one action list).
- **SPINE-2** `[Dev]` **NezTel naming & contact** (D36): replace remaining "national phone monopoly" strings with NezTel; drive/fly to Nadir where Nez's actor runs weekly connections through `Actions`.
- **SPINE-3** `[Dev]` **Pin tickets by hand** (take tickets off the rail onto hourly timesheet columns, including staff columns) & **installs/orders as `assemblies.json`**.
- **TT1** `[Dev]` **Tree schema over `work.json`** (`game/content/tree/*.json`, each task carries `chain` + `step` id; `ContentDb.Validate()` checks every automated step had a manual stage, D67). Spec: `TECH_TREE.md` §0–§2.
- **TT2** `[Dev]` **Tree rules** (`Tree/TreeRules.cs`, `Work/TaskRules.cs`: unlocks from recalls/conditions, grants, automated stage wear without upkeep).
- **TT3–TT8** `[Dev]` **Tree in the world & branch tiers:** tech nodes on PIP's Almanac, people/money nodes in notebook, Field / Customers / Money / Sight / People / Room / Community branches Tier 1–2 + balance pass.

## 4. Shop Days (Optional Clock Rework — `docs/SHOP_DAYS.md`)

*Deferred past Early Access because changing the shift clock affects every pace test.*

- **SD3** `[Dev]` **The Clue Card** (phone page + corkboard card showing plot chapters with progressive nudge/answer hints after stuck shifts).
- **SD4–SD10** `[Idea → Dev]` Walk-in counter at 1 Main Street, biscuit tin → cash register, week/month shifts, shop assistant, pub/council chamber, second shop (`SHOP_DAYS.md` §10).

## 5. Technical Hygiene (Post-Launch)

- **Split `GameRoot.cs`** into feature-grouped files/controllers and move world-pack placements into data JSON (so adding world content never requires editing 1,000-line C# files).
- **Localisation tables** (Q29: extract sim/UI strings into keyed translation files when additional languages are commissioned).
- **Git history PNG trim** (old pre-CU3 PNG previews in git history; run once no PRs are open).
