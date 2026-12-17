# After launch (Post-Early Access Roadmap)

*Genuine unbuilt post-Early Access work. Items that were pulled forward and shipped before launch (`IW3`, `EA4`, `DC3–DC9b`, `DC0`, `FX1`, `SB4`, `BH1`, `RC1`, `EA2d` mobile masts preview, `GEAR1`, `WORLD-PACK1`, `WORLD-PACK2`) have been removed from here and recorded in `docs/archive/BUILD_PLAN_DONE.md` and `docs/archive/SESSION_LOG.md`. When an item below is picked up, promote its Definition-of-Ready write-up into `docs/BUILD_PLAN.md`.*

## 1. World, Roads & New Towns (Act 6+)

- **RD2** `[Idea → Dev, gameplay lane]` **Roads that follow the land.** Deterministic graded road routing (max 10% grade: Highmoor gets hairpins) and proper junctions so new settlements join the network rather than running spokes from town centre. Plan: `docs/TOWNS_AND_ROADS.md` §4C. Check Q1/Q4.
- **RD3** `[Idea → Dev]` **Places from a recipe.** Data-driven towns (placement rule + street template + named households in `lots.json` + project) to populate Act 6 mobile coverage (Meridian, new coastal/hill settlements). Plan: `docs/TOWNS_AND_ROADS.md` §4D & §6. Check Q2/Q4.
- **ACT6-MOBILE** `[Idea → Dev]` **Full Act 6 Mobile Network.** Builds on shipped `EA2d` hilltop masts (`Net/MastCoverage.cs` + `World/MastView.cs`): mobile subscribers, roaming/handover faults, spectrum auction against NezTel, phone shop (`shop.phone-shop` already modelled in `modern.py`), and Act 6 economy re-balance (currently `$297k` vs `$300k` cap).
- **ACT7-ORBIT** `[Idea → Dev]` **Act 7 Satellites & Ending.** Launch pad, rocket, ground dish, satellite coverage (`space.*` models already in `modern.py`), Nez/Blackout story resolution (`BOOKINGS_AND_NEZTEL.md`).

## 2. Deepening Existing Systems (Free Updates)

- **IW4** `[Idea → Dev]` **Story events delivered by things.** Route each `EventKind` through a physical object (letter on the mat, fax roll, knock at the door, radio broadcast, phone text) instead of defaulting to the phone.
- **WALL2** `[Dev]` **The wall grows up.** Memory wall & line plan on green-text terminal pages (Act 2+), Planning Room copy at Halden (Act 5), and DC4 pin board reading `NetPlan` live.
- **SB5** `[Dev]` **The frame's long life.** Recovering dead jumpers from churned customers, cable capacity exhaustion alerts, staff landing cables & pair changes, frame twists (mouse nest, blown lamp), cards moving onto the Board's terminal in Act 2 and digital switch panel in Acts 3–4. Pairs with shipped `RC1`.
- **QU3** `[Dev]` **More strange jobs.** Additional side quests from `STRANGE_JOBS.md` §5 (two per free update), ideally data-only in `quests.json`.
- **CONTRACTS** `[Idea → Dev]` **Commercial contracts & tenders (`DEPTH.md` §5 Option A).** Banks, colleges, shipping companies and council offer act-sized bespoke builds (lump sum + monthly SLA + soft deadline) to add high-stakes choices in Acts 3–5.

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
