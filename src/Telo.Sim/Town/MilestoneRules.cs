using Telo.Sim.Content;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public sealed record MilestoneEntry(
    string Id,
    string Title,
    string Condition,
    bool Earned,
    string Progress);

/// <summary>
/// Pure derived Empire Milestones (RICH4): 12 cross-era achievements read cleanly from GameState
/// without adding extra save bloat. Displayed on Page 2 of the Founder's Bank Ledger.
/// </summary>
public static class MilestoneRules
{
    public const int Total = 12;

    public static IReadOnlyList<MilestoneEntry> Evaluate(GameState s, ContentDb c)
    {
        int live = s.LiveSubscribers;
        int totalSubs = s.TotalSubscribers;
        int staff = s.StaffMembers.Count;
        int loans = s.Finance?.LoansRepaid ?? 0;
        bool ad = (s.Finance?.AdPaidWeek ?? -1) >= 0;
        int civic = s.TownInvest?.Owned.Count ?? 0;
        int slas = s.Contracts?.Completed.Count ?? 0;
        int fixes = s.StreetFaultsFixed + s.FaultsFixed;
        int quests = s.Quests.Values.Count(q => q.Stage == QuestStage.Done);
        bool halden = s.Migration?.Completed == true;
        int masts = s.Mobile?.CommissionedMasts.Count ?? 0;
        int sats = s.Orbit?.SatellitesLaunched ?? 0;

        return new MilestoneEntry[]
        {
            new("first-line",    "First Line Live",       "Connect 1 subscriber line",            live >= 1,         $"{Math.Min(live, 1)}/1"),
            new("twenty-five",   "Twenty-Five Strong",    "Reach 25 total subscribers",           totalSubs >= 25,   $"{Math.Min(totalSubs, 25)}/25"),
            new("employer",      "Town Employer",         "Hire your first staff member",         staff >= 1,        $"{Math.Min(staff, 1)}/1"),
            new("debt-free",     "Debt-Free Founder",     "Repay a bank credit line",             loans >= 1,        $"{Math.Min(loans, 1)}/1"),
            new("advertiser",    "Front-Page Advertiser", "Run a Chronicle front-page ad",        ad,                ad ? "1/1" : "0/1"),
            new("civic",         "Civic Benefactor",      "Fund 2 town civic investments",        civic >= 2,        $"{Math.Min(civic, 2)}/2"),
            new("commercial",    "Commercial Anchor",     "Complete 2 commercial SLA tenders",    slas >= 2,         $"{Math.Min(slas, 2)}/2"),
            new("street-legend", "Street Legend",         "Fix 5 customer or street faults",      fixes >= 5,        $"{Math.Min(fixes, 5)}/5"),
            new("quests",        "Strange Job Collector", $"Complete 10/{c.Quests.Count} strange jobs", quests >= 10, $"{Math.Min(quests, 10)}/10"),
            new("halden",        "Halden Core Lit",       "Finish Migration Night to Halden",     halden,            halden ? "1/1" : "0/1"),
            new("cellular",      "Valley Cellular",       "Commission 3 hilltop mobile masts",    masts >= 3,        $"{Math.Min(masts, 3)}/3"),
            new("orbital",       "Orbital Pioneer",       "Launch your first TELO satellite",     sats >= 1,         $"{Math.Min(sats, 1)}/1"),
        };
    }

    public static int EarnedCount(GameState s, ContentDb c) => Evaluate(s, c).Count(m => m.Earned);
}
