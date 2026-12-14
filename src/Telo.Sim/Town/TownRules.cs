using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public enum KnockResult { NobodyHome, NotInterested, SignedUp, AlreadySigned, TooSoon, LastMile, NoSuchLot }

/// <summary>
/// Street-level work: knocking on doors, odd jobs for cash and goodwill, and fitting sockets in customers' houses.
/// This is the Act 0–1 game: everything is done in person, at a real door, on the planet.
/// </summary>
public static class TownRules
{
    public const long ModemPrice = 35;
    public const int RepairMinutes = 45;
    /// <summary>Fitting the main socket at the door, for a house that can't be walked into (a one-hold job: its minutes pass when done).</summary>
    public const int SocketMinutes = 30;
    public const Tools RepairNeeds = Tools.Toolbox;

    private static readonly Dictionary<string, int> Interest = new()
    {
        ["curious"] = 600, ["student"] = 500, ["family"] = 450, ["gamer"] = 550, ["small-business"] = 520,
        ["price-sensitive"] = 300, ["reliability-sensitive"] = 360, ["tech-inexperienced"] = 260,
    };

    private static readonly Dictionary<string, string> Rejection = new()
    {
        ["curious"] = "\"Fascinating. Come back when it does something.\"",
        ["student"] = "\"I can barely afford the phone I've got.\"",
        ["family"] = "\"We've a telephone already, thank you.\"",
        ["gamer"] = "\"Does it play games? No? Then no.\"",
        ["small-business"] = "\"Leave a leaflet. I'm with a customer.\"",
        ["price-sensitive"] = "\"How much? A month? Every month?\"",
        ["reliability-sensitive"] = "\"And when it breaks, who do I ring? You? On what?\"",
        ["tech-inexperienced"] = "\"Oh, I wouldn't know what to do with one of those.\"",
    };

    private static readonly (string Title, long Pay, int Hours, LotKind? Only)[] JobKinds =
    {
        ("Rewire a phone extension", 22, 1, null), ("Fix a crackling line", 18, 1, null), ("Tune the TV aerial", 15, 1, null),
        ("Fit an answering machine", 28, 1, null), ("Settle a party-line dispute", 12, 1, null), ("Mend a radio set", 20, 2, null),
        ("Repair the shop's telex machine", 45, 2, LotKind.Shop), ("Restring the line to the barn", 40, 3, LotKind.Farm),
    };

    public static Household HouseholdOf(GameState s, string lotId)
    {
        if (!s.Households.TryGetValue(lotId, out var h)) s.Households[lotId] = h = new Household();
        return h;
    }

    public static Customer? CustomerAt(GameState s, string lotId) => s.Customers.FirstOrDefault(c => c.LotId == lotId && c.Live);
    public static OddJob? JobAt(GameState s, string lotId) => s.Jobs.FirstOrDefault(j => j.LotId == lotId);

    // ---- selling -------------------------------------------------------------------------------
    public static KnockResult Knock(GameState s, ContentDb c, DetRng rng, string lotId)
    {
        if (!c.Lots.TryGetValue(lotId, out var lot)) return KnockResult.NoSuchLot;
        if (lot.Premise is not null) return KnockResult.LastMile;
        if (!Onboarding.CanKnock(s, c) || lot.Kind is LotKind.Depot or LotKind.Yard) return KnockResult.TooSoon;
        var h = HouseholdOf(s, lotId);
        if (h.Status == HouseholdStatus.Signed || s.NezLots.Contains(lotId)) return KnockResult.AlreadySigned;   // yours, or Nez's
        if (s.Day < h.RetryDay) return KnockResult.TooSoon;

        // nobody answers when nobody is in: people keep hours (see HomeRules). No dice.
        if (!HomeRules.IsHome(s, c, lot)) return KnockResult.NobodyHome;
        int happyNeighbours = s.Customers.Count(x => x.Live && x.Installed && x.Satisfaction >= 60);
        int chance = Interest.GetValueOrDefault(lot.Archetype, 400) + h.Goodwill + Math.Min(250, happyNeighbours * 50);
        if (!rng.ChancePermille(Math.Min(950, chance)))
        {
            h.Status = HouseholdStatus.Declined;
            h.RetryDay = s.Day + 14;
            s.Emit(EventKind.Info, $"{Telo.Sim.Town.PeopleRules.NameOf(lot)}: {Rejection.GetValueOrDefault(lot.Archetype, "\"Not today.\"")}", lotId);
            return KnockResult.NotInterested;
        }
        SignUp(s, lot);
        return KnockResult.SignedUp;
    }

    /// <summary>Sign a household up. <paramref name="via"/>: who told them about you (DP1, word of mouth along <see cref="Ties"/>).</summary>
    public static Customer SignUp(GameState s, LotDef lot, string? via = null)
    {
        HouseholdOf(s, lot.Id).Status = HouseholdStatus.Signed;
        var cust = new Customer
        {
            Id = s.NewId("cust"), Name = PeopleRules.NameOf(lot), Archetype = lot.Archetype, MonthlyFee = lot.Fee, JoinedDay = s.Day,
            Installed = false, SocketFitted = false, LotId = lot.Id,
        };
        s.Customers.Add(cust);
        s.Emit(EventKind.Info, $"{cust.Name} signs up for a line at ${lot.Fee}/month{(via is null ? "" : $" ({via} told them about you)")}. Next: do the install {PeopleRules.TheirPlace(lot)}.", lot.Id);
        return cust;
    }

    /// <summary>Lots that could still become customers by ordinary means.</summary>
    public static IEnumerable<LotDef> Prospects(GameState s, ContentDb c)
    {
        bool capped = Net.SwitchRules.AtHardCap(s, c);
        return c.Lots.Values
            .Where(l => l.Kind is LotKind.House or LotKind.Shop && l.Premise is null && Growth.IsReady(s, l) && s.LiveSubscribers >= l.OpensAt
                        && (l.NeedsProject is null || s.ProjectsDone.Contains(l.NeedsProject))
                        && (!capped || Net.SwitchRules.OverTheWater.Contains(l.Site))
                        && (!s.Households.TryGetValue(l.Id, out var h) || h.Status != HouseholdStatus.Signed)
                        && !s.NezLots.Contains(l.Id))
            .OrderBy(l => l.Id, StringComparer.Ordinal);
    }

    // ---- installing ------------------------------------------------------------------------------
    /// <summary>A modem off Sol's shelf (CAL1: while he has one; pass the content), or, in a bare test, from an endless one.</summary>
    public static bool BuyModem(GameState s, ContentDb? c = null)
    {
        if (c is not null && Stock.Item(c, Stock.ModemId) is not null)
        {
            if (!Stock.Buy(s, c, Stock.ModemId)) return false;
            s.Emit(EventKind.Money, $"Bought a modem for ${ModemPrice}. In stock: {s.Modems}.");
            return true;
        }
        if (s.Cash < ModemPrice) return false;
        s.Cash -= ModemPrice; s.Modems++;
        s.Emit(EventKind.Money, $"Bought a modem for ${ModemPrice}. In stock: {s.Modems}.");
        return true;
    }

    /// <summary>
    /// The socket and modem are in. Their pair arrives at your switchboard to be wired, or, across the water (EA3b, pass the
    /// content), at the ocean cable's beach end, where it goes live as the job is signed off.
    /// </summary>
    public static bool FitSocket(GameState s, string customerId, ContentDb? c = null)
    {
        var cust = s.Customers.FirstOrDefault(x => x.Id == customerId);
        if (cust is null || cust.SocketFitted || s.Modems <= 0) return false;
        if (c is not null && !Net.CapacityRules.CanConnect(s, c, cust)) return false;
        if (c is not null) Net.CapacityRules.RecordAssignment(s, c, cust);
        s.Modems--; cust.SocketFitted = true;
        s.Installs.Remove(cust.Id);
        if (c is not null && Net.SwitchRules.OffBoard(c, cust)) { Net.SwitchRules.AutoWire(s, c, cust, sloppy: false); return true; }
        Net.SwitchRules.Seat(s, cust, c);   // their pair arrives at a terminal on your switchboard (if there is room)
        s.Emit(EventKind.Work, $"Socket and modem fitted at {PeopleRules.WhereAt(c, cust)}. Now wire their pair at the switchboard.", cust.Id);
        return true;
    }

    // ---- fault repair (manual: drive out and fix it with your hands) ----------------------------
    public static Fault? FaultAt(GameState s, string lotId) =>
        CustomerAt(s, lotId) is { } c ? s.Faults.FirstOrDefault(f => f.CustomerId == c.Id) : null;

    /// <summary>Fix a surfaced fault at the customer's house. Needs the toolbox with you.</summary>
    public static bool Repair(GameState s, string faultId, Tools onSite)
    {
        var fault = s.Faults.FirstOrDefault(f => f.Id == faultId);
        if (fault is null || (onSite & RepairNeeds) != RepairNeeds) return false;
        s.Faults.Remove(fault);
        s.FaultsFixed++;
        if (s.Customers.FirstOrDefault(c => c.Id == fault.CustomerId) is { } cust) cust.Satisfaction = Math.Min(100, cust.Satisfaction + 10);
        return true;
    }

    // ---- odd jobs --------------------------------------------------------------------------------
    /// <summary>
    /// Towns a long drive away (EA3a). They have their own handymen and their own high street: you are their phone company, so no
    /// odd jobs and no catalogue orders from there (<see cref="OrderRules.Offer"/>), only lines, installs and faults.
    /// </summary>
    public static readonly IReadOnlySet<string> FarTowns = new HashSet<string> { "millbrook", "farland" };

    public static OddJob? OfferJob(GameState s, ContentDb c, DetRng rng)
    {
        if (SolTakesRepairs(s)) return null;   // OJ1: they take it to Sol's counter now
        var free = c.Lots.Values.Where(l => l.Kind is not (LotKind.Depot or LotKind.Yard) && Growth.IsReady(s, l) && !FarTowns.Contains(l.Site) && JobAt(s, l.Id) is null && (l.Kind != LotKind.Farm || Onboarding.RoadOpen(s, c))).OrderBy(l => l.Id, StringComparer.Ordinal).ToList();
        if (free.Count == 0) return null;
        var lot = free[rng.Next(free.Count)];
        var kinds = JobKinds.Where(k => k.Only is null || k.Only == lot.Kind).ToList();
        var kind = kinds[rng.Next(kinds.Count)];
        long pay = kind.Pay + rng.Next(9);
        if (lot.Kind == LotKind.Farm) pay = pay * 2; // worth the drive
        var job = new OddJob { Id = s.NewId("job"), LotId = lot.Id, Title = kind.Title, Pay = pay, Hours = kind.Hours, ExpiresDay = s.Day + 4 };
        s.Jobs.Add(job);
        return job;
    }

    /// <param name="bodged">It was thumped, not fixed. They pay now and think less of you later.</param>
    public static OddJob? CompleteJob(GameState s, ContentDb c, string jobId, bool bodged = false)
    {
        var job = s.Jobs.FirstOrDefault(j => j.Id == jobId);
        if (job is null) return null;
        s.Jobs.Remove(job);
        s.Cash += job.Pay; s.JobsDone++;
        var home = HouseholdOf(s, job.LotId);
        home.Goodwill = bodged ? Math.Max(-300, home.Goodwill - 150) : Math.Min(300, home.Goodwill + 150);
        string who = c.Lots.TryGetValue(job.LotId, out var lot) ? Telo.Sim.Town.PeopleRules.NameOf(lot) : "the customer";
        s.Emit(EventKind.Money, bodged ? $"{job.Title}: \"done\". {who} pays ${job.Pay}. It rattles." : $"{job.Title}: done. {who} pays ${job.Pay} and puts the kettle on.", job.LotId);
        return job;
    }

    // ---- Sol's counter (OJ1) -----------------------------------------------------------------------
    /// <summary>The act from which Sol takes the town's repairs in at his counter: you have a phone company to run.</summary>
    public const int SolFromAct = 3;
    /// <summary>What a fault Sol caused says it came from.</summary>
    public const string SolSource = "Sol's repair";
    /// <summary>How often one of Sol's repairs comes back as a fault on your line, a day in a thousand: about once a fortnight.</summary>
    public const int SolComebackPermille = 70;

    /// <summary>From Act 3 nobody rings you with an odd job: the town takes its kettles and aerials to Sol (OJ1, DEPTH.md §5).</summary>
    public static bool SolTakesRepairs(GameState s) => s.ActIndex >= SolFromAct;

    private static readonly string[] SolBodges =
    {
        "Sol rewired their extension and now it rings twice for every call",
        "Sol fitted their answering machine across the line and it hums",
        "Sol mended their radio with a fuse from the phone socket",
        "Sol moved their phone to the landing and nicked the wire under the carpet",
        "Sol tuned their aerial and the line crackles whenever the telly's on",
    };

    /// <summary>
    /// The day Sol takes over: odd jobs still on offer go to his counter, except one already on someone's rug
    /// (<paramref name="onBench"/>), which you finish. Returns how many went.
    /// </summary>
    public static int HandOver(GameState s, ContentDb c, IEnumerable<string> onBench)
    {
        if (!SolTakesRepairs(s) || s.Jobs.Count == 0) return 0;
        var keep = onBench.ToHashSet();
        int n = s.Jobs.RemoveAll(j => !keep.Contains(j.Id));
        if (n > 0) s.Emit(EventKind.Info, $"Sol's taking the town's repairs in at his counter now: {n} odd job{(n == 1 ? "" : "s")} went to him. You've a phone company to run.");
        return n;
    }

    /// <summary>
    /// The new problem OJ1 brings: about once a fortnight one of Sol's repairs comes back as a fault on one of your lines in the
    /// places he serves. Seeded by the day, so it draws nothing from the game's dice. They blame you a little.
    /// </summary>
    public static Fault? SolComeback(GameState s, ContentDb c)
    {
        if (!SolTakesRepairs(s) || c.Lots.Count == 0) return null;
        var rng = new DetRng(DetRng.Derive(s.Seed, $"sol:{s.Day}"));
        if (!rng.ChancePermille(SolComebackPermille)) return null;
        var who = s.Customers.Where(x => x.Live && x.Installed && x.LotId is { } l && c.Lots.TryGetValue(l, out var lot) && !FarTowns.Contains(lot.Site)
                                         && lot.Kind is not (LotKind.Depot or LotKind.Yard) && s.Faults.All(f => f.CustomerId != x.Id)).OrderBy(x => x.Id, StringComparer.Ordinal).ToList();
        if (who.Count == 0) return null;
        var cust = who[rng.Next(who.Count)];
        string text = SolBodges[rng.Next(SolBodges.Length)];
        cust.Satisfaction = Math.Max(0, cust.Satisfaction - 5);
        var fault = new Fault { Id = s.NewId("fault"), CustomerId = cust.Id, Text = text, Source = SolSource, OpenedDay = s.Day };
        s.Faults.Add(fault);
        s.Emit(EventKind.Defect, $"Fault on {PeopleRules.Whose(c, cust)} line — {text}. \"Sol says it's the phone company.\"", cust.LotId);
        return fault;
    }

    public static void Tick(GameState s, ContentDb c, DetRng rng)
    {
        foreach (var j in s.Jobs.Where(j => j.ExpiresDay < s.Day).ToList())
        {
            s.Jobs.Remove(j);
            if (c.Lots.TryGetValue(j.LotId, out var lot)) s.Emit(EventKind.Info, $"{Telo.Sim.Town.PeopleRules.NameOf(lot)} got someone else in for \"{j.Title}\".", j.LotId);
        }
        if (c.Lots.Count > 0 && s.Jobs.Count < Onboarding.JobLimit(s, c) && !SolTakesRepairs(s) && rng.ChancePermille(600)) OfferJob(s, c, rng);
        SolComeback(s, c);
    }
}
