using Telo.Sim.Core;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public enum SpectrumBlockStatus { Open, Bidding, WonByPlayer, WonByNezTel }

public sealed record SpectrumBlockDef(
    string Id,
    string BandLabel,
    string Title,
    string Benefit,
    long ReservePrice,
    long BidStep,
    long MinNezCeiling,
    long MaxNezCeiling,
    long MonthlyLicenceFee,
    int BonusSubs,
    long MonthlyArpuBonus,
    bool IsFallback = false);

public sealed class SpectrumBlockState
{
    public string BlockId { get; set; } = "";
    public SpectrumBlockStatus Status { get; set; } = SpectrumBlockStatus.Open;
    public long HighBid { get; set; }
    public string? Leader { get; set; }
    public int LastActionDay { get; set; }
    public int Rounds { get; set; }
    public long PlayerEscrow { get; set; }
    public string LastNote { get; set; } = "";
}

/// <summary>Persistent state for FULL2 Act 6 live Spectrum Auction vs NezTel (saves v61).</summary>
public sealed class SpectrumAuctionState
{
    public bool Opened { get; set; }
    public int OpenedDay { get; set; }
    public Dictionary<string, SpectrumBlockState> Blocks { get; set; } = new(StringComparer.Ordinal);
    public List<string> RivalFaxes { get; set; } = new();
    public int LastRivalFaxDay { get; set; }
}

/// <summary>
/// Pure deterministic simulation rules for the Act 6 Spectrum Auction vs NezTel (FULL2, saves v61):
/// - Strictly Act 6+ only: zero side-effects, zero bills, zero RNG touches in Acts 0-5.
/// - Three main regional bands (900 MHz Rural, 1800 MHz Town, 2100 MHz Broadband) plus an automatic
///   uncontested 850 MHz anti-monopoly sub-lease fallback if NezTel sweeps all 3 main blocks so failure
///   never blocks progression to Act 7.
/// - Almanac head-start in Act 6 trims NezTel's seeded walk-away ceiling by $4,000 (D17 payoff).
/// - NezTel counter-bids overnight and faxes smug counter-bid slips straight to the room's Thermal Fax.
/// </summary>
public static class SpectrumAuctionRules
{
    public const string Band900 = "band-900";
    public const string Band1800 = "band-1800";
    public const string Band2100 = "band-2100";
    public const string Band850Sub = "band-850-sub";

    public const int PlayerWinWaitDays = 2;
    public const int NezWinWaitDays = 5;
    public const long HeadStartDiscount = 4_000;
    public const int MaxRivalFaxes = 8;

    public static readonly IReadOnlyList<SpectrumBlockDef> Catalog = new SpectrumBlockDef[]
    {
        new(Band900, "900 MHz", "900 MHz Rural Block (2x10 MHz)",
            "+20% hilltop mast coverage yield & +$350/mo rural ARPU",
            ReservePrice: 18_000, BidStep: 2_000, MinNezCeiling: 22_000, MaxNezCeiling: 30_000,
            MonthlyLicenceFee: 1_100, BonusSubs: 500, MonthlyArpuBonus: 350),
        new(Band1800, "1800 MHz", "1800 MHz Town Capacity Block (2x15 MHz)",
            "+25% TELO Mobile Shop revenue & +800 urban subscribers",
            ReservePrice: 24_000, BidStep: 2_500, MinNezCeiling: 29_000, MaxNezCeiling: 41_500,
            MonthlyLicenceFee: 1_500, BonusSubs: 800, MonthlyArpuBonus: 500),
        new(Band2100, "2100 MHz", "2100 MHz 3G/4G Broadband Block (2x20 MHz)",
            "-35% off-net roaming cost & +1,200 high-speed data subscribers",
            ReservePrice: 32_000, BidStep: 3_000, MinNezCeiling: 38_000, MaxNezCeiling: 53_000,
            MonthlyLicenceFee: 2_000, BonusSubs: 1_200, MonthlyArpuBonus: 750),
        new(Band850Sub, "850 MHz Sub", "850 MHz Regional Sub-Lease (2x5 MHz)",
            "Regulator anti-monopoly reserve band (+350 subs, uncontested)",
            ReservePrice: 14_000, BidStep: 1_500, MinNezCeiling: 14_000, MaxNezCeiling: 14_000,
            MonthlyLicenceFee: 850, BonusSubs: 350, MonthlyArpuBonus: 200, IsFallback: true),
    };

    public static SpectrumBlockDef? Find(string blockId) =>
        Catalog.FirstOrDefault(b => b.Id == blockId);

    public static bool IsUnlocked(GameState s) => s.ActIndex >= 6;

    /// <summary>Blocks currently listed on the auction board (3 main blocks, plus 850 MHz fallback if opened).</summary>
    public static IReadOnlyList<SpectrumBlockDef> ActiveCatalog(GameState s)
    {
        var list = Catalog.Where(b => !b.IsFallback).ToList();
        if (s.Spectrum?.Blocks.ContainsKey(Band850Sub) == true)
            list.Add(Catalog.First(b => b.Id == Band850Sub));
        return list;
    }

    public static SpectrumBlockState StateOf(GameState s, string blockId)
    {
        s.Spectrum ??= new();
        if (!s.Spectrum.Blocks.TryGetValue(blockId, out var st))
        {
            var def = Find(blockId);
            st = new SpectrumBlockState
            {
                BlockId = blockId,
                Status = SpectrumBlockStatus.Open,
                HighBid = def?.ReservePrice ?? 0,
                LastNote = "Reserve posted by the Communications Regulator.",
            };
            s.Spectrum.Blocks[blockId] = st;
        }
        return st;
    }

    public static void EnsureOpen(GameState s)
    {
        if (!IsUnlocked(s)) return;
        s.Spectrum ??= new();
        if (s.Spectrum.Opened)
        {
            foreach (var def in Catalog.Where(b => !b.IsFallback))
                StateOf(s, def.Id);
            return;
        }

        s.Spectrum.Opened = true;
        s.Spectrum.OpenedDay = s.Day;
        foreach (var def in Catalog.Where(b => !b.IsFallback))
            StateOf(s, def.Id);

        s.Emit(EventKind.Milestone,
            "SPECTRUM AUCTION OPEN: The Communications Regulator has posted 900, 1800 and 2100 MHz licences on the Town Square auction board. NezTel's Meridian bid desk is already warming up its fax machine.",
            "spectrum-open");
    }

    /// <summary>Deterministic seeded ceiling NezTel is willing to bid up to on a block.</summary>
    public static long NezCeiling(GameState s, SpectrumBlockDef def)
    {
        if (def.IsFallback) return def.ReservePrice;
        var rng = new DetRng(DetRng.Derive(s.Seed, $"spec-ceil:{def.Id}"));
        long steps = Math.Max(0, (def.MaxNezCeiling - def.MinNezCeiling) / Math.Max(1, def.BidStep));
        long raw = def.MinNezCeiling + rng.Range(0, (int)steps + 1) * def.BidStep;
        if (s.HeadStartDays.GetValueOrDefault("act5-mobile") > 0)
            raw = Math.Max(def.ReservePrice, raw - HeadStartDiscount);
        return raw;
    }

    /// <summary>What the player must bid next on this block to open or take the lead.</summary>
    public static long NextBidAmount(GameState s, string blockId)
    {
        var def = Find(blockId);
        if (def is null) return 0;
        var st = StateOf(s, blockId);
        if (st.Status == SpectrumBlockStatus.Open) return def.ReservePrice;
        if (st.Leader == "player") return st.HighBid;
        return st.HighBid + def.BidStep;
    }

    /// <summary>True if the player can place a new or raising bid on this block right now.</summary>
    public static bool CanBid(GameState s, string blockId)
    {
        if (!IsUnlocked(s)) return false;
        var def = Find(blockId);
        if (def is null) return false;
        if (def.IsFallback && s.Spectrum?.Blocks.ContainsKey(Band850Sub) != true) return false;
        var st = StateOf(s, blockId);
        if (st.Status is SpectrumBlockStatus.WonByPlayer or SpectrumBlockStatus.WonByNezTel) return false;
        if (st.Leader == "player") return false;
        return true;
    }

    /// <summary>Lodge an opening bid or raise against NezTel; funds sit in escrow until awarded or outbid.</summary>
    public static (bool Ok, string Message) PlaceBid(GameState s, string blockId)
    {
        if (!IsUnlocked(s))
            return (false, "Regional spectrum auctions open in Act 6 (Mobile Revolution).");
        EnsureOpen(s);

        var def = Find(blockId);
        if (def is null) return (false, "Unknown spectrum band.");
        if (def.IsFallback && !s.Spectrum.Blocks.ContainsKey(Band850Sub))
            return (false, "The 850 MHz sub-lease only opens if NezTel sweeps the three main bands.");

        var st = StateOf(s, blockId);
        if (st.Status == SpectrumBlockStatus.WonByPlayer)
            return (false, $"TELO already holds the {def.BandLabel} licence.");
        if (st.Status == SpectrumBlockStatus.WonByNezTel)
            return (false, $"NezTel already won the {def.BandLabel} licence.");
        if (st.Leader == "player")
            return (false, $"TELO already leads {def.BandLabel} at ${st.HighBid:N0}. Wait for NezTel's reply or the hammer.");

        long bid = NextBidAmount(s, blockId);
        long needed = DifficultyRules.IsGod(s) ? 0 : Math.Max(0, bid - st.PlayerEscrow);
        if (s.Cash < needed)
            return (false, $"Need ${needed:N0} cash to lodge ${bid:N0} on {def.BandLabel} (have ${s.Cash:N0}).");

        s.Cash -= needed;
        st.PlayerEscrow += needed;
        st.HighBid = bid;
        st.Leader = "player";
        st.Status = SpectrumBlockStatus.Bidding;
        st.LastActionDay = s.Day;
        st.Rounds++;
        st.LastNote = $"TELO bid ${bid:N0} (Round {st.Rounds}) — awaiting Meridian response.";

        s.Emit(EventKind.Work,
            $"Spectrum bid lodged: ${bid:N0} on {def.Title}. Watch your desk fax for NezTel's counter-move.",
            def.Id);
        return (true, $"Bid ${bid:N0} lodged on {def.BandLabel}! Awaiting NezTel's desk fax.");
    }

    /// <summary>
    /// Overnight auction engine called from Simulation.AdvanceDay (strictly Act 6+ only).
    /// Handles NezTel counter-bids, escrow refunds, Regulator hammers, and the anti-monopoly 850 MHz fallback.
    /// </summary>
    public static void DailyTick(GameState s)
    {
        if (!IsUnlocked(s)) return;
        EnsureOpen(s);

        foreach (var def in ActiveCatalog(s))
        {
            var st = StateOf(s, def.Id);
            if (st.Status != SpectrumBlockStatus.Bidding) continue;

            if (st.Leader == "player" && s.Day >= st.LastActionDay + 1)
            {
                long ceil = NezCeiling(s, def);
                if (!def.IsFallback && st.HighBid < ceil)
                {
                    long nezBid = Math.Min(ceil, st.HighBid + def.BidStep);
                    if (st.PlayerEscrow > 0)
                    {
                        s.Cash += st.PlayerEscrow;
                        st.PlayerEscrow = 0;
                    }
                    st.HighBid = nezBid;
                    st.Leader = "neztel";
                    st.LastActionDay = s.Day;
                    st.Rounds++;

                    string quip = PickNezQuip(s, def.Id, st.Rounds);
                    string fax = $"NEZTEL MERIDIAN BID DESK: Counter-bid ${nezBid:N0} on {def.BandLabel} (Round {st.Rounds}). \"{quip}\" Escrow refunded.";
                    st.LastNote = $"NezTel raised to ${nezBid:N0} on {s.DateOf(s.Day)}.";
                    AddRivalFax(s, fax);
                    s.Emit(EventKind.Milestone, fax, def.Id);
                }
                else if (s.Day >= st.LastActionDay + PlayerWinWaitDays)
                {
                    st.Status = SpectrumBlockStatus.WonByPlayer;
                    st.PlayerEscrow = 0;
                    st.LastNote = $"SOLD to TELO for ${st.HighBid:N0} — licence active.";
                    string award = $"REGULATOR AWARD: Hammer down! TELO wins {def.Title} for ${st.HighBid:N0}. NezTel declined to raise.";
                    AddRivalFax(s, award);
                    s.Emit(EventKind.Milestone, award, def.Id);
                }
            }
            else if (st.Leader == "neztel" && s.Day >= st.LastActionDay + NezWinWaitDays)
            {
                st.Status = SpectrumBlockStatus.WonByNezTel;
                st.PlayerEscrow = 0;
                st.LastNote = $"Hammer fell to NezTel at ${st.HighBid:N0}.";
                string lost = $"REGULATOR NOTICE: {def.Title} awarded to NezTel at ${st.HighBid:N0} after no further counter-bid.";
                AddRivalFax(s, lost);
                s.Emit(EventKind.Milestone, lost, def.Id);
            }
        }

        // Failure never blocks progress: if NezTel sweeps all 3 main bands and TELO owns none, open the uncontested 850 MHz sub-lease.
        if (WonCount(s) == 0
            && !s.Spectrum.Blocks.ContainsKey(Band850Sub)
            && Catalog.Where(b => !b.IsFallback).All(b => StateOf(s, b.Id).Status == SpectrumBlockStatus.WonByNezTel))
        {
            var fb = StateOf(s, Band850Sub);
            fb.Status = SpectrumBlockStatus.Open;
            fb.LastNote = "Regulator anti-monopoly sub-lease open (uncontested).";
            string msg = "REGULATOR ANTI-MONOPOLY REMEDY: NezTel swept all three primary bands. An uncontested 850 MHz Regional Sub-Lease ($14,000) is now open on the auction board for TELO.";
            AddRivalFax(s, msg);
            s.Emit(EventKind.Milestone, msg, Band850Sub);
        }
    }

    private static string PickNezQuip(GameState s, string blockId, int round)
    {
        string[] quips =
        {
            "Perhaps stick to copper string, TELO.",
            "Meridian approves this increment without consulting accounting.",
            "Our roof leases already cover the ridge — save your postage.",
            "We have deeper pockets than a coastal exchange.",
            "Consider this a polite reminder of who built the valley.",
        };
        var rng = new DetRng(DetRng.Derive(s.Seed, $"spec-quip:{blockId}:{round}"));
        return quips[rng.Range(0, quips.Length)];
    }

    private static void AddRivalFax(GameState s, string text)
    {
        s.Spectrum ??= new();
        s.Spectrum.RivalFaxes.Insert(0, $"{s.DateOf(s.Day)} — {text}");
        if (s.Spectrum.RivalFaxes.Count > MaxRivalFaxes)
            s.Spectrum.RivalFaxes.RemoveRange(MaxRivalFaxes, s.Spectrum.RivalFaxes.Count - MaxRivalFaxes);
        s.Spectrum.LastRivalFaxDay = s.Day;
    }

    public static int WonCount(GameState s) =>
        s.Spectrum?.Blocks.Values.Count(b => b.Status == SpectrumBlockStatus.WonByPlayer) ?? 0;

    public static bool HasBand(GameState s, string blockId) =>
        s.Spectrum?.Blocks.TryGetValue(blockId, out var st) == true && st.Status == SpectrumBlockStatus.WonByPlayer;

    public static int BonusSubscribers(GameState s)
    {
        if (s.Spectrum is null || s.Spectrum.Blocks.Count == 0) return 0;
        int total = 0;
        foreach (var def in Catalog)
            if (HasBand(s, def.Id)) total += def.BonusSubs;
        return total;
    }

    public static long MonthlyLicenceCost(GameState s)
    {
        if (s.Spectrum is null || s.Spectrum.Blocks.Count == 0) return 0;
        long total = 0;
        foreach (var def in Catalog)
            if (HasBand(s, def.Id)) total += def.MonthlyLicenceFee;
        return total;
    }

    public static long MonthlySpectrumBonus(GameState s)
    {
        if (s.Spectrum is null || s.Spectrum.Blocks.Count == 0) return 0;
        long total = 0;
        foreach (var def in Catalog)
            if (HasBand(s, def.Id)) total += def.MonthlyArpuBonus;
        return total;
    }

    /// <summary>A block where NezTel has just outbid the player and awaits a reply.</summary>
    public static SpectrumBlockDef? PendingRivalOutbid(GameState s)
    {
        if (!IsUnlocked(s) || s.Spectrum is null) return null;
        foreach (var def in ActiveCatalog(s))
        {
            if (s.Spectrum.Blocks.TryGetValue(def.Id, out var st)
                && st.Status == SpectrumBlockStatus.Bidding && st.Leader == "neztel")
                return def;
        }
        return null;
    }

    /// <summary>Next recommended affordable band to bid on (preferring active outbids, else cheapest open band).</summary>
    public static SpectrumBlockDef? NextRecommendedBid(GameState s)
    {
        if (!IsUnlocked(s)) return null;
        if (PendingRivalOutbid(s) is { } outbid) return outbid;
        foreach (var def in ActiveCatalog(s))
            if (CanBid(s, def.Id))
                return def;
        return null;
    }
}
