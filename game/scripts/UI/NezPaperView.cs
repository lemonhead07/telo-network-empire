using Godot;
using Telo.Game.Audio;
using Telo.Sim.Content;
using Telo.Sim.Net;
using Telo.Sim.Nez;
using Telo.Sim.Planet;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// In-hand viewer for NezTel rivalry &amp; Act 6 Mobile papers (RICH3 + FULL2, HeldPaper):
/// - Council Notice mode: full Borough Council pole-attachment fee notice &amp; live councillor roll-call.
/// - Leaflet mode: glossy NezTel monopoly flyer with [1] to Match their price cut straight from your hand.
/// - SpectrumAuction mode (FULL2): live 900/1800/2100 MHz bidding sheet &amp; faxed rival NezTel bids ([1]-[4] bid).
/// - RoamingSheet mode (FULL2): wholesale roaming settlement term sheet at the Phone Shop counter ([1]-[3] sign).
/// - RfMeter mode (FULL2): live handheld RF field meter sweep toward active interference + 5-mast dBm table.
/// </summary>
public partial class NezPaperView : ModalView
{
    public enum PaperKind { Council, Leaflet, SpectrumAuction, RoamingSheet, RfMeter, PrivacyFolder, NezMergerFax, EpilogueDossier }

    public Simulation Sim { get; set; } = null!;
    public ContentDb Content { get; set; } = null!;
    public PlanetGen? Planet { get; set; }
    public Func<V3>? PlayerDir { get; set; }
    public PaperKind Kind { get; set; }
    public Action<string>? OnChanged { get; set; }

    private const int Big = 32, Med = 25, Small = 21;

    public override void Rebuild()
    {
        Clear(Body);
        Clear(Footer);
        var s = Sim.State;
        Body.AddThemeConstantOverride("separation", 5);
        if (Kind == PaperKind.EpilogueDossier)
        {
            PageTotal = 2;
            PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);
            BuildEpilogueDossier(s);
            PageNumber(24);
            return;
        }
        PageTotal = 1;
        PageNo = 0;

        switch (Kind)
        {
            case PaperKind.Council:
                BuildCouncil(s);
                break;
            case PaperKind.Leaflet:
                BuildLeaflet(s);
                break;
            case PaperKind.SpectrumAuction:
                BuildSpectrumAuction(s);
                break;
            case PaperKind.RoamingSheet:
                BuildRoamingSheet(s);
                break;
            case PaperKind.RfMeter:
                BuildRfMeter(s);
                break;
            case PaperKind.PrivacyFolder:
                BuildPrivacyFolder(s);
                break;
            case PaperKind.NezMergerFax:
                BuildNezMergerFax(s);
                break;
        }

        PageNumber(24);
    }

    private void BuildCouncil(GameState s)
    {
        var n = s.Campaign;
        var (against, seats) = NezMoves.Vote(s, Content);
        Title.Text = "BOROUGH COUNCIL NOTICE";
        Title.AddThemeFontSizeOverride("font_size", Big);

        Text(Body, n.PoleFee
            ? $"APPROVED LEVY: ${NezMoves.PoleFeePerMonth}/month on private telephone poles."
            : $"PROPOSED LEVY: ${NezMoves.PoleFeePerMonth}/month on private telephone poles (Vote: {s.DateOf(n.PoleVote)}).", Med)
            .Modulate = new Color(0.14f, 0.30f, 0.20f);

        Text(Body, $"Live tally: {against} of {seats} councillors currently oppose NezTel's levy.", Small);
        Text(Body, "COUNCILLOR ROLL-CALL (businesses served):", Med);
        foreach (var lot in NezMoves.Council(s, Content))
        {
            var cust = TownRules.CustomerAt(s, lot.Id);
            string stance = cust is { Live: true, Installed: true } && cust.Satisfaction >= NezMoves.CouncillorContent
                ? "NO (backs TELO)"
                : cust is { Live: true }
                    ? $"UNDECIDED (sat {cust.Satisfaction})"
                    : "YES (not yet on TELO)";
            Text(Body, $"• {lot.Resident,-28} — {stance}", Small);
        }
        if (seats == 0)
            Text(Body, "No council seats populated yet — connect local shops to sway future votes!", Small);
    }

    private void BuildLeaflet(GameState s)
    {
        var cut = s.Campaign.CutTown is { } t ? Content.Project(t) : null;
        Title.Text = "NEZTEL SPECIAL OFFER";
        Title.AddThemeFontSizeOverride("font_size", Big);

        if (cut is not null)
        {
            Text(Body, $"\"${NezMoves.CutPerLine} OFF LINE RENTAL IN {cut.Reward.RegionName.ToUpperInvariant()}!\"", Med)
                .Modulate = new Color(0.68f, 0.14f, 0.14f);
            Text(Body, s.Campaign.Matched > 0
                ? "STATUS: You matched NezTel's price cut — holding every valley line!"
                : "STATUS: Undercutting your rental rate! Press [1] to MATCH their cut for this town.", Small);
        }

        var oldTowns = OldTowns.RestlessTowns(s, Content).ToList();
        if (oldTowns.Count > 0)
        {
            Text(Body, "RESTLESS DIAL-UP TOWNS:", Med).Modulate = new Color(0.46f, 0.24f, 0.08f);
            foreach (var ot in oldTowns)
                Text(Body, $"• {ot.Reward.RegionName} — NezTel leafleting until its exchange upgrade is built.", Small);
        }
        if (cut is null && oldTowns.Count == 0)
            Text(Body, "No active monopoly leaflets right now.", Small);
    }

    private void BuildSpectrumAuction(GameState s)
    {
        SpectrumAuctionRules.EnsureOpen(s);
        int won = SpectrumAuctionRules.WonCount(s);
        Title.Text = "SPECTRUM AUCTION & NEZTEL FAXES";
        Title.AddThemeFontSizeOverride("font_size", Big);

        Text(Body, $"Cash: ${s.Cash:N0}   ·   Licences won: {won}   ·   Licence fees: ${SpectrumAuctionRules.MonthlyLicenceCost(s):N0}/mo", Med)
            .Modulate = new Color(0.10f, 0.34f, 0.38f);

        var blocks = SpectrumAuctionRules.ActiveCatalog(s);
        for (int i = 0; i < blocks.Count; i++)
        {
            var def = blocks[i];
            var st = SpectrumAuctionRules.StateOf(s, def.Id);
            long nextBid = SpectrumAuctionRules.NextBidAmount(s, def.Id);
            string tag = st.Status switch
            {
                SpectrumBlockStatus.WonByPlayer => $"WON BY TELO (${st.HighBid:N0})",
                SpectrumBlockStatus.WonByNezTel => $"WON BY NEZTEL (${st.HighBid:N0})",
                SpectrumBlockStatus.Bidding when st.Leader == "player" => $"TELO LEADS ${st.HighBid:N0} (awaiting hammer/fax)",
                SpectrumBlockStatus.Bidding => $"NEZTEL LEADS ${st.HighBid:N0} — [{i + 1}] Raise to ${nextBid:N0}",
                _ => $"OPEN — [{i + 1}] Bid ${nextBid:N0} (reserve)",
            };
            var line = Text(Body, $"[{i + 1}] {def.BandLabel} — {tag}", Med);
            line.Modulate = st.Status == SpectrumBlockStatus.WonByPlayer
                ? new Color(0.12f, 0.44f, 0.22f)
                : st.Leader == "neztel"
                    ? new Color(0.68f, 0.14f, 0.14f)
                    : new Color(0.14f, 0.16f, 0.22f);
            Text(Body, $"    {def.Benefit}  ·  Licence ${def.MonthlyLicenceFee:N0}/mo", Small)
                .Modulate = new Color(0.32f, 0.30f, 0.26f);
        }

        Text(Body, "MERIDIAN BID DESK FAXES:", Med).Modulate = new Color(0.24f, 0.20f, 0.42f);
        var faxes = s.Spectrum?.RivalFaxes;
        if (faxes is null || faxes.Count == 0)
            Text(Body, "• No rival counter-bids yet. Lodge an opening bid [1-3] to start the clock.", Small);
        else
            foreach (var fax in faxes.Take(3))
                Text(Body, $"• {fax}", Small);

        Text(Body, "[1-4] Lodge/raise bid   ·   Escrow refunded if outbid   ·   [G] Put down", 20)
            .Modulate = new Color(0.40f, 0.35f, 0.28f);
    }

    private void BuildRoamingSheet(GameState s)
    {
        Title.Text = "WHOLESALE ROAMING TERM SHEET";
        Title.AddThemeFontSizeOverride("font_size", Big);

        var cur = s.Mobile?.Roaming ?? RoamingTier.None;
        var curSpec = MobileRules.TermOf(cur);
        long outCost = MobileRules.MonthlyRoamingOutflow(s);
        long inRev = MobileRules.MonthlyRoamingInbound(s);
        int aligned = MobileRules.PeakAlignedCount(s);
        int bands = SpectrumAuctionRules.WonCount(s);

        Text(Body, $"Current deal: {curSpec.Name}", Med).Modulate = new Color(0.10f, 0.34f, 0.38f);
        Text(Body, $"Monthly roaming: -${outCost:N0} outbound  /  +${inRev:N0} inbound  ·  Aligned masts: {aligned}/5  ·  Bands: {bands}", Small);

        RoamingTier[] options = { RoamingTier.CappedWholesale, RoamingTier.ReciprocalPact, RoamingTier.FullNationalHost };
        for (int i = 0; i < options.Length; i++)
        {
            var tier = options[i];
            var spec = MobileRules.TermOf(tier);
            bool owned = cur >= tier;
            var (canSign, why) = MobileRules.CanSignRoaming(s, tier);
            string head = owned
                ? $"[{i + 1}] {spec.Name} — SIGNED"
                : canSign
                    ? $"[{i + 1}] SIGN {spec.Name} (${(DifficultyRules.IsGod(s) ? 0 : spec.SetupCost):N0})"
                    : $"[{i + 1}] {spec.Name} (${spec.SetupCost:N0}) — LOCKED";
            var lbl = Text(Body, head, Med);
            lbl.Modulate = owned
                ? new Color(0.12f, 0.44f, 0.22f)
                : canSign ? new Color(0.10f, 0.28f, 0.48f) : new Color(0.48f, 0.34f, 0.24f);
            Text(Body, $"    {spec.Summary}", Small);
            if (!owned && !canSign && why is not null)
                Text(Body, $"    Needs: {why}", Small).Modulate = new Color(0.60f, 0.22f, 0.18f);
        }

        Text(Body, "[1-3] Sign wholesale roaming tier   ·   [G] Put down", 20)
            .Modulate = new Color(0.40f, 0.35f, 0.28f);
    }

    private void BuildRfMeter(GameState s)
    {
        Title.Text = "TELO RF-1 FIELD METER";
        Title.AddThemeFontSizeOverride("font_size", Big);

        if (s.Mobile?.ActiveInterference is { } hunt && Planet is not null && PlayerDir is not null)
        {
            var r = MobileRules.MeasureInterference(Planet, PlayerDir(), hunt);
            int bars = Math.Clamp((r.SignalDbm + 98) / 5, 1, 10);
            string meterBar = new string('#', bars) + new string('-', 10 - bars);
            Text(Body, $"ACTIVE RF INTERFERENCE: {hunt.CulpritName.ToUpperInvariant()}", Med)
                .Modulate = new Color(0.72f, 0.16f, 0.12f);
            Text(Body, $"[{meterBar}]  {r.SignalDbm} dBm  ·  {r.Compass} ({r.BearingDeg:000}°)  ·  {r.DistanceM:0} m  ({r.StrengthWord})", Med)
                .Modulate = r.InClearRange ? new Color(0.10f, 0.50f, 0.22f) : new Color(0.64f, 0.32f, 0.08f);
            Text(Body, $"Clue: {hunt.Clue}", Small);
        }
        else
        {
            Text(Body, $"NOISE FLOOR CLEAN (-104 dBm)   ·   Hunts cleared: {s.Mobile?.InterferenceCleared ?? 0}", Med)
                .Modulate = new Color(0.12f, 0.42f, 0.24f);
        }

        Text(Body, "HILLTOP MAST ALIGNMENT:", Med);
        if (Planet is not null)
        {
            foreach (var m in MastCoverage.FindHilltops(Planet))
            {
                bool live = MobileRules.IsCommissioned(s, m.Id);
                if (!live)
                {
                    Text(Body, $"• {m.Name,-22} — STANDBY (commission on site)", Small);
                    continue;
                }
                var mr = MobileRules.SignalReading(s, Planet, m);
                string tag = mr.InterferenceHit ? "JAMMED!" : mr.PeakLocked ? "PEAK LOCK" : $"aim -> {mr.TargetSiteName}";
                string drift = s.Mobile?.DriftedMastId == m.Id ? " [DRIFT]" : "";
                Text(Body, $"• {m.Name,-22} AZ {mr.AzimuthDeg:000}° T{mr.TiltDeg}° · {mr.SignalDbm} dBm ({mr.ScorePct}%) {tag}{drift}", Small);
            }
        }

        Text(Body, "Walk toward higher dBm to find rogue RF transmitters   ·   [G] Put down", 20)
            .Modulate = new Color(0.40f, 0.35f, 0.28f);
    }

    private void BuildPrivacyFolder(GameState s)
    {
        var pl = s.Platform ?? new();
        Title.Text = "CONFIDENTIAL — SUBSCRIBER DATA PRIVACY";
        Title.AddThemeFontSizeOverride("font_size", Big);

        Text(Body, $"Status: {PlatformRules.PrivacyLabel(pl.Privacy)}   ·   Cash: ${s.Cash:N0}", Med)
            .Modulate = pl.Privacy == PrivacyStance.ProtectCustomers
                ? new Color(0.12f, 0.44f, 0.22f)
                : pl.Privacy == PrivacyStance.MonetiseTelemetry
                    ? new Color(0.68f, 0.16f, 0.14f)
                    : new Color(0.14f, 0.28f, 0.42f);

        Text(Body, "Every household DNS lookup, mobile tower ping and streaming log crosses Halden's 42U core. A national data broker has delivered a ready-to-sign contract on your desk.", Small);

        if (pl.Privacy == PrivacyStance.Undecided)
        {
            long protectCost = DifficultyRules.IsGod(s) ? 0 : PlatformRules.ProtectSetupCost;
            var opt1 = Text(Body, $"[1] BURN THE FOLDER — Publish TELO Zero-Logs Charter (-${protectCost:N0})", Med);
            opt1.Modulate = new Color(0.12f, 0.44f, 0.22f);
            Text(Body, $"    +{PlatformRules.ProtectBonusSubs:N0} privacy-loyal subs, +12 valley trust, Regulator commendation (+${PlatformRules.ProtectRegulatorGrant}).", Small);

            var opt2 = Text(Body, $"[2] SIGN TELEMETRY BROKERAGE DEAL (+${PlatformRules.MonetiseSigningBonus:N0} now, +${PlatformRules.MonetiseMonthlyRevenue:N0}/mo)", Med);
            opt2.Modulate = new Color(0.68f, 0.22f, 0.12f);
            Text(Body, $"    Lucrative monthly cash — triggers Halden Chronicle inquiry & Regulator compliance audit (-${PlatformRules.MonetiseRegulatorFine:N0} fine).", Small);
        }
        else
        {
            Text(Body, $"Decision recorded on {s.DateOf(pl.PrivacyDay)}.", Small);
            if (!string.IsNullOrWhiteSpace(pl.RegulatorNote))
                Text(Body, $"REGULATOR: {pl.RegulatorNote}", Small).Modulate = new Color(0.22f, 0.26f, 0.46f);
        }

        Text(Body, pl.Privacy == PrivacyStance.Undecided ? "[1] Burn & Protect   ·   [2] Sign & Monetise   ·   [G] Put down" : "[G] Put down", 20)
            .Modulate = new Color(0.40f, 0.35f, 0.28f);
    }

    private void BuildNezMergerFax(GameState s)
    {
        var pl = s.Platform ?? new();
        Title.Text = "THERMAL FAX — NEZTEL HEAD OFFICE (NADIR)";
        Title.AddThemeFontSizeOverride("font_size", Big);

        Text(Body, $"Status: {PlatformRules.NezForkLabel(pl.NezFork)}   ·   Cash: ${s.Cash:N0}", Med)
            .Modulate = new Color(0.16f, 0.26f, 0.44f);

        Text(Body, "\"To the Engineer at 1 Main Street — You built a real backbone out of a rented workshop. Stop fighting us across the bay. Countersign below to form one Joint National Platform, or come to Nadir and try to take our home exchange.\"", Small);
        Text(Body, "Margin note (pencil, eerily familiar handwriting): \"Don't forget the drip loop.\"", Small)
            .Modulate = new Color(0.48f, 0.30f, 0.12f);

        if (pl.NezFork == NezForkChoice.Undecided)
        {
            long contestCost = DifficultyRules.IsGod(s) ? 0 : PlatformRules.ContestNadirEntryCost;
            var opt1 = Text(Body, $"[1] TEAR UP FAX — Contest Nadir Independently (-${contestCost:N0})", Med);
            opt1.Modulate = new Color(0.12f, 0.42f, 0.28f);
            Text(Body, $"    +{PlatformRules.ContestNadirSubs:N0} subs, +${PlatformRules.ContestNadirMonthlyRevenue:N0}/mo wholesale peering, +6 valley pride (tougher NOC storms).", Small);

            var opt2 = Text(Body, $"[2] COUNTERSIGN JOINT NATIONAL PLATFORM (+${PlatformRules.MergeSettlementBonus:N0} now, +${PlatformRules.MergeMonthlyRevenue:N0}/mo)", Med);
            opt2.Modulate = new Color(0.56f, 0.24f, 0.14f);
            Text(Body, $"    +{PlatformRules.MergeSubs:N0} subs, -${PlatformRules.MergeMonthlyOverhead:N0}/mo joint compliance overhead, -6 valley warmth.", Small);
        }
        else
        {
            Text(Body, $"Reply faxed to Nadir on {s.DateOf(pl.NezForkDay)}.", Small);
        }

        Text(Body, pl.NezFork == NezForkChoice.Undecided ? "[1] Contest Nadir   ·   [2] Merge with NezTel   ·   [G] Put down" : "[G] Put down", 20)
            .Modulate = new Color(0.40f, 0.35f, 0.28f);
    }

    private void BuildEpilogueDossier(GameState s)
    {
        var ep = FinaleRules.BuildEpilogue(s, Content);
        Body.AddThemeConstantOverride("separation", 10);
        const int epBig = 40, epMed = 31, epSmall = 26;
        if (PageNo == 0)
        {
            Title.Text = $"EXCHANGE 0 — EPILOGUE ({ep.SpanText})";
            Title.AddThemeFontSizeOverride("font_size", epBig);

            Text(Body, ep.RevealQuote, epMed).Modulate = new Color(0.08f, 0.30f, 0.20f);
            Text(Body, $"LIFETIME LEDGER ({ep.DaysPlayed:N0} days from 1 Main Street):", epMed)
                .Modulate = new Color(0.14f, 0.20f, 0.38f);
            Text(Body, $"• Cash reserve: ${ep.Cash:N0}   ·   Total lines: {ep.TotalSubscribers:N0} ({ep.LiveSubscribers} hand-wired)", epSmall);
            Text(Body, $"• Infrastructure built: {ep.ProjectsDone} projects   ·   Empire Milestones: {ep.MilestonesEarned}/{ep.MilestonesTotal}", epSmall);
            Text(Body, $"• Strange jobs: {ep.QuestsDone}/{ep.QuestsTotal}   ·   Trade Guild certs: {ep.CertificationsEarned}/{ep.CertificationsTotal}", epSmall);
            Text(Body, $"• Orbital relays: {ep.SatellitesLaunched}/3 ({(ep.OrbitShielded ? "Solar-Shielded" : "Unshielded")})   ·   NOC Storms: {ep.AlarmStormsCleared}", epSmall);
            Text(Body, $"• 2034 Blackout: {ep.BlackoutDaysTaken} day(s)   ·   Loans repaid: {ep.LoansRepaid}   ·   Van: {ep.VanOdometerKm:0.0} km", epSmall);
            Text(Body, "Scroll wheel for Page 2 (History & Open Sandbox)   ·   [G] Put down", 22)
                .Modulate = new Color(0.38f, 0.33f, 0.26f);
        }
        else
        {
            Title.Text = "HISTORY REMEMBERED & OPEN SANDBOX";
            Title.AddThemeFontSizeOverride("font_size", epBig);

            Text(Body, "DATA PRIVACY:", epMed).Modulate = new Color(0.12f, 0.34f, 0.22f);
            Text(Body, ep.PrivacyVerdict, epSmall);

            Text(Body, "NEZTEL & NADIR:", epMed).Modulate = new Color(0.18f, 0.20f, 0.44f);
            Text(Body, ep.NezVerdict, epSmall);

            Text(Body, "WHAT COMES NEXT:", epMed).Modulate = new Color(0.48f, 0.26f, 0.08f);
            Text(Body, ep.SandboxLine, epSmall);
            Text(Body, $"Wonders discovered: {ep.WondersDiscovered}/12   ·   The valley, the ocean cable, Halden, and orbit remain yours to run.", epSmall);
            Text(Body, "Scroll wheel for Page 1   ·   [G] Put down", 22)
                .Modulate = new Color(0.38f, 0.33f, 0.26f);
        }
    }

    public override bool OnKey(InputEventKey key)
    {
        if (!key.Pressed || key.Echo) return false;
        if (Kind == PaperKind.Leaflet && key.Keycode == Key.Key1 && NezMoves.CanMatch(Sim.State))
        {
            bool ok = NezMoves.Match(Sim.State, Content);
            Sfx.Play(ok ? "coin.chime" : "ui.no");
            OnChanged?.Invoke(ok ? "Matched NezTel's price cut — holding your subscribers!" : "Couldn't match right now.");
            Rebuild();
            return true;
        }

        int num = key.Keycode switch
        {
            Key.Key1 or Key.Kp1 => 1,
            Key.Key2 or Key.Kp2 => 2,
            Key.Key3 or Key.Kp3 => 3,
            Key.Key4 or Key.Kp4 => 4,
            _ => 0,
        };
        if (num > 0 && Kind == PaperKind.SpectrumAuction)
        {
            var blocks = SpectrumAuctionRules.ActiveCatalog(Sim.State);
            if (num <= blocks.Count)
            {
                var (ok, msg) = SpectrumAuctionRules.PlaceBid(Sim.State, blocks[num - 1].Id);
                Sfx.Play(ok ? "coin.chime" : "ui.no");
                OnChanged?.Invoke(msg);
                Rebuild();
                return true;
            }
        }
        if (num is >= 1 and <= 3 && Kind == PaperKind.RoamingSheet)
        {
            RoamingTier[] options = { RoamingTier.CappedWholesale, RoamingTier.ReciprocalPact, RoamingTier.FullNationalHost };
            var (ok, msg) = MobileRules.SignRoaming(Sim.State, options[num - 1]);
            Sfx.Play(ok ? "coin.chime" : "ui.no");
            OnChanged?.Invoke(msg);
            Rebuild();
            return true;
        }
        if (num is 1 or 2 && Kind == PaperKind.PrivacyFolder)
        {
            var choice = num == 1 ? PrivacyStance.ProtectCustomers : PrivacyStance.MonetiseTelemetry;
            var (ok, msg) = PlatformRules.DecidePrivacy(Sim.State, choice);
            Sfx.Play(ok ? "work.done" : "ui.no");
            OnChanged?.Invoke(msg);
            Rebuild();
            return true;
        }
        if (num is 1 or 2 && Kind == PaperKind.NezMergerFax)
        {
            var choice = num == 1 ? NezForkChoice.ContestNadir : NezForkChoice.MergeWithNezTel;
            var (ok, msg) = PlatformRules.DecideNezFork(Sim.State, choice);
            Sfx.Play(ok ? "work.done" : "ui.no");
            OnChanged?.Invoke(msg);
            Rebuild();
            return true;
        }
        return base.OnKey(key);
    }
}
