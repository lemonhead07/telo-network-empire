# Depth: what keeps every hour interesting

*Idea session, 2026-12-03. The owner: "research some game theory things to apply to the game as rules … think of ways to make gameplay interesting consistently." Ten rules (D73, proposed), what the game already does for each, and the additions ranked by how much depth a day of work buys. Builds on D72 (grow at the edge of what's modern). Sources at the end.*

## 1. The ten rules

Every design and dev session checks new work against these. Each says what it is, where it comes from, and how we'd see it broken.

| # | Rule | From | Broken when |
|---|---|---|---|
| R1 | **Every day has a real choice.** A trade-off with no single right answer: today or later, money or goodwill, this street or that one, do it yourself or hand it over. | Sid Meier's "a game is a series of interesting decisions" (GDC 2012): trade-offs, short against long term. | A day where only one thing makes sense, or where the choice doesn't matter. |
| R2 | **One bottleneck you can see, and it moves.** The "what next" line names it; fixing it makes the next one (the non-negotiable "every improvement creates a new problem"). | Theory of constraints; factory games. | Two things block you at once and neither is visible, or nothing does. |
| R3 | **Every snowball has a brake, and every brake has a lever.** Growth feeds growth (word of mouth, money); faults, upkeep, the Board's lines and what people expect slow it; each brake is undone by something the player chooses (hire, automate, upgrade). No rubber-banding: never help a player who didn't earn it. | Positive and negative feedback loops in game design; tycoon tuning (sinks that grow with you). | Cash piles up with nothing to spend it on (Acts 3–4, D41), or a brake with nothing to do about it. |
| R4 | **Old kit scales but ages** (D72). Building big on what you know is cheap now and dear later: it costs more to keep, fails more and loses customers to newer service. | The innovator's dilemma (the incumbent's sustaining trap); the Red Queen: running to stand still. | Upgrading is never worth it, or always worth it the day it opens. |
| R5 | **The network is worth more than its lines.** People call people. Who is connected matters, not only how many: the shop, the pub and the gossip bring their friends. | Vail's 1908 argument that a phone's worth is its connections (network effects); Metcalfe. | Every household is the same to connect, wherever it is in the town's web. |
| R6 | **Demand comes in waves.** Each product has an S-curve: a few early buyers (ads), then word of mouth, then everyone who wants one has one. Catch the wave or miss it; the next technology's wave starts as this one fills. | The Bass diffusion model: p (innovation, ads) and q (imitation, word of mouth). | Enquiries arrive at the same rate from 1983 to 2013. |
| R7 | **New kit is dear, then cheap.** Prices fall with each year the world builds it. Upgrading early costs money; late costs customers (R4). The skill is the timing. | Wright's law (cost falls a fixed share per doubling of output; we use the date, which is deterministic). | Kit costs the same in its first and tenth year. |
| R8 | **Rhythm at every scale.** A verb in seconds, a job in minutes, a project in half an hour, an act in hours: each has a start, a tension and a payoff, with something new about every ten minutes (the round recipe). Tension, then release: a busy evening, then a quiet morning; a storm, then repairs. | Pacing and flow (challenge rising with skill); the round recipe (`AGES.md` §1). | Twenty minutes with nothing new, or nothing ever quiet. |
| R9 | **Rivals answer back, readably.** NezTel plays simple strategies the player can learn and outplay: it matches a price cut after a while (tit for tat), it fights for your best street, it lobbies. A price war hurts both (a prisoner's dilemma). Later: bargaining for Nez's trunk (Act 2, a hold-up), the spectrum auction (Act 5, the winner's curse). | Game theory proper: repeated games, bargaining, auctions. | NezTel never does anything; or does things the player can't read. |
| R10 | **Choices show later, as people.** A shortcut today is a named person's bad line next month (latent defects, D6). Nothing resets; it costs time, money or goodwill. | Already a non-negotiable. | A mistake shows as a number, or never shows. |

Under all ten: **autonomy, competence, relatedness** (self-determination theory). Choices of what to do next (R1, and the tech-tree track for the order of builds); clear feedback and the player always fastest (the hand-off ladder); the Last Mile as named people (R5, R10).

## 2. What the game does already

| Rule | Built | Gap |
|---|---|---|
| R1 | Bookings and the day's cap (two or three jobs); R to hurry (a latent defect); odd jobs or installs; hand a ticket to Jory or do it | From Act 2 the day is often "sleep until needed"; mid-game choices are thin |
| R2 | `Guidance` "what next"; projects open each other; the frame's chalk outlines | Progress is one long road (`IDEAS.md`): never a choice of which build next |
| R3 | Word of mouth (`BookingRules`), service in nines against NezTel's 99% (`ServiceRules`), long waits go to NezTel; brakes: the Board's lines, faults | No brake grows with the network except faults; money piles up in Acts 3–4 |
| R4 | The frame: extend the plywood, then replace it (SB4); `TECH_TREE.md` rule 10, automation rots | Nothing ages: a 1983 modem is as good in 1995 |
| R5 | Walkers visit neighbours (`PeopleRules`) | Word of mouth is a town total, not person to person |
| R6 | The catalogue unlocks by Almanac page | Demand per product is flat |
| R7 | — | Fixed prices |
| R8 | The round recipe; the evening at the Board (EV1); strange jobs | Nothing measures the dull stretches |
| R9 | NezTel at 99%; its customers switch when you're better | NezTel never acts |
| R10 | Latent defects, faults at the door, hurried jumpers | — |

## 3. Additions, ranked by depth per day of work

**Before the playtest (28 Dec), in the gameplay lane's freed weeks** (SB2 and SB3 finished early). Written out in `BUILD_PLAN.md`:

- **DP1 Who calls whom (R5, R1).** *Built 2026-12-04 (`SYSTEMS.md` → Who calls whom).* Each household rings one to three others most (seeded per lot, with data overrides; the shop, the pub and the gossip ring many). A line is happier when the people it rings are yours too (calls across to NezTel cost them), and word of mouth runs along those ties: a happy customer's people enquire first. So **who you connect first** is a decision, and the notebook's street page shows who rings whom. One session; no save change (derived from the seed).
- **DP2 The interest meter (R1, R8).** The script player reports, per act: real choices a day (two or more sensible actions), the longest stretch without something new (a place, verb, person, problem or product), and flags any stretch over 15 minutes. It gives "consistently interesting" a number every session can check. Half a session.
- **DP3 Waves and wear (R4, R6, R7: D72's engine).** Each product gets a wave in `products.json` (when it starts, how fast ads and word of mouth spread it, where it fills), a year it's "modern" until, and a price that falls by year. Customers on a product past its prime grow restless (satisfaction slips; NezTel's newer offer tempts them) until you upgrade them (a visit: a new modem, a new socket); kit past its prime faults more. The economy is checked by the script player on several seeds (Q14). One to two sessions. If the cash bands (D41) won't hold, ship the waves (demand only) and leave the wear for after the playtest.

**After the playtest, placed at the 4 Jan fix pass** (shaped here, not ready yet):

- **DP4 NezTel answers back (R9).** Three readable moves, each announced by a thing in the world (a NezTel leaflet through the door, a van on your street, a notice in the paper): match your price after four weeks; a "loyalty offer" in the street where you're growing fastest; lobby for a council fee on your poles. The player answers with service (nines), price (a price war hurts both), or by making ties (DP1) that NezTel can't break. One session.
- **DP5 Storm days (R8, R4).** A few storms a year from the seed, announced the evening before (the radio, the sky). Old kit and bodged joints fail first; the morning after is a rush of faults by importance (the surgery, the shop, the farm), then quiet. Tension and release, and the payoff for careful work. One session; reuses faults and the weather the sky already draws.
- **Choices of order (R2, autonomy):** loosen a few project gates so two builds can come in either order (`IDEAS.md`, "Progress is one long road"), with the script player on several seeds. Half a session.

**After launch:** bargaining for Nez's trunk (Act 2) and the spectrum auction (Act 5's auction house) as real game-theory scenes; DP1's ties carrying into mobile (Act 6: calls follow people) and the platform; NezTel's full strategy ladder.

## 4. How a session uses this

- **Designing** anything new: name the rule it serves (R1–R10) and the one it risks. Check `AGES.md` §6 for who else uses it.
- **Finishing** a gameplay item: run DP2's meter once DP2 exists, and say in the session log if an act got duller.
- **Balancing** (D72): tune the race, not the totals. The question is never "is there enough money" but "is there a good reason to spend it now, and a cost to waiting".

## Sources

- Sid Meier, "Interesting Decisions", GDC 2012: [GDC Vault](https://gdcvault.com/play/1015756/Interesting); [Game Developer write-up](https://gamedeveloper.com/design/gdc-2012-sid-meier-on-how-to-see-games-as-sets-of-interesting-decisions).
- Feedback loops and snowballing: [Chemeketa reader, feedback loops](https://computerscience.chemeketa.edu/cis125greader/MechanicsDynamics/FeedbackLoops.html); [the snowball effect](https://code.tutsplus.com/the-snowball-effect-and-how-to-avoid-it-in-game-design--cms-21892a); [how to tune a simulation game](https://gamedeveloper.com/design/how-to-tune-a-simulation-game) (1849's growing sinks).
- Network effects and Vail: [Richmond Fed, "Network effect"](https://www.richmondfed.org/publications/research/econ_focus/2018/q2/jargon_alert); [Wikipedia, Network effect](https://en.wikipedia.org/wiki/Network_effect).
- Diffusion: [Bass diffusion model](https://en.wikipedia.org/wiki/Bass_diffusion_model); [Bass model technical note](https://faculty.washington.edu/sundar/NPM/BASS-Forecasting%20Model/Bass%20Model%20Technical%20Note.pdf).
- Learning curves: [Our World in Data, learning curves](https://ourworldindata.org/learning-curve); [IEEE Spectrum, Wright's law](https://spectrum.ieee.org/wrights-law-edges-out-moores-law-in-predicting-technology-development).
- Disruption: [Disruptive innovation](https://en.wikipedia.org/wiki/Disruptive_innovation); [MIT Sloan, how useful is the theory](https://sloanreview.mit.edu/?p=38247).
