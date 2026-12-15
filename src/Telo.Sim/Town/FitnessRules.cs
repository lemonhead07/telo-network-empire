using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public enum WorkoutStation { Treadmill, Barbell, Pullup, Plyo, Punchbag }

/// <summary>Persistent state for GYM1 (v48): Ironworks Gym workouts, permanent fitness XP, daily pump & Local Mile record.</summary>
public sealed class FitnessState
{
    public bool MembershipOwned { get; set; }
    /// <summary>Permanent fitness stats (0..100 each, never decay).</summary>
    public int CardioXp { get; set; }
    public int StrengthXp { get; set; }
    public int GripXp { get; set; }
    public int AgilityXp { get; set; }
    /// <summary>Sets completed on LastWorkoutDay (max 2 rewarded sets/day so workouts stay snappy & fun).</summary>
    public int LastWorkoutDay { get; set; } = -1;
    public int SetsToday { get; set; }
    /// <summary>Day the player got a Morning Pump (from gym set or daily stride milestone).</summary>
    public int PumpDay { get; set; } = -1;
    /// <summary>Day the player grabbed a hot pie/tea from Betty's Tea Van or Drover's Arms.</summary>
    public int SnackDay { get; set; } = -1;
    public int SnacksToday { get; set; }
    /// <summary>Lifetime metres walked/sprinted on foot (passively builds Cardio & Strength).</summary>
    public float MetresOnFoot { get; set; }
    /// <summary>Best Local Mile hill-sprint time in seconds (0 = not yet recorded; Lenny's record is 28.0s).</summary>
    public float LocalMileBestSec { get; set; }
    /// <summary>Current gym boombox tape index (0..2).</summary>
    public int BoomboxTrack { get; set; }
    public bool BoomboxOn { get; set; } = true;
}

/// <summary>
/// Pure simulation rules for GYM1 (Main Street Ironworks Gym + in-world Fitness Meter + Tea/Pie snacks + Local Mile).
/// Zero impact on existing Act 5 progression or cash bands until the player chooses to visit the gym.
/// </summary>
public static class FitnessRules
{
    public const long MembershipPrice = 25;
    public const long DropInFee = 3;
    public const long TeaSnackPrice = 4;
    public const int MaxSetsPerDay = 2;
    public const float LennysRecordSec = 28.0f;

    public static readonly string[] GymTracks = { "80s Aerobic Synth", "Ironworks Bassline", "Eastgate Mile Mix" };

    public static int TotalXp(GameState s) =>
        s.Fitness.CardioXp + s.Fitness.StrengthXp + s.Fitness.GripXp + s.Fitness.AgilityXp;

    /// <summary>Overall fitness tier 0..5 displayed on the gym chalkboard & digital wristwatch glance.</summary>
    public static int FitnessTier(GameState s) => TotalXp(s) switch
    {
        >= 320 => 5,
        >= 220 => 4,
        >= 140 => 3,
        >= 70 => 2,
        >= 20 => 1,
        _ => 0,
    };

    public static string RankTitle(GameState s) => FitnessTier(s) switch
    {
        5 => "Planet Athlete",
        4 => "Iron Linesman",
        3 => "Pole Climber",
        2 => "Street Runner",
        1 => "Steady Walker",
        _ => "Desk Jockey",
    };

    public static bool HasPumpToday(GameState s) => s.Fitness.PumpDay == s.Day;
    public static bool HasSnackToday(GameState s) => s.Fitness.SnackDay == s.Day;
    public static bool BeatLenny(GameState s) => s.Fitness.LocalMileBestSec > 0.5f && s.Fitness.LocalMileBestSec < LennysRecordSec;

    public static int SetsRemainingToday(GameState s) =>
        s.Fitness.LastWorkoutDay == s.Day ? Math.Max(0, MaxSetsPerDay - s.Fitness.SetsToday) : MaxSetsPerDay;

    public static (bool Ok, string Message) BuyMembership(GameState s)
    {
        if (s.Fitness.MembershipOwned) return (false, "Your name is already pinned on the Ironworks membership board.");
        if (s.Cash < MembershipPrice) return (false, $"Need ${MembershipPrice} for lifetime Ironworks Gym membership.");
        s.Cash -= MembershipPrice;
        s.Fitness.MembershipOwned = true;
        s.Emit(EventKind.Milestone, $"Joined Ironworks Gym (${MembershipPrice}) — free daily training & PB tracking.", "gym.member");
        return (true, "Welcome to Ironworks Gym! Your punch-card is pinned to the chalkboard.");
    }

    public static (bool Ok, string Message) DoSet(GameState s, WorkoutStation station)
    {
        var f = s.Fitness;
        if (f.LastWorkoutDay != s.Day) { f.LastWorkoutDay = s.Day; f.SetsToday = 0; }
        bool gymUpgraded = TownInvestRules.Has(s, "invest.gym-kit");
        bool freeAccess = f.MembershipOwned || gymUpgraded;
        if (f.SetsToday >= MaxSetsPerDay)
            return (false, "Two solid sets done today — rest those muscles till tomorrow morning.");

        if (!freeAccess)
        {
            if (s.Cash < DropInFee) return (false, $"Drop-in tin takes ${DropInFee} (or join on the chalkboard for ${MembershipPrice}).");
            s.Cash -= DropInFee;
        }

        int gain = gymUpgraded ? 18 : 12;
        string statName;
        switch (station)
        {
            case WorkoutStation.Treadmill:
                f.CardioXp = Math.Min(100, f.CardioXp + gain);
                statName = $"Cardio {f.CardioXp}/100 (faster sprint)";
                break;
            case WorkoutStation.Barbell:
                f.StrengthXp = Math.Min(100, f.StrengthXp + gain);
                statName = $"Strength {f.StrengthXp}/100 (jog with heavy ladders/drums)";
                break;
            case WorkoutStation.Pullup:
                f.GripXp = Math.Min(100, f.GripXp + gain);
                statName = $"Grip {f.GripXp}/100 (faster climbs & work holds)";
                break;
            case WorkoutStation.Plyo:
                f.AgilityXp = Math.Min(100, f.AgilityXp + gain);
                statName = $"Agility {f.AgilityXp}/100 (higher jumps & longer slides)";
                break;
            default: // Punchbag: all-round conditioning
                int split = gain / 2;
                f.CardioXp = Math.Min(100, f.CardioXp + split);
                f.GripXp = Math.Min(100, f.GripXp + split);
                statName = $"Cardio {f.CardioXp} / Grip {f.GripXp} (punchbag conditioning)";
                break;
        }

        f.SetsToday++;
        f.PumpDay = s.Day;
        string feeNote = freeAccess ? "" : $" (${DropInFee} in the tin)";
        return (true, $"Set complete{feeNote}! {statName} · Morning Pump active ({RankTitle(s)}).");
    }

    /// <summary>Passive fitness growth from walking/sprinting on the job — keeps movement rewarding without grinding.</summary>
    public static void RecordFootDistance(GameState s, float metres, bool carryingHeavy)
    {
        if (metres <= 0f) return;
        var f = s.Fitness;
        int prevBucket = (int)(f.MetresOnFoot / 250f);
        f.MetresOnFoot += metres;
        int nextBucket = (int)(f.MetresOnFoot / 250f);
        if (nextBucket > prevBucket)
        {
            int bumps = nextBucket - prevBucket;
            f.CardioXp = Math.Min(100, f.CardioXp + bumps);
            if (carryingHeavy) f.StrengthXp = Math.Min(100, f.StrengthXp + bumps);
        }
    }

    public static (bool Ok, string Message) BuyTeaOrPie(GameState s, string vendorName)
    {
        var f = s.Fitness;
        if (f.SnackDay != s.Day) { f.SnackDay = s.Day; f.SnacksToday = 0; }
        if (f.SnacksToday >= 2) return (false, "Full up on pies and builder's tea for today!");
        if (s.Cash < TeaSnackPrice) return (false, $"Need ${TeaSnackPrice} for a hot pie and mug of tea.");
        s.Cash -= TeaSnackPrice;
        f.SnacksToday++;
        f.SnackDay = s.Day;
        return (true, $"{vendorName}: piping hot meat pie & builder's tea (${TeaSnackPrice})! +8% sprint & snappy pace today.");
    }

    public static (bool NewBest, bool BeatLennyNow, string Message) RecordLocalMile(GameState s, float seconds)
    {
        if (seconds < 3f || seconds > 300f) return (false, false, "Sprint cancelled.");
        var f = s.Fitness;
        bool hadRecord = BeatLenny(s);
        bool newBest = f.LocalMileBestSec <= 0.1f || seconds < f.LocalMileBestSec;
        if (newBest) f.LocalMileBestSec = seconds;
        f.CardioXp = Math.Min(100, f.CardioXp + 6);
        f.AgilityXp = Math.Min(100, f.AgilityXp + 4);
        f.PumpDay = s.Day;

        bool beatNow = !hadRecord && BeatLenny(s);
        if (beatNow)
        {
            s.Emit(EventKind.Milestone, $"Beat Lenny's Local Mile record ({seconds:0.0}s vs {LennysRecordSec:0.0}s)! Trophy placed in your room.", "gym.trophy");
            return (true, true, $"NEW TOWN RECORD! {seconds:0.0}s beats Lenny's {LennysRecordSec:0.0}s! Brass trophy earned for your desk!");
        }
        if (newBest)
            return (true, false, $"Local Mile PB: {seconds:0.0}s! (Lenny's chalkboard record: {LennysRecordSec:0.0}s)");
        return (false, false, $"Local Mile finished in {seconds:0.0}s (PB: {f.LocalMileBestSec:0.0}s · Lenny: {LennysRecordSec:0.0}s).");
    }

    public static string CycleBoombox(GameState s)
    {
        var f = s.Fitness;
        if (!f.BoomboxOn) { f.BoomboxOn = true; }
        else { f.BoomboxTrack = (f.BoomboxTrack + 1) % GymTracks.Length; }
        return $"Gym boombox: \"{GymTracks[f.BoomboxTrack]}\".";
    }

    // ---- Pure movement & work multipliers combined cleanly with GearRules in GameRoot ----
    public static float SprintMultiplier(GameState s)
    {
        float m = 1f + (s.Fitness.CardioXp / 100f) * 0.14f;
        if (HasPumpToday(s)) m *= 1.06f;
        if (HasSnackToday(s)) m *= 1.05f;
        return m;
    }

    public static float CarryPaceBonus(GameState s) =>
        (s.Fitness.StrengthXp / 100f) * 0.24f;

    public static float HoldTimeMultiplier(GameState s)
    {
        float m = 1f - (s.Fitness.GripXp / 100f) * 0.12f;
        if (HasPumpToday(s)) m *= 0.95f;
        return MathF.Max(0.78f, m);
    }

    public static float JumpMultiplier(GameState s) =>
        1f + (s.Fitness.AgilityXp / 100f) * 0.22f;

    public static float SlideMultiplier(GameState s) =>
        1f + (s.Fitness.AgilityXp / 100f) * 0.24f;

    public static string ChalkboardSummary(GameState s)
    {
        var f = s.Fitness;
        string mile = f.LocalMileBestSec > 0.1f ? $"{f.LocalMileBestSec:0.0}s" : "--";
        string mem = (f.MembershipOwned || TownInvestRules.Has(s, "invest.gym-kit")) ? "MEMBER" : $"DROP-IN ${DropInFee} / JOIN ${MembershipPrice}";
        return $"IRONWORKS GYM  [{RankTitle(s).ToUpperInvariant()}]\n"
             + $"{mem}  ·  Sets left today: {SetsRemainingToday(s)}/{MaxSetsPerDay}\n"
             + $"CARDIO {f.CardioXp:00}  STRENGTH {f.StrengthXp:00}\n"
             + $"GRIP   {f.GripXp:00}  AGILITY  {f.AgilityXp:00}\n"
             + $"LOCAL MILE PB: {mile}  (LENNY: {LennysRecordSec:0.0}s)\n"
             + $"ON FOOT: {f.MetresOnFoot / 1000f:0.00} km" + (HasPumpToday(s) ? "  ·  PUMP ACTIVE" : "");
    }
}
