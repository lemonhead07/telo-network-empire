using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public sealed record CommercialContract(
    string Id,
    string Client,
    string Title,
    string SettlementKey,
    string LocationHint,
    int MinAct,
    int MinSubs,
    int LumpSum,
    int MonthlySla,
    int DeadlineDays,
    string Brief);

public sealed class ActiveContract
{
    public string ContractId { get; set; } = "";
    public int AcceptedDay { get; set; }
    public int DueDay { get; set; }
}

public sealed class ContractState
{
    public List<ActiveContract> Active { get; set; } = new();
    public HashSet<string> Completed { get; set; } = new(StringComparer.Ordinal);
    public int OnTimeBonuses { get; set; }
    public long TotalEarned { get; set; }
}

/// <summary>
/// Pure simulation rules for CONTRACTS (Commercial Contracts &amp; Tenders, DEPTH.md §5 Option A):
/// - 10 act-sized bespoke business telecom contracts (Acts 1-5) offered up to two at a time
/// - Accepting a tender spawns a real Commercial Leased-Line NTU cabinet (prop.contract-box) at the client's settlement
/// - Commissioning the NTU in person pays an immediate lump sum (+25% Early Bonus if before the soft deadline)
///   plus a recurring monthly SLA retainer billed in Simulation.MonthBilled (reduced by 25% in months with open line faults)
/// - Completely opt-in (zero impact on Act 5 script player or Act 6 cash ceiling unless players bid) and emits real IW4 post/fax dispatches!
/// </summary>
public static class ContractRules
{
    public const int MaxActive = 2;
    public const int MaxOpenTenders = 2;

    public static readonly IReadOnlyList<CommercialContract> Catalog = new CommercialContract[]
    {
        new("con-bakery-order", "Mavis's Bakery", "Morning Flour & Order Line", "town", "Town Square, outside Mavis's Bakery",
            MinAct: 1, MinSubs: 4, LumpSum: 110, MonthlySla: 24, DeadlineDays: 10,
            Brief: "Dedicated voice & order line straight to the bakehouse so morning deliveries never miss an oven batch."),
        new("con-townhall-telex", "Borough Council", "Town Hall Civic Telex Feed", "town", "Main Street, outside the Town Hall",
            MinAct: 1, MinSubs: 6, LumpSum: 160, MonthlySla: 35, DeadlineDays: 12,
            Brief: "Direct telex circuit for council minutes, highway notices, and county planning dispatches."),
        new("con-library-index", "Carnegie Library", "Inter-Branch Card Index Link", "town", "Main Street, outside Carnegie Library",
            MinAct: 2, MinSubs: 10, LumpSum: 260, MonthlySla: 55, DeadlineDays: 14,
            Brief: "Acoustic-coupled 300-baud catalogue line connecting the reading room to county archives."),
        new("con-bank-clearing", "First County Bank", "Nightly Cheque Clearing Line", "eastgate", "Eastgate High Street, bank forecourt",
            MinAct: 2, MinSubs: 12, LumpSum: 340, MonthlySla: 75, DeadlineDays: 14,
            Brief: "Private leased copper pair for nightly branch ledger settlement. High SLA visibility."),
        new("con-coldstore-telemetry", "Eastgate Cold Store", "Chiller Alarm Telemetry", "eastgate", "Eastgate yard, beside the Cold Store",
            MinAct: 3, MinSubs: 18, LumpSum: 520, MonthlySla: 110, DeadlineDays: 12,
            Brief: "24-hour temperature telemetry loop to alert watchmen before a compressor trips overnight."),
        new("con-harbour-manifest", "Kestrel Shipping Co.", "Harbour Manifest Trunk", "wrenfold", "Wrenfold Village Green, shipping depot",
            MinAct: 3, MinSubs: 20, LumpSum: 620, MonthlySla: 130, DeadlineDays: 14,
            Brief: "Weatherproof dockside trunk for ferry cargo manifests and coastal tide tables."),
        new("con-millbrook-college", "Millbrook Tech College", "Campus Computer Lab Trunk", "millbrook", "Millbrook Market Square",
            MinAct: 4, MinSubs: 30, LumpSum: 1150, MonthlySla: 220, DeadlineDays: 16,
            Brief: "High-speed leased digital circuit linking Millbrook's mainframe lab to regional universities."),
        new("con-farland-customs", "Farland Port Authority", "Cross-Channel Customs Link", "farland", "Farland Harbour wharf",
            MinAct: 4, MinSubs: 35, LumpSum: 1350, MonthlySla: 260, DeadlineDays: 18,
            Brief: "Dedicated island customs & ferry clearance channel over your cross-channel link."),
        new("con-coastal-weather", "Meteorological Office", "Coastal Weather Telemetry", "highmoor", "Highmoor Ridge weather station",
            MinAct: 5, MinSubs: 45, LumpSum: 1950, MonthlySla: 360, DeadlineDays: 15,
            Brief: "Continuous barometric & gale-warning telemetry tied straight into your Core switching hall."),
        new("con-regional-clearing", "Valley Clearing House", "Dual-Homed Fibre Financial Feed", "town", "Town Hall Square, financial annex",
            MinAct: 5, MinSubs: 50, LumpSum: 2400, MonthlySla: 420, DeadlineDays: 16,
            Brief: "Flagship commercial fibre SLA serving every bank and merchant across the valley."),
    };

    public static CommercialContract? Find(string id) => Catalog.FirstOrDefault(c => c.Id == id);

    /// <summary>Unlocked once the player reaches Act 1+ (or finishes their first outdoor project).</summary>
    public static bool IsUnlocked(GameState s) => s.ActIndex >= 1 || s.ProjectsDone.Count >= 1;

    /// <summary>Up to 2 eligible commercial tenders currently open for bidding.</summary>
    public static List<CommercialContract> OpenTenders(GameState s)
    {
        if (!IsUnlocked(s)) return new();
        s.Contracts ??= new();
        var activeIds = s.Contracts.Active.Select(a => a.ContractId).ToHashSet(StringComparer.Ordinal);
        return Catalog
            .Where(c => s.ActIndex >= c.MinAct
                        && s.TotalSubscribers >= c.MinSubs
                        && !s.Contracts.Completed.Contains(c.Id)
                        && !activeIds.Contains(c.Id))
            .Take(MaxOpenTenders)
            .ToList();
    }

    public static (bool Ok, string Message) Accept(GameState s, string contractId)
    {
        s.Contracts ??= new();
        if (!IsUnlocked(s)) return (false, "Commercial tenders open once TELO reaches Act 1.");
        if (s.Contracts.Active.Count >= MaxActive)
            return (false, $"You already have {MaxActive} active commercial contracts — commission one first!");
        var spec = Find(contractId);
        if (spec is null) return (false, "Unknown commercial tender.");
        if (s.Contracts.Completed.Contains(spec.Id)) return (false, $"{spec.Client} is already commissioned.");
        if (s.Contracts.Active.Any(a => a.ContractId == spec.Id)) return (false, $"{spec.Client} is already on your clipboard.");
        if (s.ActIndex < spec.MinAct || s.TotalSubscribers < spec.MinSubs)
            return (false, $"Requires Act {spec.MinAct} and {spec.MinSubs} total subscribers.");

        int due = s.Day + spec.DeadlineDays;
        s.Contracts.Active.Add(new ActiveContract
        {
            ContractId = spec.Id,
            AcceptedDay = s.Day,
            DueDay = due,
        });
        s.Emit(EventKind.Work,
            $"Signed commercial tender with {spec.Client} ({spec.Title}) — commission the leased-line NTU at {spec.LocationHint} by {s.DateOf(due)} for +25% early bonus!",
            spec.Id);
        return (true, $"Signed {spec.Client}: head to {spec.LocationHint} and commission their leased-line NTU (${spec.LumpSum} + ${spec.MonthlySla}/mo)!");
    }

    public static (bool Ok, string Message, int Paid) Commission(GameState s, string contractId)
    {
        s.Contracts ??= new();
        var active = s.Contracts.Active.FirstOrDefault(a => a.ContractId == contractId);
        var spec = Find(contractId);
        if (active is null || spec is null) return (false, "No active contract for that NTU.", 0);

        bool onTime = s.Day <= active.DueDay;
        int bonus = onTime ? spec.LumpSum / 4 : 0;
        int totalPay = spec.LumpSum + bonus;

        s.Contracts.Active.Remove(active);
        s.Contracts.Completed.Add(spec.Id);
        if (onTime) s.Contracts.OnTimeBonuses++;
        s.Contracts.TotalEarned += totalPay;
        s.Cash += totalPay;

        string msg = onTime
            ? $"Commissioned {spec.Client} ({spec.Title}) ON TIME! Paid ${spec.LumpSum} + ${bonus} early bonus (${totalPay}) + ${spec.MonthlySla}/mo SLA."
            : $"Commissioned {spec.Client} ({spec.Title})! Paid ${totalPay} + ${spec.MonthlySla}/mo SLA.";
        s.Emit(EventKind.Milestone, msg, spec.Id);
        return (true, msg, totalPay);
    }

    /// <summary>Monthly SLA retainer across all commissioned commercial contracts (25% SLA rebate if unresolved line faults are open).</summary>
    public static long MonthlyRevenue(GameState s)
    {
        if (s.Contracts is null || s.Contracts.Completed.Count == 0) return 0;
        long raw = 0;
        foreach (string id in s.Contracts.Completed)
            if (Find(id) is { } spec) raw += spec.MonthlySla;
        bool openFaults = s.Faults.Count > 0 || s.StreetFault is not null;
        long total = openFaults ? (raw * 3) / 4 : raw;
        if (CertificationRules.Has(s, CertificationRules.FibreId))
            total = (long)(total * CertificationRules.ContractRetainerMultiplier(s));
        return total;
    }

    /// <summary>Compact status summary rendered straight onto the room.tender-clip clipboard face.</summary>
    public static string ClipboardSummary(GameState s)
    {
        s.Contracts ??= new();
        var open = OpenTenders(s);
        long sla = MonthlyRevenue(s);
        var lines = new List<string>
        {
            $"LIVE SLAs: {s.Contracts.Completed.Count}/{Catalog.Count}  (${sla}/mo)",
        };
        if (s.Contracts.Active.Count > 0)
        {
            lines.Add("ACTIVE TO COMMISSION:");
            foreach (var a in s.Contracts.Active)
            {
                if (Find(a.ContractId) is not { } spec) continue;
                int left = a.DueDay - s.Day;
                string due = left >= 0 ? $"{left}d left" : "past bonus";
                lines.Add($"• {spec.Client} ({spec.SettlementKey.ToUpperInvariant()}, {due})");
            }
        }
        if (open.Count > 0)
        {
            lines.Add("OPEN TENDERS:");
            foreach (var o in open)
                lines.Add($"• {o.Client}: ${o.LumpSum} + ${o.MonthlySla}/mo");
        }
        else if (s.Contracts.Active.Count == 0)
        {
            lines.Add(s.Contracts.Completed.Count >= Catalog.Count
                ? "All valley commercial tenders won!"
                : "Grow your network & acts to unlock more tenders.");
        }
        lines.Add("[E] Open Tenders  [R] Quick-sign");
        return string.Join("\n", lines);
    }
}
