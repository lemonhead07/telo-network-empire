# After launch

*Plans for after early access opens on Thu 11 Mar 2027: the owner's launch path (D52) ships everything not on it as free updates. Moved word for word from `BUILD_PLAN.md` on 2026-11-29 (clean-up CU2), under the headings they stood under. When one is picked up, move it back into `BUILD_PLAN.md`. The November milestones and their backlogs are at the end of `archive/BUILD_PLAN_DONE.md`.*

### Early access: Acts 0–5 (the owner's goal, set 2026-11-16). Take these first, in order.

EA2d. **[Moved to Act 6 by D46; not early access]** **Masts round the planet** (D44). *Goal:* Act 5's mast projects place several masts at real hilltops; each mast's coverage (line of sight over the terrain, from `PlanetGen`) decides which regions' mobile subscribers it can carry. *Done when:* an aerial `--shot` with masts and coverage rings; a test: a hill blocks coverage.

EA4. **[Dev] Hand projects to crews.** *Goal:* AGES.md's "Handed to" column: after your first project of a kind, a line crew / rigger / DC team can be hired (work.json stage) and does project steps themselves, slower and 80–90% right, with defects that surface later. *Done when:* a test: a crew finishes a project step overnight; a crew mistake becomes a fault.

### Polish before launch (owner, 2026-11-26, D56–D58; the bar, the verbs and today's gaps in `docs/POLISH.md`)

RD2. **[Idea → Dev, gameplay lane, after launch] Roads that follow the land.** Routed and graded roads (a deterministic path search, at most 10%: Highmoor gets its hairpins) and junctions, so a new place joins the network instead of running a spoke from the town's centre. Plan: `docs/TOWNS_AND_ROADS.md` §4C. Waits on the owner's answer to its question 1 (winding roads mean longer drives).

RD3. **[Idea → Dev, after launch] Places from a recipe.** A new town is a rule (near what, how far, what ground), a template (street village, crossroads, green, harbour, market town) turned to meet its road, named households in `lots.json` and a project. Plan: `docs/TOWNS_AND_ROADS.md` §4D; the towns AGES.md already names are listed in §6. Waits on the owner's questions 2–4.

### Early-access finale: the Data Centre (D46–D50; design in `docs/DATA_CENTRE_DESIGN.md`). DC1 done 2026-11-21; DC2 and a minimal DC9 done 2026-11-25 (the launch path); DC3–DC8 and DC9b after launch, in order (EA2b the Yard and EA2c people who walk are done).

DC3. **[Dev] The rack.** *Goal:* `Net/RackRules.cs` (units, boxes, ports, leads, dressed or not, A/B power; a link is up only when patched at both ends and powered) and `RackStation` (worked under the crosshair, D51: no lean-in, no free mouse; leads as meshes, lamps). Used first in `proj-dc-core`, then in each homing project at both ends. *Done when:* tests: a link is up only when patched at both ends; a single-fed box goes dark in the generator test. `--shot` of a half-built rack.

DC4. **[Dev] The pin board.** *Goal:* `Net/TopologyRules.cs` (pins from built sites, strings with kind and capacity, planned → built → lit; single-homed; cuts) and a cork board worked under the crosshair (D51) with string and fairy lights; planning a string prints a work order that becomes a project. *Done when:* tests: a cut on a single-homed site darkens it, a dual-homed one stays up; `--shot` of the board mid-act. *Not in scope:* Moss's pencil strings (DC7).

DC5. **[Dev] Crossed patches.** *Goal:* `Minigames/Patch/` (Generate, test-plug, swap, re-label bodge, Evaluate, Delegate) played on the rack after Bring It Up. *Done when:* the four minigame tests from CLAUDE.md; a crew-patched rack can come up crossed.

DC6. **[Dev] Follow the lights.** *Goal:* `Minigames/Trace/` (link faults with the seven causes in design §5b, lamp states, loopback test, fixes and bodges) from surfaced latent defects and cable-cut events; tickets on the clip rail. *Done when:* the four minigame tests; a dual-homed site's fault costs less satisfaction than a single-homed one's.

DC7. **[Dev] The DC team.** *Goal:* three `work.json` stages (Dana the DC tech, Moss the planner, the night shift), each with `newProblem`, earned as in design §9; Dana takes work orders in person (D25). *Done when:* a test: Dana patches a rack overnight and one lead in eight-ish is crossed; the night shift leaves a silenced fault until morning.

DC8. **[Dev] Colo, cross-connects and remote hands.** *Goal:* the Act 5 sell and keep jobs in design §8 as bench jobs and products; the Plant Room load dial (power and heat). *Done when:* a test: cross-connects pay monthly; going over the power limit needs a second generator.

DC9b. **[Dev, after launch] Migration night and the full finale.** *Goal:* `proj-migration` as a timed night set piece (01:00–05:00, soft clock); `proj-dc-lit` as the generator test live (single-fed boxes go dark), the big switch on the board's frame and fairy lights running along the strings (needs DC3–DC4). *Done when:* `--shot` of the lit board; the script player reaches the card.

DC0. **[Dev, optional, helps EA2f] A small rack in Acts 2–3.** *Goal:* "Rack the modem bank" and "Rack the servers" use the DC3 station with three boxes. Take after DC3.

### In the world (D51; spec, screen review and the owner's questions Q1–Q4 in `docs/IN_WORLD.md`)

IW3. **[Dev, after launch] Physical tells instead of floating marks.** *Goal:* ▼ $ ! become things: the letterbox flag up and porch light on for "here", a note pinned on the door for an odd job, a red tag on the drop wire for a fault; the phone names the street and number. Must still read from 100 m (the first hour finds houses by it). *Where:* `GameRoot.cs` (lot markers), `TownBuilder.cs`, `PoleLineView.cs`. *Props:* `lot.flag`, `lot.door-note`, `lot.fault-tag` (briefs when Ready). *Not in scope:* a map.

IW4. **[Idea, then Dev, after launch] Story events delivered by things.** *Goal:* each `EventKind` arrives through an object: a phone text (today's default), a letter on the mat, the fax roll, a knock at the door, the radio. Waits on the owner's gameplay detail. Takes over the backlog lines "wall calendar, cash tin, pager, fax roll".

### Shop days (D45, provisional; scope in `docs/SHOP_DAYS.md`). Take after EA2f: SD1 changes the clock the pace is measured in, so re-measure the 20–30 h target in shifts and real hours afterwards.

SD3. **[Dev] The Clue Card.** *Goal:* a phone page and a card on the corkboard by the door show the line: ticked chapters, the current one with its clue, a shadow of the next, question marks beyond; a [hint] gives the nudge, then the answer (which also turns on the ▼ marker). *Where:* `game/content/plot.json` gains `clue`, `nudge`, `answer` per chapter (text in `SHOP_DAYS.md` §6); new `Plot/ClueRules.cs` (or in `Onboarding`'s `Plot`) derives the level from shifts opened since the chapter began (from the save, not stored); `ContentDb.Validate()` requires a clue on every chapter; game: a phone page in `UI/PhoneView.cs`, the corkboard card as a `WorldScreen`. *Done when:* `--shot` of the corkboard and the phone page in Act 0; a test: the nudge appears after 3 opened shifts stuck and the answer after 6. *Not in scope:* new chapters (the new beats come with their systems). *Props:* `room.corkboard` (60×45 cm cork on a pine frame, pivot centre-back, anchor `card` top-left; states: empty / pinned; takes: plain / curling notes / drawing pins in a smiley; charm: a bus timetable from 1979 pinned under everything).

SD4–SD10 (today's list and walk-ins; the counter at a biscuit tin; 1 Main Street and the cash register; the week shift; the shop assistant; the pub and council chamber; the month shift and the second shop) are scoped in `SHOP_DAYS.md` §10 and get written to the Definition of Ready once the owner has played SD1–SD3.

### Earlier list (some done this session)

3. **[Dev] The name NezTel** (D36). *Goal:* "the national phone monopoly" in content and messages becomes NezTel, with the motto on its van and at Nadir. *Not in scope:* the reveal that Nez is you (Act 7).

4. **[Idea] Confirm or change D34** (the spine answers N1–N8 taken as recommended). *Done when:* the owner has played the phone and the planner and said yes or changed them. *Not in scope:* code.

5. **[Dev] Doors through Actions** (spine step 1, the rest). *Goal:* `GameRoot.LotAction` asks `Actions.For` instead of repeating the rules, so the player, the bot and Nez share one list. *Done when:* LotAction is a few lines; smoke and script player pass. *Not in scope:* new verbs.

7. ✅ **[Dev] The prompt moves to the phone** (step 4, N5). *Done in IW1, 2026-11-30: the phone's top line, and a faint glow on the thing.* *Goal:* no text under the crosshair; the thing you look at glows faintly and the phone says what E does. *Props:* `ui.highlight` (outline). *Not in scope:* the bubbles (already gone).

8. **[Dev] Pin tickets by hand** (step 5). *Goal:* take a ticket off the rail and pin it into an hour on the timesheet; staff get their own column after the first hire. *Not in scope:* the week and month sheets.

9. **[Dev] Installs and orders as assemblies** (step 6). *Goal:* the house install and catalogue orders read from `assemblies.json` like odd jobs; repairs become "find the bad part". *Not in scope:* the switchboard.

10. **[Dev] Nez, contact** (step 8, stage 5). *Goal:* drive or fly half a lap to Nadir; Nez's actor plays its weekly connection through `Actions` like the player, at its par times. *Not in scope:* rivals beyond Nez.

14. **[Dev] TT1 Tree schema over work.json.** *Goal:* tech-tree content loads from `game/content/tree/*.json`, each task being an action any actor can perform at its own speed and accuracy; today's 5 work kinds migrate as tasks. *Where:* `Content/ContentDefs.cs`, `ContentDb.Validate()`, `SaveCodec` migration, `WorkRules` callers. Spec: `TECH_TREE.md` §0–§2. *Done when:* the game plays as before; one test validates every branch file. *Not in scope:* unlock rules, new tasks.

15. **[Dev] TT2 Tree rules.** *Goal:* nodes unlock from recalls, conditions and required nodes; grants apply; automated stages wear without upkeep. *Where:* `Tree/TreeRules.cs`, `Work/TaskRules.cs`. *Done when:* two tests (unlock gating; wear drops a stage). *Not in scope:* UI.

### From strange jobs and the job chains (idea session 2026-12-01, D67–D70; `STRANGE_JOBS.md`, `JOB_CHAINS.md`, `THE_WALL.md`)

*The kinds of play strange jobs show off once become systems here, in whichever order players liked them.*

- [ ] **FX1 Faults in the street.** Faults on shared cable, not only at a house: a wet joint in a pit takes out the whole street below it (`NetPlan`). Test from the frame says what it is (dis, short, cross, earth, wet, noisy) and how far away (loop resistance per metre); sectionalise at the pillar and the terminal; fix; prove it. The Fix chain (`JOB_CHAINS.md` §3.2). Needs MAP1.
- [ ] **BH1 The busy hour.** A tally sheet by the board at seven, a call counter later; count the traffic, pick a grade of service, buy the lines it says. The Carry chain (§3.4).
- [ ] **RC1 Records that drift.** Delegated work at 85% sometimes writes down the wrong pair; the line plan grows pencil crosses; a records audit walk on quiet afternoons (handed to staff later). The Keep-track chain (§3.5). Needs MAP1.
- [ ] **QU3 More strange jobs.** `STRANGE_JOBS.md` §5, two per update, plus whatever QU2 didn't reach.
- [ ] **WALL2 The wall grows up.** The memory wall and the line plan as green-text pages on the Board's terminal (Act 2), a copy of the memory wall in Halden's Planning Room (Act 5), and the pin board (DC4) reading `NetPlan`.
- [ ] **TT1 gets chains:** each tree task carries a `chain` and `step` id, an era's version of a job is computed from its chain, and `ContentDb.Validate()` checks that every automated step had a manual stage before it (D67).

### The frame, after launch (idea session 2026-12-02, D71; `THE_FRAME.md`)

- [ ] **SB4 The proper frame and cutover night.** A project, "A proper frame", in Act 1 at 1 Main Street (`DESK_AND_DAY_DESIGN.md` stage 1): a steel frame with printed strips and test jacks built in. Pre-jumper every customer on it while the plywood frame still carries them, then swing each cable's tail across in one night's change window, bay by bay, watching the lamps come up; fix what stays dark before 06:00. The old plywood strip goes on the keepsake shelf. A small migration night, rehearsing Act 5's. A good headline for the first free update (Q19).
- [ ] **SB5 The frame's long life.** Dead jumpers left by customers who leave, and a tidy to recover them; capacity by cable (a bigger cable when a street's spare pairs run out); staff landing cables and making pair changes; frame faults from `MODELS_AND_VARIETY.md`'s twists (a mouse nest in the trough, a blown lamp); the cards moving onto the Board's terminal (Act 2) and the Board's side going behind the digital switch's panel (Acts 3–4), leaving the copper street side. Pairs with RC1 (records that drift).

### Depth, after launch (D73, D74; `DEPTH.md`)

*Moved from the launch path on 2026-12-04 (D74): it deepens Acts 0–2, which already measure well; the late game went first. Check it against `DEPTH.md` §1 and DP2's meter when it's taken.*

DP1. **[Dev, gameplay lane] Who calls whom.** *Goal:* every household rings one to three others most, so who you connect first matters: a line is happier when the people it rings are yours too, and a happy customer's people enquire before anyone else (`DEPTH.md` R5). The shop, the pub and the post office ring many; the notebook's street page says who rings whom ("rings the Feeneys"), and PIP says it once. *Where:* new `src/Telo.Sim/Town/Ties.cs` (pure, derived from the seed and `lots.json`, never saved: ties by archetype and distance, businesses as hubs; an optional `"rings": [...]` in `lots.json` overrides); `BookingRules` (word of mouth weighted along ties from happy lines), `ServiceRules` (satisfaction: +1 a week with a tie on your network, −1 with one on NezTel's), `PeopleRules` (walkers visit the people they ring); `game/scripts/UI/NotebookView.cs`; `PipTips`. *Done when:* tests: the same seed gives the same ties; a tied household enquires sooner than an untied one at the same distance; a save doesn't change. The script player's hours per act stay within 5%. A `--shot` of the notebook page with ties. *Not in scope:* calls between towns, NezTel's answer (DP4), ties in later acts' people (they use the same rule). *Props:* none (the notebook page). *In the world (D51):* the notebook in your hands; walkers going to the people they ring; PIP's phone. *Size:* one session.

### Tech tree track (after Up next; one branch per session or two)

- [ ] TT3 Tree in the world: tech nodes in PIP's Almanac (on the phone, per the spine), people/money nodes in the notebook; backlog props (job-sheet pile, blinking machine).
- [ ] TT4 Field `field.van` + `field.parts` (matches the cargo backlog item below).
- [ ] TT5 Customers `customers.door` + `customers.machine`; Money `money.tin` + `money.bookkeeper`.
- [ ] TT6 Sight `sight.notebook` + `sight.pager`; People `people.showme`.
- [ ] TT7 Room `room.bbs` + `room.modem2400`; Community `community.ledger` + `community.files`.
- [ ] TT8 Tier 2 of every branch (Act 1–2 content), then tune numbers in a balancing pass.
