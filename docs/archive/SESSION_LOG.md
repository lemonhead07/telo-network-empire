# Session log (archive)

*What each session did, newest first. Up to 2026-11-26 this was the body of `docs/NEXT_SESSION.md`, moved here word for word on 2026-11-29 (clean-up CU2). From now on each session adds one short entry at the top (about 1 KB: what was built, what was checked, what's left) and replaces the "Where things stand" part of `NEXT_SESSION.md`.*

## 2026-12-15: DC6, follow the lights fault tracing (gameplay lane)

- **Built:** `src/Telo.Sim/Minigames/Trace/TraceGame.cs`: deterministic fault-tracing minigame implementing all 7 `DATA_CENTRE_DESIGN.md` §5b causes (`LooseLead`, `DirtyFibre`, `BadLead`, `CrossedPatch`, `DeadModule`, `SingleFedPower`, `FieldCut`), port lamp states, `LoopbackTest(coreEnd)` halving, proper fixes vs 6 chaos bodges (`SingleFedPower` refuses bodge), dual-homed satisfaction shield (`SatisfactionCostOf`), and `Delegate` (with `nightShiftOnly` paging the player on hard causes).
- **Checked:** `TraceGameTests` (5/5 passed: determinism, all 7 proper fixes, all 6 bodges + single-fed refusal, dual-homed satisfaction cost strictly below single-homed, Night Shift delegation/paging), `tools/check.sh` (198 sim tests, `SMOKE OK`, docs), `tools/inworld-check.sh`, and `tools/done.sh DC6 gameplay`.
- **Bar:** DATA_CENTRE_DESIGN.md §5b (7 causes, loopback halving, bodges -> latent defects, dual-homed reward, soft clock, no fail screen); CLAUDE.md minigame rules.
- **Left:** DC7 (the DC team: Dana, Moss, Night Shift) and DC8 (colo, cross-connects, remote hands, Plant Room load dial).

## 2026-12-15: DC5, crossed patches minigame (gameplay lane)

- **Built:** `src/Telo.Sim/Minigames/Patch/PatchGame.cs` (`Generate`, `TestPlug`, `Swap`, `RelabelBodge`, `Evaluate`, `Delegate`, `CrewPatchRack`): deterministic 4–12 lead Bring-It-Up puzzle where crew/factory swaps produce crossed leads, spaghetti slows tracing, swapping resolves cleanly with 0 defects, and chaos re-labelling completes quickly while leaving a latent defect. Wired `[R]` chaos re-label bodge directly onto two-tone crossed ports in `game/scripts/World/RackStation.cs`.
- **Checked:** `PatchGameTests` (4/4 passed: determinism, clean test+swap solve, chaos re-label latent defect, crew-patched rack two-tone lamps + delegation defects), `tools/check.sh` (193 sim tests, `SMOKE OK`, docs), `tools/inworld-check.sh`, and `tools/done.sh DC5 gameplay`.
- **Bar:** DATA_CENTRE_DESIGN.md §5a (Bring It Up live/dead/crossed, test plug tone probe, swap vs re-label chaos bodge, soft clock, no fail screen); CLAUDE.md minigame rules (4 tests, 85% delegation accuracy); D51 (in-world on `RackStation`, zero floating UI).
- **Left:** DC6 (follow the lights), DC7 (the DC team), DC8 (colo & load dial).

## 2026-12-14: DC4, the pin board (gameplay lane)

- **Built:** `src/Telo.Sim/Net/TopologyRules.cs` (saves v43 `GameState.Topology` + `SaveCodec` migration): built-site pins, copper/microwave/fibre/ocean strings (`Planned` → `Built` → `Lit`), work order printing (`WorkOrders`), Farland ocean-only validation, exact 2-edge-connected dual-homing BFS (`IsDualHomed`, `AllDualHomed`), and cable-cut / shared-duct outage simulation (`CutString`, `RepairCut`, `DarkPins`). Wired interactive `game/scripts/World/PinBoardView.cs` onto Halden's Planning Room `dc.pinboard` (`DataCentre.cs`, `Halden.cs`) with live blinking amber single-homed pins, steady green dual-homed pins, red offline pins, threaded glowing fairy-light bulbs, 4 clickable string reels on the shelf, and the Big Red Switch lighting the cork frame border; added `--shots=pinboard` (`game/scripts/Dev/DcShots.cs`).
- **Checked:** `TopologyTests` (3/3 passed: single-homed cut darkens while dual-homed survives, work order printing + Farland ocean rule + v43 save round-trip, shared-duct double cut), `--shots=pinboard` (`-pinboard-mid` and `-pinboard-lit` visually verified), `tools/check.sh` (189 sim tests, `SMOKE OK`, docs), `tools/inworld-check.sh`, and `tools/done.sh DC4 gameplay`.
- **Bar:** DATA_CENTRE_DESIGN.md §3 (cork board with pins, coloured/dashed/grey strings, blinking single-homed tell, glowing fairy lights, work orders, Big Switch); D51 (worked standing under crosshair, zero floating UI); D80 (wired straight onto real `dc.pinboard` model).
- **Left:** DC5 (crossed patches), DC6 (follow the lights), DC7 (the DC team), DC8 (colo & load dial).

## 2026-12-14: DC3, the rack (gameplay lane)

- **Built:** `src/Telo.Sim/Net/RackRules.cs` (saves v42 `GameState.Racks` + `SaveCodec` migration): 42U Core and 12U remote racks, PatchPanel/Router/Switch/FibreTray/Server boxes, U-slot bounds & overlap checks, A/B power feeds, fibre pen cleaning, copper/fibre patch leads, dressed vs spaghetti heat (`RackTempC`), `PortLamp` (`Off`/`Green`/`Amber`/`TwoTone`), `IsLinkUp` requiring clean powered patches at both ends, and `RunGeneratorTest` darkening single-fed boxes. Wired interactive `game/scripts/World/RackStation.cs` directly onto Halden's real `dc.rack-42u`, twin `dc.pdu`, `dc.box-*`, `dc.trolley`, `dc.fibre-pen`, and `dc.test-plug` models (`DataCentre.cs`, `Halden.cs`), plus `--shots=rack` (`game/scripts/Dev/DcShots.cs`).
- **Checked:** `RackTests` (3/3 passed: both-ends-patched-and-powered link rule, single-fed darkens in generator test while dual-fed stays up, spaghetti/heat + v42 save round-trip), `--shots=rack` (`-rack-half` and `-rack-gentest` visually verified), `tools/check.sh` (186 sim tests, `SMOKE OK`, docs), `tools/inworld-check.sh`, and `tools/done.sh DC3 gameplay`.
- **Bar:** DATA_CENTRE_DESIGN.md §4 (easy visual rack, 3 cable colours, dressed vs spaghetti, A/B power lesson); D51 (worked standing under crosshair, no lean-in, zero floating UI); D80 (wired straight onto real `dc.*` Blender models).
- **Left:** DC4 (the pin board), DC5 (crossed patches), DC6 (follow the lights), DC7 (the DC team), DC8 (colo & load dial).

## 2026-12-14: EA4, hand projects to crews (gameplay lane)

- **Built:** Added three crew work kinds to `game/content/work.json` (`linecrew` Lenny & Co. Act 1 $400/$35wk 85%, `rigger` Haze & Son Act 2 $650/$42wk 85%, `dcteam` Halden Works Act 5 $1200/$65wk 88%, each with `newProblem`), pure sim `src/Telo.Sim/Build/CrewRules.cs` (`CrewKindOf`, `HasBuiltKind`, `CanHandOver`, `HandOver`, `TakeBack`, `Night`), saves v41 (`GameState.DelegatedProjects` + `SaveCodec` migration), and daily `CrewRules.Night` hook in `Simulation.AdvanceDay()`. Wired `[R]` handover/take-back on project signboards and spawned visible `crew.builder` + `crew.cherry-picker` props on delegated project sites in `game/scripts/Projects.cs`.
- **Checked:** `CrewTests` (4/4 passed: first-of-kind prerequisite + flagship refusal, overnight step completion, sloppy step -> `LatentDefect` -> real `Fault` surfacing, v41 save round-trip), full `tools/check.sh` (183 sim tests incl. `ScriptPlayerTests`, `SMOKE OK`, docs check), `tools/inworld-check.sh` (`INWORLD OK`), and `tools/done.sh EA4 gameplay`.
- **Bar:** AGES.md "Handed to" + CLAUDE.md non-negotiables (80–90% delegation accuracy with latent defects, every work stage has `newProblem`, flagship builds remain only-you); D51 (in-world `[R]` handover and visible crew figures on site, zero floating UI).
- **Left:** Data-centre games DC3 (the rack), DC4 (the pin board), DC5 (crossed patches), DC6 (follow the lights), DC7–DC8.

## 2026-12-14: SHOP1, shelves you can see run out & town/Millbrook shops (geometry lane)

- **Built:** Wired all 15 `tools/models/shop.py` Blender models in `game/scripts/Shops.cs` and `game/scripts/GameRoot.cs`: Sol's Electronics now uses two `shop.shelf` bays stocked with real `box.phone`, `box.modem`, `box.tool`, `box.cable`, and `box.appliance` cartons (plus `box.card` on Sol's counter) showing empty shelf gaps and yellow `SOLD OUT` tags when cleared; the desk now holds `room.catalogue` ("B&H") and `room.order-form` (cover art unobstructed until picked up), the doormat holds `room.magazine`, and the front step holds `room.parcel`. Placed 4 act-gated shop buildings with paved concrete forecourts and in-world door interactions: Dunn's Disposals (`shop.dunns`, Act 1 on Main Street), The Silicon Cellar (`shop.silicon-cellar`) and Millbrook Trade Counter (`shop.trade-counter`, Act 2 on Market Street with same-day trade parcel collection), and Warehouse 9 Electrical (`shop.warehouse9`, Act 4 on Main Street East). Extended `--shots=shops` (`game/scripts/Dev/ShopShots.cs`).
- **Checked:** `--shots=shops` visually inspected across Sol's stocked/sold-out/1991 shelves, desk catalogue+order-form, doorstep parcel+magazine, Dunn's Disposals, Millbrook's Silicon Cellar + Trade Counter, and Warehouse 9; `tools/done.sh SHOP1 geometry` (`tools/check.sh` 0 warnings, 179 sim tests, `SMOKE OK`, docs, `INWORLD OK`).
- **Bar:** D79 (`THE_CALENDAR.md` §5: shelves visibly run down, real trade catalogue/order-form/parcel/magazine, Dunn's & Millbrook shops & Warehouse 9 opening with progress, Act 0 demo untouched); D80 (every SHOP1 model wired in-game); D51 (zero floating UI).
- **Left:** Gameplay lane P8c: EA4 (crews on projects), DC3 (the rack), DC4 (the pin board), DC5–DC8.

## 2026-12-14: GROW1 + CREW1, towns grow & animated crews (gameplay lane)

- **Built:** `src/Telo.Sim/Town/Growth.cs` (`PlotStage` Empty → Pegged → Footings → Frame → Roofed → Sold → MovedIn, `Growth.Tick`, `Growth.TownQualifies`, `Growth.GateMet`, `MaxPerTownPerAct = 2`), `LotDef.Plot`/`After`, `GameState.Plots` (saves v40 with `SaveCodec` migration), and 6 new named building plots (`lot-plot-ms1..2` on Main Street, `lot-plot-cl1..4` on Church Lane) wired into `lots.json` and `cables.json` (existing pair numbers untouched). `TownRules.Prospects`/`OfferJob` ignore plots until `MovedIn`, keeping Act 0 demo untouched. Added `game/scripts/GrowthView.cs` + `game/scripts/Dev/PlotShots.cs` wiring all 6 `plot.*` models and all 4 `crew.*` models (`crew.builder`, `crew.mixer` spinning `drum-pivot`, `crew.cherry-picker` elevating `boom-pivot`/`bucket-pivot`, `crew.removal-van` cycling `tailgate-pivot`) with distance-gated (< 80 m) looping tweens and 3 new EA7 synth sounds (`crew.hammer`, `crew.mixer`, `crew.tailgate` in `Sounds.Foley.cs`).
- **Checked:** `GrowthTests` (4/4 passed: Act 0 untouched, qualifying progression & cap, fault stall, v40 save round-trip), full `tools/check.sh` (179 sim tests including `ScriptPlayerTests`, `SMOKE OK`, docs check), `tools/inworld-check.sh` (`INWORLD OK`), `--shots=plots` 6-panel contact sheet visually verified, and `tools/done.sh GROW1 gameplay`.
- **Bar:** D78 (`THE_WORLD_GROWS.md` visibly developing streets + animated crews keyed to progress, Act 0 demo untouched); DEPTH R3/R5/R6 (growth follows service, capped per act to hold the Act 6 cash band, adds late-act installs); D51 (zero floating UI); EA7 (synthesised crew foley).
- **Left:** SHOP1 in-game wiring (models already on branch), EA4 delegated crews, and DC3–DC8 data-centre games.

## 2026-12-14: IW3, no floating marks + FIT1 WorkPoints coil pit + Demo Dream Finale (gameplay lane)

- **Built:** Removed every remaining `FixedSize = true` floating marker (`TownBuilder.cs`, `PoleLineView.cs`). Houses now show grounded in-world signs from the street: `iw.letterbox-flag` on a garden letterbox post, `iw.door-note` pinned to the front door (odd job / catalogue order), `iw.fault-tag` hung beside the door (line fault), and a wooden `TELO — LINE WANTED` lawn board for the active prospect/install target. Pole lines use grounded striped wooden surveyor ranging poles with cloth pennants instead of floating `▼` beacons. Updated `tools/inworld-check.sh` to enforce zero floating markers permanently. Upgraded `FIT1`'s coil pit (`Fit.cs`) to use `street.pit` + `WorkPoints` (`lift` → `cut` → `solder`, removing the last bare progress bar). Wired Act 0 demo completion (`DemoView.cs`) to play `dream-act0` as a finale before revealing the wishlist card on the desk (skips cleanly in automated `--demo --autoplay` / `--shots=demo` runs).
- **Checked:** `tools/inworld-check.sh` (`INWORLD OK`, zero `todo` and zero `NEW`), `tools/check.sh` (0 warnings, 175 sim tests, `SMOKE OK`, docs check), and `tools/done.sh IW3 gameplay`.
- **Bar:** D51 (`IN_WORLD.md` fully satisfied: nothing floats anywhere in the game); POLISH §1 (doing is doing on `FIT1`'s coil pit via `WorkPoints`, no progress bar); DEMO1/DR1 (the Act 0 demo closes on `dream-act0` before the wishlist card).
- **Left:** GROW1 + CREW1 next on gameplay lane.

## 2026-12-14: NET1 pairs and ports + SHOP1/GROW1/CREW1/NET1-IW3 model catch-up

- **Built:** NET1 (`Net/CapacityRules.cs`, `game/scripts/CapacityView.cs`, `cables.json`, `projects.json`, saves v39): street pillars carry finite copper pairs (`pillarPairs`), refuse new connections when full until relieved by a pair gain unit (`net.pair-gain`, $85, +4 slots, caps fast modems/broadband) or an optional relief-cable project (`proj-aug-*`, `net.aug-drum`), followed by cut-over onto clean copper (`net:cutover:<cable>`). Exchange ports tracked by kind (`Line`, `ModemBank`, `Isdn`, `Dslam`), bought at Sol's, slotted into the room's rack, shown on the line plan and rack tally. Plus 34 new D80 Blender models built in parallel across `tools/models/shop.py` (15 SHOP1 props, `lineup-shops.jpg`), `tools/models/grow.py` (10 GROW1/CREW1 props, `lineup-grow.jpg`), and `tools/models/network.py` (9 NET1/FX1/IW3 props, `lineup-network.jpg`), merged into `props.json` and `surfaces.json` (`sand` -> `soil`).
- **Checked:** `CapacityTests`, `PropTests`, all 175 sim tests including `ScriptPlayerTests` on seeds 1983, 7, 42 (bot fits pair gain early, augments and cuts over later, and expands modem bank, ISDN and DSLAM ports), `dotnet build` (0 warnings), Godot `--import`, and `tools/check.sh`. All three contact sheets (`lineup-shops.jpg`, `lineup-grow.jpg`, `lineup-network.jpg`) visually inspected.
- **Bar:** DEPTH R1/R3/R10 (pair gain cheap now, slow modems later; cut over once augmented; exchange port banks scale with service). D80 visual-first: NET1 wired directly onto real `.glb` models (`net.pair-gain`, `net.aug-drum`, `net.card-modem/isdn/dslam`), work points on pillar units, nothing floats (line plan notes, rack tally, PIP lines `pairgain`, `cutover`, `ports`).
- **Left:** In-game wiring for SHOP1 (`shop.py` models), GROW1/CREW1 (`grow.py` models), IW3 markers (`iw.*`), and `street.pit` swap onto `Fit.cs`/`StreetFaultsView.cs`; AGE1 wiring from `gamedev_gameplay_geometry_plan` (`tools/models/ages.py`).

## 2026-12-14: AGE1 Part 2, the world ages with the acts (geometry lane)

- **Built:** `game/content/ages.json` and `game/scripts/World/Ages.cs`, wiring all 16 already-built AGE1 decade models per act (zero sim rule changes): house cars (`car.hatch-90`, `car.saloon-95`, `car.hatch-05`) swapped unevenly by stable per-house hash; chimney Yagi aerials (`roof.aerial`) → wall satellite dishes (`roof.dish`) + Act 5 rooftop solar panels (`roof.solar`); sodium → sleek anthracite white-LED street lamps (`street.lamp-led`) + cool white road pools in Act 5; red → Phonecard (`street.phone-box-card`) → removed plinth (`street.phone-box-gone`) phone box; NezTel van corporate rebrand (`vehicle.nez-van-mod`); Sol's 5 decade window displays (`age.sols-act1..5`) behind newly transparent `shop.sols` display glass (`tools/models/town.py` hollow perimeter frame + `shop-glass` alpha 0.16); and night window glow shifts + window-sill Wi-Fi router LEDs (`age.window-router`). Added `--shots=ages` (`game/scripts/Dev/AgeShots.cs`).
- **Checked:** `--shots=ages` combined contact sheet verified across Acts 0–5 (day street, Sol's window + phone box, and Act 0 vs Act 5 night); `tools/check.sh` and `tools/done.sh AGE1 geometry`.
- **Bar:** D78 (every act reads as its decade by progress, unevenly house-by-house, Act 0 demo unchanged); POLISH §2 (transparent display glass shows real stock from the street, white LED vs sodium night mood); D51 (`inworld-check.sh` clean, zero floating UI).
- **Left:** CREW1 animations on AGE1/GROW1 stages (next).

## 2026-12-10: FX1, fault finding (gameplay lane)

- **Built:** the rest of FX1, with part 1's split-off FX2 folded back in. From Act 2, about one every six weeks on its own dice, rain gets into a joint and a cable's homes from that terminal out go dead. The test set on a dead pair at the frame reads WET, with the loop to the water and the sum (km to the tenth). Joint pits on the pavements (lids stencilled TELEPHONES MS 5–8): lift and test each way to find which side; re-make the joint with the toolbox; test it again. The line plan pins the dead homes. Saves v38. Part 1's "near + far = whole run" test could never fail; replaced.
- **Checked:** `StreetFaultTests` (the reading points at the pit and halving finds it, in every terminal of every cable; the reach; toolbox; the save; seeded from Act 2, never in Acts 0–1). Script player on 1983, 7, 42: Act 6 in 25.5, 24.7, 24.4 h, 5–7 street faults fixed each. `--autoplay-wetjoint --autoplay-until=dry`: found and fixed in the world, 0 assists, 0 hold bars, the clock covering each hold. `tools/check.sh`.
- **Bar:** DEPTH R10 (a street's dead lines are named people until you go) and R8 (a fault, then the hunt); risks R1 (the line always names the right pit: the choice is only how far to trust the needle). POLISH §1: doing is doing (each step a hold with work points on the pit, the lid stays up, water in the sleeve); placeholder pit in code, no model yet. Trade words: wet, loop resistance, sectionalise, joint, with PIP lines `streetfault`, `sectionalise`, `joint`, `proved`. Nothing floats (PIP's phone, the plan's pins). Pictures: `--shots=streetfault` (the frame's reading, the pit shut, wrong, wet, the plan).
- **Left:** other fault kinds, tone and probe, the Eastgate pillar, the lineman on street faults (`IDEAS.md`); the coil pit's bare hold (engineering backlog).

## 2026-12-10: FX1 part 1, the street's fault sum (gameplay lane)

- **Built:** `Net/StreetFaults.cs`, pure rules: a cable pit's distance from the frame (`PitM`: the cable's run plus the walk to its terminal's first house), the houses a wet joint takes out (`BelowJoint`: that terminal's and the rest of the cable's row), the trade's sum (loop ohms ÷ ohms per km = metres) and `Sectionalise` (the frame's near reading and the pillar's far reading). Nothing in the game changes yet: no fault is opened.
- **Found:** the cables list houses in pair order, not by distance, so the farthest house is a maximum, not the last one. Branch start brought in YR1, CAL1, FIT1 and JOB1 (done on the lane), so FX1 was the next item.
- **Checked:** `StreetFaultTests` (4 tests): near + far = the whole run at every terminal of every cable in the content, a pit lies between the frame and the farthest house, the reading turns back into the same metres, a joint takes out its terminal and everything after it. `tools/check.sh quick`, `tools/check.sh docs`.
- **Bar:** DEPTH §1 R10 (a wrong or skipped test shows later, as a fault); nothing on screen, so no picture (D51 and POLISH §1 apply once FX2 shows it). No new trade words; FX2 adds their PIP lines.
- **Left:** FX2, the street's fault found and fixed (the trigger, the test set's "wet" at the frame, the pit, the pillar); tone and probe (FX3). The split is in `BUILD_PLAN.md` P4f.

## 2026-12-07: JOB1, install types (five new boxes for sale in CAL1's catalogue), and FIT1's cable tags made readable (gameplay lane)

- **Built:** `content/installs.json`: eight install types (extension wiring, ringer load, key system, fax line, data line, alarm line, ISDN, ADSL with a filter on every socket), each a procedure with its year and the thing on the rug; products name their type. New orders: data line, key system, alarm line and ISDN (a business rings for one; boxes by post) and the ringer booster at Sol's (only for a line with four bells; it takes the load, FIT1's lever). A placeholder of what's being fitted sits on the job's box. FIT1's cable tags moved up beside the strips' names, where they read.
- **Checked:** `InstallTypeTests` (steps from the type, a line landed per socket; one business line; the booster); the script player on seeds 1983, 7, 42: 25.8, 24.5, 23.6 h (23.5, 23.4, 22.9 before), every type fitted; with all four business lines open to every business it was 28.1 h and Act 2 11.9 h, so one each; `tools/check.sh`; `--shots=installs` and `--shots=readings` looked at.
- **Bar:** DEPTH R1 (which business line), R3 (the booster against five bells), R6 (new jobs by year: data 1984, key 1985, alarm and booster 1988, ISDN 1989); POLISH: what's fitted is a thing you see, nothing floats. INTEREST: the run is about an hour longer, all of it in fitting jobs (noted in `IDEAS.md`). New words (key system, NT box, S-bus, ringer booster) are in the steps; `GLOSSARY.md` has REN.

## 2026-12-07: FIT1, lines have readings, kit has a spec (gameplay lane)

- **Built:** `Net/LineReadings.cs`: each line's reading derived from cables.json's new length, gauge and kind, and what's on it (loading coils on Highmoor and Millbrook, seeded bridge taps on old paper, pair gain on Wrenfold's and Kettle Cross's last houses, wet pairs, bells). A box's `fits` checked when an order is fitted: a slow line costs the customer's pleasure, anything worse is a callback days later, and mending it clears the pair. The coil pit by the road (hold E, 25 minutes) and a guidance line to go there before broadband. At the frame: the test set's meter and needle on a pair, the reading on PIP's phone, the cables' tags. Saves v37.
- **Checked:** `FitTests` (14.4k on pair gain connects slow; broadband through a coil won't sync until de-loaded, and the save; bells); the script player on seeds 1983, 7, 42: 23.5, 23.4, 22.9 h (22.4, 23.4, 21.5 before), the bot de-loads; the bell limit moved from three to four after the first run (29 callbacks with nothing to buy against them); `tools/check.sh`; `--shots=readings` looked at.
- **Bar:** DEPTH R1 (which line gets which box), R3 (de-load now or eat the callback), R10 (a wrong fit shows days later, never a refusal); POLISH: a meter with a needle, a pit with a lid, tags, nothing floats (D51). New words in `GLOSSARY.md` (ohms per kilometre, bridge tap, REN, de-load) with PIP's lines "reading" and "deload".

## 2026-12-07: CAL1, the catalogue and its shops (gameplay lane)

- **Built:** `content/catalogue.json` (99 dated things, each with its store, price, stock and the words on its box) and `Town/Stock.cs`: Sol's shelf unit of boxes (kit for fitting at eye level, the town's phones below), bought down by you and the town, a yellow SOLD OUT card till Monday or his re-order; the trade catalogue on the desk (number keys post the order, the parcel on your step days later); *The Linesman* on the mat each month. An order now waits for its box in the van. Saves v36.
- **Checked:** `StockTests` (arrival, sell-out and restock, the town buying, gone; the parcel; the save); the script player on seeds 1983, 7, 42: 22.4, 23.4, 21.5 h (21.8, 23.9, 21.7 before), the bot buys, posts and brings parcels in; the Act 6 money check's year now ends on a month's last day ($243k); `tools/check.sh`; `--shots=shops` looked at (shelf, a pile, sold out, 1991, the parcel, the catalogue's pages, the magazine), the shelf regrouped after the first look.
- **Bar:** DEPTH R1 (choose what to stock), R3 (pay now or wait for the post), R6 and R7 (a thing arrives dear and the shelf changes by year), R10 (an empty shelf costs a day); risk to pace measured, not felt. POLISH: boxes with price cards, nothing floats (D51). New words: trade catalogue, parcel, *The Linesman*, sold out, each with a PIP line.

## 2026-12-07: YR1, the world year follows progress (gameplay lane)

- **Built:** `Act/WorldYear.cs`: the year shown moves through each act's years as its projects are built (a year short of the next act's first, which the act brings), never goes back, and the clock's New Year's Day adds one; saved (v35). Every printed date uses it (`s.Date`, `s.DateOf`: the phone, the wall calendar, due dates, votes, the Yard's lorry, save slots); day, month and weekday stay the clock's. Announcements, "years early" and head starts count in it.
- **Checked:** `WorldYearTests` (start, end, the next act, never back, New Year, the save and an old save); the script player on seeds 1983, 7, 42 before and after: the same hours (21.7, 23.9, 21.7 h), dates now 1985 → 2010; `tools/check.sh` (160 tests, smoke).
- **Changed with it:** ADSL (1999) is now announced inside Act 3, so Act 4 begins the day Act 3's last build is paid for: its money floor back to $500 (D41). Act 1's recall is months early, not 18 months (`CarryTests`).
- **Bar:** THE_CALENDAR.md §1 (dated things can arrive), R4/R7 need a year that moves; no new trade words, nothing on screen beyond the dates.

## 2026-12-07: the calendar (idea session, D79)

- **Asked (owner):** fill the calendar with technology (install types, cable types, stores, appliances, technician problem-solving) so the player has lots to choose from and can't buy everything (not fit for purpose, not available), more connections to "have to" manage, every task a procedure on a thing in the world; about a week of work.
- **Found:** 8 products, 16 announcements and 13 Almanac pages; the clock reaches about February 1984 by the end of early access, so a calendar could never arrive without a fix (Q31).
- **Decided (D79):** the world year follows progress (YR1); about 90 dated items in six kinds; eight stores with stock you can see; lines with readings and kit with specs (the wrong fit is a slow line or a callback); twelve technician procedures; pairs, ports, stock and what's on each line to manage. `THE_CALENDAR.md`; items YR1, CAL1, FIT1, JOB1, FX1 (pulled forward), NET1, SHOP1, gameplay first and now (Q33). The playtest's questions moved under P5 in `BUILD_PLAN.md`.
- **Bar:** `DEPTH.md` §1 (R1 choices, R3 levers, R4 old kit ages, R7 dear then cheap, R10 shows later), D51 (things, not lists), the script player must play every item. No trade words added yet: each item adds its own with a PIP line.

## 2026-12-06: the world grows (idea session, D78)

- **Asked (owner):** "When you think of gameplay think of in-game animations to show how the world is developing and how we can build on this over the timeline of the game, to increase population over towns and things getting more modern."
- **Found:** the town is 86 fixed households from Act 0 to Act 5; far towns sign up as numbers with nothing added or lit; no car, roof, lamp or shop window changes with the acts; the game's date covers about a year of early access while the acts are labelled 1983–2010.
- **Decided (D78, the owner's direction):** more people and newer things every act, following progress, not the date; changes arrive overnight after the act's dream, by crews you can watch, or because of you (towns you serve grow, towns behind empty). New households are new installs, capped per town per act. Answers Q3. `THE_WORLD_GROWS.md`; AGE1 and CREW1 (geometry, AGE1 next), GROW1 (gameplay, before EA4); Q31 (the date), Q32 (the order).
- **Also:** the gameplay lane's D77 docs merged with the geometry lane's (BUILD_PLAN, LAUNCH's calendar, NEXT_SESSION, the log, POSTS).
- **Bar:** `DEPTH.md` §1 (R3, R4, R5, R6, R8, R10 named in §4), D51 (nothing on screen), D15 (boxes first). No new trade words.

## 2026-12-06: LAMP1, street lamps at night (geometry lane)

- **Built:** every street lamp in every settlement lights at dusk: its lens glows sodium orange and a spot light (no shadows, faded out past 110 m) throws a pool on the road and pavement. Each lamp's photocell has its own minute (20:40–21:10), off at 06:30; on all night in the night scene and always in a dream (`Town.StreetLights`, `GameRoot.SyncNightLights` beside the windows' `WindowLit`). Sol's when he's shut (IDEAS, ROOM2): his strip light drops to a warm lamp near the window, the display window glows after dark, the door shows CLOSED. New views `--shots=look --look=street-night,sols-night`.
- **Checked:** Main Street at 21:00, 23:00 (twice, the pool brightened after the first) and by day, Sol's at 23:00 open and shut, looked at; `tools/check.sh quick`. No sim change.
- **Bar:** POLISH.md §1 "it looks finished": a lit street at night instead of dark posts; the lamp's own light, nothing on screen (D51). No new trade words.
- **Left:** a lamp's pool on the far towns' roads isn't shot; the tower's red light and the dream's fuller sound stay in IDEAS.

## 2026-12-06: DR1b, the six dreams staged (geometry lane)

- **Built:** MK2's finished work was stranded on its session branch: merged into the lane, not rebuilt. Then every dream but `dream-act0` restaged (`content/dreams.json`): their hours moved into the game's dusk (the sun sets at 21:00 on its clock, so 19:30 had been full afternoon sun), 21:18 for Act 1 to 22:24 for Act 5; small work framed from 5–12 m (it had been 15–30 m: the Eastgate pillar was a speck); Act 3 now shows the cable reel at Farland, Act 5 goes inside the hall to the core rack, the first mast is clear of the farm's barn, `dream-lit`'s mast is in frame. Every dream ends square on its card (`ClipTurn` to the card for its rest) and closer (0.35 m), and the room's lamps are on softly in the dream, so it no longer ends dim.
- **Checked:** all six previewed step by step and looked at, three rounds (`--shots=dreams`, now with a resting picture; the quick 960×540, 2 fps line in `SYSTEMS.md`); the eye's distance and angle to each card measured (0.43 m, 0–1°); `dream-act1` and `dream-act5` recorded with `make_clip.sh` and sent; the dream and content tests; `tools/check.sh quick`.
- **Bar:** POLISH.md §1 "it looks finished" and D75 (`DREAMS.md` §5: each act's work shown finished, one ghost ahead, resting on its card). In the world (D51): the dream keeps rule 7's second exception, nothing new on screen. No new trade words.
- **Left:** street lamps never light at night, in a dream or out; the dream's fuller sound; the tower's red light; lit windows too small from the air in `dream-lit` (IDEAS, DR1's leftovers). The other four dreams to record for the reel.

## 2026-12-06: MK2, clips and the trailer (geometry lane)

- **Built:** clips at 1920×1080 (`make_clip.sh` sets the viewport in `game/override.cfg` for the run) and 1080×1920 for phones (`PHONE=1`, `--clip-phone`); a clip can hand the body to the bot (`bot` steps through `Autoplay.Do`, filmed by `Film.cs`'s easing camera, a beat after each action) and start at a moment (`setup`: `frame`, `ticket`, `evening`); `pass` (dusk falls, the windows come on), `cut … air`, places `pole:<n>` and `front:<thing>:<m>`. Nine new clips (the first customer at the frame, Jory's ticket, the evening's caller, Main Street at dusk, the pole line, the planet from the air, the ferry, the desk in 1983 and 2008) and `tools/press/trailer.json`, cut by `edit_film.py` (clip names, times from a clip's end, `size` for a phone version).
- **Checked:** every new clip previewed (`FPS=10 GFX=low`) and looked at; the finals at 30 fps and high graphics; the trailer (1:30) and three clips with phone versions sent to the owner; `tools/check.sh` (157 sim tests, `--smoke`, docs).
- **Bar:** POLISH.md §1 and LAUNCH.md §6: the clips are the real game (the bot's own hands, no staged results), hands doing the work in the trailer's first five seconds, no logo first. In the world (D51): developer flags only; nothing floats in a clip. No new trade words.
- **Left:** clip 2 ("bodge it") and a ferry crossing can't be shown honestly yet; the pole-line ride is weak; the other six dreams to stage (IDEAS). Every geometry item on the launch path is done.

## 2026-12-06: DR1, the night and dreams (geometry lane, with the gameplay checks)

- **Built:** the bed shows the night (`TheNight.cs`): you lie down facing the window, the lamps go out, the sky and the street's windows run on to the morning in 3–5 s; any key wakes you. The first sleep of each act dreams (`content/dreams.json`, seven; `DreamRules.Tonight`; `GameState.Dreamt`, saves v34; PIP's morning text opens with its line): its work shown finished, one ghost of what's next, every window lit, the dream light, `dream.pad`, ending close on its card, which gets a pencil moon. Clips and dreams share one step player (`Dream.cs`, new `drift` step). Settings → Dreams: on/off; `--clip=dream:<id>`, `--shots=dreams`, `--shots=night`.
- **Checked:** `DreamTests` and all 157 sim tests (the Act 5 script player); `--smoke`; `--shots=dreams` for `dream-act0` and `--shots=night` looked at; `tools/inworld-check.sh` (the night's fade allowed); `dream-act0` recorded with `make_clip.sh` and sent to the owner.
- **Bar:** POLISH.md §1 "it looks finished" and D75: sleeping is something you see, and the first night of the demo has its dream. In the world (D51): rule 7's second exception, the dream has the camera while you sleep; no words on screen, the mouse turns your head 20°, the morning line is on PIP's phone. No new trade words.
- **Left:** the other six dreams staged with MK2; street lamps, the fuller sound and the tower's red light (IDEAS). MK2 next.

## 2026-12-06: the launch moves to 15 July (idea session, D77)

- **Found:** news coverage (not read first-hand: partner.steamgames.com can't be reached from the cloud) that Valve cancelled February 2027's Next Fest on 30 Nov over its review backlog (reviews up to 12 working days); the next is targeted for 14–21 Jun, sign-up by 25 Apr. The owner also moved the store page to the fortnight of 14–25 Dec.
- **Decided (D77, owner):** the June festival, then early access Thu 15 Jul 2027, after the Summer Sale; a devlog every two weeks and clips build the following until then (Q7 answered: yes). Claude's order for the extra months: MK2 before DR1 (the devlog runs on it), then IW3, EA4 and DC3–DC8 on the gameplay lane after the playtest's fix pass; features freeze 1 Jun; launch on 15 Jul even if June is dropped too.
- **Changed:** `LAUNCH.md` §2–4, §6, §7, §9–10; `BUILD_PLAN.md`'s launch path (G5c–G7, P8c, P9); `CLAUDE.md`; `POLISH.md` §4; `OWNER_QUESTIONS.md` (Q7, Q28); `AFTER_LAUNCH.md`; `marketing/KOFI.md`, `STEAM_PAGE.md`, `POSTS.md` (the devlog's format). No code.
- **Left:** check the dates in Steamworks. (MK2 and DR1 were already done on the geometry lane the same day.)

## 2026-12-06: RD1, roads that meet the streets (geometry lane, with the gameplay checks)

- **Built:** streets and road gates are data (`game/content/places.json`, `ContentDb.Places`, `RoadGates`); `PlanetGen` finds every place as before and then lays each road again from gate to gate (`Regate`: 40 m straight out of the street end, a smooth curve between, heights smoothed to each end). The asphalt starts at the gate; the van's road map joins road ends to their street end or to the road they leave (Eastgate's ferry road, the first junction). New lanes (Flats Lane, Cross Lane, Chapel Lane), gardens stopping at them, trees off the roads. The gameplay tests build the planet with the gates (`TestContent.Planet`).
- **Checked:** `RoadGateTests` and all 155 sim tests (the Act 5 script player); `--smoke`; `--shots=roads` (16 gates from above, and the signs); the bot's trips from home and from the Yard to Wrenfold's and Kettle Cross's pole sites and back with no assist (`--autoplay-goto`); Act 1 with every project played four game days in 50 minutes, building the Eastgate pillar and setting out for Wrenfold, with 3 assists: a front step at Eastgate, the timesheet, and the van once stuck on the way to Wrenfold's poles with a one-point route (not seen again on the same trip: backlog).
- **Bar:** POLISH.md §1 "it looks finished": you drive off a street's asphalt onto the road with no grass gap and no gardens in the way. In the world (D51): looks and the van's routes only; nothing floats, nothing new to work. No new trade words.
- **Left:** two steep road ends (Wrenfold 15%, Millbrook 14%) for RD2; the farm's and Halden's roads stop in the grass (a yard patch; IDEAS). DR1 next.

## 2026-12-06: ROOM2, the last boxes (geometry lane)

- **Built:** Sol's Electronics is a shop you walk into (`shop.sols`): the door stands open while he is and shuts, solid, when he isn't; the counter, his shelves of modems, line cards and modules, TVs and radios, a glass case of line cards, a table of boxed modems; the bell rings as you come through the door. The counter's hotspot moved inside (`TownBuilder.ShopSolids`, `ShopCounterZ`). New models: `yard.counter`, `yard.bay`, `kit.parts-crate`, `ferry.boat`, `ferry.hut`, `nez.plaque`, `room.title-board`; the handset held up at the pause is `room.pip-handset` without its stand. Staff wear a name badge; nothing floats over them. `Props.Fallbacks` and `--shots=boxes` (`Dev/BoxShots.cs`).
- **Checked:** `--smoke` (its FALLBACK list: no labelled box; 11 code stand-ins, to IDEAS); `--shots=boxes` and `--shots=title` looked at; `tools/check.sh` (120 sim tests); the bot's first hour walks into Sol's and buys with no help (`--autoplay`: its one assist is the known one leaving Dot Brennan's house for the boxed modem, in the backlog since IW2).
- **Bar:** POLISH.md §1 "it looks finished": the places of the first hours have no grey box left, and buying a modem is walking into a shop and up to a counter. Nothing floats (IN_WORLD: Jory's name came off the air onto his chest; NezTel's plaque is a thing on the wall). No new trade words. Pictures: `-sol`, `-sol-door`, `-sol-inside`, `-sol-counter`, `-yard`, `-yard-counter`, `-yard-bay`, `-crate`, `-farm-yard`, `-ferry-boat`, `-ferry-hut`, `-staff`, `-nez-plaque`, `-title`, `-pause`.
- **Left:** the code stand-ins (switchboard bell and cord shelf, keepsakes, HO2's pieces, Sol's window cards), Sol's light left on at night, his windows still opaque from the street (IDEAS). RD1 next.

## 2026-12-05: things that did nothing, and the words (gameplay lane)

- **Built:** the notebook's support, billing and later install stages now do something (`WorkRules.FaultDayCost`; billing's `UnpaidPermille`: by hand 3 bills in 100 never come in, the bookkeeper halves it, the platform collects all; a later stage raises the hired hand's accuracy, on load too) and say so; possessives from the customer's house (`PeopleRules.Whose`, `WhereAt`: never "The Achterbergs's"), names without "(pub)" (`NameOf`), a business's install "on their premises", titles mid-sentence keep their capitals (`Core/Words.Mid`: "TV"); Jory at the door from six (the sim took tickets before eight) and the line says which house he's at; the drip loop hides the straight lead-in; JOB SHEET above the printed lines (and the clipboard's last line back on the paper); a set-down ladder lies flat (it stood on its feet leaning on nothing). Q29: English only at early access.
- **Also:** road signs where every road leaves a place (`Fingerposts.cs`, `--shots=signs`): nothing pointed the way to a village before, and the "what next" line names the place a job is in ("Eastgate, 485 m"); the line plan draws who rings whom (`PlanSheet.Ties`).
- **Checked:** `tools/check.sh` (153 sim tests; `A_later_stage_does_something`); the first hour at speed 3 with 0 assists; `--shots=house`, `--shots=sheets` (`-sheet-blank`), the default `--shot`; a text sweep of two whole runs (`TextSweep.cs`, opt-in).
- **Bar:** serves `POLISH.md` §1 (doing something is doing something: nothing in the notebook takes money for nothing) and DEPTH R1 (support is now a real choice); risks R-money: the script player takes the bookkeeper when the "what next" line suggests it; seeds 1983, 7 and 42 start every act inside their money bands (seed 7 was $1 under at Act 2 before), pace within half an hour of before.
- **Left:** no line points at the bookkeeper but the notebook and the month's close ("$X of it never came in"); the Act 1 all-projects run plays the moved Eastgate pillar clean, with 2 walking assists (backlog).

## 2026-12-05: the inbox by the standing rule (gameplay lane)

- **Built:** PIP's long sayings in parts (`PhoneView.Parts`); a cord left in overnight named in the morning text (`EveningBoard.Forgotten`); the timesheet books odd jobs and orders at their own minutes (`OddJobTask.For`); a strange job's person stays home while their part waits (`QuestRules.Keeping`); an untaken strange job lapses after a week and the latest act's comes first (it blocked the rest for good); the notebook's street pages say who is "not yours yet"; *Bring the valley home* moved off the Yard's wall (its points were inside it: Act 5's four assists) and Eastgate's trunk cabinet off the cold store's front.
- **Checked:** `tools/check.sh` (150 sim tests: `No_project_stands_inside_a_building`, the lapse, the cord, `Keeping`); `--from=act5` builds the valley with no assist; `--shot-projects` and `--shots=hands`.
- **Bar:** serves `POLISH.md` §1 (every point reachable, nothing hiding another) and R5 (ties you can read); risks none. Q28 asks about the floating marks before the demo.
- **Left:** the bot's walk home on foot at bedtime when the van is far (`--from=act1`).

## 2026-12-05: the walking stops, and the phone pass (gameplay lane)

- **Built:** `SphereBody.Unsnag`: a body that hits only floor and moves nowhere with walk held is lifted 3 cm free (the capsule caught on the ground's own mesh; a player would have stood there until they jumped). The bot walks into a house for an install's socket and inside staples (it pressed them through the wall), steps behind the van for kit on its tailboard and off the van before a walk; `SNAGS` and `take-miss`/`miss` pictures in the autoplay. PIP's phone: seven lines at most, the extra line only while PIP is quiet; it no longer scrolls.
- **Checked:** `tools/check.sh`; `--from=act2`, `act3` and `act4` one act on each with 0 assists (lifted 7, 1 and 84 times); the demo at speed 3 to its end with 2; `--from=act5` 4 assists, all the yard's path map (backlog); `--shots=hands` and the default `--shot` set.
- **Bar:** serves `POLISH.md` §1 (a player never freezes mid-walk) and IN_WORLD (the phone is a glance, not a page); no DEPTH rule, risks none. Nothing floats. No new trade words.
- **Left:** the bot-only misses (tailboard takes in filmed runs, the yard's path map, a timesheet aim): engineering backlog.

## 2026-12-05: HO3, every project hands-on, Acts 2–5 (gameplay lane)

- **Built:** the climb (`ClimbVerb`: a ladder on the part, your head goes up it, the part turns solid; out from the spot where there's no model, as at Halden's frame); kinds and routes for Acts 2–5 (65 of 109 steps are verbs now: carry, run, connect, test, climb, remove, wait); street boxes as cross-connects from the job card (exchange side, street side, red-tagged wet pairs, from the seed); the data centre's kit ghosted while under way; storm damage mended at its site by the same verbs. The autoplay plays them all. A crash fixed: a screen's scrollbar coming and going flooded Godot's message queue in long runs (`ModalView`, `ScrollMode.Reserve`).
- **Checked:** `tools/check.sh` (the Act 5 script player; `ProjectTests`: the box plan is the same for the same seed); `--from=act2` to Act 3 and `--from=act3` to Act 5 with no step done for the bot (the assists left are walking stops); `--shots=verbs` (climb, climb-top, climb-hall, connect).
- **Bar:** serves `POLISH.md` §1 (doing something is doing something: no points-and-hold where a verb fits) and R8 (a verb in seconds inside a project in half an hour); risks R8 too (more walking per project), so clicks and minutes were kept and the pace is unchanged. Nothing floats: the ladder, the job card and the test lamp are things. Trade words: jumper and the pillar as a cross-connect, already in `GLOSSARY.md`.
- **Left:** the walking stops (backlog); `wp-*` empties in the models (routes are in data).

## 2026-12-05: QU2, the other seven strange jobs (gameplay lane)

- **Built:** Gerald (a cockatoo chewing Kettle Cross's cable: climb, join, test, then a steel guard or an offcut on the pub sign), Dial-a-Story (the school's story line, the phone box engaged at seven, a line card or stories at half six), the Man with the Logbook (his set on the rug, the modem bank's case back on, ferrites and an earth), the Tree in the Way (the farm mast's afternoon sag, Ma Pruitt's gum: a free line for life or $300 of mast), the Bite (the OTDR's early echo, Brine & Sons' boat, three days for the cable ship, the splice), the Coils of 1961 (three pits on the Highmoor hill road, the tin) and the Box Nobody Owns (round the back of the cold store: a slot in the hall or the plug pulled). All data in `quests.json`; one new rule: an answer can cost money (`QuestOptionDef.Cost`). Their places and keepsakes are code-built boxes; nine keepsakes on the shelf in two rows. Quest verbs have the body, so a quest's climb is HO3's ladder.
- **Checked:** `tools/check.sh` (148 sim tests: `QuestTests` has Gerald's guard paid for, refused without the money, and a free answer given in debt, which the pictures caught failing); `--shots=quests` walks all nine and the shelf.
- **Bar:** serves DEPTH R1 (a real choice: money, goodwill or a day, no single right answer) and `STRANGE_JOBS.md`; risks the pace, which it leaves alone (optional, the script player never takes one, the Act 5 run unchanged). Nothing floats: deliveries are the machine and the door, readings on PIP's phone. Trade words used: busy hour, line of sight, OTDR, loading coil, earth, ferrite (`GLOSSARY.md` has them, or the field notes say them in plain words).
- **Left:** three-way choices were cut to two (E and R); letters and a note under the wiper as deliveries; Dial-a-Story's callers aren't on the Board's lamps; the modem case is a plain box.

## 2026-12-05: DEMO1, the demo (gameplay lane)

- **Built:** an act cap (`GameState.ActCap`, never saved): a build exported with the `demo` feature, or run with `--demo`, stops at the end of Act 0, and nothing offers Act 1 early; the quiet line says so. A card turns up propped on the answering machine (`DemoView.cs`, `CardView` with its own sides): that's the demo, the save carries on in the full game, wishlist it on Steam; PIP's phone says where. The title letter says DEMO. Presets *Linux Demo* and *Windows Demo*; `release.yml` zips them beside the full game.
- **Checked:** `tools/check.sh` (146 sim tests: `DemoTests`); `--demo --shots=demo` (the card on the desk and both sides in your hands); `--demo --autoplay --autoplay-until=demo` played to the end at normal speed: the card on 7 Jan 12:48 (`demo:card`), 2 assists, both stalls about 3 m short with nothing in the way (backlog); the first hour alone plays with 0 assists; sped up (speed 3) it still hits the 7 Jan message-queue crash (backlog).
- **Bar:** serves `LAUNCH.md` §2 (the Next Fest demo) and `POLISH.md` §1 (the demo ends on a thing in the room, not a screen); no DEPTH rule. Nothing floats: the card is paper read in your hands. No new trade words.
- **Left:** the walking stops (engineering backlog, now with what the body bumps into); the export presets untried until the first release run; the Steamworks upload (the owner's).

## 2026-12-04: LK1, the launch kit (gameplay lane)

- **Built:** the game's files in a plain `TELO` folder (`use_custom_user_dir`: `%APPDATA%/TELO`, `~/.local/share/TELO`); a player's saves and settings come across from the engine's old folder once, never over a game (`SaveSlots.MoveFromOldFolder`). Settings' last line, *Saves and logs*, shows the path, opens it and says what to send with a report (the newest save and `logs/godot.log`). The title letter's **The directory**: the credits as a 1983 phone-book page (`directory.json`, `UI/DirectoryView.cs`), the engine's licence and its parts' notices overleaf. `LAUNCH.md` §5 names the Auto-Cloud roots. `--autoplay-until=fixed` (with `--autoplay-fault`) plays a planted repair to the end.
- **Checked:** `tools/check.sh` (145 sim tests: `TheDirectoryHasNoBlankLines`); `--shots=title` (`directory=True oldFolderMoves=True`, both pages photographed); `--smoke` unchanged.
- **Bar:** serves `POLISH.md` §1 for a stranger's copy (saves findable and synced, a way to report a problem, credits and the licence a shipped game must carry); no DEPTH rule. Nothing floats: the directory is paper on the title letter. No new trade words.
- **Left:** the owner's listing (Q27); Ko-fi supporters added by hand before each build; DEMO1 next.

## 2026-12-04: HO4, no jobs done at the door (gameplay lane)

- **Built:** repairs at the spot (`RepairJob`): lift their handset (dead), check the line out from the socket (socket, skirting cable, junction box, lead-in: green when fine, red where it is), redo that part, listen again; the fault closes only then. Faults know their part (`Fault.Stage`, from what the install skimped; saves v33). A job sheet's callback is its one pale mark. Odd jobs at Sol's counter and the farmyard are a bench like a house's rug. The bot repairs by the same book; its minutes vary by part (22–48).
- **Checked:** `tools/check.sh` (144 sim tests: `RepairTests` ×2); `--smoke` (`REPAIR OK`); seeds 1983, 7, 42: 21.8 / 23.5 / 21.9 h, $298.9k a year into Act 6; `--shots=repair`; autoplay to Act 2.
- **Bar:** serves `POLISH.md` §1 (doing something is doing something: no door holds left at houses) and R10 (the fault is where it was skimped); risks R8 (a repair is more walking: measured, the run is unchanged). Nothing floats: marks on the parts, the handset, PIP's phone. No new trade words.
- **Left:** a business's fault worked inside, a half-done repair saved, the bench's floating title (IDEAS); LK1 next.

## 2026-12-04: IN3, the job sheet: stars and callbacks (gameplay lane)

- **Built:** from the end of the first hour the customer signs your sheet (`Town/JobSheets.cs`): 1–5 stars and a line, judged only on what they can see (`Seen` from `InstallJob.Evaluate`: skipped clips, second screw, staples; untested; over 30 minutes late), never a loose termination or a damp box. A complaint is a callback: back at their door with the toolbox before it breaks, the defect goes and a star comes back. Stars move their mood and, gently, their ties' (Q25); staff sheets from their own dice. The clipboard by the door shows the signed sheet; the spike on the desk stacks them (`JobSpike`). Saves v32.
- **Checked:** `tools/check.sh` (142 sim tests: `JobSheetTests` ×2); seeds 1983, 7, 42: 22.4 / 23.7 / 21.9 h, $298.8k a year into Act 6 on the test seed (cap $300k); seeds 7 and 42 start Act 4 at $846 and $537 (band $1,500, a note); `--shots=sheets`; IN2's autoplay to the end of the first hour.
- **Bar:** serves R10 (a skipped clip is a named person's complaint, in their words) and R5 (Q25: stars travel along ties); risks R8 (callbacks are short door holds until HO4) and the cap. Nothing floats: the clipboard, the spike, PIP's phone. Words: job sheet, callback (PIP `w.jobsheet`, `w.callback`).
- **Left:** the top sheet read in your hands, callback tickets for staff, a twist's mess on the sheet (IDEAS); HO4 next.

## 2026-12-04: IN2, a steady hand at the terminations (gameplay lane)

- **Built:** the junction box's and the socket's first action is a termination: hold E and let go as the screw seats (`InstallJob.Judge`, pure: seat at 750‰ of the hold, window 75/55/40/25‰ by tiredness, doubled by Settings → Steady hands: generous). Early is loose (passes the test, breaks later), late or held through is a nicked wire (the test sends you back); both `hidden`. Shift+E: half the hold and the minutes. `TiredSlip` is gone. The bot aims with a person's hand (`Simulation.SteadyHand`, ±60‰). In the world: a let-go hold (`Interactable.LetsGo`), the brass screw turning in, flush with a click, the driver quiet, shaking when tired; PIP's `termination` and `shaky`; the standard's words moved into `PipTips.Words`. Saves v31.
- **Checked:** `tools/check.sh` (140 sim tests: `TerminationTests` ×3); seeds 1983, 7, 42: 22.0 / 23.8 / 20.6 h, $298.5k a year into Act 6 on the test seed (cap $300k: the perfect bot broke it at $300.8k); `--shots=screw`.
- **Bar:** serves R10 (a hurried or tired hand is a named person's crackling line later) and R1 (Shift: quicker or surer); risks the first hour (a new feel on the first install: the generous setting and PIP's line) and fairness for players with slow hands. Nothing on the glass: the screw and its sound are the gauge. New trade word: termination.
- **Left:** the box model's own terminals beside the one you turn; a chewed slot seen, not only heard (IDEAS); IN3 next.

## 2026-12-04: IN1, the standard and the house (gameplay lane)

- **Built:** R no longer hurries an install (`Rush` gone). Seven points of the standard beyond the job (`InstallJob.Standard`: clips, drip loop, seal, wall plugs, spare pair, second screw, staples), open once their stage begins; each house needs 0–2 of wind, rain, soft render, children from the seed (`HouseNeeds`; none in the first hour, `Simulation.HouseOf`). A needed point skipped is a defect of its kind (`LatentDefect.Kind`, saves v30); storms find only `weather` ones. No spare pair: the next extension starts at the box. In the world: pale marks and their pieces (`InstallSite.Std`), the tells on every house (bent aerial, damp stain, cracked render, trike), PIP's `standard` line; drip loop, wall plug and spare pair in `GLOSSARY.md`.
- **Checked:** `tools/check.sh` (137 sim tests: `StandardTests` ×5, seven old tests moved off `Rush`); seeds 1983, 7, 42: 22.8 / 23.2 / 22.1 h; `--shots=house` (a house per tell, the standard open and done, inside).
- **Bar:** serves R1 (read the house: do it or save the time) and R10 (a skipped point is a named person's bad line when the weather or the children find it); risks R8 (a few more minutes on some installs) and the first hour's pace (kept plain). Nothing floats: the tells are on the house, PIP's phone teaches it once. New trade words: drip loop, wall plug, spare pair, each in PIP's line.
- **Left:** the straight lead-in beside the drip loop, standard pieces after a load, the twist's unused defect text, models for the tells (IDEAS); IN2 next.

## 2026-12-04: DP4, NezTel answers back (gameplay lane)

- **Built:** NezTel's three moves (`Nez/NezMoves.cs`, `GameState.Campaign`: saves v29), each on a day from the seed: the pole fee (Act 3; a notice outside your door, the council's vote four weeks on, its councillors the businesses you serve, re-voted monthly), the price cut (Act 4; your biggest town, $3 a line for twelve weeks: hold and lose 4% a week, or match in the notebook and they give up in four), the loyalty offer (Act 5; the van on your best street, the unhappiest under 60 leaves each week). The written plan judged the vote by nines; Act 3 runs at 89–94%, so it could never be won: the council is the readable answer.
- **Checked:** `tools/check.sh` (132 sim tests: `NezMovesTests` ×5); seeds 1983, 7, 42: 23.9 / 24.1 / 20.9 h, every vote won 14–16 of 17; `--shots=nez`.
- **Bar:** serves R9 (NezTel acts, readably: each move has a thing in the world and an answer) and R1 (match or hold); risks R8 (moves are choices, not hours: Acts 4–5 still idle). Nothing floats: the notice, the leaflet, the van, PIP's phone, the notebook. No new trade words.
- **Left:** a notice in the paper, the bot ever matching, NezTel after Act 5 (IDEAS); IN1 next.

## 2026-12-04: DP6, old towns (gameplay lane)

- **Built:** towns on the modem ladder (`Town/OldTowns.cs`): Millbrook and the Farland coast are on dial-up; a month after broadband comes they're restless, NezTel leaflets them and takes 4% of their lines a week. Each has a small optional upgrade at its exchange (`proj-up-millbrook`, `proj-up-farland-coast`: rack, re-jumper, test) that gates nothing, raises its fee $3 a line and brings lost lines back by word of mouth (`RegionFull`, `Leafleted`: saves v28). The what-next line offers it; the bot buys the parts the line names. In the world: the leaflet on your floor, PIP's line, the line plan's pencil note.
- **Checked:** `tools/check.sh` (127 sim tests: `OldTownsTests` ×3); seeds 1983, 7, 42: 23.8 / 24.1 / 20.8 h, both towns upgraded in Act 4; a year into Act 6 $296k on the test seed (the $300k cap: $5 a line broke it, so $3); `--shots=oldtowns`.
- **Bar:** serves R4 (towns age, not only houses) and R1 (which town first, now or after the next build); risks R8 (Act 4's idle days unchanged: the upgrades are short). Nothing floats: the leaflet, PIP's phone, the plan's pencil. No new trade words (dial-up and broadband are plain words; the test step reads "sync", already in `GLOSSARY.md`).
- **Left:** a leaflet you pick up and read (IW3); Act 4's idle days (DP4 next).

## 2026-12-04: mistakes and installs, an idea session (docs only)

- **Asked:** how mistakes are made and whether they can be refined; then the owner: replace R with real fast-or-careful work, plan the install, and customer reviews after the tutorial, with fix-it-later-or-it-breaks.
- **Found:** every mistake ends as the same fault and the same hold-E fix; staff mistakes are dice you can't touch; from Act 3 your own work can't go wrong unseen; storms surface everything at once.
- **Decided (owner):** plan + steady hand, and a signed job sheet with a star rating (D76). Written: IN1 (the standard and the house), IN2 (terminations), IN3 (stars and callbacks) in `BUILD_PLAN.md`, HO4 amended, Q25 (stars travel along ties), Q26 (before the demo), IDEAS shaped.
- **Left:** the player laying the lead-in's route, the standard for odd jobs, fittings and projects, stars on orders (IDEAS).

## 2026-12-04: DP5, storm days, with PT1, the playtest's Act 3 hour (gameplay lane)

- **Built:** storms from the seed (`Town/StormRules.cs`): two to five an act from Act 1, forecast in the morning text and on the radio at 17:00. That night every hidden defect surfaces, lines two modems behind lose their modem one in four, and from Act 3 a linked town can go down (`GameState.Down`, saves v27): it loses lines to NezTel daily and pays nothing until mended at its cable pit (test, make good, test). The morning after lists what's down by importance. Merv the lineman (`repair` stage 1) takes house faults at 85%. In the world: a grey sky without sun or stars, thick haze, a synthesised gale, the radio's dial lit, the pit with a branch across it (`Storms.cs`). PT1: `release.yml`'s *playtest* box adds Act 3 starters (they never save).
- **Checked:** `tools/check.sh` (124 sim tests: `StormTests` ×4); seeds 1983, 7, 42: 23.7 / 24.0 / 20.7 h, repairs in every act from 1, Act 4 starts $5,410 / $1,949 / $5,385; `--from=act3` under xvfb; the starters run.
- **Bar:** serves R8 (a rush then quiet), R4 (old kit breaks first), R10 (hurried work comes back) and R1 (which first is yours); risks R8 (the first storm can bring 18 faults: a wall, not a rush? IDEAS). Nothing floats: the radio, the sky, the pit, PIP's phone. No new trade words. Pictures looked at: `-storm-clear`, `-storm-town`, `-storm-radio`, `-storm-pit`, `-storm-mended`, `a3-room-desk`.
- **Left:** the owner runs the playtest release by hand; rain, lightning, the window pane, a branch on each broken lead-in (IDEAS); DP6 next.

## 2026-12-04: DP3, old kit, houses (gameplay lane)

- **Built:** the modem ladder (`Town/Upgrades.cs`): the first modem, the 2400, a new 14.4k and broadband (`proj-dslam` now costs $300 a month and pays per house upgraded). A step arrives when its page or project does; its calls come as a wave on their own dice (the keen first, then word of mouth along DP1's ties and the town) and wait on the answering machine; Sol's price for it falls every few weeks from its arrival day; a house two behind for a month loses 3 a week and goes to NezTel under 40 until an upgrade visit. Saves v26. Sol's price card in his window, the walker's "on a 2400, two behind", PIP's morning text. Fixed: the bot stood three weeks at a Millbrook door with no modems.
- **Checked:** `tools/check.sh` (120 sim tests: `UpgradeTests` ×4); seeds 1983, 7, 42: 21.3 / 19.4 / 19.3 h (17.4 / 15.2 / 15.6 after OJ1), Act 4 2.0–2.5 h (was 0.3–0.4); the run floor back to 20 h and Act 4's band to $1,500 (D41).
- **Bar:** serves R4 (old kit ages), R6 (demand comes as waves), R7 (early costs margin, late costs customers) and R1 (whom to upgrade first); risks R8 (Acts 4–5 still mostly idle days; seed 42's Act 4 under its band). Nothing floats: the card on Sol's glass, the walker's line, PIP's phone. New words with PIP lines: line filter, setup string, sync (`GLOSSARY.md`). Pictures looked at: `-sol`, `-sol-prices`.
- **Left:** Jory on upgrade visits (with DP5's repair ladder), the upgrade kit's props, the late acts' idle days (IDEAS); DP5 + PT1 next.

## 2026-12-04: OJ1, odd jobs to Sol's counter, and DP2, the interest meter (gameplay lane)

- **Built:** from Act 3 the town's repairs go to Sol (`TownRules.SolTakesRepairs`): no new odd jobs, any not on your bench handed over, a REPAIRS card in his window (`shop.repairs-card`, a box), and now and then one of his bodges comes back as a fault on a customer's line (7% a day, "Sol says it's the phone company"). The "what next" line's quiet days say what you're waiting for and what comes in on the 1st (`Guidance.Quiet`); the machine no longer takes calls from nobody. Fixed: `--from=act3` never reached Act 4 (the shortcut skipped the pages a player recalls). `Act/Interest.cs` counts where each act's hours go, quiet and idle days, choices a day and the dullest stretch: the script player and the autoplay print `INTEREST` lines.
- **Checked:** `tools/check.sh`; `SolTests`; seeds 1983, 7, 42: 17.4 / 15.2 / 15.6 h to Act 6 (31–32 h before), no odd jobs from Act 3; `--shots=sol`.
- **Bar:** serves R2 (the job changes: odd jobs end when you've a company to run); risks R8 (pace: Act 4 is 0.3–0.4 h with 117–148 idle days, so the run floor is 15 h until DP3–DP6, D41 amended). Nothing floats: a card on the glass, PIP's `sol` and `solfault` on the phone. No new trade words. Pictures looked at: `x-sol`, `x-sol-card`.
- **Left:** DP3, DP5, DP6 must fill Acts 4–5 (put the 20 h floor and Act 4's $1,500 back); Sol's display window is opaque (IDEAS).

## 2026-12-04: dreams, an idea session (docs only)

- **Asked:** dreams that play while you sleep, like cutscenes, to show the game off and make it feel premium.
- **Found:** sleeping is instant today (no night at all); Acts 4–5 sleep two days in three, so dreams must be rare; the clip player (MK2) and every project's hidden finished model already exist; you are Nez living backwards (D35), so a dream of what's ahead is remembering it.
- **Decided (owner):** a short night on every sleep, a 30–40 s dream of the age ahead on each act's first night and the night the board is lit (seven), built in the geometry lane's spare week of 11 Jan (D75). Written: `DREAMS.md`, DR1 in `BUILD_PLAN.md`, IN_WORLD rule 7's second exception, `LAUNCH.md` §4, Q24.
- **Left:** Q24 (glimpses of places you can't reach yet, as ghosts); replaying dreams and comedy nightmares parked in `DREAMS.md` §7.

## 2026-12-04: the late game, an idea session (docs only)

- **Asked:** the owner: "How are we currently feeling about the gameplay loop?", then "yes, run the idea session".
- **Measured:** a throwaway harness over the bot (`Bot.Choose`, `Actions.Perform`), seeds 1983, 7, 42: 32–35 h; from Act 3 only the build is left (towns sign up by themselves, nothing breaks, nothing to decide); Acts 4–5 are 75–83% $20 odd jobs, which the "what next" line sends you to; without them 18–23 h, Act 4 under an hour; early access spans about thirteen months of game time, so DP3 by the year would barely show. `DEPTH.md` §5.
- **Decided:** D74, the owner chose "keep it running first" (over contracts and the founder's desk) and an hour of Act 3 in the playtest. Items OJ1 + DP2 (now), DP3 re-keyed to progress (14 Dec), DP5 storms + PT1 (21 Dec), DP6 old towns + DP4 (4 Jan); it first moved DP1 after launch, then found a parallel dev session had built it that morning, and kept it as built (merged on the way out). Q22 answered, Q23 added. `DEPTH.md` §3 no longer claims the sky draws weather (it doesn't).
- **Left:** contracts, hurry a crew, messages away from home and the founder's desk are shaped in `IDEAS.md` as the next levers.

## 2026-12-04: DP1, who calls whom (gameplay lane)

- **Built:** `Town/Ties.cs`: each home, shop and business rings one to three others on its site, nearer likelier, the shop and businesses four times likelier, both ways; derived from the seed and `lots.json` (`rings`, Mrs. Feeney's set), never saved. The machine's enquirer is weighted by happy customers they ring and the sign-up names who told them; satisfaction ±1 a week by whether most of the people they ring are yours; walkers visit them; the notebook's street pages; PIP's `ties` line. Fixed: staff held tickets nobody could do yet and froze the run (`StaffRules.Waits`).
- **Checked:** `tools/check.sh` (115 sim tests: `TiesTests` ×2 and the staff ticket test); five seeds before and after; `--shots=hands` (the street page).
- **Bar:** serves R5 (who you connect first matters: a connected street climbs to 100, a lone line sits near 70) and R1 (a choice of whom to wire next); risks R8 (pace: Act 1 −25%, Act 3 +19% on five seeds, total −1.2%). Nothing floats: the notebook in your hands, PIP's phone, walkers. No new trade words. Pictures looked at: `-hands-notebook-ties`.
- **Left:** ties on the line plan (IDEAS); Act 3's length (engineering backlog, the pace).

## 2026-12-04: ROOM1, rooms that are lived in (geometry lane)

- **Built:** four furnished front rooms for the houses (`house.interior-a`…`-d` in `tools/models/town.py`: hall table and phone, sofa, rug, television, bookcases, pictures, a fireplace, a piano, a cat) and eight wallpapers (a new bold pattern), both picked by the lot in `World/HouseRooms.cs`; collision from the models' `solid-` boxes. Your room's shell is the `room.shell` model (two-tone paint, joists, damp, pendant, the window's frame and blind, a shelf of radio parts) over `RoomBuilder`'s collision. Halden's rooms are `dc.interior` (`tools/models/dc.py`): walls and lintels with name boards, open fire doors, cable trays and drops, the chilled-water pipes to the cooling units, the 415 V switchboard, the Planning Room's clutter, the Meet-Me splice bench. `--shots=rooms`.
- **Checked:** `tools/check.sh quick`; `--smoke` (SMOKE OK: install points and bench jobs line up); `--from=act5 --shots=rooms` (your room from three sides, each house layout from two, four Halden rooms).
- **Bar:** POLISH §1 "rooms that are lived or worked in": met for your room, the town's houses and Halden; Sol's, the Yard and the farm are ROOM2. The style stays (low-poly, flat, a few colours each). Nothing floats; no new words. Pictures looked at: every `--shots=rooms` picture.
- **Left:** more layouts, lettered room names, doors that open (IDEAS).

## 2026-12-03: MAP1, the line plan (gameplay lane)

- **Built:** `Net/NetPlan.cs` works out your network as a plan from the game (never saved): each cable a row of its homes in pair order, a terminal every four pairs, a lead-in to each home that is yours (pencil while waiting, ink once wired), the farm's pole line, places from each project's new `plan` hint (`projects.json`; cables carry `plan` and `via` in `cables.json`, `ContentDb.Validate` checks them), struck through when given up for another, faults ringed in red. `World/LinePlan.cs` hangs it as an A0 sheet over the desk beside the line rack, drawn by `UI/LinePlanView.cs` in a `SubViewport`, larger while the network is small; the crosshair's point on it names the nearest mark on PIP's phone (`NetPlan.Line`: whose line, number, pair, terminal, since when, any fault), a real red pin on a fault. `--shots=plan`.
- **Checked:** `tools/check.sh` (112 sim tests with the new `NetPlanTests`, smoke, docs); `--shots=plan` after the first hour, in Acts 1, 3 and 5.
- **Bar:** serves R5 (the network is worth more than its lines: you see who is yours, street by street, and DP1's ties can be drawn on it) and R10 (choices show later as people: a fault is a named home with a red pin); risks R8 only if nobody looks at it (a playtest question). POLISH §1: it looks finished (cartridge paper, ink and pencil, a tea ring), but the sheet and pin are placeholders (IDEAS). Nothing floats: read from standing, PIP's phone carries the words. New words: none (pair, terminal and lead-in are WD1's). Pictures looked at: `--shots=plan` after the first hour, Acts 1, 3 and 5.
- **Left:** the sheet and pin models (IDEAS); Act 6's masts will crowd the right half.

## 2026-12-03: the working environment reviewed (tools, gameplay lane)

- **Asked:** the owner: is the environment right for developing the game, and would `/goal` help.
- **Measured:** `tools/check.sh` 49 s (build 2 s, 111 tests 20 s, smoke 28 s). A `--shots=` run: 14 s to start, 20 s to settle, about 9 s a picture at 1600×900 (5 s at 960×540); the first run in a container is 30 s slower. The setup script, Godot 4.7.1, .NET 8/10, Blender 4.0 and ImageMagick are all there; no graphics card, sound or Windows (the owner's PC does those).
- **Built:** `tools/done.sh <item> <lane> [part]`, the end of a dev session checked: full check, in-world check, the item ticked and archived, NEXT_SESSION and the log naming it, the log's new **Bar:** line (DEPTH, POLISH, words, pictures), committed and pushed; prints `DONE OK`. `/dev` names the bar before building and ends with it; `/idea` names the rule each option serves. `SESSIONS.md`: the Bar line and unattended runs with `/goal`.
- **Left:** nothing; the next items are unchanged (ROOM1, MAP1).

## 2026-12-03: TREE1, the memory wall (gameplay lane)

- **Built:** `Tree/TreeView.cs` lays out every Almanac page and project as cards in act columns with string from each need to what it opens (and to the act it opens); `World/MemoryWall.cs` draws them as index cards, pins and string on a cork board on the south wall of your room (`Wall.cs`). Done cards are written up and ticked, open ones carry a red pin and their cost, ahead ones are blank with one remembered word (`word` in `projects.json` and `almanac.json`) and a year; the 2035 column is written from the start. PIP's phone says what a card needs and costs; E takes a page's card off the wall to read and recall (`UI/WallPageView.cs`). The coat and hat in `room.clutter` moved right of the door.
- **Checked:** `tools/check.sh` (111 sim tests with the new `TreeTests`, smoke, docs); `tools/inworld-check.sh`; `--shots=wall` at a new game, Act 2 and Act 5.
- **Left:** strange jobs as postcards on the wall (IDEAS); the 1983 catalogue's products aren't on it; Act 7's column is a header only. Models for the board, cards and pins wait for the geometry lane.

## 2026-12-03: SB3, the frame's models (geometry lane)

- **Built:** thirteen `frame.*` models in `tools/models/room.py` (bay, 10-pair strip, pair, module of eight, punch terminal, ring, trough, reel, job clip, flag, shelf, cable entry, coiled tail) and `kit.module-box` in `batch.py`, built to `SwitchboardStation.cs`'s layout rather than read back from anchors. The station stretches each bay and its trough, shows the tea ring on the Board's side, paints the tail the cable's colour, brings each cable up through the shelf, and lays the jumpers in the trough. `docs/props/switchboard.json` rewritten; Eastgate's cable renamed "Eastgate main" (prompts said "cable cable's").
- **Checked:** `tools/check.sh` (build, sim tests, smoke, docs); `--shots=hands` from Act 1 with the frame pictures; the switchboard press shot re-rendered.
- **Left:** the spike, the punch-down tool and the strip box are on paper only (IDEAS); the cards, chalk and red tags stay code-drawn.

## 2026-12-03: SB2, growing the frame (gameplay lane)

- **Built:** cables a project brings are landed by hand (`LandStage`: the tail coiled under its chalk outline, strips mounted, tail dressed in, pairs punched down, tested); wet pairs seeded per cable (red tags from the test set, or found dead at a customer's TEST); the pair change onto a spare pair (frame-only); modules bought at Sol's (R), carried from the van as a box and fitted in the next outline; the hurried jumper that lands on the pair beside its own. Staff skip unlanded cables; decrees land them. Saves v25 with a migration.
- **Checked:** 110 sim tests (four new in `FrameTests`), the script player (35.0 h to Act 6, was 34.7), `tools/check.sh`, `--shots=hands` from Act 1 with the new landing pictures.
- **Left:** the pair change's house end, the punch-down tool and the label maker (IDEAS); the frame's models are SB3.

## 2026-12-03: SB1, the frame (gameplay lane)

- **Asked:** "auto continue through development steps" after the frame's idea session: SB1, then SB2 and SB3.
- **Built:** `game/content/cables.json` (seven cables, each lot's pair in street order, checked by `ContentDb.Validate`); `SwitchRules` reads the frame: `FindPair` (the probe's hot-and-cold sweep), dead numbers seeded per module (`FitModule`), `Mend` (30 minutes held), `HotWire` as R's hurried jumper straight across. No save change (v24): the pair is derived from the lot. `SwitchboardStation.cs` rebuilt in boxes as the frame: street strips with colour bands, modules of eight numbers, rings and trough, the job clip's card, chalk outlines for what's still to land. How to Play, PIP's lines and the bot's keys follow.
- **Checked:** 106 sim tests, `tools/check.sh`, `--shots=hands` from Act 1.
- **Left:** the jumper whose street end can be on a neighbour's pair (the hurried cross) and landing cables by hand are SB2; models are SB3.

## 2026-12-02: the frame, an idea session (docs only)

- **Asked:** the owner: the switchboard "connects too linearly, 1-1, 2-2, 3-3, then 2 faults go to the spare, that's not a game, that's an abacus"; plan something interesting to work, with visual clues to what's next ("pick up a cable, then patch it to a board"), extendable or replaceable in the game, and upgradeable; "I doubt it's just geometry".
- **Decided (proposed):** D71, `docs/THE_FRAME.md`, mock-up `docs/img/frame-plan.jpg`. The switchboard becomes a real wall frame: each street's cable on 10-pair strips (the pair is where you live), numbers on modules of eight (the number is when you joined), jumpers between, so they cross. Twists belong to things (wet pairs per cable, dead numbers per module, "pair ?" on houses with NezTel's old lead-in), found early by testing. Clues on the things: the card clip's flag, colour bands shared by card and strip, tagged cable tails and chalk outlines, the exact pair glowing only the first three times. It grows by landing cables and fitting modules from Sol's; a proper frame and cutover night come after launch.
- **Items:** SB1 and SB2 on the gameplay lane before TREE1 (weeks of 7 and 14 Dec), SB3 models on the geometry lane (14 Dec); SB4–SB5 in `AFTER_LAUNCH.md`. Calendar in `LAUNCH.md` §4. Open: Q18–Q20.

## 2026-12-02: WD1, the trade's words, Acts 0–1 (gameplay lane)

- **Built:** Acts 0–1's names and step text in the trade's words (D68, `GLOSSARY.md`): the Eastgate pillar (footing, main cable, main pairs), a second main cable in NezTel's old conduit and their easements office, Wrenfold's easement, pole terminals in every village, the install's lead-in and main socket (also the second line, the crackling line's lead-in joint, the door's socket fitting); later acts' mentions of the same box say pillar. Ids, enums and model ids unchanged. PIP's word lines (`PipTips.Words`, `Spot`): thirteen words, each said once the first time you do something named with it (`FirstPersonController.Did`, plus the step's own words in `ProjectDone`/`QuestDone`); the switchboard's first tip names the frame. The test step stops saying "test set" when it names the insulation tester; How to Play's stale lines (leaning in, the bar, words in the middle of the view) fixed.
- **Checked:** `tools/check.sh` (103 tests, the Act 5 script player, `--smoke`, docs); a grep of Act 0–1 text for the "Say this, not that" list is empty; `--smoke` checks PIP explains the jumper when you take one; `tools/inworld-check.sh`.
- **Left:** Acts 2–5's words (HO3); whether the first install's run of PIP lines is too many (the playtest).

## 2026-12-01: QU1, strange jobs, Act 0's two (gameplay lane)

- **Built:** `game/content/quests.json` (the Ghost of Church Lane, Two Longs and a Short) on a new system: `QuestDef` and `ContentDb.ValidateQuests`, `Town/QuestRules.cs` (offered one at a time on a seeded morning, from the seed not the dice; a scripted fault kept on the quest, never a repair ticket; parts, a person to hear out, a question with E/R answers, the rug; written up in the notebook; endings by answer; sign-ups a week on), saves v24. In the game (`Quests.cs`): HO2's verbs read progress through the `VerbWorld`, so each part is a quest-mode `ProjectSiteView` with its `VerbSite`; the machine plays the message first, the giver waits at the door, the notebook's Strange jobs page, the keepsake shelf under the window, six PIP tips.
- **Checked:** two `QuestTests` (a choice changes the ending; a save at the churchyard loads back to the same question); 103 tests with the Act 5 script player unchanged; `--shots=quests` (16 pictures, `docs/img/qu1-quests.jpg`); `inworld-check.sh`; `tools/check.sh`.
- **Left:** WD1 (next); weather for the ghost's wet nights; the props as models; IDEAS lines (two places at once, offer order, the rug's floating title).

## 2026-12-01: jobs from their end, strange jobs, the wall (idea session)

- **Decided:** D67 every job is one chain from 1983 to 2035, designed from its final form (the Almanac's last page), and an act's version is the chain minus what isn't invented and what's off your hands; D68 the trade's own words, Australian, explained once; D69 nine strange jobs (side quests with weird stories that each teach one real thing) for early access; D70 the line plan and the memory wall on your room's walls.
- **Written:** `docs/JOB_CHAINS.md` (the seven jobs of a network: build, connect, carry, fix, keep track, charge, guard, plus keeping it running), `GLOSSARY.md`, `STRANGE_JOBS.md`, `THE_WALL.md`. Items QU1, WD1, TREE1, MAP1, QU2 in the launch path; FX1, BH1, RC1, QU3, WALL2 after launch; Q15–Q17; ROOM1 leaves two walls and a shelf free; HO3 names steps from the chains.
- **Left:** the owner's answers to Q15–Q17 (defaults are being built on).

## 2026-12-01: HO2, verbs you can feel, Acts 0–1 (gameplay lane)

- **Built:** `kind` on every project step (`StepKind`; the 28 Act 0–1 steps and every wait tagged; `Validate()` checks waits and that a connect is tested), `route` per project (looks only); a hurried connect can cross a pair that the next test finds and sends you back for (`Simulation.ProjectStep`, `ProjectRules.Minutes`/`CanHurry`/`Revisiting`, saves v23); PIP's morning text when a wait ends; `game/scripts/World/Verbs/` (carry, run, connect, test, hand over, wait; `VerbSite`, `VerbHand`), `Projects.cs` through `ProjectDone`; the bot's `PlayVerb`; `--shots=verbs`, `--shot-projects --aerial --only=a,b`; prop briefs for the pieces.
- **Checked:** the crossed-pair test; 101 tests and the Act 5 script player; `--smoke`; `--autoplay` playing Church Lane, the Eastgate cabinet, Wrenfold's poles, wait and reading room in the world with no verb assists; pictures `docs/img/ho2-verbs.jpg`; `inworld-check.sh`.
- **Left:** climb (HO3, the dish), the pieces as models, a walk to the van per pole (playtest), careful hands never cross a pair (IDEAS).

## 2026-12-01: LOOK2, surfaces (geometry lane)

- **Built:** `game/content/surfaces.json` (what each of the models' 352 palette-named materials is made of; 172 textured, the small things plain; per-model exceptions), `tools/textures/make.py` (21 greyscale 256 px tiles, mipmapped), `game/shaders/surface.gdshader` (colour × detail, laid flat on each face), `World/Surfaces.cs` (positions in the model's space baked into UV/UV2 once per mesh, so brick courses carry across wall pieces; `ForColour`, `MadeOf`, `ForRoad`), asphalt on streets and roads, kerbs and pavements, your room's floor and walls, the Hall's raised floor; `--shots=surfaces`, `--no-surfaces`; the kit warns of a colour with no surface. No model rebuilt (the plan said all 135: the names already said enough).
- **Checked:** `SURFACES every model material has a surface`; pictures (`docs/img/look2-*.jpg`, `textures.jpg`); Low frame rate unchanged; `tools/check.sh` (100 tests, smoke, docs); the store pictures re-rendered.
- **Left:** garden walls and fences (one mesh each), wood grain on upright parts (IDEAS).

## 2026-11-30: EV1, the evening at the board (gameplay lane)

- **Built:** `Net/EveningBoard.cs` (tonight lived minute by minute from `AdvanceMinutes`: rings, redials, give-ups split into `Missed` and the engaged tone, cords kept overnight; `Answer`, `Pull`, bed ends it; Grace at 85%, spotting dead cords when a lamp lights with none free), `BoardRules.Arrivals`, work kind `answer` (Grace a `Helper`, the hunt group), saves v22; the cords' shelf, flashing lamps and the bell in `SwitchboardStation`, `TheEvening.cs` (phone lines, Grace's chair), the bot's `evening:answer`/`evening:mind` and a kit-fetching fix.
- **Checked:** four `EveningBoardTests`; `-hands-evening` pictures; `--autoplay` from a new game puts its first evening's caller through by clicks, no assists that evening; 100 tests; smoke; the script player 34.7 h. Six seeds showed the old game at 32.0–36.0 h except 1983 (29.4), EV1 the same on average, so the pace test fails only past that spread now (Q14, backlog).
- **Left:** the pace fix; boxes for the shelf, bell and Grace; IDEAS lines.

## 2026-11-30: the caller board (idea) and IW2, the switchboard by eye and hand (gameplay lane)

- **Idea:** the owner found the lean out of place and asked for calls connected by hand. D66; options A/B/C in IDEAS → Shaped; the owner chose B ("Perfect"): EV1, the evening at the board (by hand, then Grace Okafor, then the hunt group), written to the Definition of Ready.
- **Built (IW2):** `SwitchboardStation.Aim`/`Press`/`EmptyHand`/`WorldPointFor`, the hover glow, things kept in your hand (drawn at the crosshair or in front of you, a jumper stretching), `LetGoM`, `MakeRoom`; `LeanTo`/`LeanBack`, `IsFrozen` and the HUD's switchboard words removed; `StandAtSwitchboard`/`PressOnBoard` for the bot, smoke and pictures.
- **Checked:** pictures; `SWITCHBOARD OK`, new `SWITCHBOARD HAND OK`; the first hour: board worked by crosshair, one assist leaving Dot Brennan's house (seen before IW2 too: backlog); the guard lists only the pause, crosshair, fade and the IW3 marks; `tools/check.sh`.

## 2026-11-30: IW1, screens under the crosshair, paper in your hands (gameplay lane)

- **Built:** `World/HeldPaper.cs` and `Hands.cs` (paper lifted onto the camera, G puts it down or back; the Board and title aimed by the centre of the view, pointer on the glass, E or click presses, typed keys to the screen you look at); `WorldScreen` crosshair API (`CentreOn`, `Aim`, `Press`, `Keys`, `EscBack`, `MouseHand` for the pause only, `OnTop`, `Backing`); numbered choices and pages in `ModalView`; Board, Almanac, notebook and card rewritten (40 big columns; pages on the wheel); the terminal on two tea chests; the title stood in the room (`FeetHeld`); the HUD down to the dot and a hold ring, the prompt on the phone's top line, a faint glow on what you look at; `tools/inworld-check.sh`; `--shots=hands`; `PAPER OK` in `--smoke`.
- **Checked:** pictures looked at (`docs/img/iw1-*.jpg`); title and load checks; first hour 0 assists, HOLD BARS 0; an Act 1 run's assists only at the known walking spots; `tools/check.sh` (96 tests, smoke, docs).
- **Left:** the bot's desk actions (invest, recall, the Board) weren't reached in the runs (the smoke test covers paper; the code path is short); three IDEAS lines (tea chests to model, the phone's density, a held notebook model).

## 2026-11-30: TIME2, the day runs on the timesheet: in the world (gameplay lane)

- **Built:** `game/scripts/TheDay.cs` (the game lives the clock; E held is working; `Worked` passes a one-hold job's minutes, via the new `Simulation.Worked` the bot's `Pace.Work` shares), a code-built `WallClock` above the calendar whose minute hand blurs when the clock races, PIP's words in `PhoneRules` (`Leaving`, `CalledOff` through `Simulation.CalledOff`, `Planned` in the morning text, `DayDone`/`DoneForToday`, `Next` for the bed), `Simulation.ClockPace` for Settings' day length (D65), `--shots=day`, and `JOB CLOCK`/`WORK CLOCK` logs and `--autoplay-until=planned` in `Autoplay`.
- **Checked:** the first hour, 0 assists; the pictures (clock racing and still, the street's light over a racing hour, the phone's warning); 96 sim tests with the script player unchanged at 29.4 h; smoke.
- **Tried and left (IDEAS):** stopping the speed-up at bedtime or midnight (script player past its limits), planning before every early night (32.6 h), keeping planned tickets from Jory (34.0 h). Walking assists past the first hour are the old spots.

## 2026-11-30: the acts played through, an 8-minute video (owner's ask; MK2, recorded on the owner's PC)

- **Built:** `--film` (`Dev/Film.cs`, `Dev/FilmRig.cs`): a steady camera on the `--autoplay` bot, the phone kept in its corner, `FILM frame=N` log lines, `--film-minutes`. Autoplay: `--autoplay-all-projects`, `--autoplay-build=<project>`. `--clip-no-title`. `tools/press/make_film.sh` (Movie Maker to OGV, then mp4), `tools/press/edit_film.py` (edit lists to a 1080p video with act titles, the logo and an end card). `make_clip.sh` records in a window when there's a screen.
- **Made:** `builds/video/TELO - the acts played through.mp4` (8:22): Act 0 is the bot's first hour; Acts 1–5 are each act's projects played in full (`--from=actN`, sampled jobs, teleport), with the clips between. Edit lists and recordings stay in `builds/video/` (not committed, D55).
- **Found:** the bot can't finish the cold store (it stands 3.6 m from the second trunk, so arriving reads as the trunk: built by decree for the film); the bot sometimes works inside jobs from outside the wall, and the film camera can end up inside the van while it packs; a fourth Godot window couldn't get the graphics card. The owner's idea of laying out the install's route is in the IDEAS inbox.

## 2026-11-29: a five-minute reel of the ages (owner's ask; MK2's core)

- **Built:** `game/scripts/Dev/Clips.cs` (`--clip=<id>`: the player's eye on walk-map routes with rounded corners, footsteps, the real van in the game's driving view, fly mode; floating captions hidden just before each frame is drawn), `tools/press/clips.json` (seven clips, one per age), `tools/press/make_clip.sh` (Movie Maker at a fixed 30 fps under xvfb, trimmed by the `CLIP START/END` marks, ffmpeg to mp4, `--reel` joins them).
- **Learned:** the picture is the project's 1600×900; about 25 s of rendering per second of video at high graphics; two renders at once is the memory limit (three were killed). Previews at `FPS=10 GFX=low` are not much cheaper per frame. Flying up at night shows the sunset again over the little planet's edge.
- **Found:** Eastgate's cold store and second trunk stand 3.6 m apart; Act 4's cabinet sits alone in a field (both in IDEAS). The reel itself is sent to the owner, not committed (D55).

## 2026-11-29: MK1, the store pictures (geometry lane)

- **Built:** `game/scripts/Dev/PressShots.cs` (`--shots=press`): staged shots from `tools/press/shots.json` (start, hour, staging, camera and target in a place's or a node's coordinates) with every overlay hidden each frame (HUD, handset, billboarded labels, people's badges, pole pegs). `tools/press/make.sh` (one Godot run per start, xvfb on a 4K screen for the 3840-wide hero) and `tools/press/compose.py` (PIL: screenshots, Steam's 7 capsules lettered in Inter Display, `sheet.jpg`). Shared helpers: `BusiestMainStreet`, `HalfBuiltLine` (stages the pole line by its rules; fixes the full sweep's `-poles`, broken since HO1's work points).
- **Checked:** every shot looked at, cameras tuned over five render rounds; 11 screenshots and the capsules in `docs/marketing/press/` (3.2 MB); `tools/check.sh` passes.
- **Left:** the owner's pick (Q12). The pole line is out of the set until its wire meets the pole tops; four IDEAS lines (names on walls, the pole wire, nobody out at dusk, a road end in a field).

## 2026-11-29: TIME1, the day runs on the timesheet: the rules (gameplay lane, two subagents mapping the code)

- **Built:** `src/Telo.Sim/Town/DayClock.cs` (`Rate`, `MinutesFor`, `Where`, `Begin`, `CallOff`, `Due`, `HoldSeconds`), `GameState.OnJob` (v21 with its migration step), and in `Simulation`: `Live`, `RealSeconds`, `StartJob`, `JobStep`, `FinishJob`, `Repair`, `CompleteJob`. `AppointmentRules` lost the job clock; it has `Finished` (the no-bodge tip) and `LetDown`. The planner plans two jobs a day plus 15 minutes per gap. `Actions` gives each action a `Pace` and adds `plan:tomorrow`; the bot plans before bed and waits at home. `travel.json` now applies drives at 1.06. In the game, `_Process` calls `Sim.Live`, holds use `DayClock.HoldSeconds`, and the phone, PIP's tip and `--autoplay`'s timesheet were updated.
- **Checked:** two new tests in `AppointmentTests`; the Farland test now expects the day clock; `tools/check.sh` passes (94 tests, smoke). The script player was measured at cruise 1 (34.9 h), 2 (29.4 h, every act under 8) and 3 (broken: Act 0 6.2 h), and with the walk-off ramp as a multiple of the cruise (30.4 h). Cruise 2 is kept (Q11). The first hour under headless `--autoplay --autoplay-speed=3` plays OK with HOLD BARS 0, reaching `Free` on 4 Jan (6 Jan before). It needed 6–7 assists; the code from before this session needs 11 on the same run, at the same spots (backlog).
- **Left:** TIME2 (written up). The Act 6 money check reads $297k against its $300k cap (backlog).

## 2026-11-29: AP1, the bot walks like a person (gameplay lane)

- **Built:** `game/scripts/World/WalkMap.cs`: lazy 0.5 m squares, A\* (a little greedy), straightened paths, doorways fitted from physics' rest info, steps to shifted spots ray-checked, memory forgotten when doors, stages, act or land change. `Dev/Autoplay.cs` walks with it, replans when stopped (assist only after four plans) and keeps `RoadNet` for the middle of legs over 300 m. `--autoplay-goto=a,b,c` and `in:<lot>`; `--walkmap-debug`; `--shots=walkmap` (`Dev/WalkMapShots.cs`); `--measure-travel` (`Dev/MeasureTravel.cs`). Sim: `TravelDef` (`travel.json`), `Places` multiplies by it, `ContentDb.Validate` checks it. `DataCentre.Route` and `Near` deleted.
- **Checked:** first hour under `--autoplay`: OK, 0 assists (2 before), HOLD BARS 0. Halden, all 8 rooms from the car park (`--from=act6`): 0 assists. Church Lane → Main Street, into a house and out, Sol's, the Yard, Farland over the ferry: 0 assists. Drive replay within 2–6% of three real drives. `tools/check.sh` passes.
- **Found:** Act 3 is 8.2 h with the measured drives; three trims didn't move it (its project chain and economy set its pace). Measured, not applied: TIME1 applies it (Q10). The van sticks entering Hollow Farm (backlog); garden back fences aren't solid (IDEAS).

## 2026-11-29: clean-up session B, geometry half (CU3; `docs/CLEANUP_PLAN.md`)

- **Built:** model previews are JPEG at quality 85. `_kit.py` has `PREVIEW_EXT` and `jpeg(scene)`; single previews render at 800 × 533 (were 960 × 640 PNG), `lineup.py` sheets 1600 px wide (were 2400), `room.py`'s takes sheet 1600 px on its long side. `batch.py`, `room.py` and `town.py` rename `-front.jpg`. The 146 existing previews were converted once (120.6 → 2.9 MB) and the PNGs removed; `docs/img` is 14.4 MB (was 127). The 15 links to them (`ASSET_LIST.md`, `SYSTEMS.md`, `CLAUDE.md`, two archive files) now say `.jpg`.
- **Checked:** `batch.py -- kit.ladder`, `lineup.py -- site. --out sites` and `room.py -- takes` all write JPEGs (16, 81 and 66 KB) with the same mean colours as the PNGs; the sites sheet's labels read at 1600 px. A script found no broken picture link in any `.md` file. The ladder's re-exported `.glb` was put back (no model changed).
- **Lanes:** this session's branch carried CU4 into the geometry lane too, on purpose: MK1 edits the screenshot code CU4 moved.
- **Left:** CU5 (the owner deletes old branches, Q9). Old PNGs stay in git history (see the `IDEAS.md` Inbox).

## 2026-11-29: clean-up session B, gameplay half (CU4; `docs/CLEANUP_PLAN.md`)

- **Built:** the test harness is out of `GameRoot.cs` (1,657 → 1,111 lines). `RunSmoke`, `QuickCustomers` and `Frames` went to `game/scripts/Dev/Smoke.cs`; `TakeScreenshot`, `PeopleShots`, `MillbrookShots` and `_showBay` to `Dev/Shots.cs`; `Autoplay.cs`, `DevStart.cs`, `ProjectShots.cs`, `SettingsShots.cs` and `LookShots.cs` moved into `Dev/` with `git mv`. All are still `partial class GameRoot`. Farland's, Halden's and the title's pictures stay in `Ferry.cs`, `Halden.cs` and `FrontDoor.cs`. New `docs/SYSTEMS.md` → "Developer tools"; `CLAUDE.md`'s layout lists `scripts/Dev/`.
- **Checked:** a script compared the old file with the three new ones: the same 1,560 non-blank lines, in the same order. The `--smoke` log is identical, line for line, to the one taken before the move. `--shots=millbrook`: the street picture is pixel-identical; the aerial differs in 392 single pixels along fences and trees (sway), nothing drawn differently. `tools/check.sh quick` is clean.
- **Left:** CU3 (geometry lane), then MK1. After launch, splitting `GameRoot.cs`'s game logic by feature and trimming the git history (both in the `IDEAS.md` Inbox).

## 2026-11-29: clean-up session A (CU1, CU2, CU6; `docs/CLEANUP_PLAN.md`)

- **Checks:** `tools/check.sh` (`quick`, the default, `docs`, `nosmoke`) prints CHECK OK or the first failure. The game build fails on any warning (three nullable warnings in the smoke test fixed). The test project's packages updated and the unused coverage collector dropped. `check.yml` now runs `tools/check.sh` (it ran `dotnet test Telo.slnx`, which the .NET 8 SDK can't read).
- **Notes:** `CLAUDE.md` 38 → 15 KB, its per-system notes moved word for word to `docs/SYSTEMS.md`. `NEXT_SESSION.md` 52 → 5 KB, its body moved here. `BUILD_PLAN.md` 82 → 33 KB, with finished items moved to `archive/BUILD_PLAN_DONE.md` and plans for after launch to `AFTER_LAUNCH.md`. New `docs/README.md` (every doc, and which wins) and `docs/OWNER_QUESTIONS.md` (open questions with defaults). `REVIEW.md` archived. A script confirmed that every line of the old files is still in the new ones, except the few rewritten on purpose (listed in the commit).
- **Owner (2026-11-29, D64):** "Go" on the plan with its defaults: a session not told idea or dev takes the next launch-path item; replaced docs go to `docs/archive/`; Claude lists branches to delete and the owner deletes them.
- **Left:** session B, CU3 (geometry) and CU4 (gameplay), first on each lane's launch path.
- **The start of `CLAUDE.md` before the clean-up** (its pointers now live in `docs/README.md` and the new "Starting a session" paragraph):

**Starting a session? Read `docs/NEXT_SESSION.md` first.** **Current goal (2026-11-16): early access covering Acts 0–5; work `BUILD_PLAN.md` → "Early access" (EA1–EA6) in order. Since 2026-11-21 (D46) Act 5 is The Core, a data centre that ends early access (`docs/DATA_CENTRE_DESIGN.md`, items DC1–DC9); mobile is Act 6.** Progress past the first hour runs on **projects** (`game/content/projects.json`, `Build/ProjectRules.cs`): gated builds that open streets, villages, services and whole regions; the "what next" line (`Guidance`) points at the next one or at what it waits on. Never add a project, page or act gate without checking the Act 5 script player still passes. **Newest direction (2026-11-14, thinking only, awaiting the owner's answers): `docs/NEZ_AND_THE_SPINE.md`**: every player action becomes a sim action anyone can perform (a test, staff, and Nez the opponent), one plot line, all text on a phone, a day planner. Where it conflicts with the two design docs below, it is newer. **Branches (2026-11-19): two lanes into `master`, see `docs/BRANCHES.md`:** `feature/geometry` for models and how the world looks, `feature/gameplay` for rules, systems and procedures. Name the lane at the start of a session and run `tools/branches.sh start <lane>` (merges `master` and the lane in, lists stranded work on other branches); end every session with `tools/branches.sh finish <lane>` (pushes your branch into the lane). Sessions may push their lane, never `master` (owner, 2026-11-23). **What the game becomes after the first hour, and the order to build it: `docs/EXPANSION_DESIGN.md`** (the five-job loop, the Board and line capacity, places on the planet, rounds, phases A–J). **Agreed direction for interfaces, time and staff: `docs/DESK_AND_DAY_DESIGN.md`** (every panel becomes an object, starting with a real switchboard; time is lived, not spent; tickets handed to staff in person). Its top section lists what is built and what is next. Models, textures, characters and the trailer plan: `docs/ASSET_LIST.md`. Design canon: `TELO_GAMEPLAY_HANDOFF.md` (the full vision). Locked decisions: `docs/DECISIONS.md`. What to build next: `docs/BUILD_PLAN.md`. Progression (tech tree, hand-off ladder, tasks as actions): `docs/TECH_TREE.md`. **The whole game at planet scale, Acts 0–7, every job type and the systems each act needs: `docs/AGES.md`** (check its §6 before designing any new system). Idea inbox: `docs/IDEAS.md`.

## Start-here note as of 2026-11-26

*Left off: 2026-11-26. Both lanes are in `master` (the owner merged the gameplay lane, then this geometry merge). **Geometry lane:** a cloud session built **LOOK1, light and land** (branch `ccr-b9b86a68-ireypg`; looks only). **Gameplay lane:** a dev session built **HO1, no more progress bars** (branch `ccr-abe189d7-6byp7c`) while parallel sessions recorded D62–D63 (early access is an alpha; the day runs on the timesheet), planned AP1 and TIME1–TIME2, and made the morning text say when more than a day's work is waiting. 93 sim tests and `--smoke` pass. Saves are still v20. The game is v0.1.0. The owner is **racing to market**: read the standing rule at the top of `CLAUDE.md`.*

**Start here:** run `tools/branches.sh start <lane>`. **Geometry lane:** next is **MK1** (store pictures, due with the Steam page on Fri 11 Dec): `--shots=look` (`game/scripts/LookShots.cs`) is a good starting point for `--shots=press` (it already sets the hour, stands on real ground and finds a hill with a view). Then LOOK2, ROOM1, ROOM2, then **RD1** (roads that meet the streets). **Gameplay lane:** the launch path at the top of `BUILD_PLAN.md`: EA7 and **HO1** are done (HO1 was built before AP1 and TIME1–2 were put ahead of it), next is **AP1** (the bot walks like a person: a walk map instead of the van's road map; then the sim's travel times measured from real routes, so the hours estimate is honest. Expect Act 3 to go past its 8-hour limit. `BUILD_PLAN.md`), then **TIME1–TIME2** (the day runs on the timesheet: D63, the owner's new clock, before the playtest; work points keep each step's minutes, so the clock can follow them), then **IW1** (screens under the crosshair, paper in your hands; its hold "ring round the crosshair" is now only for the Yard, the ferry, the ladder and door jobs), then the **owner's playtest**, then **HO2** (verbs you can feel: carry, run, connect, test, climb, hand over, wait as a `"verb"` per step; work points are already the fasten verb). Before committing a rules change: `dotnet test tests/Telo.Sim.Tests` (the Act 5 script player is in it) and `--smoke`. **Act 3 is 7.5 real hours against its 8-hour limit.** End every session with the "Git: what to do" note (`docs/BRANCHES.md`, "Pull requests into master").

**Ask the owner:** (0) the four questions at the end of `docs/TOWNS_AND_ROADS.md` (roads and new towns). (1) how the new light looks on their own PC at Medium and High (the cloud has no graphics card, so only Low-vs-Low frame rates could be compared here); the before/after pictures are `docs/img/look1.jpg` and `docs/img/look1-*.jpg`. (2) Still open from EA7: how the sounds are (`telo-sound-reel.mp3`; tune levels in `gainDb`, `Audio/Sounds.*.cs`). All of `LAUNCH.md` §9 is now answered. **The parked branch `claude/world-building-system-fmjwd3` can be deleted** (its work points, staged site models and project shots are ported; its Millbrook and switchboard models were already in master).

## Newest (2026-11-26): no more progress bars (HO1)

- **Work points** (`game/scripts/World/WorkPoints.cs`, how-to in `docs/WORK_POINTS.md`): a step that takes time is done at 2–5 points on the thing. The next one glows amber; hold E on it and the piece moves (a screw turns and sinks, earth piles up, a clip slides home). Same total time, same rules, same sounds (the step's own on the last point). R on any point bodges the whole step, as before. `WorkPoints.Attach(host, places)` converts any held interaction; a model can name its points with `wp-…` empties.
- **Project sites build in stages:** the twelve `site.*` models (from the parked branch's `tools/models/batch.py`) have `stage-<n>-…` groups and `wp-s<n>-NN-<motion>` points. Built stages stand solid, the current one is a see-through ghost, later ones are hidden; the crates empty as you go; **the signboard** says the step, or what it waits on and until when. Projects sharing a model say which stage a step builds (`"stage"` in `projects.json`, looks only, `ProjectStepDef.Stage`). The data centre's thirteen projects and the homing projects have no points of their own yet: theirs stand at each room's work spot.
- **Also on points:** the pole line, the line card (at the rack's next empty slot), odd jobs and orders on the rug. **House installs** keep their spots, and now the piece slides into place while you hold; the telephone lifts while you listen.
- **The bar** shows only for holds that don't show their own progress: the Yard's counter, the ferry ticket, the ladder, and repairs and odd jobs at a front door (HO4 moves those indoors). `--autoplay` ends with `HOLD BARS n: …` listing any it saw.
- **Pictures:** `--shot-projects=/abs/p.png [--only=<id part>] [--from=act5]` photographs every project half-built (35); `docs/img/project-sites-half-built.png` is the sheet, plus `project-eastgate-cabinet.png`, `project-work-points.png`, `project-wait-sign.png`, `project-dc-core.png`.
- **Checked:** `--autoplay` through the first hour (rendered and headless) and from there to Act 1 (headless, `--autoplay-sample=2 --autoplay-fast`) both end **HOLD BARS 0**, AUTOPLAY OK; `--smoke` unchanged; 92 sim tests (93 after merging the lane). Headless autoplay (`godot --headless --path game -- --autoplay …`, no photo folder) runs about ten times faster than under `xvfb-run`: use it for long checks. Fixed on the way: the pole line resets its spot's layer every frame, so the host's own collision shape is now switched off while its points are live; `FirstPersonController.Focus` never returns a freed point. The bot sometimes needed a second E to hand a rug job back (IDEAS inbox; it now presses again).
- **Not done (IDEAS inbox):** `piece.*` models; points on the data centre's own props; real models for the village projects that borrow the street cabinet; spans are strung from the foot of the pole (HO2's climb).

## Newest (2026-11-26): light and land (LOOK1)

- **Hills are smooth** (`World/PlanetBuilder.cs`): the ground has smooth normals from its neighbours, except where two facets meet at more than 35° (cliffs, road cuttings, the mountain peaks keep their crisp low-poly edges). The cube-sphere grid now has a one-vertex border so the seams between its six faces shade alike.
- **The ground has a shader** (`game/shaders/terrain.gdshader`): each triangle carries its three corners' biomes and the shader gives every spot the nearest corner's ground with a noisy edge, so sand, grass, forest and snow meet in crisp, natural borders (from the air it reads like a map). Grass has dry and lush patches (~100 m), a mottle (~1 m) and a tuft speckle up close; rock shows wherever it is steep, with a broken edge; ground is a touch lighter up high. All detail comes from one 64³ `NoiseTexture3D` made in code (`PlanetBuilder.Noise`) sampled in world space at several sizes: no image files, no seams (the spec said a 2D texture mapped triplanar; 3D is fewer samples and seamless round the sphere).
- **Worn earth** (`World/GroundDecal.cs`, `game/shaders/earth.gdshader`): a strip either side of every road outside the settlements and under every field hedgerow, fading into the grass with the same noise.
- **The light** (`World/PlanetSky.cs`): it follows the sun's height **where the camera stands** (the planet is small, so it is evening in one place and afternoon in another): a golden sun below about 20° (07:00 and from 19:00 in town), embers at the horizon, warm ambient at the edges of the day, a dim blue night that still reads (rooms have their lamps). Haze in the distance takes the horizon's colour, glows a little towards the sun and thins as you climb (crisp from the air, gone from orbit). The sky has a horizon band and a sunrise/sunset glow, the day/night line across it is softer, the second "ghost" sun (the star sphere's, seen with parallax) is gone, and from space the air is a thin blue shell. Filmic curve with a little more contrast and colour.
- **Settings** (`GameSettings.ApplyEnvironment`, `ApplySun`, `PlanetBuilder.SetDetail`): **Low** has haze and the plain ground (one noise sample), no ambient occlusion or glow; **Medium** adds ambient occlusion (half size), glow and the full ground detail; **High** adds full-size ambient occlusion, bounced light and a wide sun (softer shadows with distance).
- **Checking it:** `xvfb-run -a godot --path game -- --from=act6 --shots=look --shot=/abs/x.png [--graphics=low] [--look=town,aerial]` saves 14 views (town midday, 07:00, 19:30 on Main Street, 21:00; Wrenfold; Millbrook from the hill; the hills from Highmoor; grass at your feet; the farm road's verges; the aerial; the orbit; your room by day and night; Halden lit at night) and prints the frame rate at each and on average. `--graphics=` works for any automated run. **Frame rates (cloud, software rendering, so only comparisons mean anything):** Low **2.26 and 2.34 fps before, 2.28 and 2.25 after**, measured back to back (level: identical runs differ by up to 10% on a single view). Medium 1.22 → 0.89 fps: ambient occlusion and glow cost a software renderer far more than a graphics card; on a real PC it needs the owner's eyes. To keep Low level: the sky shader's per-frame sums moved to the CPU (`PlanetSky.Relight`), and Low skips the border-wobble and fine earth noise.
- **Checks:** `--smoke` passes headless and drawn under xvfb, with the same results as before (15 Dec 1984, act 1, 14 subscribers, $5,357). A drawn `--smoke` first crashed the cloud's software renderer: the ground shader read its biome table at an index out of range in some drawing pass where the per-triangle data isn't supplied; the index is now clamped (`terrain.gdshader`), which also keeps real graphics cards safe. No sim rule changed, so `dotnet test` wasn't needed.
- **Pictures:** `docs/img/look1.jpg` (all the pairs on one sheet) and `docs/img/look1-<view>.jpg` (before | after).
- **Not done (IDEAS inbox):** the room's window glows day and night, hedgerows' dark sides, fields float and are flat-coloured, no level of detail for the ground, Millbrook's evening comes two hours after the town's.

**Also this session, at the owner's request: a plan for towns and roads** (`docs/TOWNS_AND_ROADS.md`). Roads are straight lines between site centres, so five of them stop 35–80 m short of any street, behind people's gardens (Wrenfold, Kettle Cross, the town's south side for Kettle Cross and Halden); the Highmoor road reaches 22.6%. `--shots=roads` looks straight down on every road end (`docs/img/roads-today.jpg`). The plan: streets and gates as data the sim reads, roads that arrive along a street end (**RD1**, before launch, geometry lane with the gameplay checks, after ROOM2), routed roads with junctions (**RD2**, after launch), new towns from a recipe (**RD3**). Four questions for the owner at the end of the plan (winding roads? how many new towns and when? do towns grow visibly? the Ring Highway).

## Newest (2026-11-26): the owner's launch answers (D59–D61, docs only)

- **Price (D59):** **$19.99 on Steam** in early access, Steam's suggested price in other regions, 10% off in launch week, $24.99 at 1.0. Never cheaper anywhere else.
- **Ko-fi (D60, replaces D53):** three tiers. **Free** (follow; the page reads like the Steam store page; light dev news in public posts). **Members, $5 a month** (the development content: monthly letter, devlog and clips first, a vote, a name in the phone directory). **Buy early access, $20 once, "just to support me"** (a Steam key on launch day, builds from the first after LK1 in mid-January, a name in the directory). The $20 item opens with the Steam page in mid-December and points to Steam from launch day (Steam's first days decide its visibility; reviews from outside keys don't count towards the score). Page in US dollars. The $5, the dates and the switch at launch are Claude's calls. Text to paste: `docs/marketing/KOFI.md`.
- **Australia (D61):** profitable as soon as possible, no loans or grants until the game makes money. Money arrives Ko-fi first (December), Steam from 11 March, paid about a month in arrears. Tax pointers (Tax File Number in Steam's tax interview, GST, ABN) and the later Australian funds: `LAUNCH.md` §10.
- **How it's made (D54):** said only where required, Steam's AI disclosure. Video in the trailer and clips will be mixed (some AI-assisted); anything shown as gameplay must be the real game.
- **Alpha (D62):** the March build is presented as an early, alpha-stage build; the date holds and big art improvements come later as updates.
- **Busy mornings say so (code, owner's request):** on a day with two or more of your own jobs waiting and a pole line or project under way, PIP's morning text adds e.g. *"Today: 2 jobs waiting, and the pole line to Ruth Adeyemi (Hollow Farm) (3 poles up). Two jobs and the driving is a full day: that goes up over a few days between jobs, and nothing you've put up comes down."* With three or more jobs and nothing being built it says two is a full day and the rest keeps (or hand some over, once you have staff). Nothing in the first hour. `Phone/PhoneRules.Today`; test `MorningTextTests`. PIP's first-pole and first-project lines now say they're days of work (the pole line no longer claims "thirteen to go"). 93 tests and `--smoke` pass. Why a day holds two jobs, and what the playtest should judge: `IDEAS.md` Inbox.
- **The day runs on the timesheet (D63, design only):** the clock follows jobs, not real seconds. On a job it moves with your progress (slow is fine); leave one unfinished and the clock speeds up with distance until, past its settlement, it's called off; between jobs a direct trip arrives on time; at home with nothing due it speeds up by itself; one or two jobs a day, then bed. Replaces D23's real-time day and SD1. Items TIME1 (rules) and TIME2 (in the world), after AP1. Maps and satnav as a later unlock: `IDEAS.md`.
- **For dev sessions:** LK1 got smaller (the directory lists makers, members and buyers; the supporter-named Board files went with the $15 tier). LK1 must land before the first build goes to Ko-fi buyers (week of 11 Jan in `LAUNCH.md` §4), so keep it on time.

## Newest (2026-11-26): the sound pass (EA7)

Built with four subagents in parallel (everyday noises, the line, the background and van, wiring) on an engine written first by the lead; three were stopped by a usage limit and finished by the lead from their worktrees.

- **66 sounds, all made in code at startup** (`game/scripts/Audio/`): `Synth.cs` is a small synthesiser (oscillators, noise, filters, envelopes, telephone cadences, struck resonances, seamless loops), `Sounds.Foley.cs` / `Sounds.Line.cs` / `Sounds.Ambience.cs` hold the recipes by stable id with a level each, `Sfx.cs` builds them on a background thread and plays them from a pool (3D at a position, or in your ear). No files; an unknown id is silent.
- **Wired into every first-hour action** (and the same actions later): footsteps by surface (`Hearing.cs`: streets, roads, driveways, grass, floors, steel), doors and knocks, the van (door, starter, engine by speed, off), kit, each hold-to-work step's own tool sound (`Interactable.StartSound/HoldSound/DoneSound`; `World/SoundCue.ForStep` reads a step's words), the install's handset test (dial tone and the modem, or a dead click), the switchboard (probe, test set, jumpers, the big switch and a relay per line, crossed lines murmuring), the answering machine and phone, Sol's bell and till, PIP's pager and texts, screens and paper, the ferry horn.
- **The background** (`Audio/Ambience.cs`, `AudioHooks.cs`): wind, birds by day from the trees (dawn chorus), crickets at night, the sea near the shore, room tone indoors, the data centre hall's fans once it has power.
- **Checking sound without ears:** `tools/soundreel.sh /abs/dir [family|id-prefix]` renders to .wav with peak/RMS/DC/loop-seam checks and a spectrogram per sound (0 warnings now); `reel.wav` plays them all. Gameplay with sound: Godot's Movie Maker (`--write-movie`, see `CLAUDE.md` "Assets"), about 4% of real time in the cloud.
- **Not done (IDEAS inbox):** music, voices, separate volumes for effects and background, other people's and cars' sounds, the data centre's machines, tuning by ear.

**New direction (2026-11-26, idea session, D51): everything in the world, under the crosshair.** No lean-in, no frozen walk, no free mouse, no overlays; PIP's words on the phone. Spec, screen review and the owner's questions Q1–Q4: `docs/IN_WORLD.md`; items IW1–IW4 in `BUILD_PLAN.md`. The owner answered Q1–Q4: paper is picked up and read in your hands, fixed screens and the switchboard are worked with the crosshair, PIP's words go on the phone, and **IW1 comes after EA7 and before the playtest**. Build anything new this way already.

**Launch plan (2026-11-26, idea sessions, D52 and D56–D58): `docs/LAUNCH.md`, the polish bar in `docs/POLISH.md`.** The owner chose plan B: store page submitted by 11 Dec, the Act 0 demo in Steam Next Fest (22 Feb – 1 Mar 2027), early access on **Thu 11 Mar 2027**, and polished before anything goes out (it looks finished; every task is real hands-on work). **Both lanes run at once.** Next on the **geometry** lane: **LOOK1** light and land (the store pictures need it), then MK1. Next on the **gameplay** lane: ✅ EA7 sound, then **HO1** (no more progress bars: port the parked work points from `claude/world-building-system-fmjwd3`). Order of both lanes: `BUILD_PLAN.md` → "Launch path". Ko-fi and store text to paste: `docs/marketing/`. All four questions are answered (D54, D59–D61, D62).

**Cloud setup:** the environment's setup script installs .NET 8 and 10, Godot 4.7.1, Blender and xvfb, and pre-builds the project, so a new session can build and test straight away. (The 2026-11-24 session's container predated it: if `dotnet` or `godot` is missing, `apt-get install -y dotnet-sdk-8.0 libegl1 xvfb`, Godot from its GitHub release zip, and use `dotnet test tests/Telo.Sim.Tests` because the .NET 8 SDK can't read `Telo.slnx`.) Blender rebuilds a model fine here (the EGL warnings are harmless); run `godot --headless --path game --import` afterwards or Godot keeps the old one.

**Master and pull requests:** the owner merges into `master` through the standing PR `feature/gameplay → master` (`docs/BRANCHES.md`). `master` was fast-forwarded on 2026-11-25 with EA3; EA6 and DC2 + DC9 are in the standing PR.

**Race to market (owner approved 2026-11-25):** the launch path is at the top of "Early access" in `BUILD_PLAN.md`: ✅ EA6 → EA7 sound → ✅ DC2 + DC9 (minimal) → owner playtest → launch; the rest after launch.

## Newest (2026-11-25): the data centre grows, and early access ends (DC2 + a minimal DC9)

- **The building** (`game/scripts/World/DataCentre.cs`, wired in `game/scripts/Halden.cs`) grows from what the sim says is built, from the dc.* models that already existed: pegs and string while the land is bought, the slab, the portacabin, a steel frame going up with the hall's steps, then the hall itself. It faces north, towards the road in from town (`DataCentre.Yaw` = 180). The van parks in a car park off the front-left corner.
- **Five walk-in rooms** behind code-built walls (collision on), a sign over each doorway naming the room you're walking into: the **Planning Room** behind the people door (pin board, clip rail, the night-shift desk, a plan chest), the **Meet-Me Room** (two ODF walls, floor ducts with luggage-tagged cable ends, NezTel's cage after peering), **the Hall** (raised floor, three cooling units on the back wall, the cold aisle taped out, the core rack with green lamps, then seven customer racks after migration night), the **Plant Room** (generator, battery racks, load dial, grid feed) and the **loading bay** under the half-open roller door (trolley, pallets with delivery notes). Each Halden project's work spot is in its room; signs for finished Halden projects go away (the building shows them).
- **The roof:** hold E at the ladder on the west wall; E at the top to come down. Solid deck, parapet and fan housings.
- **When the board is lit (`proj-dc-lit`):** warm work lamps become full strip lights, the rack lamps brighten, floodlights and a red beacon outside; at night **rows of small lights run across the land from the hall to the valley, Eastgate, Millbrook and Kestrel Point** (best from the roof); and **the early-access card** stands against the biscuit tin on the night-shift desk (`UI/CardView.cs`, paper, E leans in, Esc steps back): thanks, what's coming, the save carries on. PIP's line says where it is. Reading it holds you still like the other screens (one hook: `AnyScreenOpen`).
- **Rules:** none changed. Only `projects.json` moved the nine Halden work spots; the script player is unchanged (**26.4 h; 0.8 / 4.6 / 3.9 / 7.5 / 4.9 / 4.7; Act 6 opens with $8,349**).
- **Autoplay:** parks in the car park (`HaldenPark`), walks in door to door (`DataCentre.Route`), and skips the road detour near the building. Checked with `--from=act6 --autoplay-goto=proj:<id>` into every room (Meet-Me, NezTel's cage, the Hall, Plant, Planning): all OK, 0 assists. `--shots=halden` also prints `HALDEN ROOF standing=True` after the ladder. A full `--autoplay --from=act5` run was not finished (it plays every odd job at real speed; too slow for the session).
- **Pictures:** `docs/img/halden-stages.png`, `halden-rooms.png`, `halden-lit-hall.png`, `halden-night.png`, `halden-roof.png`, `halden-card.png`; `--from=act5 --shots=halden` takes all 18.
- **Model fix:** `dc.hall-shell` had a 0.5 m slot from floor to roof beside the people door (`tools/models/dc.py`, rebuilt).
- **Not done (DC9b, after launch; IDEAS inbox):** migration night as a timed set piece, the generator test live, the big switch and fairy lights on the pin board; driving the van into the loading bay or a trolley for carrying kit in; the routes as real cable routes; models for the rooms' insides.

## Newest (2026-11-25): the early-access shell (EA6)

Built by three subagents in parallel (front door, settings, release builds), then joined and checked together.

- **The title** is a typed letter on a cork board above the desk in the rented room, the new world built behind it: Continue (newest save: date, act, cash), New game, Load, Settings, How to play, Quit. Mouse on the letter, or arrows/numbers and Enter. Picture `docs/img/title.png`.
- **Saves:** three slots and an autosave in `user://saves/` (autosave on waking each morning, on quitting, on closing the window). F5 saves to the autosave, F9 loads the newest. An old `user://save.json` moves into a slot once.
- **Pause:** Esc raises PIP's handset and stops the game: Resume, Save, Load, Settings, How to play, Quit to title, Quit game. `GameRoot.ShowOnDevice(view)` puts any page on the letter or the handset. Pictures `docs/img/pause.png`, `pause-settings.png`.
- **Settings** (`user://settings.cfg`): mouse speed and invert, full screen (default) or window, graphics Low/Medium/High (Medium is the old look), the length of a day (8/12/16 real minutes; pace is measured at 8), volume (no sound yet). **How to play:** seven pages from PIP. Pictures `docs/img/settings.png`, `howto.png`.
- **Releases:** GitHub → Actions → Release → Run workflow → a version like `0.2.0`. About 5–8 minutes later a draft release has Linux (66 MB) and Windows (77 MB) zips; the owner tries them and presses Publish. The workflow smoke-tests the exported Linux build first. It has not run on GitHub yet, and nobody has launched the Windows build.
- **God keys** work only from the editor or `godot --path game`, never in a player's build. **Developer flags skip the title** and use default settings, so `--smoke`, `--shot` and the bot behave exactly as before.
- **Checks:** `--shots=title` clicks through the title and pause, saves to slot 2 and loads it back (`TITLE OK`, `LOAD OK`); `--shots=settings` shoots the settings and how-to pages.
- **Not done (IDEAS inbox):** key rebinding, a confirm before overwriting a slot, models for the letter and handset.

## Newest (2026-11-24): places for the far towns (EA3)

Built with two subagents in parallel (one per town, each in its own worktree), then merged and re-measured together.

- **Millbrook** (Act 2, EA3a, ported from the parked `claude/world-building-system-fmjwd3`): a market town on a headland past Hollow Farm, by `road-farm-millbrook`. Market Street and Mill Lane, eight households (`lot-mb-*`, opened by `proj-millbrook`; the Corn Exchange and the Wheatsheaf are businesses; some residents renamed so no name repeats Kettle Cross'). `proj-millbrook` and `proj-home-millbrook` stand at its exchange hut. `proj-millbrook` brings a switchboard panel, so the board is now **exactly 64** ports, just under the spares at 64–65; `ContentDb.Validate` refuses any more panels, and panels are recomputed from what's built on load. Pictures `docs/img/millbrook.png`, `millbrook-air.png`.
- **Farland** (Act 3, EA3b): the seed makes one continent, so `PlanetGen.AddFarland()` raises an island (420 m across, 220 m of open water round it) out of the sea south of Kestrel Point, **last** in the constructor (it changes `RawHeight`). A harbour town on its near shore: Quay Street and Harbour Lane, six households (`lot-fl-*`: the Anchor & Gull, Pettigrew's Chandlery, Brine & Sons, the Harbourmaster's Office, two homes), opened by `proj-ocean-cable`. Their lines go live at the cable's beach end as the install is signed off (`SwitchRules.OffBoard`): no switchboard port. `proj-ocean-cable`'s splice is now on Farland's beach; `proj-farland-city` stands at the harbour town's edge; `proj-home-farland` stays at Kestrel Point. Pictures `docs/img/farland.png`, `farland-street.png`, `farland-across.png`.
- **The car ferry**: Kestrel Point jetty (below Eastgate, its own road down) ↔ Farland harbour, 655 m of sea, 40 game minutes, sailing from Act 3 (before that: "no sailings yet"). It is data (`Vehicles["ferry"]`, `PlanetGen.Crossing`), and `Places.RouteOf` makes a trip across the water drive + sail + drive for the go action, the planner and the bot. In the game (`game/scripts/Ferry.cs`, placeholder jetty, bollards, ticket hut, sign and boat): hold E at the ticket window, the sim moves the clock on 40 minutes, a fade, and you (and the van if it's on the jetty) are at the other quay. `--autoplay` takes the ferry too; `--from=act4 --autoplay-goto=lot-fl-n1` drove to the pub's door in 200 game minutes, no assists. Picture `docs/img/ferry.png`.
- **Far towns** (`TownRules.FarTowns` = Millbrook, Farland): no odd jobs and no catalogue orders (round trips for orders pushed Act 3 to 8.4 h).
- **Pace and money:** the Act 5 script player takes **26.4 h** (0.8 / 4.6 / 3.9 / **7.5** / 4.9 / 4.7; was 26.1 h with Act 3 at 5.6). Act 5 opens with $14,749, Act 6 with $8,349; a year into Act 6 the bot has $280,378 (limit $300,000).
- **Shots:** `--shots=millbrook`, `--shots=farland`.
- **Not done (IDEAS inbox):** landmark models for both towns and a real ferry model; a ferry fare or timetable; Farland is an island rather than a continent (Meridian, Act 6+, will need more land).

## Branches (2026-11-23): sessions merge themselves into their lane

- **Why:** every cloud session gets a random branch (`ccr-...`), and finished work sat on it until someone merged by hand. The Yard (EA2b) was finished on `ccr-07a608a6-jndwwk` on 11-22 and this session nearly built it again.
- **Owner's choice:** keep the two lanes (`feature/gameplay`, `feature/geometry`); **the AI merges into its own lane**; lanes reach `master` only when the owner asks. Sessions may push their branch and their lane, never `master`.
- **`tools/branches.sh`:** `start <lane>` at the beginning (merges master and the lane, lists stranded work), `finish <lane>` at the end (merges the lane in, pushes the session branch and the lane). No arguments: just list stranded work. Written into `BRANCHES.md` rule 6, `SESSIONS.md`, `CLAUDE.md` and the `/dev` and `/idea` commands.
- **State now:** `feature/gameplay` has everything (master + the Yard + people who walk); `master` is behind it until the owner says merge. A sweep of the old branches found two safe to delete and one with three small extras (`IDEAS.md` inbox).

## Newest (2026-11-23): people who walk (EA2c)

- **A routine for every household** (`Town/PeopleRules.cs`, pure and seeded, nothing saved): most days someone pops out once, to Sol's or a business while it's open, or round to a neighbour who's in, and walks home. At-home people go in the day (45% of weekdays), commuters after work, everyone at weekends; all home by 21:30. Exempt until onboarding reaches `Free`.
- **Nobody answers the door while they're out** (`HomeRules.WhyNot`: "out at Sol's Electronics. Back by 10:40"). A day with a booking, or a half-done install, keeps them in; the timesheet doesn't grey a future slot for a trip (booking keeps them in). The bot waits for anyone back within the hour.
- **`"business": true`** on 15 lots (pubs, post office, school, surgeries, garages, the chapel): somebody is always minding it, so no trips out; neighbours pop in while it's open.
- **In the world** (`World/Walkers.cs`): the household's own figure walks out of the front door, down the path, along the pavement (crossing halfway if needed) and up the neighbour's path to chat on the step, or into the shop. A disc over the head: amber on your line, blue-grey on NezTel's, grey no line, with a face for the mood (from satisfaction: 70+ happy, 50+ getting by, else fed up). Look at one (14 m, a second look ray in `FirstPersonController`) and the prompt says "Rosa Vasquez · happy · on your line". While you're working in a house, its walker stays home. Only people within 200 m are walked. PIP explains the disc the first time.
- **Pace and money:** the Act 5 script player takes **26.1 h** (0.8 / 4.6 / 3.8 / 5.6 / 5.8 / 5.5); Act 5 opens with $12,241, Act 6 with $12,034. Act 1's cash floor is the tight one: 50% weekday trips started Act 1 at $295 against $300.
- **Pictures:** `docs/img/people-main-street.png`, `docs/img/people-look.png`; `--shot` saves `x-people` and `x-people-look` (`--shots=people` takes only those).
- **Rough edges (IDEAS inbox):** about three people out at once on Main Street; Church Lane ↔ Main Street visits go round the back gardens out of sight; next-door walks are a little brisk; you can't talk to anyone yet. Bug for the backlog: possessives on the "what next" line ("Sol's Electronics's").

## 2026-11-22: the Yard (EA2b)

- **Gorse's Yard** (`lot-yard`, `LotKind.Yard`) stands at the east end of Main Street (east 100, south 40, facing the street): a grey-green trade shed, a counter hatch under a red canopy with a man in overalls behind it, poles, drums and cabinets stacked out the west side, and round the east side a loading dock with the Yard's green flatbed, shown from Act 2 (D43: the Yard grows). Pictures `docs/img/yard.png` and `docs/img/yard-counter.png` (the walking player buying at the counter); `--shot` saves `x-yard`, `x-yard-counter` and `x-crate` (a crate on the van's roof rack). The counter is solid and waist high; what you use is its front edge, so you (and `--autoplay`) stand in front of it. `--autoplay --from=act1` buys at the Yard, carries the crate to Eastgate and starts the cabinet with no assists.
- **Every project's parts are bought there** (`Build/YardRules.cs`). A project's `cost` moved from "start" to the counter. Then:
  - `"parts": "van"` (default, 15 projects): a **parts crate** (`Tools.Parts`, a new piece of van kit, two hands, roped on the roof rack) rides on the van; carry it to the site, and the first action there unloads it and starts the project.
  - `"parts": "lorry"` (16, from Millbrook on: racks, steel, generators, cable): the Yard's lorry leaves them at the site the next working morning (never a Sunday); crates appear at the site that day.
  - `"parts": "none"` (4: the leased line, migration night, lighting the board, peering): paperwork, paid when you start, as before.
- **Starting is now its own action** (`ProjectRules.StartVerb`: "Unload the parts crate and start", ten minutes); the steps follow. Nothing starts without its parts (`ProjectRules.Blocked` → `YardRules.NotOnSite`).
- **Trade hours:** seven till five, Monday to Saturday (`YardRules.Shut`, through `HomeRules.WhyNot`). On a Sunday the "what next" line skips the Yard so other work (or sleep) comes first.
- **The line and the bot:** "Project: X: buy the parts at Gorse's Yard ($N)" → "take the parts crate from the van to the site" → the steps. The bot follows it (target `yard:`; the crate is fetched like any kit).
- **Saves v20:** `GameState.Parts` (bought, not yet unloaded). Older saves get an empty list; a project already under way carries on.
- **Pace and money:** the Act 5 script player now takes **24.6 h** (0.8 / 3.3 / 4.0 / 5.3 / 5.4 / 5.8 per act; was 26.8 h); Act 5 opens with $12,875 and Act 6 with $12,557. Act 2's drop from 6.4 h is the seeded run reshuffling, not the Yard (IDEAS inbox).
- **For god keys, autoplay skips and act starts:** `ProjectRules.GodBuild` pays for the parts unless they were bought, and `Finish` clears any order.
- **Not done:** the crane, ordering by phone, a delivery fee or your own flatbed (IDEAS inbox); models for `yard.counter`, `yard.bay`, `kit.parts-crate` (briefs in `props.json`).

## 2026-11-21: Act 5 is The Core (DC1)

- **Acts:** `act5-core` "The Core" is Act 5 (gate `ann-core` "Server farms", Sept 2006; Almanac page `alm-core` "The carrier hotel", 35 Archive, readable in Act 4). Mobile (`act5-mobile`, ids never change) is Act 6, Platform 7, Intelligent 8. `alm-smartphone` is now readable in Act 5 and needs `alm-core`. A v18 save in mobile or later moves up one act (v19 migration, tested).
- **Thirteen data-centre projects** (`projects.json`, design §6) as placeholder steps on today's click-and-hold mechanic: slab ($1,500, 5-day cure), hall (roller door on a lorry, 7 days), power (generator, 6 days), cold aisle, Meet-Me Room (+$300/month cross-connects), core rack, then bring home the valley, Eastgate (the first ring), migration night (ends the cold store's bill, +$600 colo), Millbrook and Farland (a leased second path from Nez), and light the board (+$1,500). Peering with NezTel is optional and listed after the finale. Monthly bills add up to $2,450. The masts moved to Act 6 and wait on `proj-dc-lit`.
- **An act can end on one named project**: a new condition kind, `{ "kind": "built", "id": "proj-dc-lit" }` (`ConditionKind.Built`, `Condition.Id`; `ContentDb.Validate` checks the id). Act 6 now ends on `proj-backhaul` + 10,000 subscribers.
- **Halden Flats** is a `PlanetGen` site (`halden`, radius 80, added last so nothing else moved) with a road from town, on the coastal flats between the town, Eastgate and the shore, 4 m above the sea. The Halden projects stand there; the homing projects stand at the far end of each link (beside the depot, the Eastgate cabinet, the Millbrook relay, Kestrel Point). Picture: `docs/img/halden-flats.png`; `--shot` saves `x-halden` (placeholder frames only; the hall is DC2).
- **Pace and money:** the script player now plays to the lit board. **Act 5 takes 5.0 real hours (2 Dec 1983 → 28 Feb 1984); the whole run is 26.8 h** (1.0 / 3.2 / 6.4 / 4.7 / 6.5 / 5.0). Cash: $13,691 entering Act 5, $6,750 entering Act 6 (new band $1,500–60,000, D41 amended), $261k a year into Act 6. The first cost guess ($70k) made Act 5 13 hours of saving up; at $23.5k the waits set the pace. Money still piles up afterwards: DC8's power and heat bills are the real sink (IDEAS inbox).
- **`--from=actN`** now also connects the households the earlier acts opened and hands the Board to Tobi, so the "next" line points at the act's own work; `--from=act5` parks you and the van on Halden by the empty plot.
- **Fixed on the way:** the plot chapters' project counts were stale after EA2f (the mobile chapter would have shown in Act 2); there is now a `ch-core` chapter.
- **Not done (later DC items):** the hall and rooms (DC2), the rack (DC3), the pin board (DC4), both fiddling games (DC5–6), the DC hires (DC7), colo and the load dial (DC8), migration night as a timed set piece and the finale (DC9).

## Also 2026-11-21 (a parallel cloud session, geometry lane): models for every age

The switchboard models (left on an unmerged branch since 11-19) are now in master; each village has two landmarks (school and green, pub and boatyard, chapel and weather station) and Eastgate a parade of shops; **every Data Centre prop in `DATA_CENTRE_DESIGN.md` §12 has a model under its id** (so DC2–DC9 get them through `Props.Make` for free); later ages are modelled ahead (PIP's handsets by era, monitors, laptop, ops wall, small cells, phone shop, rocket, pad, satellite, dish, drone); every in-world screen now draws its own pointer in its era's style; and `World/ScreenFaces` lights the `screen*` empties on any model (see the Showroom's new Data Centre and ops-room corners, `docs/img/showroom-dc-and-screens.png`). Details: `ASSET_LIST.md` top, `IDEAS.md` inbox. No rules changed.

## Newest (2026-11-21): three villages of hand work (EA2f)

- **Owner, mid-session:** "feel free to add more towns for hand work, I'm happy to fill out the world more."
- **Wrenfold** (Act 1, under the mountains, 514 m out), **Kettle Cross** (Act 1, on the dunes by the sea, 483 m) and **Highmoor** (Act 2, 1.2 km up the hill): 32 households in all. Pictures: `docs/img/village-*.png`; `--shot` now saves `x-wrenfold`, `x-kettle-cross`, `x-highmoor`.
- Each opens with a pole project (plant, string, a bureaucratic wait, the terminal box), then a smaller job there once enough people are on: Wrenfold's reading-room terminal, the Kettle Cross surgery's night line, Highmoor's weather-station data line. Plus **a second trunk cable to Eastgate** at the end of Act 1.
- **The switchboard grows with the villages:** each village project allows one more $120 panel (`panels` reward → `BoardState.ExtraPanels`), so 56 subscribers at most. The spare ports moved from 40–41 to 64–65 (v18 migration, tested).
- **Act exits:** Act 1 now needs 44 subscribers and 7 projects; then 13 / 16 / 19 / 22 projects for Acts 2–5. When DC1 shifts the acts, start from these numbers.
- **Pace: the Act 5 script player now takes 21.8 real hours (1.0 / 3.2 / 6.4 / 4.7 / 6.5 per act)**; the test's floor is now 20 h. Cash bands all held. Act 2 is a bit long (IDEAS inbox).
- **Why villages and not just more projects:** the hours are busy game days (3 game minutes a real second, so a 15-hour working day is 5 real minutes). A project's clicks add minutes; households add weeks of installs, orders, odd jobs and faults. The switchboard's 32 was the real ceiling on hand work.

## Decided 2026-11-21 (idea session): early access ends in a data centre

New Act 5, **The Core**: build a data centre on Halden Flats, plan the network on a pin board with string, patch it in at an easy rack, play crossed patches and follow the lights, then hire Dana, Moss and the night shift. Mobile moves to Act 6. Design: `DATA_CENTRE_DESIGN.md` (concept sheet `img/dc-concept.png`); decisions D46–D50; build items DC1–DC9 in `BUILD_PLAN.md`. **DC1 (the act swap, content only) is next.** EA2d (masts) is no longer early access.

## Branches (2026-11-19)

Everything (gameplay-rapid plus the town and models work) is merged into **`master`**. Two lanes now branch from it: **`feature/geometry`** (models, looks) and **`feature/gameplay`** (rules, systems, procedures). How to use them: `docs/BRANCHES.md`. `feature/gameplay-rapid` is the old single lane: merge what is left on it into master, then use `feature/gameplay`.

## Newest (2026-11-19, cloud, branch `claude/friendly-volta-0c3lcj`): the town modelled, and opened up

- **Town layout:** houses 20 m apart with gardens (lawns, fences, hedges, sheds, apple trees, washing lines), street lamps, a phone box, and patchwork fields with hedgerows round every settlement (`World/TownDressing.cs`). Church Lane at −40. The Act 5 script player's cash bands are on a knife-edge: 21 and 22 m spacing both failed it.
- **~45 models in `tools/models/town.py`:** six houses (`house.a–f`, furnished front rooms), Sol's shop, the depot, Hollow Farm (with tractor), the outside of your room plus its desk, answering machine, camp bed, terminal, PIP's handset, notebook and clutter; Jory, Tobi, Sol and eight residents (one per archetype; they stand in their front room while home); four cars, Nez's van, Nadir; oak, pine, rock, cactus, apple tree, street lamp; the council barrier with its worker. See `docs/img/props/lineup-buildings.jpg` and `lineup-town-life.jpg`.
- **Not done:** the switchboard and line rack (BUILD_PLAN 11/12, left to avoid clashing with the model branch), the wall boards (tickets, calendar, timesheet, ads), Eastgate shops, animation.

## Newest (2026-11-19): 28 models through Act 5

`tools/models/batch.py -- all` builds every model the player handles through Act 5 (van kit, install parts, the pole, 13 project sites) and keeps `props.json` in step; the game picks each up by prop id (BUILD_PLAN 11b). See them: `docs/img/props/lineup-handheld.jpg`, `lineup-sites.jpg`, or `godot --path game res://scenes/Showroom.tscn`. Next model batches: the switchboard (item 11 then 12), houses, residents.

## Side branch (2026-11-18): the model pipeline works`n`n`feature/model-pipeline` (off `feature/gameplay-rapid`) proves Blender-to-game end to end with the van: `game/content/props.json` (briefs; `PropCatalog` validates), `Props.Make(id, placeholder)` loads `game/assets/models/<id>.glb` or falls back to the box, `tools/models/_kit.py` + `tools/models/vehicle.van.py` build the model and preview renders (`docs/img/props/`). Blender 5.3 is installed locally (`C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`). The van's wheels spin (`wheel-*` nodes). Next model work: BUILD_PLAN item 11 (switch the switchboard to `Props.Make`), then the asset list order. Merge this branch into `feature/gameplay-rapid` when the owner says.`n`n## Newest idea (2026-11-18): shop days

`docs/SHOP_DAYS.md` (D45, provisional): days open and close at the shop sign, the clock follows the work, before/after hours are the open world, a cash register later, a Clue Card for the line of progression. Build items SD1–SD3 in `BUILD_PLAN.md`, after EA2f. Ask the owner the five questions in its §11.

## Newest (2026-11-18): the pace is fixed (EA2e)

- **The Act 5 script player now takes 14.3 real hours** of awake play: 0.8 / 1.3 / 1.9 / 5.5 / 4.8 per act. The test fails if any act passes 8 h or the run leaves 12–30 h, and it prints where the hours went (top 15 lines followed). Set `TELO_BOTLOG=/abs/file` to write the bot's whole run to a file.
- **The old 122 h was wrong twice over:** the meter counted sleep as play (honestly 76 h), and the "what next" line (`Town/Guidance.cs`) wasted the rest. Fixed in the line: hand the Board to Tobi when you can (`invest:board`); the mail call only after 17:00; projects come before filler odd jobs and the hunt-group hint; "switchboard full" only when a panel can be added. Fixed in the bot (`Act/Bot.cs`): trips over 100 m go by van (`LongTripM`); kit the next job needs is taken from the van when you leave it. Fixed in actions: `install:sign` says "no boxed modem" instead of failing silently, and clears a job someone else already finished.
- **Money:** a project starts only when next month's fixed bills are still covered (`ProjectRules.CanAffordStart`). Broadband $2,500, fibre ring $4,500, ocean cable upkeep $400/month. D41's bands amended (Acts 3–4 begin just after paying for a project).
- **Left:** Acts 1–2 are short (EA2f); Act 5 now arrives in Dec 1983, so the calendar question is back (IDEAS inbox); a human is slower than the bot (measure once).

## Earlier (2026-11-16, a long local session): the path from the first message into Act 5

- **Projects** (`game/content/projects.json`, `src/Telo.Sim/Build/ProjectRules.cs`, world view `game/scripts/Projects.cs` + `World/ProjectSiteView.cs`): things built in the world, step by step with kit from the van, that open the next part of the game. Gated by act, earlier projects, an Almanac page, the depot, or size. Rewards: lines in, a service on every line, income, a bill (or ending one), or a **region**. 15 projects through Act 5 (Church Lane poles → Eastgate cabinet → modem bank → leased line → microwave hop → Millbrook → cold-store datacentre → Kestrel Point landing → ocean cable → broadband → fibre ring → Farland city → first cell mast → coast cell sites → fibre to every mast). Add more as data; `ContentDb.Validate()` checks requirements come earlier in the file.
- **Regions**: a project can open a whole town (Millbrook 150, Farland coast 260, Easthaven and the bay 700, Farland city 1000, mobile 1500 + 4000) whose subscribers sign over ~3 weeks, billed as a block. `GameState.TotalSubscribers` is what acts measure. The valley's ~37 households stay individual.
- **The "what next" line** points at the next project, or at what it waits on (the Almanac page to recall, the depot to lease). Every act gate has an Almanac page readable in the act before it, so no act waits years for a calendar date.
- **The script player plays from the first message into Act 5** (`ScriptPlayerTests.The_bot_plays_from_the_first_message_into_act_5`, ~6 s): Act 1 Jan 1983, Act 2 Feb 1983, Act 3 Jul 1984, Act 4 Oct 1984, Act 5 Feb 1985. If a gate ever breaks, this test says where it stuck and what the line said.
- Also this session: roads and driveways (`World/RoadNet.cs`), the waking day and sleep debt (`Town/SleepRules.cs`), appointments and the job clock (`Plan/AppointmentRules.cs`), service in nines and VIP jobs (`Town/ServiceRules.cs`), install twists (`InstallJob.Twists`), Church Lane and Eastgate (`TownBuilder.Streets`, `PlanetGen.FindVillageSite`), a 32-line switchboard.
- **Dev shortcuts** (`game/scripts/DevStart.cs`, `Autoplay.cs`): `--from=free|hire|poles|act1..act7` (act starts build the earlier acts' projects), `--autoplay-teleport`, `--autoplay-sample=X` (play one job in X in full, decree the rest), `--autoplay-until=actN`, `--autoplay-speed=N`.
- **Known and next:** the economy is generous by Act 4–5 (cash in the hundreds of thousands): tune. Historical years run fast (Act 5 by 1985) because every gate is recalled early: decide if that's the time-travel joke or needs Echo to bite harder. Project sites are placeholder boxes with a signboard. The far towns (Millbrook, Farland) are only regions: places to visit come with world-building.

## What just happened: the spine, first slice of all eight steps

| Step | What exists now | Where |
|---|---|---|
| 1 Actors and actions | An actor has a place, hands, kit and a van; `Actions.For` lists what it can do and what stops the rest | `src/Telo.Sim/Act/` |
| 2 Script player | A bot reads the "next" line and plays a fresh game to the farm line in a test, no cheats | `Act/Bot.cs`, `tests/.../ScriptPlayerTests.cs` |
| 3 Plot as data | Eight chapters in one line; the first-hour steps are read from it | `game/content/plot.json`, `Town/Onboarding.cs` (`Plot`) |
| 4 The phone | PIP in your hand: clock, money, next line, today's text, Nez's par; the status strip and bubbles are gone; bed sends the night text and saves | `UI/PhoneView.cs`, `Phone/PhoneRules.cs` |
| 5 Day planner | A timesheet on the wall: E fills tomorrow with what fits (travel, who's home); the phone shows the next job | `Plan/PlanRules.cs`, `DeskWall.cs` (`Timesheet`) |
| 6 Assemblies | Odd jobs are generated from parts and fasteners, five steps or fewer, one seeded fault | `game/content/assemblies.json`, `Minigames/Assembly/` |
| 7 Walking player | `godot --path game -- --autoplay[=photo dir]` plays the first hour in the world; it finished it (125 photos, 15 assists) | `game/scripts/Autoplay.cs` |
| 8 Nez | Notices you at 10 subscribers (a van in your street), competes at 12, takes one house a week from 15 (never the last house on the road); par times; Nadir at the antipode | `Nez/NezRules.cs`, `game/scripts/NezView.cs` |

**Owner decisions taken provisionally (D34):** N1–N8 as the spine doc recommended. Ask the owner to confirm after they play.

**Measured (N8):** alone, about ten installs fit in an 8-minute day (07:00–22:00 at 72 min each plus travel). The bot reaches the farm line in under three game years.

**Since then (same day):** the booking loop (D37) is in: `Town/BookingRules.cs`, the ad board on the room's right wall (E more ads, R fewer), three jobs a day for you, a three-week wait sends the customer to NezTel, the phone shows booked vs. can-do. Saves are at v13.

**Next:** `BUILD_PLAN.md` → Up next (service in nines and VIP jobs) (the rest of each step, then props, models and twists).

## Read these, in this order

1. **`docs/NEZ_AND_THE_SPINE.md`**: the newest direction. Thinking only; nothing in it is built. Its section 9 has eight questions (N1–N8) for the owner. **Ask the owner for their answers before building from it.**
2. `CLAUDE.md`: how every built system works.
3. `docs/DECISIONS.md`: D1–D29.

## What the owner wants next (their words, 2026-11-14)

- A branch for **rapid gameplay development**. Modelling and animation later.
- The game **fully playable by an in-game character, programmatically**, who can do every action the player can. This character is **Nez**, the opponent to beat: starts on the far side of the planet, already owning the infrastructure. An overthrow-the-monopoly story.
- That same ability is the **playtest**: play every job in a test.
- **Mechanically simple, theoretically complex:** few verbs, many jobs, assembling and taking apart many kinds of simple things.
- **All text on a phone** you can read while walking. "Light hardcore."
- **One plot, one trajectory, no overlap.** A first five minutes that hints at the depth and shows the player round the room.
- **Time travel: one text a day.** Texting other people only later in the game.
- **The day cycle as real gameplay:** a timesheet beside the job board for upcoming jobs; plan a day, then weeks, then months.

## The build order proposed (section 8 of the new document)

1. **Actors and actions in the simulation.** Place, hands, vehicle, travel time move into `src/Telo.Sim`. One question for anyone: "what can this actor do now, and what is stopping the rest?" `GameRoot` (1,200 lines, much of it player-only logic such as `LotAction`, `StartInstall`, `StartBenchJob`, `KitOnSite`) shrinks to showing and forwarding.
2. **The script player:** a test that plays today's game from the first message to the farm line by choosing actions. No cheats (`GodNextStage` is not this).
3. **The plot as a data file,** replacing `Onboarding`'s hand-written steps.
4. **The phone** (PIP in your hand), removing the HUD strip and speech bubbles; the first five minutes.
5. **The day planner** beside the ticket rail.
6. **Assemblies:** parts, fasteners, connections as data; odd jobs first.
7. **The walking player** (`--autoplay`).
8. **Nez.**

Steps 1 and 2 are the foundation. Do not skip them.

## What is built (all on this branch)

The first hour, staged one thing at a time; walk-in houses and the hands-on install; van kit; the switchboard as a real object; the Board with lines in, engaged tones and line cards; the Board's terminal (callers, file area, night mail); the catalogue of orders; Jory Pike and job tickets handed over in person; pay day and the wall calendar; the depot; who is home by time of day; lived time with hold-to-work; faults and repairs; the pole line to Hollow Farm; early act start through the Almanac; god keys.

## Still open from earlier plans (lower priority than the list above)

- Things to ask the owner after they play: day length (8 real minutes), hold times, whether handing Jory tickets each morning is fun, half the town being out nine to five, whether the switchboard is comfortable.
- `docs/DESK_AND_DAY_DESIGN.md` backlog: training staff, each person's own visible place, appointments, night rate, light tiredness, folding the lines-in rack into the switchboard.
- `docs/EXPANSION_DESIGN.md`: phase D (invoices, late payers, bookkeeper, receptionist) and the places beyond the farm.
- `docs/ASSET_LIST.md`: all of it.

## New since 2026-11-15
- Sessions are split into **idea** and **dev**: see `docs/SESSIONS.md`. In Claude Code start with `/idea <topic>` or `/dev`.
- `docs/TECH_TREE.md` is the progression design (8 branches, 96 tasks, the hand-off ladder). It is design input, not the next build: it fits on top of the actors-and-actions foundation above (its §0 says how). Build order is in `BUILD_PLAN.md` → **Up next**.

- **Model requests and job variety** (idea session, 2026-11-15): `docs/MODELS_AND_VARIETY.md`, decisions D30–D33. Every visible thing becomes a named prop with a brief in one list (`props.json`), so models can replace boxes with no code change. Jobs stay simple (8 verbs, ≤5 steps, a twist adds one step). The switchboard's 13 briefs are written (`docs/props/switchboard.json`). New Up-next items 4–6 (props by name, switchboard models, install twists) come after spine steps 1–2. Every new build item now lists its props (Definition of Ready).

## Rules to keep

- Outcomes are decided in `src/Telo.Sim`; Godot only shows and drives it.
- Time is lived, not spent: never jump the clock for work.
- Develop lots, test little: compile and screenshot; full tests only before a commit that changes sim rules.
- Everything new ships as a labelled box first.

## Known rough edges

- Kit you put down, and odd jobs or orders in progress, are forgotten on save and load.
- Repair is a single hold at the door.
- Jory is the only visible member of staff; Tobi is not shown.
- The shop and farm are solid boxes; buying a line card is `R` at Sol's counter.
- PIP's bubble can cover the bottom of the switchboard.
- Floating name text on doors; `$`, `▼` and `!` markers show through walls.
- The HUD text strip is still an overlay.
