# The trade's words (Australian)

*Idea session, 2026-12-01 (D68). The owner wants the jobs to sound real, and chose Australian trade words. Use these in step names, PIP's tips, job sheets, field notes and the line plan. The plain meaning is what the player is told **once**, the first time a word turns up (a PIP tip or the job sheet), like an apprentice on their first day. After that the word stands alone.*

**Rules:**
- **The real word, explained once.** No lectures: one plain line, then the word does the work.
- **Australian first.** Where Australia and Britain differ, use the Australian word (pillar, pit, lead-in, easement, conduit). Leave out American words (tip and ring, 66 block, butt set).
- **No brand names, and no real companies.** Use what the tool *is*: "the punch-down tool", not a brand; "the insulation tester", not a brand. The national phone company is NezTel (D36).
- **Honest trade only.** Realism is for building, testing and fixing. Nothing explains how to get into, eavesdrop on or cheat a phone system (`CLAUDE.md` tone rules).
- New words go in this table with their first act and the job they belong to (`JOB_CHAINS.md` §2).

## The exchange (your room, then the depot, then Halden)

| Word | Plain meaning | Act | Job |
|---|---|---|---|
| exchange | The building where every line in an area ends. Yours starts as one rented room. | 0 | Connect |
| MDF (main distribution frame), "the frame" | The rack where the street's cables land on one side and the exchange's ports on the other. | 0 | Connect |
| jumper | A short wire on the frame joining a street pair to an exchange port. Each customer's line is one jumper. | 0 | Connect |
| punch-down tool | Pushes a wire into a terminal and trims it in one go. | 0 | Connect |
| port | One customer's connection on the exchange side. | 0 | Connect |
| hunt group | Several lines on one number: a busy line rolls on to the next free one. | 1 | Carry |
| line card | The plug-in board that gives the exchange more lines. | 0 | Carry |
| trunk | A line between exchanges, not to a customer. | 1 | Build |
| STD, ISD | Long-distance and overseas calls you dial yourself. They cost more. | 1 | Charge |
| operator | The person who puts calls through by hand. Often you. | 0 | Carry |

## Out in the street (the customer access network)

| Word | Plain meaning | Act | Job |
|---|---|---|---|
| pair | Two copper wires, twisted together: one phone line. | 0 | all |
| A and B legs | The two wires of a pair. Swap them and some phones won't ring. | 0 | Connect, Fix |
| main cable, M pair | The big cable from the exchange out to a pillar, and one pair in it. | 1 | Build |
| pillar | The green street box where main pairs are joined to the pairs going out to houses. | 1 | Build |
| distribution cable, O pair | The cable from the pillar out along the streets, and one pair in it. | 1 | Build |
| pit | A concrete box in the ground with a lid, where underground cables are joined. | 1 | Build |
| terminal (on the pole) | Where a house's lead-in is joined to the street's cable. | 0 | Connect |
| aerial cable | Cable strung from pole to pole. | 0 | Build |
| lead-in | The cable from the street to one house. | 0 | Connect |
| main socket | The first socket inside the house: where your network ends and theirs begins. | 0 | Connect |
| drip loop | A dip left in the lead-in below the box, so rain runs off the bottom of the loop and not into the box. (PIP: "w.drip") | 1 | Connect |
| wall plug | A plastic sleeve in a drilled hole, so a screw holds in soft render or brick. (PIP: "w.plug") | 1 | Connect |
| spare pair | The second pair in the lead-in, wired at the box for the day they want an extension. (PIP: "w.sparepair") | 1 | Connect |
| termination | Where a wire is screwed down under its terminal (in the junction box, behind the socket). Let go as the screw seats: early is loose, late nicks the wire. (PIP: "termination") | 0 | Connect |
| job sheet | What was done at the house, signed by the customer: from the end of the first hour, one to five stars and a line, judged only on what they can see. Goes on the spike on your desk. (PIP: "w.jobsheet") | 0 | Connect |
| callback | Going back to put right what a job sheet complained of, before it turns into a fault: the defect goes, a star comes back. (PIP: "w.callback") | 1 | Connect |
| joint, jointer | Where cables are spliced together, and the person who does it. | 1 | Build |
| conduit, rodding, draw rope | The pipe a cable runs in; pushing rods through it; the rope left behind to pull the cable with. | 1 | Build |
| cable plough | Ploughs a cable straight into a paddock: how the bush got its lines. | 2 | Build |
| loading coil | A coil put in long rural lines every couple of kilometres to make voices clearer. It blocks broadband. | 4 | Fix |
| pair gain | A box that lets two houses share one pair. Fine for talking, poor for modems. | 2 | Carry |
| setup string | The line of letters typed into a modem to tell it how to behave. Every make wants a different one. | 1 | Connect |
| line filter | A small plug on every phone socket that keeps the phone's voice and the broadband's whistle apart. | 4 | Connect |
| sync | The broadband box and the exchange agreeing how fast the line can go. Long or tired copper agrees on less. | 4 | Connect |
| party line | One line shared by several houses, each with its own ring. | 0 | Connect |
| easement | The right to run your cable across someone else's land. | 1 | Build |
| ring before you dig | Asking who has cables under the ground before you dig. | 1 | Build |

## Testing and faults

| Word | Plain meaning | Act | Job |
|---|---|---|---|
| test set | The linesman's handset: clip it on and listen for dial tone. | 0 | Fix |
| tone and probe | A tone sent down a pair, and the probe that finds which wire is singing. | 0 | Fix |
| insulation tester | Checks that the two legs and earth aren't leaking into each other. Dry cable reads very high. | 0 | Fix |
| loop, loop resistance | The pair out and back. Copper has resistance per metre, so the reading says how far it is to a short. | 1 | Fix |
| ohms per kilometre | Printed on a cable's tag: thinner copper (0.4 mm) is more ohms a kilometre than thick (0.64 mm). Length times this is the loop. | 0 | Fix |
| bridge tap | A spare length of wire left hanging on a pair from the old party line. Voice doesn't mind; modems and broadband do. | 1 | Fix |
| REN (ringer equivalence) | How many bells a phone counts as. Four on one line and they all ring; five and none do. | 0 | Connect |
| de-load | Cutting the loading coil out of a pair in its pit so broadband will sync. | 4 | Fix |
| dis (disconnection, an open) | A broken wire. Dead line. | 0 | Fix |
| short | The two legs touching. The exchange thinks the phone's off the hook. | 0 | Fix |
| cross | Your pair touching someone else's. You hear their call. | 0 | Fix |
| earth (a leg to earth) | One leg touching the ground. Hum, and rings that come out wrong. | 0 | Fix |
| ferrite (ring) | A ring of magnetic ceramic clipped round a cable: it soaks up the radio noise the cable would otherwise send out. Marek's whistle stopped with these and a good earth (QU2). | 2 | Fix |
| wet, low insulation | Water in a joint. Crackle, and bells that ring by themselves. | 0 | Fix |
| noisy | Hum, clicks or crackle from something nearby: power, a fence, a motor. | 1 | Fix |
| sectionalise | Test at points along the route to halve where the fault can be. | 1 | Fix |
| TDR, OTDR | Sends a pulse down copper (or light down fibre) and times the echo to find a break. | 3 | Fix |

## Radio, fibre and the data centre

| Word | Plain meaning | Act | Job |
|---|---|---|---|
| microwave link, hop | A radio beam from dish to dish. One hop between two masts. | 2 | Build |
| line of sight, clearance | Not just a straight line: a fat, cigar-shaped space between the dishes that must be clear. Trees grow into it. | 2 | Build |
| radio concentrator | A radio system that brings phone lines to farms too far for cable. | 3 | Build |
| fibre, splice, fusion splicer | Glass that carries light; joining two fibres by melting them together. | 3 | Build |
| blown fibre | Fibre blown through a small tube with compressed air. | 4 | Build |
| ODF | The frame where fibres land, like the MDF for glass. | 5 | Connect |
| rack, U | The steel frame that holds equipment; one U is one slot, 44.5 mm high. | 5 | Keep it running |
| patch lead, patch panel | A short cable from port to port; the row of sockets where outside cables land. | 5 | Connect |
| A and B feeds | Two separate power supplies. Every box gets one lead to each. | 5 | Keep it running |
| hot and cold aisle | Racks face the same way so cold air goes in the front and hot air out the back. | 5 | Keep it running |
| meet-me room | Where other people's networks join yours. | 5 | Carry |
| peering, transit | Swapping traffic with a neighbour for free; paying someone to carry yours to the world. | 5 | Carry |

## Running the business

| Word | Plain meaning | Act | Job |
|---|---|---|---|
| busy hour | The busiest hour of the day. Networks are built for it, not for the average. | 1 | Carry |
| erlang | One line busy for a whole hour. Traffic is counted in it. | 1 | Carry |
| grade of service | How many calls in a hundred may get the engaged tone in the busy hour. | 2 | Carry |
| contention ratio | How many customers share one modem or one link: 1 in 10, 1 in 50. | 2 | Carry |
| the nines | Availability. 99% sounds good and is three and a half days a year without a line. | 1 | Fix |
| change window | The quiet hours (often 2 to 4 am) set aside for risky work. | 2 | Keep track |
| cutover | The moment lines move from the old way to the new. | 2 | Build |
| as-built | The drawing of what was really built, not what was planned. | 2 | Keep track |

## Say this, not that

| Say | Not |
|---|---|
| easement | wayleave (British) |
| pillar (copper cross-connect in the street) | street cabinet, for Act 1's Eastgate box. "Cabinet" is for boxes with electronics inside (Act 4). |
| conduit | duct, in Acts 0–3 copper work (fibre "ducts" and "microducts" are fine) |
| main socket | master socket (British), NTP (too formal before Act 4) |
| test set, the linesman's handset | butt set (American) |
| A and B legs | tip and ring (American) |
| punch-down tool, insulation tester | any brand name |
| NezTel | any real phone company |
