namespace Telo.Sim.Content;

// Definitions are immutable records loaded from game/content/*.json.
// Instances (state) live in World/GameState and only reference definitions by stable string id.

public enum WorkMode { Manual, Delegated, Automated }

/// <summary>How the player *sees* a kind of work. The UI literally changes as this climbs.</summary>
public enum InterfaceTier { Paper, Terminal, Database, Dashboard }

public enum ConditionKind { Subscribers, Cash, Staff, MonthlyRevenue, LedgerServed, RecalledEntries, Customers, SocketsFitted, JobsDone, Knocked, ServiceNines, ProjectsDone, Built, SpectrumWon, AlarmStormCleared, PlatformChoices }

/// <summary>A threshold on something measured (<see cref="Kind"/> at least <see cref="Value"/>), or, for <see cref="ConditionKind.Built"/>, one named project built (<see cref="Id"/>).</summary>
public sealed record Condition(ConditionKind Kind, long Value)
{
    /// <summary>The project a <see cref="ConditionKind.Built"/> condition asks for (DC1: Act 5 ends when the board is lit).</summary>
    public string? Id { get; init; }
}

/// <summary>One part of an assembly, outermost first: what it is, what holds it, and whether it can be the fault.</summary>
public sealed record PartDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Fastener { get; init; } = "none";
    public int Count { get; init; } = 1;
    public bool CanFail { get; init; }
}

/// <summary>
/// A thing in the world as parts and fasteners (game/content/assemblies.json, spine step 6). A fault is one bad part; a repair
/// undoes what is in the way, finds it, replaces it and does it all up again. A new appliance is data, not code.
/// </summary>
public sealed record AssemblyDef
{
    public required string Id { get; init; }
    public string Name { get; init; } = "";
    /// <summary>The odd job (by title) this assembly is the work of.</summary>
    public string Job { get; init; } = "";
    /// <summary>"repair" (find and replace a bad part) or "install" (build it).</summary>
    public string Mode { get; init; } = "repair";
    /// <summary>Kit beyond the toolbox, by name (ladder, cableDrum).</summary>
    public List<string> Needs { get; init; } = new();
    public List<PartDef> Parts { get; init; } = new();
}

/// <summary>
/// One chapter of the plot (game/content/plot.json). Chapters run in one line, never overlapping: the current chapter is the first
/// whose <see cref="DoneWhen"/> is not yet met (any one condition finishes it). Each teaches one thing; the last has no end.
/// </summary>
public sealed record ChapterDef
{
    public required string Id { get; init; }
    public string Title { get; init; } = "";
    /// <summary>Which first-hour step this chapter is (everything after the first hour is "free").</summary>
    public Town.OnboardingStep Step { get; init; } = Town.OnboardingStep.Free;
    /// <summary>The action (by id prefix) this chapter teaches. The bot and the phone use it.</summary>
    public string Teaches { get; init; } = "";
    /// <summary>The morning text that opens the chapter (on the phone).</summary>
    public string Text { get; init; } = "";
    public List<Condition> DoneWhen { get; init; } = new();
}

public sealed record ActDef
{
    public required string Id { get; init; }
    public required int Index { get; init; }
    public required string Name { get; init; }
    public required string Years { get; init; }
    public required string BusinessModel { get; init; }
    public required string BindingConstraint { get; init; }
    public required string SignatureMinigame { get; init; }
    /// <summary>The act cannot begin until this public announcement has fired. The queue is the gate, not the calendar.</summary>
    public string? GateAnnouncement { get; init; }
    /// <summary>Conditions that complete this act and let the next one begin.</summary>
    public List<Condition> ExitMilestone { get; init; } = new();
    public string ExitText { get; init; } = "";
}

public sealed record AnnouncementDef
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    /// <summary>Default public date, ISO yyyy-mm-dd. The player can push/pull it with calendar levers.</summary>
    public required string Date { get; init; }
    public string Headline { get; init; } = "";
}

public sealed record AlmanacEntryDef
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public string Blurb { get; init; } = "";
    /// <summary>The public announcement this knowledge corresponds to. Recalling before it fires is "early".</summary>
    public required string Announcement { get; init; }
    /// <summary>Entry stays sealed until the company has reached this act.</summary>
    public int Act { get; init; }
    public int ArchiveCost { get; init; }
    /// <summary>Echo gained per (started) year of earliness.</summary>
    public int EchoPerYearEarly { get; init; } = 5;
    public List<string> Requires { get; init; } = new();
    /// <summary>The one word you remember of it before it's recalled (the memory wall's blank card, TREE1). Looks only.</summary>
    public string? Word { get; init; }
}

/// <summary>The person a work stage brings in, if it is a hire.</summary>
public sealed record HireDef
{
    public required string Name { get; init; }
    /// <summary>Kinds of ticket they can be handed. Empty for people whose work isn't on tickets (the co-sysop).</summary>
    public List<Work.TicketKind> Does { get; init; } = new();
    public int JobsPerDay { get; init; } = 2;
    /// <summary>Paid per job until there is a depot.</summary>
    public long PieceRate { get; init; }
    public long WeeklyWage { get; init; }
    /// <summary>
    /// A neighbour helping out for pin money (Grace at the board, EV1), not staff: doesn't count toward "staff" (the Act 0
    /// milestone, the terminal, the road, the pager) and goes home when the work is automated.
    /// </summary>
    public bool Helper { get; init; }
}

public sealed record WorkStageDef
{
    public required WorkMode Mode { get; init; }
    public required InterfaceTier Interface { get; init; }
    /// <summary>Chance a task done in this stage is done right. Manual = the player's own skill (1000).</summary>
    public int AccuracyPermille { get; init; } = 1000;
    public long Cost { get; init; }
    public long MonthlyUpkeep { get; init; }
    public string? RequiresEntry { get; init; }
    public int RequiresAct { get; init; }
    /// <summary>Live, paying subscribers needed before this stage makes sense (you can't hire on nothing).</summary>
    public int RequiresSubscribers { get; init; }
    public string Description { get; init; } = "";
    /// <summary>Every improvement creates a new problem. Shown to the player before they commit.</summary>
    public string NewProblem { get; init; } = "";
    public HireDef? Hire { get; init; }
}

public sealed record WorkKindDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required List<WorkStageDef> Stages { get; init; }
}

/// <summary>A line the player builds by hand to reach a premise: poles along a planet road.</summary>
public sealed record PoleLineDef
{
    public required string Road { get; init; }
    public double SpacingM { get; init; } = 60;
    public long PoleCost { get; init; } = 15;
    /// <summary>Paid when the line is finished: the county's rural lines grant.</summary>
    public long Grant { get; init; }
}

public sealed record PremiseDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Reason { get; init; }
    public long CostToServe { get; init; }
    public int Act { get; init; }
    public string Story { get; init; } = "";
    /// <summary>Set when reaching them means building a pole line yourself rather than paying a fee.</summary>
    public PoleLineDef? PoleLine { get; init; }
}

public sealed record ProductStepDef
{
    public required string Verb { get; init; }
    public int Clicks { get; init; } = 1;
    public int Minutes { get; init; } = 4;
    public List<Town.Tools> Needs { get; init; } = new();
    /// <summary>Done once on every socket in the house (DP3's line filters): its clicks and minutes are for one socket.</summary>
    public bool PerSocket { get; init; }
}

/// <summary>Something a subscriber can order besides the line: an extension, an answering machine, a faster modem.</summary>
public sealed record ProductDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    /// <summary>What the customer says when they ring to ask for it.</summary>
    public string Pitch { get; init; } = "";
    /// <summary>What they pay you, once.</summary>
    public long Price { get; init; }
    /// <summary>What Sol charges you for the hardware.</summary>
    public long Cost { get; init; }
    public long MonthlyExtra { get; init; }
    public int RequiresAct { get; init; }
    public string? RequiresEntry { get; init; }
    /// <summary>Which kinds of household want it. Empty means anyone.</summary>
    public List<string> Archetypes { get; init; } = new();
    public List<ProductStepDef> Steps { get; init; } = new();
    /// <summary>JOB1: its install type (installs.json): the procedure it's fitted by, when it has no steps of its own.</summary>
    public string? Install { get; init; }
    /// <summary>JOB1: a house has one product of a group at most (a business needs one kind of business line: the pub its key system, the bank its alarm).</summary>
    public string? Group { get; init; }
    /// <summary>JOB1: only rung for by a house whose line has as many bells as it can ring (the ringer booster).</summary>
    public bool RingerLoad { get; init; }
    /// <summary>How it changes the length of their evening calls to the Board (1000 = no change; a fast modem halves it).</summary>
    public int CallLengthPermille { get; init; } = 1000;
    public string BodgeDefect { get; init; } = "something fitted in a hurry";

    // ---- the modem ladder (DP3, D72, D74; Town/Upgrades.cs) ----
    /// <summary>
    /// Its step on the modem ladder: 0 for anything else (the first modem, fitted with the line, is step 0 too). A ladder product
    /// is never in the catalogue's random calls: its calls come in a <see cref="Wave"/>, and a house two steps behind grows restless.
    /// Its <see cref="MonthlyExtra"/> replaces the step below's, and its <see cref="Archetypes"/> are who asks first (anyone asks in the end).
    /// </summary>
    public int Generation { get; init; }
    /// <summary>Sockets it adds to the house (an extension, a second line): a step done "on every socket" is done this many more times.</summary>
    public int Sockets { get; init; }
    /// <summary>What people call it in passing, with its article ("a 2400", "broadband"); the name when empty.</summary>
    public string Short { get; init; } = "";
    /// <summary>On sale once this project is built (broadband: the DSLAM). Checked by <see cref="ContentDb.Validate"/>.</summary>
    public string? RequiresProject { get; init; }
    /// <summary>What a household two steps behind says when it rings about it.</summary>
    public string RestlessPitch { get; init; } = "";
    /// <summary>How a ladder step's calls come: a chance a day for each household that hasn't got it yet.</summary>
    public WaveDef? Wave { get; init; }
    /// <summary>What Sol charges falls from the day it arrives in your world (R7): <see cref="Cost"/> is the first day's.</summary>
    public PriceFallDef? PriceFalls { get; init; }
}

/// <summary>
/// A ladder step's calls (DEPTH.md R6, the Bass model): each day, a household that hasn't got it rings with a chance of
/// <see cref="Ads"/> permille if it is one who asks first (the product's archetypes), plus <see cref="WordOfMouth"/> permille
/// times the share who have it already: half among the people it rings (DP1's ties), half across the town.
/// </summary>
public sealed record WaveDef
{
    public int Ads { get; init; }
    public int WordOfMouth { get; init; }
}

/// <summary>Sol's price comes down by <see cref="Permille"/> every <see cref="EveryDays"/> days from its arrival, never below <see cref="Floor"/>.</summary>
public sealed record PriceFallDef
{
    public int Permille { get; init; }
    public int EveryDays { get; init; } = 14;
    public long Floor { get; init; }
}

public enum LotKind { House, Shop, Farm, Depot, Yard }

/// <summary>
/// A street's cable as it lands on your frame (SB1, D71, docs/THE_FRAME.md): ten pairs a strip, its lots in pair order (pair 1
/// first), its colour band shared with the service cards and the line plan. It is on the frame once <see cref="Project"/> is
/// built (none: from the start).
/// </summary>
public sealed record CableDef
{
    public required string Id { get; init; }
    public string Name { get; init; } = "";
    /// <summary>Two letters on the strip's label and the card ("CL 7").</summary>
    public string Code { get; init; } = "";
    /// <summary>The colour band, "#rrggbb".</summary>
    public string Colour { get; init; } = "#808080";
    public int Pairs { get; init; } = 10;
    public string? Project { get; init; }
    public List<string> Lots { get; init; } = new();
    public string Note { get; init; } = "";
    /// <summary>
    /// Looks only (MAP1): its row on the line plan, [from x, y, to x] as fractions of the sheet from the top left. Its homes
    /// are drawn along it in pair order, north lots above and south below.
    /// </summary>
    public List<double> Plan { get; init; } = new();
    /// <summary>Looks only (MAP1): the place on the line plan it runs out from: none for the frame, or a project (the pillar).</summary>
    public string? Via { get; init; }
    /// <summary>Its 10-pair strips on the frame.</summary>
    public int Strips => (Pairs + 9) / 10;
    /// <summary>FIT1: metres of cable from the frame to its first house (each house adds its way along the street).</summary>
    public double LengthM { get; init; } = 200;
    /// <summary>FIT1: the copper's thickness, millimetres (0.4, 0.5 or 0.64; thinner is more ohms a kilometre).</summary>
    public double Gauge { get; init; } = 0.5;
    /// <summary>FIT1: what's round the pairs: old paper and lead sheath, or new jelly-filled.</summary>
    public string Kind { get; init; } = "paper";
    /// <summary>FIT1: loading coils in a pit along it (good for voice on a long line, and an ADSL line won't sync through one).</summary>
    public bool Loaded { get; init; }
    /// <summary>FIT1: the last this many houses on it share a pair gain unit (the cable was short of pairs): voice only, slow modems.</summary>
    public int PairGain { get; init; }
    /// <summary>FIT1: where its loading coil pit is, east/south of its project's site (only for a loaded cable).</summary>
    public List<double> Pit { get; init; } = new();
    /// <summary>NET1: working copper pairs through the pillar before augmentation (0 = full <see cref="Pairs"/>).</summary>
    public int PillarPairs { get; init; }
    /// <summary>NET1: optional augmentation project id (e.g. "proj-aug-eg") that opens all <see cref="Pairs"/> clean copper pairs.</summary>
    public string? AugmentProject { get; init; }
    /// <summary>Loop resistance, ohms per kilometre of pair, printed on its tag.</summary>
    public int OhmsPerKm => Gauge <= 0.4 ? 280 : Gauge <= 0.5 ? 180 : 110;
}

/// <summary>How a project's parts reach its site (EA2b, D43): a crate on your van, the Yard's lorry, or no parts at all (a form, a handshake).</summary>
public enum PartsBy { Van, Lorry, None }

/// <summary>A building someone lives or works in. Offsets are metres east/south of its site centre on the planet.</summary>
public sealed record LotDef
{
    public required string Id { get; init; }
    public LotKind Kind { get; init; }
    public required string Site { get; init; }
    public double East { get; init; }
    public double South { get; init; }
    public double Yaw { get; init; }
    public string Resident { get; init; } = "";
    public string Archetype { get; init; } = "family";
    public long Fee { get; init; } = 8;
    /// <summary>Set when this household is a Last Mile case: too far or too costly to sign up by knocking.</summary>
    public string? Premise { get; init; }
    /// <summary>Paying subscribers you need before this household has heard of you (0: from the start). How new streets and villages open up.</summary>
    public int OpensAt { get; init; }
    /// <summary>A project that has to be built before this household can be connected (the poles up their lane, the village cabinet).</summary>
    public string? NeedsProject { get; init; }
    /// <summary>
    /// A business or public building rather than a home (the pub, the post office, the school): somebody is always minding it,
    /// so nobody pops out from it, and neighbours pop in while it's open (Town/PeopleRules).
    /// </summary>
    public bool Business { get; init; }
    /// <summary>Who they ring most (DP1, <c>Town/Ties.cs</c>): lot ids on the same site, replacing the seeded picks. Ties go both ways.</summary>
    public IReadOnlyList<string>? Rings { get; init; }
    /// <summary>GROW1 (D78): true for an empty building plot that goes up stage by stage over the acts before its family moves in.</summary>
    public bool Plot { get; init; }
    /// <summary>GROW1: act id (e.g. <c>act1-bbs</c>) or project id that must be reached before this plot can start building.</summary>
    public string? After { get; init; }
}

/// <summary>
/// What kind of work a project step is, and so how it plays in the world (HO2, docs/POLISH.md §2). The sim keeps every step's
/// minutes and outcome whatever its kind; only <see cref="Connect"/> and <see cref="Test"/> change a rule: a connection made in a
/// hurry can go on the wrong terminal, and the project's next test finds it and sends you back (a revisit, never lost progress).
/// </summary>
public enum StepKind
{
    /// <summary>Work points on the part (HO1): bolts, clamps, screws, spadefuls. The default.</summary>
    Fasten,
    /// <summary>Walk the cable (or rods, or a spade) along a route, clipping it at each point.</summary>
    Run,
    /// <summary>Each end to its terminal by its tag; in a hurry one can go on the wrong one.</summary>
    Connect,
    /// <summary>Clip the test set on and read it; a crossed pair sends you back to it.</summary>
    Test,
    /// <summary>Pick the part up where it was left and set it down in its outline.</summary>
    Carry,
    /// <summary>Ladder against it, and the points at the top come within reach (HO3: the dish).</summary>
    Climb,
    /// <summary>Walk the form or the thing to a person and give it to them.</summary>
    HandOver,
    /// <summary>Nothing to hold: a date on the signboard, a word on the phone when it's over.</summary>
    Wait,
    /// <summary>Work points that take something away.</summary>
    Remove,
}

/// <summary>One step of a project: an action held for a while, a few times over, with the kit it needs here.</summary>
public sealed record ProjectStepDef
{
    /// <summary>The step in words ("String the wire up Church Lane"). Its kind of work is <see cref="Kind"/>.</summary>
    public required string Verb { get; init; }
    /// <summary>How it plays in the world (HO2); untagged steps are worked at points (fasten).</summary>
    public StepKind Kind { get; init; } = StepKind.Fasten;
    public int Clicks { get; init; } = 1;
    public int Minutes { get; init; } = 15;
    public List<string> Needs { get; init; } = new();
    /// <summary>Days to wait before this step can start (NezTel's engineer is booked; the concrete has to set).</summary>
    public int WaitDays { get; init; }
    /// <summary>What you're waiting for, in words.</summary>
    public string WaitText { get; init; } = "";
    /// <summary>
    /// Looks only (HO1): which stage of the site's model this step builds and is worked at (its <c>stage-n</c> parts and
    /// <c>wp-sn-…</c> points); unset means the step's own index, -1 none (a wait, a word with someone). No rule reads it.
    /// </summary>
    public int? Stage { get; init; }
    /// <summary>
    /// A strange job's test (QU1): what the set reads, in words ("low: something is wet"). Unset reads good; a reading that
    /// starts "low" or "bad" lights the lamp red. Only on test steps.
    /// </summary>
    public string? Reads { get; init; }
}

/// <summary>What finishing a project changes.</summary>
public sealed record ProjectRewardDef
{
    /// <summary>Extra lines in on the Board.</summary>
    public int LinesIn { get; init; }
    /// <summary>Extra switchboard panels it allows (eight subscribers each): a village comes in on its own panel.</summary>
    public int Panels { get; init; }
    /// <summary>Added to every live subscriber's monthly bill (a new service on their line).</summary>
    public long PerSubscriber { get; init; }
    public long MonthlyRevenue { get; init; }
    /// <summary>A monthly bill that comes with it (rent on a line, power).</summary>
    public long MonthlyCost { get; init; }
    /// <summary>Another project whose monthly cost this one ends (your own link replaces the leased one).</summary>
    public string? Cancels { get; init; }
    /// <summary>A whole town or region it opens: this many subscribers sign over the following weeks, counted and billed as a block.</summary>
    public int Region { get; init; }
    public string RegionName { get; init; } = "";
    /// <summary>What each of them pays a month.</summary>
    public long RegionFee { get; init; } = 15;
    /// <summary>What each of them costs a month to keep: support, power, leased capacity (EA1: towns pay a margin, not their whole fee).</summary>
    public long RegionCost { get; init; }
    /// <summary>DP6: the step of the modem ladder a town's exchange is on (1 dial-up, 3 broadband); an upgrade raises it to its own.</summary>
    public int Generation { get; init; }
    /// <summary>DP6, on an upgrade: what each of the town's lines pays a month more once it's done.</summary>
    public long FeeRise { get; init; }
}

/// <summary>
/// A project (projects.json): something built in the world, step by step, that opens the next part of the game. Every
/// project is gated (act, earlier projects, an Almanac page, how big you are) so the game flows from one to the next.
/// </summary>
public sealed record ProjectDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public int Act { get; init; }
    public required string Site { get; init; }
    /// <summary>The prop id of what stands there once it is built (props.json, e.g. "site.street-cabinet"). Presentation only.</summary>
    public string? Model { get; init; }
    public double East { get; init; }
    public double South { get; init; }
    /// <summary>
    /// Looks only (HO2): where a pole line's poles stand and a cable runs, as [east, south] metres from the project, nearest
    /// first. No rule reads it. A step that needs more points carries on straight past the last.
    /// </summary>
    public List<List<double>> Route { get; init; } = new();
    /// <summary>What its parts cost at the Yard (or, for a project with no parts, what it costs to start).</summary>
    public long Cost { get; init; }
    /// <summary>How the parts get there (EA2b): on your van (the default), on the Yard's lorry, or none to buy.</summary>
    public PartsBy Parts { get; init; } = PartsBy.Van;
    public List<string> RequiresProjects { get; init; } = new();
    public string? RequiresEntry { get; init; }
    public bool RequiresDepot { get; init; }
    public List<Condition> Requires { get; init; } = new();
    public List<ProjectStepDef> Steps { get; init; } = new();
    public ProjectRewardDef Reward { get; init; } = new();
    /// <summary>The one-line why, on the phone when it becomes available.</summary>
    public string Story { get; init; } = "";
    public string DoneText { get; init; } = "";
    /// <summary>The one word you remember of it before it opens (the memory wall's blank card, TREE1). Looks only.</summary>
    public string? Word { get; init; }
    /// <summary>Where it is drawn on the line plan once built (MAP1). Looks only. A project that brings a cable needs none.</summary>
    public PlanHintDef? Plan { get; init; }
    /// <summary>
    /// DP6: an optional upgrade of the town this project opened (its id begins "proj-up-"). It gates nothing: never required by
    /// another project or an act, never counted as a project done, never the "next build".
    /// </summary>
    public string? Upgrades { get; init; }
    /// <summary>
    /// NET1: an optional cable augmentation project for this cable id (its id begins "proj-aug-"). Gates nothing: never required by
    /// another project or an act, never counted as a project done, never the "next build".
    /// </summary>
    public string? Augments { get; init; }
}

/// <summary>
/// Where a project sits on the line plan (MAP1, looks only): its own mark <see cref="At"/> a spot on the sheet, or written
/// beside another mark (<see cref="On"/>); joined to what it hangs off (<see cref="From"/>) by a line of its
/// <see cref="Medium"/>. Marks are named by id: "frame", a cable, a lot or a project.
/// </summary>
public sealed record PlanHintDef
{
    /// <summary>[x, y] as fractions of the sheet from the top left.</summary>
    public List<double> At { get; init; } = new();
    /// <summary>No mark of its own: written beside this one (a building at a place already drawn).</summary>
    public string? On { get; init; }
    /// <summary>What its line runs from, or none.</summary>
    public string? From { get; init; }
    public Act.LinkMedium Medium { get; init; } = Act.LinkMedium.Copper;
    /// <summary>What's written by it (default: its remembered word).</summary>
    public string? Label { get; init; }
    /// <summary>Whose it is, if not yours ("NezTel": a leased line).</summary>
    public string? Owner { get; init; }
}

/// <summary>
/// How much further real trips are than the crow flies (travel.json, AP1). Written by the game's <c>--measure-travel</c>, which plans
/// a fixed sample of the script player's trips on the real world without walking them: door to door on foot inside each settlement,
/// driveway to driveway by van between them (off-road stretches counted at the van's half speed). <see cref="Act.Places"/> multiplies
/// every trip's land metres by these, so the time a trip costs is what a player really spends on the streets, paths and roads.
/// </summary>
public sealed record TravelDef
{
    /// <summary>Walking: route length over the crow-flies distance between the same two places.</summary>
    public double WalkFactor { get; init; } = 1;
    /// <summary>Driving: route length (off-road counted double) over the crow-flies distance.</summary>
    public double DriveFactor { get; init; } = 1;
    /// <summary>Game minutes to park, get out and get in again, added to every drive.</summary>
    public int ParkMinutes { get; init; } = 1;
}

/// <summary>How a strange job reaches you (D51: by a thing in the world, never a quest log).</summary>
public enum QuestDelivery { Machine, Door }

/// <summary>When a strange job can be offered (all must hold, besides its act and the first hour being learned).</summary>
public sealed record QuestOpensDef
{
    /// <summary>A role in the cast whose line must be live and yours (Mrs. Feeney's).</summary>
    public string? Customer { get; init; }
    /// <summary>Roles in the cast who must not be yours yet (still on NezTel's party line).</summary>
    public List<string> NotYours { get; init; } = new();
    /// <summary>Projects that must be built first.</summary>
    public List<string> Built { get; init; } = new();
}

/// <summary>One answer to a strange job's question: what it costs in time, and who thinks better of you.</summary>
public sealed record QuestOptionDef
{
    public required string Id { get; init; }
    /// <summary>What you say (the phone's top line names E and R by these).</summary>
    public string Text { get; init; } = "";
    /// <summary>What happens, in a line (PIP's phone).</summary>
    public string Says { get; init; } = "";
    /// <summary>Days lost before the work can go on (a night for the blessing).</summary>
    public int WaitDays { get; init; }
    /// <summary>What it costs, paid when you answer (a steel guard, a line card); not answerable without it (QU2).</summary>
    public long Cost { get; init; }
    /// <summary>Goodwill (permille on a knock) in each of <see cref="Lots"/>.</summary>
    public int Goodwill { get; init; }
    public List<string> Lots { get; init; } = new();
}

/// <summary>A choice put to you before a part's work, by a person who stands there (E for the first answer, R for the second).</summary>
public sealed record QuestChoiceDef
{
    /// <summary>The role who asks (they stand at the part's place).</summary>
    public required string Who { get; init; }
    public string Question { get; init; } = "";
    public List<QuestOptionDef> Options { get; init; } = new();
}

/// <summary>
/// One part of a strange job (STRANGE_JOBS.md §3): a real place, a story, and a few steps in the project step shape, played by
/// HO2's verbs; or, indoors, on the rug in someone's front room like an odd job.
/// </summary>
public sealed record QuestPartDef
{
    public required string Id { get; init; }
    /// <summary>Where it is, in a few words ("Mrs. Feeney's, Church Lane"): the notebook's page.</summary>
    public string Where { get; init; } = "";
    /// <summary>A role in the cast: the part is at their house (<see cref="East"/>/<see cref="South"/> from their lot).</summary>
    public string? At { get; init; }
    /// <summary>Without <see cref="At"/>: the site the part stands on (east/south from its centre).</summary>
    public string? Site { get; init; }
    public double East { get; init; }
    public double South { get; init; }
    public double Yaw { get; init; }
    /// <summary>What stands there (a prop id; a labelled box until it is modelled).</summary>
    public string? Model { get; init; }
    /// <summary>A role who stands there and tells it: you hear them out before the work (E on them).</summary>
    public string? Person { get; init; }
    /// <summary>What you learn when the part opens (PIP's phone), with {role} for names.</summary>
    public string Story { get; init; } = "";
    /// <summary>What they hand you, written into the notebook's Strange jobs page (Mrs. Feeney's list).</summary>
    public string Gives { get; init; } = "";
    /// <summary>Done on the rug in <see cref="At"/>'s front room (the odd-job bench), not at a site outside.</summary>
    public bool Indoors { get; init; }
    public List<List<double>> Route { get; init; } = new();
    public List<ProjectStepDef> Steps { get; init; } = new();
    /// <summary>Asked before the steps.</summary>
    public QuestChoiceDef? Choice { get; init; }
}

/// <summary>What finishing a strange job leaves in the world.</summary>
public sealed record QuestRewardDef
{
    public long Cash { get; init; }
    /// <summary>Added to the satisfaction of the <see cref="QuestOpensDef.Customer"/> role's line.</summary>
    public int Satisfaction { get; init; }
    /// <summary>Goodwill (permille on a knock) at each of the cast's houses.</summary>
    public int Goodwill { get; init; }
    /// <summary>Roles who ask you for lines of their own, <see cref="SignUpDays"/> after (the party line's twist).</summary>
    public List<string> SignUp { get; init; } = new();
    public int SignUpDays { get; init; }
}

/// <summary>How it ends: the first ending whose <see cref="Choice"/> matches the one you made (null matches any).</summary>
public sealed record QuestEndingDef
{
    public string? Choice { get; init; }
    public string Text { get; init; } = "";
    public QuestRewardDef Reward { get; init; } = new();
}

/// <summary>
/// A strange job (QU1, D69, quests.json): a named person with a strange problem, investigated with the verbs you already have,
/// sometimes a choice, an ending that stays in the world, a keepsake for the shelf and a field note that teaches. Optional:
/// it never gates an act, a project or a page, and the script player never takes one.
/// </summary>
public sealed record QuestDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public int Act { get; init; }
    /// <summary>
    /// Who's in it: role → lot id, the first set that fits the <see cref="Opens"/> conditions (a fallback pair when the first
    /// is already yours). The role "giver" brings it to you.
    /// </summary>
    public List<Dictionary<string, string>> Cast { get; init; } = new();
    public QuestOpensDef Opens { get; init; } = new();
    public QuestDelivery Delivery { get; init; } = QuestDelivery.Machine;
    /// <summary>What the giver says on the machine or at the door, with {role} for names.</summary>
    public string Message { get; init; } = "";
    /// <summary>A scripted fault on the <see cref="QuestOpensDef.Customer"/> role's line while the job is open (its words).</summary>
    public string? Fault { get; init; }
    public List<QuestPartDef> Parts { get; init; } = new();
    public List<QuestEndingDef> Endings { get; init; } = new();
    /// <summary>The prop that goes on the keepsake shelf in your room.</summary>
    public string Keepsake { get; init; } = "";
    /// <summary>What you write up last, in the trade's words: what really happened (the notebook's page).</summary>
    public string FieldNote { get; init; } = "";
}

/// <summary>
/// The directory (LK1): the credits, set as a page of a 1983 phone book. Makers first, then the people who chipped in on
/// Ko-fi (members and early buyers, D60). Each line is a name and what stands where the number would be.
/// </summary>
public sealed class DirectoryDef
{
    public List<DirectoryLine> Makers { get; set; } = new();
    public List<DirectoryLine> Supporters { get; set; } = new();
}

public sealed class DirectoryLine
{
    /// <summary>As the book lists it: surname first, in capitals, if they gave one ("OKAFOR Grace").</summary>
    public string Name { get; set; } = "";
    /// <summary>What stands in the number's place: what they did ("game, words, the planet"), or "member since 1/27".</summary>
    public string Line { get; set; } = "";
}

/// <summary>
/// A settlement's layout (places.json, RD1): its streets, and its gates, the points where a road out of it begins. Offsets
/// are metres east and south of the site's centre, in the frame the town is built in (<c>Act.Places.Offset</c>).
/// </summary>
public sealed record PlaceDef
{
    public string Site { get; init; } = "";
    public List<StreetDef> Streets { get; init; } = new();
    public List<GateDef> Gates { get; init; } = new();

    /// <summary>A gate's point (east, south) and the way it faces out of the place (a unit vector, east and south). Null if it names no street end or point.</summary>
    public (double East, double South, double FaceEast, double FaceSouth)? Resolve(GateDef g)
    {
        if (g.Street is { } name)
        {
            if (Streets.FirstOrDefault(s => s.Name == name) is not { } st) return null;
            bool far = st.NorthSouth ? g.End == "south" : g.End == "east";
            bool near = st.NorthSouth ? g.End == "north" : g.End == "west";
            if (!far && !near) return null;
            double along = far ? st.To : st.From, sign = far ? 1 : -1;
            return st.NorthSouth ? (st.At, along, 0, sign) : (along, st.At, sign, 0);
        }
        if (g.At is not { Count: 2 } at || Compass(g.Facing) is not { } f) return null;
        return (at[0], at[1], f.E, f.S);
    }

    /// <summary>The eight compass points as unit vectors (east, south).</summary>
    public static (double E, double S)? Compass(string? word)
    {
        const double d = 0.70710678118654752;
        return word switch
        {
            "east" => (1, 0), "west" => (-1, 0), "south" => (0, 1), "north" => (0, -1),
            "northeast" => (d, -d), "northwest" => (-d, -d), "southeast" => (d, d), "southwest" => (-d, d),
            _ => null,
        };
    }
}

/// <summary>A street: east-west at <see cref="At"/> metres south of the centre (or north-south at <see cref="At"/> east), from <see cref="From"/> to <see cref="To"/> along it.</summary>
public sealed record StreetDef
{
    public string Name { get; init; } = "";
    public bool NorthSouth { get; init; }
    public double At { get; init; }
    public double From { get; init; }
    public double To { get; init; }
}

/// <summary>
/// Where a road leaves a place: the end of one of its streets (<see cref="Street"/> and <see cref="End"/>: east, west, north or
/// south), so the road carries straight on from it; or, where a place has no street (the farm, Halden Flats), a point
/// (<see cref="At"/>, east and south) and the compass way it faces (<see cref="Facing"/>).
/// </summary>
public sealed record GateDef
{
    /// <summary>The road (a <c>PlanetGen</c> road id) that begins here.</summary>
    public string Road { get; init; } = "";
    public string? Street { get; init; }
    public string? End { get; init; }
    public List<double>? At { get; init; }
    public string? Facing { get; init; }
}

/// <summary>
/// A dream (dreams.json, DR1, D75): played on the first sleep of its act (<see cref="When"/> an act id) or after a project
/// is built (a project id), once per save. It shows <see cref="Built"/> finished and <see cref="Ghost"/> as a see-through
/// glimpse ahead, at <see cref="Hour"/>, along <see cref="Steps"/> (the clip format, read by the game), and comes to rest on
/// the memory wall's <see cref="Card"/>. <see cref="Morning"/> is PIP's line the morning after.
/// </summary>
public sealed record DreamDef
{
    public string Id { get; init; } = "";
    public string When { get; init; } = "";
    public double Hour { get; init; } = 21.5;
    public List<string> Built { get; init; } = new();
    public List<string> Ghost { get; init; } = new();
    public string? Card { get; init; }
    public string Morning { get; init; } = "";
    public List<System.Text.Json.JsonElement> Steps { get; init; } = new();
}

// ---- the catalogue (CAL1, D79, docs/THE_CALENDAR.md §3, §5; Town/Stock.cs) ----

/// <summary>What sort of thing an item is: something in a house, an install the exchange can give, cable and joints, a tool, a card in the exchange.</summary>
public enum ItemKind { Appliance, Service, Plant, Tool, Card }

/// <summary>Who sells it: Sol's shelf, the Yard's racks, or the trade catalogue by post (a parcel on the step days later).</summary>
public enum Store { Sols, Yard, Post }

/// <summary>
/// One dated thing in the world (catalogue.json). It arrives in the world year <see cref="Arrives"/> and stops being made in
/// <see cref="Goes"/> (0: never). With a <see cref="Store"/> someone sells it: Sol and the Yard from a shelf of
/// <see cref="Stock"/> boxes, restocked on Mondays; the catalogue by post in <see cref="LeadDays"/>. Without one it is news
/// only (the trade magazine, NezTel's window). An item whose id is a product's (products.json) is that order's box.
/// </summary>
public sealed record CatalogueItemDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public ItemKind Kind { get; init; }
    public int Arrives { get; init; }
    public int Goes { get; init; }
    public Store? Store { get; init; }
    public long Price { get; init; }
    /// <summary>Boxes on a full shelf.</summary>
    public int Stock { get; init; } = 3;
    /// <summary>By post: days from the order to the parcel on the step.</summary>
    public int LeadDays { get; init; } = 5;
    /// <summary>Sol sells it to the town, not to you: you see the shelf run down as people buy them.</summary>
    public bool Town { get; init; }
    /// <summary>What's printed on the box: what it needs from the line or the house (FIT1 reads <see cref="Fits"/>).</summary>
    public string Spec { get; init; } = "";
    /// <summary>FIT1: its ringer equivalence: the bells it adds to a line (over <c>LineReadings.MaxRen</c> and none of them ring).</summary>
    public int Ren { get; init; }
    /// <summary>What it needs from a line, as words FIT1 checks (quiet, dry, under3km, noPairGain, …).</summary>
    public List<string> Fits { get; init; } = new();
    /// <summary>Where a news-only item is seen (NezTel's window, Dunn's Disposals).</summary>
    public string? Where { get; init; }
}

/// <summary>
/// An install type (JOB1, `THE_CALENDAR.md` §6): a procedure on things, its steps by verb, the year it arrives in the trade,
/// and the thing that sits on the customer's rug while it's done (<c>socket</c>, <c>keysystem</c>, <c>router</c> …).
/// A product names one (<see cref="ProductDef.Install"/>) and is fitted by its steps.
/// </summary>
public sealed record InstallDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public int Arrives { get; init; } = 1983;
    public string Thing { get; init; } = "box";
    public List<ProductStepDef> Steps { get; init; } = new();
}
