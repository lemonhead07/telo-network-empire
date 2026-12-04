# Depth: what keeps every hour interesting

*Idea session, 2026-12-03. The owner: "research some game theory things to apply to the game as rules … think of ways to make gameplay interesting consistently." Ten rules (D73, proposed), what the game already does for each, and the additions ranked by how much depth a day of work buys. Builds on D72 (grow at the edge of what's modern). Sources at the end. **2026-12-04 (D74):** the late game measured (§5) and the items re-planned around Acts 3–5 (§3).*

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
| R1 | Bookings and the day's cap (two or three jobs); on an install, read the house and do the standard it needs, or skip it (IN1); odd jobs or installs; hand a ticket to Jory or do it | From Act 2 the day is often "sleep until needed"; mid-game choices are thin |
| R2 | `Guidance` "what next"; projects open each other; the frame's chalk outlines | Progress is one long road (`IDEAS.md`): never a choice of which build next |
| R3 | Word of mouth (`BookingRules`), service in nines against NezTel's 99% (`ServiceRules`), long waits go to NezTel; brakes: the Board's lines, faults | No brake grows with the network except faults; money piles up in Acts 3–4 |
| R4 | The frame: extend the plywood, then replace it (SB4); `TECH_TREE.md` rule 10, automation rots; the modem ladder (DP3): a house two steps behind grows restless; storms break old kit and hurried work first (DP5); towns left on dial-up lose lines to NezTel until upgraded (DP6) | |
| R5 | Walkers visit neighbours (`PeopleRules`); a job sheet's stars travel along the customer's ties (IN3, Q25) | Word of mouth is a town total, not person to person |
| R6 | The catalogue unlocks by Almanac page; each modem step comes as a wave, the keen first, then word of mouth (DP3) | The rest of the catalogue's demand is flat |
| R7 | A modem step is dear the day it arrives and cheaper every few weeks (DP3) | Your own prices are fixed |
| R8 | The round recipe; the evening at the Board (EV1); strange jobs; the interest meter measures each act (DP2); storm days, a rush then quiet (DP5) | Acts 4–5 are still mostly idle days between storms (§5) |
| R9 | NezTel at 99%; its customers switch when you're better; three moves you can read and answer (DP4): the pole fee the council votes on, the price cut, the loyalty offer | Nothing after Act 5 (the auction) |
| R10 | Terminations judged by the hand (IN2): loose breaks later, nicked fails the test; latent defects with a kind (IN1): a skipped point is a named person's bad line when the weather or the children find it, a storm finds the weather's (DP5); faults at the door, hurried jumpers; the job sheet (IN3): a skipped clip or screw is their complaint in their words, a callback in time takes it back; a fault is found where it was skimped (HO4) | A business's fault is still a hold at its door |

Measured on 2026-12-04, the gaps are worst in Acts 3–5, where only the build is left: §5.

## 3. Additions, ranked by depth per day of work

*Re-planned 2026-12-04 (D74) after the late game was measured (§5): the depth work goes to Acts 3–5 first, where only the build is left. Items written out in `BUILD_PLAN.md`.*

**Built:**

- **DP1 Who calls whom (R5, R1).** *Built 2026-12-04 (`SYSTEMS.md` → Who calls whom).* Each household rings one to three others most (seeded per lot, with data overrides; the shop, the pub and the gossip ring many). A line is happier when the people it rings are yours too (calls across to NezTel cost them), and word of mouth runs along those ties: a happy customer's people enquire first. So **who you connect first** is a decision, and the notebook's street page shows who rings whom. One session; no save change (derived from the seed). It deepens Acts 0–2 (who you connect first); it doesn't change §5's late game, where towns sign up by themselves.
- **OJ1 Odd jobs to Sol's counter, and DP2 the interest meter (R2, R8).** From Act 3 the "what next" line never sends you to a $20 odd job, the page that opens the next act comes first, and a quiet day says what it waits for (the money for the next build, a crew). DP2 makes §5's measurement part of the script player, so every later item shows what it added. *Built 2026-12-04.*
- **DP3 Old kit, houses (R4, R6, R7).** *Built 2026-12-04 (`SYSTEMS.md` → The modem ladder).* A line's modem climbs a ladder (the first modem, 2400, 14.4k, broadband), each step arriving when its page or project does; its calls come as a wave (the keen first, then word of mouth along DP1's ties), its kit is dear on its first day and cheaper every few weeks, and a house two behind for a month grows restless until an upgrade visit, or goes to NezTel. Broadband pays per house upgraded, not on every line.
- **DP5 Storm days (R8, R4, R10).** *Built 2026-12-04 (`SYSTEMS.md` → Storm days).* A few storms an act from the seed, warned in the morning text and on the radio in the evening, under a grey sky with the gale up. That night every hidden defect surfaces, lines two modems behind lose their modem one in four, and from Act 3 a linked town can go down until you mend it at its site, losing lines to NezTel each day. The morning after lists what's down by importance and you choose the order; Merv the lineman takes house faults at 85%.

**At the 4 Jan fix pass:**

- **DP6 Old towns (R4, R1).** Towns opened by projects are on the ladder too: once two steps behind (when broadband comes), a share of their lines goes to NezTel each week until you upgrade the town with a small optional project at its exchange, which raises its fee. Which town first, and now or after the next build, is the choice. One session.
- **DP4 NezTel answers back (R9).** Three readable moves, each announced by a thing in the world (a NezTel leaflet through the door, a van on your street, a notice in the paper): match your price after four weeks; a "loyalty offer" in the town or street where you're growing fastest; lobby for a council fee on your poles. The player answers with service (nines), price (a price war hurts both) or upgrades (DP3, DP6). One session.

**Next levers, if DP2 still shows long dull stretches after DP6** (shaped in §5): contracts (option A) and the founder's desk (option C).

**After launch:** DP1's ties carrying into mobile (Act 6: calls follow people) and the platform; choices of order (loosen a few project gates so two builds can come in either order, with the script player on several seeds); bargaining for Nez's trunk (Act 2) and the spectrum auction (Act 5's auction house) as real game-theory scenes; ties carrying into mobile (Act 6: calls follow people); NezTel's full strategy ladder.

## 4. How a session uses this

- **Designing** anything new: name the rule it serves (R1–R10) and the one it risks. Check `AGES.md` §6 for who else uses it.
- **Finishing** a gameplay item: run DP2's meter once DP2 exists, and say in the session log if an act got duller.
- **Balancing** (D72): tune the race, not the totals. The question is never "is there enough money" but "is there a good reason to spend it now, and a cost to waiting".

## 5. The late game, measured (2026-12-04, D74)

*The owner asked "how are we currently feeling about the gameplay loop?" A throwaway harness drove the script player's bot (`Bot.Choose`, `Actions.Perform`) on seeds 1983, 7 and 42 and sorted its real seconds by purpose, counting travel and fetching kit toward the job they serve. DP2 builds the same measure into the script player. Ranges are over the three seeds.*

| | Act 0 | Act 1 | Act 2 | Act 3 | Act 4 | Act 5 |
|---|---|---|---|---|---|---|
| Real hours | 1.1–1.4 | 4.7–6.8 | 5.2–8.6 | 4.4–10.8 | 5.8–6.9 | 5.7–6.4 |
| The projects that move the act | 9–16% | 6–10% | 4–8% | 2–6% | 2% | 9% |
| Odd jobs ($15–29) and their trips | 7–13% | 20–23% | 15–22% | 31–69% | 81–83% | 75–78% |
| Days "Quiet day" came up | 0–3 of 12 | 10–18 of 53–72 | 6–18 of 46–79 | 16–24 of 47–96 | 60–76 of 97–98 | 59–64 of 88–91 |
| Longest stretch with nothing new | 11–22 min | 38–61 min | 70–166 min | 74–264 min | 104–129 min | 73–95 min |

32.1–35.0 hours in all (D42's goal is 20–30).

1. **From Act 3 only the build is left.** A town signs itself up over three weeks once its project is built (`ProjectRules.Day`), so there is nothing to sell; nothing in a town breaks, so nothing to keep; no build waits on a choice, so nothing to decide. Each project is a few holds, then a wait: Acts 3–4 wait for the month's money (seed 1983 bought each build on the 1st: 1 Jul, 1 Aug, 1 Sep, 1 Oct), Act 5 for its crews (5–10 days a project, thirteen in a row).
2. **The "what next" line fills the wait with odd jobs** (`Guidance.Next` falls back to `BestJob` in every act) while the company takes $5,000–43,000 a month, and it ranks a $20 odd job above recalling the page that opens the next act. The bot follows it; so would a player.
3. **Without the odd jobs the late game is nearly empty.** With them gone from Act 3 and the recall shown instead, the run is 18.1–22.7 h (22.7 on the test's seed), Act 4 0.2–0.6 h (126–130 of its 131 days with nothing to do) and Act 5 1.0–1.6 h; the money bands still hold on the test's seed. Whatever replaces them must bring about 4–6 hours of real work to Acts 3–5, and never padding.
4. **The calendar barely moves.** All of early access runs from January 1983 to February 1984 for the bot (April 1984 without odd jobs). Anything counted in calendar years would hardly show before Act 6: DP3 as first written (waves by year, `primeUntil`, prices by year) is re-keyed to the day each step arrives in your world.
5. **Smaller:** trips home to play the answering machine take 0.2–1.5 h an act in Acts 1–3 (the most in seed 1983's Act 3); billing, support and repair have work stages in `work.json` that no rule reads (only `install` is); far towns have no odd jobs or orders, so trips home from them are long.

**Three ways to fill it, put to the owner:**

- **A. Contracts first.** Odd jobs to Sol's from Act 3; banks, colleges and businesses offer jobs the size of the act, two at a time (a lump sum and a monthly fee, so work brings the next build sooner); pay to hurry a crew's wait (a latent defect risk); messages that reach you away from home. Pulls the money lever hardest; adds no upkeep.
- **B. Keep it running first (chosen, D74).** Kit gets old when its successor arrives; houses and towns on old kit want upgrades that pay; storm days break old kit and hurried work, and you choose the order of repairs; odd jobs to Sol's. Gives the late game keep and sell work; the payday wait stays the act's clock, with upgrades as its lever.
- **C. The founder's desk.** Decisions: two builds open at once, a bank loan to build now, tenders against NezTel, NezTel's moves. Truest to "the job changes as you play", and the most new design.

B became OJ1, DP3 (re-keyed), DP5 (forward), DP6 and PT1. A and C wait in `IDEAS.md` → Shaped as the next levers.

**After OJ1 (2026-12-04, DP2's meter, seeds 1983, 7, 42):** 17.4 / 15.2 / 15.6 h. Act 3 2.8–6.9 h (orders now about half of it, repairs 5–10%), Act 4 0.3–0.4 h with 117–148 of its 123–157 days idle (under a minute of work), Act 5 0.8–1.0 h with 80–105 idle days. The gap to fill is about 4–6 h, mostly in Acts 4–5, as point 3 said. The script player prints this table every run (`INTEREST` lines; `TELO_SEEDS` for more seeds).

**After DP3 (2026-12-04, the same seeds):** 21.3 / 19.4 / 19.3 h. Act 4 2.0–2.5 h, 57–59% of it upgrade visits (was 0.3–0.4 h); Act 3 2.1–4.4 h; Act 5 0.8–1.0 h, unchanged. Idle days are still most of the late acts (Act 4 86–90 of 123–128, Act 5 66–93 of 86–112), and Act 5 has nothing to upgrade yet: DP5's storms and DP6's old towns are for those.

**After DP5 (2026-12-04, the same seeds):** 23.7 / 24.0 / 20.7 h. Repairs are 3% of Act 1, 3–6% of Act 2, 8–13% of Act 3, 12–13% of Act 4 and 22–30% of Act 5; Act 5 is 1.1–1.2 h (was 0.8–1.0). Two to five storms an act; from Act 3 they cut off Millbrook, the Farland coast, Easthaven and Farland city in turn, and the bot mends each the morning it goes down. Act 4 starts with $5,410 / $1,949 / $5,385. Most days of Acts 4–5 are still idle between storms: DP6 next.

**After DP6 (2026-12-04, the same seeds):** 23.8 / 24.1 / 20.8 h. The bot upgrades the Farland coast and Millbrook in Act 4 (7% of its 2.6–3.1 h); Act 4 is otherwise unchanged, 96–103 idle days of 145–148. The upgrades are a choice, not a filler: the idle days are for DP4 and the next levers.

**After DP4 (2026-12-04, the same seeds):** 23.9 / 24.1 / 20.9 h. The moves are choices, not hours: the vote is won by service already given, the cut is a yes or no in the notebook, the loyalty man finds nobody on a perfect player's street. Act 4–5 idle days are unchanged; contracts (A) and the founder's desk (C) are the next levers if the playtest finds them dull.

**After IN1 (2026-12-04, the same seeds):** 22.8 / 23.2 / 22.1 h. The standard adds a few minutes to the houses that need it and none to the rest; the bot does what each house needs and the spare pair. Act 4–5 idle days unchanged.

**After IN2 (2026-12-04, the same seeds):** 22.0 / 23.8 / 20.6 h. The bot aims at the seat with a person's hand (±60‰): rested it always seats, tired it misses now and then, as the old dice did. A year into Act 6 the test seed has $298.5k: the cap is close.

**After IN3 (2026-12-04, the same seeds):** 22.4 / 23.7 / 21.9 h. Callbacks add a few door holds; seeds 7 and 42 reach Act 4 sooner, below the $1,500 band ($846, $537). A year into Act 6 the test seed has $298.8k.

**After HO4 (2026-12-04, the same seeds):** 21.8 / 23.5 / 21.9 h. A repair is 22–48 minutes by the part at fault (it was a flat 45). A year into Act 6 the test seed has $298.9k.

## Sources

- Sid Meier, "Interesting Decisions", GDC 2012: [GDC Vault](https://gdcvault.com/play/1015756/Interesting); [Game Developer write-up](https://gamedeveloper.com/design/gdc-2012-sid-meier-on-how-to-see-games-as-sets-of-interesting-decisions).
- Feedback loops and snowballing: [Chemeketa reader, feedback loops](https://computerscience.chemeketa.edu/cis125greader/MechanicsDynamics/FeedbackLoops.html); [the snowball effect](https://code.tutsplus.com/the-snowball-effect-and-how-to-avoid-it-in-game-design--cms-21892a); [how to tune a simulation game](https://gamedeveloper.com/design/how-to-tune-a-simulation-game) (1849's growing sinks).
- Network effects and Vail: [Richmond Fed, "Network effect"](https://www.richmondfed.org/publications/research/econ_focus/2018/q2/jargon_alert); [Wikipedia, Network effect](https://en.wikipedia.org/wiki/Network_effect).
- Diffusion: [Bass diffusion model](https://en.wikipedia.org/wiki/Bass_diffusion_model); [Bass model technical note](https://faculty.washington.edu/sundar/NPM/BASS-Forecasting%20Model/Bass%20Model%20Technical%20Note.pdf).
- Learning curves: [Our World in Data, learning curves](https://ourworldindata.org/learning-curve); [IEEE Spectrum, Wright's law](https://spectrum.ieee.org/wrights-law-edges-out-moores-law-in-predicting-technology-development).
- Disruption: [Disruptive innovation](https://en.wikipedia.org/wiki/Disruptive_innovation); [MIT Sloan, how useful is the theory](https://sloanreview.mit.edu/?p=38247).
