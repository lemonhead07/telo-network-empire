using Telo.Sim.Core;

namespace Telo.Sim.World;

public enum EntryStatus { Sealed, Readable, Recalled, Drifting }
public enum PromiseStatus { Unserved, Promised, Served, Broken }

public sealed class Customer
{
    public required string Id { get; set; }
    /// <summary>v30 (IN1): only the pair in use was wired at the junction box, so an extension or second line starts with a visit to the box.</summary>
    public bool OnePairOnly { get; set; }
    public required string Name { get; set; }
    public required string Archetype { get; set; }
    public long MonthlyFee { get; set; }
    /// <summary>0..100.</summary>
    public int Satisfaction { get; set; } = 70;
    public int JoinedDay { get; set; }
    public bool Live { get; set; } = true;
    /// <summary>False until someone physically jumpers them in at the switchboard. Nothing works just because it was sold.</summary>
    public bool Installed { get; set; } = true;
    /// <summary>Set when this customer came from the Promise Ledger — a named person, not a number.</summary>
    public string? PremiseId { get; set; }
    /// <summary>The building they live in, if any.</summary>
    public string? LotId { get; set; }
    /// <summary>The main socket and modem are in at their house. Needed before the switchboard work means anything.</summary>
    public bool SocketFitted { get; set; } = true;
    /// <summary>Which exchange their line runs to (v4).</summary>
    public string ExchangeId { get; set; } = "ex-town";
    /// <summary>Catalogue products fitted here (v4).</summary>
    public List<string> Products { get; set; } = new();
    /// <summary>They have been let in to the Board (v5). Without an account they can't ring in.</summary>
    public bool HasAccount { get; set; } = true;
    /// <summary>A VIP booking: the day their line must be in by (v15, see Town/ServiceRules). Null for everyone else.</summary>
    public int? VipDay { get; set; }
}

public enum HouseholdStatus { Unknown, Declined, Signed }

public sealed class Household
{
    public HouseholdStatus Status { get; set; }
    /// <summary>Earliest day it is polite to knock again.</summary>
    public int RetryDay { get; set; }
    /// <summary>Favours done here make them likelier to say yes (permille bonus).</summary>
    public int Goodwill { get; set; }
}

public sealed class OddJob
{
    public required string Id { get; set; }
    public required string LotId { get; set; }
    public required string Title { get; set; }
    public long Pay { get; set; }
    public int Hours { get; set; }
    public int ExpiresDay { get; set; }
}

/// <summary>What brings a latent defect out (IN1, D76): a storm finds the weather's, never wear or a hidden fault.</summary>
public enum DefectKind { Weather, Wear, Hidden }

public sealed class LatentDefect
{
    public required string Id { get; set; }
    /// <summary>v30 (IN1). Older defects are the weather's, as every defect was to a storm before.</summary>
    public DefectKind Kind { get; set; }
    public int SurfaceDay { get; set; }
    public required string Source { get; set; }
    public string? CustomerId { get; set; }
    public string Text { get; set; } = "";
    /// <summary>v33 (HO4): the part of the line it's in, where an install skimped it; null where nobody knows.</summary>
    public Minigames.Install.InstallStep? Stage { get; set; }
}

/// <summary>A defect that has surfaced: the customer has a bad line until someone goes and fixes it.</summary>
public sealed class ProjectProgress
{
    public int Step { get; set; }
    public int Click { get; set; }
    /// <summary>The day the current step can start (after a wait), or 0.</summary>
    public int WaitUntil { get; set; }
    /// <summary>A connect step whose pair went on the wrong terminal in a hurry (v23, HO2). Nobody knows until a test finds it.</summary>
    public int? Crossed { get; set; }
    /// <summary>Which pair was crossed (its tag, for the words).</summary>
    public int CrossedPair { get; set; }
    /// <summary>The test step to go back to once the crossed pair is put right: you are on a revisit. Null otherwise.</summary>
    public int? Back { get; set; }
}

/// <summary>A parcel from the trade catalogue (CAL1, Town/Stock.cs): on its way until <see cref="Day"/>, then on your step until brought in.</summary>
public sealed class Parcel
{
    public string ItemId { get; set; } = "";
    public int Count { get; set; } = 1;
    public int Day { get; set; }
}

/// <summary>This month's trade magazine on the mat (CAL1): what came into the world since the last one, and what's going.</summary>
public sealed class Issue
{
    public int Day { get; set; }
    public int Year { get; set; }
    public int Number { get; set; }
    public List<string> New { get; set; } = new();
    public List<string> Going { get; set; } = new();
    public bool Read { get; set; }
}

/// <summary>A project's parts, bought at the Yard (v20, see Build/YardRules) and not yet unloaded at the site.</summary>
public sealed class PartsOrder
{
    /// <summary>On the Yard's lorry rather than in a crate on your van.</summary>
    public bool Lorry { get; set; }
    /// <summary>The day the lorry leaves them at the site (a van crate is with you from the day you buy it).</summary>
    public int ArrivesDay { get; set; }
}

/// <summary>A site a storm took down (DP5): since when, what happened, and the repair under way there.</summary>
public sealed class SiteDown
{
    public int Day { get; set; }
    public string Damage { get; set; } = "";
    /// <summary>Lines that went to NezTel while it was down.</summary>
    public int Lost { get; set; }
    public ProjectProgress Prog { get; set; } = new();
}

/// <summary>What kind of shared-cable fault sits in the pit (RICH1, extends FX1 wet joints).</summary>
public enum StreetFaultKind { WetJoint = 0, OpenCircuit = 1, ShortCircuit = 2, EarthLeak = 3 }

/// <summary>A fault in the pit at one of a cable's terminals (FX1, v38; Kind added v55): what the trade has done about it so far.</summary>
public sealed class StreetFault
{
    public required string CableId { get; set; }
    /// <summary>The terminal whose pit has the fault (four pairs a terminal, <c>NetPlan.PerTerminal</c>).</summary>
    public int Terminal { get; set; }
    public int Day { get; set; }
    /// <summary>v55 (RICH1): fault signature on the test set and visual inside the pit.</summary>
    public StreetFaultKind Kind { get; set; } = StreetFaultKind.WetJoint;
    /// <summary>A dead pair tested at the frame: the distance is on the job card.</summary>
    public bool Tested { get; set; }
    /// <summary>The pits lifted and tested each way, by terminal.</summary>
    public List<int> Opened { get; set; } = new();
    /// <summary>The fault repaired; testing it each way proves it.</summary>
    public bool Remade { get; set; }
}

public sealed class Fault
{
    public required string Id { get; set; }
    public required string CustomerId { get; set; }
    public string Text { get; set; } = "";
    public string Source { get; set; } = "";
    public int OpenedDay { get; set; }
    /// <summary>v33 (HO4): the part of the line the fault is in (from its defect); null: `RepairJob.StageOf` decides.</summary>
    public Minigames.Install.InstallStep? Stage { get; set; }
    /// <summary>
    /// The strange job that planted it (QU1). A quest's fault is kept on its <see cref="QuestState"/>, never in
    /// <see cref="GameState.Faults"/>: nobody can be sent to fix it, and it goes when the job is done.
    /// </summary>
    public string? QuestId { get; set; }
}

public enum QuestStage { Offered, Under, WriteUp, Done }

/// <summary>A strange job offered to you, under way or done (v24, QU1, see Town/QuestRules).</summary>
public sealed class QuestState
{
    public QuestStage Stage { get; set; }
    /// <summary>Which of the quest's casts it went to (a fallback pair when the first was already yours).</summary>
    public int Cast { get; set; }
    public int OfferedDay { get; set; }
    /// <summary>The part under way.</summary>
    public int Part { get; set; }
    /// <summary>The part's person has told you their side (their story heard, what they hand you in the notebook).</summary>
    public bool Heard { get; set; }
    /// <summary>The step under way in the part, its clicks, and a wait (a night lost to a blessing).</summary>
    public ProjectProgress Prog { get; set; } = new();
    /// <summary>The answer you gave, by its id; null until asked (or never asked).</summary>
    public string? Choice { get; set; }
    public int DoneDay { get; set; }
    /// <summary>The ending's people have asked for their lines (the party line's twist).</summary>
    public bool FollowedUp { get; set; }
    /// <summary>The scripted fault on the job's customer's line while it is open.</summary>
    public Fault? Fault { get; set; }
}

/// <summary>How far a hand-built pole line has got.</summary>
public sealed class LineProgress
{
    public int Planted { get; set; }
    public int Strung { get; set; }
}

/// <summary>A place lines run to: your frame and the Board behind it. Later, cabinets and other towns.</summary>
public sealed class Exchange
{
    public required string Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>How many callers the Board can answer at once.</summary>
    public int LinesIn { get; set; } = 2;
}

/// <summary>How one evening went at an exchange.</summary>
public sealed class EveningReport
{
    public int Day { get; set; }
    public int LinesIn { get; set; }
    public int Attempts { get; set; }
    /// <summary>Engaged tones heard.</summary>
    public int Engaged { get; set; }
    /// <summary>Customers who never got through because every line was busy (the engaged tone).</summary>
    public List<string> GaveUp { get; set; } = new();
    /// <summary>Customers who rang while a line was free and nobody answered (an evening minded by hand, EV1).</summary>
    public List<string> Missed { get; set; } = new();
    /// <summary>Customers whose call was cut off by a cord pulled mid-call.</summary>
    public List<string> CutOff { get; set; } = new();
    /// <summary>Calls put through by hand or by Grace (0 when the evening was worked out overnight).</summary>
    public int Through { get; set; }
    public int Peak { get; set; }
    public int BusiestSlot { get; set; }
    /// <summary>Lines in use in each half-hour from 18:00.</summary>
    public int[] InUse { get; set; } = Array.Empty<int>();
}

/// <summary>A house install part-way through, so a save in the middle of a job comes back where it was.</summary>
public sealed class InstallProgress
{
    public int[] Progress { get; set; } = Array.Empty<int>();
    public bool[] Rushed { get; set; } = Array.Empty<bool>();
    /// <summary>v30 (IN1): which of the standard's points are done.</summary>
    public bool[] Standard { get; set; } = Array.Empty<bool>();
    /// <summary>v31 (IN2): how each stage's termination went in (<c>Seat</c>: 0 seated, 1 loose, 2 nicked).</summary>
    public int[] Seats { get; set; } = Array.Empty<int>();
    public int ElapsedMinutes { get; set; }
    public bool Tested { get; set; }
    public bool FaultFixed { get; set; }
    public int KnownFault { get; set; } = -1;
}

/// <summary>A signed job sheet (IN3): the customer's stars and line, and a callback if they complained of a point you skipped.</summary>
public sealed class JobSheet
{
    public required string Id { get; set; }
    public required string CustomerId { get; set; }
    public int Day { get; set; }
    public int Stars { get; set; }
    public string Line { get; set; } = "";
    /// <summary>Who did the job: null for you, else the staff member's name.</summary>
    public string? By { get; set; }
    /// <summary>The standard's point they complained of (clips, screw, staples), or null.</summary>
    public string? Callback { get; set; }
    public string? CallbackDefect { get; set; }
    public int CallbackMinutes { get; set; }
    public bool CalledBack { get; set; }
}

/// <summary>Something a subscriber has rung up to order and is waiting for.</summary>
public sealed class Order
{
    public required string Id { get; set; }
    public required string CustomerId { get; set; }
    public required string ProductId { get; set; }
    public int PlacedDay { get; set; }
}

public enum FileKind { Useful, Fun, Dubious }
public enum FileStatus { New, Kept, Hidden, Binned }

/// <summary>Something a caller has uploaded to the Board's file area.</summary>
public sealed class BoardFile
{
    public required string Id { get; set; }
    public required string Title { get; set; }
    public FileKind Kind { get; set; }
    public FileStatus Status { get; set; }
    public int Day { get; set; }
}

/// <summary>Someone who works for you: a named person with a narrow job.</summary>
public sealed class StaffMember
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public List<Work.TicketKind> Does { get; set; } = new();
    public int JobsPerDay { get; set; } = 2;
    public int AccuracyPermille { get; set; } = 850;
    public long PieceRate { get; set; }
    public long WeeklyWage { get; set; }
    public int JobsToday { get; set; }
    public int JobsThisWeek { get; set; }
}

/// <summary>One customer's place on the frame (SB1): their pair is derived from their lot (cables.json), never stored.</summary>
public sealed class BoardPosition
{
    public required string CustomerId { get; set; }
    /// <summary>Their number on the Board's side (the port).</summary>
    public int AssignedPort { get; set; }
    /// <summary>False while nobody has written their pair on the card (the tone probe finds it). The old name stays for saves.</summary>
    public bool TagRead { get; set; } = true;
    /// <summary>The number their pair's jumper goes to, or -1 for none.</summary>
    public int Jumper { get; set; } = -1;
    public bool HotWired { get; set; }
    /// <summary>A jumper somebody left loose. Visible, and fixable before it becomes a fault.</summary>
    public bool Loose { get; set; }
    public bool EverLive { get; set; }
    /// <summary>Where a hurried jumper's street end actually went (SB2): a pair on their cable, or -1 for their own pair.</summary>
    public int JumperPair { get; set; } = -1;
}

/// <summary>How far a cable's tail has been landed on the frame (SB2): coiled by the entry, strip mounted, tail dressed in, pairs punched down (landed), pairs tested.</summary>
public enum LandStage { Coiled, Mounted, Dressed, Punched, Tested }

/// <summary>The frame on your wall: who is jumpered to which number, which numbers are dead, how many modules.</summary>
public sealed class BoardState
{
    public int Stage { get; set; }
    /// <summary>Panels beyond the town's four that built projects allow (a village comes in on its own panel). Recomputed on load from v17 saves.</summary>
    public int ExtraPanels { get; set; }
    public List<BoardPosition> Positions { get; set; } = new();
    public List<int> FaultyPorts { get; set; } = new();
    public List<int> TestedPorts { get; set; } = new();
    /// <summary>Cables brought in by a project and how far they're landed (v25, SB2). Main Street's needs no entry.</summary>
    public Dictionary<string, LandStage> Landing { get; set; } = new();
    /// <summary>Pairs known to be wet, with red tags on the strip: "CL:7" (v25).</summary>
    public List<string> WetKnown { get; set; } = new();
    /// <summary>Customers moved off a wet pair onto a spare pair on the same cable: customer id → pair (v25).</summary>
    public Dictionary<string, int> PairMoves { get; set; } = new();
    /// <summary>Modules of eight numbers bought at Sol's and not yet fitted on the frame (v25).</summary>
    public int ModuleBoxes { get; set; }
    /// <summary>SB5 (v54): dead jumpers left behind by churned customers, recoverable for scrap copper.</summary>
    public List<DeadJumper> DeadJumpers { get; set; } = new();
    /// <summary>SB5 (v54): a mouse nest tucked inside the jumper trough until cleared.</summary>
    public bool MouseNest { get; set; }
    /// <summary>SB5 (v54): a live port whose indicator lamp has blown (-1 when none).</summary>
    public int BlownLampPort { get; set; } = -1;
    /// <summary>SB5 (v54): cable capacity exhaustion alerts already sent (e.g. "main:85", "main:100").</summary>
    public List<string> ExhaustionAlerts { get; set; } = new();
}

/// <summary>SB5 (v54): a disconnected jumper left on the frame when a customer churns.</summary>
public sealed class DeadJumper
{
    public string Id { get; set; } = "";
    public int Port { get; set; }
    public string CableCode { get; set; } = "";
    public int Pair { get; set; }
    public string CustomerName { get; set; } = "";
    public int RemovedDay { get; set; }
}

public sealed class PromiseRecord
{
    public PromiseStatus Status { get; set; }
    public int DueDay { get; set; }
}

/// <summary>
/// The whole mutable world. Plain data only, so it round-trips through JSON (see Save/SaveCodec).
/// Derived values (bands, readable entries) are recomputed by the rules, never trusted from disk.
/// </summary>
public sealed class GameState
{
    public const int CurrentVersion = 63;

    public int Version { get; set; } = CurrentVersion;
    public ulong Seed { get; set; }
    public ulong RngState { get; set; }
    public int Day { get; set; }
    /// <summary>Sleep you are owed, in minutes, from short nights (v12, see Town/SleepRules).</summary>
    public int SleepDebt { get; set; }
    /// <summary>How long last night was, in minutes.</summary>
    public int LastSleep { get; set; } = Town.SleepRules.Need;
    public int ActIndex { get; set; }
    /// <summary>
    /// DEMO1: the last act this copy of the game may reach (the demo: 0), or null for the full game. Set by the game at every
    /// start, never saved, so a demo save loaded into the full game carries straight on into the next act.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore] public int? ActCap { get; set; }
    /// <summary>DEMO1: the demo is played out: its last act's work is done and the cap holds the next one back.</summary>
    public bool AtActCap(Content.ContentDb c) => ActCap is { } cap && ActIndex >= cap && c.Acts[ActIndex].ExitMilestone.All(m => ActRules.Met(this, m));

    /// <summary>Everyone who acts in the world, by id: where they are, what they hold, where their kit and van are (v8).</summary>
    public Dictionary<string, Act.ActorState> Actors { get; set; } = new();
    /// <summary>PIP's phone: texts in and out, newest last (v9).</summary>
    public List<Phone.TextMessage> Texts { get; set; } = new();
    /// <summary>The plot chapter whose opening text has been sent, so each is texted once.</summary>
    public string? ChapterTexted { get; set; }
    /// <summary>Timesheets: who does which ticket at what hour, by day (v10).</summary>
    public List<Plan.DayPlan> Plans { get; set; } = new();
    /// <summary>Times customers have been asked, or agreed, to be in for a job (v14, see Plan/AppointmentRules).</summary>
    public List<Plan.Appointment> Appointments { get; set; } = new();
    /// <summary>The job the clock is following, or null (v21, D63, see Town/DayClock).</summary>
    public Town.OnJob? OnJob { get; set; }
    /// <summary>Projects under way (v17, see Build/ProjectRules): which step, how many of its actions done, and when a wait ends.</summary>
    public Dictionary<string, ProjectProgress> Projects { get; set; } = new();
    public HashSet<string> ProjectsDone { get; set; } = new();
    /// <summary>Strange jobs offered, under way or done, by quest id (v24, QU1).</summary>
    public Dictionary<string, QuestState> Quests { get; set; } = new();
    /// <summary>Parts bought at the Yard for projects not yet started, by project id (v20, EA2b).</summary>
    public Dictionary<string, PartsOrder> Parts { get; set; } = new();
    /// <summary>Subscribers signed so far in each region a project opened (by project id): towns counted as a block (v17).</summary>
    public Dictionary<string, int> RegionSigned { get; set; } = new();
    /// <summary>Line-days up and line-days counted over a rolling month, in thousandths (v15, see Town/ServiceRules).</summary>
    public long ServiceUp { get; set; }
    public long ServiceTotal { get; set; }
    /// <summary>Houses Nez (the monopoly) connected before you got there (v11).</summary>
    public HashSet<string> NezLots { get; set; } = new();
    public bool NezNoticed { get; set; }
    public bool NezCompeting { get; set; }
    /// <summary>Which ad you're paying for (index into BookingRules.Ads), and jobs you've started today (v13).</summary>
    public int AdLevel { get; set; }
    public int PlayerJobsDay { get; set; }
    public int PlayerJobsToday { get; set; }

    // Money is whole period dollars.
    public long Cash { get; set; }
    public long RevenueThisMonth { get; set; }
    public long RevenueLastMonth { get; set; }
    public int Staff { get; set; }
    /// <summary>Enquiries waiting on the answering machine. Word of mouth grows this.</summary>
    public int MessagesWaiting { get; set; }
    /// <summary>Modems in stock. One goes into every new customer's house.</summary>
    public int Modems { get; set; } = 1;
    // ---- the catalogue and its shops (v36, CAL1, Town/Stock.cs) ----
    /// <summary>Boxes left on a shop's shelf, by item id; an item not here has a full shelf.</summary>
    public Dictionary<string, int> Shelf { get; set; } = new();
    /// <summary>Shelves Sol sold out of and rang for, by item id: the day they're filled again.</summary>
    public Dictionary<string, int> SolOrdered { get; set; } = new();
    /// <summary>Boxes in the van for orders, by item id (the line's modems are <see cref="Modems"/>).</summary>
    public Dictionary<string, int> Boxes { get; set; } = new();
    /// <summary>Parcels from the trade catalogue, on their way or on your step.</summary>
    public List<Parcel> Parcels { get; set; } = new();
    /// <summary>Items the trade magazine has told you of (and the first year's, which you knew).</summary>
    public List<string> Known { get; set; } = new();
    /// <summary>This month's trade magazine, on the mat.</summary>
    public Issue? Magazine { get; set; }
    /// <summary>Pairs whose loading coil was cut out at its pit, "HM:4" (FIT1, v37).</summary>
    public List<string> Deloaded { get; set; } = new();
    /// <summary>Pairs a repair cleared of a bridge tap or a wet joint, "KX:2" (FIT1, v37).</summary>
    public List<string> Cleared { get; set; } = new();
    // ---- pairs and ports (v39, NET1, Net/CapacityRules.cs) ----
    /// <summary>Pair gain units fitted per cable id (each adds +4 working pairs, capping fast modems).</summary>
    public Dictionary<string, int> PairGainUnits { get; set; } = new();
    /// <summary>Customer ids placed on a pair gain unit when their pillar's clean copper pairs were full.</summary>
    public HashSet<string> PairGainCustomers { get; set; } = new();
    /// <summary>Cable ids cut over onto fresh copper pairs after augmentation (pair gain units removed).</summary>
    public HashSet<string> CutOver { get; set; } = new();
    /// <summary>Extra exchange port cards fitted in the rack, by kind (ModemBank, Isdn, Dslam).</summary>
    public Dictionary<Net.PortKind, int> PortCardsFitted { get; set; } = new();
    /// <summary>Bought exchange port cards waiting to be slotted into the rack, by kind.</summary>
    public Dictionary<Net.PortKind, int> PortCardsStock { get; set; } = new();
    public Dictionary<string, Household> Households { get; set; } = new();
    public List<OddJob> Jobs { get; set; } = new();
    public int JobsDone { get; set; }

    // Almanac spine
    public long ArchiveMilli { get; set; }
    public int Echo { get; set; }
    public Dictionary<string, EntryStatus> Entries { get; set; } = new();
    /// <summary>Entries recalled before their public announcement, in order (newest last). Correction drifts the newest.</summary>
    public List<string> EarlyRecalls { get; set; } = new();
    public HashSet<string> FiredAnnouncements { get; set; } = new();
    public Dictionary<string, int> AnnouncementShift { get; set; } = new();

    // Earned automation: work kind id -> stage index
    public Dictionary<string, int> WorkStage { get; set; } = new();

    public List<Customer> Customers { get; set; } = new();
    public Dictionary<string, PromiseRecord> Ledger { get; set; } = new();
    public List<LatentDefect> Defects { get; set; } = new();
    /// <summary>v32 (IN3): the signed job sheets on the spike, newest last.</summary>
    public List<JobSheet> Sheets { get; set; } = new();
    /// <summary>Surfaced faults waiting for a repair visit (v2).</summary>
    public List<Fault> Faults { get; set; } = new();
    /// <summary>A wet joint in a cable's pit (FX1, v38, <c>Net/StreetFaults.cs</c>): the homes from its terminal out are dead until it's found and re-made.</summary>
    public StreetFault? StreetFault { get; set; }
    /// <summary>The day the last street fault was proved good (FX1, v38): the next waits a while.</summary>
    public int StreetFaultClosedDay { get; set; }
    /// <summary>Street faults found and fixed (FX1, v38).</summary>
    public int StreetFaultsFixed { get; set; }
    /// <summary>Customers connected by staff without you (v2).</summary>
    public int TechInstalls { get; set; }
    public int FaultsFixed { get; set; }
    /// <summary>Pole lines under construction, by premise id (v3).</summary>
    public Dictionary<string, LineProgress> Lines { get; set; } = new();

    // v4: the network carries something
    public List<Exchange> Exchanges { get; set; } = new() { new Exchange { Id = "ex-town", Name = "Main Street" } };
    /// <summary>Line cards bought but not yet fitted.</summary>
    public int LineCards { get; set; }
    public EveningReport? LastEvening { get; set; }
    /// <summary>Tonight at the Board as it is lived, and where the cords are (v22, EV1).</summary>
    public Net.EveningState Evening { get; set; } = new();
    public int EngagedThisMonth { get; set; }
    /// <summary>House installs under way, by customer id.</summary>
    public Dictionary<string, InstallProgress> Installs { get; set; } = new();
    /// <summary>Days ahead of the rest of the world each act was begun, by act id. Rivals start from the public date.</summary>
    public Dictionary<string, int> HeadStartDays { get; set; } = new();
    /// <summary>Catalogue orders waiting to be fitted.</summary>
    public List<Order> Orders { get; set; } = new();
    /// <summary>Upgrade calls on the answering machine, not played yet (v26, DP3): played, each becomes an order.</summary>
    public List<Order> Calls { get; set; } = new();
    /// <summary>The day each step of the modem ladder arrived in your world, by product id (v26, DP3): its wave and its price count from it.</summary>
    public Dictionary<string, int> Arrived { get; set; } = new();
    /// <summary>Sites a storm took down, by project id (v27, DP5): the town is cut off until the repair there is done.</summary>
    public Dictionary<string, SiteDown> Down { get; set; } = new();
    /// <summary>Storms lived through (v27, DP5): the lineman's line waits for the first.</summary>
    public int StormsSeen { get; set; }
    /// <summary>Days each town has been cut off this month (v27, DP5): a day cut off is a day its lines don't pay. Cleared when the month is billed.</summary>
    public Dictionary<string, int> DownDays { get; set; } = new();
    /// <summary>Towns that have once signed up in full (v28, DP6): lines lost after that come back slowly, by word of mouth.</summary>
    public HashSet<string> RegionFull { get; set; } = new();
    /// <summary>Towns NezTel has leafleted for being behind (v28, DP6): the leaflet comes once a town turns restless.</summary>
    public HashSet<string> Leafleted { get; set; } = new();
    /// <summary>The dreams already dreamt (v34, DR1): each plays once per save.</summary>
    public HashSet<string> Dreamt { get; set; } = new();
    /// <summary>PIP's line about last night's dream, for the next morning's text (v34), then cleared.</summary>
    public string? DreamMorning { get; set; }
    /// <summary>NezTel's three moves (v29, DP4): the pole fee, the price cut, the loyalty offer.</summary>
    public Telo.Sim.Nez.NezCampaign Campaign { get; set; } = new();
    public int OrdersDone { get; set; }

    // v5: running the Board
    public List<BoardFile> BoardFiles { get; set; } = new();
    /// <summary>How much notice the file area has drawn from people with solicitors.</summary>
    public int BoardHeat { get; set; }
    public bool BoardWarned { get; set; }
    public int MailLastRunDay { get; set; } = -1;
    public int MailMissed { get; set; }
    public long MailBillCents { get; set; }

    // v6: the clock, people, and paper
    /// <summary>Minutes since six this morning (the sim's day runs 06:00 to 06:00).</summary>
    public int Minute { get; set; } = 150;
    public List<StaffMember> StaffMembers { get; set; } = new();
    /// <summary>Job tickets handed to staff: ticket key to staff id.</summary>
    public Dictionary<string, string> Assigned { get; set; } = new();
    /// <summary>1 Main Street is leased: staff collect their own tickets and are paid by the week.</summary>
    public bool HasDepot { get; set; }

    /// <summary>The switchboard (v7).</summary>
    /// <summary>GROW1 (v40): construction stages of empty building plots, keyed by lot id.</summary>
    public Dictionary<string, Town.PlotState> Plots { get; set; } = new();
    /// <summary>EA4 (v41): started projects handed over to specialist crews (linecrew, rigger, dcteam).</summary>
    public HashSet<string> DelegatedProjects { get; set; } = new();
    /// <summary>DC3 (v42): physical racks (Halden 42U core + remote 12U racks), boxes, ports, and patch leads.</summary>
    public Dictionary<string, Net.RackState> Racks { get; set; } = new();
    /// <summary>DC8 (v42): rented customer colocation racks in Halden's Hall (contributes to kW load & monthly revenue).</summary>
    public int ColoRacks { get; set; }
    /// <summary>DC4 (v43): Halden Planning Room pin board topology (pins, strings, work orders, big switch).</summary>
    public Net.TopologyState Topology { get; set; } = new();
    /// <summary>DC7/DC8 (v44): DC team ops, Meet-Me cross-connects, remote hands tickets, and 2nd standby generator.</summary>
    public Net.DcOpsState DcOps { get; set; } = new();
    /// <summary>DC9b (v45): timed 01:00–05:00 Migration Night server move from the fish cold store to Halden.</summary>
    public Net.MigrationState Migration { get; set; } = new();
    /// <summary>SB4 (v46): proper steel frame pre-jumpering & cutover night state.</summary>
    public Net.CutoverState FrameCutover { get; set; } = new();
    /// <summary>RC1 (v46): line-plan pair records that drifted from delegated staff writes.</summary>
    public List<Net.RecordDrift> RecordDrifts { get; set; } = new();
    /// <summary>GEAR1 (v47): personal gear, fleet upgrades, workshop HQ props, daily rituals & van fuel.</summary>
    public Town.GearState Gear { get; set; } = new();
    /// <summary>GYM1 (v48): Ironworks Gym workouts, permanent fitness XP, tea/pie snacks & Local Mile PB.</summary>
    public Town.FitnessState Fitness { get; set; } = new();
    /// <summary>ALIVE1 (v48): roadside salvage crates, loose street cabinets, ringing phone boxes, pub dog & benches.</summary>
    public Town.StreetLifeState StreetLife { get; set; } = new();
    /// <summary>TOWN1 (v48): company marketing, crew morale & visible civic world investments.</summary>
    public Town.TownInvestState TownInvest { get; set; } = new();
    /// <summary>WORLD-PACK2 (v49): planet wonder discoveries, specialist fleet & daily garage/cinema/library buffs.</summary>
    public Town.ExploreState Explore { get; set; } = new();
    /// <summary>LIVE1 (v50): Route 42 bus rides, daily noticeboard errands, Saturday market, Walkman tapes & crew overtime.</summary>
    public Town.LivingWorldState Living { get; set; } = new();
    /// <summary>IW4 (v51): Physical room delivery inbox (Doormat Mail Tray, 1985 Thermal Fax, Transistor Desk Radio).</summary>
    public Town.DeliveryInbox Inbox { get; set; } = new();
    /// <summary>CONTRACTS (v52): Commercial telecom tenders, active NTU commissions &amp; monthly SLA retainers.</summary>
    public Town.ContractState Contracts { get; set; } = new();
    /// <summary>FRONT1 (v53): Difficulty mode (Easy / Standard / Hard / Sandbox) &amp; God Mode playtest assist flag.</summary>
    public Town.DifficultyMode Difficulty { get; set; } = Town.DifficultyMode.Standard;
    public bool GodAssist { get; set; }
    /// <summary>RICH1 (v55): Founder's bank loans, credit standing &amp; weekly Chronicle ad/read state.</summary>
    public Town.FinanceState Finance { get; set; } = new();
    /// <summary>RICH1 (v55): Daily street neighbour chats, tips &amp; pavement pitches.</summary>
    public Town.NeighbourState Neighbours { get; set; } = new();
    /// <summary>RICH2 (v56): Weekly trade bulletins &amp; manufacturer warranty batch credits.</summary>
    public Town.MarketEventState MarketEvents { get; set; } = new();
    /// <summary>RICH2 (v56): Staff craft ranks (jobs completed) &amp; weekly bakery treat morale.</summary>
    public Work.CrewMoraleState CrewMorale { get; set; } = new();
    /// <summary>RICH3 (v57): Act 6 live mobile masts, Main Street phone shop &amp; mobile subscribers.</summary>
    public Net.MobileState Mobile { get; set; } = new();
    /// <summary>RICH4 (v58): Act 7 Halden Flats orbital launch complex &amp; satellites.</summary>
    public Net.OrbitState Orbit { get; set; } = new();
    /// <summary>RICH5 (v59): Seasonal valley town festivals sponsored per year.</summary>
    public Town.FestivalState Festivals { get; set; } = new();
    /// <summary>RICH6 (v60): Trade Guild certificates earned &amp; award days.</summary>
    public Town.CertificationState Certifications { get; set; } = new();
    /// <summary>RICH6 (v60): Desk Fax remote courier restock orders.</summary>
    public Town.FaxOrderState FaxOrders { get; set; } = new();
    /// <summary>FULL2 (v61): Act 6 live Spectrum Auction vs NezTel (900/1800/2100 MHz + fallback).</summary>
    public Net.SpectrumAuctionState Spectrum { get; set; } = new();
    /// <summary>FULL3 (v62): Act 7 Platform choices (Data Privacy, Regulator visit, NezTel fork, Solar DC / Edge CDN).</summary>
    public Net.PlatformState Platform { get; set; } = new();
    /// <summary>FULL3 (v62): Act 7 Halden 42U Core Rack NOC Alarm Storm state.</summary>
    public Net.AlarmStormState AlarmStorm { get; set; } = new();
    /// <summary>FULL4 (v63): Act 8 Intelligent Infrastructure, 2034 Blackout Finale &amp; Exchange 0 state.</summary>
    public Net.FinaleState Finale { get; set; } = new();
    public BoardState Switch { get; set; } = new();
    public List<GameEvent> Log { get; set; } = new();
    public int NextId { get; set; } = 1;

    /// <summary>Today, shown in the world year (YR1). Rules that need the clock's own calendar use <c>new GameDate(Day)</c>.</summary>
    public GameDate Date => DateOf(Day);
    /// <summary>A day shown in the world year (a due date, a vote): the clock's day and month, the year moved with today's.</summary>
    public GameDate DateOf(int day) => new(day) { Shift = WorldYear - new GameDate(Day).ToDate().Year };
    /// <summary>The world year (YR1, `Act/WorldYear.cs`): follows the acts' progress, never goes back. Saved (v35) because New Year's Days add to it.</summary>
    public int WorldYear { get; set; } = 1983;
    public int Archive => (int)(ArchiveMilli / 1000);
    public int LiveSubscribers => Customers.Count(c => c.Live && c.Installed);
    /// <summary>Everyone on your network: the people you connected one by one, and the towns your projects opened.</summary>
    public int RegionSubscribers => RegionSigned.Values.Sum();
    public int TotalSubscribers => LiveSubscribers + RegionSubscribers + (Mobile?.MobileSubscribers ?? 0)
        + Net.SpectrumAuctionRules.BonusSubscribers(this) + Net.PlatformRules.BonusSubscribers(this)
        + Net.FinaleRules.BonusSubscribers(this);
    public int PendingInstalls => Customers.Count(c => c.Live && !c.Installed);
    public int ReadyForFrame => Customers.Count(c => c.Live && !c.Installed && c.SocketFitted);
    public int LedgerServed => Ledger.Values.Count(p => p.Status == PromiseStatus.Served);

    public string NewId(string prefix) => $"{prefix}-{NextId++}";

    public const int MaxLog = 500;

    public void Emit(EventKind kind, string text, string? refId = null)
    {
        Log.Add(new GameEvent(Day, kind, text, refId));
        if (Log.Count > MaxLog) Log.RemoveRange(0, Log.Count - MaxLog);
        Town.EventDeliveryRules.Record(this, kind, text, refId);
    }
}
