using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public sealed class RecordDrift
{
    public required string CustomerId { get; set; }
    public int RecordedPair { get; set; }
    public int ActualPair { get; set; }
    public int DriftedDay { get; set; }
    public bool Audited { get; set; }
}

/// <summary>
/// RC1: Records that drift (JOB_CHAINS.md §3.5 — the Keep-track chain).
/// Delegated staff work at 85% accuracy occasionally writes the wrong pair number onto the paper line plan.
/// Drifted records leave pencil crosses on the plan and mislead fault lookups until a quiet-afternoon
/// records audit walk tones out the true pair and tidies the ledger.
/// </summary>
public static class RecordsAudit
{
    public static bool RecordStaffWrite(GameState s, string customerId, int actualPair, int accuracyPermille, DetRng rng)
    {
        if (rng.ChancePermille(accuracyPermille)) return true;
        int wrongPair = actualPair + (rng.ChancePermille(500) ? 1 : -1);
        if (wrongPair < 1) wrongPair = actualPair + 2;
        s.RecordDrifts.RemoveAll(d => d.CustomerId == customerId);
        s.RecordDrifts.Add(new RecordDrift
        {
            CustomerId = customerId,
            RecordedPair = wrongPair,
            ActualPair = actualPair,
            DriftedDay = s.Day,
        });
        return false;
    }

    /// <summary>What pair the paper line plan CLAIMS this customer is on (may differ from reality if drifted!).</summary>
    public static int RecordedPairOf(GameState s, string customerId, int truePair) =>
        s.RecordDrifts.FirstOrDefault(d => d.CustomerId == customerId && !d.Audited)?.RecordedPair ?? truePair;

    public static int OpenDriftCount(GameState s) => s.RecordDrifts.Count(d => !d.Audited);

    /// <summary>Audit one customer's pair on a quiet afternoon with tone & probe, clearing the pencil cross.</summary>
    public static bool AuditCustomer(GameState s, string customerId)
    {
        var drift = s.RecordDrifts.FirstOrDefault(d => d.CustomerId == customerId && !d.Audited);
        if (drift is null) return false;
        drift.Audited = true;
        drift.RecordedPair = drift.ActualPair;
        s.Emit(EventKind.Info, $"Records audit: corrected pair {drift.ActualPair} on the line plan.", customerId);
        return true;
    }

    /// <summary>Run a full audit walk over all open drifted records (can be delegated to staff later).</summary>
    public static int AuditAll(GameState s)
    {
        int fixedCount = 0;
        foreach (var d in s.RecordDrifts.Where(x => !x.Audited).ToList())
            if (AuditCustomer(s, d.CustomerId)) fixedCount++;
        return fixedCount;
    }
}
