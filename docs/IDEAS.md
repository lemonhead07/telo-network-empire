# Ideas

*Curated backlog of unbuilt ideas and rough edges. During dev sessions, push raw new ideas straight to **`agent-board`** (`tools/board.sh post idea ...`) so parallel chats see them immediately without merge conflicts; fold durable ones here during idea sessions (`docs/SESSIONS.md`). Pruned 2026-12-16: shipped items (AGE1 glass, SHOP1 shelves/order form, ROOM2 Yard/front door/ferry, IW3 marks, DC2–DC9b, SB1–SB4, YR1, GEAR1 pager/gear/BMX/van/HQ, WORLD-PACK1–2 gym/street life/landmarks/motor launch) and superseded branch notes were removed.*

## Inbox (unbuilt rough edges & small wins)

### Gameplay & Systems
- **Street faults' leftovers (FX1):** add the other fault kinds the needle names (`dis`, `short`, `cross`, `earth`, `noisy`) with distinct fixes; tone-and-probe for drifted records; sectionalising at the Eastgate pillar; lineman/crews taking street faults at 85% accuracy; Board evening callers skipping dead homes; TDR catalogue tool displaying distance in metres.
- **Install types' leftovers (JOB1):** work steps directly on house walls/sockets (key system box on pub wall, filter per room socket) instead of the rug box; Act 4 Wi-Fi survey & fibre install; player-chosen install variants (e.g. second line vs fax switch); pace-check Acts 2–3 order density.
- **Fit's leftovers (FIT1):** test set usable at house socket and street pillar (not only frame); record needle reading on the job sheet; teach staff to de-load before fitting broadband; re-gauging long lines; readings for lines on other exchanges; coil/pair-gain icons on the line plan (MAP1).
- **Catalogue & shops leftovers (CAL1):** market shortages/strikes emptying a shelf for weeks; show Sol's box count on counter modems; Yard drum racks & tool wall as physical stock shelves; warranty returns & product recalls (batch of bad sockets); certificates/courses at the Trade Counter (fibre splicing).
- **Repairs & job sheets leftovers (HO4 / IN3 / IN2 / IN1):** indoor business faults (pub, surgery, Sol's); save mid-repair state across reload; pick up and leaf through stacked job sheets on the spike (`HeldPaper`); callbacks as rail tickets staff can take; stars on orders & odd jobs; closer hand view for small socket screws; persist standard points per customer across save/load.
- **NezTel & competition leftovers (DP4 / DP6):** read NezTel leaflets & council notices in hand (`HeldPaper`); local newspaper notices; second bot policy matching NezTel's price cut end-to-end; Act 6 spectrum auction.
- **Storms & weather leftovers (DP5):** visible rain & lightning; room window pane tracking sky/night instead of fixed blue; broken branch hanging on downed lead-ins; evaluate first-storm defect pile-up in playtest (optional cap or age threshold).
- **Pace & daily flow leftovers (TIME2 / DP2 / EA2b):** stop home 4× speedup at bedtime (or when a message/fault/call arrives) if playtest shows accidental collapse; decide whether planned timesheet jobs should stay locked to player vs Jory; remote answering-machine check from phone boxes or desk fax/terminal ordering from Gorse's Yard (cuts repetitive Act 3–4 drives); Yard lorry delivery fee/booking & crane lifts for Halden heavy kit; Act 2 cash-tight hint suggesting odd jobs; `Guidance` priority for Act 0–2 pages.
- **Progression choices (TREE1 / DEPTH):** loosen linear `requiresProjects` chains (e.g. build villages or weather station in either order) once tested across multiple seeds; hurry a crew with overtime pay (halves wait, adds latent storm defect risk).
- **Data Centre & fleet ergonomics (DC2 / DC9 / EA3b):** raise Halden's loading-bay roller door for the van or make `dc.trolley` carry two boxes at once; draw glowing night roof lights along DC4's actual pin-board strings with far-end beacons; rooftop cooling fans & night-shift smoking spot; ferry fare/timetable/storm cancellations (now balanced nicely against WORLD-PACK2's Motor Launch!); Act 6+ Farland expansion / second island for Meridian.
- **Living town & audio polish (EA2c / EA6 / EA7):** chat with street walkers (take complaints, book visits, poach NezTel customers); non-blocking background passers-by so streets feel busier without hurting cash floors; evening pub/stroll window (18:00–20:45, re-check Act 6 cash cap); separate Sfx/Amb volume sliders in Settings; confirm prompt before overwriting save slot; key rebinding; additional ambient sounds (other people's footsteps, passing cars, terminal hum, rack fans, rain, van radio).
- **Maps & satnav unlock (owner idea, 2026-11-26):** 1980s paper road atlas + van trip meter → later satnav once recalled in Almanac, shortening travel gaps or showing dashboard route guidance.
- **Player-laid install routes (owner idea, 2026-11-30):** freehand placement of drop wire, junction box and interior cable run where clip spacing & indoor/outdoor cable choice create natural physical defects.

### Geometry, Models & Visuals
- **Remaining code-built stand-ins (`FALLBACK code`):** `sw.bell`, `sw.cord-shelf`, `staff.grace` (needs collision), `room.keepsake-shelf` & 9 keepsakes (`keep.*`), `piece.*` verb/work-point pieces, `road.sign` / junction fingerposts, `room.wall-clock` (with ticking sound), `room.tea-chest`, `room.line-plan` & `piece.red-pin`, `room.cork-wall` & `piece.card`/`piece.pin`, `kit.modem-14k` / `kit.broadband-modem` / `kit.line-filter`, `site.churchyard-terminal` + a church on Church Lane, frame punch-down tool & strip box.
- **Environment polish:** split garden meshes (`TownDressing.Garden`) so brick walls, wood fences, hedges and paving each take their own LOOK2 surface; vertical wood-grain option for upright poles/legs; furrowed/earth-shader farm fields; kerb/hedge around Act 4 broadband cabinet (`proj-dslam`); gravel yard aprons at farm & Halden road gates; Halden coastal sea wall / tide gauge; village landmark footpaths; 5th/6th house interior layouts & animated doors; terrain chunk LOD if weak PCs struggle; fix `site.pole-stack` stray wire & multi-span pole sag; back-garden fence collision/stiles; subtle nameplate plaque replacing raw door text.
- **Marketing & film polish (MK2 / DR1):** store page & devlog copy using owner's framing (*"semi open world adventure, automation, construction, logistics company building game with educational and historical parts"*); record the 4 remaining dream clips; dream sound additions (bent dial tone, distant phone); brighter distant town glow in `dream-lit`; smoother `poles` clip & slower bot filming pace.

## Shaped (talked through, design docs exist — post-launch or on-demand)

- **Contracts & Founder's Desk** (`docs/DEPTH.md` §5 Options A & C): commercial tenders, multi-build choices, bank loans, bidding against NezTel.
- **Balance is staying modern** (D72): rising upkeep per line as kit ages, customer expectation drift, hardware ceilings, price decay curves.
- **Number Please — subscriber-to-subscriber cord board** (D66 Option C): named households ringing each other through your board with snippets of local gossip (pairs with Act 2 voice services).
- **Tech tree & hand-off ladder** (`docs/TECH_TREE.md`): 8 branches × 4 tiers, 96 tasks (`TT1–TT8` in `AFTER_LAUNCH.md`).
- **Shop days & Clue Card** (`docs/SHOP_DAYS.md`, D45 provisional): `SD3–SD10` in `AFTER_LAUNCH.md`.
- **The Ages (Acts 6–7)** (`docs/AGES.md`): mobile network (`EA2d` masts already previewed), orbit/satellites (`modern.py` models waiting), Nez/Blackout finale (`docs/BOOKINGS_AND_NEZTEL.md`).
- **Model variety & twists** (`docs/MODELS_AND_VARIETY.md`, D30–D33): plain/old/bodge takes and job twists for switchboard, pole lines, odd jobs and products.

## Parked

- **Git history PNG purge:** CU3 stopped repo growth (`docs/img` 127 → 14 MB), but rewriting history to shrink the ~140 MB `.git` folder waits until no PRs are open.
- **Localisation tables (Q29):** English-only through Early Access; extract strings post-launch when translations are ordered.
