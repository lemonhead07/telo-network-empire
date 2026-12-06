using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>
/// Old towns (DP6, D74; `DEPTH.md` R4, R1). Each town a project opened is on a step of the modem ladder (its reward's
/// <see cref="ProjectRewardDef.Generation"/>: Millbrook and the Farland coast on dial-up, Easthaven and Farland city on broadband).
/// When the newest step has been out a month and a town is two steps behind (dial-up once broadband comes), it is restless:
/// NezTel leaflets it, and each week a share of its lines goes to NezTel and none sign back, until you build its upgrade (an
/// optional project at its exchange, <see cref="ProjectDef.Upgrades"/>). Upgraded, its lines pay more and the lost ones come back
/// slowly by word of mouth. Which town first, and now or after the next build, is yours to choose.
/// </summary>
public static class OldTowns
{
    /// <summary>A restless town loses this share of its full size each week (thousandths; at least one line).</summary>
    public const int LostPerWeekPermille = 40;

    /// <summary>The towns your projects opened that have been built.</summary>
    public static IEnumerable<ProjectDef> Towns(GameState s, ContentDb c) =>
        c.Projects.Where(p => p.Reward.Region > 0 && p.Upgrades is null && ProjectRules.Done(s, p.Id));

    /// <summary>The upgrade project for a town, if it has one.</summary>
    public static ProjectDef? UpgradeOf(ContentDb c, ProjectDef town) => c.Projects.FirstOrDefault(p => p.Upgrades == town.Id);

    /// <summary>The town's step on the ladder: its own, or its built upgrade's.</summary>
    public static int Generation(GameState s, ContentDb c, ProjectDef town) =>
        c.Projects.Where(p => p.Upgrades == town.Id && ProjectRules.Done(s, p.Id)).Select(p => p.Reward.Generation).Append(town.Reward.Generation).Max();

    /// <summary>What each of its lines pays a month more, from built upgrades.</summary>
    public static long FeeRise(GameState s, ContentDb c, ProjectDef town) =>
        c.Projects.Where(p => p.Upgrades == town.Id && ProjectRules.Done(s, p.Id)).Sum(p => p.Reward.FeeRise);

    /// <summary>How many steps behind the newest on sale the town is (0 before the ladder starts, or for a town with no step).</summary>
    public static int Behind(GameState s, ContentDb c, ProjectDef town) =>
        town.Reward.Generation <= 0 ? 0 : Math.Max(0, (Upgrades.Newest(s, c)?.Generation ?? 0) - Generation(s, c, town));

    /// <summary>Two behind with the newest out a month (as a house's restlessness, <see cref="Upgrades.Restless"/>).</summary>
    public static bool Restless(GameState s, ContentDb c, ProjectDef town) =>
        ProjectRules.Done(s, town.Id) && Behind(s, c, town) >= Upgrades.RestlessBehind
        && Upgrades.Newest(s, c) is { } top && s.Arrived.TryGetValue(top.Id, out int day) && s.Day - day >= Upgrades.RestlessAfterDays;

    /// <summary>The restless towns, the biggest first (they lose the most each week).</summary>
    public static IEnumerable<ProjectDef> RestlessTowns(GameState s, ContentDb c) =>
        Towns(s, c).Where(t => Restless(s, c, t)).OrderByDescending(t => s.RegionSigned.GetValueOrDefault(t.Id)).ThenBy(t => t.Id, StringComparer.Ordinal);

    /// <summary>
    /// Every day: a town that has just turned restless is leafleted by NezTel (once). Each week (the day the house ladder's
    /// restlessness is judged) a restless town loses a share of its lines.
    /// </summary>
    public static void Day(GameState s, ContentDb c)
    {
        foreach (var t in RestlessTowns(s, c).ToList())
        {
            if (s.Leafleted.Add(t.Id))
                s.Emit(EventKind.Defect, $"NezTel's leaflets are through every door in {t.Reward.RegionName}: \"Broadband is here!\" Your exchange there is still on dial-up. "
                    + (UpgradeOf(c, t) is { } up ? $"Each week some of {t.Reward.RegionName} will go to them until you build {up.Name}." : ""), t.Id);
            if (s.Day % 7 != 0) continue;
            int signed = s.RegionSigned.GetValueOrDefault(t.Id);
            int lost = Math.Min(signed, Math.Max(1, t.Reward.Region * LostPerWeekPermille / 1000));
            if (lost <= 0) continue;
            s.RegionSigned[t.Id] = signed - lost;
        }
    }

    /// <summary>The upgrade the "what next" line offers: the biggest restless town's, while it can be started or is under way.</summary>
    public static ProjectDef? Offer(GameState s, ContentDb c) =>
        RestlessTowns(s, c).Select(t => UpgradeOf(c, t)).OfType<ProjectDef>()
            .FirstOrDefault(u => !ProjectRules.Done(s, u.Id) && (ProjectRules.Started(s, u.Id) || ProjectRules.Available(s, c, u)));
}
