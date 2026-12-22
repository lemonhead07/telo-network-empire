using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Work;

/// <summary>Persistent state for RICH2 Crew Craft Ranks &amp; Weekly Bakery Treat (v56).</summary>
public sealed class CrewMoraleState
{
    public Dictionary<string, int> JobsDone { get; set; } = new(StringComparer.Ordinal);
    public int TreatWeek { get; set; } = -1;
    public int TreatsBought { get; set; }
}

/// <summary>
/// Pure simulation rules for staff craft progression &amp; Friday morale treats (RICH2, saves v56):
/// - Apprentice (&lt;8 jobs), Journeyman (8–19, +4% accuracy), Master (20+, +7% accuracy).
/// - Weekly $30 Bakery Doughnut Round grants +5% crew accuracy and +3 customer satisfaction on staff jobs.
/// Never consumes RNG; completely zero-impact until staff complete jobs or player buys a treat.
/// </summary>
public static class CrewMoraleRules
{
    public const long TreatCost = 30;
    public const int TreatAccuracyBonus = 50; // permille (+5%)
    public const int JourneymanThreshold = 8;
    public const int MasterThreshold = 20;

    public static int JobsBy(GameState s, string staffId) =>
        s.CrewMorale?.JobsDone.GetValueOrDefault(staffId, 0) ?? 0;

    public static string RankName(int jobsDone) => jobsDone switch
    {
        >= MasterThreshold => "Master",
        >= JourneymanThreshold => "Journeyman",
        _ => "Apprentice",
    };

    public static int RankAccuracyBonus(int jobsDone) => jobsDone switch
    {
        >= MasterThreshold => 70,
        >= JourneymanThreshold => 40,
        _ => 0,
    };

    public static bool HasTreatThisWeek(GameState s) =>
        s.CrewMorale is not null && s.CrewMorale.TreatWeek == s.Day / 7;

    public static int EffectiveAccuracyPermille(GameState s, StaffMember m)
    {
        int bonus = RankAccuracyBonus(JobsBy(s, m.Id)) + (HasTreatThisWeek(s) ? TreatAccuracyBonus : 0);
        return Math.Min(980, m.AccuracyPermille + bonus);
    }

    public static void RecordJobDone(GameState s, string staffId)
    {
        s.CrewMorale ??= new();
        s.CrewMorale.JobsDone[staffId] = s.CrewMorale.JobsDone.GetValueOrDefault(staffId, 0) + 1;
    }

    public static (bool Ok, string Message) BuyCrewTreat(GameState s)
    {
        s.CrewMorale ??= new();
        if (s.StaffMembers.Count == 0)
            return (false, "Hire a technician first before ordering Friday doughnuts!");
        if (HasTreatThisWeek(s))
            return (false, "Crew already has a fresh box from Mavis's Bakery this week.");
        if (s.Cash < TreatCost)
            return (false, $"Need ${TreatCost} for a crew doughnut box.");

        s.Cash -= TreatCost;
        s.CrewMorale.TreatWeek = s.Day / 7;
        s.CrewMorale.TreatsBought++;
        s.Emit(EventKind.Milestone,
            $"Bought Friday bakery treats (${TreatCost}) for your crew: +5% accuracy & +3 satisfaction on staff jobs this week!",
            "crew-treat");
        return (true, $"Doughnut run done (${TreatCost})! Crew morale soaring (+5% accuracy all week).");
    }
}
