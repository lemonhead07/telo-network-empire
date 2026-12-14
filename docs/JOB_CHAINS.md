# Job chains: every job designed from its end

*Idea session, 2026-12-01. The owner: "what if we worked from the future backwards… develop the final state, how they will end up, then model back, subtracting each completed task… if we wanna add something we add it to the final with everything else". And: "make the networking tasks kinda realistic in terms of terminology and words and tasks" (Australian trade words: `GLOSSARY.md`). Decisions D67 and D68.*

## 1. The method

- **One chain per job.** A chain lists every real step the job ever has, from 1983 to 2035, written from its final form first. The final form is the Almanac's last page: Nez's perfect way of doing that job (D35). The story already runs backwards, and the design now runs backwards too.
- **Each step says who does it in each era:** you, by hand; staff; a machine; or *gone* (absorbed, nobody does it any more). It also says when the step first exists. A fibre splice doesn't exist in 1983.
- **An era's version of a job is the chain minus two things:** the steps not invented yet, and the steps already taken off your hands. That is the "subtracting".
- **Adding something new:** put the step into its chain at its date first, with its real name, and only then write the version for the act you are building. Never design a step for one act alone.

Four rules keep it a game:

1. **By hand first.** A step is done by you before it's handed off (the hand-off ladder, `TECH_TREE.md` §1). A step that arrives already inside a machine says so.
2. **Your hands move to the frontier.** When a step leaves your hands, a newer chain's step needs them in the same act (fibre, the dish, the rack). Check every act still has hands-on steps. `AGES.md` §7: climb, fasten and run are still flagship jobs in 2035.
3. **A handed-off step leaves a trace:** a world tell, an upkeep, and a way it goes wrong (`newProblem`).
4. **Recalling a page pulls a step left.** An Almanac page moves part of the final column into an earlier era. That is "building it faster than history" (D40).

**Columns:** 1983 (Acts 0–1) · 1990s (Acts 2–3) · 2000s (Acts 4–5, the end of early access) · 2035 (Acts 6–7, the end). **Now:** ✅ in the game · ◐ partly · ☐ planned (with the item that builds it).

## 2. The seven jobs of a network

Running a real network isn't only lines. The trade's textbooks split network management into five jobs, *fault, configuration, accounting, performance and security* (known as FCAPS). TELO adds the two you see first, building and connecting:

| # | Job | The trade's name | What it asks of you | In the game now |
|---|---|---|---|---|
| 1 | **Build** | outside plant construction | poles, pits, trenches, cable, radio, fibre | ✅ projects |
| 2 | **Connect** | provisioning | a customer from order to dial tone | ✅ the install and the switchboard |
| 3 | **Carry** | traffic and performance | enough lines and capacity for the busiest hour | ◐ the evening board, line cards, the modem bank |
| 4 | **Fix** | fault management | find what's broken, and where, then fix it | ◐ faults at the door (HO4 makes it hands-on) |
| 5 | **Keep track** | records and configuration | know what is where, and change it safely | ◐ the switchboard's tags; ☐ the line plan (MAP1) |
| 6 | **Charge** | accounting and billing | count it, bill it, settle the arguments | ◐ the billing work kind |
| 7 | **Guard** | security (abstract, by the tone rules) | locks, keys and who is let in | ◐ the Board's callers, the solicitor's letter |

Jobs 3–7 are the "other styles of network management" the owner asked for. Strange jobs (`STRANGE_JOBS.md`) introduce each of them in early access, and the ones players like become systems in the free updates.

## 3. The chains

### 3.1 Connect a customer (provisioning)

**The end (2035):** the house asks, and the network checks itself, switches the service on and tests it in seconds. A person comes only to put glass through a wall.

| Step | Real words | 1983 | 1990s | 2000s | 2035 | Now |
|---|---|---|---|---|---|---|
| Take the order | service order | you, at the door or the machine | helpdesk on the phone | a web form | it just happens | ✅ |
| Find a free path | M pair, pillar, O pair, spare | you, the switchboard's spare ports and the record cards | the records system | the database assigns it | automatic | ◐ port only; the pair with SB1–SB2 (`THE_FRAME.md`) |
| Jumper it | jumper, MDF, punch-down tool | you | Jory, from a job sheet | a port turned on from a terminal | switched in software | ✅ |
| Run the lead-in | lead-in, terminal, aerial lead-in | you, on a ladder | installer at 85% | crew | crew, fibre | ✅ |
| Fit the main socket | main socket (later the NTD) | you | installer | crew; the modem plugs in | crew | ✅ |
| Test it | dial tone, A and B legs, tone and probe | you, the test set | a line test from the exchange | automatic line test | the network tests itself | ✅ |
| Write it up | cable record, service record | you, a record card | records clerk | database | automatic | ☐ the frame's service cards (SB1), MAP1 |
| Start the bill | | you, the ledger | bookkeeper | billing run | automatic | ✅ |

*Frontier:* as Connect empties in the 2000s, your hands go to fibre (Build) and the data centre's rack (Act 5).

### 3.2 Fix a fault (fault management)

**The end:** the network finds its own faults, routes round them and sends a crew with the right part before anyone notices. People still climb and splice; nobody has to *find* a fault any more.

| Step | Real words | 1983 | 1990s | 2000s | 2035 | Now |
|---|---|---|---|---|---|---|
| Hear about it | fault report | the customer rings, or you notice | helpdesk ticket | monitoring alarm | predicted before it happens | ✅ |
| Test from the exchange | loop test, insulation test | you, test set on the frame | remote line test | automated test | continuous | ◐ FX1 (wet only) |
| Say what it is | dis (open), short, cross, earth, wet, noisy | you, read the meter | tech | the test system names it | automatic | ◐ FX1 (wet only) |
| Say where it is | distance to fault (resistance per metre; later TDR, OTDR) | you, a sum on paper | tech with a TDR | OTDR | automatic | ✅ FX1 |
| Sectionalise | test at the pillar, then the terminal | you, drive and test | tech | gone (distance is enough) | gone | ◐ FX1 (the terminals' pits) |
| Fix it | re-make the joint, replace the lead-in, re-jumper | you | linesman, jointer (85%) | crew | crew | ◐ HO4 |
| Prove it | test again | you | tech | automatic | automatic | ✅ HO2's test |
| Close it, fix the records | | you, the notebook | the ticket book | database | automatic | ☐ |

### 3.3 Build out to a new place (outside plant)

**The end:** a route is planned on a map in minutes, permission comes back by itself, and crews and machines build it. You walk the finished route and throw the switch.

| Step | Real words | 1983 | 1990s | 2000s | 2035 | Now |
|---|---|---|---|---|---|---|
| Survey the route | route survey, measuring wheel | you, on foot | you, with the plan | the map system | from the map | ◐ |
| Get permission | easement, council permit, ring before you dig | you, at the council | staff post the forms | online permits | automatic | ✅ wait steps |
| Order the parts | | you, at the Yard | the Yard's lorry | supplier contract | automatic | ✅ |
| Dig or stand | pole, pit, trench, cable plough, boring | you, spade | crew | contractor | machine | ✅ |
| Run the cable | aerial cable, rodding, draw rope, haul, blown fibre | you, walk it | crew | crew | crew | ✅ |
| Join it | joint, splice, fusion splice | you | jointer | splicer | splicer | ✅ |
| Test end to end | pair test, OTDR | you | tech | automatic | automatic | ✅ |
| Cut over | cutover, change window | you, at night | crew with you | change window | automatic | ✅ |
| Hand it to the records | as-built | you | records clerk | map system | automatic | ☐ MAP1 |

### 3.4 Carry the traffic (performance and capacity)

**The end:** the network grows itself ahead of demand. You decide where the money goes and nothing else.

| Step | Real words | 1983 | 1990s | 2000s | 2035 | Now |
|---|---|---|---|---|---|---|
| Notice the busy hour | busy hour, engaged tone | you, at the board at seven | a call counter's daily strip | traffic graphs | predicted | ◐ EV1's lamps and tally |
| Count it | traffic, erlang | you, a tally sheet | staff | automatic | automatic | ☐ BH1 |
| Decide how much | grade of service, contention ratio | you | you, with the tables | planning tool | automatic | ☐ BH1 |
| Add capacity | line card, hunt group, modem bank, trunk, router port | you, carry and slot | tech | turned up remotely | automatic | ✅ |
| Answer the calls | operator, hunt group | you at the board | Grace (85%), then the hunt group | gone | gone | ✅ EV1 |
| Buy the way out | leased line, transit, peering | you, at NezTel's office | an account manager | contracts | automatic | ✅ projects |

### 3.5 Keep track (records and configuration)

**The end:** the network knows exactly what it is, and its records can't drift. It changes itself in planned windows.

| Step | Real words | 1983 | 1990s | 2000s | 2035 | Now |
|---|---|---|---|---|---|---|
| Label it | tag, designation | you, write the tag | label printer | barcodes | automatic | ✅ smudged tags |
| Draw it | cable record, line plan | you, the plan on your wall | plant records on the terminal | the pin board, then a map system | a live model of the whole network | ☐ MAP1 |
| Check it against the street | records audit | you, walk and look | staff on quiet afternoons | spot checks | gone | ☐ |
| Plan a change | change window, cutover plan | you, the notebook | the planning board | change tickets | automatic | ◐ |
| Back it up | backup | you, floppies at 2 am | tape at night | automatic | automatic | ◐ the Board |

*Nuance worth teaching:* delegated work at 85% sometimes writes down the wrong pair. Records drift from the street, and wrong records are how a ten-minute job becomes a day's fault.

### 3.6 Charge (accounting and billing)

**The end:** use is counted and billed by itself. The rare argument is settled by a person.

| Step | Real words | 1983 | 1990s | 2000s | 2035 | Now |
|---|---|---|---|---|---|---|
| Count use | meter, STD and ISD calls, call records | you, the ledger and the night mail's minutes | the meter printout | call records | automatic | ◐ |
| Raise the bill | | you, by hand | bookkeeper | billing run | automatic | ✅ |
| Collect | | you, the cash tin | bookkeeper | direct debit | automatic | ◐ |
| Settle an argument | | you, at the door | helpdesk | helpdesk | still a person | ☐ |

### 3.7 Guard (security, kept abstract: no real techniques, `CLAUDE.md` tone)

**The end:** nearly all of it is automatic, and the danger is trusting it too much.

| Step | Real words | 1983 | 1990s | 2000s | 2035 | Now |
|---|---|---|---|---|---|---|
| Lock it | pillar key, cage | you, a padlock | a keys register | swipe cards | automatic | ◐ the unlocked-cabinet shortcut |
| Let people in | logins | you, letting callers in at the Board | dial-in login (`alm-radius`) | accounts | automatic | ✅ |

### 3.8 Keep it running (power and cooling)

**The end:** the building runs itself, and people swap the parts it asks for.

| Step | Real words | 1983 | 1990s | 2000s | 2035 | Now |
|---|---|---|---|---|---|---|
| Keep the power on | mains, batteries, generator, A and B feeds | you, the plug | a battery shelf | the plant room (Act 5) | automatic | ✅ DC |
| Keep it cool | cooling, hot and cold aisle | you, move the fan | thermostat with an alarm | cooling units | automatic | ✅ DC |
| Restart what hangs | watchdog | you, at 3 am | a watchdog card | automatic | automatic | ◐ the Board |
| Test the failover | generator test | | | you, pull the mains on purpose | automatic | ✅ DC |

## 4. What this means for the build

- **Before launch, the chains are the design source.** Project steps, strange jobs, the line plan's labels and PIP's tips use the chain's real words (`GLOSSARY.md`). WD1 renames Acts 0–1 to them; HO3 names Acts 2–5's steps from them.
- **After launch, the tech-tree track computes it.** TT1 gives each tree task a `chain` and `step` id, and an era's version of a job is worked out from the chain (the "subtracting" in code). `ContentDb.Validate()` checks that every automated step has a manual stage before it.
- **Each new idea starts here:** which job, which step, from when, and who does it in each era.
