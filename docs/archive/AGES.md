# The Ages: planet-scale gameplay, Acts 0–7

**Status:** 📄 design (idea session, 2026-11-15). Nothing past Act 1 is built.

> **2026-11-29 (clean-up):** Acts 0–5 now play start to finish (early access, `LAUNCH.md`). Act 5 became The Core, a data centre (D46), and mobile moved to Act 6.
**Why it exists:** so every system built now is shaped for the whole game. §6 is the list dev sessions should check before designing any new system: *"what later act also uses this?"*
**Reads with:** `EXPANSION_DESIGN.md` (Acts 0–1 in detail, as rounds 0–4), `TECH_TREE.md` (tasks and the hand-off ladder), `NEZ_AND_THE_SPINE.md` (actions, Nez, one plot line). Where this disagrees with those, they win until an idea session decides otherwise.
**Changed 2026-11-21 (D46):** a new Act 5, *The Core* (the data centre), now sits between Broadband and Mobile, and ends early access: see `DATA_CENTRE_DESIGN.md`. The sections below keep their old numbers: read "Act 5: Mobile" as Act 6, "Act 6" as 7, "Act 7" as 8.
**Design canvas:** https://claude.ai/code/artifact/0a398f7c-ea51-4285-9488-2cba471067b4 (the "Ages" boards).

---

## 1. What never changes

Every age is the same game at a bigger size:

- **The five jobs:** Sell → Connect → Carry → Keep → Count → Hand over → go further out (`EXPANSION_DESIGN` §2).
- **The round recipe:** each round adds one new place, one new thing built by hand, one new bottleneck, one new hire and one new problem.
- **Eight job verbs (D31):** carry, climb, fasten, run (cable), connect, test, remove, clean. Every physical job below is written in these. **No age needs a new one**: a rocket stage is carried and fastened, a dish is climbed to and aimed by testing, an ocean cable is run. New ages bring new *kits* and *places*, not new controls.
- **Two non-hands actions:** **say** (talk to someone: knock, negotiate, bid, testify) and **decide** (set something on a screen, plan or budget). These are the spine's *say* and *switch*; D31 doesn't cover them. See open question A7.
- **Actions anyone can do:** every job is an action the player, staff, Nez or a test can perform.
- **The hand-off ladder:** do it → show it → hand it off → automate it → maintain it. The player is always fastest.
- **Every improvement creates a new problem.**
- **Grow at the edge of what's modern (D72):** old kit scales, but it gets dear to keep and loses customers to modern service; staying ahead with upgrades is the challenge.

## 2. The planet, age by age

The planet stays 2.5 km radius (D12). What changes is how much of it you can reach and what you put there.

| Act | Region opens | Places | What's in the way |
|---|---|---|---|
| 0 | Home Bay: the town | Main Street, Hollow Farm | Nothing; Distance |
| 1 | Home Bay: the coast, ridge and island | Saltmarsh Quay, Harrow Ridge, Gull Rock, Easthaven | River, one shared cable; A cliff; The sea; All of it |
| 2 | The plains inland | Millbrook, Northfield College, Copperhill Quarry | Nez owns the only trunk; Students want more than you have; Blasting shakes every joint |
| 3 | The ocean and Farland's near coast | Easthaven Docks, Kestrel Point, Farland | Power and heat; Nez's landing permit; The ocean |
| 4 | Suburbs and the Interior | Larkfield Estate, Crown Heights and Tannery Row, The Interior | No ducts; Money; Distance, cost |
| 5 | The Teeth, the highway, the seas | The Teeth, The Ring Highway, Meridian, The fishing fleet | Height, weather; People moving; The auction house; No ground |
| 6 | Glasspan and Nez's heartland | Glasspan, Every town's edge, Nadir | Heat; unlimited sun; Space and power; Nez |
| 7 | The equator, the pole, orbit | Cape Lantern, Rime Station, Orbit, Exchange 0 | Gravity; Cold, solar storms; Passes overhead; — |

**Geography rules that carry the whole game:** wire has a length limit; radio needs to see over hills and the curve of the planet; water stops poles; height costs fuel and weather; the antipode is half a lap away, and it belongs to Nez. A new place is worth building only if it has **one thing in the way that teaches one new build** (`EXPANSION_DESIGN` §5).

New names introduced here (all fictional): **Millbrook**, **Northfield College**, **Copperhill Quarry**, **Easthaven Docks**, **Kestrel Point**, **Farland** (the far continent), **Larkfield Estate**, **Crown Heights**, **Tannery Row**, **The Interior**, **The Teeth** (mountain spine), **The Ring Highway**, **Meridian** (capital, on Farland), **Glasspan** (desert basin), **Nadir** (Nez's city at the antipode), **Cape Lantern** (launch site), **Rime Station** (pole).

## 3. What grows as you go

| | Act 0 | Act 1 | Act 2 | Act 3 | Act 4 | Act 5 | Act 6 | Act 7 |
|---|---|---|---|---|---|---|---|---|
| **Your role** | The hands | Sysop, first boss | Foreman | Founder in a suit | Builder-general | Strategist | Operator | Steward |
| **Travel** | Foot, van | Van, boat | Van fleet | Light aircraft, cable ship | Helicopter | Highway, helicopter | Own aircraft | Rocket |
| **Plan ahead** | Today | Day → week | Week | Month | Quarter | Quarter → year | Year | Decade |
| **Interface** | Paper | Paper → terminal | Terminal → database | Database | Dashboards | Maps | NOC wall | Everything, then nothing |
| **Wall map** | Main Street | Home Bay | The plains | Two shores | Hex map | Coverage map | The globe | Orbit |
| **Staff** | 0–1 | 2–8 | 8–20 | 20–200 | 200–2k | 2k–10k | 10k+ | — |

The planner's horizon is the real change in how it feels to play: a day of jobs in Act 0, a week of crew plans in Act 2, a quarter of builds in Act 4, a decade in Act 7. Sleeping already skips to the next thing that needs you, so the clock speeds up as you hand over (`EXPANSION_DESIGN` §8).

## 4. Age by age

### Act 0: The Cover (1983–85)

*Built. One town, every job by hand. See EXPANSION_DESIGN round 0 and TECH_TREE tier 0.*

**Scale:** 1 room · 1 town · 0–1 staff. **You are:** The hands. **Travel:** On foot, the van. **Plan ahead:** Today. **You see it on:** Paper.

| Place | Where | In the way | Teaches |
|---|---|---|---|
| Main Street | Home Bay town | Nothing | Install, switchboard |
| Hollow Farm | 1.5 km inland | Distance | Pole line |

| Loop job | Job | Verbs | By hand | Handed to |
|---|---|---|---|---|
| Sell | Door-knock a household | say | Knock, read them, haggle | Salesperson |
| Sell | Answer the machine | test, say | Listen, call back | Receptionist |
| Connect | House install | carry, climb, fasten, run, connect, test | Drop wire to modem | Jory (built) |
| Connect | Jumper at the switchboard | connect, test | Tag, port, jumper, throw | Technician |
| Connect | Plant a pole line | carry, climb, fasten, run | Pole by pole | Line crew |
| Carry | Watch the lines in | test | Count lamps at 7 pm | — |
| Keep | Fix a fault at the door | carry, test, remove, fasten | Drive out with the toolbox | Technician |
| Keep | Odd jobs | fasten, test, remove, clean | Open, trace, fix, test | — |
| Count | Cash tin and invoices | carry, say | Kitchen table | Bookkeeper |
| Hand over | Hire Jory | say | Interview, hand tickets in person | Depot |

- **Only you (flagship jobs):** The first install; Ruth's farm line.
- **Bottleneck:** Your hours.
- **Nez:** Background: the poles were there first; orders left too long go to the monopoly.
- **Other rival:** —.
- **Last Mile:** Ruth Adeyemi at Hollow Farm.
- **Borrowed Light:** —.
- **Chaos shortcuts:** Bodge a step; hot-wire a pair.
- **New on the shelf:** Line, extension, answering machine, fax.
- **Systems it needs:** Actors and actions (spine step 1); Network graph: places and links; Step jobs as data (assemblies).
- **Act ends when:** Lease on 1 Main Street.

### Act 1: The Bulletin Board (1985–89)

*Partly built (Board, line cards, catalogue). Rounds 1–4 of EXPANSION_DESIGN: the road, Saltmarsh Quay, Harrow Ridge, Gull Rock, Easthaven.*

**Scale:** 20–300 subs · Home Bay · 2–8 staff. **You are:** The sysop and first boss. **Travel:** Van, then a boat to Gull Rock. **Plan ahead:** Day → week. **You see it on:** Paper → terminal.

| Place | Where | In the way | Teaches |
|---|---|---|---|
| Saltmarsh Quay | Fishing village round the bay | River, one shared cable | Trunk, cabinet, patrol |
| Harrow Ridge | Above the tree line | A cliff | Radio link, relay hut |
| Gull Rock | Island light | The sea | First short sea cable |
| Easthaven | Second town, far shore | All of it | Second exchange |

| Loop job | Job | Verbs | By hand | Handed to |
|---|---|---|---|---|
| Sell | Sell the catalogue | say | Orders at the door | Receptionist |
| Sell | A village that's never had a line | say | Knock in the Quay | Salesperson |
| Connect | Line card | carry, fasten, connect | Buy, carry, slot, wire | Technician |
| Connect | Repeater on a pole | carry, climb, fasten, test | Mr. Pell's line | Line crew |
| Connect | Village cabinet | carry, fasten, run, connect | Stand it, wire it | Technician |
| Connect | Radio dish | climb, fasten, test | Climb, aim until it peaks | Rigger |
| Connect | Short sea cable | carry, run, connect, test | From a boat, splice | Cable crew |
| Carry | Lines in | carry, fasten, connect | More cards | Technician |
| Carry | Trunk pairs | connect | 4 or 10? | Line crew |
| Keep | Line patrol after a storm | test, carry, climb | Test from frame, drive, find | Line crew |
| Keep | Refuel the relay hut | carry | Fuel run up the ridge | Driver |
| Count | Invoices and late payers | say | Write, knock | Bookkeeper |
| Hand over | Tobi runs the Board | say | Hand over the file area | Co-sysop |
| Hand over | Line crew | say | You mark, they build | Crew lead |

- **Only you (flagship jobs):** Aim the first dish on Harrow Ridge; Splice Gull Rock.
- **Bottleneck:** Lines in at 7 pm, then the trunk.
- **Nez:** Notices you at 10 subscribers: a monopoly van parks in your street.
- **Other rival:** —.
- **Last Mile:** Mr. Pell, Northfield Clinic, the lighthouse keeper.
- **Borrowed Light:** Tobi's file area.
- **Chaos shortcuts:** Night trench, unlocked cabinet, shared password.
- **New on the shelf:** Second line, 2400 modem, pager rental, payphone.
- **Systems it needs:** Daily use / demand per subscriber; Line length and line of sight; Crews, depots, travel time; Places as data.
- **Act ends when:** Recurring revenue pays the wages.

### Act 2: Dial-Up Frontier (1989–95)

*The world outside Home Bay arrives as a word: the web. You go inland to the first big town, and you discover you've been renting your link to the outside world from Nez all along.*

**Scale:** 300–2,000 subs · 5 settlements · 8–20 staff. **You are:** The foreman. **Travel:** Van fleet, pickup, the harbour boat. **Plan ahead:** Week. **You see it on:** Terminal → database.

| Place | Where | In the way | Teaches |
|---|---|---|---|
| Millbrook | Inland market town on the plains, ~5 km | Nez owns the only trunk | Leased line, then your own microwave route |
| Northfield College | In Millbrook | Students want more than you have | Modem bank, upstream |
| Copperhill Quarry | Hills west of Millbrook | Blasting shakes every joint | Hardened kit, a business contract |

| Loop job | Job | Verbs | By hand | Handed to |
|---|---|---|---|---|
| Sell | Sign the college | say | Meeting with the bursar, a promise with a date | Sales rep |
| Sell | Market-day stall | say, carry | Sell dial-up plans in Millbrook square | Sales rep |
| Sell | The quarry's leased line | say, connect | A business account with an SLA | Account manager |
| Connect | Rack a modem bank | carry, fasten, connect | Two-person lift, power, cable to the hunt group | Technicians |
| Connect | Order a leased line from Nez | say, test | Forms, a waiting list, a test at handover | Bookkeeper (and wait) |
| Connect | Microwave hop to Millbrook | carry, climb, fasten, test | Mast on the ridge, aim both ends | Rigger |
| Carry | Balance the upstream | test, decide | Watch the graph, add a channel | Network engineer |
| Carry | Second login server | connect, test | Build, sync, failover | Server admin |
| Carry | Busy-hour plan | test | Graph paper, Sunday night | Network engineer |
| Keep | Cool the modem room | carry, fasten, clean | Fans, ducting, a window | Caretaker → thermostat |
| Keep | Chase a flapping modem | test, remove, connect | Watch lamps, swap | Technician |
| Keep | Blast day at the quarry | fasten, test | Re-terminate shaken joints | Line crew |
| Count | Bill by the minute | decide | Overage on the monthly bill | Billing software |
| Count | Dispute Nez's upstream bill | say | Line by line, in person | Bookkeeper |
| Count | Payroll | decide | Every fortnight | Bookkeeper |
| Hand over | Network engineer | say | They over-provision | — |
| Hand over | Second depot in Millbrook | say | Its own crews and travel | Depot manager |

- **Only you (flagship jobs):** Put the first web page on the Board; Negotiate interconnect with Nez in person.
- **Bottleneck:** Upstream and the modem bank's heat.
- **Nez:** Leases you the trunk and slow-walks every order; launches its own dial-up at twice your price.
- **Other rival:** A discount provider undercuts you in Millbrook.
- **Last Mile:** Millbrook's flats, all one landlord; the library terminal.
- **Borrowed Light:** Students share copied course software on your servers.
- **Chaos shortcuts:** Run the bank with the case off; share one password.
- **New on the shelf:** 14.4k/28.8k modem, email, a web page, business ISDN.
- **Systems it needs:** Services on a line (voice, Board, internet); Upstream as a capacity link; Contracts v1 (date, penalty); Multi-site company; Rival agent #1 (discount).
- **Act ends when:** First profitable quarter with staff.

### Act 3: The Boom (1995–2001)

*Money pours in, then pours out. You cross the ocean to the far continent, build a datacentre in an old cold store, and spend a lot of time in a boardroom wishing you were at the switchboard.*

**Scale:** 2k–50k subs · the home coast · 20–200 staff. **You are:** The founder in a suit. **Travel:** Light aircraft, a chartered cable ship. **Plan ahead:** Month. **You see it on:** Database → first dashboards.

| Place | Where | In the way | Teaches |
|---|---|---|---|
| Easthaven Docks | An old cold store on the quay | Power and heat | The datacentre, cold aisle |
| Kestrel Point | A headland facing the ocean | Nez's landing permit | Cable landing station |
| Farland | The far continent's near coast | The ocean | Your own ocean cable |

| Loop job | Job | Verbs | By hand | Handed to |
|---|---|---|---|---|
| Sell | Hosting and colocation deals | say | Show a customer round the hall | Sales team |
| Sell | The IPO roadshow | say | Pitch, then the bell | CFO |
| Sell | Shopfront pages for small businesses | connect, decide | Build a page for Sol | Web team |
| Connect | Lay the ocean cable | carry, run, connect, test | From the ship, then splice on the beach | Cable ship crew |
| Connect | Install a colo customer's rack | carry, fasten, connect | Rack, power, patch | DC technicians |
| Connect | Café Wi-Fi | climb, fasten | One box on the wall | Installer |
| Carry | Peering at the exchange point | connect, say | Patch a cable to a rival, shake hands | Network engineer |
| Carry | Cache servers | decide | Fill them before the evening | Automation |
| Carry | Traffic on the new cable | test, decide | Shift routes by hand | NOC |
| Keep | Cold aisle | carry, fasten, clean | Rack placement, airflow, phase balance | DC manager |
| Keep | Sunday generator test | decide, test | Pull the mains on purpose | DC manager |
| Keep | Fault at sea | test, run | Locate it, send the repair ship | Cable contract |
| Count | The Boardroom | say | Quarterly budget, earnings Q&A | CFO |
| Count | Buy a crashed startup | say, carry | Its customers and its debts | Corp-dev |
| Count | Fraud audit | test | Find the invoices that aren't | Auditor |
| Hand over | CFO | say | Creative accounting is one click away | — |
| Hand over | NOC shifts | say | They silence the noisy alarm | — |

- **Only you (flagship jobs):** Splice the last fibre on the beach; Ring the bell (or don't).
- **Bottleneck:** Servers, staff, power, fraud.
- **Nez:** Owns the old ocean cable and prices transit to hurt; lobbies against your landing permit.
- **Other rival:** A flashy startup that burns cash and crashes in 2000; you can buy what's left.
- **Last Mile:** The island school that can't afford hosting; a co-op asks for wholesale.
- **Borrowed Light:** A corporate customer asks for "the copied version".
- **Chaos shortcuts:** Boxes in the aisle; lie to analysts; creative accounting.
- **New on the shelf:** 56k, DSL trial, colo rack, hosting, VoIP gateway.
- **Systems it needs:** Region level of detail (far towns keep ticking); Ships and sea routes; Company finance: shares, debt, investors; Buying companies (customers and assets move); Datacentre power and heat; Evidence v1 (fraud).
- **Act ends when:** Survive the crash with control.

### Act 4: Broadband Wars (2001–07)

*Always-on means digging. Towns you connected have grown suburbs. You choose which streets get fibre first, and the ledger remembers who waited.*

**Scale:** 50k–500k subs · both coasts and the plains · 200–2,000 staff. **You are:** The builder-general. **Travel:** Aircraft, helicopter for surveys. **Plan ahead:** Quarter. **You see it on:** Dashboards.

| Place | Where | In the way | Teaches |
|---|---|---|---|
| Larkfield Estate | New suburb outside Millbrook (it grew because you came) | No ducts | The Trench, cabinets |
| Crown Heights and Tannery Row | Rich hill, poor riverside | Money | Who goes first |
| The Interior | Farmland across the plains | Distance, cost | Universal-service build |

| Loop job | Job | Verbs | By hand | Handed to |
|---|---|---|---|---|
| Sell | Pre-registration drive | say | Half the street signs before you dig | Field sales |
| Sell | Triple-play bundle | say | Phone, internet, TV on one bill | Retail |
| Sell | School, clinic and council contracts | say | Tender, present, sign | Bid team |
| Connect | The Trench | carry, run, fasten | Hex route, terrain, permits | Construction contractor |
| Connect | Street cabinet and DSLAM | fasten, connect | Fifty pairs in the rain | Cabinet crew |
| Connect | First fibre home | run, connect, test | Splice, light it, watch it go green | FTTP crew |
| Connect | IPTV headend | connect, decide | Satellite feeds in, channels out | Broadcast engineer |
| Carry | Fibre backhaul rings | run, connect | Close the loop so one cut can't isolate | Planning team |
| Carry | Copper distance | test | Move cabinets closer | Planning team |
| Carry | TV peak | decide | The final of the cup | Automation |
| Keep | Install backlog war room | say, decide | Reshuffle 400 appointments | Dispatch |
| Keep | Digger hits a Nez cable | say, connect | Apologise, splice, pay | Contractor |
| Keep | Flooded cabinet | clean, test, fasten | After the storm | Field ops |
| Count | SLA credits | decide | Pay back what you promised | Billing |
| Count | Universal-service paperwork | say | Paid only after build-out | Grants officer |
| Count | The Audit | say, test | Assemble evidence; choose transparency | Regulatory team |
| Hand over | Construction contractor | say | Night trench through the reserve | — |
| Hand over | Regional managers | say | Each one runs a town you used to know | — |

- **Only you (flagship jobs):** The Promise Meeting in a farm town; Light the first fibre home.
- **Bottleneck:** Construction, permits, the install backlog.
- **Nez:** Forced by the regulator to rent you its copper, and makes every handover painful; overbuilds your best streets.
- **Other rival:** A regional co-op: partner or rival.
- **Last Mile:** Tannery Row; the Interior farms; the ledger fills from the census.
- **Borrowed Light:** TV piracy at the pub (folk comedy, no technique).
- **Chaos shortcuts:** Night trench; overbuild the rich street; fake the coverage map.
- **New on the shelf:** ADSL2+, fibre, IPTV, universal-service line.
- **Systems it needs:** Hex coverage and routing (canon); Construction projects (multi-week, crews); Regulator as an actor; Towns that grow; Demand by neighbourhood wealth; SLA contracts.
- **Act ends when:** Profitable broadband in three districts.

### Act 5: Mobile Revolution (2007–13)

*The network leaves the house. Towers on the mountain spine, small cells hidden in parks, and coverage becomes a public argument with maps.*

**Scale:** 0.5–5M subs · every habitable region · 2k–10k staff. **You are:** The strategist. **Travel:** Helicopter, the highway. **Plan ahead:** Quarter → year. **You see it on:** Dashboards and maps.

| Place | Where | In the way | Teaches |
|---|---|---|---|
| The Teeth | The planet's mountain spine | Height, weather | Aim, the power compound |
| The Ring Highway | Round the home continent | People moving | Hand-offs between cells |
| Meridian | Capital on Farland | The auction house | Spectrum |
| The fishing fleet | At sea off Saltmarsh | No ground | Maritime coverage |

| Loop job | Job | Verbs | By hand | Handed to |
|---|---|---|---|---|
| Sell | Shop on Main Street | say | Mobile plans over the counter | Franchise |
| Sell | Launch-day queue | say, carry | The touchscreen phone | Retail |
| Sell | Fleet deal | say | Every boat in the Quay | Enterprise sales |
| Connect | Aim | climb, fasten, test | Azimuth and tilt against coverage | RF engineer |
| Connect | Rooftop lease | say | Charm a landlord | Site acquisition |
| Connect | Not In My Park | climb, fasten | Hide a small cell in a bench | Rigging contractor |
| Connect | Power compound | carry, fasten, connect | Generator, battery, solar | Power tech |
| Carry | Spectrum auction | say | Bid live in Meridian | Strategy team |
| Carry | Backhaul to the towers | connect | Microwave or fibre | Transmission team |
| Carry | Roaming with Nez | say | Their towers, your customers | Wholesale |
| Keep | Winter tower climb | climb, clean, fasten | Ice on the antenna | Rigger |
| Keep | Interference hunt | test, carry | Walk with a meter | RF team |
| Keep | The blackout that isn't yours | decide, say | Keep people informed | Comms team |
| Count | Roaming settlements | decide | Who owes whom | Billing |
| Count | Handset subsidies | say | Cheap phone, long contract | Finance |
| Count | Spectrum fees | decide | Every year | Finance |
| Hand over | Franchise shops | say | They mis-sell | — |
| Hand over | Self-tuning network | decide | Tunes the wrong way in a storm | — |

- **Only you (flagship jobs):** Aim the first tower on the Teeth; The auction, live.
- **Bottleneck:** Spectrum, backhaul, rooftop leases.
- **Nez:** Wins most of the spectrum with deep pockets, then offers roaming at a price.
- **Other rival:** A corporate specialist renting your network (a virtual operator).
- **Last Mile:** Mountain hamlets the map calls "covered".
- **Borrowed Light:** Unlocking phones at the market (comedy).
- **Chaos shortcuts:** Unlicensed power on a tower; a cell in the clock tower.
- **New on the shelf:** 3G, 4G, small cells, mobile plans, wholesale.
- **Systems it needs:** Radio coverage on real terrain; Spectrum as a resource; auctions; Subscribers who move (commutes); Power per site; Interference; Public perception of coverage.
- **Act ends when:** Fixed and mobile in one region.

### Act 6: The Platform (2013–20)

*The network becomes the thing everything else runs on. You hold data you shouldn't, and the first automated failure is small, embarrassing and a warning.*

**Scale:** 10M things · two continents · 10k+ staff. **You are:** The operator. **Travel:** Your own aircraft; you rarely drive. **Plan ahead:** Year. **You see it on:** NOC wall.

| Place | Where | In the way | Teaches |
|---|---|---|---|
| Glasspan | Desert basin | Heat; unlimited sun | Hyperscale datacentre, solar |
| Every town's edge | CDN nodes in cabinets | Space and power | Edge deployment |
| Nadir | Nez's home city at the antipode | Nez | Contest the heartland |

| Loop job | Job | Verbs | By hand | Handed to |
|---|---|---|---|---|
| Sell | Content deals | say | Pay for the show, or carry it free | Content team |
| Sell | Cloud for small business | say, decide | Sol's grandson's shop | Cloud sales |
| Sell | Sensors for farms | fasten, say | Ruth's grandkids | IoT team |
| Connect | Build Glasspan | carry, fasten, run, connect | Cold aisle at hall scale | DC build team |
| Connect | CDN node in a cabinet | carry, fasten, connect | One rack in every town | Edge crew |
| Connect | Public Wi-Fi and library terminals | fasten, connect | The access shelf | Community team |
| Carry | 100G upgrade | remove, connect, test | Swap optics on a live ring | Transport team |
| Carry | Finale night | decide | Everyone streams at once | Automation |
| Carry | Reconfigure from a screen | decide | Software-defined routing | SDN controller |
| Keep | Alarm Storm | test, decide | Thirty alarms, one cause | NOC shift |
| Keep | The first automated failure | decide, say | Small, embarrassing, public | — |
| Keep | Heatwave at Glasspan | decide, carry | Shed load, bring water | DC manager |
| Count | The data you shouldn't have | say | Sell it, bin it, or tell people | Only you |
| Count | Privacy regulator | say, test | Inspection with a clipboard | Legal |
| Count | Content costs | say | The renewal | Content team |
| Hand over | Software controller | decide | Fails everywhere at once | — |
| Hand over | Security team | test | Abstract incidents only | — |

- **Only you (flagship jobs):** Decide what happens to the data; Work the worst Alarm Storm yourself.
- **Bottleneck:** Power, privacy, content cost.
- **Nez:** Offers a merger. Accept, refuse, or buy Nez's heartland city by city.
- **Other rival:** A shadow provider dealing in data.
- **Last Mile:** People left behind as services move online.
- **Borrowed Light:** The shared-account household (comedy).
- **Chaos shortcuts:** Sell the data; silence the alarms; skip the drill.
- **New on the shelf:** CDN, cloud, IoT gateway, content bundle, security suite.
- **Systems it needs:** Services graph (what runs on what); Power grid and renewables per site; Data as an asset, privacy evidence; Cascade failure model; Alarm correlation (NOC); Merger and acquisition of Nez assets.
- **Act ends when:** Become a national platform, or refuse.

### Act 7: Intelligent Infrastructure (2020–35)

*You launch satellites off a planet you once crossed by van. Everything is automated, so the final test is whether anyone, including you, can still do it by hand.*

**Scale:** The planet and its orbit. **You are:** The steward. **Travel:** Anywhere in an hour; orbit by rocket. **Plan ahead:** Year → decade. **You see it on:** Everything, then nothing.

| Place | Where | In the way | Teaches |
|---|---|---|---|
| Cape Lantern | Equatorial launch site | Gravity | Launch, orbit |
| Rime Station | Polar ground station | Cold, solar storms | Ground station |
| Orbit | A ring of satellites | Passes overhead | Orbit routing |
| Exchange 0 | Unknown until the end | — | The last work order |

| Loop job | Job | Verbs | By hand | Handed to |
|---|---|---|---|---|
| Sell | Sovereign cloud | say | A government that wants its data at home | Government team |
| Sell | Emergency services network | say | A contract measured in lives | Bid team |
| Sell | Private 5G for the port | say, fasten | Saltmarsh, now a container port | Enterprise |
| Connect | Stack and launch | carry, climb, fasten, decide | Satellites on a rocket at Cape Lantern | Launch crew |
| Connect | Ground station dish | climb, fasten, test | Aim at a moving target | Rigger |
| Connect | Edge node | carry, fasten, connect | Compute in a street cabinet | Edge crew |
| Carry | Orbit routing | decide | Hand traffic between passes | Automation |
| Carry | Sensor mesh | climb, fasten, test | Battery vs coverage vs privacy | City team |
| Carry | Load balancing by machine | decide | Watch it, overrule it | AI ops |
| Keep | Solar storm at Rime | decide, test | Safe-mode the constellation | Ops |
| Keep | Resilience drill | decide, test | Pull the plug on a region on purpose | Ops |
| Keep | The 2034 Blackout | everything | Every automation drops to rung one | Whoever still knows how |
| Count | Systemic risk regulator | say | Prove the country can survive you | Legal |
| Count | Public inquiry | say | Answer for every decision | Only you |
| Count | What did you build? | say | The ending reads the ledger | Only you |
| Hand over | Machine-run operations | decide | Fails strangely | — |
| Hand over | Drone crews | decide | Can't knock on a door | — |

- **Only you (flagship jobs):** The first launch; The Blackout, by hand; Exchange 0.
- **Bottleneck:** Systemic risk and regulation.
- **Nez:** The last confrontation, and the question of who Nez really is (N2).
- **Other rival:** Everyone depends on you; that's the rival.
- **Last Mile:** The people never connected are the ones the Blackout hits hardest.
- **Borrowed Light:** —.
- **Chaos shortcuts:** Skip the drill; let the machine decide.
- **New on the shelf:** 5G standalone, satellite, edge, private networks, sovereign cloud.
- **Systems it needs:** Orbit-lite: rings, passes, ground windows; Launch vehicles; Dependency graph: who relies on what; Blackout cascade, and manual fallback; Epilogue reads the ledger and the binder.
- **Act ends when:** Decide what institution you became.

## 5. Keeping your hands in the game at planet scale

The fear with a game that ends in orbit: by Act 5 you're only reading dashboards. Five rules stop that:

1. **Flagship jobs.** Every age has a few jobs only you can do, listed above: the first dish on Harrow Ridge, the last splice on the beach, aiming the first tower on the Teeth, the first launch. They are the big moments of each age, done first-person with the same verbs as the first install.
2. **Take over, at any size.** Fly to any site and take over any job from any crew: you finish fastest and they learn (`TECH_TREE` §4). In later acts it also raises morale in that region.
3. **Nez's par time.** Every job carries the time Nez's by-the-book crews take. Beating it by hand is its own small win, at every scale.
4. **Hand-offs get bigger, not fewer.** Act 0 hands over one job; Act 2 a depot; Act 4 a region; Act 7 the whole planet to machines. Each is still a person or a thing you choose, with a flaw.
5. **The Blackout is a manual finale.** In 2034 every automated stage drops to rung one. What saves the network is what you kept: your own mastery, the Procedures Binder, and the oldest staff who still remember the switchboard. Act 7's crisis is played with Act 0's skills.

## 6. Systems to prepare (the list for dev sessions)

When building any system, check this table. If a later act uses it, shape it for that act now. Usually that's one extra field, not extra work.

| System | First needed (act) | Used in | Prepare now |
|---|---|---|---|
| Actors and actions | 0 | every act | An action needs a **scale**: the same shape covers a 2-minute clip and a 6-week trench done by a crew. Add `scale` (task / job / project) and let crews hold project actions. |
| Network graph: places and links | 0 | every act | Links get a **medium** from day one (`copper, poleCable, radio, microwave, fibre, seaCable, cell, satellite`) and an **owner** (you, Nez, a rival). Unused values cost nothing now and save a rewrite. |
| Step jobs as assemblies | 0 | every act | A job is **Kit × Place × Twist × Mode** (D31: install, repair, upgrade, remove), at most five steps. The same shape covers a socket, a dish, a rack and a rocket stage; the kits in §4 are the list of kits to expect. |
| Daily use / demand | 1 | 1–7 | Demand is **per service per hour**; the list of services grows by act (voice, Board, internet, TV, mobile, cloud, sensors). Sum by region so far-off towns can be cheap (act 3). |
| Line length and line of sight | 1 | 1, 2, 5, 7 | One terrain query, reused for microwave (2), cell coverage (5) and ground stations (7). |
| Crews, depots, travel | 1 | 1–7 | **Vehicles as data** (speed, cargo, which terrain): van, truck, boat, cable ship, aircraft, helicopter, rocket. Travel time is read from the planet, never typed in. |
| Places as data | 1 | 1–7 | Settlements carry **population and growth**; from act 4 towns grow because you connected them. |
| Contracts | 2 | 2–7 | Date, scope, penalty, SLA. The same record covers a college, a universal-service build and the emergency network. |
| Multi-site company | 2 | 2–7 | Every site, asset and staff member has a **region id**. A manager can be handed a whole region: the biggest hand-off in the game. |
| Rival agents | 2 | 2–7 | Nez and rivals perform the **same actions** through the planner. Needs only owners on assets and a rule-based chooser. |
| Region level of detail | 3 | 3–7 | Regions you're not in tick as totals (subs, faults, load), deterministic per region per day. Zoom in and they expand. |
| Company finance | 3 | 3–7 | Shares, debt, investors, a quarter. The Boardroom reads it. |
| Evidence | 3 | 3–7 | Suspicion fades; evidence persists, held by named people. No morality meter. |
| Power and heat | 3 | 3, 5, 6, 7 | Per site: draw, supply (mains, generator, battery, solar), heat. Datacentres first, then towers, then the grid. |
| Hex coverage and routing | 4 | 4–7 | The canon's hex cells. Trench routes, coverage and the sensor mesh all use them. |
| Construction projects | 4 | 4–7 | Long actions with permits, crews and weather. |
| Regulator as an actor | 4 | 4–7 | Inspections, audits, forced wholesale access, fines. Uses evidence. |
| Radio coverage and spectrum | 5 | 5–7 | Azimuth, tilt, falloff on real terrain; spectrum as a scarce, auctioned resource. |
| Subscribers who move | 5 | 5–7 | A home and a daytime place each; demand follows them along roads. |
| Services graph and cascades | 6 | 6–7 | What runs on what. One failure travels up the graph. |
| Orbit-lite | 7 | 7 | Satellites on simple rings; a pass is a time window over a ground station. No real orbital mechanics. |
| Dependency graph and the Blackout | 7 | 7 | Who relies on what (clinic, port, power). The Blackout drops every automated stage to manual. |
| The epilogue | 7 | 7 | Reads the Promise Ledger, the Binder and who stayed. Mostly text and who turns up. |

### Six things to bake in while doing spine step 1 and TT1

1. **Action scale:** task, job or project in one shape (minutes to weeks).
2. **An owner on every asset** (you, Nez, a rival, a co-op).
3. **An open-ended link medium** (copper to satellite).
4. **A region id** on every site, asset, staff member and subscriber.
5. **Vehicles and travel as data**, read from the planet.
6. **Money as whole cents in `long`**, counts as `long`: Act 6 has ten million things.

### Not to build early

Orbit, auctions, the regulator, finance and cascades are designed here only so their *shape* is known. None of them should be built before its act is next, and each arrives as data plus one rule wherever possible.

## 7. Verb check


128 jobs across eight acts, written in the eight job verbs plus say and decide: **carry** 29, **climb** 14, **fasten** 33, **run** 11, **connect** 28, **test** 37, **remove** 5, **clean** 6, **say** 55, **decide** 30. **Say** and **decide** carry most of the late game (auctions, contracts, inquiries, budgets), so a richer *say* (choices with consequences, people who remember) is worth investing in early; it's what doors and Jory already use. Physical work never goes away: climb, fasten and run are still the flagship jobs in Act 7.

## 8. Open questions (for an idea session)

- **A1. Where is Exchange 0?** Options: under Nez's exchange in Nadir; your first room on Main Street; somewhere you haven't built yet. Ties to N2 (is Nez who you become?).
- **A2. Does Nez fall, merge or become you?** Act 6 offers a merger; Act 7 settles it.
- **A3. How much of Farland is playable at 1.0?** D8 says 1.0 reaches undersea cables to other continents (Act 3–4). Suggest: Farland's near coast only, Nadir from Act 6.
- **A4. Do towns grow visibly** (new houses appear on the planet) or only as numbers? Visible is better and costs art.
- **A5. Is the launch first-person?** Suggest yes: you fasten the last stage and throw the switch, then watch from the beach.
- **A7. Say and decide.** D31 allows eight hands verbs. Are talking (say) and setting things on screens or budgets (decide) the two allowed non-hands actions, or should they be folded in somewhere else?
- **A6. Day length late in the game.** With a year-long planner, a day is mostly skipped. Fine, or should late acts change what a "day" is (a week per sleep)?
