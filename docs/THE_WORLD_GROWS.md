# The world grows (D78)

*Idea session 2026-12-06. The owner: "When you think of gameplay think of in-game animations to show how the world is developing and how we can build on this over the timeline of the game, to increase population over towns and things getting more modern." This doc is the plan for that: what changes, act by act, how you see it change, and what it does to the game. Items GROW1, AGE1 and CREW1 in `BUILD_PLAN.md`.*

## 1. The rule

**Every act, the world you walk through has moved on, and you can see why.** Two things change: **more people** (houses go up, streets fill, far towns light up) and **newer things** (cars, roofs, shop windows, street lamps, what glows in a window at night). Both follow **your progress, not the calendar** (as D74 did for kit): the game's clock covers about a year of real days across Acts 0–5 (`DEPTH.md` §5, point 4), while the acts are labelled 1983 to 2010, so anything keyed to the date would never show.

Three ways a change may arrive, and only these (nothing pops in while you watch):

1. **Overnight, after the act's dream.** The first sleep of each act already dreams of the age ahead (D75). You wake and that age is here: the street has its new cars, Sol's window its new stock. The dream is the time passing.
2. **Worked by people you can watch.** A house is built by a crew over days; a removal van unloads; a fitter on a ladder swaps an aerial for a dish; a council crew in a cherry picker changes a lamp head. You can stand and watch, or come back later and find it done.
3. **Because of you.** A house you connect shows it (the lead-in; the modem's light in the window at night). A town you serve well grows; a town you let fall behind empties (FOR SALE boards, a van moving a family out, a dark window).

## 2. What the world shows today

- **The town never grows.** 86 named households in `lots.json`, the same from 1983 to the data centre. Far towns are numbers that sign up ("Millbrook: all 400 signed up", `ProjectRules.Day`) with no house added or lit for them.
- **Nothing ages.** Every car, roof aerial, phone box, street lamp and shop window is the same in Act 5 as in Act 0. The only things that look newer are your own projects (cabinets, masts, Halden).
- **Already moving:** windows light when someone's in (D24), the night and dreams (D75), lamps at dusk (LAMP1), the modem ladder (DP3) and old towns losing lines to NezTel (DP6), both told in words, not seen.

## 3. Act by act

What the town and villages look like at the start of each act (the dream's morning). Fictional names only, no brands.

| Act (years) | More people | Newer things |
|---|---|---|
| 0 (1983–85) | Main Street, Church Lane, Mill Row; two empty plots with FOR SALE boards | Aerials on every roof; boxy saloons and estates; sodium lamps; the red phone box; Sol's window: valve radios, a colour TV, a push-button phone |
| 1 (1985–89) | The empty plots built on (a crew, then a family moving in); the first plots on a new lane | A video recorder and a home computer in Sol's window; hatchbacks; the phone box takes cards; the first green modem light in a window at night |
| 2 (1989–95) | A short new lane of four or five houses; Millbrook's market street fills | Dishes on a few roofs; rounder cars; NezTel's vans in new colours; the big mobile "brick" in Sol's window |
| 3 (1995–2001) | A second lane; villages get one or two new houses each | Blue monitor glow in most lit windows; Sol's window: beige PCs and boxed modems; a bus shelter with a poster |
| 4 (2001–07) | Larkfield Estate's first close (`AGES.md`, Act 4); conservatories and extensions on old houses | Aerials come down, dishes go up; the phone box is taken away on a lorry; flat TVs and laptops in Sol's window; a router's lights in windows |
| 5 (2007–10) | The estate's second close; the town edges toward Halden | White LED street lamps replace sodium (a crew does it over a week); touchscreen phones in Sol's window; solar panels on some roofs |

## 4. The gameplay in it (the depth rules, `DEPTH.md` §1)

- **New households are new work** (R6, R8). Each house that goes up is a named family who wants a line once they've moved in: an install, the standard, the job sheet, like any other. That puts hands-on jobs back into Acts 3–5's idle days, which is the gap D77's extra months are for.
- **Growth follows service** (R5, R3). A town grows when its lines are good (satisfaction, no open faults) and its kit is current (D72: on the newest ladder step, or one behind). A town two behind stops growing and, with DP6, empties: the FOR SALE board and the removal van are DP6's lost lines made visible (R10: choices show later, as people). The lever is the town's upgrade, which already exists.
- **The brake on money** (R3). New houses add income, and a year into Act 6 the test seed is already at $298.9k of its $300k cap. So growth is capped per town per act (a few houses, not dozens), new families want the current modem (dear, R7), and each lane's plots wait on a project (a lane needs its street box, an estate its cabinet).
- **Modern is something you read** (R4). A street of aerials and dark windows at night is a street behind; a street of dishes and router lights is yours and current. No number on a screen needed.

## 5. How it's built

- **The sim decides, the game shows** (non-negotiable). GROW1 adds `Town/Growth.cs`: each plot in `lots.json` (`"plot": true`, its lane, `"after"`: an act or a project) moves through stages (pegged, footings, frame, roofed, sold, moved in) one per few days while its town qualifies, from the seed (`DetRng`); a moved-in plot becomes an ordinary household (new IDs, never renamed). State: `GameState.Plots` (saves bump with a migration). The script player must still pass, on several seeds.
- **The age is the act.** AGE1 adds `content/ages.json`: for each act, which variant each kind of thing shows (`car`, `roof`, `lamp`, `phonebox`, `solswindow`, `windowglow`, `nezvan`), so a new age is a line, not code. The game swaps variants on the act's first morning (or while the dream plays), and per house by a stable hash so a street changes unevenly (some early, some late), never all at once.
- **Animations are simple and code-driven:** no skeletal rigs. Crews are the existing people figures with looping tweens (hammer up and down, carry a box from van to door, a ladder raised), plus moving parts on props (the cement mixer's drum, the cherry picker's arm, a door opening). Sound from the existing synth (EA7): hammering, the mixer, a van's tailgate.
- **Placeholders first** (D15): scaffold, footings and the removal van start as `LowPoly` boxes; Blender models follow in the geometry lane.

## 6. Order

1. **AGE1, the world ages with the acts** (geometry lane, now: it's free and the change is mostly models). The era variants of §3's things, swapped after each act's dream. The demo's Act 0 is unchanged.
2. **GROW1, towns grow** (gameplay lane). Plots, stages, new households, growth from service, FOR SALE when a town falls behind. Keyed from Act 1 on, so the demo is untouched. Default: before EA4 in D77's list, after the playtest's fix pass (Q32).
3. **CREW1, crews you can watch** (geometry lane, after AGE1): the builders, the removal van, the dish fitter, the lamp crew, as animations on the stages GROW1 and AGE1 already have.
4. **After launch:** far towns grow their own houses (with RD3's town recipes); traffic on the roads that thickens as towns grow; Act 6's world (phone masts on roofs, everyone looking at a phone).

## 7. Questions (`OWNER_QUESTIONS.md`)

- **Q31: does the date follow the act?** Today the phone's date stays in 1983–84 for all of early access while the acts say 1983 to 2010, so flat TVs would show up in 1984. Default: the look follows the act and the date is left alone for now; moving the date with the acts touches the Almanac's "years early" rule and needs its own gameplay session.
- **Q32: GROW1 before or after EA4 crews?** Default: before, right after the playtest's fix pass, because it shows the world developing and fills the same idle days.
