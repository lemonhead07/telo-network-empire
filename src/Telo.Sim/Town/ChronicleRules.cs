using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public sealed record ChronicleIssue(
    int IssueNo,
    string DateLine,
    int WorldYear,
    string Edition,
    string LeadHeadline,
    string LeadBody,
    IReadOnlyList<string> WireItems,
    IReadOnlyList<string> Letters,
    string Ticker,
    string? PaidAdCopy);

/// <summary>
/// Pure deterministic generator for The Halden Chronicle weekly broadsheet (RICH1):
/// Pulls live headlines from real GameState (storms, Migration Night, NezTel price war/votes,
/// commercial SLAs, town investments, grown plots, subscriber milestones), quotes named residents
/// from content lots &amp; job sheets, and supports a weekly $45 local advert (+2 town satisfaction).
/// </summary>
public static class ChronicleRules
{
    public const long LocalAdCost = 45;
    public const int LocalAdSatBoost = 2;

    public static int Week(GameState s) => s.Day / 7;
    public static int IssueNumber(GameState s) => Math.Max(1, Week(s) - (Simulation.StartDate.Day / 7) + 1);
    public static bool HasAdThisWeek(GameState s) => s.Finance is not null && s.Finance.AdPaidWeek == Week(s);

    public static (bool Ok, string Message) BuyLocalAd(GameState s)
    {
        s.Finance ??= new();
        if (s.ActIndex < 1 && s.ProjectsDone.Count < 1)
            return (false, "The Chronicle's advertising desk takes local telecom ads from Act 1.");
        if (HasAdThisWeek(s))
            return (false, "Your TELO display ad is already running in this week's edition.");
        if (s.Cash < LocalAdCost)
            return (false, $"Need ${LocalAdCost} to book this week's Chronicle advert.");

        s.Cash -= LocalAdCost;
        s.Finance.AdPaidWeek = Week(s);
        foreach (var c in s.Customers.Where(c => c.Live))
            c.Satisfaction = Math.Min(100, c.Satisfaction + LocalAdSatBoost);

        s.Emit(EventKind.Milestone,
            $"Placed this week's Halden Chronicle advert (${LocalAdCost}): +{LocalAdSatBoost} town satisfaction & +15% pavement pitch chance.",
            "chronicle-ad");
        return (true, $"Booked this week's Halden Chronicle ad (${LocalAdCost})! Town goodwill rose.");
    }

    public static ChronicleIssue CurrentIssue(GameState s, ContentDb c)
    {
        int week = Week(s);
        int issueNo = IssueNumber(s);
        var rng = new DetRng(DetRng.Derive(s.Seed, $"chronicle:{week}"));
        string dateLine = s.Date.ToString();
        string edition = s.WorldYear switch
        {
            < 1988 => "Morning Valley Edition · 15p",
            < 1996 => "County Broadsheet Edition · 25p",
            < 2005 => "Regional Telecom Edition · 40p",
            _ => "Digital Valley Edition · 60p",
        };

        var (headline, body) = BuildLead(s, c);
        var wire = BuildWire(s, c, rng);
        var letters = BuildLetters(s, c, rng);

        string slaPart = s.Contracts?.Completed.Count > 0 ? $"  |  {s.Contracts.Completed.Count} Commercial SLAs" : "";
        string ratingPart = FinanceRules.IsUnlocked(s) ? $"  |  Credit: {s.Finance?.Rating ?? CreditRating.Good}" : "";
        string stormPart = StormRules.Tonight(s, c) ? "  |  GALE WARNING TONIGHT" : "";
        string festPart = FestivalRules.Active(s) is { } af ? $"  |  {af.Name}" : "";
        string ticker = $"TELO {s.TotalSubscribers} live lines  |  Year {s.WorldYear}{slaPart}{ratingPart}{stormPart}{festPart}";

        string? adCopy = HasAdThisWeek(s)
            ? $"TELO NETWORKS — Clearer lines, neighbours answering the phone. Book an install at Main Street or wave down the teal van! (Run #{issueNo})"
            : null;

        return new ChronicleIssue(issueNo, dateLine, s.WorldYear, edition, headline, body, wire, letters, ticker, adCopy);
    }

    private static (string Headline, string Body) BuildLead(GameState s, ContentDb c)
    {
        if (s.Down.Count > 0)
        {
            var first = s.Down.Keys.First();
            string name = c.Project(first)?.Name ?? first;
            return (
                $"GALES SEVER LINK TO {name.ToUpperInvariant()}",
                $"Overnight gusts battered valley pole routes, leaving {s.Down.Count} link{(s.Down.Count == 1 ? "" : "s")} out of service this morning. Local subscribers report busy tone while repair crews race to clear timber from the wires.");
        }

        if (StormRules.Tonight(s, c))
        {
            return (
                "MET OFFICE ISSUES WESTERLY GALE WARNING",
                "Heavy rain and gusting winds are forecast across the ridge after dusk tonight. Valley engineers advise keeping spare jumpers dry and checking older subscriber lead-ins before nightfall.");
        }

        if (s.ActIndex >= 8 && Net.FinaleRules.IsBlackoutActive(s))
        {
            int done = Net.FinaleRules.BlackoutStepsDone(s);
            return (
                $"2034 SOLAR SUPERSTORM BLACKS OUT DIGITAL CONSOLES ({done}/3 RESTORED)",
                "A historic coronal mass ejection fried automated switching gear from Halden to Farland overnight. Only manual 1983 patch cords, bare copper jumpers, and cold-started breakers can put the valley back on line.");
        }

        if (s.ActIndex >= 8 && s.Finale?.ExchangeZeroOpened == true)
        {
            return (
                "EXCHANGE 0 OPENED — FIFTY YEARS FROM ONE RENTED ROOM TO ORBIT",
                "Residents gathered outside 1 Main Street as a weathered 1983 cast-iron pedestal was unbolted to reveal the original handmade jumper block. Inside the lid, a pencil note read simply: \"Start here, don't forget the drip loop.\"");
        }

        if (s.ActIndex >= 8 && s.Finale?.Blackout == Net.BlackoutPhase.Resolved)
        {
            return (
                "VALLEY LIGHTS RETURN AFTER MANUAL 1983 RESCUE",
                "Engineers cheered across Halden and Main Street as bare copper, a timber switchboard, and manual cold-start breakers carried the region through the 2034 Blackout. Automation is back — and a strange old pedestal behind 1 Main Street is blinking amber.");
        }

        if (s.ActIndex >= 7 && Net.AlarmStormRules.HasActiveStorm(s))
        {
            var st = s.AlarmStorm.ActiveStorm!;
            return (
                $"ALARM STORM ROCKS HALDEN CORE ({st.Title.ToUpperInvariant()})",
                $"Engineers raced into Halden's switching hall this morning as cascading red rack alerts lit the 42U core. Streaming and cloud accounts await root-cause isolation while the valley holds its breath.");
        }

        if (s.ActIndex >= 7 && s.Platform?.Privacy == Net.PrivacyStance.MonetiseTelemetry)
        {
            return (
                "REGULATOR PROBES TELO OVER SUBSCRIBER TELEMETRY DEAL",
                "Privacy campaigners and the Communications Regulator are demanding answers after TELO countersigned a commercial telemetry brokerage deal. A compliance inspector has been seen heading down Main Street with a thick clipboard.");
        }

        if (s.ActIndex >= 7 && s.Platform?.NezFork == Net.NezForkChoice.ContestNadir)
        {
            return (
                "TELO REFUSES NEZTEL MERGER — TAKES FIGHT TO NADIR",
                "In a dramatic turnaround, TELO tore up NezTel's national merger fax and lit an independent peering cage in Nadir. \"Small-town wiring, national backbone,\" cheered regulars outside Sol's Electronics.");
        }

        if (s.ActIndex >= 7 && s.Platform?.NezFork == Net.NezForkChoice.MergeWithNezTel)
        {
            return (
                "HISTORIC MERGER: TELO & NEZTEL SIGN JOINT PLATFORM",
                "Rivals since 1983 signed a sweeping Joint National Platform charter overnight. Long-time valley subscribers note the combined network is vast, though some miss the days of a lone teal van.");
        }

        if (s.ActIndex >= 7 && s.Platform?.Privacy == Net.PrivacyStance.ProtectCustomers)
        {
            return (
                "TELO BURNS DATA BROKER OFFER — PUBLISHES ZERO-LOGS CHARTER",
                "Valley households applauded after TELO turned down lucrative telemetry resale contracts and published a binding Zero-Logs Privacy Charter. The Communications Regulator hailed the move as a national benchmark.");
        }

        if (s.ActIndex >= 6 && Net.SpectrumAuctionRules.WonCount(s) > 0)
        {
            return (
                "TELO WINS REGIONAL MOBILE SPECTRUM LICENCE",
                $"Cheers broke out in Town Square as the Regulator's hammer fell in TELO's favour ({Net.SpectrumAuctionRules.WonCount(s)} band{(Net.SpectrumAuctionRules.WonCount(s) == 1 ? "" : "s")} won). NezTel's Meridian bid desk declined to comment beyond a terse fax.");
        }

        if (s.ActIndex >= 6 && Net.SpectrumAuctionRules.PendingRivalOutbid(s) is { } outbid)
        {
            return (
                $"NEZTEL RAISES STAKES ON {outbid.BandLabel.ToUpperInvariant()} AUCTION",
                $"Bidding heated up on the municipal auction board overnight as NezTel faxed a fresh counter-offer on the {outbid.Title}. Local phone shop queues wait to see who wins the airwaves.");
        }

        if (s.Migration?.Completed == true)
        {
            return (
                "LIGHTS STAY ON AS HALDEN CORE GOES LIVE",
                "The overnight switch from the Eastgate cold store to the new Halden switching hall passed without waking the town. Early risers report crisper dial tones and far fewer crossed lines.");
        }

        if (s.Campaign?.CutTown is not null && s.Campaign.CutUntil >= s.Day)
        {
            return (
                "NEZTEL SLASHES LOCAL RATES IN PRICE WAR",
                "The national monopoly unveiled sharp promotional discounts overnight in a bid to win back valley households. Shopkeepers say reliability and a neighbourly repair van still count for plenty.");
        }

        if (s.Campaign?.PoleVote > s.Day)
        {
            return (
                "COUNCIL TO DEBATE POLE-ATTACHMENT FEE",
                "Borough councillors will vote soon on a fresh annual levy for third-party wire poles along public verges. Local businesses served by TELO are expected to speak strongly during public questions.");
        }

        if (s.Contracts?.Completed.Count > 0)
        {
            var lastId = s.Contracts.Completed.Last();
            var spec = ContractRules.Find(lastId);
            if (spec is not null)
            {
                return (
                    $"{spec.Client.ToUpperInvariant()} SIGNS DEDICATED LINE",
                    $"Local firm {spec.Client} commissioned its new {spec.Title} circuit this week, bringing another commercial anchor onto the independent TELO network at ${spec.MonthlySla}/month.");
            }
        }

        if (s.TownInvest?.Owned.Count > 0)
        {
            var lastInv = s.TownInvest.Owned.Last();
            var def = TownInvestRules.Catalog.FirstOrDefault(x => x.Id == lastInv);
            if (def is not null)
            {
                return (
                    $"NEW {def.Name.ToUpperInvariant()} UNVEILED",
                    $"Crowds paused along {def.Where} to admire the freshly completed {def.Name}, funded locally by TELO. Residents praised the investment as proof small-town utilities still give back.");
            }
        }

        if (s.Plots.Values.Any(p => p.Stage == PlotStage.MovedIn))
        {
            return (
                "NEW FAMILIES MOVE INTO VALLEY PLOTS",
                "Building crews wrapped up another stretch of neat brick cottages this week, with removal vans unloading on the pavement before noon. Several newcomers are already asking after telephone service.");
        }

        if (s.TotalSubscribers >= 25)
        {
            return (
                $"TELO CROSSES {s.TotalSubscribers}-LINE MILESTONE",
                $"What began in a rented workshop behind Main Street now carries {s.TotalSubscribers} active lines across the valley. Residents remark it feels less like a monopoly and more like their own exchange.");
        }

        return (
            "NEW EXCHANGE OPENS BEHIND MAIN STREET",
            "A modest teal sign reading 'TELEX & RADIO REPAIRS' has appeared on the old workshop door off Main Street. Early callers say a lone engineer is wiring local households onto a tidy timber switchboard by hand.");
    }

    private static List<string> BuildWire(GameState s, ContentDb c, DetRng rng)
    {
        var items = new List<string>();

        if (s.Mobile?.ActiveInterference is { } rf)
            items.Add($"RF NOISE: {rf.CulpritName} jamming mobile reception near {rf.NearSiteId} — field meter sweeps underway.");
        else if (s.StreetFault is { } sf && c.Cable(sf.CableId) is { } k)
            items.Add($"FAULT: {k.Name} cable reporting {Net.StreetFaults.KindTitle(sf.Kind)} — engineers sectionalising street pits.");
        else if (s.Faults.Count > 0)
            items.Add($"LINES: {s.Faults.Count} household fault{(s.Faults.Count == 1 ? "" : "s")} awaiting attention across the local exchange.");
        else
            items.Add("LINES: Valley network running clean overnight with zero open street faults.");

        if (Clock.Weekday(s.Day) == DayOfWeek.Saturday)
            items.Add("MARKET: Saturday Village Market is open on the green — surplus cable bundles and warm scones while stocks last.");
        else if (s.Fitness?.LocalMileBestSec > 0)
            items.Add($"SPORT: Local Mile Hill Sprint record stands at {s.Fitness.LocalMileBestSec:0.0}s — chalk posts freshly repainted.");
        else
            items.Add("BUS: Route 42 shelter timetables refreshed — $2 hop connects Main Street, Eastgate, Wrenfold and beyond.");

        var trade = MarketEventsRules.Current(s);
        if (trade.Kind != MarketKind.Normal)
            items.Add($"TRADE: {trade.Headline} — {trade.EffectText}");

        if (FestivalRules.Active(s) is { } fest)
            items.Add($"FESTIVAL: {fest.Name} ({fest.Dates}) — {fest.Blurb}");

        if (CertificationRules.RecentlyEarned(s, 14) is { } recentCert)
            items.Add($"GUILD: Congratulations to TELO on earning {recentCert.Title}.");
        else if (CertificationRules.Has(s, CertificationRules.CoreId))
            items.Add("GUILD: TELO holds the county's Chartered Network Engineer diploma.");

        string[] filler =
        {
            "WEATHER: Light coastal mist clearing by nine, warm spells inland; fair conditions for ladder work.",
            "SOL'S RADIO: New shipment of coiled handset cords arrived Tuesday — please mind the brass counter bell.",
            "PETITION: Kettle Cross regulars still arguing whether Barnaby the pub dog deserves his own extension number.",
            "LIBRARY: Carnegie reading room added fresh telecom trade journals to the rear oak table.",
            "PARISH: Remember to close paddock gates along Hollow Farm lane after servicing pole stays.",
        };
        items.Add(filler[rng.Range(0, filler.Length)]);
        return items;
    }

    private static List<string> BuildLetters(GameState s, ContentDb c, DetRng rng)
    {
        var residents = c.Lots.Values
            .Where(l => l.Kind == LotKind.House && l.Premise is null && !string.IsNullOrWhiteSpace(l.Resident))
            .OrderBy(l => l.Id, StringComparer.Ordinal)
            .ToList();

        string PickName() => residents.Count > 0 ? residents[rng.Range(0, residents.Count)].Resident : "A Main Street Reader";
        var letters = new List<string>();

        var topSheet = s.Sheets.OrderByDescending(sh => sh.Day).FirstOrDefault();
        if (topSheet is not null)
        {
            string who = s.Customers.FirstOrDefault(x => x.Id == topSheet.CustomerId)?.Name ?? PickName();
            letters.Add(topSheet.Stars >= 4
                ? $"\"{topSheet.Stars}/5 stars — {topSheet.Line}\" — {who}"
                : $"\"Still waiting on neat finish ({topSheet.Stars}/5): {topSheet.Line}\" — {who}");
        }

        if (TownInvestRules.Has(s, "invest.planters"))
            letters.Add($"\"The new Main Street flower planters brightened the whole parade before breakfast.\" — {PickName()}");
        else if (TownInvestRules.Has(s, "invest.bandstand"))
            letters.Add($"\"Lovely hearing brass rehearsals echoing off the restored park bandstand again.\" — {PickName()}");
        else
            letters.Add($"\"Three weeks on NezTel's waiting list and not even a postcard. Is that new teal van taking bookings?\" — {PickName()}");

        if (letters.Count < 3)
        {
            string[] quips =
            {
                "\"Whoever left a crisp jumper coil neatly tagged in the Eastgate pit: thank you.\" — Retired Linesman",
                "\"Please keep the Route 42 shelter bench painted; it is the finest gossip post in the county.\"",
                "\"Betty's tea van meat pies remain the single strongest telecom infrastructure in this valley.\"",
            };
            letters.Add($"\"{quips[rng.Range(0, quips.Length)].Trim('"')}\" — {PickName()}");
        }
        return letters;
    }
}
