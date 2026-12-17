# Build Plan

*What to build, in order: the **launch path** comes first (below), then active items and the engineering backlog. Finished item write-ups live in `archive/BUILD_PLAN_DONE.md`; post-Early Access work lives in `AFTER_LAUNCH.md`. Keep this file under 36 KB (`tools/check.sh docs`).*

## Up next

*Dev sessions take the top unclaimed **[Dev]** item (`docs/SESSIONS.md`) and claim it on `agent-board` (`tools/board.sh claim`). Idea sessions shape new items to the Definition of Ready.*

### Early access: Acts 0–5 (target: June Next Fest 14–21 Jun 2027, Early Access Thu 15 Jul 2027 — D77)

**Status (2026-12-16): Every planned Geometry (G0–G10) and Gameplay (P0–P8c) launch-path item is DONE, plus Bonus Update Pack 1 (DC9b, DC0, SB4, BH1, RC1, EA2d), GEAR1, WORLD-PACK1, and WORLD-PACK2!** The next critical milestone is **P5 (Owner playtest + fix pass)** and the Steam store page / Devlog 1 launch (`docs/LAUNCH.md`).

*Geometry lane (how it looks):*

- G0. ✅ **CU3** lighter pictures (2026-11-29, `archive/CLEANUP_PLAN.md`): model previews JPEG, `docs/img` 127 → 14 MB.
- G1. ✅ **LOOK1** light and land (2026-11-26, `archive/BUILD_PLAN_DONE.md`).
- G2. ✅ **MK1** store pictures (2026-11-29; **refreshed 2026-12-15** post-AGE1/IW3/SHOP1/DC3–DC8): 10 screenshots, 7 Steam capsules & `docs/marketing/press/sheet.jpg`. Owner picks 5+ shots & main capsule (`OWNER_QUESTIONS.md` Q12).
- G3. ✅ **LOOK2** surfaces (2026-12-01, `archive/BUILD_PLAN_DONE.md`): `content/surfaces.json`, 21 small textures, asphalt/kerbs/pavements.
- G3b. ✅ **SB3** the frame's models (2026-12-03, `archive/BUILD_PLAN_DONE.md`): ply bays, strips, modules, rings, trough, reel, clip/flag, shelf, cable entries.
- G4. ✅ **ROOM1** lived-in rooms (2026-12-04, `archive/BUILD_PLAN_DONE.md`): 4 house interiors, 8 wallpapers, `room.shell`, Halden's `dc.interior`; `--shots=rooms`.
- G5. ✅ **ROOM2** the last boxes (2026-12-06, `archive/BUILD_PLAN_DONE.md`): walk-in Sol's, Yard counter/bay/crate, ferry/hut, NezTel plaque, title board, handset, staff badges; `--shots=boxes`.
- G5b. ✅ **RD1** roads that meet the streets (2026-12-06, `archive/BUILD_PLAN_DONE.md`): road gates in `places.json`, clean street joins, van road map.
- G5c. ✅ **DR1** the night and dreams (2026-12-06, `archive/BUILD_PLAN_DONE.md`; `DREAMS.md`, D75): night passage + 7 act dreams; saves v34. *(4 of 6 dream clips still to record for devlogs: `make_clip.sh <dir> dream:<id>`.)*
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
- P9. **Features freeze Tue 1 Jun 2027;** demo submitted early May; June Next Fest (14–21 Jun 2027); **Early Access launch Thu 15 Jul 2027**.

*(All finished item specs — Polish, Strange Jobs, Depth, Dreams, The World Grows, The Calendar, Launch Kit — are archived in `docs/archive/BUILD_PLAN_DONE.md`.)*

## Engineering backlog (open items only)

*Resolved items from Nov–Dec 2026 (FIT1 coil pit `WorkPoints`, speed-3 scrollbar crash, terrain mesh snags/Unsnag, Dot Brennan door assist, Hollow Farm van route, customer names, party-line slot, possessives) are verified fixed and logged in `docs/archive/SESSION_LOG.md`.*

1. **Multi-seed pace tuning (Q14).** `ScriptPlayerTests` currently passes across seeds (1983/7/42 ~24–26 h; caps: ≤36 h total, ≤12 h/act). Re-check pace bands and Act 4–5 engagement after the owner's playtest; measure on 3+ seeds before and after any balance change.
2. **Act 6 economy cap.** The script player's "year into Act 6" cash reads `$297,319` against the `$300,000` ceiling. Rebalance when Act 6 mobile work starts rather than blindly widening the cap.
3. **Slow-frame filmed autoplay edge cases (bot only).** Under slow `xvfb-run` filming frames, taking the cable drum/ladder off the van tailboard occasionally needs a retry (`take-miss`), and the bot can clip a door jamb before replanning. Headless runs are clean (0 assists).
4. **Data-driven world placement & `GameRoot.cs` split.** `GameRoot.cs` (1,338 lines) plus `WorldPackView.cs` (954 lines) and `WorldPack2View.cs` (503 lines) hardcode many settlement props/interactables in C#. Moving static/interactive prop placements to JSON (`world_props.json` / `landmarks.json`) will let future world packs ship in minutes with zero `GameRoot` edits (post-playtest / pre-Act 6).
5. **Localisation tables (deferred post-launch, Q29).** Extract sim and UI strings into keyed tables only when a translation is commissioned.
