using Telo.Sim.Core;
using Telo.Sim.Planet;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Sim.Net;

public enum RoamingTier
{
    None = 0,
    CappedWholesale = 1,
    ReciprocalPact = 2,
    FullNationalHost = 3,
}

public sealed record RoamingTermSpec(
    RoamingTier Tier,
    string Name,
    long SetupCost,
    int OutboundPct,
    long InboundPerAlignedMast,
    long InboundPerBand,
    string Summary,
    string RequirementText);

/// <summary>Per-mast physical antenna alignment state (FULL2, v61).</summary>
public sealed class MastAimState
{
    public int AzimuthDeg { get; set; }
    public int TiltDeg { get; set; }
    public bool PeakAwarded { get; set; }
}

/// <summary>Derived handheld RF field meter reading at a hilltop mast.</summary>
public sealed record MastReading(
    int AzimuthDeg,
    int TiltDeg,
    int TargetAzDeg,
    int TargetTiltDeg,
    int ScorePct,
    int SignalDbm,
    bool PeakLocked,
    bool InterferenceHit,
    string TargetSiteName);

/// <summary>An active rogue RF interference culprit somewhere in the valley (FULL2, v61).</summary>
public sealed class RfInterferenceHunt
{
    public string Id { get; set; } = "";
    public string CulpritName { get; set; } = "";
    public string Clue { get; set; } = "";
    public string AffectedMastId { get; set; } = "";
    public string NearSiteId { get; set; } = "town-start";
    public double EastM { get; set; }
    public double SouthM { get; set; }
    public int StartedDay { get; set; }
}

/// <summary>Derived RF field meter direction &amp; strength readout toward an interference source.</summary>
public sealed record InterferenceReading(
    double DistanceM,
    int BearingDeg,
    string Compass,
    int SignalDbm,
    string StrengthWord,
    bool InClearRange);

/// <summary>Persistent state for Act 6 Mobile Network, tower aiming, RF hunts &amp; roaming (v57 → v61).</summary>
public sealed class MobileState
{
    public HashSet<string> CommissionedMasts { get; set; } = new(StringComparer.Ordinal);
    public bool PhoneShopOpen { get; set; }
    public int MobileSubscribers { get; set; }
    public int HandoverFixes { get; set; }
    public string? DriftedMastId { get; set; }

    // FULL2 (v61): physical tower aiming, RF interference hunts & wholesale roaming settlement
    public Dictionary<string, MastAimState> MastAims { get; set; } = new(StringComparer.Ordinal);
    public RfInterferenceHunt? ActiveInterference { get; set; }
    public int InterferenceCleared { get; set; }
    public int LastInterferenceDay { get; set; } = -30;
    public RoamingTier Roaming { get; set; } = RoamingTier.None;
}

/// <summary>
/// Pure simulation rules for Act 6 Mobile Revolution (RICH3 + FULL2, saves v57 → v61):
/// - Strictly Act 6+ only: zero revenue, zero bills, zero side-effects in Acts 0–5.
/// - Commissioning hilltop masts calculates real terrain LOS coverage via MastCoverage.CoveredSites.
/// - Physical azimuth (15° steps) and mechanical downtilt (0..8°) cranks tune each mast's sector antennas
///   for peak dBm signal (-54 dBm) and a one-time +$120 Peak Lock bonus + recurring SLA uplift.
/// - Rogue RF interference culprits spawn periodically in the valley and are hunted by compass bearing &amp; dBm
///   using the handheld RF field meter (tool.rf-meter).
/// - Wholesale Roaming Settlement tiers negotiated at the TELO Mobile Shop counter stop punitive off-net
///   roaming bleed and flip NezTel visitor traffic into inbound wholesale income.
/// </summary>
public static class MobileRules
{
    public const long MastCommissionCost = 350;
    public const long PhoneShopCost = 600;
    public const long MonthlyRevenuePerMast = 45;
    public const long PeakAlignedMonthlyBonus = 30;
    public const long MonthlyRevenuePerShopSub = 2;
    public const int SubsPerCoveredSite = 18;
    public const long HandoverFixBonus = 55;
    public const long PeakAimBonus = 120;
    public const long InterferenceBounty = 180;
    public const int PeakThresholdPct = 88;
    public const double InterferenceClearRangeM = 12.0;

    // Act 6 base off-net roaming charges when Act 6 regional mobile projects are live without a roaming pact
    public const long FirstMastRoamingBase = 2_600;
    public const long CoastCellsRoamingExtra = 1_800;

    public static readonly IReadOnlyList<RoamingTermSpec> RoamingTerms = new RoamingTermSpec[]
    {
        new(RoamingTier.None, "Default Pay-As-You-Roam", 0, 100, 0, 0,
            "Punitive NezTel off-net roaming tariff ($2,600–$4,400/mo once mobile projects go live).",
            "Default until you sign a wholesale term sheet"),
        new(RoamingTier.CappedWholesale, "Capped Wholesale Rate", 4_500, 55, 0, 0,
            "Cuts off-net roaming outflow by 45% immediately.",
            "Act 6 unlocked"),
        new(RoamingTier.ReciprocalPact, "Reciprocal Valley Roaming Pact", 9_000, 25, 450, 800,
            "Cuts outbound roaming 75% and pays +$450/mo per peak-aimed mast + $800/mo per won band.",
            "Phone Shop open + 2 commissioned masts (or Coast Cell Sites built)"),
        new(RoamingTier.FullNationalHost, "Full National Host Carrier", 15_000, 0, 900, 1_400,
            "Zero outbound roaming drain; earns +$900/mo per peak-aimed mast + $1,400/mo per won band.",
            "Fibre Backhaul built + 1+ Spectrum band won + 3 peak-aimed masts"),
    };

    private sealed record CulpritTemplate(string Id, string Name, string Clue, string SiteId, double EastM, double SouthM);

    private static readonly CulpritTemplate[] Culprits =
    {
        new("rf-cb-linear", "Illegal 400W CB Linear Amp",
            "Overdriven 27 MHz harmonic pouring hash from behind the Plough Inn car park.",
            "town-start", 52.0, 27.5),
        new("rf-neon-sign", "Arcing 'OPEN LATE' Neon Transformer",
            "Buzzing high-voltage shop transformer spraying wideband crackle along Main Street East.",
            "town-start", 72.5, 11.4),
        new("rf-dairy-vfd", "Unshielded Dairy Milk-Vat Inverter",
            "Variable-speed pump controller wiping out the ridge uplink by Hollow Farm gate.",
            "farm-hollow", 12.0, 8.0),
        new("rf-tv-booster", "Self-Oscillating TV Masthead Amp",
            "Old rooftop booster jamming Sector 2 on the Eastgate terrace.",
            "eastgate", 14.0, 11.5),
        new("rf-pirate-fm", "Drifting Pirate FM Exciter Spur",
            "Home-soldered transmitter harmonics spilling into the 900 MHz guard band on Highmoor Road.",
            "highmoor", -12.0, 9.0),
        new("rf-rust-pim", "Corroded Guy-Wire Intermod Joint",
            "Rusted stay-wire acting as a passive diode mixer down by Millbrook Lane.",
            "millbrook", 10.0, 12.0),
    };

    public static bool IsUnlocked(GameState s) => s.ActIndex >= 6;

    public static bool IsCommissioned(GameState s, string mastId) =>
        s.Mobile?.CommissionedMasts.Contains(mastId) == true;

    public static RoamingTermSpec TermOf(RoamingTier tier) =>
        RoamingTerms.First(t => t.Tier == tier);

    // ---- Tower Aiming (Azimuth & Mechanical Downtilt) ------------------------------------------------

    /// <summary>Compute the true compass azimuth (15° snap) &amp; mechanical downtilt (2..6°) toward the mast's primary settlement.</summary>
    public static (int TargetAzDeg, int TargetTiltDeg, string TargetSiteName) TargetAim(PlanetGen gen, MastSite mast)
    {
        var c = mast.Dir.Normalized();
        var east = new V3(0, 1, 0).Cross(c).Normalized();
        if (east.LengthSq < 1e-6) east = new V3(1, 0, 0);
        var north = c.Cross(east).Normalized();

        Site best = gen.Town;
        double bestDist = double.MaxValue;
        foreach (var site in gen.Sites)
        {
            double d = gen.SurfaceDistance(c, site.Dir);
            bool los = MastCoverage.Covers(gen, mast, site.Dir);
            double score = los ? d * 0.6 : d;
            if (score < bestDist) { bestDist = score; best = site; }
        }

        var delta = best.Dir.Normalized() - c;
        var tang = delta - c * delta.Dot(c);
        double eComp = tang.Dot(east);
        double nComp = tang.Dot(north);
        double rad = Math.Atan2(eComp, nComp); // 0=North, 90=East, 180=South, 270=West
        double deg = (rad * 180.0 / Math.PI + 360.0) % 360.0;
        int targetAz = ((int)Math.Round(deg / 15.0) * 15) % 360;

        double distM = Math.Max(120.0, gen.SurfaceDistance(c, best.Dir));
        double dropM = Math.Max(8.0, (mast.GroundHeightM + mast.TowerHeightM) - Math.Max(0.0, best.HeightM));
        double tiltRad = Math.Atan2(dropM, distM);
        int targetTilt = Math.Clamp((int)Math.Round(tiltRad * 180.0 / Math.PI) + 1, 2, 6);
        return (targetAz, targetTilt, SiteLabel(best.Id));
    }

    public static string SiteLabel(string siteId) => siteId switch
    {
        "town-start" => "Main Street",
        "eastgate" => "Eastgate",
        "wrenfold" => "Wrenfold",
        "kettle-cross" => "Kettle Cross",
        "highmoor" => "Highmoor",
        "millbrook" => "Millbrook",
        "farland" => "Farland",
        "halden" => "Halden",
        "farm-hollow" => "Hollow Farm",
        _ => siteId,
    };

    public static MastAimState EnsureAim(GameState s, PlanetGen gen, MastSite mast)
    {
        s.Mobile ??= new();
        s.Mobile.MastAims ??= new(StringComparer.Ordinal);
        if (s.Mobile.MastAims.TryGetValue(mast.Id, out var existing))
            return existing;

        var (tAz, tTilt, _) = TargetAim(gen, mast);
        var rng = new DetRng(DetRng.Derive(s.Seed, $"mast-aim:{mast.Id}"));
        int azSign = rng.Next(2) == 0 ? 1 : -1;
        int azOff = (3 + rng.Next(3)) * 15 * azSign; // ±45°..±75° off target so cranking feels tactile
        int tiltOff = rng.Next(2) == 0 ? 2 : -2;
        var init = new MastAimState
        {
            AzimuthDeg = (tAz + azOff + 360) % 360,
            TiltDeg = Math.Clamp(tTilt + tiltOff, 0, 8),
            PeakAwarded = false,
        };
        s.Mobile.MastAims[mast.Id] = init;
        return init;
    }

    public static MastReading SignalReading(GameState s, PlanetGen gen, MastSite mast)
    {
        var (tAz, tTilt, targetName) = TargetAim(gen, mast);
        var aim = EnsureAim(s, gen, mast);
        int rawDiff = Math.Abs(aim.AzimuthDeg - tAz) % 360;
        int azErr = Math.Min(rawDiff, 360 - rawDiff);
        int tiltErr = Math.Abs(aim.TiltDeg - tTilt);

        bool jammed = s.Mobile?.ActiveInterference?.AffectedMastId == mast.Id;
        double rawScore = 100.0 - azErr * 0.72 - tiltErr * 8.5 - (jammed ? 28.0 : 0.0);
        int score = Math.Clamp((int)Math.Round(rawScore), 15, 100);
        int dbm = -108 + (score * 54) / 100;
        bool peak = score >= PeakThresholdPct && !jammed;
        return new MastReading(aim.AzimuthDeg, aim.TiltDeg, tAz, tTilt, score, dbm, peak, jammed, targetName);
    }

    public static (bool Ok, string Message, MastReading Reading) AdjustAzimuth(GameState s, PlanetGen gen, string mastId, int stepDeg = 15)
    {
        s.Mobile ??= new();
        var mast = MastCoverage.FindHilltops(gen).FirstOrDefault(m => m.Id == mastId);
        if (mast is null)
            return (false, "Unknown mast site.", new MastReading(0, 0, 0, 3, 15, -100, false, false, ""));
        if (!IsCommissioned(s, mastId))
            return (false, $"Commission {mast.Name} before cranking its sector antennas.", SignalReading(s, gen, mast));

        var aim = EnsureAim(s, gen, mast);
        aim.AzimuthDeg = (aim.AzimuthDeg + stepDeg % 360 + 360) % 360;
        var reading = SignalReading(s, gen, mast);
        string extra = CheckPeakLock(s, gen, mast, aim, reading);
        RecalcSubscribers(s, gen);
        return (true, $"{mast.Name} azimuth {reading.AzimuthDeg:000}° · {reading.SignalDbm} dBm ({reading.ScorePct}%){extra}", reading);
    }

    public static (bool Ok, string Message, MastReading Reading) AdjustTilt(GameState s, PlanetGen gen, string mastId, int stepDeg = 1)
    {
        s.Mobile ??= new();
        var mast = MastCoverage.FindHilltops(gen).FirstOrDefault(m => m.Id == mastId);
        if (mast is null)
            return (false, "Unknown mast site.", new MastReading(0, 0, 0, 3, 15, -100, false, false, ""));
        if (!IsCommissioned(s, mastId))
            return (false, $"Commission {mast.Name} before setting downtilt.", SignalReading(s, gen, mast));

        var aim = EnsureAim(s, gen, mast);
        aim.TiltDeg = (aim.TiltDeg + stepDeg + 9) % 9;
        var reading = SignalReading(s, gen, mast);
        string extra = CheckPeakLock(s, gen, mast, aim, reading);
        RecalcSubscribers(s, gen);
        return (true, $"{mast.Name} downtilt {reading.TiltDeg}° · {reading.SignalDbm} dBm ({reading.ScorePct}%){extra}", reading);
    }

    private static string CheckPeakLock(GameState s, PlanetGen gen, MastSite mast, MastAimState aim, MastReading r)
    {
        if (!r.PeakLocked) return r.InterferenceHit ? " [RF JAMMED!]" : "";
        if (!aim.PeakAwarded)
        {
            aim.PeakAwarded = true;
            s.Cash += PeakAimBonus;
            s.Emit(EventKind.Milestone,
                $"PEAK RF LOCK on {mast.Name} ({r.SignalDbm} dBm aimed at {r.TargetSiteName}): +${PeakAimBonus} alignment bonus & +${PeakAlignedMonthlyBonus}/mo mast SLA!",
                mast.Id);
            return $" — PEAK LOCK! +${PeakAimBonus} bonus!";
        }
        return " — PEAK LOCK!";
    }

    public static int PeakAlignedCount(GameState s)
    {
        if (s.Mobile?.MastAims is null) return 0;
        return s.Mobile.CommissionedMasts.Count(id => s.Mobile.MastAims.TryGetValue(id, out var a) && a.PeakAwarded);
    }

    // ---- RF Interference Hunts (tool.rf-meter) -------------------------------------------------------

    /// <summary>Exact unit-sphere direction of an active interference source (matches TownBuilder.Place).</summary>
    public static V3 InterferenceDir(PlanetGen gen, RfInterferenceHunt hunt)
    {
        var site = gen.SiteById(hunt.NearSiteId) ?? gen.Town;
        return gen.OffsetDir(site, hunt.EastM, hunt.SouthM);
    }

    /// <summary>Live handheld RF field meter reading (distance, compass bearing, dBm) from player's position.</summary>
    public static InterferenceReading MeasureInterference(PlanetGen gen, V3 fromDir, RfInterferenceHunt hunt)
    {
        var a = fromDir.Normalized();
        var b = InterferenceDir(gen, hunt);
        double dist = gen.SurfaceDistance(a, b);

        var east = new V3(0, 1, 0).Cross(a).Normalized();
        if (east.LengthSq < 1e-6) east = new V3(1, 0, 0);
        var north = a.Cross(east).Normalized();
        var delta = b - a;
        var tang = delta - a * delta.Dot(a);
        double deg = (Math.Atan2(tang.Dot(east), tang.Dot(north)) * 180.0 / Math.PI + 360.0) % 360.0;
        int bearing = ((int)Math.Round(deg)) % 360;
        string[] pts = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        string compass = pts[((bearing + 22) / 45) % 8];

        // Realistic logarithmic drop-off: -44 dBm right on top of culprit, -98 dBm > 600 m away
        double norm = Math.Clamp(1.0 - Math.Log10(1.0 + dist / 8.0) / Math.Log10(1.0 + 650.0 / 8.0), 0.0, 1.0);
        int dbm = (int)Math.Round(-98.0 + norm * 54.0);
        string word = dist <= InterferenceClearRangeM ? "PEGGED — RIGHT HERE!"
            : dist <= 45.0 ? "VERY STRONG"
            : dist <= 140.0 ? "STRONG"
            : dist <= 320.0 ? "MODERATE"
            : "FAINT";
        return new InterferenceReading(dist, bearing, compass, dbm, word, dist <= InterferenceClearRangeM);
    }

    public static bool SpawnInterference(GameState s, bool force = false)
    {
        if (!IsUnlocked(s)) return false;
        s.Mobile ??= new();
        if (s.Mobile.ActiveInterference is not null) return false;
        bool hasMobile = s.Mobile.CommissionedMasts.Count > 0 || s.ProjectsDone.Contains("proj-first-mast");
        if (!hasMobile && !force) return false;

        var rng = new DetRng(DetRng.Derive(s.Seed, $"rf-hunt:{s.Day}:{s.Mobile.InterferenceCleared}"));
        if (!force && (s.Day - s.Mobile.LastInterferenceDay < 12 || !rng.ChancePermille(95)))
            return false;

        var tpl = Culprits[rng.Range(0, Culprits.Length)];
        string mastId = s.Mobile.CommissionedMasts.OrderBy(x => x, StringComparer.Ordinal).FirstOrDefault() ?? "mast-home-ridge";
        s.Mobile.ActiveInterference = new RfInterferenceHunt
        {
            Id = s.NewId("rf"),
            CulpritName = tpl.Name,
            Clue = tpl.Clue,
            AffectedMastId = mastId,
            NearSiteId = tpl.SiteId,
            EastM = tpl.EastM,
            SouthM = tpl.SouthM,
            StartedDay = s.Day,
        };
        s.Emit(EventKind.Defect,
            $"RF INTERFERENCE HUNT: {tpl.Name} spiking noise floor (-22 dBm) on {mastId}. {tpl.Clue} Use your RF field meter to locate and filter it.",
            s.Mobile.ActiveInterference.Id);
        return true;
    }

    public static (bool Ok, string Message) ClearInterference(GameState s, PlanetGen? gen = null)
    {
        s.Mobile ??= new();
        if (s.Mobile.ActiveInterference is not { } hunt)
            return (false, "Spectrum clean — no active RF interference to clear.");

        string name = hunt.CulpritName;
        s.Mobile.ActiveInterference = null;
        s.Mobile.InterferenceCleared++;
        s.Mobile.LastInterferenceDay = s.Day;
        s.Cash += InterferenceBounty;
        foreach (var c in s.Customers.Where(c => c.Live))
            c.Satisfaction = Math.Min(100, c.Satisfaction + 1);
        if (gen is not null) RecalcSubscribers(s, gen);

        s.Emit(EventKind.Work,
            $"RF interference cleared: fitted notch filter on {name} (+${InterferenceBounty} Regulator bounty).",
            hunt.Id);
        return (true, $"Notch filter fitted on {name}! Noise floor clean (+${InterferenceBounty} bounty).");
    }

    /// <summary>Daily Act 6 mobile ops tick called from Simulation.AdvanceDay (strictly no-op in Acts 0–5).</summary>
    public static void DailyTick(GameState s)
    {
        if (!IsUnlocked(s)) return;
        s.Mobile ??= new();

        // Occasional handover sector drift on a commissioned mast (Act 6+ only, isolated DetRng)
        if (s.Mobile.CommissionedMasts.Count > 0 && s.Mobile.DriftedMastId is null)
        {
            var driftRng = new DetRng(DetRng.Derive(s.Seed, $"mast-drift:{s.Day}"));
            if (driftRng.ChancePermille(45))
            {
                var ordered = s.Mobile.CommissionedMasts.OrderBy(x => x, StringComparer.Ordinal).ToList();
                string pick = ordered[driftRng.Range(0, ordered.Count)];
                s.Mobile.DriftedMastId = pick;
                s.Emit(EventKind.Defect,
                    $"Mobile handover drift reported on {pick}. Re-tune its cabinet console for a +${HandoverFixBonus} SLA bonus.",
                    pick);
            }
        }

        SpawnInterference(s, force: false);
    }

    // ---- Wholesale Roaming Settlement ---------------------------------------------------------------

    public static (bool CanSign, string? Reason) CanSignRoaming(GameState s, RoamingTier tier)
    {
        if (!IsUnlocked(s)) return (false, "Wholesale roaming agreements open in Act 6.");
        s.Mobile ??= new();
        if (tier <= s.Mobile.Roaming) return (false, "Already signed this tier or higher.");
        var spec = TermOf(tier);
        long cost = DifficultyRules.IsGod(s) ? 0 : spec.SetupCost;

        if (tier == RoamingTier.ReciprocalPact)
        {
            bool coverage = s.Mobile.CommissionedMasts.Count >= 2 || s.ProjectsDone.Contains("proj-cell-sites");
            if (!s.Mobile.PhoneShopOpen || !coverage)
                return (false, "Requires TELO Mobile Shop open + 2 commissioned masts (or Coast Cell Sites).");
        }
        else if (tier == RoamingTier.FullNationalHost)
        {
            bool backhaul = s.ProjectsDone.Contains("proj-backhaul");
            bool spectrum = SpectrumAuctionRules.WonCount(s) >= 1;
            int aligned = PeakAlignedCount(s);
            if (!backhaul || !spectrum || aligned < 3)
                return (false, $"Requires Fibre Backhaul + 1 Spectrum band + 3 peak-aimed masts ({aligned}/3).");
        }

        if (s.Cash < cost)
            return (false, $"Need ${cost:N0} interconnect fee (have ${s.Cash:N0}).");
        return (true, null);
    }

    public static (bool Ok, string Message) SignRoaming(GameState s, RoamingTier tier)
    {
        var (ok, reason) = CanSignRoaming(s, tier);
        if (!ok) return (false, reason ?? "Cannot sign roaming agreement.");

        var spec = TermOf(tier);
        long cost = DifficultyRules.IsGod(s) ? 0 : spec.SetupCost;
        s.Cash -= cost;
        s.Mobile.Roaming = tier;
        s.Emit(EventKind.Milestone,
            $"WHOLESALE ROAMING SIGNED: {spec.Name} (${cost:N0}). {spec.Summary}",
            $"roaming-{tier}");
        return (true, $"Signed {spec.Name}! {spec.Summary}");
    }

    /// <summary>Monthly off-net wholesale roaming outflow paid to NezTel (zero in Acts 0–5 and before proj-first-mast).</summary>
    public static long MonthlyRoamingOutflow(GameState s)
    {
        if (!IsUnlocked(s) || !s.ProjectsDone.Contains("proj-first-mast")) return 0;
        long gross = FirstMastRoamingBase + (s.ProjectsDone.Contains("proj-cell-sites") ? CoastCellsRoamingExtra : 0);
        var spec = TermOf(s.Mobile?.Roaming ?? RoamingTier.None);
        long afterTier = gross * spec.OutboundPct / 100;
        if (SpectrumAuctionRules.HasBand(s, SpectrumAuctionRules.Band2100))
            afterTier = afterTier * 65 / 100; // 2100 MHz keeps heavy data on-net (-35% roaming!)
        return afterTier;
    }

    /// <summary>Monthly inbound wholesale roaming revenue earned when NezTel visitors roam onto your peak-aimed masts.</summary>
    public static long MonthlyRoamingInbound(GameState s)
    {
        if (!IsUnlocked(s) || s.Mobile is null || s.Mobile.Roaming < RoamingTier.ReciprocalPact) return 0;
        var spec = TermOf(s.Mobile.Roaming);
        return PeakAlignedCount(s) * spec.InboundPerAlignedMast
             + SpectrumAuctionRules.WonCount(s) * spec.InboundPerBand;
    }

    // ---- Existing RICH3 Mast Commissioning, Shop & Monthly Ledger ------------------------------------

    public static void RecalcSubscribers(GameState s, PlanetGen gen)
    {
        s.Mobile ??= new();
        if (s.Mobile.CommissionedMasts.Count == 0)
        {
            s.Mobile.MobileSubscribers = 0;
            return;
        }
        var active = MastCoverage.FindHilltops(gen)
            .Where(m => s.Mobile.CommissionedMasts.Contains(m.Id))
            .ToList();
        var covered = MastCoverage.CoveredSites(gen, active);
        int raw = covered.Count * SubsPerCoveredSite;
        if (SpectrumAuctionRules.HasBand(s, SpectrumAuctionRules.Band900))
            raw = (raw * 12) / 10; // 900 MHz rural penetration (+20%)
        if (PeakAlignedCount(s) > 0)
            raw += PeakAlignedCount(s) * 6;
        s.Mobile.MobileSubscribers = s.Mobile.PhoneShopOpen ? (raw * 14) / 10 : raw;
    }

    public static (bool Ok, string Message) CommissionMast(GameState s, PlanetGen gen, string mastId)
    {
        s.Mobile ??= new();
        if (!IsUnlocked(s))
            return (false, "Hilltop mobile masts open in Act 6 (The Mobile Era).");
        if (IsCommissioned(s, mastId))
            return (false, "This mast is already live on TELO Mobile.");

        var mast = MastCoverage.FindHilltops(gen).FirstOrDefault(m => m.Id == mastId);
        if (mast is null)
            return (false, "Unknown mast site.");

        long cost = DifficultyRules.IsGod(s) ? 0 : MastCommissionCost;
        if (s.Cash < cost)
            return (false, $"Need ${cost} to commission {mast.Name}.");

        s.Cash -= cost;
        s.Mobile.CommissionedMasts.Add(mast.Id);
        EnsureAim(s, gen, mast);
        RecalcSubscribers(s, gen);

        s.Emit(EventKind.Milestone,
            $"Commissioned {mast.Name} (${cost})! {s.Mobile.CommissionedMasts.Count}/5 masts live · {s.Mobile.MobileSubscribers} mobile subscribers.",
            mast.Id);
        return (true, $"{mast.Name} is LIVE! ({s.Mobile.MobileSubscribers} mobile subs — crank azimuth & tilt to lock peak signal)");
    }

    public static (bool Ok, string Message) OpenPhoneShop(GameState s, PlanetGen gen)
    {
        s.Mobile ??= new();
        if (!IsUnlocked(s))
            return (false, "The Main Street Mobile Phone Shop opens in Act 6.");
        if (s.Mobile.PhoneShopOpen)
            return (false, "TELO Mobile Shop is already open for business.");

        long cost = DifficultyRules.IsGod(s) ? 0 : PhoneShopCost;
        if (s.Cash < cost)
            return (false, $"Need ${cost} to fit out the TELO Mobile Shop.");

        s.Cash -= cost;
        s.Mobile.PhoneShopOpen = true;
        RecalcSubscribers(s, gen);

        s.Emit(EventKind.Milestone,
            $"Opened the Main Street TELO Mobile Shop (${cost})! Mobile signups jumped 40% ({s.Mobile.MobileSubscribers} subs) & roaming counter open.",
            "shop.phone-shop");
        return (true, $"TELO Mobile Shop OPEN! +40% mobile signups ({s.Mobile.MobileSubscribers} subs) & wholesale roaming counter open.");
    }

    public static (bool Ok, string Message) TuneDriftedMast(GameState s, string mastId)
    {
        s.Mobile ??= new();
        if (s.Mobile.DriftedMastId != mastId)
            return (false, "Sector antennas aligned cleanly — no handover drift.");

        s.Mobile.DriftedMastId = null;
        s.Mobile.HandoverFixes++;
        s.Cash += HandoverFixBonus;
        s.Emit(EventKind.Work, $"Re-tuned mobile handover sector on {mastId} (+${HandoverFixBonus} SLA bonus).", mastId);
        return (true, $"Handover tuned! +${HandoverFixBonus} bonus.");
    }

    public static long MonthlyRevenue(GameState s)
    {
        if (s.Mobile is null) return SpectrumAuctionRules.MonthlySpectrumBonus(s);
        long baseRev = s.Mobile.CommissionedMasts.Count * MonthlyRevenuePerMast;
        long alignedRev = PeakAlignedCount(s) * PeakAlignedMonthlyBonus;
        long shopRev = s.Mobile.PhoneShopOpen
            ? s.Mobile.MobileSubscribers * MonthlyRevenuePerShopSub * (SpectrumAuctionRules.HasBand(s, SpectrumAuctionRules.Band1800) ? 125 : 100) / 100
            : 0;
        long specRev = SpectrumAuctionRules.MonthlySpectrumBonus(s);
        long roamIn = MonthlyRoamingInbound(s);
        return baseRev + alignedRev + shopRev + specRev + roamIn;
    }

    /// <summary>Act 6 monthly mobile operating bills (off-net roaming + Regulator spectrum licences; $0 in Acts 0–5).</summary>
    public static long MonthlyCost(GameState s) =>
        MonthlyRoamingOutflow(s) + SpectrumAuctionRules.MonthlyLicenceCost(s);
}
