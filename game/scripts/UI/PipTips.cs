using System.Text.RegularExpressions;

namespace Telo.Game.UI;

/// <summary>
/// PIP talks while you work: one short line on the phone in your hand the first time you do each thing, at the moment you do it.
/// These are hints, not rules, so they live with the presentation. Each is said once per session. Only on the phone (IW1).
/// </summary>
public sealed class PipTips
{
    private readonly HashSet<string> _said = new();
    public PipTips(PhoneView phone) => Phone = phone;

    private static readonly Dictionary<string, string> Lines = new()
    {
        ["hello"] = "…I'm PIP. I'm the handset on your desk. I'll speak up when something's new. Start with the answering machine.",
        ["customer"] = "A customer. Their house has the ▼ over it. Everything you need is on the van outside.",
        ["demo"] = "That's the demo done. There's a card on your desk, propped on the answering machine. Read it, then carry on as long as you like.",
        ["dclit"] = "Every light on the board is on. There's a card for you on the night-shift desk in the Planning Room. And the roof has a view tonight: the ladder's round the east side.",
        ["roof"] = "The roof. Every lit window out there is somebody on a line you built. E on the ladder top to go back down.",
        ["project"] = "A project: something you build that opens the next part of the game. Each step needs kit from the van. The signboard says what's next. Most take a few days around your other jobs.",
        ["yard"] = "Parts bought. The crate's roped on the van's roof rack: drive it to the site, carry it over (two hands) and unload it there. Nothing starts without its parts.",
        ["lorry"] = "Too big for the van: the Yard's lorry takes it to the site first thing on their next working day. Do something else till then.",
        ["booked"] ="Jobs on tomorrow's timesheet ask the customer to be in. They ring back overnight: by morning it's booked, and they'll stay in for you, even if they'd normally be at work. Don't stand them up.",
        ["jobclock"] = "On the job: the clock moves as the work gets done, not by itself, so there's no rush. Walk off and it runs on; leave town and they'll give up for today. A booked job done with no bodges earns a tip.",
        ["termination"] = "At the junction box and the socket you terminate the pair: screw each wire down under its terminal. Hold E and let go as the screw seats: the head goes flush, a click, the driver goes quiet. Early is loose. Late nicks the wire. Shift+E is twice as quick, and so is the moment.",
        ["termination-done"] = "Nobody will tell you how that went. The handset will, or the weather.",
        ["shaky"] = "Your hands are shaking. Tired, the moment a screw seats goes by quicker. Sleep.",
        ["bedtime"] = "It's past ten. Every minute you stay up comes off tomorrow. At two you'll fall asleep wherever you are.",
        ["tired"] = "You're short of sleep. Everything takes longer, and your hands slip. A night in bed by ten pays some of it back.",
        ["van"] ="W and S to drive, A and D to steer, E to get out. Roads are twice as fast as grass.",
        ["carry"] = "One thing in your hands at a time. G puts it down. Anything within a few steps of you counts as 'to hand'.",
        ["install"] = "They've let you in. Yellow markers show the work: outside wall first, top to bottom, then indoors.",
        ["step"] = "Hold E to do a step properly, and keep holding to carry on to the next. It takes as long as it takes.",
        ["standard"] = "The pale marks are the standard: more clips, a drip loop, a sealed box, wall plugs, the spare pair, a second screw, staples every foot. A few minutes each. Read the house first. Bent aerial: wind. Green stain: rain. Cracked render. A trike by the door. Do what it needs; skip what it doesn't.",
        ["standard-done"] = "Nobody will ever notice that. That's the point of it.",
        ["jobsheet"] = "They looked it over and signed: stars and a line. They can only judge what they can see: a clip, a screw, a staple, whether you tried the phone, whether you took all afternoon. What's under the cover they'll never know. The weather will. Take the sheet; it goes on the spike on your desk.",
        ["callback"] = "A sheet on the spike has a complaint on it. That's a callback: go back with the toolbox and put it right before it breaks. They'll be surprised. Surprised is good.",
        ["modem"] = "Modem's in. Lift their telephone and listen before you sign the job sheet by the door.",
        ["nodial"] = "No dial tone. One thing you fitted is bad. Its marker is back: redo it and test again.",
        ["dial"] = "Dial tone. Sign the job sheet by the door and collect your kit.",
        ["signed"] = "House done. The line is still dead until you jumper it at the switchboard in your room.",
        ["switch"] = "The switchboard, or the frame as the trade calls it. Left: each street's cable, a pair for every house, on strips. Right: the Board's numbers, eight to a module. The card in the clip says whose pair goes to which number. A jumper off the reel joins them.",
        ["ties"] = "Word of mouth: they ring someone who's already yours. Everyone rings a few people most (the shop and the pub, everyone), and a line's happier when the people on the other end are yours too. The notebook has a page for each street: who rings whom.",
        ["oddjob"] = "One subscriber. That won't cover rent. A neighbour has an odd job: look for the $.",
        ["knock"] = "Cash in hand. Customers won't all ring you: go and knock on a door.",
        ["free"] = "You know the round now. The phone will start ringing by itself, and my Almanac and your notebook are open on the desk.",
        ["nomodem"] = "No modems left. Sol's Electronics, east end of the street: the counter window.",
        ["canhire"] = "Four paying customers. You can afford help. The notebook on your desk has the hiring page.",
        ["hired"] = "Jory Pike starts in the morning and waits at your door from eight. Jory only works on tickets you hand over: take one from the rail on your wall, walk out, and give it to them. Two a day.",
        ["repair"] = "Lift their handset first: dead. Then follow the line out from the socket: the socket, the cable along the skirting, the junction box, the lead-in. Check each part until one says it's the trouble, redo that part, and listen again.",
        ["repair-found"] = "There it is. Redo that part, then listen at the handset.",
        ["repair-done"] = "Dial tone. You'd think they'd be more grateful. They are, a bit.",
        ["fault"] = "A fault. Someone's line has gone bad. Take the toolbox to their door, the one marked !",
        ["sol"] = "Nobody rings you about kettles any more: Sol's taking the town's repairs in at his counter. There's a card in his window. You've a phone company to run.",
        ["solfault"] = "That fault is one of Sol's repairs come back. Sol says it's the phone company. It's your line, so it's your job: the toolbox, and the door marked !",
        ["pole"] = "First pole in. A pole line is days of work, not an afternoon: put a few up between other jobs and they stand where you left them. String each span with the drum and the ladder from the blue marker.",
        ["oddstart"] = "They've let you in. The patient is on the rug. Toolbox first, then E your way through it. R is a thump.",
        ["thump"] = "A firm thump and a confident nod. They'll pay. They'll also remember.",
        ["linedone"] = "The farm has dial tone. The county has paid its rural lines grant, and the whole town has heard who built it.",
        ["engaged"] = "Last night someone rang the Board and got the engaged tone. The lamps beside your frame are its lines in. Two is not enough for this many people.",
        ["card"] = "A line card. It's on the van's tailboard. Carry it in and slot it into the rack beside the switchboard.",
        ["cardfit"] = "One more line in from tonight. Watch the lamps around seven. It also costs rental every month.",
        ["cap"] = "Four lines is all a home-made board can answer. There's a page in my Almanac about rolling calls across more: hunt groups.",
        ["almanac"] = "You've outgrown this chapter and the world hasn't caught up. My Almanac has the page. Recall it early and you start ahead of everyone. It costs Archive, and the world notices.",
        ["headstart"] = "You're ahead of the calendar now. When other companies come, and they will, they start from the day the world finds out.",
        ["pager"] = "Your technician left you a pager. It beeps when something needs you, wherever you are.",
        ["order"] = "This one isn't a repair, it's a sale. Fit it step by step, then show them how it works. Some of these add to their bill every month.",
        ["catalogue"] = "People who already have a line start wanting things to go with it. Extensions. Answering machines. It all goes through you.",
        ["terminal"] = "That's the Board's own terminal, on the table by your desk. Sol found it in a skip. Number keys, like a proper sysop. New callers wait there until you let them in.",
        ["files"] = "People upload things to the Board. You decide what goes on the shelf, what stays under the counter, and what goes in the bin. A good shelf brings more callers.",
        ["mail"] = "Act one. Boards have started swapping mail overnight over long-distance lines. Run the call every night at the terminal. It costs by the minute.",
        ["nomail"] = "No mail tonight means no mail tomorrow morning. People notice by the second day.",
        ["tobi"] = "Tobi Okafor keeps asking to help run the Board. There's a page for it in your notebook.",
        ["quest"] = "A strange job. Nobody's paying by the hour and it never holds up the real work: it waits till you've a gap. Your notebook has it under Strange jobs, with where to go.",
        ["questlist"] = "Her list is in your notebook, on the Strange jobs page. Wet nights, every one.",
        ["questchoice"] = "There's no wrong answer. Each one costs something different, and the lane will remember either way.",
        ["questrug"] = "On the rug, the same as an odd job: toolbox, then E your way through it. No thumping this one: it's the whole point.",
        ["questwrite"] = "Write it up while it's fresh: the notebook on your desk. What really happened, in a few lines. That's how you learn the trade.",
        ["keepsake"] = "Written up. The keepsake's on the shelf under the window. Look at it and the field note comes back.",
        ["solicitor"] = "A solicitor's letter about the file area. The Board has never been more popular. Those two facts are related.",
        ["ticket"] = "Ticket on your clipboard. Hand it to Jory in person. No ticket, no work, and no pay either: they're paid by the job.",
        ["given"] = "That's theirs now. It'll be done by the end of their working day. You'll find them standing outside the house they're on.",
        ["people"] = "Folk pop out: to Sol's, or round to a neighbour's. Look at someone to see who they are. The disc over their head is amber if they're on your line, blue if they're on NezTel's, and the face is how they feel about it.",
        ["hours"] = "People keep hours now you know the round. A car on the drive or a lit window means someone's in. Most families are out from nine to five.",
        ["payday"] = "Friday. Pay day. It's on the calendar by your bed, along with rent day and who is off.",
        ["tolet"] = "1 Main Street is to let, at the east end of the far row. With a depot your staff collect their own tickets each morning and go on a weekly wage.",
        ["depot"] = "Keys to 1 Main Street. From tomorrow nobody waits at your door: tickets go from the rail to the depot on their own.",
        ["probe"] = "That pair sang: the tone on their line came through. It's written on their card now.",
        ["badport"] = "Red: that number is dead, a fault in the module. Put them on a spare, S1 or S2, or hold E on it to mend it (half an hour).",
        ["hotwire"] = "Straight across the face, no rings. It'll carry a call today, until somebody's sleeve catches it. I've made a note of the date.",
        ["pulled"] = "That wire was somebody's telephone. They've gone dead. Put it back and throw the switch.",
        ["reseat"] = "Pushed home. That was going to be a fault in a few weeks, and now it isn't. Worth a look whenever Jory's been at the board.",
        ["thrown"] = "Lamps on. Those lines are live, and they've paid to be connected.",
        ["thrownbad"] = "Not all of them lit. Dark means a wrong number or a dead one. Two blinking red means crossed: someone can hear a stranger.",
        ["evening"] = "The Board's ringing. Take a cord from the shelf under the rack and plug it into the port whose lamp is flashing. Go to bed and it rings on without you: no harm done.",
        ["through"] = "Through. When their lamp flickers they've hung up: pull the cord, or that line stays busy.",
        ["quietport"] = "Nobody was ringing on that port. The cord sits there keeping its line busy until you pull it.",
        ["cordpull"] = "Cord back on the shelf. That line's free for the next caller.",
        ["cutoff"] = "They were still talking. You've just hung up on them. They'll mention it.",
        ["grace"] = "Grace Okafor has the board from six till eleven, with her knitting. She pulls most of the cords. Most.",
        // storm days (DP5): the radio warns, the weak things break first, a town can be cut off
        ["storm"] = "Storms find what was done in a hurry. Anything clipped quick, anything two modems behind: it'll be on tomorrow's list. Nothing to do tonight but make sure the toolbox is in the van.",
        ["stormafter"] = "The morning after. The list is in order of who loses most while they're off: businesses, then shops, farms, houses. You don't have to follow it, but they'll know if you didn't.",
        ["towncut"] = "A whole town cut off. Every day it's down its lines don't pay, and a few give up and go to NezTel. Toolbox, then the site: test, find it, test.",
        ["oldtown"] = "That's NezTel's leaflet. They've put broadband into a town you left on dial-up, and every week a few more of its lines go to them. Build its upgrade at the exchange and most of them drift back. Or don't, yet. Your call which town first.",
        ["polefee"] = "A council notice. NezTel can't beat you on the street, so it's trying the town hall. The councillors are the pubs and shops and the surgery: anyone on your line with nothing to complain about votes no. Fix their faults before the vote.",
        ["pricecut"] = "NezTel's cut its price in one of your towns. Match it in the company notebook and every line there pays less, but they'll give up sooner. Hold yours and some of the town walks. Neither's free. That's the point of a price war.",
        ["loyalty"] = "NezTel's van is working one of your streets with a loyalty deal. Anyone with a fault or an old modem will listen. The street's page in the notebook says who's grumbling.",
        ["lineman"] = "Merv takes the house faults. Hand him the ticket from the rail, the same as Jory. He's right most of the time. When he isn't, you'll hear about it in a few weeks.",
        ["closed"] = "Road closed. The council is resurfacing it. Nobody has seen the council.",
        // the trade's words (WD1, D68, docs/GLOSSARY.md): each said once, the first time you do something named with it (Spot)
        ["w.drip"] = "A drip loop: the lead-in dips below the box and comes up into it, so the rain drips off the bottom of the loop instead of running in.",
        ["w.plug"] = "Wall plugs: plastic sleeves in a drilled hole, so a screw holds in soft render.",
        ["w.jobsheet"] = "The job sheet: what was done at the house, signed by the customer. Their stars are the only review you'll ever get, and they're written in biro.",
        ["w.callback"] = "A callback: going back to a job to put right what the customer complained of, before it turns into a fault.",
        ["w.sparepair"] = "The spare pair: a lead-in carries two. Wire both, and their extension one day is a job indoors, not up a ladder.",
        ["w.leadin"] = "That's the lead-in: the cable from the street to one house. Every customer gets their own.",
        ["w.socket"] = "The main socket: the first socket inside the house. Your network ends there and theirs begins. They'll ring you about their side anyway.",
        ["w.pair"] = "A pair: two copper wires twisted together. One pair, one phone line.",
        ["w.jumper"] = "A jumper: the short wire on the frame from a customer's pair to their number. One jumper, one line. Touch their pair on its street's strip, then the number on their card, then throw the test switch.",
        ["w.testset"] = "The test set: the linesman's handset. Clip it on a line, or hold it to a port, and it tells you whether there's dial tone.",
        ["w.insulation"] = "The insulation tester checks that the two legs and earth aren't leaking into each other. Dry cable reads very high. Low means water.",
        ["w.legs"] = "A pair's two wires are its A and B legs. Swap them, or hang two bells on one, and phones ring wrong.",
        ["w.terminal"] = "The pole terminal: where each house's lead-in is joined to the street's cable.",
        ["w.pillar"] = "A pillar: the green box in the street where the main cable's pairs are joined to the pairs going out to the houses. No electronics, just a great many screws.",
        ["w.maincable"] = "The main cable: the big one from your exchange out to a pillar, with a pair in it for every line beyond.",
        ["w.conduit"] = "A conduit: the pipe a cable runs in under the road. Rodding is pushing rods through to clear it; the rope you leave behind pulls the cable.",
        ["w.easement"] = "An easement: the right to run your cable across somebody else's land. Getting one takes a letter, a meeting, and longer than either should.",
        ["w.strip"] = "A strip: ten pairs of a street's cable, side by side on the frame. The colour band says which street; the card's band matches.",
        ["w.ring"] = "The rings and the trough: the jumper's road from one side of the frame to the other. A jumper through the rings stays where you put it.",
        ["w.spare"] = "A spare circuit: a good number kept back for when somebody's own is dead. Two of them, S1 and S2, so think before you use one.",
        ["mend"] = "Mended. That number's good for whoever gets it next.",
        ["tail"] = "A new cable's tail, in through the entry and hanging coiled under its chalk outline. Hold E to mount its strip, take the tail and dress it in, then hold E to punch the pairs down. Its customers wait until it's landed.",
        ["landed"] = "Landed. Now the test set along the strip, if you've a quarter of an hour: water gets into old joints, and a wet pair you don't know about turns up dead at somebody's test.",
        ["wet"] = "A red tag: a wet pair, water in a joint somewhere along the street. Hold E on it to move the customer to a spare pair at the end of the strip, or jumper it anyway and hope for a dry spring.",
        ["shelf"] = "Bought. It's in the van now, ready for the job. Sol has a few of each; when a pile's gone the card says when he'll have more. Mondays, mostly.",
        ["catalogue"] = "Brannock & Hale's trade catalogue. Anything Sol doesn't stock comes by post: a number key fills in the order form, you pay now, the parcel's on your step in a few days.",
        ["parcel"] = "A parcel on your step. Bring it in and it goes in the van.",
        ["reading"] = "That's the line's reading. Ohms are how long it is: the cable's tag says how many a kilometre. A loading coil helps voice on a long line and stops broadband dead. Pair gain shares one pair between houses: fine for talking, slow for modems. A bridge tap is the old party line's leftover wire. REN is bells: more than four on one line and none of them ring.",
        ["streetfault"] = "Wet. Water in a joint between here and them, so the whole run past it is dead. The sum: loop ohms divided by the cable's ohms a kilometre, on its tag, is how far out the water is. That's on the job card now: go and lift the pit nearest that distance and test each way.",
        ["sectionalise"] = "Sectionalising: test each way from a pit. The side that reads wet is the side the water's on. Wrong pit costs you a walk, not the job.",
        ["joint"] = "There it is: the sleeve's full of water. Cut it off, dry the pairs, re-make the joint and a new sleeve over it. You'll want the toolbox.",
        ["proved"] = "Tested each way, both good. That street's back on. Somebody will tell you their phone was off for a week; it was two days.",
        ["deload"] = "Coil's out of that pair. Voice is a bit quieter on a long line now, and broadband will sync.",
        ["parcel-in"] = "In the van. The customer who's waiting for it doesn't know yet. Ring the bell.",
        ["magazine-in"] = "The trade magazine's on the mat. It comes on the first of the month: what's new this month, and what's on its way out.",
        ["magazine"] = "The Linesman. Whatever's new in it is in the shops now, or will be when somebody stocks it. Nobody can have all of it at once.",
        ["module"] = "A module of numbers comes from Sol's in a box, like a line card. Carry it in and hold E in the next chalk outline on the Board's side.",
        ["stray"] = "That hurried jumper went on the pair beside theirs. Pull it and punch it again, properly this time.",
        ["w.tail"] = "A tail: the end of a cable, left long so it reaches the frame.",
        ["w.joint"] = "A joint: where cables are spliced together. Whoever makes it is the jointer. Today, that's you.",
        ["upgrade"] = "An upgrade call: they've a modem already and want the newer one. Same visit as any sale, but the box comes from Sol at today's price, and new kit is dear. Each one you leave a month is a house reading about it in the paper.",
        ["restless"] = "Some houses are two modems behind now. They slip a little every week, and NezTel's man has the new one in his van. An upgrade visit puts them right.",
        ["w.filter"] = "A line filter: a little plug on each phone socket that keeps the phone's voice and the broadband's whistle apart. Miss one and the line crackles every time somebody picks up the extension.",
        ["w.setup"] = "A setup string: the line of letters you type into a modem to tell it how to behave. Every make wants a different one, and the manual is always in the other box.",
        ["w.sync"] = "Sync: the broadband box and the exchange agreeing how fast the line can go. Long or tired copper agrees on less.",
        ["ferry"] = "Farland. Forty minutes on the ferry each way, so make a trip count. The van comes too if you leave it on the slipway; leave it at home and you're on foot over here.",
        ["pairgain"] = "Pair gain: two customers sharing one copper pair through a little box on the pillar. Cheap today, and everybody on it will remember when faster modems arrive.",
        ["cutover"] = "Cut over: moved the pair-gained homes onto fresh copper and took the box off the pillar. Clean lines all the way down the street.",
        ["ports"] = "Exchange ports by kind: Board lines, modem bank ports, ISDN cards, DSLAM shelves. The line plan shows which bank is filling up; slot a new card into the rack beside the switchboard.",
        ["w.azimuth"] = "Azimuth: the compass bearing a mast's sector antenna faces. Crank it until the RF meter peaks toward the town.",
        ["w.downtilt"] = "Downtilt: angling the sector panels slightly down off the ridge so the signal lands in the valley instead of sailing out to sea.",
        ["w.spectrum"] = "Spectrum: the slice of radio frequencies the Regulator auctions off. No licence, no legal airwaves — and NezTel will bid you up to keep it.",
        ["w.interference"] = "RF interference: a noisy transformer, dodgy booster or rogue CB amp drowning out your mobile uplink. Follow the rising dBm on the RF meter and fit a notch filter.",
        ["w.roaming"] = "Roaming: when your mobile subscribers step onto NezTel's towers. Without a wholesale pact they bill you retail; sign a reciprocal deal at the Phone Shop counter.",
        ["w.backhaul"] = "Backhaul: the high-capacity fibre link carrying traffic from the hilltop mast back to Halden's core.",
        ["w.cdn"] = "Edge CDN: a kerbside cache cabinet that serves local video and web traffic in four milliseconds instead of hauling every byte back to Halden.",
        ["w.alarmstorm"] = "An Alarm Storm: one root failure at Halden setting off red alerts across every downstream shelf. Trace the root cause — rebooting symptoms only bleeds SLA credits.",
        ["w.bgp"] = "BGP: Border Gateway Protocol — how independent networks announce routes to each other. A flapping peer shakes the whole core.",
        ["w.transponder"] = "A coherent 100G transponder: packs ten times the light down the same buried fibre without digging a fresh trench.",
        ["w.privacy"] = "Subscriber telemetry: every query, call record and stream passing through your core. Worth a fortune to brokers — and worth your valley's trust if you burn the folder.",
        ["w.5g"] = "Private 5G: a dedicated, low-latency wireless slice reserved for harbour cranes, weather sensors and smart-grid relays — no consumer traffic crowding it out.",
        ["w.blackout"] = "Black-start: bringing a dead network back from zero power by hand — timber switchboard, bare copper jumper, and manual core breakers before any console boots.",
        ["w.cme"] = "Coronal mass ejection: a solar superstorm inducing massive currents in long lines and unshielded satellites. Faraday arrestors and safe-mode firmware save the hardware.",
        ["w.exchange0"] = "Exchange 0: the first handmade brass-and-bakelite jumper block you bolted behind 1 Main Street in 1983 — before there was a logo, a van, or a rival.",
    };

    /// <summary>
    /// The trade's words (WD1, D68): a word is explained once, like an apprentice's first day, when it is first in your hands: in
    /// the prompt of something you just did, not on a sign drifting past. In order, so the plainer word comes first when several
    /// turn up at once. A spot with a capital letter matches only as written ("A leg"); the rest in any case, as whole words.
    /// </summary>
    private static readonly (string Key, string[] Spots)[] Words =
    {
        ("w.leadin", new[] { "lead-in" }), ("w.socket", new[] { "main socket" }), ("w.pair", new[] { "pair", "pairs" }),
        ("w.jumper", new[] { "jumper" }), ("w.testset", new[] { "test set" }), ("w.insulation", new[] { "insulation tester" }),
        ("w.legs", new[] { "A leg", "B leg", "A and B legs" }), ("w.terminal", new[] { "pole terminal" }), ("w.pillar", new[] { "pillar" }),
        ("w.maincable", new[] { "main cable", "main pairs" }), ("w.conduit", new[] { "conduit" }), ("w.easement", new[] { "easement" }),
        ("w.joint", new[] { "joint" }), ("w.strip", new[] { "strip" }), ("w.ring", new[] { "rings" }), ("w.spare", new[] { "spare circuit" }), ("w.tail", new[] { "tail" }),
        ("w.drip", new[] { "drip loop" }), ("w.plug", new[] { "wall plugs", "wall plug" }), ("w.sparepair", new[] { "spare pair" }), ("w.jobsheet", new[] { "job sheet" }), ("w.callback", new[] { "callback" }),
        ("w.filter", new[] { "line filter" }), ("w.setup", new[] { "setup string" }), ("w.sync", new[] { "sync" }),
        ("w.azimuth", new[] { "azimuth" }), ("w.downtilt", new[] { "downtilt" }), ("w.spectrum", new[] { "spectrum" }),
        ("w.interference", new[] { "interference", "notch filter" }), ("w.roaming", new[] { "roaming" }), ("w.backhaul", new[] { "backhaul" }),
        ("w.cdn", new[] { "Edge CDN", "CDN" }), ("w.alarmstorm", new[] { "Alarm Storm", "ALARM STORM" }),
        ("w.bgp", new[] { "BGP" }), ("w.transponder", new[] { "transponder", "transponders" }), ("w.privacy", new[] { "Privacy", "Zero-Logs", "telemetry" }),
        ("w.5g", new[] { "5G", "sensor mesh" }), ("w.blackout", new[] { "blackout", "black-start", "BLACKOUT" }),
        ("w.cme", new[] { "Faraday", "safe-mode", "solar storm" }), ("w.exchange0", new[] { "Exchange 0" }),
    };

    /// <summary>The words of the thing you just did (its prompt): PIP explains each trade word in it the first time.</summary>
    public void Spot(string did)
    {
        if (did.Length == 0) return;
        foreach (var (key, spots) in Words)
            if (!_said.Contains(key) && spots.Any(w => Regex.IsMatch(did, $@"\b{Regex.Escape(w)}\b", w.Any(char.IsUpper) ? RegexOptions.None : RegexOptions.IgnoreCase)))
                Once(key);
    }

    /// <summary>Say this line if it hasn't been said yet.</summary>
    public void Once(string key)
    {
        if (_said.Add(key) && Lines.TryGetValue(key, out var text)) Say(text);
    }

    /// <summary>Say something that isn't a one-off tip. <paramref name="sound"/> is heard as it comes up: a text arriving, or the pager's beep.</summary>
    public void Say(string text, string sound = "pip.text") => Phone.Say(text, sound);
    /// <summary>PIP's phone in your hand: where everything PIP says goes.</summary>
    public PhoneView Phone { get; }

    /// <summary>This line has been said (or skipped). For the smoke test.</summary>
    public bool Said(string key) => _said.Contains(key);

    /// <summary>Mark lines as already known (a loaded save past the first hour shouldn't be talked through it).</summary>
    public void Skip(params string[] keys) { foreach (var k in keys) _said.Add(k); }
}
