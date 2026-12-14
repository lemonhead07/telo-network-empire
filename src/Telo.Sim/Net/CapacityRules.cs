using Telo.Sim.Act;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Net;

/// <summary>Exchange port banks by kind (NET1, THE_CALENDAR.md §7).</summary>
public enum PortKind { Line, ModemBank, Isdn, Dslam }

/// <summary>Static specification of one exchange port bank.</summary>
public sealed record PortSpec(PortKind Kind, string Name, string CardName, string ModelId, long CardPrice, int PortsPerCard, int BasePorts, int MaxPorts, long MonthlyUpkeep);

/// <summary>
/// Pairs and ports (NET1, D79, <c>docs/THE_CALENDAR.md</c> §§6-7).
/// <para>
/// Street cables and pillars carry a finite number of working copper pairs (<see cref="CableDef.PillarPairs"/>). Once a pillar is
/// full, no new customer on that cable can be connected until you either:
///  • fit a <b>pair gain unit</b> (cheap, right now, +4 working circuits, but caps fast modems and broadband on those lines), or
///  • build the cable's <b>augmentation project</b> (dear, pulls a fresh multi-pair cable to open all pairs in clean copper).
/// If you used pair gain earlier, once the cable is augmented you can <b>cut over</b> those lines onto clean copper and remove the unit.
/// </para>
/// <para>
/// In the exchange, ports are tracked by kind (<see cref="PortKind"/>): Board lines in (<see cref="BoardRules"/>), modem bank
/// ports, ISDN cards, and DSLAM broadband ports. When a bank fills up, buy and slot another card into the exchange rack.
/// </para>
/// </summary>
public static class CapacityRules
{
    // ---- cable / pillar pair capacity ------------------------------------------------------------
    public const long PairGainPrice = 85;
    public const int PairGainSlots = 4;
    public const int PairGainMinutes = 25;
    public const int CutOverMinutes = 35;
    public const Tools PairGainNeeds = Tools.Toolbox;
    public const Tools CutOverNeeds = Tools.Toolbox;

    /// <summary>Copper pairs wired through the pillar before augmentation (defaults to the full cable when unset).</summary>
    public static int BasePairs(CableDef k) => k.PillarPairs > 0 ? k.PillarPairs : k.Pairs;

    /// <summary>True once the cable's optional augmentation project has been built.</summary>
    public static bool IsAugmented(GameState s, CableDef k) =>
        k.AugmentProject is { } aug && s.ProjectsDone.Contains(aug);

    /// <summary>Clean copper pairs available on the pillar right now.</summary>
    public static int CopperPairs(GameState s, CableDef k) => IsAugmented(s, k) ? k.Pairs : BasePairs(k);

    /// <summary>Working circuits this pillar can currently serve (clean copper + built-in pair gain + fitted pair gain units).</summary>
    public static int PairCapacity(GameState s, CableDef k) =>
        IsAugmented(s, k) ? k.Pairs : Math.Min(k.Pairs, BasePairs(k) + k.PairGain + s.PairGainUnits.GetValueOrDefault(k.Id) * PairGainSlots);

    /// <summary>Live subscribers on this cable currently occupying a pair (socket fitted, seated, or live).</summary>
    public static int UsedPairs(GameState s, ContentDb c, CableDef k) =>
        s.Customers.Count(x => x.Live && (x.Installed || x.SocketFitted || SwitchRules.Pos(s, x.Id) is not null)
                               && c.PairOf(x.LotId) is { } at && at.Cable.Id == k.Id);

    /// <summary>True when every working pair on this cable's pillar is taken.</summary>
    public static bool IsFull(GameState s, ContentDb c, CableDef k) => UsedPairs(s, c, k) >= PairCapacity(s, k);

    /// <summary>True when this customer already holds a pair on their cable, has no mainland cable, or their cable's pillar has room.</summary>
    public static bool CanConnect(GameState s, ContentDb c, Customer cust)
    {
        if (SwitchRules.OffBoard(c, cust)) return true;
        if (c.PairOf(cust.LotId) is not { } at) return true;
        if (cust.Installed || cust.SocketFitted || SwitchRules.Pos(s, cust.Id) is not null) return true;
        return !IsFull(s, c, at.Cable);
    }

    /// <summary>Plain-English reason a customer cannot be connected yet because their pillar is full, or null when clear.</summary>
    public static string? PillarBlocked(GameState s, ContentDb c, Customer cust)
    {
        if (CanConnect(s, c, cust) || c.PairOf(cust.LotId) is not { } at) return null;
        var k = at.Cable;
        int cap = PairCapacity(s, k);
        return $"the {k.Name} pillar is full ({cap}/{cap} pairs): fit a pair gain unit (${PairGainPrice}) or augment the cable";
    }

    /// <summary>Record whether a newly connected customer had to ride on a pair gain unit (past clean copper pairs).</summary>
    public static void RecordAssignment(GameState s, ContentDb c, Customer cust)
    {
        if (c.PairOf(cust.LotId) is not { } at) return;
        var k = at.Cable;
        if (IsAugmented(s, k) && s.CutOver.Contains(k.Id)) { s.PairGainCustomers.Remove(cust.Id); return; }
        // If clean copper slots are already filled by other live customers on this cable, this line rides the pair gain unit.
        int others = s.Customers.Count(x => x.Id != cust.Id && x.Live && (x.Installed || x.SocketFitted || SwitchRules.Pos(s, x.Id) is not null)
                                            && c.PairOf(x.LotId) is { } o && o.Cable.Id == k.Id);
        if (others >= CopperPairs(s, k)) s.PairGainCustomers.Add(cust.Id);
    }

    /// <summary>
    /// True when this customer's line runs through a pair gain unit (caps fast modems and broadband):
    /// either built-in (<see cref="CableDef.PairGain"/>, FIT1) or fitted when the pillar filled up (NET1),
    /// until the cable is augmented and cut over onto clean copper.
    /// </summary>
    public static bool IsOnPairGain(GameState s, ContentDb c, CableDef k, Customer cust)
    {
        if (s.CutOver.Contains(k.Id)) return false;
        if (s.PairGainCustomers.Contains(cust.Id)) return true;
        if (cust.LotId is null) return false;
        bool moved = s.Switch.PairMoves.ContainsKey(cust.Id);
        int idx = k.Lots.IndexOf(cust.LotId);
        return !moved && k.PairGain > 0 && idx >= 0 && idx >= k.Lots.Count - k.PairGain;
    }

    /// <summary>True if a pair gain unit can be fitted on this cable right now (not yet augmented, still room below full cable pairs).</summary>
    public static bool CanFitPairGain(GameState s, ContentDb c, CableDef k) =>
        SwitchRules.Arrived(s, k) && !IsAugmented(s, k) && PairCapacity(s, k) < k.Pairs && s.Cash >= PairGainPrice;

    /// <summary>Where the player stands to fit a pair gain unit or cut over this cable: its pillar/pole site, or the room.</summary>
    public static string PillarPlace(CableDef k) => k.Project is { } pid ? Places.Project(pid) : Places.Room;

    /// <summary>Fit a pair gain unit on the pillar: cheap ($85), +4 circuits now, caps modems on the extra lines.</summary>
    public static bool FitPairGain(GameState s, ContentDb c, CableDef k, Tools onSite)
    {
        if (!CanFitPairGain(s, c, k) || (onSite & PairGainNeeds) != PairGainNeeds) return false;
        s.Cash -= PairGainPrice;
        s.PairGainUnits[k.Id] = s.PairGainUnits.GetValueOrDefault(k.Id) + 1;
        s.CutOver.Remove(k.Id);
        SwitchRules.SeatWaiting(s, c);
        s.Emit(EventKind.Work, $"Fitted a pair gain unit on the {k.Name} pillar (${PairGainPrice}): {PairCapacity(s, k)} working pairs now. Fast modems on the shared pairs will run slow.", k.Project);
        return true;
    }

    /// <summary>True when the cable has been augmented with new copper and still has pair-gained lines waiting to be cut over.</summary>
    public static bool NeedsCutOver(GameState s, ContentDb c, CableDef k) =>
        IsAugmented(s, k) && !s.CutOver.Contains(k.Id)
        && (s.PairGainUnits.GetValueOrDefault(k.Id) > 0 || k.PairGain > 0 || s.Customers.Any(x => x.Live && c.PairOf(x.LotId)?.Cable.Id == k.Id && IsOnPairGain(s, c, k, x)));

    /// <summary>Cut every pair-gained customer on this cable over onto fresh copper pairs and remove the pair gain unit.</summary>
    public static bool CutOverCable(GameState s, ContentDb c, CableDef k, Tools onSite)
    {
        if (!NeedsCutOver(s, c, k) || (onSite & CutOverNeeds) != CutOverNeeds) return false;
        s.CutOver.Add(k.Id);
        s.PairGainUnits.Remove(k.Id);
        foreach (var cust in s.Customers.Where(x => c.PairOf(x.LotId)?.Cable.Id == k.Id))
            s.PairGainCustomers.Remove(cust.Id);
        SwitchRules.SeatWaiting(s, c);
        s.Emit(EventKind.Milestone, $"Cut over {k.Name} onto the new copper pairs and took the pair gain unit down. Every line on the street runs clean copper now.", k.Project);
        return true;
    }

    /// <summary>The optional augmentation project for a cable, if one exists.</summary>
    public static ProjectDef? AugmentProject(ContentDb c, CableDef k) =>
        k.AugmentProject is { } id ? c.Project(id) : null;

    /// <summary>A full cable that currently has a signed customer waiting for a pair.</summary>
    public static CableDef? BlockedCable(GameState s, ContentDb c) =>
        c.Cables.FirstOrDefault(k => SwitchRules.Arrived(s, k) && IsFull(s, c, k)
            && s.Customers.Any(x => x.Live && !x.Installed && !x.SocketFitted && c.PairOf(x.LotId)?.Cable.Id == k.Id));

    /// <summary>An augmented cable whose pair-gained lines are waiting to be cut over.</summary>
    public static CableDef? PendingCutOver(GameState s, ContentDb c) =>
        c.Cables.FirstOrDefault(k => NeedsCutOver(s, c, k));

    /// <summary>
    /// An unaugmented cable that has a customer on pair gain waiting on a broadband or ISDN order (which won't run right on pair gain).
    /// </summary>
    public static CableDef? WantsAugment(GameState s, ContentDb c) =>
        c.Cables.FirstOrDefault(k =>
            k.AugmentProject is { } augId && !IsAugmented(s, k) && c.Project(augId) is { } aug && ProjectRules.Available(s, c, aug)
            && s.Orders.Any(o => c.Products.TryGetValue(o.ProductId, out var p) && Stock.Box(c, p) is { } box && box.Fits.Contains("noPairGain")
                                 && s.Customers.FirstOrDefault(x => x.Id == o.CustomerId) is { Live: true } cust
                                 && c.PairOf(cust.LotId)?.Cable.Id == k.Id && IsOnPairGain(s, c, k, cust)));

    /// <summary>Whether the strategic choice on a full pillar leans toward augmenting now rather than fitting pair gain.</summary>
    public static bool ShouldAugmentNow(GameState s, ContentDb c, CableDef k)
    {
        if (AugmentProject(c, k) is not { } aug || !ProjectRules.Available(s, c, aug)) return false;
        if (ProjectRules.Started(s, aug.Id) || YardRules.Bought(s, aug.Id)) return true;
        if (!CanFitPairGain(s, c, k)) return true;
        // Fast-modem / broadband era or healthy cash buffer: pull real copper instead of a temporary pair gain unit.
        return s.ActIndex >= 3 || s.Cash >= aug.Cost + ProjectRules.Reserve(s, c, aug) + 350;
    }

    /// <summary>One short note for the line plan showing a cable's pair fill, pair gain, or augmentation state.</summary>
    public static string? CableNote(GameState s, ContentDb c, CableDef k)
    {
        if (k.PillarPairs <= 0 && k.PairGain <= 0 && k.AugmentProject is null) return null;
        int used = UsedPairs(s, c, k);
        int cap = PairCapacity(s, k);
        if (NeedsCutOver(s, c, k)) return $"{used}/{cap} pairs (cut over due)";
        if (IsAugmented(s, k)) return $"{used}/{cap} pairs (augmented)";
        if (used >= cap) return $"{used}/{cap} pairs — FULL";
        if (s.PairGainUnits.GetValueOrDefault(k.Id) > 0 || k.PairGain > 0) return $"{used}/{cap} pairs (pair gain)";
        return $"{used}/{cap} pairs";
    }

    // ---- exchange ports by kind (Line, ModemBank, Isdn, Dslam) -----------------------------------
    public const int PortFitMinutes = 20;

    public static readonly IReadOnlyDictionary<PortKind, PortSpec> Specs = new Dictionary<PortKind, PortSpec>
    {
        [PortKind.Line]      = new(PortKind.Line,      "Board lines", "line card",       "kit.line-card",  BoardRules.CardPrice, 1, BoardRules.StartLines, BoardRules.HuntGroupMaxLines, BoardRules.LineRentalPerMonth),
        [PortKind.ModemBank] = new(PortKind.ModemBank, "Modem bank",  "modem bank card", "net.card-modem", 140,                  8, 8,                     64,                           8),
        [PortKind.Isdn]      = new(PortKind.Isdn,      "ISDN",        "ISDN card",       "net.card-isdn",  120,                  4, 2,                     24,                           6),
        [PortKind.Dslam]     = new(PortKind.Dslam,     "DSLAM",       "DSLAM port card", "net.card-dslam", 220,                  8, 8,                     64,                           12),
    };

    public static readonly PortKind[] ExchangeKinds = { PortKind.ModemBank, PortKind.Isdn, PortKind.Dslam };

    /// <summary>True once this exchange port bank exists in your network.</summary>
    public static bool PortUnlocked(GameState s, ContentDb c, PortKind kind) => kind switch
    {
        PortKind.Line => true,
        PortKind.ModemBank => ProjectRules.Done(s, "proj-modem-bank"),
        PortKind.Isdn => c.Products.TryGetValue("svc-isdn", out var isdn) && OrderRules.OnSale(s, isdn, c),
        PortKind.Dslam => ProjectRules.Done(s, "proj-dslam"),
        _ => false,
    };

    /// <summary>How many ports of this kind are fitted and live in the exchange.</summary>
    public static int PortCapacity(GameState s, ContentDb c, PortKind kind)
    {
        if (!PortUnlocked(s, c, kind)) return 0;
        if (kind == PortKind.Line) return BoardRules.Home(s).LinesIn;
        var sp = Specs[kind];
        return Math.Min(sp.MaxPorts, sp.BasePorts + s.PortCardsFitted.GetValueOrDefault(kind) * sp.PortsPerCard);
    }

    /// <summary>How many live subscribers are currently using a port of this kind.</summary>
    public static int PortUsed(GameState s, ContentDb c, PortKind kind) => kind switch
    {
        PortKind.Line => s.LastEvening?.Peak ?? 0,
        PortKind.ModemBank => s.Customers.Count(x => x.Live && x.Installed && !x.Products.Contains("prod-broadband")
            && (x.Products.Contains("prod-fastmodem") || x.Products.Contains("prod-14k"))),
        PortKind.Isdn => s.Customers.Count(x => x.Live && x.Installed && x.Products.Contains("svc-isdn")),
        PortKind.Dslam => s.Customers.Count(x => x.Live && x.Installed && x.Products.Contains("prod-broadband")),
        _ => 0,
    };

    /// <summary>Which exchange port kind a product order uses, or null if none.</summary>
    public static PortKind? PortFor(ProductDef p) => p.Id switch
    {
        "prod-fastmodem" or "prod-14k" => PortKind.ModemBank,
        "svc-isdn" => PortKind.Isdn,
        "prod-broadband" => PortKind.Dslam,
        _ => null,
    };

    /// <summary>True when there is room for another card of this kind (counting cards already bought).</summary>
    public static bool CanBuyPortCard(GameState s, ContentDb c, PortKind kind)
    {
        if (kind == PortKind.Line) return BoardRules.CanAddLine(s);
        if (!PortUnlocked(s, c, kind)) return false;
        var sp = Specs[kind];
        int projected = sp.BasePorts + (s.PortCardsFitted.GetValueOrDefault(kind) + s.PortCardsStock.GetValueOrDefault(kind)) * sp.PortsPerCard;
        return projected < sp.MaxPorts;
    }

    /// <summary>Buy an exchange port card (ModemBank, Isdn, or Dslam) at the shop.</summary>
    public static bool BuyPortCard(GameState s, ContentDb c, PortKind kind)
    {
        if (kind == PortKind.Line) return BoardRules.BuyCard(s);
        if (!CanBuyPortCard(s, c, kind)) return false;
        var sp = Specs[kind];
        if (s.Cash < sp.CardPrice) return false;
        s.Cash -= sp.CardPrice;
        s.PortCardsStock[kind] = s.PortCardsStock.GetValueOrDefault(kind) + 1;
        s.Emit(EventKind.Money, $"Bought {Article(sp.CardName)} for ${sp.CardPrice} (+{sp.PortsPerCard} {sp.Name} ports). Slot it into the rack in your room.");
        return true;
    }

    /// <summary>Slot a bought exchange port card into the rack beside the switchboard.</summary>
    public static bool FitPortCard(GameState s, ContentDb c, PortKind kind)
    {
        if (kind == PortKind.Line) return BoardRules.FitCard(s, Tools.LineCard);
        if (!PortUnlocked(s, c, kind) || s.PortCardsStock.GetValueOrDefault(kind) <= 0) return false;
        var sp = Specs[kind];
        if (PortCapacity(s, c, kind) >= sp.MaxPorts) return false;
        s.PortCardsStock[kind]--;
        if (s.PortCardsStock[kind] <= 0) s.PortCardsStock.Remove(kind);
        s.PortCardsFitted[kind] = s.PortCardsFitted.GetValueOrDefault(kind) + 1;
        s.Emit(EventKind.Work, $"Slotted {Article(sp.CardName)} into the exchange rack: {PortCapacity(s, c, kind)} {sp.Name} ports live now.");
        return true;
    }

    /// <summary>First bought exchange port card waiting to be slotted in the rack, or null.</summary>
    public static PortKind? StockedPortCard(GameState s) =>
        ExchangeKinds.FirstOrDefault(k => s.PortCardsStock.GetValueOrDefault(k) > 0) is var k && s.PortCardsStock.GetValueOrDefault(k) > 0 ? k : null;

    /// <summary>
    /// First exchange port bank that is short on capacity (either already overbooked, or full while a waiting order needs a port)
    /// and can still take another card.
    /// </summary>
    public static PortKind? PortShort(GameState s, ContentDb c)
    {
        foreach (var kind in ExchangeKinds)
        {
            if (!CanBuyPortCard(s, c, kind) || s.PortCardsStock.GetValueOrDefault(kind) > 0) continue;
            int used = PortUsed(s, c, kind);
            int cap = PortCapacity(s, c, kind);
            bool orderNeeds = s.Orders.Any(o => c.Products.TryGetValue(o.ProductId, out var p) && PortFor(p) == kind);
            if (used > cap || (used >= cap && orderNeeds)) return kind;
        }
        return null;
    }

    /// <summary>True when fitting <paramref name="p"/> will overflow its exchange port bank (if that bank is unlocked).</summary>
    public static bool WouldOverflowPort(GameState s, ContentDb c, ProductDef p) =>
        PortFor(p) is { } kind && PortUnlocked(s, c, kind) && PortUsed(s, c, kind) >= PortCapacity(s, c, kind);

    /// <summary>Monthly power/maintenance upkeep of fitted exchange port cards.</summary>
    public static long MonthlyPortUpkeep(GameState s) =>
        ExchangeKinds.Sum(k => s.PortCardsFitted.GetValueOrDefault(k) * Specs[k].MonthlyUpkeep);

    /// <summary>Lines for the Frame node on the line plan: each unlocked exchange port bank's fill.</summary>
    public static IEnumerable<string> FramePortNotes(GameState s, ContentDb c)
    {
        foreach (var kind in ExchangeKinds)
        {
            if (!PortUnlocked(s, c, kind)) continue;
            int used = PortUsed(s, c, kind), cap = PortCapacity(s, c, kind);
            string tag = used >= cap ? " FULL" : "";
            yield return $"{Specs[kind].Name}: {used}/{cap} ports{tag}";
        }
    }

    /// <summary>Compact summary for the rack tally sheet in your room.</summary>
    public static string RackPortLines(GameState s, ContentDb c)
    {
        var parts = new List<string>();
        foreach (var kind in ExchangeKinds)
        {
            if (!PortUnlocked(s, c, kind)) continue;
            int used = PortUsed(s, c, kind), cap = PortCapacity(s, c, kind);
            string tag = used >= cap ? "!" : "";
            parts.Add($"{Specs[kind].Name} {used}/{cap}{tag}");
        }
        return parts.Count > 0 ? "\n" + string.Join(" · ", parts) : "";
    }

    public static string Article(string noun) =>
        noun.Length > 0 && "aeiouAEIOU".Contains(noun[0]) ? $"an {noun}" : $"a {noun}";
}
