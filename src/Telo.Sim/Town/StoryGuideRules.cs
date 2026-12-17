using Telo.Sim.Content;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public enum RoomTool
{
    SwitchGuidePlaque,
    VanGuidePlaque,
    TicketRail,
    WallCalendar,
    Timesheet,
    LinePlan,
    MemoryWall,
}

public enum WorldFeature
{
    Gym,
    BusService,
    DailyErrands,
    Noticeboards,
    GearBench,
    SaturdayMarket,
    CivicInvestments,
    GarageAndFleet,
    WalkmanTapes,
}

public enum RoomBeaconTarget
{
    None,
    AnsweringMachine,
    DoorAndVan,
    Switchboard,
    Notebook,
    Almanac,
    StoryBoard,
}

public sealed record ChapterGuide(
    string ChapterId,
    string Step1,
    string Step2,
    string Step3,
    string LookFor,
    string Hint,
    string UnlocksNext);

public sealed record ManualPage(
    string Id,
    string Title,
    string Body);

/// <summary>
/// Pure simulation rules for PROG1 (Visual Readability & Progressive Gameplay Lifecycle):
/// - Plain-English step-by-step guides & hints for every chapter of plot.json (never spoils future acts)
/// - Progressive reveal of room tools (clean Day 1 room that fills out as your business wakes up)
/// - Progressive discovery of town/world side activities (unlock smoothly at Ch 6 'The Round' and Act 1+)
/// - Progressive TELO Field Manual pages unlocked strictly as you reach each chapter/act
/// - Diegetic room guidance target (which physical object in your room needs attention right now).
/// Derived purely from GameState + ContentDb; zero save migration needed and zero impact on Act 5 script player.
/// </summary>
public static class StoryGuideRules
{
    private static readonly Dictionary<string, ChapterGuide> Guides = new(StringComparer.Ordinal)
    {
        ["ch-message"] = new("ch-message",
            "Walk to your desk and press [E] on the blinking Answering Machine.",
            "Listen to your very first customer call from Main Street.",
            "Check PIP's phone in the corner — it always tells you what needs doing.",
            "The red blinking light on the answering machine on your desk.",
            "Turn around from the door, look at the beige box on your desk, aim the dot at it and press [E].",
            "Your first house install & field kit on the van"),

        ["ch-install"] = new("ch-install",
            "Step outside to the service van and take your tools off the tailboard [E].",
            "Walk to the house with the yellow TELO lawn board on Main Street.",
            "Work each glowing spot outside, then step inside to fit the wall socket.",
            "A yellow 'TELO — LINE WANTED' sign in a front garden on Main Street.",
            "Grab the Cable Drum, Ladder or Toolbox from the back of the van [E]. Drop with [G]. Follow the pale/yellow marks on the house wall.",
            "The switchboard frame & wiring guide in your room"),

        ["ch-switchboard"] = new("ch-switchboard",
            "Return to your room and walk up to the plywood Switchboard Frame.",
            "Read the customer's card in the top clip, then pick a jumper wire [E].",
            "Connect their street pair to a free number, then throw the test switch!",
            "The white job card clipped above the switchboard & the glowing red lamp.",
            "Aim at a jumper on the hook [E], click the customer's street pair on the left, then a free number on the right, then flip the test switch.",
            "Odd jobs, Ticket Rail & Wall Calendar"),

        ["ch-oddjob"] = new("ch-oddjob",
            "Check the blinking answering machine or look for a door with a pinned note.",
            "Step inside to work the small repair job on their front-room rug.",
            "Complete the glowing work points to earn quick cash for your rent & parts.",
            "A cream paper note pinned to a neighbour's front door.",
            "If no odd job is waiting yet, sleep in your camp bed [E] to start the next morning — someone will ring.",
            "Door-to-door sales & Main Street prospects"),

        ["ch-knock"] = new("ch-knock",
            "Walk down Main Street to any house that isn't connected yet.",
            "Aim at their front door and press [E] to knock and pitch a TELO line.",
            "Buy spare modems at Sol's Electronics down the east end of Main Street.",
            "Houses without a drop wire — Sol's Electronics is at the east end of Main St.",
            "Press [E] on an unconnected front door to sign them up, grab a modem from Sol's if needed, then install & jumper their line.",
            "The Round: Town opens up! Gym, Route 42 Bus, Errands, Line Plan & Memory Wall"),

        ["ch-round"] = new("ch-round",
            "Keep connecting Main Street customers until you can afford help.",
            "Pick up your Company Notebook on the desk [E] (mousewheel turns pages).",
            "Hire Jory (your first technician) on the Staff page, then hand him job tickets!",
            "Your open Company Notebook on the desk & new Job Tickets on the west wall.",
            "Once you have enough cash, pick up the Notebook on your desk, scroll to Staff, and press the number key to hire Jory.",
            "Hollow Farm pole line & your first outdoor construction project"),

        ["ch-farm"] = new("ch-farm",
            "Drive out to Gorse's Yard to buy & load parts for Ruth Adeyemi's farm line.",
            "Drive down the country road to Hollow Farm and unload at the project signboard.",
            "Plant the pole line along the route stakes and string the wire to the farmhouse!",
            "The green project signboard outside Hollow Farm & the route stakes in the grass.",
            "Check your Line Plan above the desk or drive out past the west end of Main Street. Hold [E] on the signboard to unload parts.",
            "Church Lane, Saturday Market, Civic Fund & Alf's Garage"),

        ["ch-lane"] = new("ch-lane",
            "Build the Church Lane overhead line project behind Main Street.",
            "Land Church Lane's new copper cable tail onto your switchboard frame.",
            "Test the new pairs with your test set, then sign up the lane's households!",
            "The coiled cable tail hanging beside your switchboard after the project finishes.",
            "Walk round behind Main Street to Church Lane, build the pole project, then return to your room to land and test the cable on the frame.",
            "The Valley Road to Eastgate"),

        ["ch-eastgate"] = new("ch-eastgate",
            "Build the Eastgate street pillar & trunk cable down the valley road.",
            "Drive east (or catch Route 42 Bus) to wire up Eastgate's first subscribers.",
            "Watch your frame modules — buy another module at Sol's when slots fill up.",
            "The road running east out of Main Street towards Eastgate High Street.",
            "Check PIP's Almanac on your desk for new pages to recall, and watch the Line Plan for your valley reach.",
            "Growing to 24 lines & Act 1–2 expansion"),

        ["ch-nines"] = new("ch-nines",
            "Grow to 24 live subscribers across Town, Church Lane, Eastgate & villages.",
            "Fix customer faults promptly (red tags on drop wires) to keep satisfaction high.",
            "Recall Almanac pages as Archive points build up to unlock newer gear!",
            "Red fault tags on drop wires & red pins appearing on your Line Plan above the desk.",
            "Keep Jory busy with install tickets off the west wall rail, and grab your toolbox whenever a fault pin pops up.",
            "The Valley & early internet / dial-up era"),

        ["ch-open"] = new("ch-open",
            "Complete valley village projects (Wrenfold, Kettle Cross) and recall the Web page.",
            "Check Sol's shelves & Dunn's Disposals for faster modems & exchange port cards.",
            "Slot modem bank cards into your room's exchange rack as dial-up grows.",
            "New yellow cards lighting up on your Memory Wall opposite the desk.",
            "Pick up PIP's Almanac on the desk to recall the next act's unlocked page once you have enough Archive.",
            "Dial-up trunks & the Highmoor microwave ridge"),

        ["ch-dialup"] = new("ch-dialup",
            "Lease NezTel's trunk to get dial-up online fast, then plan your own ridge link.",
            "Climb the Highmoor ridge road to erect your own microwave dish mast.",
            "Use the Test Set on dead pairs at the frame to trace street pit faults!",
            "Yellow pit lids stencilled with pair numbers along Main Street pavements.",
            "When a whole street goes dead, clip the test set at the frame to read the distance in km, then lift that pavement pit.",
            "Millbrook, Eastgate Cold Store & Farland"),

        ["ch-boom"] = new("ch-boom",
            "Expand past Hollow Farm to Millbrook Market Town and fit out the Cold Store.",
            "Catch the car ferry at Kestrel Point (or your Motor Launch) across to Farland.",
            "Hire specialist crews in your Notebook to help push projects overnight!",
            "The ferry jetty south of Eastgate & new crew options in your Notebook.",
            "Hand started projects to your Line Crew or Riggers with [R] on the signboard — or pay their foreman $75 overtime for a double shift!",
            "Broadband, fibre rings & modern upgrades"),

        ["ch-broadband"] = new("ch-broadband",
            "Roll out broadband DSLAMs, clear old load coils, and upgrade Millbrook & Farland.",
            "Watch for NezTel's counter-moves (council votes, leaflets & price cuts).",
            "Augment full copper pillars or fit pair-gain units to keep lines moving.",
            "Council notices, NezTel leaflets & yellow coil-pit markers on long routes.",
            "Slot DSLAM cards into your exchange rack and keep an eye on your Line Plan for full pillars and old towns waiting on broadband.",
            "Act 5: Halden Flats & The Core Data Centre"),

        ["ch-core"] = new("ch-core",
            "Build The Core data centre hall on Halden Flats between Town & Eastgate.",
            "Patch your 42U core racks with clean A/B power and wire dual-homed strings on the Pin Board.",
            "Complete timed Migration Night (01:00–05:00) and throw the Big Switch!",
            "The coastal flats south-east of Town where your Data Centre rises stage by stage.",
            "Hire Dana, Moss & the Night Shift NOC to keep racks humming, test generator failover, and throw the Big Switch on the Pin Board!",
            "Act 6 preview: Hilltop Mobile Masts & beyond"),

        ["ch-mobile"] = new("ch-mobile",
            "The Core is lit! Early Access main story complete — explore freely or push onward.",
            "Survey hilltop mobile masts, discover all 12 Planet Wonders, & collect all 5 Walkman tapes.",
            "Beat Lenny's 28.0s Local Mile at Ironworks Gym and sponsor every town upgrade!",
            "Your thank-you card on Halden's desk & hilltop mast sites across the ridges.",
            "Check your Field Manual, town noticeboards, and Alf's Garage for any remaining wonders, fleet rigs, and records.",
            "Free play & upcoming Act 6–7 updates"),
    };

    private static readonly ChapterGuide FallbackGuide = new("fallback",
        "Check PIP's phone in the corner for your current priority.",
        "Walk to your Line Plan or Memory Wall to pick your next expansion.",
        "Press [E] on your Field Manual for trade procedures.",
        "Yellow TELO signs, red fault tags, and blinking desk lights.",
        "Press [E] on the Story Board anytime to read your unlocked Field Manual pages.",
        "New chapters unlock automatically as your network grows");

    /// <summary>Current plot chapter index (0-based, 0..15).</summary>
    public static int ChapterIndex(GameState s, ContentDb c) => Plot.Index(s, c);

    /// <summary>How many chapters exist in plot.json.</summary>
    public static int ChapterCount(ContentDb c) => Math.Max(1, c.Plot.Count);

    /// <summary>Plain-English step-by-step instructions for the player's current chapter.</summary>
    public static ChapterGuide CurrentGuide(GameState s, ContentDb c)
    {
        if (c.Plot.Count == 0) return FallbackGuide;
        var ch = Plot.Current(s, c);
        return Guides.TryGetValue(ch.Id, out var g) ? g : FallbackGuide;
    }

    /// <summary>Whether a room wall/station tool has been uncovered by the player's progress.</summary>
    public static bool IsRoomToolVisible(GameState s, ContentDb c, RoomTool tool)
    {
        int ch = ChapterIndex(s, c);
        return tool switch
        {
            RoomTool.VanGuidePlaque    => ch >= 1 || s.ActIndex >= 1,
            RoomTool.SwitchGuidePlaque => ch >= 2 || s.ActIndex >= 1,
            RoomTool.TicketRail        => ch >= 3 || s.ActIndex >= 1,
            RoomTool.WallCalendar      => ch >= 3 || s.ActIndex >= 1,
            RoomTool.Timesheet         => Onboarding.DeskOpen(s, c) || s.ActIndex >= 1,
            RoomTool.LinePlan          => Onboarding.DeskOpen(s, c) || s.ActIndex >= 1,
            RoomTool.MemoryWall        => Onboarding.DeskOpen(s, c) || s.ActIndex >= 1,
            _ => true,
        };
    }

    /// <summary>
    /// Progressive town/world side-system discovery: keeps Day 1 clean & focused on your first lines,
    /// then opens Main Street life at Ch 6 ('The Round') and wider valley life in Act 1+.
    /// </summary>
    public static bool IsWorldFeatureUnlocked(GameState s, ContentDb c, WorldFeature feature)
    {
        bool roundOpen = Onboarding.DeskOpen(s, c) || s.ActIndex >= 1;
        bool act1Plus = s.ActIndex >= 1 || s.ProjectsDone.Count >= 1;
        return feature switch
        {
            WorldFeature.Gym              => roundOpen,
            WorldFeature.BusService       => roundOpen,
            WorldFeature.DailyErrands     => roundOpen,
            WorldFeature.Noticeboards     => roundOpen,
            WorldFeature.GearBench        => roundOpen,
            WorldFeature.SaturdayMarket   => act1Plus,
            WorldFeature.CivicInvestments => act1Plus,
            WorldFeature.GarageAndFleet   => act1Plus,
            WorldFeature.WalkmanTapes     => act1Plus,
            _ => true,
        };
    }

    public static string LockedWorldNote(WorldFeature feature) => feature switch
    {
        WorldFeature.Gym              => "Ironworks Gym — opens once you've wired your first Main Street round (Ch 6).",
        WorldFeature.BusService       => "Route 42 Bus Stop — service opens once you've finished your first customer round (Ch 6).",
        WorldFeature.DailyErrands     => "Local Errands Board — neighbours start pinning jobs once TELO gets its round going (Ch 6).",
        WorldFeature.Noticeboards     => "Community Noticeboard — opens once you've got your first Main Street round running (Ch 6).",
        WorldFeature.GearBench        => "Sol's Field Gear Bench — Sol sets out gear once you've wired your first Main Street round (Ch 6).",
        WorldFeature.SaturdayMarket   => "Saturday Village Market — stalls open once TELO expands into Act 1!",
        WorldFeature.CivicInvestments => "Town Civic Fund — unlocks in Act 1 once your first project puts TELO on the map.",
        WorldFeature.GarageAndFleet   => "Alf's Garage & Specialist Fleet — opens once you reach Act 1.",
        WorldFeature.WalkmanTapes     => "Hidden 1980s Walkman Tapes — begin appearing across the valley in Act 1.",
        _ => "Unlocks as you progress through the story.",
    };

    /// <summary>Maximum act column revealed on the Memory Wall (progressively uncovers as you advance; Act 7 keeps its eerie foreseen silhouette).</summary>
    public static int RevealedMaxAct(GameState s) => s.ActIndex + 1;

    /// <summary>Which physical station inside your rented room deserves the warm guiding lamp right now.</summary>
    public static RoomBeaconTarget RoomBeacon(GameState s, ContentDb c)
    {
        var step = Onboarding.Current(s, c);
        if (step == OnboardingStep.Enquiry && s.MessagesWaiting > 0) return RoomBeaconTarget.AnsweringMachine;
        if (step == OnboardingStep.Install) return RoomBeaconTarget.DoorAndVan;
        if (step == OnboardingStep.Frame) return RoomBeaconTarget.Switchboard;
        if (s.MessagesWaiting > 0) return RoomBeaconTarget.AnsweringMachine;
        if (Net.EveningBoard.CanPutThrough(s) || Net.SwitchRules.Unseated(s).Count > 0 || Net.SwitchRules.ToLand(s, c).Any())
            return RoomBeaconTarget.Switchboard;
        if (ActRules.EarlyStartEntry(s, c) is { } ahead && s.Archive >= ahead.ArchiveCost)
            return RoomBeaconTarget.Almanac;
        if (Onboarding.DeskOpen(s, c) && s.StaffMembers.Count == 0 && s.Cash >= 120)
            return RoomBeaconTarget.Notebook;
        return RoomBeaconTarget.StoryBoard;
    }

    /// <summary>
    /// Progressive TELO Field Manual: returns ONLY the instruction pages unlocked by the player's current progress,
    /// so players always have readable how-to guidance without spoiling future acts!
    /// </summary>
    public static List<ManualPage> UnlockedManualPages(GameState s, ContentDb c)
    {
        int ch = ChapterIndex(s, c);
        bool round = Onboarding.DeskOpen(s, c) || s.ActIndex >= 1;
        var pages = new List<ManualPage>
        {
            new("man-basics", "1. YOUR ROOM & CONTROLS",
                "• Aim the centre dot at anything and press [E] (or Left Click) to use it.\n" +
                "• [R] performs secondary actions (board bus, hint, hand project to crew).\n" +
                "• [G] drops what you're holding. [Shift] sprints, [C] crouches.\n" +
                "• Paper you pick up (Notebook, Almanac, Manual): scroll wheel flips pages, number keys choose.\n" +
                "• Check the 'WHAT'S NEXT' board by your door anytime for current steps."),
        };

        if (ch >= 1 || s.ActIndex >= 1)
            pages.Add(new("man-install", "2. HOUSE INSTALLS & VAN KIT",
                "• Park or walk to the yellow 'TELO — LINE WANTED' sign on the lawn.\n" +
                "• Grab kit off the van's rear tailboard [E]: Cable Drum, Ladder, Toolbox, Modem.\n" +
                "• Yellow glowing points = required work. Pale points = trade standard (drip loop, clips, sealing).\n" +
                "• Skipping pale points works fast today, but leaves defects that break in storms!\n" +
                "• Terminating wires: hold [E] and release right as the screw seats (Shift+E = 2× faster)."));

        if (ch >= 2 || s.ActIndex >= 1)
            pages.Add(new("man-frame", "3. WIRING THE SWITCHBOARD FRAME",
                "• A newly fitted house stays silent until you jumper its pair in your room.\n" +
                "• Read the job card clipped above the frame to see the customer's street pair.\n" +
                "• Pick a jumper wire [E], plug into the street pair (left), then a free number (right).\n" +
                "• Flip the red test switch to prove dial tone! At 18:00–23:00, plug cords into flashing caller lamps.\n" +
                "• When a bay fills up, buy a new Module of Numbers at Sol's Electronics."));

        if (ch >= 3 || s.ActIndex >= 1)
            pages.Add(new("man-trade", "4. ODD JOBS, KNOCKING & REPAIRS",
                "• Neighbours with paper notes on their door need quick bench repairs — great early cash!\n" +
                "• Knock on unconnected front doors [E] to sign new subscribers along a street.\n" +
                "• Keep spare modems stocked from Sol's Electronics at the east end of Main Street.\n" +
                "• Red tags on a drop wire mean a fault: grab your Toolbox, lift their handset indoors, and trace the bad part."));

        if (round)
            pages.Add(new("man-round", "5. GROWING TELO & LIVING TOWN",
                "• Pick up your Company Notebook on the desk to hire staff (Jory, Grace, Lineman).\n" +
                "• Take Job Tickets off your west-wall rail and hand them to staff in person!\n" +
                "• Pick up PIP's Almanac to spend Archive points recalling future technologies early.\n" +
                "• Main Street is now open: buy gear/BMX at Sol's, train at Ironworks Gym, pin Daily Errands, or ride Route 42 Bus ($2)!"));

        if (ch >= 6 || s.ActIndex >= 1)
            pages.Add(new("man-projects", "6. POLE LINES, PROJECTS & MARKET",
                "• Projects expand your network to farms, lanes & villages (check your Line Plan above the desk).\n" +
                "• Buy & load project parts at Gorse's Yard, unload at the green signboard, and work each step.\n" +
                "• Land new street cable tails onto your switchboard frame and test pairs before connecting homes.\n" +
                "• Saturdays: Town Park, Millbrook & Wrenfold host Saturday Market bargains! Visit Alf's Garage for tune-ups & specialist fleet."));

        if (s.ActIndex >= 2)
            pages.Add(new("man-faults", "7. STREET FAULTS, CAPACITY & CREWS",
                "• Wet joint in a street pit? Test a dead pair at your frame to read loop distance (km), lift the pit, and remake the joint.\n" +
                "• Full street pillar? Fit a cheap Pair Gain unit now (slower modems) or run a Relief Cable project.\n" +
                "• Slot Modem Bank, ISDN & DSLAM port cards into your room rack as demand grows.\n" +
                "• Hire Line/Rigger/DC Crews in your Notebook, hand over projects [R], or pay their foreman $75 overtime for double shifts!"));

        if (s.ActIndex >= 5)
            pages.Add(new("man-dc", "8. HALDEN CORE DATA CENTRE",
                "• Patch 42U racks in the Hall with clean leads and dual A+B power feeds.\n" +
                "• Plan dual-homed links on the Planning Room Pin Board so one cut never darkens a town.\n" +
                "• Hire Dana, Moss & Night Shift NOC; watch the Plant Room kW load dial and fit a 2nd generator.\n" +
                "• Complete timed Migration Night (01:00–05:00) and throw the Big Switch to light the planet!"));

        return pages;
    }

    /// <summary>Compact readable board text rendered directly onto room.story-board's cream sheet.</summary>
    public static string StoryBoardText(GameState s, ContentDb c)
    {
        int idx = ChapterIndex(s, c);
        int total = ChapterCount(c);
        var ch = c.Plot.Count > 0 ? Plot.Current(s, c) : null;
        var g = CurrentGuide(s, c);
        var next = Guidance.Next(s, c).Text;
        string title = ch?.Title ?? "Your Network";
        string story = ch?.Text ?? "";
        if (story.Length > 135) story = story[..132] + "...";

        int manuals = UnlockedManualPages(s, c).Count;
        return
            $"CHAPTER {idx + 1} OF {total}: {title.ToUpperInvariant()}\n" +
            $"{story}\n\n" +
            $"HOW TO DO IT:\n" +
            $"1. {g.Step1}\n" +
            $"2. {g.Step2}\n" +
            $"3. {g.Step3}\n\n" +
            $"RIGHT NOW: {next}\n" +
            $"LOOK FOR: {g.LookFor}\n" +
            $"[E] Read Field Manual ({manuals}/8 pages)   [R] Hint";
    }

    /// <summary>Short mysterious teaser shown on the sealed kraft envelopes at the foot of the Story Board.</summary>
    public static string SealedNextLine(GameState s, ContentDb c)
    {
        var g = CurrentGuide(s, c);
        int sealedCount = Math.Max(0, ChapterCount(c) - ChapterIndex(s, c) - 1);
        return sealedCount == 0
            ? "ALL CHAPTERS UNCOVERED — FREE PLAY"
            : $"UP NEXT ({sealedCount} SEALED): {g.UnlocksNext}";
    }
}
