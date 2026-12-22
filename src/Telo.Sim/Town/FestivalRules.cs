using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public enum FestivalKind
{
    None = 0,
    SpringFair = 1,
    MidsummerGala = 2,
    HarvestFete = 3,
    FrostFair = 4,
}

/// <summary>Persistent state for RICH5 Seasonal Town Festivals &amp; Main Street Lights (v59).</summary>
public sealed class FestivalState
{
    public HashSet<string> Sponsored { get; set; } = new(StringComparer.Ordinal);
    public int TotalSponsored { get; set; }
}

public sealed record FestivalDef(
    FestivalKind Kind,
    string Name,
    string Dates,
    string Blurb,
    string SponsorTask);

/// <summary>
/// Pure simulation rules for seasonal valley town festivals (RICH5, saves v59):
/// - Spring Blossom Fair (1–14 May), Midsummer Gala (1–14 Jul), Autumn Harvest Fete (1–14 Oct), Winter Frost Fair (15–31 Dec).
/// - Strictly opt-in: sponsoring costs $25 ($0 in God Mode) for +3 satisfaction across live customers.
/// - Zero impact on ScriptPlayerTests or Simulation._rng.
/// </summary>
public static class FestivalRules
{
    public const long SponsorCost = 25;
    public const int SponsorSatBoost = 3;

    public static readonly FestivalDef SpringFair = new(
        FestivalKind.SpringFair, "Spring Blossom Fair", "1–14 May",
        "Pastel bunting along Main Street and flower stalls in the square.",
        "String Blossom Fair PA speaker");

    public static readonly FestivalDef MidsummerGala = new(
        FestivalKind.MidsummerGala, "Midsummer Gala", "1–14 Jul",
        "Warm paper lanterns and bandstand music in the evening.",
        "Sponsor Gala PA & bandstand lamps");

    public static readonly FestivalDef HarvestFete = new(
        FestivalKind.HarvestFete, "Autumn Harvest Fete", "1–14 Oct",
        "Amber bunting, cider stalls and the county pumpkin weigh-in.",
        "Wire Harvest Fete stage lights");

    public static readonly FestivalDef FrostFair = new(
        FestivalKind.FrostFair, "Winter Frost Fair", "15–31 Dec",
        "Warm fairy lights draped lamp-to-lamp down Main Street.",
        "Light Main Street Christmas garlands");

    public static FestivalDef? Active(GameState s)
    {
        var d = s.Date.ToDate();
        return (d.Month, d.Day) switch
        {
            (5, >= 1 and <= 14) => SpringFair,
            (7, >= 1 and <= 14) => MidsummerGala,
            (10, >= 1 and <= 14) => HarvestFete,
            (12, >= 15 and <= 31) => FrostFair,
            _ => null,
        };
    }

    public static string SeasonKey(GameState s, FestivalKind k) => $"{s.WorldYear}:{k}";

    public static bool IsSponsored(GameState s)
    {
        var fest = Active(s);
        return fest is not null && s.Festivals?.Sponsored.Contains(SeasonKey(s, fest.Kind)) == true;
    }

    public static (bool Ok, string Message) Sponsor(GameState s)
    {
        s.Festivals ??= new();
        var fest = Active(s);
        if (fest is null)
            return (false, "No valley festival is active on today's calendar.");

        string key = SeasonKey(s, fest.Kind);
        if (s.Festivals.Sponsored.Contains(key))
            return (false, $"You already sponsored the {s.WorldYear} {fest.Name}!");

        long cost = DifficultyRules.IsGod(s) ? 0 : SponsorCost;
        if (s.Cash < cost)
            return (false, $"Need ${cost} to sponsor the {fest.Name}.");

        s.Cash -= cost;
        s.Festivals.Sponsored.Add(key);
        s.Festivals.TotalSponsored++;
        foreach (var c in s.Customers.Where(c => c.Live))
            c.Satisfaction = Math.Min(100, c.Satisfaction + SponsorSatBoost);

        s.Emit(EventKind.Milestone,
            $"Sponsored the {s.WorldYear} {fest.Name} (${cost})! {fest.SponsorTask} — +{SponsorSatBoost} satisfaction across live lines.",
            $"festival:{fest.Kind}");
        return (true, $"Sponsored {fest.Name}! Main Street lights up (+{SponsorSatBoost} sat).");
    }
}
