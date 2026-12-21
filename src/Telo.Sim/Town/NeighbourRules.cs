using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>Persistent daily state for RICH1 Living Street Neighbours &amp; pavement pitches (v55).</summary>
public sealed class NeighbourState
{
    public int LastDay { get; set; } = -1;
    public HashSet<string> GreetedToday { get; set; } = new(StringComparer.Ordinal);
    public HashSet<string> PitchedToday { get; set; } = new(StringComparer.Ordinal);
    public int TotalChats { get; set; }
    public int PavementSignups { get; set; }
    public long TipsEarned { get; set; }
}

/// <summary>
/// Pure simulation rules for talking to strolling town residents (Walkers.cs):
/// - [E] Greet / check in with neighbours once per day (live subscribers share fault tells, upgrade hints,
///   small-town gossip reacting to TownInvest/Chronicle/Storms, and occasional $3–$5 thank-you tips).
/// - [R] Pitch TELO on the pavement to unconnected households once per day, boosted by van livery,
///   Chronicle weekly ad, town satisfaction, and connected friends via Ties.
/// Fully deterministic via DetRng; never runs during ScriptPlayerTests.
/// </summary>
public static class NeighbourRules
{
    public const long ReferralBonus = 12;

    public static void ResetIfNewDay(GameState s)
    {
        s.Neighbours ??= new();
        if (s.Neighbours.LastDay == s.Day) return;
        s.Neighbours.LastDay = s.Day;
        s.Neighbours.GreetedToday.Clear();
        s.Neighbours.PitchedToday.Clear();
    }

    public static bool CanGreet(GameState s, LotDef lot)
    {
        ResetIfNewDay(s);
        return !s.Neighbours.GreetedToday.Contains(lot.Id);
    }

    public static bool CanPitch(GameState s, ContentDb c, LotDef lot)
    {
        ResetIfNewDay(s);
        if (s.Neighbours.PitchedToday.Contains(lot.Id)) return false;
        if (lot.Kind != LotKind.House || lot.Premise is not null || lot.Business) return false;
        if (!Onboarding.Reached(s, c, OnboardingStep.Free)) return false;
        if (TownRules.CustomerAt(s, lot.Id) is { Live: true }) return false;
        return true;
    }

    public static int PitchChancePct(GameState s, ContentDb c, LotDef lot)
    {
        int chance = 35;
        if (GearRules.Has(s, "van.livery")) chance += 15;
        if (ChronicleRules.HasAdThisWeek(s)) chance += 15;
        if (BookingRules.Reputation(s) >= 75) chance += 10;

        int connectedFriends = Ties.Of(s, c, lot.Id)
            .Count(id => TownRules.CustomerAt(s, id) is { Live: true, Installed: true });
        chance += Math.Min(30, connectedFriends * 10);
        chance += MarketEventsRules.PitchBonusPct(s);
        return Math.Clamp(chance, 15, 85);
    }

    public static (bool Ok, string Line, long Tip, int SatDelta) Greet(GameState s, ContentDb c, LotDef lot)
    {
        ResetIfNewDay(s);
        if (s.Neighbours.GreetedToday.Contains(lot.Id))
            return (false, $"{lot.Resident} waves cheerfully: \"Catch you tomorrow!\"", 0, 0);

        s.Neighbours.GreetedToday.Add(lot.Id);
        s.Neighbours.TotalChats++;

        var rng = new DetRng(DetRng.Derive(s.Seed, $"neighbour:greet:{s.Day}:{lot.Id}"));
        var cust = TownRules.CustomerAt(s, lot.Id);

        if (cust is { Live: true })
        {
            if (TownRules.FaultAt(s, lot.Id) is { } fault)
            {
                cust.Satisfaction = Math.Min(100, cust.Satisfaction + 4);
                return (true,
                    $"{lot.Resident}: \"Oh good, it's you! Our line's acting up — {fault.Text}. Thanks for stopping to listen!\" (+4 sat)",
                    0, 4);
            }

            if (Upgrades.Behind(s, c, cust) >= Upgrades.RestlessBehind)
            {
                return (true,
                    $"{lot.Resident}: \"Line's steady, though everyone on the street's buzzing about faster modems lately.\"",
                    0, 0);
            }

            long tip = rng.ChancePermille(300) ? rng.Range(3, 6) : 0;
            if (tip > 0)
            {
                s.Cash += tip;
                s.Neighbours.TipsEarned += tip;
            }

            string chatter = PickSubscriberChatter(s, c, rng);
            string line = tip > 0
                ? $"{lot.Resident}: \"{chatter} Here's ${tip} for a coffee on your round.\""
                : $"{lot.Resident}: \"{chatter}\"";
            return (true, line, tip, 0);
        }

        // Unconnected / NezTel resident
        string gripe = s.NezLots.Contains(lot.Id)
            ? "NezTel kept me on hold twenty minutes again just to hear a recorded flute."
            : "Still waiting on a proper line for the house — hear your teal van moves faster than the monopoly.";
        return (true, $"{lot.Resident}: \"{gripe}\" (R to pitch TELO)", 0, 0);
    }

    public static (bool Ok, bool Won, string Line) Pitch(GameState s, ContentDb c, LotDef lot)
    {
        ResetIfNewDay(s);
        if (!CanPitch(s, c, lot))
            return (false, false, $"{lot.Resident} smiles: \"Let's talk another day.\"");

        s.Neighbours.PitchedToday.Add(lot.Id);
        int pct = PitchChancePct(s, c, lot);
        var rng = new DetRng(DetRng.Derive(s.Seed, $"neighbour:pitch:{s.Day}:{lot.Id}"));
        bool won = rng.Range(0, 100) < pct;

        if (!won)
        {
            string[] gentleNos =
            {
                "\"Tempting! Let me talk it over at tea tonight.\"",
                "\"Give me a week or two — I'll watch how the neighbours get on.\"",
                "\"Maybe after the next paper ad reminds me!\"",
            };
            return (true, false, $"{lot.Resident}: {gentleNos[rng.Range(0, gentleNos.Length)]} ({pct}% odds)");
        }

        s.Neighbours.PavementSignups++;

        // Avoid breaking hard caps, Nez lots, or already-signed household invariants
        bool canDirectlySign = Growth.IsReady(s, lot)
            && !s.NezLots.Contains(lot.Id)
            && TownRules.HouseholdOf(s, lot.Id).Status != HouseholdStatus.Signed
            && !Net.SwitchRules.AtHardCap(s, c)
            && (lot.NeedsProject is null || s.ProjectsDone.Contains(lot.NeedsProject));

        if (canDirectlySign)
        {
            var cust = TownRules.SignUp(s, lot, "pavement chat");
            s.Emit(EventKind.Milestone, $"Pavement signup! {cust.Name} agreed to join TELO at ${lot.Fee}/mo.", lot.Id);
            return (true, true, $"{lot.Resident}: \"You know what? Put us down for a line at ${lot.Fee}/mo!\"");
        }

        // Otherwise award a clean referral/goodwill bonus without violating house gates
        s.Cash += ReferralBonus;
        TownRules.HouseholdOf(s, lot.Id).Goodwill += 150;
        s.Emit(EventKind.Milestone, $"Pavement lead! {lot.Resident} passed on a referral (+${ReferralBonus}).", lot.Id);
        return (true, true, $"{lot.Resident}: \"We're keen — saved your card and tipped you ${ReferralBonus} for the lead!\"");
    }

    private static string PickSubscriberChatter(GameState s, ContentDb c, DetRng rng)
    {
        var pool = new List<string>
        {
            "Clear as a bell all week — best thing on Main Street.",
            "Heard the milk float nearly raced your van past the corner bakery.",
        };
        if (StormRules.Tonight(s, c))
            pool.Add("Wireless reckons a real westerly gale tonight — hope the poles hold.");
        if (Clock.Weekday(s.Day) == DayOfWeek.Saturday)
            pool.Add("Scones are flying off the stall at the Saturday market today.");
        if (TownInvestRules.Has(s, "invest.planters"))
            pool.Add("Those flower planters you funded make the walk down to the shop lovely.");
        if (TownInvestRules.Has(s, "invest.wrenfold-fc"))
            pool.Add("Half the village cheered when they spotted the TELO board by the goalposts!");
        if (ContractRules.OpenTenders(s).Count > 0)
            pool.Add("Word around the square is a local business is taking telecom bids this week.");
        if (FestivalRules.Active(s) is { } fest)
            pool.Add(FestivalRules.IsSponsored(s)
                ? $"Main Street looks magical with TELO's {fest.Name} lights up!"
                : $"Everyone's getting ready for the {fest.Name} ({fest.Dates}) — the bunting looks grand.");
        return pool[rng.Range(0, pool.Count)];
    }
}
