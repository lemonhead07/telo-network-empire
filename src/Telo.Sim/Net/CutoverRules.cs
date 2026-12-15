using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public sealed class CutoverLine
{
    public required string CustomerId { get; set; }
    public required string CableId { get; set; }
    public bool PreJumpered { get; set; }
    public bool Swung { get; set; }
    public bool DarkAfterSwing { get; set; }
    public bool Fixed { get; set; }
}

public sealed class CutoverState
{
    public bool Active { get; set; }
    public bool Completed { get; set; }
    public int WindowMinutes { get; set; } = 300;   // 01:00–06:00
    public int ElapsedMinutes { get; set; }
    public bool PlywoodKeepsakeEarned { get; set; }
    public List<CutoverLine> Lines { get; set; } = new();
}

/// <summary>
/// SB4: The proper steel frame & cutover night (THE_FRAME.md §6.4, first free update headliner).
/// Pre-jumper every live customer onto the new steel frame while the plywood frame still carries traffic,
/// then swing each cable tail across bay-by-bay in a 01:00–06:00 change window, testing and fixing any line
/// that stays dark before dawn. Old plywood strip goes on the keepsake shelf once done.
/// </summary>
public static class CutoverRules
{
    public static CutoverState Start(GameState s, IEnumerable<(string CustomerId, string CableId)> liveLines)
    {
        var c = s.FrameCutover;
        c.Active = true;
        c.Completed = false;
        c.ElapsedMinutes = 0;
        c.Lines = liveLines.Select(x => new CutoverLine { CustomerId = x.CustomerId, CableId = x.CableId }).ToList();
        s.Emit(EventKind.Milestone, $"Steel frame installed beside the plywood. Pre-jumper all {c.Lines.Count} live lines before Cutover Night.", "sb4");
        return c;
    }

    public static bool PreJumper(GameState s, string customerId)
    {
        var line = s.FrameCutover.Lines.FirstOrDefault(l => l.CustomerId == customerId);
        if (line is null || line.PreJumpered || line.Swung) return false;
        line.PreJumpered = true;
        return true;
    }

    /// <summary>Swing an entire cable bay from plywood onto the steel frame during the 01:00–06:00 window.</summary>
    public static int SwingBay(GameState s, string cableId, DetRng rng)
    {
        var bay = s.FrameCutover.Lines.Where(l => l.CableId == cableId && !l.Swung).ToList();
        if (bay.Count == 0) return 0;
        s.FrameCutover.ElapsedMinutes += 20;
        int darkCount = 0;
        foreach (var l in bay)
        {
            l.Swung = true;
            // Any line NOT pre-jumpered stays dark; pre-jumpered lines still have a small 10% loose-tail chance
            bool dark = !l.PreJumpered || rng.ChancePermille(100);
            l.DarkAfterSwing = dark;
            l.Fixed = !dark;
            if (dark) darkCount++;
        }
        CheckComplete(s);
        return darkCount;
    }

    /// <summary>Test & reseat a dark line on the steel frame before 06:00.</summary>
    public static bool FixDarkLine(GameState s, string customerId)
    {
        var line = s.FrameCutover.Lines.FirstOrDefault(l => l.CustomerId == customerId);
        if (line is null || !line.Swung || !line.DarkAfterSwing || line.Fixed) return false;
        line.Fixed = true;
        line.DarkAfterSwing = false;
        s.FrameCutover.ElapsedMinutes += 8;
        CheckComplete(s);
        return true;
    }

    private static void CheckComplete(GameState s)
    {
        var c = s.FrameCutover;
        if (c.Completed || c.Lines.Count == 0) return;
        if (c.Lines.All(l => l.Swung && l.Fixed))
        {
            c.Completed = true;
            c.Active = false;
            c.PlywoodKeepsakeEarned = true;
            bool onTime = c.ElapsedMinutes <= c.WindowMinutes;
            s.Emit(EventKind.Milestone, onTime
                ? "Cutover complete before 06:00! Every lamp lit on the steel frame; the old plywood strip goes on the keepsake shelf."
                : "Cutover finished past 06:00 — a few early callers noticed, nobody left. The plywood strip goes on the shelf.", "sb4");
        }
    }
}
