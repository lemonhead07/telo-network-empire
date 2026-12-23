using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Work;

public enum UpgradeResult { Ok, AtFinalStage, NeedsAct, NeedsSubscribers, NeedsEntry, NotEnoughCash, UnknownWork }

/// <summary>
/// Earned automation — the engine of "the gameplay slowly changes as you play".
/// Every kind of work climbs Manual → Delegated → Automated, and its interface climbs Paper → Dashboard.
/// The player stops doing a verb with their hands only after paying for the people/software that replace them.
/// </summary>
public static class WorkRules
{
    public static WorkStageDef Current(GameState s, ContentDb c, string workId) =>
        Net.FinaleRules.IsBlackoutActive(s)
            ? c.Work[workId].Stages[0]
            : c.Work[workId].Stages[Math.Min(s.WorkStage.GetValueOrDefault(workId), c.Work[workId].Stages.Count - 1)];

    public static WorkStageDef? Next(GameState s, ContentDb c, string workId)
    {
        var stages = c.Work[workId].Stages;
        int i = s.WorkStage.GetValueOrDefault(workId) + 1;
        return i < stages.Count ? stages[i] : null;
    }

    public static UpgradeResult CanUpgrade(GameState s, ContentDb c, string workId)
    {
        if (!c.Work.ContainsKey(workId)) return UpgradeResult.UnknownWork;
        var next = Next(s, c, workId);
        if (next is null) return UpgradeResult.AtFinalStage;
        if (s.ActIndex < next.RequiresAct) return UpgradeResult.NeedsAct;
        if (s.LiveSubscribers < next.RequiresSubscribers) return UpgradeResult.NeedsSubscribers;
        if (next.RequiresEntry is { } e && s.Entries.GetValueOrDefault(e) is not (EntryStatus.Recalled or EntryStatus.Drifting))
            return UpgradeResult.NeedsEntry;
        if (s.Cash < next.Cost) return UpgradeResult.NotEnoughCash;
        return UpgradeResult.Ok;
    }

    public static UpgradeResult Upgrade(GameState s, ContentDb c, string workId)
    {
        var r = CanUpgrade(s, c, workId);
        if (r != UpgradeResult.Ok) return r;
        var next = Next(s, c, workId)!;
        s.Cash -= next.Cost;
        s.WorkStage[workId] = s.WorkStage.GetValueOrDefault(workId) + 1;
        if (next.Mode == WorkMode.Delegated && s.WorkStage[workId] == 1 && next.Hire is not { Helper: true }) s.Staff++;
        if (next.Hire is { } hire && s.StaffMembers.All(m => m.Id != workId)) s.StaffMembers.Add(NewMember(workId, hire, next));
        // the person already doing it works with the new kit: the database, the screen (a stage bought after the hire did nothing before)
        else if (s.StaffMembers.FirstOrDefault(m => m.Id == workId) is { } doing && next.AccuracyPermille > doing.AccuracyPermille) doing.AccuracyPermille = next.AccuracyPermille;
        // automated: a helper who minded it goes home with thanks (and stops being paid)
        if (next.Mode == WorkMode.Automated && c.Work[workId].Stages.Any(st => st.Hire is { Helper: true })) s.StaffMembers.RemoveAll(m => m.Id == workId);
        s.Emit(EventKind.Work, $"{c.Work[workId].Name}: now {next.Mode.ToString().ToLowerInvariant()} on {next.Interface.ToString().ToLowerInvariant()}. New problem: {next.NewProblem}", workId);
        return UpgradeResult.Ok;
    }

    private static StaffMember NewMember(string workId, HireDef hire, WorkStageDef stage) => new()
    {
        Id = workId, Name = hire.Name, Does = hire.Does.ToList(), JobsPerDay = hire.JobsPerDay, AccuracyPermille = stage.AccuracyPermille,
        PieceRate = hire.PieceRate, WeeklyWage = hire.WeeklyWage,
    };

    /// <summary>For saves from before staff were named people: recreate each person from the work stages already bought.</summary>
    public static void RestoreHires(GameState s, ContentDb? c)
    {
        if (c is null) return;
        foreach (var (workId, kind) in c.Work)
            for (int i = 1; i <= Math.Min(s.WorkStage.GetValueOrDefault(workId), kind.Stages.Count - 1); i++)
                if (kind.Stages[i].Hire is { } hire && s.StaffMembers.All(m => m.Id != workId)) s.StaffMembers.Add(NewMember(workId, hire, kind.Stages[i]));
        // and a save from before a later stage raised their hand: they work at the stage bought
        foreach (var m in s.StaffMembers)
            if (c.Work.ContainsKey(m.Id) && Current(s, c, m.Id).AccuracyPermille > m.AccuracyPermille) m.AccuracyPermille = Current(s, c, m.Id).AccuracyPermille;
    }

    public const string SupportWork = "support";

    /// <summary>
    /// What a day with an open fault costs its customer's satisfaction, by how support is done: 2 when it's you and the
    /// answering machine; 1 once a receptionist says it's in hand; with a ticket system, nothing for the first three days
    /// ("it has a number"); with the self-service portal, nothing for a week, then 2 (nobody to ring).
    /// </summary>
    public static int FaultDayCost(GameState s, ContentDb c, Fault f)
    {
        int stage = Net.FinaleRules.IsBlackoutActive(s) ? 0
            : c.Work.ContainsKey(SupportWork) ? Math.Min(s.WorkStage.GetValueOrDefault(SupportWork), c.Work[SupportWork].Stages.Count - 1) : 0;
        int age = s.Day - f.OpenedDay;
        return stage switch
        {
            0 => 2,
            1 => 1,
            2 => age < 3 ? 0 : 1,
            _ => age < 7 ? 0 : 2,
        };
    }

    public const string BillingWork = "billing";

    /// <summary>
    /// What share of the month's customer bills never comes in, in permille, by how billing is done: 30 when it's you
    /// with carbon copies at the kitchen table (nobody chases the late payers); 15 with the bookkeeper (she chases them);
    /// 5 with billing software; nothing on the platform. Projects' income is paid by firms, so always in full.
    /// </summary>
    public static int UnpaidPermille(GameState s, ContentDb c)
    {
        int stage = Net.FinaleRules.IsBlackoutActive(s) ? 0
            : c.Work.ContainsKey(BillingWork) ? Math.Min(s.WorkStage.GetValueOrDefault(BillingWork), c.Work[BillingWork].Stages.Count - 1) : 0;
        return stage switch { 0 => 30, 1 => 15, 2 => 5, _ => 0 };
    }

    /// <summary>The interface tier the presentation layer should draw for a work kind.</summary>
    public static InterfaceTier InterfaceFor(GameState s, ContentDb c, string workId) => Current(s, c, workId).Interface;

    public static long MonthlyUpkeep(GameState s, ContentDb c) =>
        c.Work.Keys.Sum(id => Current(s, c, id).MonthlyUpkeep);

    /// <summary>
    /// Resolve a task done by someone other than the player. Wrong work is not shown now — it becomes a latent
    /// defect that surfaces weeks later. Returns true if it was done right.
    /// </summary>
    public static bool ResolveDelegated(GameState s, ContentDb c, string workId, DetRng rng, string? customerId, string what)
    {
        var stage = Current(s, c, workId);
        if (rng.ChancePermille(stage.AccuracyPermille)) return true;
        s.Defects.Add(new LatentDefect
        {
            Id = s.NewId("defect"),
            SurfaceDay = s.Day + rng.Range(7, 41),
            Source = workId,
            CustomerId = customerId,
            Text = what,
        });
        return false;
    }
}
