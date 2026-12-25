using Telo.Sim.Build;
using Telo.Sim.Net;
using Telo.Sim.Planet;
using Telo.Sim.Save;
using Telo.Sim.Town;
using Telo.Sim.World;
using Xunit;

namespace Telo.Sim.Tests;

/// <summary>
/// FULL2 (Act 6 Complete — Mobile Revolution):
/// Verifies hilltop tower aiming + RF meter, RF interference hunts, live Spectrum Auction vs NezTel
/// (with escrow refunds, head-start discount &amp; anti-monopoly 850 MHz fallback), wholesale roaming
/// settlement, start-to-finish Act 6 -> Act 7 progression, and v61 save round-trip / v60 migration.
/// </summary>
public class MobileAct6Tests
{
    private static (Simulation Sim, PlanetGen Gen) Act6Sim(ulong seed = 1983, long cash = 80_000)
    {
        var sim = TestContent.NewGame(seed);
        var gen = TestContent.Planet(1983);
        var s = sim.State;
        while (s.ActIndex < 6) sim.GodNextAct();
        s.Entries["alm-smartphone"] = EntryStatus.Recalled;
        foreach (var p in sim.Content.Projects.Where(p => p.Act < 6 && !ProjectRules.IsOptional(p)))
        {
            ProjectRules.Finish(s, sim.Content, p);
            if (p.Reward.Region > 0) s.RegionSigned[p.Id] = p.Reward.Region;
        }
        s.Cash = cash;
        return (sim, gen);
    }

    [Fact]
    public void TowerAim_CrankAzimuthAndDowntilt_PeaksSignal_AndAwardsBonusOnce()
    {
        var (sim, gen) = Act6Sim();
        var s = sim.State;
        var mast = MastCoverage.FindHilltops(gen)[0];

        Assert.True(MobileRules.CommissionMast(s, gen, mast.Id).Ok);
        var initial = MobileRules.SignalReading(s, gen, mast);
        Assert.False(initial.PeakLocked);
        Assert.InRange(initial.SignalDbm, -108, -60);

        long cashBeforePeak = s.Cash;
        var (targetAz, targetTilt, _) = MobileRules.TargetAim(gen, mast);

        // Crank azimuth in 15-degree steps onto target, then step mechanical downtilt onto target
        int guard = 0;
        while (MobileRules.SignalReading(s, gen, mast).AzimuthDeg != targetAz && guard++ < 30)
            Assert.True(MobileRules.AdjustAzimuth(s, gen, mast.Id, 15).Ok);
        guard = 0;
        while (MobileRules.SignalReading(s, gen, mast).TiltDeg != targetTilt && guard++ < 15)
            Assert.True(MobileRules.AdjustTilt(s, gen, mast.Id, 1).Ok);

        var peaked = MobileRules.SignalReading(s, gen, mast);
        Assert.True(peaked.PeakLocked);
        Assert.True(peaked.ScorePct >= MobileRules.PeakThresholdPct);
        Assert.True(peaked.SignalDbm > initial.SignalDbm);
        Assert.Equal(1, MobileRules.PeakAlignedCount(s));
        Assert.Equal(cashBeforePeak + MobileRules.PeakAimBonus, s.Cash);
        Assert.True(MobileRules.MonthlyRevenue(s) >= MobileRules.MonthlyRevenuePerMast + MobileRules.PeakAlignedMonthlyBonus);

        // Re-cranking onto peak again does NOT pay the one-time bonus a second time
        MobileRules.AdjustAzimuth(s, gen, mast.Id, 15);
        MobileRules.AdjustAzimuth(s, gen, mast.Id, -15);
        Assert.Equal(cashBeforePeak + MobileRules.PeakAimBonus, s.Cash);
    }

    [Fact]
    public void RfInterferenceHunt_Spawns_MeasuresDistanceBearing_AndClearsForBounty()
    {
        var (sim, gen) = Act6Sim();
        var s = sim.State;
        var mast = MastCoverage.FindHilltops(gen)[0];
        MobileRules.CommissionMast(s, gen, mast.Id);

        // Lock mast first so we can verify interference drops dBm & breaks Peak Lock
        var (tAz, tTilt, _) = MobileRules.TargetAim(gen, mast);
        var aim = MobileRules.EnsureAim(s, gen, mast);
        aim.AzimuthDeg = tAz;
        aim.TiltDeg = tTilt;
        var clean = MobileRules.SignalReading(s, gen, mast);
        Assert.True(clean.PeakLocked);

        Assert.True(MobileRules.SpawnInterference(s, force: true));
        var hunt = s.Mobile.ActiveInterference;
        Assert.NotNull(hunt);

        var jammed = MobileRules.SignalReading(s, gen, mast);
        Assert.True(jammed.InterferenceHit);
        Assert.False(jammed.PeakLocked);
        Assert.True(jammed.SignalDbm < clean.SignalDbm);

        // Field meter reads hotter when right beside the source vs standing across the valley
        var atSource = MobileRules.InterferenceDir(gen, hunt!);
        var farAway = gen.OffsetDir(gen.SiteById("halden") ?? gen.Town, 100, 100);
        var closeRead = MobileRules.MeasureInterference(gen, atSource, hunt);
        var farRead = MobileRules.MeasureInterference(gen, farAway, hunt);
        Assert.True(closeRead.InClearRange);
        Assert.False(farRead.InClearRange);
        Assert.True(closeRead.SignalDbm > farRead.SignalDbm);
        Assert.True(farRead.DistanceM > closeRead.DistanceM);

        long cashBefore = s.Cash;
        var clear = MobileRules.ClearInterference(s, gen);
        Assert.True(clear.Ok);
        Assert.Null(s.Mobile.ActiveInterference);
        Assert.Equal(1, s.Mobile.InterferenceCleared);
        Assert.Equal(cashBefore + MobileRules.InterferenceBounty, s.Cash);
        Assert.True(MobileRules.SignalReading(s, gen, mast).PeakLocked);
    }

    [Fact]
    public void SpectrumAuction_RivalCounterBids_EscrowRefund_HeadStartDiscount_AndWin()
    {
        // Strictly inactive in Acts 0-5
        var early = TestContent.NewGame(1983);
        Assert.False(SpectrumAuctionRules.IsUnlocked(early.State));
        SpectrumAuctionRules.DailyTick(early.State);
        Assert.False(early.State.Spectrum.Opened);
        Assert.Equal(0, SpectrumAuctionRules.MonthlyLicenceCost(early.State));

        // Head-start discount check (D17)
        var (simNoHead, _) = Act6Sim(seed: 1983, cash: 120_000);
        var (simHead, _) = Act6Sim(seed: 1983, cash: 120_000);
        simHead.State.HeadStartDays["act5-mobile"] = 120;
        var band900 = SpectrumAuctionRules.Find(SpectrumAuctionRules.Band900)!;
        Assert.True(SpectrumAuctionRules.NezCeiling(simHead.State, band900) <= SpectrumAuctionRules.NezCeiling(simNoHead.State, band900));

        // Live multi-round bidding against NezTel
        var s = simNoHead.State;
        SpectrumAuctionRules.EnsureOpen(s);
        Assert.True(s.Spectrum.Opened);

        long startCash = s.Cash;
        long openBid = SpectrumAuctionRules.NextBidAmount(s, band900.Id);
        Assert.Equal(band900.ReservePrice, openBid);
        Assert.True(SpectrumAuctionRules.PlaceBid(s, band900.Id).Ok);
        Assert.Equal(startCash - openBid, s.Cash);

        // Advance overnight -> NezTel counter-bids and refunds player's escrow
        s.Day++;
        SpectrumAuctionRules.DailyTick(s);
        var st = SpectrumAuctionRules.StateOf(s, band900.Id);
        Assert.Equal("neztel", st.Leader);
        Assert.Equal(startCash, s.Cash); // full escrow refunded cleanly!
        Assert.NotEmpty(s.Spectrum.RivalFaxes);

        // Keep outbidding NezTel until hammer falls for TELO
        for (int round = 0; round < 20 && SpectrumAuctionRules.WonCount(s) == 0; round++)
        {
            if (SpectrumAuctionRules.CanBid(s, band900.Id))
                Assert.True(SpectrumAuctionRules.PlaceBid(s, band900.Id).Ok);
            s.Day++;
            SpectrumAuctionRules.DailyTick(s);
        }

        Assert.Equal(1, SpectrumAuctionRules.WonCount(s));
        Assert.True(SpectrumAuctionRules.HasBand(s, band900.Id));
        Assert.Equal(band900.BonusSubs, SpectrumAuctionRules.BonusSubscribers(s));
        Assert.Equal(band900.MonthlyLicenceFee, SpectrumAuctionRules.MonthlyLicenceCost(s));
        Assert.True(SpectrumAuctionRules.MonthlySpectrumBonus(s) > 0);
    }

    [Fact]
    public void SpectrumAuction_NezTelSweep_OpensUncontested850SubLease_NeverSoftLocks()
    {
        var (sim, _) = Act6Sim(cash: 80_000);
        var s = sim.State;
        SpectrumAuctionRules.EnsureOpen(s);

        // Bid opening reserve on all 3 main bands, then let NezTel counter-bid and win all 3
        foreach (var id in new[] { SpectrumAuctionRules.Band900, SpectrumAuctionRules.Band1800, SpectrumAuctionRules.Band2100 })
            Assert.True(SpectrumAuctionRules.PlaceBid(s, id).Ok);

        for (int d = 0; d < 10; d++)
        {
            s.Day++;
            SpectrumAuctionRules.DailyTick(s);
        }

        Assert.Equal(0, SpectrumAuctionRules.WonCount(s));
        Assert.True(s.Spectrum.Blocks.ContainsKey(SpectrumAuctionRules.Band850Sub));
        Assert.True(SpectrumAuctionRules.CanBid(s, SpectrumAuctionRules.Band850Sub));

        // Bid on the uncontested 850 MHz sub-lease and win it cleanly
        Assert.True(SpectrumAuctionRules.PlaceBid(s, SpectrumAuctionRules.Band850Sub).Ok);
        for (int d = 0; d < 3; d++) { s.Day++; SpectrumAuctionRules.DailyTick(s); }
        Assert.Equal(1, SpectrumAuctionRules.WonCount(s));
        Assert.True(SpectrumAuctionRules.HasBand(s, SpectrumAuctionRules.Band850Sub));
    }

    [Fact]
    public void WholesaleRoaming_TiersCutOutflow_AndFlipToInboundProfit()
    {
        var (sim, gen) = Act6Sim(cash: 150_000);
        var s = sim.State;

        // Zero outflow until proj-first-mast is built
        Assert.Equal(0, MobileRules.MonthlyRoamingOutflow(s));

        ProjectRules.Finish(s, sim.Content, sim.Content.Project("proj-first-mast")!);
        ProjectRules.Finish(s, sim.Content, sim.Content.Project("proj-cell-sites")!);
        long defaultOut = MobileRules.MonthlyRoamingOutflow(s);
        Assert.Equal(MobileRules.FirstMastRoamingBase + MobileRules.CoastCellsRoamingExtra, defaultOut);

        // Tier 1: Capped Wholesale cuts outflow to 55%
        Assert.True(MobileRules.SignRoaming(s, RoamingTier.CappedWholesale).Ok);
        long cappedOut = MobileRules.MonthlyRoamingOutflow(s);
        Assert.True(cappedOut < defaultOut);
        Assert.Equal(defaultOut * 55 / 100, cappedOut);

        // Tier 2: Reciprocal requires Phone Shop open
        Assert.False(MobileRules.SignRoaming(s, RoamingTier.ReciprocalPact).Ok);
        MobileRules.OpenPhoneShop(s, gen);
        Assert.True(MobileRules.SignRoaming(s, RoamingTier.ReciprocalPact).Ok);
        Assert.True(MobileRules.MonthlyRoamingOutflow(s) < cappedOut);

        // Commission & peak-align 3 masts, finish backhaul, win 2100 MHz -> Full National Host
        var masts = MastCoverage.FindHilltops(gen);
        for (int i = 0; i < 3; i++)
        {
            MobileRules.CommissionMast(s, gen, masts[i].Id);
            var (tAz, tTilt, _) = MobileRules.TargetAim(gen, masts[i]);
            var aim = MobileRules.EnsureAim(s, gen, masts[i]);
            aim.AzimuthDeg = tAz;
            aim.TiltDeg = tTilt;
            MobileRules.AdjustAzimuth(s, gen, masts[i].Id, 0);
        }
        ProjectRules.Finish(s, sim.Content, sim.Content.Project("proj-backhaul")!);
        s.Spectrum.Blocks[SpectrumAuctionRules.Band2100] = new SpectrumBlockState
        {
            BlockId = SpectrumAuctionRules.Band2100,
            Status = SpectrumBlockStatus.WonByPlayer,
            HighBid = 44_000,
            Leader = "player",
        };
        Assert.True(MobileRules.MonthlyRoamingInbound(s) > 0);

        Assert.True(MobileRules.SignRoaming(s, RoamingTier.FullNationalHost).Ok);
        Assert.Equal(0, MobileRules.MonthlyRoamingOutflow(s));
        Assert.Equal(3 * 900 + 1 * 1_400, MobileRules.MonthlyRoamingInbound(s));
    }

    [Fact]
    public void Act6_PlaysStartToFinish_Projects_Spectrum_AndAdvancesToAct7()
    {
        var (sim, _) = Act6Sim(cash: 120_000);
        var s = sim.State;
        var c = sim.Content;

        // Build all 3 Act 6 projects in order
        foreach (var id in new[] { "proj-first-mast", "proj-cell-sites", "proj-backhaul" })
        {
            var p = c.Project(id)!;
            Assert.True(ProjectRules.Available(s, c, p), ProjectRules.Locked(s, c, p));
            ProjectRules.Finish(s, c, p);
            if (p.Reward.Region > 0) s.RegionSigned[p.Id] = p.Reward.Region;
        }

        // Still in Act 6 until at least 1 Spectrum Auction block is won!
        s.FiredAnnouncements.Add("ann-4g");
        Assert.False(ActRules.TryAdvance(s, c));
        Assert.Equal(6, s.ActIndex);

        // Win 900 MHz via real Spectrum Auction rounds
        SpectrumAuctionRules.EnsureOpen(s);
        for (int i = 0; i < 20 && SpectrumAuctionRules.WonCount(s) == 0; i++)
        {
            if (SpectrumAuctionRules.CanBid(s, SpectrumAuctionRules.Band900))
                Assert.True(SpectrumAuctionRules.PlaceBid(s, SpectrumAuctionRules.Band900).Ok);
            sim.AdvanceDay();
        }

        Assert.True(SpectrumAuctionRules.WonCount(s) >= 1);
        Assert.True(s.TotalSubscribers >= 10_000, $"Expected >= 10,000 subs, got {s.TotalSubscribers}");
        Assert.Equal(7, s.ActIndex);
        Assert.Equal("act6-platform", c.ActAt(s.ActIndex).Id);
    }

    [Fact]
    public void SaveCodec_RoundTripsV61_AndMigratesV60Cleanly()
    {
        var (sim, gen) = Act6Sim(cash: 90_000);
        var s = sim.State;
        var mast = MastCoverage.FindHilltops(gen)[0];
        MobileRules.CommissionMast(s, gen, mast.Id);
        MobileRules.AdjustAzimuth(s, gen, mast.Id, 15);
        MobileRules.SpawnInterference(s, force: true);
        MobileRules.SignRoaming(s, RoamingTier.CappedWholesale);
        SpectrumAuctionRules.PlaceBid(s, SpectrumAuctionRules.Band900);

        string json = SaveCodec.ToJson(s);
        var loaded = SaveCodec.FromJson(json, sim.Content);
        Assert.True(GameState.CurrentVersion >= 61);
        Assert.Equal(GameState.CurrentVersion, loaded.Version);
        Assert.Equal(RoamingTier.CappedWholesale, loaded.Mobile.Roaming);
        Assert.NotNull(loaded.Mobile.ActiveInterference);
        Assert.True(loaded.Mobile.MastAims.ContainsKey(mast.Id));
        Assert.True(loaded.Spectrum.Opened);
        Assert.Equal("player", loaded.Spectrum.Blocks[SpectrumAuctionRules.Band900].Leader);

        // Migrate a v60 save lacking Spectrum / MastAims
        var v60 = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        v60["version"] = 60;
        v60.Remove("spectrum");
        var migrated = SaveCodec.FromJson(v60.ToJsonString(), sim.Content);
        Assert.Equal(GameState.CurrentVersion, migrated.Version);
        Assert.NotNull(migrated.Spectrum);
        Assert.NotNull(migrated.Mobile.MastAims);
    }
}
