using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Nez;

/// <summary>Where NezTel's three moves stand (v29, DP4). Everything else about them is worked out from the seed and the day.</summary>
public sealed class NezCampaign
{
    /// <summary>The day each move is due, set the first morning of its act (from the seed).</summary>
    public Dictionary<string, int> Due { get; set; } = new();
    /// <summary>The pole fee: the council's vote day (0 before the notice), and whether the fee stands.</summary>
    public int PoleVote { get; set; }
    public bool PoleFee { get; set; }
    /// <summary>The price cut: the town (a project id), the day it ends, and the day you matched it (0: you held your price).</summary>
    public string? CutTown { get; set; }
    public int CutUntil { get; set; }
    public int Matched { get; set; }
    /// <summary>The loyalty offer: the street (a cable id) NezTel's van is working, and the day it leaves.</summary>
    public string? LoyalCable { get; set; }
    public int LoyalUntil { get; set; }
}

/// <summary>
/// NezTel answers back (DP4, D74; `DEPTH.md` R9). Three moves, one an act from Act 3, each on a day from the seed, each
/// announced by a thing in the world and each with an answer the player can read:
/// <list type="bullet">
/// <item><b>The pole fee</b> (Act 3): NezTel lobbies the council for a fee on your poles; a notice goes up outside your door and the
/// vote is four weeks on. The councillors are the businesses you've reached: those on your line with nothing to complain
/// about vote it down; if they're not a majority it stands, and comes up again each month. The answer is service, to them.</item>
/// <item><b>The price cut</b> (Act 4): NezTel cuts its rental in your biggest town for twelve weeks. Hold your price and the
/// town loses lines each week and signs nobody; match it (the company notebook) and every line there pays less, but NezTel,
/// matched, gives up four weeks later (tit for tat). A price war hurts both; which hurts you less is yours to judge.</item>
/// <item><b>The loyalty offer</b> (Act 5): NezTel's van works the street where you have the most lines for four weeks; each
/// week the unhappiest of yours there (under <see cref="LoyalUnder"/>) signs a "loyalty deal". The answer is to put that
/// street right: its faults, its old kit.</item>
/// </list>
/// </summary>
public static class NezMoves
{
    public const string Pole = "pole", Cut = "cut", Loyal = "loyal";
    public const int PoleAct = 3, CutAct = 4, LoyalAct = 5;
    /// <summary>The council's pole fee, a month.</summary>
    public const long PoleFeePerMonth = 60;
    public const int VoteAfterDays = 28, CouncillorContent = 50;
    /// <summary>NezTel's cut, a line a month, and how long it runs; matched, it ends this long after.</summary>
    public const long CutPerLine = 3;
    public const int CutDays = 84, GivesUpAfterMatchDays = 28;
    /// <summary>A town whose price you didn't match loses this share of its size each week (thousandths).</summary>
    public const int CutLostPerWeekPermille = 40;
    public const int LoyalDays = 28, LoyalUnder = 60;

    /// <summary>Each morning: set the moves' days as their acts begin, fire what's due, and end what's over.</summary>
    public static void Day(GameState s, ContentDb c)
    {
        var n = s.Campaign;
        foreach (var (move, act, lo, hi) in new[] { (Pole, PoleAct, 14, 35), (Cut, CutAct, 21, 49), (Loyal, LoyalAct, 7, 21) })
            if (s.ActIndex >= act && !n.Due.ContainsKey(move))
                n.Due[move] = s.Day + new DetRng(DetRng.Derive(s.Seed, $"nez:{move}")).Range(lo, hi + 1);

        if (Fires(s, Pole))
        {
            n.PoleVote = s.Day + VoteAfterDays;
            var (_, seats) = Vote(s, c);
            s.Emit(EventKind.Defect, $"A council notice on the wall outside your door: a fee of ${PoleFeePerMonth} a month on private telephone poles, \"proposed by a concerned party\". "
                + $"The vote is on {s.DateOf(n.PoleVote)}. The {seats} councillors are the pubs, shops and surgeries you've reached: a councillor on your line with nothing to complain about votes no.", Pole);
        }
        if (n.PoleVote > 0 && s.Day == n.PoleVote)
        {
            var (against, seats) = Vote(s, c);
            n.PoleFee = seats > 0 && against * 2 <= seats;
            s.Emit(n.PoleFee ? EventKind.Defect : EventKind.Milestone, n.PoleFee
                ? $"The council voted the pole fee through, ${PoleFeePerMonth} a month: only {against} of {seats} councillors voted against. The rest aren't on your lines, or are and have a grumble. It comes up again each month."
                : $"The council threw out the pole fee, {against} of {seats} against. Nobody votes against the phone that works.", Pole);
        }

        if (Fires(s, Cut) && Town(s, c) is { } town)
        {
            n.CutTown = town.Id; n.CutUntil = s.Day + CutDays; n.Matched = 0;
            s.Emit(EventKind.Defect, $"NezTel has cut its line rental in {town.Reward.RegionName} by ${CutPerLine} a month for twelve weeks, a leaflet through every door. "
                + $"Hold your price and some of {town.Reward.RegionName} will go to them; match it in the company notebook and every line there pays ${CutPerLine} less.", town.Id);
        }
        if (n.CutTown is { } cut && s.Day >= n.CutUntil)
        {
            string name = c.Project(cut)?.Reward.RegionName ?? cut;
            s.Emit(EventKind.Milestone, n.Matched > 0 ? $"NezTel has put its price back up in {name}. Matched, it wasn't worth their while. Your price goes back up too."
                : $"NezTel's cut in {name} is over. The lines that went may drift back, slowly.", cut);
            n.CutTown = null; n.Matched = 0;
        }
        else if (n.CutTown is { } held && n.Matched == 0 && s.Day % 7 == 0 && !Fires(s, Cut) && c.Project(held) is { } t)
        {
            int signed = s.RegionSigned.GetValueOrDefault(held);
            s.RegionSigned[held] = signed - Math.Min(signed, Math.Max(1, t.Reward.Region * CutLostPerWeekPermille / 1000));
        }

        if (Fires(s, Loyal) && Street(s, c) is { } street)
        {
            n.LoyalCable = street.Id; n.LoyalUntil = s.Day + LoyalDays;
            s.Emit(EventKind.Defect, $"NezTel's van is parked on {street.Name}, its man on every doorstep with a \"loyalty deal\". Anyone with a grumble is listening: four weeks.", street.Id);
        }
        if (n.LoyalCable is { } lc && s.Day >= n.LoyalUntil)
        {
            s.Emit(EventKind.Milestone, $"NezTel's van has left {c.Cables.FirstOrDefault(k => k.Id == lc)?.Name ?? lc}.", lc);
            n.LoyalCable = null;
        }
        else if (n.LoyalCable is { } on && s.Day % 7 == 0 && !Fires(s, Loyal) && Unhappiest(s, c, on) is { } cust)
        {
            cust.Live = false;
            s.Orders.RemoveAll(o => o.CustomerId == cust.Id);
            s.Calls.RemoveAll(o => o.CustomerId == cust.Id);
            if (cust.LotId is { } lot) s.NezLots.Add(lot);
            s.Emit(EventKind.Defect, $"{cust.Name} signed NezTel's loyalty deal on the doorstep. They'd had enough of {Grumble(s, c, cust)}.", cust.LotId);
        }
    }

    /// <summary>Each month's bill: the pole fee, if it stands, comes off unless you now beat NezTel by a nine.</summary>
    public static void Month(GameState s, ContentDb c)
    {
        if (!s.Campaign.PoleFee) return;
        var (against, seats) = Vote(s, c);
        if (against * 2 <= seats) return;
        s.Campaign.PoleFee = false;
        s.Emit(EventKind.Milestone, $"The council has dropped the pole fee, {against} of {seats} against this time. The councillors noticed whose phone works.", Pole);
    }

    /// <summary>
    /// The council: the businesses of the places you've reached (the publicans, the shopkeepers, the school, the surgery). A
    /// councillor votes against the fee if they're on your line, with no fault open and not out of sorts (satisfaction 50 or
    /// more); everyone else votes with NezTel. Returns the votes against and the seats.
    /// </summary>
    public static (int Against, int Seats) Vote(GameState s, ContentDb c)
    {
        var seats = Council(s, c).ToList();
        int against = seats.Count(l => s.Customers.FirstOrDefault(x => x.Live && x.Installed && x.LotId == l.Id) is { } cust
            && cust.Satisfaction >= CouncillorContent && !s.Faults.Any(f => f.CustomerId == cust.Id));
        return (against, seats.Count);
    }

    /// <summary>The councillors: every business whose place is open to you.</summary>
    public static IEnumerable<LotDef> Council(GameState s, ContentDb c) =>
        c.Lots.Values.Where(l => l.Business && (l.NeedsProject is null || ProjectRules.Done(s, l.NeedsProject))).OrderBy(l => l.Id, StringComparer.Ordinal);

    /// <summary>What the pole fee adds to the month's bills.</summary>
    public static long Bills(GameState s) => s.Campaign.PoleFee ? PoleFeePerMonth : 0;

    /// <summary>What a town's lines pay less while you match NezTel's cut there.</summary>
    public static long FeeCut(GameState s, string projectId) => s.Campaign.CutTown == projectId && s.Campaign.Matched > 0 ? CutPerLine : 0;

    /// <summary>A town whose cut you haven't matched signs nobody up while it runs.</summary>
    public static bool Taking(GameState s, string projectId) => s.Campaign.CutTown == projectId && s.Campaign.Matched == 0;

    /// <summary>The company notebook's choice: whether it's open, and taking it.</summary>
    public static bool CanMatch(GameState s) => s.Campaign.CutTown is not null && s.Campaign.Matched == 0;
    public static bool Match(GameState s, ContentDb c)
    {
        if (!CanMatch(s)) return false;
        var n = s.Campaign;
        n.Matched = s.Day;
        n.CutUntil = Math.Min(n.CutUntil, s.Day + GivesUpAfterMatchDays);
        s.Emit(EventKind.Info, $"You've matched NezTel in {c.Project(n.CutTown!)?.Reward.RegionName}: ${CutPerLine} a line less, and nobody has a reason to go.", n.CutTown);
        return true;
    }

    /// <summary>The line on the notebook's first page while a cut runs.</summary>
    public static string? Notebook(GameState s, ContentDb c) =>
        s.Campaign.CutTown is { } t && c.Project(t) is { } p
            ? s.Campaign.Matched > 0 ? $"Matching NezTel's price in {p.Reward.RegionName} until {s.DateOf(s.Campaign.CutUntil)}."
              : $"NezTel has cut its price in {p.Reward.RegionName} until {s.DateOf(s.Campaign.CutUntil)}. Holding yours: it loses lines each week."
            : null;

    /// <summary>The street NezTel's van is working, if any (for the van in the world and the walker).</summary>
    public static CableDef? VanStreet(GameState s, ContentDb c) => s.Campaign.LoyalCable is { } id ? c.Cables.FirstOrDefault(k => k.Id == id) : null;

    private static bool Fires(GameState s, string move) => s.Campaign.Due.TryGetValue(move, out int d) && d == s.Day;

    /// <summary>The cut's town: the built town with the most of your lines, not cut off and not already restless.</summary>
    private static ProjectDef? Town(GameState s, ContentDb c) =>
        OldTowns.Towns(s, c).Where(t => !StormRules.IsDown(s, t.Id) && !OldTowns.Restless(s, c, t))
            .OrderByDescending(t => s.RegionSigned.GetValueOrDefault(t.Id)).ThenBy(t => t.Id, StringComparer.Ordinal).FirstOrDefault();

    /// <summary>The loyalty offer's street: the cable with the most of your live lines.</summary>
    private static CableDef? Street(GameState s, ContentDb c) =>
        c.Cables.Select(k => (k, n: s.Customers.Count(x => x.Live && x.LotId is { } l && k.Lots.Contains(l)))).Where(x => x.n > 0)
            .OrderByDescending(x => x.n).ThenBy(x => x.k.Id, StringComparer.Ordinal).Select(x => x.k).FirstOrDefault();

    private static Customer? Unhappiest(GameState s, ContentDb c, string cableId) =>
        c.Cables.FirstOrDefault(k => k.Id == cableId) is { } k
            ? s.Customers.Where(x => x.Live && x.LotId is { } l && k.Lots.Contains(l) && x.Satisfaction < LoyalUnder)
                .OrderBy(x => x.Satisfaction).ThenBy(x => x.Id, StringComparer.Ordinal).FirstOrDefault()
            : null;

    private static string Grumble(GameState s, ContentDb c, Customer cust) =>
        s.Faults.Any(f => f.CustomerId == cust.Id) ? "a fault nobody's fixed" : Upgrades.Restless(s, c, cust) ? "a modem two behind the times" : "a line that's let them down";
}
