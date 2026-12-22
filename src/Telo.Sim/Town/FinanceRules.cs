using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public enum CreditRating
{
    Good = 0,
    Prime = 1,
    Watched = 2,
}

public sealed record LoanOffer(
    string Id,
    string Name,
    int MinAct,
    long Principal,
    int Months,
    int InterestPct,
    string Note);

public sealed class ActiveLoan
{
    public string OfferId { get; set; } = "";
    public string Name { get; set; } = "";
    public long Principal { get; set; }
    public long RemainingTotal { get; set; }
    public long MonthlyPayment { get; set; }
    public int MonthsLeft { get; set; }
    public int DrawnDay { get; set; }
}

/// <summary>Persistent state for RICH1 Founder's Credit, bank loans &amp; weekly Chronicle ad/read tracking (v55).</summary>
public sealed class FinanceState
{
    public ActiveLoan? Loan { get; set; }
    public CreditRating Rating { get; set; } = CreditRating.Good;
    public int LoansRepaid { get; set; }
    public long TotalInterestPaid { get; set; }
    public int AdPaidWeek { get; set; } = -1;
    public int LastChronicleIssueRead { get; set; } = -1;
}

/// <summary>
/// Pure simulation rules for Founder's Credit &amp; Bank Loans (DEPTH.md §5 Option C, saves v55):
/// - First County Bank offers 3 act-gated credit lines (Bridging Overdraft, Plant &amp; Fleet Loan, Exchange Expansion Bond).
/// - Completely opt-in: when no loan is active (including every ScriptPlayerTests run), MonthlyInstalment is 0
///   and ApplyMonthEnd is a pure no-op.
/// - Paying off a loan early gives a 10% settlement rebate on the remaining interest share and upgrades credit standing.
/// </summary>
public static class FinanceRules
{
    public static readonly IReadOnlyList<LoanOffer> Offers = new LoanOffer[]
    {
        new("loan-overdraft", "Bridging Overdraft",      1,  400, 2, 10, "Short cash bridge for poles, cable drums & urgent modem stock."),
        new("loan-plant",     "Plant & Fleet Loan",      2, 1200, 3, 12, "Finance van upgrades, pair gain units & multi-street builds."),
        new("loan-bond",      "Exchange Expansion Bond", 3, 3500, 4, 15, "Capital bond for fibre links, village upgrades & Halden build-out."),
    };

    public static LoanOffer? Find(string id) => Offers.FirstOrDefault(o => o.Id == id);

    /// <summary>Bank ledger unlocks alongside Act 1+ or once the first outdoor project is completed.</summary>
    public static bool IsUnlocked(GameState s) => s.ActIndex >= 1 || s.ProjectsDone.Count >= 1;

    public static int EffectiveInterestPct(GameState s, LoanOffer offer)
    {
        s.Finance ??= new();
        int delta = s.Finance.Rating switch
        {
            CreditRating.Prime => -3,
            CreditRating.Watched => 3,
            _ => 0,
        };
        return Math.Max(4, offer.InterestPct + delta);
    }

    public static long TotalRepayable(GameState s, LoanOffer offer)
    {
        int pct = EffectiveInterestPct(s, offer);
        return offer.Principal + (offer.Principal * pct + 50) / 100;
    }

    public static long EstimatedMonthlyPayment(GameState s, LoanOffer offer)
    {
        long total = TotalRepayable(s, offer);
        return (total + offer.Months - 1) / offer.Months;
    }

    public static (bool Ok, string Message) DrawLoan(GameState s, string offerId)
    {
        s.Finance ??= new();
        if (!IsUnlocked(s)) return (false, "First County Bank opens a business line in Act 1 (or after your first project).");
        if (s.Finance.Loan is not null) return (false, $"Repay your active {s.Finance.Loan.Name} before drawing another credit line.");
        if (Find(offerId) is not { } offer) return (false, "Unknown credit offer.");
        if (s.ActIndex < offer.MinAct) return (false, $"{offer.Name} opens in Act {offer.MinAct}.");

        long total = TotalRepayable(s, offer);
        long monthly = (total + offer.Months - 1) / offer.Months;
        int pct = EffectiveInterestPct(s, offer);

        s.Cash += offer.Principal;
        s.Finance.Loan = new ActiveLoan
        {
            OfferId = offer.Id,
            Name = offer.Name,
            Principal = offer.Principal,
            RemainingTotal = total,
            MonthlyPayment = monthly,
            MonthsLeft = offer.Months,
            DrawnDay = s.Day,
        };

        s.Emit(EventKind.Money,
            $"First County Bank approved {offer.Name}: +${offer.Principal} ({pct}% flat over {offer.Months} mo, ${monthly}/mo instalment).",
            offer.Id);
        return (true, $"Drew {offer.Name}: +${offer.Principal}. First instalment ${monthly} due at month-end.");
    }

    /// <summary>Early settlement payoff with a 10% rebate on remaining interest (never below remaining principal share).</summary>
    public static long EarlyPayoffAmount(GameState s)
    {
        if (s.Finance?.Loan is not { } loan) return 0;
        long totalInterest = Math.Max(0, loan.RemainingTotal - (loan.Principal * loan.MonthsLeft / Math.Max(1, Find(loan.OfferId)?.Months ?? loan.MonthsLeft)));
        long rebate = (loan.RemainingTotal * 10) / 100;
        long floor = Math.Max(1, loan.RemainingTotal - totalInterest);
        return Math.Max(floor, loan.RemainingTotal - rebate);
    }

    public static (bool Ok, string Message) EarlyPayoff(GameState s)
    {
        s.Finance ??= new();
        if (s.Finance.Loan is not { } loan) return (false, "No active loan to settle.");

        long due = EarlyPayoffAmount(s);
        if (s.Cash < due) return (false, $"Need ${due} cash to settle {loan.Name} early.");

        long saved = Math.Max(0, loan.RemainingTotal - due);
        long estPrincipal = Find(loan.OfferId) is { } offer
            ? (loan.Principal * loan.MonthsLeft) / Math.Max(1, offer.Months)
            : loan.Principal;
        long interestShare = Math.Max(0, due - Math.Min(due, estPrincipal));

        s.Cash -= due;
        s.Finance.TotalInterestPaid += interestShare;
        s.Finance.Loan = null;
        s.Finance.LoansRepaid++;
        PromoteRating(s.Finance);

        s.Emit(EventKind.Money,
            $"Settled {loan.Name} early for ${due} (saved ${saved}). Credit rating: {s.Finance.Rating}.",
            loan.OfferId);
        return (true, $"Paid off {loan.Name} for ${due} (saved ${saved}). Rating: {s.Finance.Rating}.");
    }

    public static long MonthlyInstalment(GameState s) =>
        s.Finance?.Loan is { MonthsLeft: > 0 } l ? Math.Min(l.MonthlyPayment, l.RemainingTotal) : 0;

    /// <summary>Called inside Simulation.MonthEnd(). Pure no-op if no loan is active.</summary>
    public static void ApplyMonthEnd(GameState s)
    {
        if (s.Finance?.Loan is not { } loan) return;

        long due = MonthlyInstalment(s);
        if (due <= 0)
        {
            s.Finance.Loan = null;
            return;
        }

        long origMonths = Find(loan.OfferId)?.Months ?? Math.Max(1, loan.MonthsLeft);
        long principalSlice = loan.Principal / Math.Max(1, origMonths);
        long interestSlice = Math.Max(0, due - principalSlice);

        s.Cash -= due;
        loan.RemainingTotal = Math.Max(0, loan.RemainingTotal - due);
        loan.MonthsLeft = Math.Max(0, loan.MonthsLeft - 1);
        s.Finance.TotalInterestPaid += interestSlice;

        if (s.Cash < 0)
        {
            s.Finance.Rating = CreditRating.Watched;
            s.Emit(EventKind.Money,
                $"Bank instalment ${due} ({loan.Name}) left the account overdrawn. Credit rating moved to Watched.",
                loan.OfferId);
        }

        if (loan.RemainingTotal <= 0 || loan.MonthsLeft <= 0)
        {
            string closedName = loan.Name;
            string closedId = loan.OfferId;
            s.Finance.Loan = null;
            s.Finance.LoansRepaid++;
            if (s.Cash >= 0) PromoteRating(s.Finance);
            s.Emit(EventKind.Money,
                $"First County Bank: {closedName} paid in full! Final instalment ${due}. Credit rating: {s.Finance.Rating}.",
                closedId);
        }
        else if (s.Cash >= 0)
        {
            s.Emit(EventKind.Money,
                $"Bank instalment paid: ${due} on {loan.Name} (${loan.RemainingTotal} left, {loan.MonthsLeft} mo remaining).",
                loan.OfferId);
        }
    }

    private static void PromoteRating(FinanceState f)
    {
        f.Rating = f.Rating switch
        {
            CreditRating.Watched => CreditRating.Good,
            CreditRating.Good => CreditRating.Prime,
            _ => CreditRating.Prime,
        };
    }

    public static string RatingNote(CreditRating r) => r switch
    {
        CreditRating.Prime => "Prime (-3% rate discount)",
        CreditRating.Watched => "Watched (+3% surcharge)",
        _ => "Good (standard rates)",
    };
}
