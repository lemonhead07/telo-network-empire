using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>Persistent state for ALIVE1 (v48): roadside salvage finds, street cabinet micro-fixes, ringing phone boxes & pub dog.</summary>
public sealed class StreetLifeState
{
    public HashSet<string> CollectedCrates { get; set; } = new();
    public HashSet<string> LatchedCabinets { get; set; } = new();
    public HashSet<string> BenchesVisited { get; set; } = new();
    public HashSet<string> NoticesRead { get; set; } = new();
    public int PhoneBoxLastDay { get; set; } = -1;
    public int PhoneBoxCallsAnswered { get; set; }
    public int DogPatDay { get; set; } = -1;
    public int DogPats { get; set; }
}

/// <summary>
/// Pure simulation rules for ALIVE1 ("Things on the Way"):
/// Ringing red phone boxes, roadside salvage crates, loose street junction cabinets, Barnaby the pub dog,
/// community noticeboards, and scenic lookout benches. All deterministic via DetRng; zero impact unless interacted with.
/// </summary>
public static class StreetLifeRules
{
    public static bool IsPhoneBoxRinging(GameState s) =>
        s.StreetLife.PhoneBoxLastDay != s.Day && s.ActIndex <= 3;

    public static (bool Ok, string Message) AnswerPhoneBox(GameState s)
    {
        if (s.StreetLife.PhoneBoxLastDay == s.Day)
            return (false, "Dial tone humming quietly — nothing rattling in the coin chute today.");

        s.StreetLife.PhoneBoxLastDay = s.Day;
        s.StreetLife.PhoneBoxCallsAnswered++;
        var rng = new DetRng(DetRng.Derive(s.Seed, $"phonebox:{s.Day}:{s.StreetLife.PhoneBoxCallsAnswered}"));
        int roll = rng.Next(3);
        if (roll == 0)
        {
            long coins = 3 + rng.Next(4); // $3..$6
            s.Cash += coins;
            return (true, $"Cleared a jammed coin return — ${coins} in warm coins clattered into your palm!");
        }
        if (roll == 1)
        {
            foreach (var c in s.Customers.Where(c => c.Live))
                c.Satisfaction = Math.Min(100, c.Satisfaction + 1);
            s.Fitness.GripXp = Math.Min(100, s.Fitness.GripXp + 2);
            return (true, "Wrong number from Kettle Cross asking for the baker — you pointed them right. Town mood +1!");
        }
        long tip = 5;
        s.Cash += tip;
        return (true, $"Anonymous caller left a tip about spare copper by the east verge (and left ${tip} in the tray)!");
    }

    public static (bool Ok, string Message) CollectSalvageCrate(GameState s, string crateId)
    {
        if (s.StreetLife.CollectedCrates.Contains(crateId))
            return (false, "Crate already picked clean.");

        s.StreetLife.CollectedCrates.Add(crateId);
        var rng = new DetRng(DetRng.Derive(s.Seed, $"crate:{crateId}"));
        if (GearRules.Has(s, "room.workbench") && s.Gear.SalvageQueue < GearRules.MaxSalvageQueue && rng.Next(2) == 0)
        {
            s.Gear.SalvageQueue++;
            return (true, $"Roadside salvage crate! Stashed a repairable modem chassis on your workshop bench ({s.Gear.SalvageQueue} waiting).");
        }
        long copper = 12 + rng.Next(9); // $12..$20
        s.Cash += copper;
        s.Fitness.StrengthXp = Math.Min(100, s.Fitness.StrengthXp + 3);
        return (true, $"Roadside salvage crate! Coiled copper offcuts & spare handsets worth ${copper} (+Strength).");
    }

    public static (bool Ok, string Message) LatchLooseCabinet(GameState s, string cabId)
    {
        if (s.StreetLife.LatchedCabinets.Contains(cabId))
            return (false, "Cabinet door already latched tight and cone stood upright.");

        s.StreetLife.LatchedCabinets.Add(cabId);
        s.Cash += 6;
        s.Fitness.GripXp = Math.Min(100, s.Fitness.GripXp + 4);
        foreach (var c in s.Customers.Where(c => c.Live))
            c.Satisfaction = Math.Min(100, c.Satisfaction + 1);
        return (true, "Latched the street cabinet shut & righted the cone before the rain got in (+$6 council tidy, +Grip, town mood +1).");
    }

    public static (bool Ok, string Message) PatPubDog(GameState s)
    {
        bool firstToday = s.StreetLife.DogPatDay != s.Day;
        s.StreetLife.DogPatDay = s.Day;
        s.StreetLife.DogPats++;
        if (firstToday) s.Fitness.PumpDay = s.Day;
        return (true, firstToday
            ? $"Barnaby thumps his tail against the Drover's Arms porch! Morning spirits lifted ({s.StreetLife.DogPats} pats)."
            : "Barnaby leans happily into your boots and wags his red neckerchief.");
    }

    public static (bool Ok, string Message) RestAtBench(GameState s, string benchId, string viewName)
    {
        bool first = s.StreetLife.BenchesVisited.Add(benchId);
        if (first) s.Fitness.CardioXp = Math.Min(100, s.Fitness.CardioXp + 3);
        s.Fitness.PumpDay = s.Day;
        return (true, first
            ? $"Caught your breath overlooking {viewName} ({s.StreetLife.BenchesVisited.Count} viewpoints discovered · +Cardio & refreshed!)."
            : $"A quiet minute on the bench overlooking {viewName}. Feeling fresh for the road.");
    }

    public static string ReadNoticeboard(GameState s, string boardId, string placeName)
    {
        s.StreetLife.NoticesRead.Add(boardId);
        string[] tips =
        {
            $"{placeName} Board: \"Ironworks Gym on Main Street — beat Lenny's 28s Local Mile for the brass cup!\"",
            $"{placeName} Board: \"Betty's Tea & Pies van serving hot meat pies & builder's tea ($4) on Main Street.\"",
            $"{placeName} Board: \"Council notice: loose street junction boxes reported along country roads — $6 tidy bounty.\"",
            $"{placeName} Board: \"Abandoned copper & old handsets spotted in roadside crates near the farm and harbour.\"",
            $"{placeName} Board: \"Drover's Arms pub dog Barnaby loves visitors at Kettle Cross.\"",
            $"{placeName} Board: \"Community civic fund open — press R here to sponsor town upgrades & billboards!\"",
        };
        var rng = new DetRng(DetRng.Derive(s.Seed, $"notice:{boardId}:{s.Day}"));
        return tips[rng.Next(tips.Length)];
    }
}
