# The frame: a switchboard that's a job, not an abacus

*Idea session, 2026-12-02 (D71, proposed). The owner: "plan a new geometry pass for the switchboard, starting from an extendable structure or replaceable one in game … it connects too linearly, 1-1, 2-2, 3-3, then 2 faults go to the spare, that's not a game, that's an abacus. Have a think about something that is interesting to interact with, and uses visual clues to hint to the user what is next, e.g. pick up a cable, then patch it to a board, and upgradeable. If this is already planned then extend it. I doubt it's just geometry that needs updating."*

*They're right: it isn't just geometry. This doc redesigns the rules and the hands first, then the models. Items: **SB1–SB3 before launch**, SB4–SB5 after (`BUILD_PLAN.md`, `AFTER_LAUNCH.md`). Picture: `docs/img/frame-plan.jpg`. Open questions: Q18–Q20 in `OWNER_QUESTIONS.md`.*

## 1. Why today's board is an abacus

The switchboard (`Net/SwitchRules.cs`, `World/SwitchboardStation.cs`) is a plywood sheet: customers' rows on the left, the Board's ports on the right. A new customer gets the next row, and their port is the first free port, so row 3 goes to port 3. After the first two customers, some cards have a smudged tag (read it with the probe) and some ports are bad (use spare 1 or 2). Then the board fills and you pay $120 at a sign for another panel.

Three things make it an abacus:
- **The address is the queue.** Nothing about the customer (where they live, which cable reaches them) decides where their wire goes, so there's nothing to read and nothing to find.
- **Twists are dice, not things.** A bad port is rolled when a customer arrives. Nothing on the board could have warned you, and testing early doesn't help.
- **It grows by a price tag.** "+ PANEL $120" is a button on the wall. Nothing arrives, nothing gets fitted.

## 2. What's already planned, and what this extends

| Already in the docs | What this plan does with it |
|---|---|
| `GLOSSARY.md`: MDF, "the frame", jumper, punch-down tool, port, main cable and M pair | Builds the real thing those words describe. The switchboard *is* the frame. |
| `JOB_CHAINS.md` §3.1 Connect: "Find a free path" is ◐ (port only); "Write it up" (the record card) is ☐ | SB1 makes the street pair the half you find, and the service card the record. Both become ✅ for 1983. |
| `DESK_AND_DAY_DESIGN.md` §1: stage 0 plywood (8), stage 1 a proper frame (24), stage 2 a cabinet at 1 Main Street (60), stage 3 a digital switch | Stage 0 becomes an extendable frame (SB1–SB2). Stage 1 is the replacement, with a cutover night (SB4, after launch). Stages 2–3 keep their plan, and §7 says what the frame becomes. |
| `MODELS_AND_VARIETY.md`: switchboard twists (mouse nest, blown lamp, a tag in someone else's hand), and `props/switchboard.json` | The twists become properties of things on the frame (§5). SB3 rewrites the briefs for the new parts. |
| `THE_WALL.md` MAP1: the line plan beside the switchboard | MAP1 reads the frame's records (cable, pair, number), so it's drawn from real cable records. MAP1 comes after SB1. |
| EV1, the evening at the board: cords plug into ports | Cords plug into each number's jack on the Board's side. Nothing else changes. |
| `IDEAS.md` inbox: "A 56-row switchboard is cramped" | Solved: the frame grows sideways, one bay at a time (§6), and no row is smaller than 3.5 cm. |
| `AFTER_LAUNCH.md` DC3 rack leads, DC5 crossed patches, DC6 follow the lights; `DATA_CENTRE_DESIGN.md` migration night | Same shape: two sides with addresses, a lead between them. SB1 names the sim types so DC3 can reuse them, and SB4's cutover night is the Act 1 rehearsal of Act 5's migration night. |

## 3. Three shapes

- **A. New models, same rules.** One geometry session. It looks better and still plays 1-1, 2-2, 3-3. *Not recommended:* the owner's complaint is the play.
- **B. The frame (recommended).** Two sides with real addresses: **the street side**, where each cable lands on strips of pairs, and **the Board's side**, where each customer's number has a jack and a lamp. A jumper joins a customer's pair to their number, so the jumpers cross. Faults belong to things (a wet pair in a cable, a dead circuit in a module), so testing a thing when you fit it pays off later. The frame grows when you **land a cable** (carry it in, dress it, punch it down, test it) and when you **fit a module** bought at Sol's. Later it is **replaced** by a proper frame on cutover night. It's the real trade (D68), and it's what every later act grows from. Cost: two gameplay sessions and one geometry session before launch (SB1–SB3).
- **C. A routing puzzle.** Limited jumper lengths, rings that fill up, lines that mustn't cross. It's a puzzle game, not the job, and staff can't "do a puzzle at 85%", so it fights the hand-off arc. *Not recommended.*

## 4. The frame, as you meet it

### 4.1 What's on the wall

```
 chalk outlines ─┐      BAY 2 (street side)           rings    BAY 1 (the Board's side)
   (to come)     │  ┌──────────────────────────────┐   ○   ┌──────────────────────────────┐
  ┌ ─ ─ ─ ┐      │  │ MS 1-10  MS 11-20  CL 1-10 … │   ○   │ ● ● ● ● ● ● ● ●   No. 1-8     │
   EASTGATE?     │  │ ▌green   ▌green   ▌ochre    │   ○   │ ● ● ● ● ● ● ● ●   No. 9-16    │
  └ ─ ─ ─ ┘      │  │  pairs 1-10 down each strip  │   ○   │ ● ● ● ● ● ● ● ●   No. 17-24   │
                 │  │   ╲ jumpers through the ring ╲─────── │ ┌ ─ next module ─ ┐  S1  S2   │
   job clip ▣    │  └──────────────────────────────┘ trough └──────────────────────────────┘
   reel ◎  spike ╿    cable entry ▼ (a tail coiled, tagged)        TEST ▮   bell ◔
   shelf: probe · test set · insulation tester · punch-down tool
```

- **The street side** (left): one **10-pair strip** per ten pairs of a street's cable, side by side. Each strip has a paper label in your handwriting and a **colour band** for its cable (Main Street green, Church Lane ochre, Eastgate blue…; MAP1 uses the same colours). The pairs run 1–10 down the strip.
- **The Board's side** (right): **modules** of eight numbers, stacked. Each number has a lamp (lit: live; flashing: an evening caller, EV1), a jack (for the test set and the evening's cords) and a punch terminal for the jumper. Spare circuits S1 and S2 sit at the end.
- **Between them:** jumper **rings** down the middle and a **trough** along the bottom. A jumper goes from a pair, through the ring beside its strip, along the trough, and up to its number.
- **The job clip** (top left): service cards waiting, front one first. A red flag stands up while any card waits. **The spike** beside it holds the done cards; they are your records.
- **The reel** of jumper wire, the **cable entry** low on the wall (where new cables come in), the **shelf** of tools, the TEST switch and the bell (as now).
- **Chalk outlines** on the wall and ply where strips, modules and bays will go, each chalked with what's coming ("CHURCH LANE?", "next module").

### 4.2 Two addresses

- **The pair** is where they live: their street's cable, and the pair the lead-in went onto at the pole terminal. Lots are in pair order along each street, so Dot Brennan at the end of Main Street is MS 1, and the house opposite might be MS 8.
- **The number** is when they joined: the ninth customer is No. 9.

So Rosa Mendes, the ninth customer, at 14 Church Lane, is **CL 7 → No. 9**. Her jumper runs from the ochre strip's seventh pair, through the ring, to the second module's first number. The second customer might be MS 8 → No. 2. **No two jumpers run the same way, and every one is read off a card and found on the wall.** That alone ends the abacus.

### 4.3 One connection, step by step

1. **The card arrives.** When you fit a main socket, you write the card ("ROSA MENDES · 14 Church Lane · CL 7 → No. 9", with the ochre band), and it's in the clip when you get home: the flag is up. If Jory did the install, Jory writes it, usually right (§5).
2. **Read it** standing at the frame. The card is big handwriting at eye height. Nothing leans in (D51).
3. **Take a jumper** off the reel (E). The wire end is in your hand and trails back to the reel.
4. **Punch the street end.** Find the ochre strip, pair 7, and hold E. Before the punch-down tool it's a screw terminal (wrap and screw, slower); with the tool it's a quick punch and a *thunk*.
5. **The wire routes itself** through the nearest ring and along the trough while you look toward the Board's side. That's a dressed jumper, the default. **R hurries it**, straight across the face with no rings: half the time, but it hangs where a sleeve can catch it later (a loose jumper), and 1 in 5 lands on the next pair (crossed), like HO2's hurried connect.
6. **Punch the number end** (hold E). The reel's end is snipped.
7. **Test.** Throw the TEST switch (every new line, as now), or put the test set in No. 9's jack for that line alone. Live: No. 9's lamp lights, and the card goes on the spike. PIP's phone: "Rosa has dial tone."

That's the same number of actions as today (hook, terminal, port, TEST), so a connection costs the bot no more time. What's different is that each one is found by reading, not counting.

### 4.4 Clues that say what's next

The things themselves show it, with no floating markers (D51). Clues come in four kinds:

| Kind | What you see | When |
|---|---|---|
| **Something to do** | The clip's red flag is up (a card waits). A cable tail lies coiled at the entry with a tag (a cable to land). A module box sits on the shelf (one to fit). A lamp flashes and the bell rings (EV1). A jumper hangs across the face (loose). | Always |
| **Where** | The card's colour band matches a strip's band. The tail's tag matches a chalk outline's name. The card's number is on a module's label. | Always |
| **Exactly here** (teaching) | With a jumper in hand, the card's pair glows on its strip; once that end is punched, the number's jack glows. The landing's first strip and outline glow the same way. | The first three connections and the first landing, then never again |
| **Wrong** | A red tag on a pair or number found bad. The TEST switch's "crossed" names both customers. A hurried jumper hangs visibly. | Once found |

PIP's phone explains each new word once (WD1's `PipTips.Words`): strip, ring, number, spare pair, landing.

## 5. Twists belong to things

Today's two dice rolls become facts about the world, seeded per thing (`DetRng`), so a careful player can find them early. The first two connections stay plain, as now.

| Twist | Where it comes from | How you find it | What you can do |
|---|---|---|---|
| **Pair unknown** ("CL ?") | A house with NezTel's old lead-in on it (a flag on about 1 lot in 4), or one of Jory's cards (about 1 in 10) | The card says "?" | **Probe sweep:** the house's line has a tone on it. Run the probe down the strip: its buzz rises as you near the singing pair, and its lamp lights on it. E writes the pair on the card. (Replaces the smudged tag.) |
| **Bad pair** | 1–3 wet pairs per cable, seeded | The insulation tester at landing (red tags). Untested, the customer's line comes up dead at TEST | **Spare pair:** the card's pair is crossed out and a spare written in, and the lead-in moves to it at the house (a Connect step). Or **punch it anyway:** it works today and crackles in the rain, a latent defect like hot-wiring. |
| **Bad number** | 1 circuit in about 8 per module, seeded (never No. 1 or 2) | The test set across a module's jacks when you fit it (red tag). Untested, it's found at a customer's TEST | **Spare circuit** S1 or S2 (the card's number is rewritten). With no spare left, **mend it** (a longer hold: time, never progress) or fit the next module. |
| **Crossed** | Your hurried jumper (1 in 5), or Jory's wrong pair on a card | TEST names both customers | Find which end is wrong and re-punch it. |
| **Loose** | Hurried jumpers, and staff's sloppy ones (as now) | It hangs across the face | Re-dress it (E) before it becomes someone's fault (today's `Reseat`). |

Today's "old dirty jumpers" hook goes; R's hurried jumper is the chaos option now (one way to rush, not two). Rates stay near today's (35% smudged, 25% bad port) so the pace and the economy don't move.

## 6. Growing it: extend, then replace

### 6.1 Landing a cable (the street side grows)

The owner's "pick up a cable, then patch it to a board." When a project that brings a cable is finished (Church Lane's poles, the Eastgate pillar's main cable, each village's poles, Highmoor, Millbrook), **its tail comes in through the cable entry** and lies coiled with a tag: "CHURCH LANE 20 pr". The chalk outline with that name is where it goes.

1. **Mount the strip:** the strip box sits by the tail. E takes it, and holding E at the outline screws it on (work points, HO1).
2. **Pick up the tail** (E). It's in your hand, trailing from the entry.
3. **Dress it in:** E at the strip clamps it, and the cable now runs up the wall from the entry.
4. **Punch the pairs down:** hold E along the strip, and the pairs go in one by one in the colour code (you see each one go; no bar).
5. **Test the pairs** with the insulation tester (HO2's Test verb). The wet ones get red tags. **Skip it (R)** and you'll meet them on a customer's line instead.

Customers on a cable can't be jumpered until it's landed. Their cards show "CL 7 · not landed", and PIP points at the tail. **Main Street is landed at the start** (you did it last night); **Church Lane, in Act 0, is the first you land**, so the demo shows it. When the bay is full, **the next bay** is a ply sheet from the Yard, bolted on to the left (Eastgate, Act 1). The frame grows from 1.5 m to about 2.25 m, toward the corner. ROOM1 keeps that wall clear.

### 6.2 Fitting a module (the Board's side grows)

Like line cards today: **buy it at Sol's counter** ($120, today's panel price), carry it from the van, and fit it into the next outline (work points). Test its eight jacks with the test set while it's fresh (or don't). The capacity rule is today's: four modules in town, plus one for each village project with a `panels` reward. The "+ PANEL" plate goes.

### 6.3 Tools that change the hands

- **The punch-down tool** (Sol's, cheap): screw terminals (a slow wrap) become quick punches, on strips you land from then on and on every jumper.
- **The insulation tester** (already in HO2's kit): what finds wet pairs.
- **A label maker** (Act 1, Sol's): your cards are printed, and "?" only comes from the street, never your own handwriting. A small joke about your handwriting.

### 6.4 Replacing it: the proper frame and cutover night (SB4, after launch)

A project, "A proper frame", in Act 1 (DESK_AND_DAY's stage 1, at 1 Main Street): a steel frame with printed strips and test jacks built in. You pre-jumper every customer on the new frame while the old one still carries them. Then, in a **change window** (`GLOSSARY.md`) one night, you swing each cable's tail from the old frame to the new, bay by bay, and watch the lamps come up on the new side. Anything dark, you fix before 06:00. The old plywood strip goes on the keepsake shelf. It's a small, early migration night, the shape of Act 5's finale.

### 6.5 The frame in the street (owner, 2026-12-03)

The owner, seeing SB3: "These switch boards could also be inside the street boxes, maybe something similar, I like this one way more." That is how the real network works: a street pillar is a small frame. Its **exchange side** holds the main cable's pairs from your frame, its **street side** the pairs out to each street or village, and a jumper inside joins one to the other. So a customer past a pillar has three addresses: their number on the Board, the main cable's pair, and their own pair beyond the pillar.

Three ways to have it:

- **A. The look only.** Open a street box and there's a frame inside (SB3's strips, rings and clip, smaller); the connect step stays pair 1 to terminal 1. Cheap, but it keeps the abacus.
- **B. Connect steps in street boxes become cross-connects (recommended for early access).** Every connect step in a box (the Eastgate pillar in Act 1, the village boxes, Act 4's street cabinet, "fifty pairs in the rain") opens on two strips, the main cable's and the street's. The job card in the box's clip says what goes where, and the box shows why the pairs cross: the main cable's pairs already jumpered for other streets, and its wet ones (red-tagged by SB2's test), are skipped, so the street's pair 1 goes to the next free dry pair. The hurried jumper and the test step that finds it are HO2's (`CrossedPair`). The pairing is kept with the project, not per customer. About one session, reusing the frame's models and code.
- **C. A living box (after launch, with FX1, faults in the street).** Every customer past a pillar has a pillar pair too; some installs need a visit to the box; water, a lost key and NezTel's old jumpers live in it; the line plan (MAP1) draws its jumpers. It changes the address model (today each cable lands on your frame on its own pairs), so it goes with SB4 and FX1.

**Default (Q21):** B, built with HO3 (connect steps come in every act), the Eastgate pillar first; C after launch. Not before the playtest: the playtest proves the frame first, and the box copies a proven design.

## 7. How the frame ages (the job changes)

| Age | Who works the frame | What it looks like |
|---|---|---|
| Act 0 | You, from the cards you write | Plywood, screw terminals, then the punch-down tool |
| Act 1 | Jory jumpers from cards (85%: their hurried jumpers hang visibly, the odd card has a wrong pair); you land cables and chase crosses | Bays added, a label maker. After launch: the proper frame and cutover night (SB4) |
| Act 2 | The cards go into the Board's terminal (records); a jumper sheet prints each morning | The spike retires |
| Act 3–4 | The digital switch: the Board's side goes behind a panel and numbers are typed at a terminal. **The street side stays copper**: pairs, strips, wet joints | The frame shrinks to its street side |
| Act 5 | The ODF at Halden: the same two sides for glass (DC3 patch leads, DC5 crossed patches) | Rack and fibre trays |

## 8. The sim (for SB1–SB2)

- **`game/content/cables.json`** (new): each cable's id, name, code (MS, CL, EG…), colour, pairs (10 per strip), the project that brings it (none for Main Street), and its lots in pair order. `ContentDb.Validate()`: every switchboard lot is on exactly one cable (Farland stays off the frame, at the beach hut); pairs ≥ lots + 2. Defaults (the dev session checks them against `lots.json`, and the village routes against the projects' story):

  | Cable | Code | Lots | Pairs | Arrives |
  |---|---|---|---|---|
  | Main Street | MS | Main Street's | 20 | Landed at the start |
  | Church Lane | CL | the lane's, and Hollow Farm | 20 | `proj-church-poles` (Act 0) |
  | Eastgate main cable | EG | Eastgate's | 20 | `proj-eastgate-cabinet` (Act 1) |
  | Wrenfold, Kettle Cross | WF, KX | each village's (they ride the Eastgate pillar, WD1) | 20 each | their poles projects |
  | Highmoor | HM | Highmoor's | 20 | `proj-highmoor-poles` |
  | Millbrook | MB | Millbrook's | 10 | `proj-millbrook` |

- **`BoardPosition`** gains `Cable`, `Pair` (from the lot), `PairKnown` (replaces `TagRead`) and the jumper's two ends (`JumperCable`, `JumperPair`, `Jumper`, the number). `AssignedPort` stays as the number. **`BoardState`** gains `Landed` (cable ids), `BadPairs` and `TestedPairs` (strings "CL:7"), and `Modules` (replaces `Stage`, same meaning). Faults are seeded per cable and module (`DetRng.Derive(seed, "pairs:CL")`), never per customer.
- **Rules:** `Seat` (pair from the lot, number = first free); `FindPair` (the probe sweep's result; replaces `ReadTag`); `PunchStreet` / `PunchNumber`, or one `Jumper(customer, cable, pair, number)`; `Throw` (live when the jumper is on the customer's own pair, the pair is good, and the number is theirs or a spare; crossed when it's on another customer's pair; dead otherwise); `LandCable`, `TestPairs`, `FitModule`, `PairChange` (SB2). `AutoWire` (staff, god keys) lands on the right pair and number at 85%, as now.
- **Saves v25:** a v24 save migrates with every live customer on their lot's pair and their old port as their number, every cable whose project is done landed, and no bad pairs known. Derived state is recomputed on load.
- **Shared shape:** an address is a block id and a position on it; a jumper joins two addresses. Name the types so DC3's patch leads can reuse them, but build nothing for DC3.
- **The bot:** `Act/Actions.cs` and `Bot.cs` gain `land:<cable>` and `module:buy/fit`. The dev tools' press keys (`terminal:<row>`, `port:<n>` in `Dev/Autoplay.cs`, `Smoke.cs`, `HandShots.cs`) become `pair:CL:7` and `num:9`.

**What SB1 built (2026-12-03), and where it differs from the above:**
- **No save change (still v24).** The pair is derived from the lot through `cables.json`, never stored, so `BoardPosition` keeps its old fields with new meanings: `AssignedPort` is the number, `TagRead` means the pair is on the card, `Jumper` is the number the customer's pair is jumpered to (a jumper always starts on its owner's pair in SB1, so its street end needn't be saved). Landed cables are derived from `ProjectsDone` (`SwitchRules.Landed`). SB2 adds what does need saving (bad pairs, tested pairs, cables landed by hand) and the v25 step with it.
- **Pair unknown** is 30% of lots, seeded per lot (`OldLeadIn`), from the third customer on; Jory's cards come with Jory.
- **Bad number:** at most one per module, 60% of modules, seeded per module, never No. 1 or 2 (`DeadNumber`, applied by `FitModule` at a new game and in `AddPanel`). Mend is a 30-minute hold.
- **The hurried jumper never crosses yet:** R sends it straight across to the pair's own number untested, judged normally at the throw, and a latent defect if it comes up live (today's hot-wire, one way to rush). The 1-in-5 cross waits for SB2, when a jumper's street end can be on a neighbour's pair.
- **Keys:** `pair:CL:7` (via `SwitchboardStation.PairKey`) and `port:n`, plus `hook`, `probe`, `testset`, `switch`, `panel`, `card`, `cord:n`.

**What SB2 built (2026-12-03):** as §6.1–6.2, with these differences. The strip box isn't a separate thing to carry: holding E on the outline mounts the strips. The insulation tester is the frame's test set, held on a landed strip's "untested" label. The pair change is done from the frame alone (30 minutes; the lead-in moving at the house is parked in `IDEAS.md`). Staff never land a cable (SB5) and skip customers on one that isn't landed; decrees land it. The "+ PANEL" click is gone: the next module's outline takes a box from Sol's. Saves v25: `Landing`, `WetKnown`, `PairMoves`, `ModuleBoxes`, `BoardPosition.JumperPair`; an old save has every built cable landed and tested. The script player's run to Act 6 went from 34.7 to 35.0 real hours.

## 9. The models (SB3)

Each is shipped first as a labelled box (SB1), then modelled in `tools/models/room.py` (or a new `frame.py`) with named empties for the code to line up with. Briefs go in `docs/props/switchboard.json` (rewritten), three takes each.

| Prop | Size | Anchors | Charm detail |
|---|---|---|---|
| `frame.bay` | 0.75 × 1.4 m ply on two battens | `strip-NN`, `module-NN`, `ring-NN` | A tea ring on the ply |
| `frame.strip-10` | 0.08 × 0.42 m | `pair-01` … `pair-10`, `label`, `band` | The label in your handwriting, one letter corrected |
| `frame.module-8` | 0.48 × 0.12 m | `num-1` … `num-8` (lamp, jack, punch) | A blank label strip, filled in as numbers are given |
| `frame.ring`, `frame.trough` | 6 cm ring; trough per bay | `in`, `out` | A ring bent from a coat hanger |
| `frame.reel` | 15 cm reel on a nail | `end` | Red and white jumper wire |
| `frame.job-clip`, `frame.card`, `frame.spike` | A6 card | `flag` | A coffee-cup ring on the spike's cards |
| `frame.cable-entry`, `frame.cable-tail` | Wall duct; a 20-pair tail, coiled / held / dressed | `tag` | A NezTel lease tag on Main Street's |
| `frame.chalk-outline` | A decal, any size | n/a | "DON'T" chalked over S1 and S2 |
| `kit.punch-down-tool`, `kit.module-box`, `kit.strip-box` | Hand tool, boxes | `grip` | Sol's price sticker |

Today's `tool.tone-probe`, `tool.test-set`, `switch.throw-switch`, `sw.bell` and `sw.cord-shelf` stay. `room.switchboard`, `switch.terminal`, `switch.tag`, `switch.jumper-hook` and `switch.upgrade-panel` retire (the ids stay in the catalogue, unused).

## 10. Risks

- **Progress gates.** Landing a cable gates customers, so the Act 5 script player must land every cable. Run `ScriptPlayerTests` (via `tools/check.sh`) in SB1 and SB2. Each act's hours must stay within 5% of today's.
- **The first hour.** Main Street is landed at the start, so the first customer comes no later than now. The first landing is Church Lane, in Act 0, after the first hour.
- **Everything that pressed the old keys:** `Dev/Autoplay.cs`, `Smoke.cs` (SWITCHBOARD OK), `HandShots.cs`, `PressShots.cs` (the switchboard press shot), EV1's cords (`TheEvening.cs`), PIP's switchboard tips.
- **The wall.** The frame grows to about 2.25 m, from the corner to the line rack. ROOM1 and MAP1 keep clear of it.
- **Size.** SB1 is the biggest of the three. If it runs long, the probe sweep stays today's hold-to-read and moves to SB2.
