# The wall: seeing the network and the tech tree

*Idea session, 2026-12-01 (D70). The owner: "we should have ingame visibility of it, at least at some point in the tech tree, can we see the tech tree in game? As a graph or tree structure? Maybe display it on a screen?" Two things go on the wall of your rented room, both paper in 1983, both worked under the crosshair (D51), and both growing into screens as the ages turn (paper → terminal → pin board → dashboard, the `TierStyle` ladder). Open question Q17.*

## 1. Today

You can't see the tree or the network as a whole. PIP's phone gives the next step (`Guidance`), the Almanac shows its pages one at a time, and the network is only what you can see standing in the street. The Act 5 pin board at Halden (D47, DC4 after launch) is the first network view designed so far.

## 2. The line plan (MAP1): the network, drawn by your hand

*Built 2026-12-03 (MAP1): over the desk beside the line rack; what was built and how it differs from below is in `archive/BUILD_PLAN_DONE.md`, how it works in `SYSTEMS.md`.*

A big sheet of paper pinned beside the switchboard: **the cable records of everything you've built**, drawn as you build it.

- **What's on it:** your exchange (the frame); main cables out to the pillar; distribution cables along the streets to the terminals on poles and pits; a lead-in to every house with a line, with the customer's name and port. The pole lines to the farm and the villages, the trunk to Eastgate, the microwave hop as a dotted chalk line, the ocean cable in blue. Its key uses the pin board's colours (brown copper, white dotted radio, yellow fibre, blue sea), so Act 5's board is clearly its grown-up version.
- **It teaches the shape of a real network:** a tree. The exchange is the trunk, then main cable, pillar, distribution, terminal, lead-in, socket. The legend names each level once (`GLOSSARY.md`). A fault high up the tree takes out everything below it; a fault on a lead-in takes out one house. The player sees why without being told.
- **It shows state on the object:** a red pin where a fault is reported, pencil grey for what's planned and not built, a tick on each line as it goes live.
- **Worked by the crosshair:** look at a line and PIP's phone says what it is ("Dot Brennan, Mill Row: lead-in from the Mill Row terminal, port 12, live since 3 March"). Nothing to click through.
- **Built from the sim, not saved:** `src/Telo.Sim/Net/NetPlan.cs` derives the plan from state on demand: switchboard positions, fitted sockets, pole lines, built projects, using `Places.LinkMedium`. It's the **network graph** `AGES.md` §6 asks for (places and links, each with a medium and an owner). The pin board (DC4), FX1's fault-finding by distance, and later routing all read the same graph. The paper rendering is a `WorldScreen` on a sheet on the wall.
- **Ages:** the paper plan (Acts 0–4); the Board's terminal prints the plant records (Act 2–3, after launch); the pin board at Halden (Act 5); dashboards (Act 6+, the Sight branch).

## 3. The memory wall (TREE1): the tech tree, as Nez's notes

You are Nez, living backwards, and PIP's Almanac is your own notes on the perfect way (D35). The memory wall is those notes pinned on the wall opposite the desk, with string between them: **the tech tree as a graph, in the world.**

- **Columns are eras**, left to right: 1983 to 2035. Each card is an Almanac page or a project. **String** runs from what a thing needs to what it opens (`requiresEntry`, `requiresProjects` in `projects.json`; `requiresEntry` in `products.json`; act gates in `acts.json`). Products hang under the page that opens them.
- **Its state is on the cards:** recalled pages and built projects are written up in your hand and ticked. What's open now is pinned with a red pin; it's the same thing PIP's "what next" line points to. What's ahead is a blank card with one remembered word and a year.
- **The far right is already written.** The 2035 column is in Nez's hand from the start: you know how it ends and not the way there. It's the job-chain method (D67) shown to the player, and a promise that there's more to come in early access.
- **Strange jobs** you've found are pinned down the side as postcards, ticked when done.
- **Worked by the crosshair:** look at a card and PIP's phone says what it is, what it needs and what it costs. Press E on a page's card to read it in your hands (it's the Almanac's own page, `HeldPaper`).
- **Honest note:** today's projects form one long road, each needing the one before, with pages as side roads. The wall will show exactly that. It becomes a real tree when the tech-tree track lands after launch (TT1–TT3). Its eight branches become the wall's rows, and Acts 6–7 fill in.
- **Built from content, not saved:** `src/Telo.Sim/Tree/TreeView.cs` lays out the cards and strings from content plus state (pure, tested once: every project and page is on the wall, and nothing is drawn twice). The paper is a `WorldScreen` on a cork board.
- **Ages:** the cork wall in your room (Acts 0–4); a copy in Halden's Planning Room (Act 5); a page on the Board's terminal in green text (after launch); a dashboard (Act 6+).

## 4. Where

Your rented room gets a cork wall opposite the desk (the memory wall) and the line plan beside the switchboard. ROOM1, the geometry lane's furnished room, leaves both walls clear and puts the keepsake shelf (`STRANGE_JOBS.md`) under the window. Both are fixed screens like the Board's terminal (`WorldScreen.CentreOn`, `Hands.cs`), read from standing, with big lettering.
