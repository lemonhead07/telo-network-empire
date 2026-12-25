# Build Plan

*What to build, in order: the **launch path** comes first (below), then active items and the engineering backlog. Finished item write-ups live in `archive/BUILD_PLAN_DONE.md`; post-Early Access work lives in `AFTER_LAUNCH.md`. Keep this file under 36 KB (`tools/check.sh docs`).*

## Up next

*Dev sessions take the top unclaimed item (`docs/WORKFLOW.md`) and claim it on `agent-board` (`tools/board.sh claim`). Idea sessions shape new items to the Definition of Ready.*

### Full-game completion: 0-Fallback Visuals + Acts 6–8 → Demo Cut (`D81`, D80)

*Locked in `docs/DECISIONS.md` (`D81`, Owner Option A, 2026-12-23): complete the remaining visuals and Acts 6–8 gameplay first, then cut & polish the smaller Act 0 demo (`DEMO1` already slices Act 0 from the full game via `--demo` / `ActCap = 0`). Visual-first per D80; every slice preserves Acts 0–5 saves, tests, and `INWORLD OK` (D51).*

- **FULL1** `[art-models, feature/geometry]` **Zero Fallbacks + Town Beauty & Act 6–8 Props (1–2 sessions)**
  - **Goal:** Eliminate the last 9 code stand-ins (`FALLBACKS 0`), lift town street/coast surfaces, and ship D80 Blender models for Acts 6–8 before gameplay hooks land.
  - **Brief:** `docs/props/full1.json` (locked sizes, pivots, `wp-*` anchors, colours, charm details, and `keep.party-bell` shelf/wall pivot note).
  - **Where:** `tools/models/full1.py`, `game/assets/models/`, `game/content/props.json`, `game/content/surfaces.json`, `game/scripts/World/TownDressing.cs`, `game/scripts/World/Props.cs`, `docs/img/props/lineup-full1.jpg`.
  - **Props:** Final 9 keepsakes (`keep.branch-slice`, `keep.child-drawing`, `keep.crest-feather`, `keep.crew-thermos`, `keep.joint-jar`, `keep.logbook-page`, `keep.name-plate`, `keep.party-bell`, `keep.shark-tooth`; ~0.18 m, base pivot, shelf-ready charm details); Act 6–8 props (`site.auction-board` 1.8 m town/Meridian spectrum bidding board w/ `wp-bid`, `tool.rf-meter` handheld azimuth/signal meter, `site.solar-dc` Glasspan solar array & desert container hall w/ `wp-cool`/`wp-power`, `site.edge-cdn` kerbside edge CDN micro-rack w/ `wp-rack`, `site.sensor-mast` 5G/sensor street pole w/ `wp-mount`, `site.exchange-zero` weathered 1983 Exchange 0 brass plaque & junction box w/ `wp-open` + `wp-wire`); town polish (split `TownDressing.Garden` wall/fence/hedge/paving meshes for LOOK2 textures, furrowed farm soil, Halden coastal sea wall + tide gauge, subtle brass door nameplates).
  - **In the world (D51):** Every Act 6–8 prop carries `wp-*` interaction empties; zero floating labels.
  - **Done when:** `--smoke` prints `FALLBACKS 0 (0 labelled boxes)`, `lineup-full1.jpg` + `--shots=full1` visually inspected, `tools/check.sh quick` 0 warnings.
  - **Not in scope:** Moving buildings/lots or editing `src/Telo.Sim/`.

- ✅ **FULL2** `[main-game, feature/gameplay]` **Act 6 Complete — Mobile Revolution (2010–15)** (2026-12-23, `archive/BUILD_PLAN_DONE.md`): hilltop mast azimuth/downtilt aiming + `tool.rf-meter`, valley RF interference hunts, live Spectrum Auction vs NezTel (`site.auction-board` + desk faxed bids + 850 MHz anti-monopoly fallback), Phone Shop wholesale roaming settlement, Act 6 → Act 7 progression, and Act 6 economy rebalance (`$44,955` cash / `10,880` subs a year in, zero Acts 0–5 drift; saves v61, 254/254 tests, `--shots=act6`, `INWORLD OK`).

- ✅ **FULL3** `[main-game, feature/gameplay]` **Act 7 Complete — The Platform (2015–20)** (2026-12-23, `archive/BUILD_PLAN_DONE.md`): Glasspan Solar Modular DC (`site.solar-dc`), Town Edge CDN (`site.edge-cdn`), 100G live bay ring swap (`proj-100g-ring`), Halden 42U NOC Alarm Storm root-cause minigame (`AlarmStormRules` + red rack LEDs/beacon/syslog panel), desk Data Privacy folder + Communications Regulator inspector visit, NezTel Merger vs Contest Nadir desk fax fork, Act 7 → Act 8 progression, and `PlatformAct7Tests` (saves v62, 259/259 tests, `--shots=act7`, `INWORLD OK`).

- ✅ **FULL4** `[main-game, feature/gameplay]` **Act 8 Complete — Intelligent Infrastructure & 2034 Blackout Finale (2020–35)** (2026-12-23, `archive/BUILD_PLAN_DONE.md`): Port Private 5G (`proj-port-5g`), City Sensor Mesh (`proj-sensor-mesh`), Solar-Storm Safe Mode (`proj-solar-safe`) + Orbital Faraday shielding (`OrbitRules`/`OrbitView`), **2034 Geomagnetic Blackout** dropping all `WorkRules` automation to manual 1983 rung 0 across 3 physical hands-on restorations (Room Switchboard, Street Copper Backup, Halden 42U Black-Start), **Exchange 0** weathered 1983 cast-iron pedestal revealing *"START HERE, DON'T FORGET THE DRIP LOOP."* (you are Nez) + 2-page `HeldPaper` Epilogue Dossier + Open Sandbox + Era Jump Acts 0–8 (saves v63, 264/264 tests, `--shots=finale`, `INWORLD OK`).

- **FULL5** `[Owner + main-game + media-launch]` **Owner Playtest (P5) + Act 0 Demo Polish & Press Refresh (automated/press/demo/clips done 2026-12-23; awaiting P5 real-PC playtest)**
  - **Goal:** Run a real-PC playtest across Acts 0–2 + late-act Era Jumps, fix friction/balance/lighting/audio, refresh Steam store shots/capsules & remaining 4 dream clips, and cut the polished Act 0 demo from the completed full game.
  - **Where:** `game/scripts/DemoView.cs`, `game/scripts/UI/CardView.cs`, `docs/marketing/press/`, `tools/press/`, plus any playtest targets.
  - **Done so far (2026-12-23):**
    - Automated playtest sweep: `ScriptPlayerTests` 3/3 passed (`TELO_SEEDS=1983,7,42`, zero pace/cash drift), `--shots=title` verified (`TITLE OK` + `LOAD OK`, visually inspected), `--demo --autoplay --autoplay-until=demo` passed (`AUTOPLAY OK`, `0 assists`, `0 snags`, `HOLD BARS 0`, `JOB CLOCK short=0`).
    - Demo & Halden card polish: updated `DemoView.cs` card copy for the full 1983–2035 arc and `CardView.cs` Halden milestone card copy for live Acts 6–8; `--demo --shots=demo` visually verified.
    - Press kit refresh: regenerated all 10 screenshots (1920×1080), 7 Steam capsules (incl. 4K `library-hero` with Inter Display lettering), and `docs/marketing/press/sheet.jpg` (`make.sh` & `make_clip.sh` auto-detect headless OpenGL3 fallback); visually inspected.
    - Dream clips: recorded the 4 remaining dream clips (`dream-act2`, `dream-act3`, `dream-act4`, `dream-lit` — 6/6 complete, saved outside git per D55) and drafted `docs/marketing/POSTS.md` entries.
  - ✅ **PT2 playtest notes** (2026-12-25, `archive/SESSION_LOG.md`): press **F8** in the game to mark a moment; `TELO/playtest/<date_time>/notes.md` + pictures, acts/days timed in real minutes, slow patches, a summary on quitting (Esc → *Difficulty, Era Jump & God Mode* → open the folder). Defaults provisional (D82).
  - **Remaining:** Owner real-PC playtest (`P5` checklist below: Medium/High lighting, audio mix, day length/pace feel, Windows build test; press F8 at every snag and send the playtest folder) and any resulting fix pass.
  - **Not in scope:** Adding brand-new late-game systems after features freeze (1 Jun 2027).

### Early access core: Acts 0–5 (target: June Next Fest 14–21 Jun 2027, Early Access Thu 15 Jul 2027 — D77)

**Status (2026-12-23): Every planned Geometry (G0–G10) and Gameplay (P0–P8d) Early Access item plus `LIVE1`, `PROG1`, `FRONT1`, `WALL2`, `SB5`, `JUICE1/AUDIO2`, `QU3–5` (17/17 strange jobs), and `RICH1–RICH6` (saves v60, 247 tests, 9 fallbacks) are DONE!** Active queue above (`FULL1–FULL5`) finishes the remaining visuals + Acts 6–8 and then polishes/cuts the Act 0 demo (`P5` / `FULL5`).

*Geometry lane (how it looks):*

- G0. ✅ **CU3** lighter pictures (2026-11-29, `archive/CLEANUP_PLAN.md`): model previews JPEG, `docs/img` 127 → 14 MB.
- G1. ✅ **LOOK1** light and land (2026-11-26, `archive/BUILD_PLAN_DONE.md`).
- G2. ✅ **MK1** store pictures (2026-11-29; **refreshed 2026-12-23** post-`JUICE1`/`RICH`/`FULL`): 10 screenshots, 7 Steam capsules & `docs/marketing/press/sheet.jpg`. Owner picks 5+ shots & main capsule (`OWNER_QUESTIONS.md` Q12).
- G3. ✅ **LOOK2** surfaces (2026-12-01, `archive/BUILD_PLAN_DONE.md`): `content/surfaces.json`, 21 small textures, asphalt/kerbs/pavements.
- G3b. ✅ **SB3** the frame's models (2026-12-03, `archive/BUILD_PLAN_DONE.md`): ply bays, strips, modules, rings, trough, reel, clip/flag, shelf, cable entries.
- G4. ✅ **ROOM1** lived-in rooms (2026-12-04, `archive/BUILD_PLAN_DONE.md`): 4 house interiors, 8 wallpapers, `room.shell`, Halden's `dc.interior`; `--shots=rooms`.
- G5. ✅ **ROOM2** the last boxes (2026-12-06, `archive/BUILD_PLAN_DONE.md`): walk-in Sol's, Yard counter/bay/crate, ferry/hut, NezTel plaque, title board, handset, staff badges; `--shots=boxes`.
- G5b. ✅ **RD1** roads that meet the streets (2026-12-06, `archive/BUILD_PLAN_DONE.md`): road gates in `places.json`, clean street joins, van road map.
- G5c. ✅ **DR1** the night and dreams (2026-12-06, `archive/BUILD_PLAN_DONE.md`; `DREAMS.md`, D75): night passage + 7 act dreams; saves v34. *(All 6/6 dream clips recorded as of 2026-12-23 `FULL5`.)*
- G6. ✅ **MK2** clips and the trailer (2026-12-06, `archive/BUILD_PLAN_DONE.md`): 1080p & 9:16 clip pipeline + `tools/press/trailer.json`.
- G7. ✅ **Late-game & world models** (2026-12-14–16): IW3 props (`network.py`), Data Centre racks/pinboard (`dc.py`), GEAR1 (9 models, `gear.py`), WORLD-PACK1 (56 models across `gym.py`, `streetlife.py`, `worldcraft.py`, `worldlife.py`), and WORLD-PACK2 (28 models across `fleet_civic.py`, `wilderness.py`) — all registered in `props.json` & `surfaces.json` (D80).
- G8. ✅ **AGE1** the world ages with the acts (2026-12-14, `archive/BUILD_PLAN_DONE.md`; D78): 16 decade-swapping models via `ages.json` + `World/Ages.cs`, transparent Sol's window glass; `--shots=ages`.
- G9. ✅ **CREW1** animated crews (2026-12-14, `archive/BUILD_PLAN_DONE.md`; D78): animated builders, cement mixer, cherry picker, removal van + EA7 foley on GROW1 plots.
- G10. ✅ **SHOP1** visible stock shelves & shops (2026-12-14, `archive/BUILD_PLAN_DONE.md`; D79): Sol's shelves + cartons + `SOLD OUT` cards, desk catalogue/order form/magazine/parcel, Dunn's, Silicon Cellar, Millbrook Trade Counter, Warehouse 9; `--shots=shops`.

*Gameplay lane (what you do):*

- P0. ✅ **CU4** test harness out of `GameRoot.cs` (2026-11-29, `archive/CLEANUP_PLAN.md`): smoke, shots, autoplay & `--from` in `game/scripts/Dev/`.
- P1. ✅ **EA7** procedural synth audio (2026-11-26, `archive/BUILD_PLAN_DONE.md`): foley, line tones, ambience (`Audio/Sounds.*.cs`). Owner listens during playtest (Q6).
- P1b. ✅ **AP1** walk map & measured travel (2026-11-29, `archive/BUILD_PLAN_DONE.md`): `World/WalkMap.cs`, measured walk/drive factors.
- P1c–d. ✅ **TIME1 & TIME2** timesheet clock in rules & world (2026-11-29–30, `archive/BUILD_PLAN_DONE.md`; D63/D65): `Town/DayClock.cs`, wall clock, home 4× speedup, day-length setting; saves v21.
- P2. ✅ **HO1** work points replace progress bars (2026-11-26, `archive/BUILD_PLAN_DONE.md`).
- P3–3c. ✅ **IW1, IW2, EV1** crosshair screens, held paper, hands-on switchboard & evening caller board (2026-11-30, `archive/BUILD_PLAN_DONE.md`; D51/D66): Grace Okafor, hunt group; saves v22.
- P4–4b''. ✅ **HO2, QU1, WD1, SB1, SB2** tactile verbs, first 2 strange jobs, Australian trade glossary, two-sided frame & cable landings (2026-12-01–03, `archive/BUILD_PLAN_DONE.md`; D67–D71); saves v25.
- P4c. ✅ **TREE1 & MAP1** memory wall & A0 line plan (2026-12-03, `archive/BUILD_PLAN_DONE.md`; D70).
- P4d–4e. ✅ **DP1, OJ1, DP2, DP3, DP4, DP5, PT1, DP6** call ties, Sol's odd jobs, interest meter, modem waves, NezTel counter-moves, storm days + Act 3 playtest start, old-town broadband upgrades (2026-12-04, `archive/BUILD_PLAN_DONE.md`; D73–D74).
- P4f. ✅ **The Calendar (YR1, CAL1, FIT1, JOB1, FX1, NET1)** (2026-12-07–14, `archive/BUILD_PLAN_DONE.md`; D79): world year, 99 dated catalogue items, line readings/specs/coil pit, 8 data-driven install procedures, pit wet-joint fault finding, finite copper pillar pairs/pair gain/augmentation & exchange port cards; saves v35–v39.
- P5. **[Owner + Dev] Owner playtest & fix pass** *(next priority)*: one evening of Acts 0–2 plus an hour from Act 3 (`PT1`), then a focused fix pass on whatever felt clunky or confusing.
  *Playtest checklist:*
  - First hour: PIP word tips pacing (WD1); door/frame/card readability (SB1/SB2); reading held paper while walking (IW1/IW2); evening caller board (EV1); day length & bedtime home speed-up (TIME2, Q11).
  - Hands-on craft: install tells, pale standard marks, steady-hand screw window & 1–5★ job sheets (IN1–IN3); indoor fault tracing (HO4); pole-line carrying & street-box cross-connects (HO2/HO3); strange jobs feel (QU1/QU2).
  - Mid/late game (Act 3+): storm morning fault load & radio warning (DP5); NezTel leaflets/council notices/price cuts (DP4/DP6); Sol's comeback faults (OJ1); wall/plan readability from the desk (TREE1/MAP1); light at Medium/High & audio mix on real PC (Q5, Q6); overall pace feel (Q14).
  - New world & gear loops: on-foot movement feel, BMX/van upgrades, HQ coffee/workbench/cat (GEAR1); Ironworks Gym, street life, town investments (WORLD-PACK1); Alf's Garage, specialist fleet & wonders (WORLD-PACK2).
- P6. ✅ **IN1, IN2, IN3, HO4** install standards & house tells, steady-hand terminations, signed 1–5★ job sheets & callbacks, indoor fault repairs (2026-12-04, `archive/BUILD_PLAN_DONE.md`; D76); saves v30–v33.
- P7. ✅ **LK1 & DEMO1** plain `TELO` user folder, phone-book credits directory, Act 0 demo build & Steam demo zips (2026-12-04–05, `archive/BUILD_PLAN_DONE.md`).
- P8–8b. ✅ **HO3 & QU2** Acts 2–5 hands-on projects & remaining 7 strange jobs (9 total) (2026-12-05, `archive/BUILD_PLAN_DONE.md`).
- P8c. ✅ **Extra-months Early Access pack (IW3, GROW1, EA4, DC3–DC8)** (2026-12-14–15, `archive/BUILD_PLAN_DONE.md`; D77–D78): zero floating marks (`INWORLD OK`), 6 growing plots + animated crews, hireable project crews, interactive 42U rack & pin board, Crossed Patches & Follow the Lights minigames, Dana/Moss/Night Shift NOC, colo/cross-connects/load dial/2nd generator; saves v40–v44.
- P8d. ✅ **Bonus Update Pack 1 & World Expansion (DC9b, DC0, SB4, BH1, RC1, EA2d, GEAR1, WORLD-PACK1, WORLD-PACK2)** (2026-12-15–16, `archive/SESSION_LOG.md`): timed 01:00–05:00 Migration Night & live Finale Big Switch, Act 2–3 12U depot rack, SB4 steel frame cutover, BH1 Erlang-B busy hour, RC1 records audit, EA2d hilltop mobile masts with terrain LOS, GEAR1 (19 upgrades, BMX, van upgrades, HQ room), WORLD-PACK1 (56 models, Ironworks Gym, street life, town investments), WORLD-PACK2 (28 models, Alf's Garage, specialist fleet, instant motor launch, 12 Planet Wonders); saves v45–v49, 216 sim tests.
- P9. **Features freeze Tue 1 Jun 2027;** before the early access build, playtest notes default off (D82); demo submitted early May; June Next Fest (14–21 Jun 2027); **Early Access launch Thu 15 Jul 2027**.

*(All finished item specs — Polish, Strange Jobs, Depth, Dreams, The World Grows, The Calendar, Launch Kit — are archived in `docs/archive/BUILD_PLAN_DONE.md`.)*

## Engineering backlog (open items only)

*Resolved items from Nov–Dec 2026 (FIT1 coil pit `WorkPoints`, speed-3 scrollbar crash, terrain mesh snags/Unsnag, Dot Brennan door assist, Hollow Farm van route, customer names, party-line slot, possessives, Act 6 economy cap via `FULL2`) are verified fixed and logged in `docs/archive/SESSION_LOG.md`.*

1. **Multi-seed pace tuning (Q14).** `ScriptPlayerTests` currently passes across seeds (1983/7/42 ~24–29 h; caps: ≤36 h total, ≤12 h/act). Re-check pace bands and Act 4–5 engagement after the owner's playtest; measure on 3+ seeds before and after any balance change.
2. **Slow-frame filmed autoplay edge cases (bot only).** Under slow `xvfb-run` filming frames, taking the cable drum/ladder off the van tailboard occasionally needs a retry (`take-miss`), and the bot can clip a door jamb before replanning. Headless runs are clean (0 assists).
3. **Data-driven world placement & `GameRoot.cs` split.** *First slice done 2026-12-25 (`WP1`): 68 plain scenery placements from `WorldPackView.cs`/`WorldPack2View.cs` now live in `game/content/world_props.json` (`WorldProps` + `WorldScenery.cs`, positions verified identical, `SCENERY OK` in `--smoke`). Next slices: interactables (benches, signs, crates, plaques) as typed entries, then `GameRoot.cs` props.* `GameRoot.cs` (1,338 lines) plus `WorldPackView.cs` (954 lines) and `WorldPack2View.cs` (503 lines) hardcode many settlement props/interactables in C#. Moving static/interactive prop placements to JSON (`world_props.json` / `landmarks.json`) will let future world packs ship in minutes with zero `GameRoot` edits (post-playtest / pre-Act 6).
4. **Localisation tables (deferred post-launch, Q29).** Extract sim and UI strings into keyed tables only when a translation is commissioned.
