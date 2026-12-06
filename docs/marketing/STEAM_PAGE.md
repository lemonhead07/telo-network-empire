# Steam store page: draft

*Written 2026-11-26 for the owner to paste into Steamworks (store page and early-access questions). Pictures: `press/` (below). Plan and dates: `docs/LAUNCH.md`. Check every limit and field name against Steamworks when you fill it in.*

## Name

**TELO: Network Empire**

## Pictures (MK1)

All in `docs/marketing/press/`; `sheet.jpg` shows every one, numbered. Remade by `tools/press/make.sh` (`docs/SYSTEMS.md`, Developer tools). Which to use is owner question Q12. Steamworks' names for the slots, and the file for each:

| Steamworks slot | Size | File |
|---|---|---|
| Screenshots (5 at least) | 1920×1080 | `press/screens/*.jpg` |
| Header capsule | 920×430 | `press/capsules/header-920x430.jpg` |
| Small capsule | 462×174 | `press/capsules/small-462x174.jpg` |
| Main capsule | 1232×706 | `press/capsules/main-1232x706.jpg` |
| Vertical capsule | 748×896 | `press/capsules/vertical-748x896.jpg` |
| Library capsule | 600×900 | `press/capsules/library-600x900.jpg` |
| Library hero (no lettering, as Steam asks) | 3840×1240 | `press/capsules/library-hero-3840x1240.jpg` |
| Library logo (transparent) | 1280×720 | `press/capsules/logo-1280x720.png` |

## Price (D59)

**$19.99 (US)** in early access. Accept Steam's suggested price for every other region, Australia included. A **10% launch discount** for launch week (15–22 July, D77). Nowhere else sells it for less (the Ko-fi purchase is $20, `KOFI.md`).

## Short description (shown beside the main picture; 300 characters at most, this is 284)

> Wire your first phone line by hand in 1983, from a rented room with a plywood switchboard. Knock on doors, climb poles and hire help while the job itself changes, from screwdrivers to terminals to a humming data centre, on one small planet you can drive round in a quarter of an hour.

## About this game

> **Start with a screwdriver. End with a data centre.**
>
> It's 1983. You've rented a room above a shop on Main Street, screwed a sheet of plywood to the wall, and you have one customer, if you can get their line working. TELO is a first-person job sim and business game about building a phone network from nothing, on one small planet you can walk, drive and sail around.
>
> **The job changes as you play.** At first you do everything by hand: knock on doors, carry the ladder from the van, fit the socket, run the wire, and plug your customer into the switchboard. Then you hire Jory. Then the work arrives as tickets, then on a terminal, then as lamps on a rack in a data centre you built yourself.
>
> **Do it by hand**
> - A real switchboard on your wall: jumper wires, smudged name tags, a big TEST switch.
> - Installs at real front doors, poles planted one by one across the fields, odd jobs for the neighbours.
> - Bodge any step if you're in a hurry. It's quicker today and it'll come back to you.
>
> **Hand it over**
> - Hire staff and hand them tickets in person. They're right most of the time. The rest turns up weeks later as a fault at a house you've forgotten.
> - The evening rush: more callers than lines, engaged tones, and a rack of line cards to buy your way out.
> - Every improvement creates a new problem.
>
> **One small planet**
> - A town, its neighbour Eastgate, three villages, a market town on the headland and an island across the water: one world, on foot, by van or by ferry.
> - Every customer is a person with a name, a front door, working hours and opinions.
> - Somewhere out there is NezTel, the national phone monopoly. Motto: "Nez Ensures Zero-downtime."
>
> **In early access:** Acts 0 to 5, about 20 to 30 hours, from the first wire to lighting up the data centre that brings the whole network home.

## Early access questions

**Why early access?**
> The whole of early access plays from start to finish, and the planet keeps going after it: mobile masts, then much more. I'd like players' help with the pace and the money while the rest is built, because a game about a network should be shaped by the people on it.

**About how long will it be in early access?**
> About [12–18] months. *(Owner: pick a number you're comfortable with. Players forgive slow; they don't forgive silence.)*

**How will the full version differ?**
> More of the planet and its history (mobile masts and beyond), more staff to hand work to, more variety in every job, real models where some buildings are still simple shapes, translations, and controller support for Steam Deck.

**What is the state of the early-access version?**
> It's an early, alpha-stage build. Acts 0 to 5 are complete and play start to finish (20 to 30 hours). Keyboard and mouse, English only. Expect rough edges: the look, the models and the variety of jobs will keep improving in updates. Saves carry over between updates.

**Will the price change?**
> Yes: it's $19.99 in early access and will go up at 1.0. Buying in early access is the cheapest way in.

**How will you involve the community?**
> Through the Steam forums, a regular update every month or so, and a monthly letter on Ko-fi. Feedback on pace, money and what's confusing goes straight into the next update.

## Tags (in order; Steam weights the first ones most)

Simulation, Management, Automation, First-Person, Economy, Open World, Building, Retro, Low-poly, Singleplayer, Driving, Exploration, Funny, Relaxing, Atmospheric, Indie, Sandbox, Strategy, Immersive, Early Access.

*(Steam's tag list changes; pick the nearest it offers.)*

## AI disclosure (D54: said only here, where Steam requires it)

The owner's choice (2026-11-26): say how it's made only where it's required. That's this survey: nowhere else on the store page, Ko-fi or social posts. Steam's content survey asks whether players will see or hear content made with AI. Answer **yes, pre-generated**, with something like:

> TELO is made by one person working with AI tools. AI helped write the game's code and its in-game text and the scripts that build its 3D models, and some video in the trailer and clips is AI-assisted; the developer decides what goes in. No AI runs while you play.

*(Keep it true. The video line is there because the owner plans to mix video content; delete it if the trailer and clips end up being gameplay footage only. Today every model is built by a script in `tools/models/`, and LOOK2's textures will be too (`tools/textures/`). If anything else is ever made with an AI tool, add it here.)*

*Mixed video, one rule:* AI-made shots are fine for mood, titles and transitions, but anything that looks like gameplay must be the real game. Steam asks that store screenshots show the game itself, and players who feel misled by a trailer refund and review accordingly.

## Content survey notes

No violence, no sexual content, no real brands or people. The file area on the Board includes some copied software played as folk comedy (a solicitor's letter, then a fine); there's no real piracy instruction. No data leaves the player's computer.

## System requirements (draft; measure on real machines before launch)

- **OS:** Windows 10 or 11 (64-bit); Linux (64-bit)
- **Graphics:** a card that supports Vulkan (most from 2016 on); the game falls back to OpenGL if it can't
- **Memory:** 4 GB
- **Storage:** 300 MB

## Pictures (from MK1)

- **Capsules:** header 920×430, small 462×174, main 1232×706, vertical 748×896, library 600×900, library hero 3840×1240, library logo 1280×720 (transparent). *(These were Steam's sizes at the time of writing; Steamworks lists the current ones on the graphics page.)*
- **Screenshots:** at least 5 at 1920×1080. Lead with people and places, not menus: the switchboard with lamps lit, an install at a front door, Main Street at dusk, the pole line to the farm, the data centre at night.
- **Trailer** (MK2): 60–90 seconds, the first five seconds showing hands doing the work, no logo first.
