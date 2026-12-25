using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Minigames.Install;
using Telo.Sim.World;

namespace Telo.Sim.Town;

/// <summary>What the customer could see when they looked the job over (IN3): never what's in the wall.</summary>
/// <param name="Skipped">Points of the standard the house needed that a customer can see were skipped (ids: clips, screw, staples),
/// each with the index of its defect in the outcome.</param>
public sealed record Seen(IReadOnlyList<(string Point, int Defect)> Skipped, bool Tested, int OvertimeMinutes);

/// <summary>
/// The job sheet (IN3, D76; `DEPTH.md` R10, R5): from the end of the first hour, the customer looks over what they can see and
/// signs your sheet with one to five stars and a line. Never what they can't see (a loose termination under the cover, a damp
/// box, a fault in the wall). A complaint about a skipped point is a callback: put it right before it breaks and the defect goes
/// and a star comes back. Stars set the new customer's mood a little and travel gently along their ties (Q25). Jory's sheets
/// go on the spike too. Nothing adds them up anywhere.
/// </summary>
public static class JobSheets
{
    /// <summary>The points a customer can see from their hall and their front path.</summary>
    public static readonly IReadOnlyList<string> Visible = new[] { "clips", "screw", "staples" };
    /// <summary>Over this many minutes past the soft clock, the afternoon has gone and they say so.</summary>
    public const int LateMinutes = 30;
    /// <summary>A callback: back to the spot with the toolbox, this many minutes on top of the point's own.</summary>
    public const int CallbackExtra = 10;
    /// <summary>The sheets kept on the spike (the oldest closed ones come off).</summary>
    public const int Kept = 40;

    private static readonly Dictionary<string, string> Complaint = new()
    {
        ["clips"] = "It sags over the window.",
        ["screw"] = "The socket wobbles when you plug the phone in.",
        ["staples"] = "The cable's loose along the skirting. The dog's had a go already.",
    };
    private static readonly Dictionary<string, string> Spot = new()
    {
        ["clips"] = "the clips down the wall",
        ["screw"] = "the socket's second screw",
        ["staples"] = "the staples along the skirting",
    };

    /// <summary>The verdict, pure: stars, the line, and the point a callback would put right (null: nothing to call back for).</summary>
    public static (int Stars, string Line, string? Callback, int Defect) Verdict(Seen seen)
    {
        int stars = 5 - seen.Skipped.Count - (seen.Tested ? 0 : 1) - (seen.OvertimeMinutes > LateMinutes ? 1 : 0);
        stars = Math.Clamp(stars, 1, 5);
        if (seen.Skipped.FirstOrDefault() is { Point: { } p } first) return (stars, Complaint[p], p, first.Defect);
        if (!seen.Tested) return (stars, "Never even tried the phone. It works, I suppose.", null, -1);
        if (seen.OvertimeMinutes > LateMinutes) return (stars, "Took all afternoon. Nice enough lad.", null, -1);
        return (stars, "Neat job. Didn't know you'd been.", null, -1);
    }

    /// <summary>The spot a callback goes to, in words ("the clips down the wall").</summary>
    public static string SpotOf(string point) => Spot.TryGetValue(point, out var w) ? w : point;

    public static bool Started(GameState s, ContentDb c) => Onboarding.Reached(s, c, OnboardingStep.Free);

    /// <summary>Your install signed off: the sheet, its callback (by the defect's id), the mood and the word along the ties.</summary>
    internal static JobSheet? SignYours(GameState s, ContentDb c, Customer cust, Seen seen, IReadOnlyList<string> defectIds)
    {
        if (!Started(s, c)) return null;
        var (stars, line, point, defect) = Verdict(seen);
        var sheet = new JobSheet
        {
            Id = s.NewId("sheet"), CustomerId = cust.Id, Day = s.Day, Stars = stars, Line = line,
            Callback = point, CallbackDefect = point is not null && defect >= 0 && defect < defectIds.Count ? defectIds[defect] : null,
            CallbackMinutes = point is not null ? InstallJob.Standard[InstallJob.StandardIndex(point)].Minutes + CallbackExtra : 0,
        };
        Add(s, c, cust, sheet);
        if (sheet.Stars == 5)
        {
            long bonus = CertificationRules.FiveStarJobBonus(s);
            if (bonus > 0) s.Cash += bonus;
        }
        return sheet;
    }

    /// <summary>A staff install's sheet: their own dice, from the seed (so nothing else moves); never a callback.</summary>
    internal static JobSheet? SignStaff(GameState s, ContentDb c, Customer cust, StaffMember m)
    {
        if (!Started(s, c)) return null;
        int roll = new DetRng(DetRng.Derive(s.Seed, $"sheet:{cust.Id}")).Range(0, 100);
        var (stars, line) = roll < 70 ? (5, "Quick and polite. Boots off at the door.")
            : roll < 95 ? (4, "Bit quick, but it works.") : (3, "Tracked mud right through the hall.");
        var sheet = new JobSheet { Id = s.NewId("sheet"), CustomerId = cust.Id, Day = s.Day, Stars = stars, Line = line, By = m.Name };
        Add(s, c, cust, sheet);
        return sheet;
    }

    private static void Add(GameState s, ContentDb c, Customer cust, JobSheet sheet)
    {
        s.Sheets.Add(sheet);
        while (s.Sheets.Count > Kept && s.Sheets.FirstOrDefault(x => !Open(s, x)) is { } old) s.Sheets.Remove(old);
        // stars set the new customer's mood a little, and travel gently along who they ring (Q25)
        cust.Satisfaction = Math.Clamp(cust.Satisfaction + (sheet.Stars - 4) * 4, 0, 100);
        int along = sheet.Stars == 5 ? 1 : sheet.Stars <= 2 ? -2 : 0;
        if (along != 0 && cust.LotId is { } lot)
            foreach (var t in Ties.Of(s, c, lot))
                if (TownRules.CustomerAt(s, t) is { Installed: true } friend) friend.Satisfaction = Math.Clamp(friend.Satisfaction + along, 0, 100);
    }

    /// <summary>A callback still worth making: not made, and its defect not yet broken.</summary>
    public static bool Open(GameState s, JobSheet sheet) =>
        !sheet.CalledBack && sheet.CallbackDefect is { } d && s.Defects.Any(x => x.Id == d);

    public static JobSheet? CallbackAt(GameState s, string lotId) =>
        s.Sheets.FirstOrDefault(x => Open(s, x) && s.Customers.FirstOrDefault(c => c.Id == x.CustomerId) is { Live: true } cust && cust.LotId == lotId);

    /// <summary>What the callback needs on site: the toolbox (staples, clips, a screw).</summary>
    public const Tools Needs = Tools.Toolbox;

    /// <summary>The callback made: the defect goes, a star comes back, and they're a little happier.</summary>
    public static bool CallBack(GameState s, string sheetId, Tools onSite)
    {
        if (s.Sheets.FirstOrDefault(x => x.Id == sheetId) is not { } sheet || !Open(s, sheet) || (onSite & Needs) != Needs) return false;
        s.Defects.RemoveAll(d => d.Id == sheet.CallbackDefect);
        sheet.CalledBack = true;
        sheet.Stars = Math.Min(5, sheet.Stars + 1);
        if (s.Customers.FirstOrDefault(c => c.Id == sheet.CustomerId) is { } cust)
        {
            cust.Satisfaction = Math.Min(100, cust.Satisfaction + 4);
            s.Emit(EventKind.Info, $"Back at {PeopleRules.WhereAt(null, cust)} to put right {SpotOf(sheet.Callback!)}. \"Didn't expect you back.\" Another star on the sheet.", cust.LotId);
        }
        return true;
    }
}
