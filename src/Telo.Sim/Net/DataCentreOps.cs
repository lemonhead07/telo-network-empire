using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Minigames.Patch;
using Telo.Sim.Minigames.Trace;
using Telo.Sim.Work;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public sealed class CrossConnect
{
    public required string Id { get; set; }
    public required string CustomerA { get; set; }
    public required string CustomerB { get; set; }
    public long MonthlyFee { get; set; } = DataCentreOps.CrossConnectFee;
    public int InstalledDay { get; set; }
}

public sealed class RemoteHandsTicket
{
    public required string Id { get; set; }
    public required string Customer { get; set; }
    public required string Request { get; set; }
    public long Pay { get; set; } = 50;
    public int OpenedDay { get; set; }
}

public sealed class DcOpsState
{
    public List<CrossConnect> CrossConnects { get; set; } = new();
    public List<RemoteHandsTicket> RemoteHands { get; set; } = new();
    public bool HasSecondGenerator { get; set; }
    public bool IslandLibraryHosted { get; set; }
    /// <summary>DC7: faults silenced by the Night Shift NOC until morning.</summary>
    public List<string> SilencedOvernight { get; set; } = new();
    public int OvernightSilencedCount { get; set; }
}

/// <summary>
/// Data Centre Team (DC7: Dana Wilke, Moss Achebe, Night Shift NOC) and Data Centre Business & Plant Load
/// (DC8: Colocation racks, $30/month Meet-Me cross-connects, Remote Hands filler jobs, Plant Room kW load dial &
/// second standby generator). Pure sim, deterministic via <see cref="DetRng"/>.
/// </summary>
public static class DataCentreOps
{
    public const string DanaWork = "dc-dana";
    public const string MossWork = "dc-moss";
    public const string NocWork = "dc-noc";

    public const long ColoMonthlyFee = 180;
    public const long CrossConnectFee = 30;
    public const long SecondGeneratorCost = 3500;
    public const double BaseGeneratorKw = 18.0;
    public const double SecondGeneratorKw = 36.0;

    private static readonly (string Customer, string Request, long Pay)[] RemoteHandsCatalog =
    {
        ("Kestrel Shipping", "Please press the reset button on the grey box in rack 4", 45),
        ("Millbrook Grain", "Is the light green? Which green?", 40),
        ("Harbour Press", "Plug the blue lead back in that my intern unplugged", 55),
        ("Farland Ferry Co.", "Read the serial number off the back of our bottom server", 50),
        ("Eastgate Bank", "Cycle Power B on cage 2 and tell us if the beep stops", 65),
    };

    public static bool Hired(GameState s, ContentDb c, string workId) =>
        c.Work.ContainsKey(workId) && WorkRules.Current(s, c, workId).Mode != WorkMode.Manual;

    public static double GeneratorCapacityKw(GameState s) =>
        s.DcOps.HasSecondGenerator ? SecondGeneratorKw : BaseGeneratorKw;

    public static double PlantLoadKw(GameState s) => RackRules.HallLoadKw(s);

    /// <summary>True when Halden's power draw exceeds the current standby generator's safe rating.</summary>
    public static bool NeedsSecondGenerator(GameState s) => PlantLoadKw(s) > GeneratorCapacityKw(s);

    /// <summary>Buy and install the second standby generator in Halden's Plant Room ($3,500, doubles capacity to 36 kW).</summary>
    public static bool InstallSecondGenerator(GameState s)
    {
        if (s.DcOps.HasSecondGenerator || s.Cash < SecondGeneratorCost) return false;
        s.Cash -= SecondGeneratorCost;
        s.DcOps.HasSecondGenerator = true;
        s.Emit(EventKind.Milestone, $"Second standby generator commissioned in the Plant Room (capacity now {SecondGeneratorKw:0} kW).", "dc-gen2");
        return true;
    }

    /// <summary>Rent a colocation rack in Halden's Hall ($180/mo, +2.4 kW draw; Last Mile island school library is free).</summary>
    public static bool InstallColo(GameState s, string customerName, bool freeLibrary = false)
    {
        if (freeLibrary)
        {
            if (s.DcOps.IslandLibraryHosted) return false;
            s.DcOps.IslandLibraryHosted = true;
            s.Emit(EventKind.Milestone, "Island school library server racked for free in the Hall — tiny fairy light on the board.", "colo-library");
            return true;
        }
        s.ColoRacks++;
        s.Emit(EventKind.Info, $"Colocation rack installed for {customerName} (${ColoMonthlyFee}/mo; hall load {PlantLoadKw(s):0.0} / {GeneratorCapacityKw(s):0} kW).", "colo");
        if (NeedsSecondGenerator(s))
            s.Emit(EventKind.Defect, $"Plant Room load dial is in the red ({PlantLoadKw(s):0.0} kW > {GeneratorCapacityKw(s):0} kW)! Install a second generator.", "dc-overload");
        return true;
    }

    /// <summary>Patch a 10-second Meet-Me Room fibre cross-connect between two customers ($30/mo forever).</summary>
    public static CrossConnect AddCrossConnect(GameState s, string customerA, string customerB)
    {
        var xc = new CrossConnect
        {
            Id = s.NewId("xc"),
            CustomerA = customerA,
            CustomerB = customerB,
            MonthlyFee = CrossConnectFee,
            InstalledDay = s.Day,
        };
        s.DcOps.CrossConnects.Add(xc);
        s.Emit(EventKind.Info, $"Meet-Me cross-connect patched: {customerA} ↔ {customerB} (${xc.MonthlyFee}/mo).", xc.Id);
        return xc;
    }

    /// <summary>Generate a deterministic Remote Hands filler ticket on the clip rail.</summary>
    public static RemoteHandsTicket SpawnRemoteHands(GameState s, DetRng rng)
    {
        var (cust, req, pay) = RemoteHandsCatalog[rng.Next(RemoteHandsCatalog.Length)];
        var ticket = new RemoteHandsTicket
        {
            Id = s.NewId("rh"),
            Customer = cust,
            Request = req,
            Pay = pay,
            OpenedDay = s.Day,
        };
        s.DcOps.RemoteHands.Add(ticket);
        return ticket;
    }

    /// <summary>Complete a Remote Hands ticket (rushing cuts time in half but may plant a latent defect).</summary>
    public static bool CompleteRemoteHands(GameState s, string ticketId, bool rush, DetRng rng)
    {
        var t = s.DcOps.RemoteHands.FirstOrDefault(x => x.Id == ticketId);
        if (t is null) return false;
        s.DcOps.RemoteHands.Remove(t);
        s.Cash += t.Pay;
        if (rush && rng.ChancePermille(300))
        {
            s.Defects.Add(new LatentDefect
            {
                Id = s.NewId("defect"),
                Kind = DefectKind.Hidden,
                SurfaceDay = s.Day + rng.Range(5, 20),
                Source = "remotehands",
                Text = $"rushed remote hands for {t.Customer} knocked a neighbour's cable loose",
            });
        }
        return true;
    }

    /// <summary>Monthly Data Centre revenue: paid colo racks ($180/mo) + Meet-Me cross-connects ($30/mo each).</summary>
    public static long MonthlyRevenue(GameState s)
    {
        long colo = s.ColoRacks * ColoMonthlyFee;
        if (Town.CertificationRules.Has(s, Town.CertificationRules.CoreId))
            colo = (long)(colo * Town.CertificationRules.DcColoMultiplier(s));
        return colo + s.DcOps.CrossConnects.Sum(x => x.MonthlyFee);
    }

    /// <summary>Extra monthly Hall power & generator maintenance bill once colo or a 2nd generator is commissioned.</summary>
    public static long MonthlyPowerBill(GameState s) =>
        (s.ColoRacks > 0 || s.DcOps.HasSecondGenerator)
            ? (long)Math.Round(PlantLoadKw(s) * 18.0) + (s.DcOps.HasSecondGenerator ? 120 : 0)
            : 0;

    // ============================================================================================ DC7: The DC Team

    /// <summary>
    /// Dana Wilke patches an unpatched rack overnight at 85% accuracy (~1 in 8 leads comes up crossed).
    /// Also completes waiting Remote Hands tickets automatically.
    /// </summary>
    public static int DanaOvernight(GameState s, RackState rack, string panelBoxId, string routerBoxId, ulong seed, int accuracyPermille = 875)
    {
        int crossed = PatchGame.CrewPatchRack(rack, panelBoxId, routerBoxId, seed, accuracyPermille);
        var rng = new DetRng(DetRng.Derive(seed, $"dana-rh:{s.Day}"));
        foreach (var rh in s.DcOps.RemoteHands.ToList()) CompleteRemoteHands(s, rh.Id, rush: false, rng);
        return crossed;
    }

    /// <summary>
    /// Moss Achebe draws a pencil-grey planned string on the Pin Board for the first single-homed site,
    /// using the cheapest route (sharing a road duct with an existing string so one digger can cut both!).
    /// Player approves via <see cref="ApproveMoss"/> or scraps via <see cref="ScrapMoss"/>.
    /// </summary>
    public static WorkOrder? MossPlan(GameState s)
    {
        var t = TopologyRules.EnsureBoard(s);
        // Avoid piling up multiple unreviewed Moss proposals
        if (t.Strings.Any(x => x.ProposedByMoss && x.Stage == StringStage.Planned)) return null;
        var single = t.Pins.FirstOrDefault(p => p.Built && p.Id != TopologyRules.CorePinId && !TopologyRules.IsDualHomed(s, p.Id));
        if (single is null) return null;

        // Pick another built pin that isn't already linked to it
        var neighbour = t.Pins.FirstOrDefault(p => p.Built && p.Id != single.Id && p.Id != TopologyRules.CorePinId
            && !t.Strings.Any(x => (x.FromPin == single.Id && x.ToPin == p.Id) || (x.FromPin == p.Id && x.ToPin == single.Id)))
            ?? t.Pins.First(p => p.Id == TopologyRules.CorePinId);

        var kind = (single.Id == "farland" || neighbour.Id == "farland") ? LinkKind.Ocean : LinkKind.Fibre;
        // Moss's signature newProblem: shares a road duct with an existing string connected to that site!
        string duct = $"moss-duct-{single.Id}";
        var existing = t.Strings.FirstOrDefault(x => x.FromPin == single.Id || x.ToPin == single.Id);
        if (existing is not null && existing.SharedDuctId is null) existing.SharedDuctId = duct;
        return TopologyRules.PlanString(s, single.Id, neighbour.Id, kind, proposedByMoss: true, sharedDuctId: duct);
    }

    public static bool ApproveMoss(GameState s, string stringId) => TopologyRules.BuildString(s, stringId, autoLight: true);

    public static bool ScrapMoss(GameState s, string stringId)
    {
        var t = TopologyRules.EnsureBoard(s);
        int removed = t.Strings.RemoveAll(x => x.Id == stringId && x.ProposedByMoss && x.Stage == StringStage.Planned);
        if (removed > 0) t.WorkOrders.RemoveAll(w => w.StringId == stringId);
        return removed > 0;
    }

    /// <summary>
    /// Night Shift NOC handles a trace fault overnight: fixes easy causes (loose lead, dirty fibre, bad lead),
    /// pages the player on hard causes — EXCEPT on noisy-alarm nights (~15% chance) they silence a real fault
    /// until morning ("we thought it was the noisy alarm again, boss").
    /// </summary>
    public static TraceOutcome NightShiftHandle(GameState s, TraceGame fault, ulong seed, bool forceSilence = false)
    {
        var rng = new DetRng(DetRng.Derive(seed, $"noc:{s.Day}:{fault.StringId}"));
        if (forceSilence || rng.ChancePermille(150))
        {
            s.DcOps.SilencedOvernight.Add(fault.StringId);
            s.DcOps.OvernightSilencedCount++;
            s.Emit(EventKind.Defect, $"Night shift silenced the alarm on {fault.SiteId} overnight — real {fault.Cause} fault discovered at 08:00!", fault.StringId);
            // Left dark all night (6 hours = 360 mins) until morning!
            return new TraceOutcome(false, fault.Cause, 360, TraceGame.SatisfactionCostOf(fault.DualHomed, 360),
                0, new[] { $"night shift silenced real alarm on {fault.SiteId} until morning" }, Delegated: true, PagedPlayer: false);
        }
        return fault.Delegate(seed, accuracyPermille: 880, nightShiftOnly: true);
    }

    /// <summary>Daily tick called in Simulation.AdvanceDay() once Halden Core is running.</summary>
    public static void Night(GameState s, ContentDb c, DetRng rng)
    {
        if (s.ActIndex < 5) return;
        if (Hired(s, c, MossWork)) MossPlan(s);
        if (Hired(s, c, DanaWork) && s.DcOps.RemoteHands.Count > 0)
            foreach (var rh in s.DcOps.RemoteHands.ToList()) CompleteRemoteHands(s, rh.Id, rush: false, rng);
    }
}
