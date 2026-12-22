# Strange jobs: side quests with weird stories

*Idea session, 2026-12-01 (D69). The owner: "ideas… so we have some variety as well as tasks for early access content… move away from just lines, there should be side quests that are proper quests for weird jobs with weird stories. It would be awesome for it to teach some network knowledge every now and then." Every name, story and number here is Claude's first draft: change freely. Open questions Q15–Q16.*

*Built (QU1, 2026-12-01): the system and jobs 1 and 2. How it works and where the code is: `SYSTEMS.md` → "Strange jobs (QU1)". Jobs 3–9 are QU2.*

## 1. What a strange job is

A **strange job** is a proper side quest, small enough to finish in an evening:

- **A named person with a strange problem.** A phone rings at 3 am with nobody there; a bird eats the cable; a radio whistles at seven every night.
- **You investigate with the verbs you already have** (carry, run, connect, test, climb, hand over, wait: HO2's `World/Verbs/`). Most strange jobs need no new minigame: the trick is in where the steps send you and what the test reads.
- **A twist, and sometimes a choice** that changes how it ends. No choice is wrong; each costs time, money or goodwill differently (failure never costs progress).
- **An ending that stays in the world.** Something changes for good: a new customer, a moved cable, a person who now rings you when something's off. You also get a **keepsake** for the shelf in your room.
- **A field note.** The last thing you do is write it up. A page in the notebook, in your hand, says in three or four plain lines what really happened, using the trade's words (`GLOSSARY.md`). That is the teaching: earned by doing it, and said once.

**Strange jobs are where a new kind of play first appears.** Each one shows off one of the network's other jobs (`JOB_CHAINS.md` §2): finding a fault by distance, the busy hour, line of sight, keeping the records. The kinds players enjoy become systems in the free updates (FX1, BH1, RC1 in `AFTER_LAUNCH.md`). The game gets variety for March without building five systems first.

## 2. Rules

1. **Optional.** A strange job never gates an act, a project or a page. The script player ignores them, so the pace test doesn't move.
2. **Delivered by a thing in the world** (D51): a message on the answering machine, a letter, a person at the door or in the street, a note under the van's wiper, a post on the Board. No quest log on screen. The notebook has a **Strange jobs** page (paper read in your hands) listing what's open and where. PIP's phone's top line says what a thing is when you look at it, as it already does.
3. **Two to four parts**, each at a real place (a lot, or a site with east/south offsets), each part a few steps in the same shape as a project's steps (`kind`, step text, minutes, needs).
4. **At most one new prop** each, besides the keepsake, shipped as a labelled box first.
5. **The Last Mile is named people.** Use the residents in `lots.json`. Warm and wry; cynical about institutions (NezTel), never about the people.
6. **Crime stays abstract**, and nothing teaches how to get into or cheat a phone system.
7. **Two per act at most in early access**, and at least two in Act 0 so the demo has them.

## 3. How it's built

- **Content:** `game/content/quests.json`. Each quest has an `id`, an `act`, a `giver` (lot id), `opens` (conditions, as projects' `requires`: an act, a built project, a day), a `delivery` (machine, letter, door, van, board) and `parts`. Each part has a place, a `story` line, `steps` (the project step shape), and optionally a `choice` with two options (E and R; QU2 cut each three-way choice below to its two liveliest), each with its outcome. Each quest also has an `ending` with `text`, a `keepsake` prop id, a `fieldNote`, and a `reward` (cash, goodwill, customers, a person who now helps). `ContentDb.Validate()` checks the ids, places, step kinds and props.
- **Sim:** `src/Telo.Sim/Town/QuestRules.cs`, pure and seeded. It offers a job when its conditions hold, on a seeded day, one at a time. It advances parts and records the choice. A quest can plant a **scripted fault** (an existing `Fault` with a `questId`) so the problem is really in the network. `GameState.Quests` (id → part, choice, done) is saved; saves go up a version with a migration.
- **Game:** parts reuse the project site machinery (HO2's verb sites and work points) and the odd-job rug for indoor parts. The keepsake shelf goes in your room (ROOM1 leaves it room). The notebook gains its page.
- **Checks:** one test (a quest's choice changes its ending; a save mid-quest loads back to the same part); `--shots=quests` photographs each part's site; `--autoplay` is untouched (the bot doesn't take strange jobs).

## 4. The nine for early access

| # | Strange job | Act | Who | The network job it shows off | Keepsake |
|---|---|---|---|---|---|
| 1 | The Ghost of Church Lane | 0 | Mrs. Feeney, Father Roe | Fix: a wet joint | the old joint in a jam jar |
| 2 | Two Longs and a Short | 0 | Gus Pike and Hilde Moss | Connect: A and B legs, party lines | NezTel's old party-line bell |
| 3 | Gerald | 1 | The Drover's Arms, Kettle Cross | Build: protecting aerial cable | a yellow crest feather |
| 4 | Dial-a-Story | 1 | Miss Penhaligon, Wrenfold Primary | Carry: the busy hour | a child's drawing of the switchboard |
| 5 | The Man with the Logbook | 2 | Marek Thorne, Main Street | Fix: interference and earthing | a page of the logbook |
| 6 | The Tree in the Way | 2 | Ma Pruitt, Highmoor | Build: line of sight | a slice of the branch |
| 7 | The Bite | 3 | Brine & Sons, Farland | Fix: distance to a fault, with light | a tooth stuck in a cable sheath |
| 8 | The Coils of 1961 | 4 | The Garroways, Highmoor | Keep track: what the records forgot | the 1961 crew's thermos |
| 9 | The Box Nobody Owns | 5 | Tobi Okafor and the gamers | Keep track: knowing what you run | the box's brass name plate |

### 1. The Ghost of Church Lane (Act 0, once Mrs. Feeney's line is live)

*A message on the machine:* Mrs. Feeney's phone rings in the night whenever it rains, and nobody's there. Church Lane has decided it's her late husband Con, who never trusted the phone. Father Roe has offered to bless it.
- **Listen:** in her kitchen she hands you the list she has kept of every night it rang, and Con's opinion of each. Every one was a wet night. *(The game has no weather yet: hearing it ring on a rainy night yourself waits for weather, after launch.)*
- **Test:** the insulation tester across her pair at the main socket reads low. Something is wet.
- **Follow the lead-in** back to the terminal by the churchyard: the old joint NezTel left in 1977 is full of water, and a frog.
- **Choice:** let Father Roe bless the phone first (a night lost, he's delighted, and the lane's goodwill rises), or don't.
- **Re-make the joint** in a sealed sleeve, and test again: dry.
- *Field note:* "Old paper-insulated cable hates water. Wet, the A and B legs leak into each other, and now and then the exchange's ringing finds a way through: a bell that rings by itself. Dry cable reads very high on the insulation tester; this read low."

### 2. Two Longs and a Short (Act 0, from `Free`)

*At the door (from `Free`, while both are still NezTel's; if either is already yours, Eamon Reyes and Rosa Vasquez across the street have the same trouble):* Gus Pike and Hilde Moss share one of NezTel's party lines, each with their own ring: two longs and a short for Gus, one long for Hilde. Lately both bells ring for every call, they keep answering each other's, and they're no longer speaking. Gus says it's the cheapest phone in town and he's keeping it. This grows out of today's "Settle a party-line dispute" odd job.
- **Test** at both houses with the test set. Both bells are wired to the same leg.
- **Open Hilde's bell box** on the rug (the odd-job bench: open up, trace, fix, test, hand back): NezTel's man wired both bells from the A leg to earth. A party line rings one bell on each leg; that is how each house gets only its own calls. **Connect** Hilde's bell to the B leg; test: each house now rings only for itself.
- **Twist:** with the line fixed they can hear each other pick up again, and within the week both ask you for lines of their own (two new customers).
- *Field note:* "A party line is one pair shared by several houses. Each house gets its own ring, and on two-party lines its own leg. Wire both bells to one leg and everyone rings for everyone."

### 3. Gerald (Act 1, after the Kettle Cross poles)

*A letter, unsigned, with a drawing of a bird:* every few weeks Kettle Cross's lines die at the same pole. The sheath is chewed through. The culprit is a white cockatoo with a yellow crest called Gerald, the Drover's Arms' unofficial mascot. The publican won't have him harmed, and neither will the village.
- **Climb** the pole and **join** the chewed pair.
- **Choice of fix:** a steel guard on the cable ($, sure); move that stretch underground (a short trench, a day's work, surest); or hang an old offcut of cable on the pub's sign for Gerald to chew instead (free, and right about four times in five: a latent defect if it isn't).
- *Field note:* "Aerial cable lives outside with everything else. Birds chew the sheath, water gets in, the pair goes noisy and then dead. Guard it, bury it, or give the bird something better to do."

### 4. Dial-a-Story (Act 1, after the Wrenfold reading room)

*At the door of the school:* Miss Penhaligon wants a number children can ring at bedtime to hear a story. You fit an answering machine to a spare line on the board, and she records one a week.
- **Connect** the machine to a spare port; **test** it from a phone box.
- **Twist:** it's a hit. At seven every evening half of Wrenfold rings it at once, and grown-ups trying to ring the doctor hear the engaged tone. EV1's lamps show it: the busy hour.
- **Choice:** buy another line card just for stories; ration it (stories at 6:30 only, Miss Penhaligon is unimpressed); or let it ring engaged (complaints).
- *Field note:* "A network is built for its busiest hour, not its average. Thirty people ringing at seven need more lines than three hundred spread across the day. Count the busy hour, then decide."

### 5. The Man with the Logbook (Act 2, after the modem bank)

*A letter, typed, with a carbon copy:* Marek Thorne, amateur radio enthusiast, has logged a whistle on his radio every night from seven until midnight, ever since your modem bank arrived. He has six weeks of entries, with times.
- **Listen** at his set at seven: there it is.
- **Walk** with the test set's radio held up: louder by 1 Main Street. The modem bank runs with its case off (the shortcut from `TECH_TREE.md` B2).
- **Fasten** the case back on, fit ferrite rings to the cables, and **connect** an earth to the rack.
- **Twist:** Marek is delighted and won't stop. From now on he rings you the moment anything on the air sounds wrong. Your first monitoring system is a man with a logbook (it ties to Sight › Monitoring).
- *Field note:* "Electronics leak radio noise. A metal case, ferrite rings and a good earth keep it in. Someone listening carefully is the oldest monitoring there is."

### 6. The Tree in the Way (Act 2, after the microwave hop)

*Nobody tells you. The Board goes slow every spring afternoon and nobody knows why.*
- **Test** the hop at both ends: the signal sags from about two until dusk.
- **Climb** the mast and check the aim: perfect.
- **Walk** the path between the dishes with binoculars: Ma Pruitt's gum tree has grown into the beam, and in spring its new leaves sway into it in the afternoon breeze.
- **Choice:** pay Ma Pruitt to lop it (she wants a free line for life instead); raise the dish three metres (climb, fasten, $); or do nothing (slow afternoons, every spring).
- *Field note:* "Line of sight isn't a line. A radio beam needs a fat, cigar-shaped space clear between the dishes, widest in the middle. Trees grow into it, and leaves are wet."

### 7. The Bite (Act 3, after the ocean cable)

*The fish merchants at Brine & Sons swear a shark has been at your cable. Farland's traffic flickers.*
- **Test** from the landing station with the OTDR: a pulse of light goes out, and an echo comes back early, from 3.2 km out.
- **Go out** on Brine & Sons' boat to the spot (a wait you can see, at sea) and mark it with a buoy.
- **Wait** for the cable ship (a date on the signboard), then **splice** in the repair at the beach.
- *Field note:* "Light down a fibre bounces back from a break. Time the echo and you know how far out the damage is, to a few metres. Sharks do bite cables; new ones get a tougher jacket."

### 8. The Coils of 1961 (Act 4, after broadband in the exchange)

*At the door:* the Garroways' farm can't get broadband though their neighbours can, and the records say their line is fine.
- **Test** from the exchange: the line looks far too long for its length.
- **Walk** the hill road lifting pit lids. In three pits there are old cast-iron **loading coils**, put in by NezTel in 1961 and never written down.
- **Remove** each coil (a rare verb) and **test** at every distance.
- **Twist:** the third pit holds the 1961 crew's tin: a thermos, a newspaper, and a note about the job. *The handwriting is yours.* Nothing explains it (it ties to D35; owner question Q16).
- *Field note:* "Loading coils made long phone lines sound clearer and block everything faster than a voice. If the records don't say they're there, only walking the route will find them."

### 9. The Box Nobody Owns (Act 5, during migration night)

*Clearing the cold store:* behind the servers is a small beige box labelled DO NOT TURN OFF, T.O. It has been running since 1987. It's Tobi Okafor's old text adventure, and forty people still play it every night: Iggy Novak, Riya Kapoor, Dev Rattan, Sunny Okafor-Bell, Tamsin Wey.
- **Find** whose it is (the label, the Board's mail, a word with Tobi).
- **Choice:** switch it off (power saved; the gamers' goodwill drops); or **carry** it to the hall, give it a slot, a label and two power leads, and **connect** it like any customer.
- *Field note:* "Every network has a box nobody remembers and somebody depends on. Know what you run: label it, write it down, and ask before you pull the plug."

## 5. Added in QU3 & remaining ideas (shaped, not ready)

**Shipped in QU3 (2026-12-21, `quests.json` + `tools/models/qu3.py`):**
- **10. The Humming Line (Act 1, Hollow Farm — Ruth Adeyemi):** an electric paddock fence induces a tick-and-hum every 1.25 s on an untwisted drop wire. Choice: twisted pair high on the arm (`$18`) or double-staked earth & separation (free). Models: `site.electric-fence`, `keep.fence-insulator`.
- **11. Bees in the Pillar (Act 4, Eastgate High Street — Post Office & Rev. Ojo):** a bee colony packs the street pillar's lower louver vent, pushing cabinet temps to 54°C on sunny afternoons. Choice: wait for Rev. Ojo to rehome the swarm tomorrow (+100 village goodwill) or clear & bolt brass bee-mesh (`$25`). Models: `site.bee-pillar`, `keep.honey-jar`.

**Shipped in QU4 / RICH2 (2026-12-21, `quests.json` + `tools/models/rich2.py`):**
- **12. The Speaking Clock (Act 2, Town Hall square — Dot Brennan):** drifting oxide tape loop on the Borough Speaking Clock console. Choice: record Dot's warm voice (`local`, `$80`, `+100` goodwill) or county quartz module (`sponsor`, `$115`, `+60` goodwill). Models: `site.speaking-clock`, `keep.brass-bell`.
- **13. The Twins on One Pair (Act 3, Kettle Cross — The Achterbergs):** knotted DIY splitter inside the lane pair-gain cabinet. Choice: dedicated twin conduit drop (`fresh`, `$120`, `+90` goodwill) or priority relay (`relay`, `$85`, `+65` goodwill). Models: `site.pair-feud-box`, `keep.split-plug`.

**Shipped in QU5 / RICH3 (2026-12-21, `quests.json` + `tools/models/rich3.py` — ALL 17/17 COMPLETE!):**
- **14. The Wedding Line (Act 3, Farland — The Kerrisons):** temporary chapel porch drop for a mainland grandmother. Choices: dedicated twin drop (`$110`) or porch coupler (`$75`). Models: `site.wedding-chapel`, `keep.wedding-ribbon`.
- **15. Election Night (Act 3, Wrenfold — Wrenfold Primary School):** parish count room jammed on one rotary phone. Choices: 3 press drops (`$125`) or hunt-group relay (`$85`). Models: `site.election-desk`, `keep.rosette`.
- **16. The Far Station (Act 4, Highmoor — Albert Nyquist):** solar bush radio concentrator misaligned past the copper limit. Choices: new Yagi & cell (`$150`) or clean & re-aim (`$95`). Models: `site.bush-radio`, `keep.solar-cell`.
- **17. The Lighthouse (Act 4, Farland Coast — Harbourmaster):** salt-cracked tidal cable at the granite cleat. Choices: armoured sleeve & shackles (`$165`) or double pitch-tape seal (`$110`). Models: `site.tide-cable`, `keep.brass-shackle`.
