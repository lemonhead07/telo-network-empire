using Telo.Sim.World;

namespace Telo.Sim.Net;

public enum GradeOfService { Tight1Pct, Standard5Pct, Budget10Pct }

public sealed record BusyHourReport(
    double PeakErlangs,
    int CurrentTrunks,
    double BlockingProbability,
    int RecommendedTrunks,
    GradeOfService Target);

/// <summary>
/// BH1: The Busy Hour (JOB_CHAINS.md §3.4 — the Carry chain).
/// Measures 7 p.m. peak traffic in Erlangs, computes blocking probability with exact Erlang-B recurrence,
/// and sizes the trunks/lines-in needed for a chosen Grade of Service (1%, 5%, or 10% busy tones).
/// </summary>
public static class BusyHourRules
{
    public static double TargetBlocking(GradeOfService gos) => gos switch
    {
        GradeOfService.Tight1Pct => 0.01,
        GradeOfService.Standard5Pct => 0.05,
        GradeOfService.Budget10Pct => 0.10,
        _ => 0.05,
    };

    /// <summary>Exact Erlang-B blocking probability B(N, A) via stable iterative recurrence (pure math, deterministic).</summary>
    public static double ErlangB(int trunks, double erlangs)
    {
        if (erlangs <= 0) return 0.0;
        if (trunks <= 0) return 1.0;
        double invB = 1.0;
        for (int n = 1; n <= trunks; n++)
            invB = 1.0 + invB * n / erlangs;
        return 1.0 / invB;
    }

    /// <summary>Minimum trunks needed to keep busy-hour blocking at or below <paramref name="maxBlocking"/>.</summary>
    public static int SizeTrunks(double erlangs, double maxBlocking)
    {
        if (erlangs <= 0) return 1;
        int n = 1;
        while (n < 500 && ErlangB(n, erlangs) > maxBlocking) n++;
        return n;
    }

    /// <summary>7 p.m. busy-hour traffic load in Erlangs (0.12 Erlang per local subscriber + 0.06 per regional line).</summary>
    public static double PeakErlangs(GameState s) =>
        Math.Round(s.LiveSubscribers * 0.12 + s.RegionSubscribers * 0.06, 2);

    public static BusyHourReport Evaluate(GameState s, GradeOfService target = GradeOfService.Standard5Pct)
    {
        double a = PeakErlangs(s);
        int trunks = Math.Max(1, BoardRules.Home(s).LinesIn);
        double b = ErlangB(trunks, a);
        int rec = SizeTrunks(a, TargetBlocking(target));
        return new BusyHourReport(a, trunks, Math.Round(b, 4), rec, target);
    }
}
