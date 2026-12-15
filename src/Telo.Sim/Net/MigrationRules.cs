using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public sealed class MigrationServer
{
    public required string Id { get; set; }
    public required string Customer { get; set; }
    public bool Carried { get; set; }
    public bool Fastened { get; set; }
    public bool PowerA { get; set; }
    public bool PowerB { get; set; }
    public bool Patched { get; set; }
    public bool Lit { get; set; }
    public bool Late { get; set; }
    public bool SkippedScrew { get; set; }
}

public sealed class MigrationState
{
    public bool Started { get; set; }
    public bool Completed { get; set; }
    /// <summary>01:00–05:00 change window = 240 game minutes (before Sol opens his shop).</summary>
    public int WindowMinutes { get; set; } = 240;
    public int ElapsedMinutes { get; set; }
    public List<MigrationServer> Servers { get; set; } = new();
}

public sealed record FinaleReadiness(
    bool AllPinsDualHomed,
    bool CoreRackClean,
    bool GeneratorTestPassed,
    IReadOnlyList<string> DarkBoxes)
{
    public bool Ready => AllPinsDualHomed && CoreRackClean && GeneratorTestPassed;
}

/// <summary>
/// DC9b: Timed 01:00–05:00 Migration Night set piece (moving every hosting customer's server from the fish cold store
/// into Halden's Hall before Sol opens his shop) and the full Early Access Finale (live Sunday Generator Test +
/// throwing the Big Switch on the Pin Board). Soft clock — late servers cost goodwill, never a fail screen.
/// </summary>
public static class MigrationRules
{
    public const string FinaleExitText =
        "Every light on the board is on. For one night, nothing is broken. In the car park, a man from a phone shop is handing out leaflets for a phone with no buttons.";

    private static readonly (string Id, string Customer)[] ColdStoreServers =
    {
        ("srv-sol", "Sol's Electronics Web Page"),
        ("srv-bakery", "Eastgate Bakery"),
        ("srv-grain", "Millbrook Grain Exchange"),
        ("srv-press", "Harbour Press"),
        ("srv-ferry", "Farland Ferry Timetable"),
        ("srv-reading", "Wrenfold Reading Room"),
    };

    public static MigrationState EnsureStarted(GameState s)
    {
        var m = s.Migration;
        if (!m.Started)
        {
            m.Started = true;
            m.ElapsedMinutes = 0;
            if (m.Servers.Count == 0)
            {
                foreach (var (id, cust) in ColdStoreServers)
                    m.Servers.Add(new MigrationServer { Id = id, Customer = cust });
            }
            s.Emit(EventKind.Milestone, "01:00 — Migration Night begins. Move all 6 servers from the cold store to Halden before 05:00.", "proj-migration");
        }
        return m;
    }

    public static string ClockText(MigrationState m)
    {
        int totalMin = 60 + m.ElapsedMinutes;   // 01:00 = 60 min past midnight
        int h = (totalMin / 60) % 24, min = totalMin % 60;
        return $"{h:00}:{min:00}";
    }

    public static bool CarryServer(GameState s, string serverId)
    {
        var m = EnsureStarted(s);
        var srv = m.Servers.FirstOrDefault(x => x.Id == serverId);
        if (srv is null || srv.Carried) return false;
        srv.Carried = true;
        m.ElapsedMinutes += 10;
        return true;
    }

    public static bool FastenServer(GameState s, string serverId, bool rush = false)
    {
        var m = EnsureStarted(s);
        var srv = m.Servers.FirstOrDefault(x => x.Id == serverId);
        if (srv is null || !srv.Carried || srv.Fastened) return false;
        srv.Fastened = true;
        srv.SkippedScrew = rush;
        m.ElapsedMinutes += rush ? 3 : 8;
        if (rush)
            s.Defects.Add(new LatentDefect
            {
                Id = s.NewId("defect"), Kind = DefectKind.Hidden, SurfaceDay = s.Day + 14,
                Source = "migration", Text = $"rushed rack mounting screw on {srv.Customer}'s server",
            });
        return true;
    }

    public static bool PowerServer(GameState s, string serverId, bool feedB)
    {
        var m = EnsureStarted(s);
        var srv = m.Servers.FirstOrDefault(x => x.Id == serverId);
        if (srv is null || !srv.Fastened) return false;
        if (feedB) { if (srv.PowerB) return false; srv.PowerB = true; }
        else { if (srv.PowerA) return false; srv.PowerA = true; }
        m.ElapsedMinutes += 3;
        return true;
    }

    public static bool PatchServer(GameState s, string serverId)
    {
        var m = EnsureStarted(s);
        var srv = m.Servers.FirstOrDefault(x => x.Id == serverId);
        if (srv is null || !srv.Fastened || srv.Patched) return false;
        srv.Patched = true;
        m.ElapsedMinutes += 6;
        return true;
    }

    /// <summary>Bring up every carried, fastened, powered, patched server and check the 05:00 soft clock.</summary>
    public static int BringUpServers(GameState s)
    {
        var m = EnsureStarted(s);
        int newlyLit = 0;
        foreach (var srv in m.Servers)
        {
            if (srv.Lit || !srv.Fastened || !srv.Patched || !(srv.PowerA || srv.PowerB)) continue;
            srv.Lit = true;
            if (m.ElapsedMinutes > m.WindowMinutes) srv.Late = true;
            newlyLit++;
        }
        if (m.Servers.Count > 0 && m.Servers.All(x => x.Lit) && !m.Completed)
        {
            m.Completed = true;
            int late = m.Servers.Count(x => x.Late);
            if (late > 0)
            {
                // Soft clock penalty: late servers make live customers slightly grumpy, never a fail screen
                foreach (var c in s.Customers.Where(x => x.Live))
                    c.Satisfaction = Math.Max(10, c.Satisfaction - Math.Min(12, late * 2));
                s.Emit(EventKind.Milestone, $"Migration Night finished at {ClockText(m)} ({late} server{(late == 1 ? "" : "s")} came up after 05:00 — Sol noticed, nobody quit). The cold store goes back to fish.", "proj-migration");
            }
            else
            {
                s.Emit(EventKind.Milestone, $"Migration Night finished cleanly at {ClockText(m)} before dawn! Every server lit, and the cold store goes back to fish.", "proj-migration");
            }
        }
        return newlyLit;
    }

    /// <summary>Evaluate full Early Access finale readiness: dual-homed board, clean Core rack, and live Sunday Generator Test.</summary>
    public static FinaleReadiness CheckFinale(GameState s)
    {
        TopologyRules.EnsureBoard(s);
        var core = RackRules.EnsureCoreRack(s);

        bool dual = TopologyRules.AllDualHomed(s);
        bool clean = core.Powered && !core.Boxes.Any(b => Enumerable.Range(0, b.Ports.Count).Any(i => RackRules.PortLamp(core, b, i) == LampState.TwoTone));

        // Live generator test check without leaving mains pulled afterwards
        bool wasActive = core.GeneratorTestActive;
        var dark = RackRules.RunGeneratorTest(core, true);
        RackRules.RunGeneratorTest(core, wasActive);
        return new FinaleReadiness(dual, clean, dark.Count == 0, dark);
    }

    /// <summary>Run the live finale generator test and flip the Big Switch on the Pin Board.</summary>
    public static bool ThrowFinaleBigSwitch(GameState s)
    {
        var check = CheckFinale(s);
        if (!check.Ready) return false;
        s.Topology.BigSwitchThrown = true;
        s.Emit(EventKind.Milestone, FinaleExitText, "proj-dc-lit");
        return true;
    }
}
