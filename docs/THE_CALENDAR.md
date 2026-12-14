# The calendar: what the world can sell you, year by year (D79)

*Idea session 2026-12-07. The owner: "Fill in the calendar with technological advancements so we have lots of work/jobs, install types, cable types, different stores for these items, appliances, any sort of cabler technician problem-solving mechanics … so the player has lots of things to choose from and probably won't be able to buy everything, because it's not fit for purpose or availability, like in real life … a lot more intricate management of the network in future, and enough in-game connections to 'have to' manage in the gameplay loop … As long as you explain it visually in game, I don't mind what the tasks are, as long as it follows a procedure and then the player can make actions on a device or object in the world."*

Read with `JOB_CHAINS.md` (the steps of each job and who does them in each era), `GLOSSARY.md` (the trade's words), `THE_WORLD_GROWS.md` (D78: the world ages and grows with the acts) and `DEPTH.md` §1 (the ten rules). Items: YR1, CAL1, FIT1, JOB1, FX1, NET1, SHOP1 in `BUILD_PLAN.md`.

## 1. The rules

1. **The year follows your progress** (YR1, answers Q31). Today the clock reaches about February 1984 by the end of early access, while the acts are labelled 1983 to 2010, so almost nothing on a calendar would ever arrive. From YR1 each act spans its years (`acts.json` already has them) and the **world year** moves through them as the act's projects are built: none built, the act's first year; all built, its last. Days, weeks and months still tick as they do now (rent, wages, the month's revenue, weekdays); only the year, and so the calendar, follows progress. It is derived (projects done), so nothing new is saved.
2. **Everything on the calendar is a thing in the world.** It arrives as a box on a shop shelf, a page in the trade catalogue, a tool in your toolbox, a card in the frame. The news of it comes by a thing (the trade magazine on the doormat each month, a poster in Sol's window, PIP's phone). No list on the screen.
3. **You can't have everything.** Each item has a year it arrives and a year it goes; a shop has a few on the shelf, restocked on its day; ordered kit takes days; a successor makes the old one rare and then gone. And most of all, **not everything fits**: a line has readings (how long, what cable, what's on it) and kit has a spec on its box. The wrong choice is never a fail screen: it's a slow line, a callback, a fault next month (D6, R10).
4. **Every job is a procedure on things.** A job is a few steps, each an action on a device or object (the test set, the pillar, a socket, the frame, a shelf), built from the verbs we have (carry, run, connect, test, climb, fasten) plus the few new ones below. The chain's words name it (`GLOSSARY.md`, a PIP line for each new word).
5. **More to manage, never more to grind.** New kit makes new limits you can see and have to look after: pairs in a cable, ports in the exchange, phones on a line, stock in the van. Each limit has a lever (R3). Each item must still pass the script player: the bot buys, fits and chooses too.

## 2. What the game has today

8 products (extension, answering machine, outdoor bell, second line, fax, 2400 modem, 14.4k modem, broadband), sold by phone order and the modem ladder (DP3); 16 dated announcements and 13 Almanac pages (most dated after 1984, so only reached by recalling them); 7 cables with their pairs on the frame (SB1–SB2); Gorse's Yard selling parts; Sol's selling modems and taking repairs; the van's kit (drum, ladder, toolbox, a boxed modem); one install procedure with its standard (IN1); repairs by following the line (HO4). No store has a shelf you can see run out, no kit has a spec, no line has a reading, and there is one kind of install.

## 3. The calendar

World years by act: **0** 1983–85 · **1** 1985–89 · **2** 1989–95 · **3** 1995–2001 · **4** 2001–07 · **5** 2007–10. Names are generic or fictional (no brands). *Fits* says what an item needs from the line or the house (§4). Stores in §5.

| Year | In the house (appliances) | Services and install types | Cable, plant and joints | Tools and the exchange | Where |
|---|---|---|---|---|---|
| 1983 | Rotary phone; push-button phone (*fits:* tone dialling only once the exchange takes tones, else set it to pulse); answering machine with a cassette; the outdoor bell | Standard line; extension in another room (internal cable run); party line split (QU1) | 0.4 mm and 0.64 mm pair cable, paper-insulated lead in the old streets (goes wet), jelly-filled in the new; figure-8 aerial drop wire; twist-and-sleeve joints | Lineman's handset (butt set), multimeter, screw-terminal frame | Sol's, the Yard |
| 1984 | Acoustic coupler for a home computer (300 baud); 1200 then 2400 modem (*fits:* a quiet line) | Data line (a modem line, tested quiet) | Gel-filled crimp connectors (a joint that stays dry) | Insulation tester ("the megger"); tone generator and probe | Sol's, the trade catalogue |
| 1985 | Cordless phone, first kind (*fits:* range 50 m; buzzes near a fridge motor) | Second line; business lines for the shop and pub (a key system: several lines, several phones) | IDC strips on the frame, punched down with the insertion tool (faster than screws) | Tone-dialling card for the exchange | Sol's, catalogue, Dunn's Disposals (second-hand, Act 1) |
| 1986 | Fax machine, group 3 (*fits:* its own line or a fax switch) | Fax line | Pair gain unit: two customers on one pair (*fits:* voice and fax only, modems 2400 at most) | Hunt group (`alm-hunt`) | Catalogue |
| 1987 | Pager; the "brick" mobile phone in Sol's window (NezTel's, not yours: R9) | Payphone for the pub (coin box, emptied weekly) | Pits and conduit for new streets (underground instead of poles) | Call counter on the Board | NezTel's shopfront (Act 1) |
| 1988 | 9600 modem (*fits:* under 3 km, no pair gain, dry) | Alarm line for the bank (must never be down: checked monthly) | Loading coils on long farm lines (*fits:* voice better, data worse) | Ringer booster (more phones on one line) | Catalogue |
| 1989 | Home computer with a built-in modem | ISDN for business (two channels on one pair; *fits:* under 4 km, no loading coils, no bridge tap) | Cat 3 cable inside buildings | Remote line test from the frame; ISDN cards | Trade counter in Millbrook (Act 2) |
| 1991 | 14.4k modem (*fits:* under 2.5 km, no pair gain, dry, no bridge tap) | Modem bank in the exchange (`alm-14k`) | | Label printer; time-domain reflectometer (TDR: says how far away a fault is) | The Silicon Cellar, Millbrook (computers) |
| 1993 | Digital mobile in NezTel's window; second-generation cordless phone (better range) | Dial-in logins (`alm-radius`) | Remote multiplexer cabinet in a growing street: more lines without new cable, but *fits:* modems top out at 28.8k, no broadband ever | Network monitoring screen (`alm-monitoring`) | |
| 1994 | 28.8k modem; the browser on a disk in the Silicon Cellar | Web hosting for the college (a leased line) | Cat 5 cable | | |
| 1996 | 33.6k modem; set-top box for cable TV (not yours: NezTel's coax arrives in Act 3) | Office network in the surgery (Cat 5 to every desk, a hub) | Coax and fibre in the trunk; fibre in the street to the cabinet | Optical power meter | |
| 1998 | 56k modem (*fits:* a digital exchange end, under 3 km, clean pair) | | Cat 5e | Line tester with a length readout | Warehouse 9 Electrical opens (cheap, plenty, more faults; Act 4 on the estate) |
| 1999 | First home wireless router (short range, through one wall); microfilter for each phone socket | ADSL (*fits:* under 4 km, speed falls with length; no loading coils, no bridge taps, no pair gain or multiplexer; a filter on every phone) | Removing loading coils and bridge taps in the pit | DSLAM in the exchange: ports and a backhaul to share (`alm-adsl`) | |
| 2001 | ADSL modem-router in one box | Self-install kit (a box the customer fits themselves: right 70% of the time, the rest are callbacks you go to) | | ADSL sync tester | |
| 2003 | Faster wireless router (two walls); voice over the internet adapter | Business broadband with a fixed address | Cat 6 | | |
| 2004 | Flat TV, the media box (on show in Warehouse 9) | ADSL2+ (faster when short) | Fibre to the home in Larkfield Estate's new close | Fusion splicer (cleave, align, fuse); OTDR (a trace of the fibre on a screen) | |
| 2006 | Home phone that is a base station plus handsets in every room | Fibre install (the box on the wall, the NTD) | Pre-terminated fibre drops | Fibre inspection scope | |
| 2007 | The touchscreen phone (`alm-smartphone`), on Wi-Fi at home | Wi-Fi survey: router placed so every room has signal | | Carrier hotel (`alm-core`), the rack (DC3) | |
| 2009 | Router with a fast wireless standard (the whole house) | Smart meter line for the council (a sensor on every house: a hint of Act 7) | LED street lamps (D78) | | |

**How many:** about 40 appliances, 15 install types, 15 kinds of cable, plant and joint, 20 tools and exchange cards: enough that a player sees something new most game weeks, and can't afford, carry or fit all of it.

## 4. Fit for purpose: lines have readings, kit has a spec

Every line is derived (never saved) from what's built: **length** from the frame to the house (along its cable, in metres from the planet), **cable** (paper-lead or jelly, 0.4 or 0.64 mm, from `cables.json`), and **what's on it**: a loading coil, a bridge tap (left from the party line), a pair gain unit or multiplexer, how wet it is (SB2's wet pairs), how full its cable is (crosstalk). The house adds the **ringer load** (each phone's REN number on its label; over 3 and none of them ring) and its **walls** (for cordless and wireless).

You read a line with the test set at the frame, the pillar or the socket: its needle shows **loop resistance** (ohms: length × the cable's ohms per km, printed on the cable's tag), **insulation** (wet is low), and later the length readout and the sync tester. Kit has its spec printed on the box ("needs: under 3 km, no pair gain"). Choosing is comparing the two, by eye, in the world.

The wrong fit: a modem that only connects at half speed (the customer's star rating, IN3), a fax that drops pages, five phones that don't ring, ADSL that won't sync (a callback). Never a refusal, never lost progress. Fixing it is the job: re-gauge the pair, take the coil out, move them off pair gain, fit a ringer booster, put the router in the hall.

## 5. Where you buy it (availability)

| Store | From | Sells | How it works |
|---|---|---|---|
| **Sol's Electronics** | Act 0 | Phones, answering machines, modems, cordless phones, computers later | A shelf of boxes you can see: three of each, restocked Mondays. Pick a box off the shelf, pay at the counter. Sol orders what's out (four days). |
| **Gorse's Yard** | Act 0 | Cable, poles, pits, joints, plant | As today, plus drums by type and size on racks you can see run down; the lorry for big orders. |
| **The trade catalogue** (Brannock & Hale) | Act 0 | Tools, frame strips, exchange cards, test gear | A paper catalogue on your desk, a new edition each year with what's new; an order form posted by the door; a parcel on the step days later. Becomes a phone order (Act 2), then a screen (Act 4): the job changes as you play. |
| **Dunn's Disposals** | Act 1 | Second-hand NezTel kit | Half price, no warranty, some boxes bad (a latent defect), some not approved (connecting one risks a letter: R10). |
| **NezTel's shopfront** | Act 1 | Rented phones, then mobiles | Not yours to buy from: their window shows what they're winning customers with (R9). |
| **Trade counter, Millbrook** | Act 2 | The catalogue's stock, same day | A drive instead of a wait. |
| **The Silicon Cellar, Millbrook** | Act 2 | Computers, modems, network cable | Has the newest modem first, at its first-day price (R7). |
| **Warehouse 9 Electrical** | Act 4 | Cheap routers, cordless phones, flat TVs | Plenty of everything, cheapest, more faults: customers buy their own kit here and you get the callback. |

**Scarcity, five kinds:** not arrived yet (the world year); sold out (the shelf is empty until its day); on order (days away); gone (discontinued: the last box, then spares only at Dunn's); and the rare shortage (a strike at the cable works, a ship late: stock halves for a month, from the seed). And the van carries only so much: what you load in the morning is what you can fit today.

## 6. The technician's procedures (new jobs)

Each is a few actions on things, using the verbs we have; new verbs are marked **new**.

1. **Line test at the frame** (FX1): clip the test set on a pair (connect), read the needle: dis, short, cross, earth, wet or noisy; resistance ÷ ohms per km on the cable's tag = how far. Write it on the job card.
2. **Sectionalise** (FX1): open the pillar or terminal (fasten), test each way; the fault is on the side that reads wrong.
3. **Tone and probe** (FX1, **new**: listen): put the tone on at the house, sweep the probe over the pillar's pairs until it buzzes loudest. For records that drifted.
4. **Ringer load** (JOB1): turn each phone over and read its number (look), add them up; unplug one or fit a ringer booster.
5. **Extension wiring** (JOB1): run internal cable from the main socket to a room (run, inside the house), fit the socket (fasten).
6. **Key system for the pub** (JOB1): mount the box (carry, fasten), land each line on it (connect), a phone on each line (fasten), test each (test).
7. **De-load a pair** (FIT1, Act 3): find the loading coil's pit on the line plan, lift the lid, cut the coil out and joint through (fasten), test.
8. **ADSL install** (JOB1, Act 3): test the line's length, fit a filter on **every** phone socket in the house (walk room to room; a missed one is a callback), the modem's sync light goes steady.
9. **Wi-Fi survey** (JOB1, Act 4, **new**: place): set the router on a spot, the laptop on the table shows bars by the room; move it until every room has signal.
10. **Cable augmentation** (NET1): when a pillar is full, choose: a new cable (dear, big, a project) or a pair gain unit (cheap, now, limits everyone on it later: D72).
11. **Cut over** (NET1): move customers off a pair gain unit onto new pairs, at night (connect, test each), the unit taken away.
12. **Fusion splice** (Act 4, **new**: cleave and fuse): strip, cleave, set the two fibres in the splicer, hold E as they align, the OTDR trace on the splicer's screen shows the joint's loss; redo a bad one.

## 7. What you have to manage

- **Pairs** in each cable and pillar (fill shown on the strips and on the line plan): run out and nobody new can be connected on that street until you augment (NET1).
- **Ports** in the exchange: line cards (today), modem bank ports, ISDN cards, DSLAM ports; and **backhaul**, shared by everyone on the DSLAM (slow evenings when it's full: with BH1, after launch).
- **Stock**: your cupboard at home and the van's shelves; what's on Sol's shelf this week.
- **What's on each line**: pair gain, coils, bridge taps, multiplexers are cheap fixes now and walls later (D72: old kit scales but ages). The line plan marks them.
- **The house's own kit**: the phones and boxes people buy themselves (often at Warehouse 9) are half your callbacks in Acts 4–5.

## 8. In the world (D51)

The trade magazine on the doormat on the first of each month (held paper: what's new this month); new boxes on Sol's shelf and in his window (with AGE1); the trade catalogue's new edition on your desk each year; spec labels on every box and cable tag; the test set's needle and later its readout; the line plan's marks for coils, pair gain and full pillars; PIP's line for each new word (`GLOSSARY.md`). Nothing on the screen.

## 9. Building it (a week, two lanes)

The calendar is mostly **data**: one content file and a few rules carry 90 items. The code is the six systems below. The honest cost is the script player: the bot must buy, choose and fit like a player, or the Act 5 test fails, so each item teaches it.

| Item | Lane | What | Sessions |
|---|---|---|---|
| **YR1** | gameplay | The world year follows progress; announcements and the Almanac key to it | 1 |
| **CAL1** | gameplay | `content/catalogue.json` (every item: arrives, goes, store, price curve, stock, restock day, lead days, spec, fits); shelves you take from, the counter, the catalogue's order form and the parcel; the doormat magazine | 2 |
| **FIT1** | gameplay | Line readings (derived), specs, the test set's needle; the wrong fit as a slow line or a callback; de-loading a pair | 1–2 |
| **JOB1** | gameplay | Install types as data (`installs.json`: steps from verbs), the first eight of §6; ringer load, extension wiring, the key system, ADSL with filters | 2 |
| **FX1** | gameplay | Fault finding (`AFTER_LAUNCH.md` FX1, pulled forward): the test at the frame, sectionalising, tone and probe; the tools ladder from the calendar | 1–2 |
| **NET1** | gameplay | Pairs fill up; augment or pair gain; cut over; ports by kind | 1–2 |
| **SHOP1** | geometry | Shelves and boxes, the doormat magazine, the catalogue, Dunn's and the Millbrook shops as placeholders, then models (with AGE1) | 2 |

About ten gameplay sessions and two geometry: a week if both lanes run every day; Acts 4–5's content and the Wi-Fi survey and splicer may spill into the week after. The demo (Act 0) gets only 1983's row, so it stays steady for June.

## 10. Questions (`OWNER_QUESTIONS.md`)

- **Q31** (the date): answered by default with rule 1: the world year follows progress. Final when YR1 is built.
- **Q33: the order.** Default: YR1, CAL1, FIT1, JOB1, FX1, NET1 on the gameplay lane, starting now (before the playtest, so you play the new jobs in late December), then IW3, GROW1, EA4 and DC3–DC8 as D77 and D78 set; SHOP1 on the geometry lane alongside AGE1.
