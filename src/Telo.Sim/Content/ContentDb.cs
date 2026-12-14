using System.Text.Json;
using System.Text.Json.Serialization;

namespace Telo.Sim.Content;

/// <summary>All static game content. Loaded from JSON strings so the sim never touches the file system itself.</summary>
public sealed class ContentDb
{
    public IReadOnlyList<ActDef> Acts { get; }
    public IReadOnlyDictionary<string, AnnouncementDef> Announcements { get; }
    public IReadOnlyDictionary<string, AlmanacEntryDef> Almanac { get; }
    public IReadOnlyDictionary<string, WorkKindDef> Work { get; }
    public IReadOnlyDictionary<string, PremiseDef> Premises { get; }
    public IReadOnlyDictionary<string, LotDef> Lots { get; }
    public IReadOnlyDictionary<string, ProductDef> Products { get; }
    /// <summary>The plot: chapters in order (plot.json).</summary>
    public IReadOnlyList<ChapterDef> Plot { get; }
    /// <summary>Things as parts and fasteners, by id (assemblies.json).</summary>
    public IReadOnlyDictionary<string, AssemblyDef> Assemblies { get; }
    /// <summary>Things you build that open the next part of the game, in the order they come (projects.json).</summary>
    public IReadOnlyList<ProjectDef> Projects { get; }
    /// <summary>Real routes against the crow's (travel.json, AP1): what every trip's metres are multiplied by.</summary>
    public TravelDef Travel { get; }
    /// <summary>Strange jobs (quests.json, QU1): side quests with weird stories, optional, in no particular order.</summary>
    public IReadOnlyList<QuestDef> Quests { get; }
    /// <summary>The street cables that land on your frame, in their order on it (cables.json, SB1).</summary>
    public IReadOnlyList<CableDef> Cables { get; }
    /// <summary>The credits, as a page of the phone book (directory.json, LK1): who made the game and who chipped in.</summary>
    public DirectoryDef Credits { get; }
    /// <summary>Each settlement's streets and road gates (places.json, RD1).</summary>
    public IReadOnlyList<PlaceDef> Places { get; }
    /// <summary>The dreams (dreams.json, DR1): one per act's first sleep, and one after the board is lit.</summary>
    public IReadOnlyList<DreamDef> Dreams { get; }
    /// <summary>Every dated thing the world sells or talks about, by id (catalogue.json, CAL1). Product boxes share their product's id.</summary>
    public IReadOnlyDictionary<string, CatalogueItemDef> Catalogue { get; }
    /// <summary>JOB1: install types, by id (installs.json).</summary>
    public IReadOnlyDictionary<string, InstallDef> Installs { get; }
    public PlaceDef? Place(string site) => Places.FirstOrDefault(p => p.Site == site);
    /// <summary>Every gate, resolved to a point and a facing: what <see cref="Planet.PlanetGen"/> builds its roads from.</summary>
    public IReadOnlyList<Planet.RoadGate> RoadGates =>
        Places.SelectMany(p => p.Gates.Select(g => (p, g, at: p.Resolve(g))))
            .Where(x => x.at is not null)
            .Select(x => new Planet.RoadGate(x.g.Road, x.p.Site, x.at!.Value.East, x.at.Value.South, x.at.Value.FaceEast, x.at.Value.FaceSouth)).ToList();
    private readonly Dictionary<string, (CableDef Cable, int Pair)> _pairs = new();
    /// <summary>A lot's cable and pair (1-based) on the frame, or null (across the water, or not a home).</summary>
    public (CableDef Cable, int Pair)? PairOf(string? lotId) => lotId is not null && _pairs.TryGetValue(lotId, out var p) ? p : null;
    public CableDef? Cable(string id) => Cables.FirstOrDefault(c => c.Id == id);

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        WriteIndented = true,
    };

    public ContentDb(IEnumerable<ActDef> acts, IEnumerable<AnnouncementDef> announcements,
        IEnumerable<AlmanacEntryDef> almanac, IEnumerable<WorkKindDef> work, IEnumerable<PremiseDef> premises,
        IEnumerable<LotDef>? lots = null, IEnumerable<ProductDef>? products = null, IEnumerable<ChapterDef>? plot = null, IEnumerable<AssemblyDef>? assemblies = null,
        IEnumerable<ProjectDef>? projects = null, TravelDef? travel = null, IEnumerable<QuestDef>? quests = null, IEnumerable<CableDef>? cables = null, DirectoryDef? directory = null, IEnumerable<PlaceDef>? places = null, IEnumerable<DreamDef>? dreams = null, IEnumerable<CatalogueItemDef>? catalogue = null, IEnumerable<InstallDef>? installs = null)
    {
        Catalogue = (catalogue ?? Array.Empty<CatalogueItemDef>()).ToDictionary(i => i.Id);
        Installs = (installs ?? Array.Empty<InstallDef>()).ToDictionary(i => i.Id);
        Dreams = (dreams ?? Array.Empty<DreamDef>()).ToList();
        Places = (places ?? Array.Empty<PlaceDef>()).ToList();
        Credits = directory ?? new DirectoryDef();
        Cables = (cables ?? Array.Empty<CableDef>()).ToList();
        foreach (var cab in Cables) for (int i = 0; i < cab.Lots.Count; i++) _pairs.TryAdd(cab.Lots[i], (cab, i + 1));
        Quests = (quests ?? Array.Empty<QuestDef>()).ToList();
        Travel = travel ?? new TravelDef();
        Projects = (projects ?? Array.Empty<ProjectDef>()).ToList();
        Acts = acts.OrderBy(a => a.Index).ToList();
        Announcements = announcements.ToDictionary(a => a.Id);
        Almanac = almanac.ToDictionary(a => a.Id);
        Work = work.ToDictionary(w => w.Id);
        Premises = premises.ToDictionary(p => p.Id);
        Lots = (lots ?? Array.Empty<LotDef>()).ToDictionary(l => l.Id);
        // a product fitted by an install type takes its steps (JOB1), unless it has its own
        Products = (products ?? Array.Empty<ProductDef>())
            .Select(p => p.Steps.Count == 0 && p.Install is { } i && Installs.TryGetValue(i, out var inst) ? p with { Steps = inst.Steps } : p).ToDictionary(p => p.Id);
        Plot = (plot ?? Array.Empty<ChapterDef>()).ToList();
        Assemblies = (assemblies ?? Array.Empty<AssemblyDef>()).ToDictionary(a => a.Id);
        var errors = Validate();
        if (errors.Count > 0) throw new InvalidDataException("Content invalid:\n" + string.Join("\n", errors));
    }

    /// <summary>Build from file name → JSON text. Expected names: acts, announcements, almanac, work, premises (.json).</summary>
    public static ContentDb FromJson(IReadOnlyDictionary<string, string> files)
    {
        List<T> Load<T>(string name) =>
            files.TryGetValue(name + ".json", out var text)
                ? JsonSerializer.Deserialize<List<T>>(text, Json) ?? new()
                : throw new InvalidDataException($"Missing content file {name}.json");

        // travel.json is one object, not a list; missing (or an empty list, as in the content tests) means no measured factors yet
        var travel = files.TryGetValue("travel.json", out var tj) && tj.TrimStart().StartsWith('{') ? JsonSerializer.Deserialize<TravelDef>(tj, Json) : null;
        return new ContentDb(Load<ActDef>("acts"), Load<AnnouncementDef>("announcements"),
            Load<AlmanacEntryDef>("almanac"), Load<WorkKindDef>("work"), Load<PremiseDef>("premises"), Load<LotDef>("lots"), Load<ProductDef>("products"), Load<ChapterDef>("plot"), Load<AssemblyDef>("assemblies"), Load<ProjectDef>("projects"), travel, Load<QuestDef>("quests"),
            files.TryGetValue("cables.json", out var cj) ? JsonSerializer.Deserialize<List<CableDef>>(cj, Json) : null,
            files.TryGetValue("directory.json", out var dj) && !dj.TrimStart().StartsWith('[') ? JsonSerializer.Deserialize<DirectoryDef>(dj, Json) : null,
            files.TryGetValue("places.json", out var pj) ? JsonSerializer.Deserialize<List<PlaceDef>>(pj, Json) : null,
            files.TryGetValue("dreams.json", out var drj) ? JsonSerializer.Deserialize<List<DreamDef>>(drj, Json) : null,
            files.TryGetValue("catalogue.json", out var caj) ? JsonSerializer.Deserialize<List<CatalogueItemDef>>(caj, Json) : null,
            files.TryGetValue("installs.json", out var ij) ? JsonSerializer.Deserialize<List<InstallDef>>(ij, Json) : null);
    }

    public static readonly string[] FileNames = { "acts.json", "announcements.json", "almanac.json", "work.json", "premises.json", "lots.json", "products.json", "plot.json", "assemblies.json", "projects.json", "travel.json", "quests.json", "cables.json", "directory.json", "places.json", "dreams.json", "catalogue.json", "installs.json" };

    public ProjectDef? Project(string id) => Projects.FirstOrDefault(p => p.Id == id);
    public QuestDef? Quest(string id) => Quests.FirstOrDefault(q => q.Id == id);

    public ActDef ActAt(int index) => Acts[Math.Clamp(index, 0, Acts.Count - 1)];

    /// <summary>Referential integrity. Broken content should fail loudly at load, never mid-game.</summary>
    public List<string> Validate()
    {
        var e = new List<string>();
        foreach (var i in Installs.Values)
        {
            if (i.Steps.Count == 0) e.Add($"install {i.Id}: no steps");
            if (i.Arrives is < 1983 or > 2035) e.Add($"install {i.Id}: arrives {i.Arrives}");
        }
        // the catalogue (CAL1): a real year, a shop and a price for what's sold, every product's box sold somewhere
        foreach (var i in Catalogue.Values)
        {
            if (i.Arrives is < 1983 or > 2035) e.Add($"catalogue {i.Id}: arrives {i.Arrives}");
            if (i.Goes != 0 && i.Goes <= i.Arrives) e.Add($"catalogue {i.Id}: goes {i.Goes}, before it arrives");
            if (i.Store is not null && i.Price <= 0) e.Add($"catalogue {i.Id}: sold with no price");
            if (i.Store is Store.Sols or Store.Yard && i.Stock <= 0) e.Add($"catalogue {i.Id}: a shelf of no boxes");
            if (i.Store is Store.Post && i.LeadDays <= 0) e.Add($"catalogue {i.Id}: by post in {i.LeadDays} days");
            if (i.Town && i.Store != Store.Sols) e.Add($"catalogue {i.Id}: the town buys only from Sol's");
            if (Products.ContainsKey(i.Id) && (i.Store is null || i.Town)) e.Add($"catalogue {i.Id}: a product's box nobody sells you");
            if (string.IsNullOrWhiteSpace(i.Spec)) e.Add($"catalogue {i.Id}: nothing printed on the box");
        }
        if (Catalogue.Count > 0)
            foreach (var p in Products.Values) if (!Catalogue.ContainsKey(p.Id)) e.Add($"product {p.Id}: no box in catalogue.json");
        // dreams (DR1): a real act or project to come after, real projects to show, one dream per moment, words for the morning
        foreach (var d in Dreams)
        {
            if (!Acts.Any(a => a.Id == d.When) && Project(d.When) is null) e.Add($"dream {d.Id}: when '{d.When}' is no act or project");
            if (Dreams.Count(o => o.When == d.When) > 1) e.Add($"dream {d.Id}: another dream plays then too");
            if (Dreams.Count(o => o.Id == d.Id) > 1) e.Add($"dream {d.Id}: duplicate id");
            foreach (var p in d.Built.Concat(d.Ghost)) if (Project(p) is null) e.Add($"dream {d.Id}: unknown project '{p}'");
            if (d.Card is { } card && Project(card) is null) e.Add($"dream {d.Id}: card '{card}' is no project");
            if (string.IsNullOrWhiteSpace(d.Morning)) e.Add($"dream {d.Id}: no morning line");
            if (d.Hour is < 0 or >= 24) e.Add($"dream {d.Id}: hour {d.Hour}");
        }
        // places (RD1): one per site, street names unique in a place, every gate a real street end or a point with a facing
        foreach (var pl in Places)
        {
            if (Places.Count(o => o.Site == pl.Site) > 1) e.Add($"places: {pl.Site} twice");
            foreach (var st in pl.Streets)
            {
                if (pl.Streets.Count(o => o.Name == st.Name) > 1) e.Add($"places {pl.Site}: street '{st.Name}' twice");
                if (st.From >= st.To) e.Add($"places {pl.Site}: street '{st.Name}' runs backwards");
            }
            foreach (var g in pl.Gates)
            {
                if (pl.Resolve(g) is null) e.Add($"places {pl.Site}: the gate for {g.Road} is no street end (east/west, north/south) or point with a facing");
                if (pl.Gates.Count(o => o.Road == g.Road) > 1) e.Add($"places {pl.Site}: two gates for {g.Road}");
            }
        }
        if (Travel.WalkFactor < 1 || Travel.DriveFactor < 1) e.Add($"travel: a route can't be shorter than the crow flies (walk {Travel.WalkFactor}, drive {Travel.DriveFactor})");
        if (Travel.ParkMinutes < 0) e.Add($"travel: parkMinutes {Travel.ParkMinutes} is negative");
        foreach (var a in Assemblies.Values)
        {
            if (a.Parts.Count == 0) e.Add($"assembly {a.Id}: no parts");
            if (a.Mode == "repair" && !a.Parts.Any(p => p.CanFail)) e.Add($"assembly {a.Id}: a repair needs a part that can fail");
            if (a.Mode is not ("repair" or "install")) e.Add($"assembly {a.Id}: unknown mode '{a.Mode}'");
            foreach (var n in a.Needs) if (!Enum.TryParse<Town.Tools>(n, true, out _)) e.Add($"assembly {a.Id}: unknown kit '{n}'");
        }
        // the plot is one line: ids unique, first-hour steps never go backwards, every chapter but the last can finish
        for (int i = 0; i < Plot.Count; i++)
        {
            if (Plot.Take(i).Any(p => p.Id == Plot[i].Id)) e.Add($"plot {Plot[i].Id}: duplicate id");
            if (i > 0 && Plot[i].Step < Plot[i - 1].Step) e.Add($"plot {Plot[i].Id}: step goes backwards");
            if (i < Plot.Count - 1 && Plot[i].DoneWhen.Count == 0) e.Add($"plot {Plot[i].Id}: only the last chapter may have no end");
        }
        for (int i = 0; i < Acts.Count; i++)
        {
            if (Acts[i].Index != i) e.Add($"act {Acts[i].Id}: index {Acts[i].Index} should be {i}");
            if (Acts[i].GateAnnouncement is { } g && !Announcements.ContainsKey(g))
                e.Add($"act {Acts[i].Id}: unknown gate announcement '{g}'");
            foreach (var cond in Acts[i].ExitMilestone) CheckBuilt(cond, $"act {Acts[i].Id}");
        }
        foreach (var ch in Plot) foreach (var cond in ch.DoneWhen) CheckBuilt(cond, $"plot {ch.Id}");
        foreach (var a in Announcements.Values)
            try { Core.GameDate.Parse(a.Date); } catch { e.Add($"announcement {a.Id}: bad date '{a.Date}'"); }
        foreach (var entry in Almanac.Values)
        {
            if (!Announcements.ContainsKey(entry.Announcement)) e.Add($"almanac {entry.Id}: unknown announcement '{entry.Announcement}'");
            foreach (var r in entry.Requires)
                if (!Almanac.ContainsKey(r)) e.Add($"almanac {entry.Id}: unknown requirement '{r}'");
        }
        foreach (var w in Work.Values)
        {
            if (w.Stages.Count == 0) e.Add($"work {w.Id}: no stages");
            foreach (var s in w.Stages)
                if (s.RequiresEntry is { } r && !Almanac.ContainsKey(r)) e.Add($"work {w.Id}: unknown entry '{r}'");
        }
        foreach (var p in Products.Values)
        {
            if (p.Steps.Count == 0) e.Add($"product {p.Id}: no steps");
            if (p.Install is { } inst && !Installs.ContainsKey(inst)) e.Add($"product {p.Id}: unknown install type '{inst}'");
            if (p.Install is { } ins && Installs.TryGetValue(ins, out var idef) && Catalogue.TryGetValue(p.Id, out var pbox) && pbox.Arrives < idef.Arrives)
                e.Add($"product {p.Id}: its box arrives in {pbox.Arrives}, before anyone fits a {idef.Name} ({idef.Arrives})");
            if (p.RequiresEntry is { } r && !Almanac.ContainsKey(r)) e.Add($"product {p.Id}: unknown entry '{r}'");
            if (p.Cost > p.Price && p.PriceFalls is null) e.Add($"product {p.Id}: costs more than it sells for");
            if (p.PriceFalls is { } f && (f.Floor > p.Price || f.Floor > p.Cost || f.EveryDays <= 0 || f.Permille is <= 0 or >= 1000)) e.Add($"product {p.Id}: its price falls to more than it sells for, or never falls");
            if (p.RequiresProject is { } rp && Project(rp) is null) e.Add($"product {p.Id}: unknown project '{rp}'");
            if (p.Generation > 0 && p.Wave is null) e.Add($"product {p.Id}: a step on the modem ladder needs a wave");
            if (p.Generation > 0 && Products.Values.Count(x => x.Generation == p.Generation) > 1) e.Add($"product {p.Id}: two products on step {p.Generation} of the modem ladder");
        }
        foreach (var l in Lots.Values)
        {
            if (l.Premise is { } pr && !Premises.ContainsKey(pr)) e.Add($"lot {l.Id}: unknown premise '{pr}'");
            if (l.NeedsProject is { } np && Project(np) is null) e.Add($"lot {l.Id}: unknown project '{np}'");
            foreach (var r in l.Rings ?? Array.Empty<string>())
                if (!Lots.TryGetValue(r, out var rl) || rl.Site != l.Site || !Town.Ties.Rings(rl)) e.Add($"lot {l.Id}: rings '{r}', which isn't a home, shop or business on its site");
        }
        // the frame's cables (SB1): every home on this side of the water sits on exactly one pair, with spares left over
        var onCable = new HashSet<string>();
        foreach (var cab in Cables)
        {
            if (Cables.Count(o => o.Id == cab.Id || o.Code == cab.Code) > 1) e.Add($"cable {cab.Id}: id or code '{cab.Code}' used twice");
            if (cab.Project is { } cp && Project(cp) is null) e.Add($"cable {cab.Id}: unknown project '{cp}'");
            if (cab.PillarPairs < 0 || cab.PillarPairs > cab.Pairs) e.Add($"cable {cab.Id}: pillarPairs {cab.PillarPairs} out of range 0..{cab.Pairs}");
            if (cab.AugmentProject is { } ap && Project(ap) is null) e.Add($"cable {cab.Id}: unknown augmentProject '{ap}'");
            if (cab.Pairs < cab.Lots.Count + 2) e.Add($"cable {cab.Id}: {cab.Lots.Count} lots need {cab.Lots.Count + 2} pairs (two spare), it has {cab.Pairs}");
            foreach (var l in cab.Lots)
            {
                if (!Lots.ContainsKey(l)) e.Add($"cable {cab.Id}: unknown lot '{l}'");
                if (!onCable.Add(l)) e.Add($"cable {cab.Id}: lot '{l}' is on two pairs");
            }
        }
        if (Cables.Count > 0)
            foreach (var l in Lots.Values)
                if (l.Kind is LotKind.House or LotKind.Shop or LotKind.Farm && !Net.SwitchRules.OverTheWater.Contains(l.Site) && !onCable.Contains(l.Id))
                    e.Add($"lot {l.Id}: on no cable (cables.json)");
        // the biggest switchboard (four panels in town, one more per village project) must stop short of the spare ports' fixed numbers
        int biggest = 8 * (Net.SwitchRules.BaseStage + 1 + Projects.Sum(p => p.Reward.Panels));
        if (biggest > Net.SwitchRules.SpareBase) e.Add($"projects: their panels make a board of {biggest}, past the spare ports at {Net.SwitchRules.SpareBase}");
        // EA2b: project parts are bought at the Yard, so there has to be one (and only one)
        int yards = Lots.Values.Count(l => l.Kind == LotKind.Yard);
        if (yards > 1) e.Add($"lots: {yards} yards; parts are bought at one");
        if (yards == 0 && Lots.Count > 0 && Projects.Any(p => p.Parts != PartsBy.None)) e.Add("lots: no yard, but projects have parts to buy");
        // projects: unique, every requirement exists and comes earlier in the file, kit names are real, something to do
        for (int i = 0; i < Projects.Count; i++)
        {
            var p = Projects[i];
            if (Projects.Take(i).Any(x => x.Id == p.Id)) e.Add($"project {p.Id}: duplicate id");
            if (p.Steps.Count == 0) e.Add($"project {p.Id}: no steps");
            if (p.Route.Any(r => r.Count != 2)) e.Add($"project {p.Id}: each route point is [east, south]");
            foreach (var r in p.RequiresProjects)
                if (!Projects.Take(i).Any(x => x.Id == r)) e.Add($"project {p.Id}: requires '{r}', which must be an earlier project");
            if (p.RequiresEntry is { } re && !Almanac.ContainsKey(re)) e.Add($"project {p.Id}: unknown entry '{re}'");
            if (p.Reward.Cancels is { } cx && Project(cx) is null) e.Add($"project {p.Id}: cancels unknown '{cx}'");
            // DP6: a town's upgrade names an earlier town, has the prefix (so it never counts for an act), and gates nothing
            if ((p.Upgrades is not null) != p.Id.StartsWith(Build.ProjectRules.UpgradePrefix, StringComparison.Ordinal))
                e.Add($"project {p.Id}: an upgrade has an id beginning '{Build.ProjectRules.UpgradePrefix}' and only an upgrade does");
            if (p.Upgrades is { } ut && !Projects.Take(i).Any(x => x.Id == ut && x.Reward.Region > 0)) e.Add($"project {p.Id}: upgrades '{ut}', which must be an earlier town project");
            if (p.Upgrades is not null && (Projects.Any(x => x.RequiresProjects.Contains(p.Id) || x.Requires.Any(r => r.Id == p.Id)) || Acts.Any(a => a.ExitMilestone.Any(m => m.Id == p.Id))))
                e.Add($"project {p.Id}: an upgrade gates nothing (no project or act may require it)");
            // NET1: a cable augmentation names a real cable, has the prefix (never counts for an act), and gates nothing
            if ((p.Augments is not null) != p.Id.StartsWith(Build.ProjectRules.AugmentPrefix, StringComparison.Ordinal))
                e.Add($"project {p.Id}: an augmentation has an id beginning '{Build.ProjectRules.AugmentPrefix}' and only an augmentation does");
            if (p.Augments is { } ac && Cable(ac) is null) e.Add($"project {p.Id}: augments unknown cable '{ac}'");
            if (p.Augments is not null && (Projects.Any(x => x.RequiresProjects.Contains(p.Id) || x.Requires.Any(r => r.Id == p.Id)) || Acts.Any(a => a.ExitMilestone.Any(m => m.Id == p.Id))))
                e.Add($"project {p.Id}: an augmentation gates nothing (no project or act may require it)");
            if (p.Act >= Acts.Count && Acts.Count > 0) e.Add($"project {p.Id}: act {p.Act} doesn't exist");
            foreach (var cond in p.Requires) CheckBuilt(cond, $"project {p.Id}");
            for (int k = 0; k < p.Steps.Count; k++)
            {
                var st = p.Steps[k];
                if (st.Clicks < 1 || st.Minutes < 1) e.Add($"project {p.Id}: step '{st.Verb}' needs clicks and minutes");
                foreach (var n in st.Needs) if (!Enum.TryParse<Town.Tools>(n, true, out _)) e.Add($"project {p.Id}: unknown kit '{n}'");
                // HO2: a step's kind is a real one; a wait waits (and only a wait does); a connection is always tested later
                if (!Enum.IsDefined(st.Kind)) e.Add($"project {p.Id}: step '{st.Verb}' has an unknown kind");
                if ((st.Kind == StepKind.Wait) != (st.WaitDays > 0)) e.Add($"project {p.Id}: step '{st.Verb}' must be a wait exactly when it has waitDays");
                if (st.Kind == StepKind.Connect && !p.Steps.Skip(k + 1).Any(x => x.Kind == StepKind.Test))
                    e.Add($"project {p.Id}: connect step '{st.Verb}' has no test after it to find a crossed pair");
            }
        }
        ValidatePlan(e);
        ValidateQuests(e);
        // LK1: the directory's lines are names, never blanks
        foreach (var (list, what) in new[] { (Credits.Makers, "makers"), (Credits.Supporters, "supporters") })
            foreach (var l in list)
                if (string.IsNullOrWhiteSpace(l.Name) || string.IsNullOrWhiteSpace(l.Line)) e.Add($"directory {what}: an entry with no name or no line ('{l.Name}')");
        return e;

        // a "built" condition names a real project
        void CheckBuilt(Condition cond, string where)
        {
            if (cond.Kind == ConditionKind.Built && (cond.Id is not { } id || Project(id) is null)) e.Add($"{where}: built condition names unknown project '{cond.Id}'");
        }
    }

    /// <summary>
    /// Strange jobs (QU1): ids unique; every cast names real lots and the same roles, with a giver; every role a part, a choice,
    /// a condition or a reward names is in the cast; places are real; steps are real kinds with real kit; a test's reading only on
    /// a test; a choice has two or three answers; an ending for every answer (or one for any); a keepsake and a field note.
    /// </summary>
    /// <summary>The line plan's hints (MAP1): rows and spots on the sheet, and every mark they name drawn somewhere.</summary>
    private void ValidatePlan(List<string> e)
    {
        bool OnSheet(double v) => v >= 0 && v <= 1;
        bool Mark(string id) => id == "frame" || Cable(id) is not null || Lots.ContainsKey(id) || Projects.Any(p => p.Id == id && p.Plan is { At.Count: 2 });
        foreach (var k in Cables)
        {
            if (k.Plan.Count != 3 || !k.Plan.All(OnSheet)) e.Add($"cable {k.Id}: plan is [from x, y, to x] on the sheet (0 to 1)");
            if (k.Via is { } v && !Mark(v)) e.Add($"cable {k.Id}: via '{v}' is no mark on the line plan");
        }
        foreach (var p in Projects)
        {
            if (p.Plan is not { } h) continue;
            if ((h.At.Count == 2) == (h.On is not null)) e.Add($"project {p.Id}: plan needs exactly one of at [x, y] or on");
            if (h.At.Count is not (0 or 2) || !h.At.All(OnSheet)) e.Add($"project {p.Id}: plan at is [x, y] on the sheet (0 to 1)");
            if (h.On is { } on && !Mark(on)) e.Add($"project {p.Id}: plan on '{on}' is no mark on the line plan");
            if (h.From is { } from && !Mark(from)) e.Add($"project {p.Id}: plan from '{from}' is no mark on the line plan");
        }
    }

    private void ValidateQuests(List<string> e)
    {
        for (int i = 0; i < Quests.Count; i++)
        {
            var q = Quests[i];
            string w = $"quest {q.Id}";
            if (Quests.Take(i).Any(x => x.Id == q.Id)) e.Add($"{w}: duplicate id");
            if (q.Act >= Acts.Count && Acts.Count > 0) e.Add($"{w}: act {q.Act} doesn't exist");
            if (q.Cast.Count == 0) { e.Add($"{w}: no cast"); continue; }
            var roles = q.Cast[0].Keys.ToHashSet();
            if (!roles.Contains("giver")) e.Add($"{w}: the cast has no giver");
            foreach (var cast in q.Cast)
            {
                if (!cast.Keys.ToHashSet().SetEquals(roles)) e.Add($"{w}: every cast must have the same roles");
                foreach (var (role, lot) in cast) if (!Lots.ContainsKey(lot)) e.Add($"{w}: {role} is unknown lot '{lot}'");
            }
            void Role(string? r, string what) { if (r is not null && !roles.Contains(r)) e.Add($"{w}: {what} names '{r}', who isn't in the cast"); }
            Role(q.Opens.Customer, "opens.customer");
            foreach (var r in q.Opens.NotYours) Role(r, "opens.notYours");
            foreach (var b in q.Opens.Built) if (Project(b) is null) e.Add($"{w}: opens on unknown project '{b}'");
            if (q.Fault is not null && q.Opens.Customer is null) e.Add($"{w}: a fault needs a customer to have it");
            if (q.Parts.Count == 0) e.Add($"{w}: no parts");
            var answers = new List<string>();
            foreach (var part in q.Parts)
            {
                string pw = $"{w} part {part.Id}";
                Role(part.At, $"{part.Id}.at"); Role(part.Person, $"{part.Id}.person");
                if (part.At is null && (part.Site is null || part.Site.Length == 0)) e.Add($"{pw}: needs a role to be at, or a site");
                if (part.Indoors && part.At is null) e.Add($"{pw}: indoors needs a house (at)");
                if (part.Route.Any(r => r.Count != 2)) e.Add($"{pw}: each route point is [east, south]");
                if (part.Steps.Count == 0) e.Add($"{pw}: no steps");
                foreach (var st in part.Steps)
                {
                    if (st.Clicks < 1 || st.Minutes < 1) e.Add($"{pw}: step '{st.Verb}' needs clicks and minutes");
                    if (!Enum.IsDefined(st.Kind)) e.Add($"{pw}: step '{st.Verb}' has an unknown kind");
                    foreach (var n in st.Needs) if (!Enum.TryParse<Town.Tools>(n, true, out _)) e.Add($"{pw}: unknown kit '{n}'");
                    if (st.Reads is not null && st.Kind != StepKind.Test) e.Add($"{pw}: only a test reads ('{st.Verb}')");
                    if ((st.Kind == StepKind.Wait) != (st.WaitDays > 0)) e.Add($"{pw}: step '{st.Verb}' must be a wait exactly when it has waitDays");
                    if (part.Indoors && st.Kind != StepKind.Fasten && st.Kind != StepKind.Test && st.Kind != StepKind.Connect && st.Kind != StepKind.Remove)
                        e.Add($"{pw}: on the rug a step is worked by hand (fasten, remove, connect, test), not '{st.Kind}'");
                }
                if (part.Choice is { } ch)
                {
                    Role(ch.Who, $"{part.Id}.choice.who");
                    if (ch.Options.Count != 2) e.Add($"{pw}: a choice has two answers (E and R)");
                    foreach (var o in ch.Options)
                    {
                        answers.Add(o.Id);
                        if (o.Cost < 0) e.Add($"{pw}: answer {o.Id} costs less than nothing");
                        foreach (var l in o.Lots) if (!Lots.ContainsKey(l)) e.Add($"{pw}: answer {o.Id} names unknown lot '{l}'");
                    }
                }
            }
            if (q.Endings.Count == 0) e.Add($"{w}: no ending");
            foreach (var end in q.Endings)
            {
                if (end.Choice is { } c && !answers.Contains(c)) e.Add($"{w}: an ending for '{c}', which no choice offers");
                foreach (var r in end.Reward.SignUp) Role(r, "reward.signUp");
            }
            foreach (var a in answers.Append(null))
                if (!q.Endings.Any(x => x.Choice is null || x.Choice == a) && (a is not null || answers.Count == 0)) e.Add($"{w}: no ending for '{a ?? "no choice"}'");
            if (q.Keepsake.Length == 0) e.Add($"{w}: no keepsake");
            if (q.FieldNote.Length == 0) e.Add($"{w}: no field note");
        }
    }
}
