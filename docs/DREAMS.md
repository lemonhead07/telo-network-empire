# Dreams: the night, and remembering what's ahead (D75)

*Idea session, 2026-12-04. The owner chose: a short night on every sleep, and a full dream of the age ahead on the first sleep of each act; built in the geometry lane's spare week of 11 Jan, so the demo has one and the trailer can use them. Item **DR1** in `BUILD_PLAN.md`. Open: Q24 in `OWNER_QUESTIONS.md`.*

**The owner's words:** "a bunch of 'dreams' that play while the player sleeps … like a cutscene of sorts … what could we do to show off the game visually … the player is not going to be able to trigger it by themselves, it is only planned visuals … I feel like it will make the game way more premium."

## 1. What we found

- **Sleeping is instant today.** E on the camp bed and the date changes (`GameRoot.cs`, the bed: `Sim.RestUntilNeeded` or `PhoneRules.SendNight`). No night, no morning, and a rest of several days shows only as PIP's "4 days went by". By the polish bar (`POLISH.md` §1) that is a gap whether or not there are dreams.
- **You sleep a lot later on.** Measured 2026-12-04: in Acts 4–5 about two days in three end in "quiet day, sleep". A full dream every night would wear out in an evening, so they must be rare.
- **The player is mostly built.** `Dev/Clips.cs` (MK2) already plays a scripted camera through the live world (cut, turn, walk, fly, the hour), hiding the floating captions. And every project's finished model is already in the world, hidden until it opens (`ProjectSiteView`), so a dream can show the future without rebuilding the world: show a site built for the length of the dream, then put it back.
- **The story asks for it.** You are Nez, living backwards (D35); PIP's Almanac is your own notes; the memory wall's cards for what's ahead carry one remembered word (TREE1). Dreaming of the next age *is* remembering it.

## 2. The options

| | What | Cost | Verdict |
|---|---|---|---|
| A | **Just the night**: a few seconds of night through the window on every sleep | About a day | Closes the gap, shows nothing new |
| B | Night + **your own network**: milestone dreams fly over what you built since the last one | One session | Always true to your save, but shows places you've seen |
| **C** | Night + **the age ahead**: the first sleep of each act dreams that act's finished work, and one glimpse further | One session, maybe two | **Chosen (owner, 2026-12-04)**: a tease of what's coming, the story's own logic, and real-game trailer shots |
| D | Comedy anxiety dreams: the frame grows to the ceiling, every phone rings at once | Most work per dream (hand-staged spaces) | Parked: a fit for strange jobs later (§7) |

How often: **once per act** (owner), plus the night the data centre's board is lit, where early access ends: seven dreams. When: **the week of 11 Jan** (owner), the geometry lane's spare week, the week before MK2 records clips.

## 3. The night (every sleep, 3–5 seconds)

1. **You lie down.** E on the bed: the view sinks to the pillow, turned towards the window (about 0.6 s).
2. **The night goes by in the window.** The sky runs from now to the hour you wake; the street's warm windows (`TownBuilder`: someone is in and it's dark) go out one by one; the stars turn. A rest of several days (`RestUntilNeeded`) runs that many nights, faster, capped at 5 s: the sun and moon flick across and the days are seen going by. PIP's "4 days went by" stays on the phone.
3. **You wake.** Morning light; the view sits up and is yours again.

Any key skips straight to 3. If tonight has a dream it plays between 1 and 3: the window dissolves into it.

## 4. A dream (30–40 seconds)

- **Shape:** out through the window; 2–3 shots of **what this act builds**, shown finished in the real world at night or dusk; **one glimpse further ahead** (a place from the next act, drawn as a see-through ghost: remembered, not yet there); then back in through the window, coming to rest on that place's **card on the memory wall**, which now has a small pencil moon (dreamt). Then the dawn of §3.
- **The look:** the real world and its real models, never new art (D54: anything that looks like gameplay is the real game). Dream light: thicker haze, cooler shadows, lit windows and lamps blooming warm, soft focus at the edges of the view, a slow, easy camera. The floating captions are hidden, as in clips.
- **The sound** (synthesised, EA7): a slow pad built from the line's hum, a dial tone bent low, a phone ringing two streets away; under it, faintly, the sounds of the places it passes.
- **No words on the screen.** The morning text on PIP's phone carries one wry line ("You dreamt of Millbrook again. You've never been to Millbrook.").
- **The camera stays yours in spirit (D51):** the mouse turns your head a little (up to 20°) as the dream drifts on. Any key wakes you.
- **Once per save.** Settings has **Dreams: on / off** (some players feel sick at a moving camera); off, every sleep is the night of §3.

## 5. The seven dreams

| Dream | Plays | Shown finished (the act's work) | The glimpse ahead (a ghost) | Comes to rest on | Hour |
|---|---|---|---|---|---|
| `dream-act0` | The first sleep of a new game (the demo has it) | Church Lane's poles and wire (`proj-church-poles`); every window on Main Street and Church Lane warm, as if all connected; the frame full of jumpers | Over the ridge: the microwave tower and its red light (`proj-microwave`), then up until the planet's curve shows | `proj-microwave` | 21:30 |
| `dream-act1` | First sleep of Act 1 | The Eastgate pillar; poles out to Wrenfold and Kettle Cross; the reading room's terminal glowing green | Millbrook's exchange hut (`proj-millbrook`) | `proj-millbrook` | 21:18 |
| `dream-act2` | First sleep of Act 2 | The microwave hop over the ridge; Millbrook; the weather station on Highmoor; the modem bank's lights | Kestrel Point's landing station and the sea towards Farland (`proj-landing`) | `proj-landing` | 21:36 |
| `dream-act3` | First sleep of Act 3 | The cold store's servers; Kestrel Point; the cable reel at Farland; the ferry crossing at night | Farland's city exchange (`proj-farland-city`) | `proj-farland-city` | 21:54 |
| `dream-act4` | First sleep of Act 4 | The fibre ring round the bay; the broadband cabinet; Farland city | Halden Flats: a bare slab under the stars (`proj-dc-slab`) | `proj-dc-slab` | 22:12 |
| `dream-act5` | First sleep of Act 5 | The hall on Halden Flats lit, the cold aisle, the core rack, the routes home glowing from the roof (`Halden.cs`) | The first cell mast on the ridge, its red light blinking (`proj-first-mast`) | `proj-first-mast` | 22:24 |
| `dream-lit` | The first sleep after the board is lit (`proj-dc-lit`): the night the early-access card says "for one night, nothing is broken" | Every town lit, from above | Cell masts along the coast (`proj-cell-sites`), then up past them: a satellite (`space.satellite`) crossing the planet's night side | The 2035 column of the wall | 23:30 |

Hours are the game's clock, where the sun sets at 21:00: they were first written as 19:30 and 20:00, which is still afternoon light there (changed in DR1b). Places must look finished: if a `--shot` of a place still shows labelled boxes on the day, the dream cuts away before it.

## 6. How it's built (DR1)

- **Data:** `game/content/dreams.json`: `id`, `when` (an act id, or a project id for "after it's built"), `hour`, `built` and `ghost` (project ids shown finished or see-through for the dream), `card`, `morning` (PIP's line), and `steps` in the clip format (`cut`, `turn`, `wait`, `fly`; a `drift` step if `fly` reads as a plane rather than a dream). `ContentDb.Validate`: `when`, `built`, `ghost` and `card` exist; one dream per `when`.
- **Sim:** `Telo.Sim/Town/DreamRules.cs`: `Tonight(state, content)` is the dream for the current act (or the latest built `when` project) not yet dreamt, never an older act's; `Simulation.Dreamt(id)`; `GameState.Dreamt` (saves v34; old saves count every dream up to their act as dreamt). PIP's morning line through `PhoneRules`. The script player never dreams.
- **Game:** the path-playing half of `Dev/Clips.cs` moves to a shared player (`game/scripts/Dream.cs`), so `--clip` and dreams run the same steps; `TheNight.cs` (partial `GameRoot`) is the night of §3 around it. Sites are shown built through `ProjectSiteView.Sync` and put back on waking; Halden's hall through `DataCentre.cs`'s own stages. The dream light is an environment and camera-attributes swap, the sound a new `dream.pad`.
- **Recording:** `--clip=dream:<id>` plays a dream for `tools/press/make_clip.sh`, so MK2 has seven real-game clips.

## 7. Kept out for now

- Replaying a dream by taking its card off the memory wall.
- More dreams: after big projects or strange jobs (the comedy dreams of option D fit strange jobs: the Ghost of Church Lane's wet joint as a nightmare).
- Dreams for Acts 6–7: each later act adds its own when it's built.
- Music beyond the synthesised pad; any voice.
