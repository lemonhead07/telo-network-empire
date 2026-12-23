using System.Text.Json;
using Telo.Sim.Content;
using Telo.Sim.World;

namespace Telo.Sim.Save;

/// <summary>Versioned JSON save. Serialise the simulation, rebuild the view — never save engine objects.</summary>
public static class SaveCodec
{
    public static string ToJson(GameState s) => JsonSerializer.Serialize(s, ContentDb.Json);

    /// <param name="content">Needed to migrate saves from before staff were named people (v5 and earlier). Optional otherwise.</param>
    public static GameState FromJson(string json, ContentDb? content = null)
    {
        var s = JsonSerializer.Deserialize<GameState>(json, ContentDb.Json) ?? throw new InvalidDataException("Empty save");
        if (s.Version > GameState.CurrentVersion)
            throw new InvalidDataException($"Save is from a newer build (v{s.Version}).");
        // Migrate older versions one step at a time (v1 -> v2 -> ...).
        if (s.Version < 2) { s.Faults ??= new(); s.TechInstalls = 0; } // v2: surfaced faults became repair visits; staff installs are counted
        if (s.Version < 3) s.Lines ??= new(); // v3: pole lines built by hand
        if (s.Version < 4) // v4: exchanges and lines in, line cards, evening reports, saved installs, head starts
        {
            s.Installs ??= new(); s.HeadStartDays ??= new(); s.Orders ??= new();
            foreach (var cust in s.Customers) cust.Products ??= new();
            if (s.Exchanges is null || s.Exchanges.Count == 0) s.Exchanges = new() { new Exchange { Id = "ex-town", Name = "Main Street" } };
        }
        if (s.Version < 5) s.BoardFiles ??= new(); // v5: Board accounts (default: everyone already let in), file area, night mail
        if (s.Version < 6) // v6: the clock, staff as named people, job tickets, the depot
        {
            s.StaffMembers ??= new(); s.Assigned ??= new();
            Work.WorkRules.RestoreHires(s, content);
        }
        if (s.Version < 7) { s.Switch ??= new(); Net.SwitchRules.Rebuild(s, content); } // v7: the switchboard is a persistent object
        if (s.Version < 8) s.Actors ??= new(); // v8: actors (place, hands, kit, van) live in the simulation
        if (s.Version < 9) s.Texts ??= new(); // v9: texts on PIP's phone
        if (s.Version < 10) s.Plans ??= new(); // v10: the day planner
        if (s.Version < 11) s.NezLots ??= new(); // v11: Nez takes territory
        if (s.Version < 12) { s.SleepDebt = 0; s.LastSleep = Town.SleepRules.Need; } // v12: sleep debt; older saves wake rested
        // v13: ads and the daily job cap (new fields default to zero: no ads, nothing done today)
        if (s.Version < 14) s.Appointments ??= new(); // v14: appointments and the job clock
        // v15: service level (line-days up, counted from now on) and VIP bookings (none yet): new fields default to zero/null
        if (s.Version < 17)   // v17: projects. A save already past a project's gate gets it as built, so nobody loses a street they had
        {
            s.Projects ??= new(); s.ProjectsDone ??= new(); s.RegionSigned ??= new();
            foreach (var lot in (content?.Lots.Values ?? Enumerable.Empty<Content.LotDef>()).Where(l => l.NeedsProject is not null))
                if (s.Households.TryGetValue(lot.Id, out var h) && h.Status == HouseholdStatus.Signed) s.ProjectsDone.Add(lot.NeedsProject!);
        }
        if (s.Version is >= 7 and < 16 && s.Switch is { } board)   // v16: the board grows to 32; the two spare ports move from 16-17 to 40-41
        {
            int Move(int port) => port is 16 or 17 ? port - 16 + Net.SwitchRules.SpareBase : port;
            foreach (var p in board.Positions) p.Jumper = p.Jumper >= 0 ? Move(p.Jumper) : p.Jumper;
            board.TestedPorts = board.TestedPorts.Select(Move).ToList();
            board.FaultyPorts = board.FaultyPorts.Select(Move).ToList();
        }
        if (s.Version is >= 16 and < 18 && s.Switch is { } grown)   // v18: villages bring panels (up to 48); the spares move from 40-41 to 64-65
        {
            int Move(int port) => port is 40 or 41 ? port - 40 + Net.SwitchRules.SpareBase : port;
            foreach (var p in grown.Positions) p.Jumper = p.Jumper >= 0 ? Move(p.Jumper) : p.Jumper;
            grown.TestedPorts = grown.TestedPorts.Select(Move).ToList();
            grown.FaultyPorts = grown.FaultyPorts.Select(Move).ToList();
        }
        // panels follow from what is built, so they are worked out on every load: v17 saves get their villages' panels, and a
        // save that built the Millbrook exchange before it brought a panel (EA3a) gets that one too
        if (s.Switch is { } sw && content is not null)
            sw.ExtraPanels = s.ProjectsDone.Sum(id => content.Project(id)?.Reward.Panels ?? 0);
        if (s.Version < 19 && s.ActIndex >= 5) s.ActIndex++;   // v19 (D46): Act 5 is now The Core; mobile and later acts move up one
        if (s.Version < 20) s.Parts ??= new();   // v20 (EA2b): parts bought at the Yard; a project already under way keeps going
        if (s.Version < 21) s.OnJob = null;      // v21 (D63): the clock follows the job on it; an older save had none, so it starts on the next one
        if (s.Version < 22) s.Evening = new();   // v22 (EV1): the evening at the board; an older save has no cords in and starts with tonight
        // v23 (HO2): a project's crossed pair and revisit; an older save has neither, so nothing is crossed (the fields' defaults)
        if (s.Version < 24) s.Quests ??= new();   // v24 (QU1): strange jobs; an older save has none offered yet
        if (s.Version < 25 && s.Switch is { } frame && content is not null) Net.SwitchRules.LandAlreadyBuilt(s, content);   // v25 (SB2): cables already built are landed and tested
        // v26 (DP3): the modem ladder; an older save's steps on sale arrive on the first morning after it loads, and nobody has rung yet
        if (s.Version < 26) { s.Calls ??= new(); s.Arrived ??= new(); }
        // v27 (DP5): storm days; an older save has no site down and has seen no storm
        if (s.Version < 27) { s.Down ??= new(); s.DownDays ??= new(); }
        if (s.Version < 28)
        {
            // DP6: a town already signed up in full counts as full (its losses come back slowly); nobody has been leafleted yet
            s.RegionFull ??= new(); s.Leafleted ??= new();
            if (content is not null)
                foreach (var p in content.Projects.Where(p => p.Reward.Region > 0 && s.RegionSigned.GetValueOrDefault(p.Id) >= p.Reward.Region)) s.RegionFull.Add(p.Id);
        }
        if (s.Version < 29) s.Campaign ??= new();   // DP4: NezTel's moves begin with the next act's first morning
        if (s.Version < 30)   // IN1: old defects stay the weather's (Kind's default); a half-done install has none of the standard done
            foreach (var p in s.Installs.Values) p.Standard ??= Array.Empty<bool>();
        if (s.Version < 31)   // IN2: a half-done install's terminations went in seated (the old dice were slips, kept as they were)
            foreach (var p in s.Installs.Values) p.Seats ??= Array.Empty<int>();
        if (s.Version < 32) s.Sheets ??= new();   // IN3: no sheets before the job sheet
        // v33 (HO4): defects and faults say which part of the line they're in; older ones don't (null: RepairJob.StageOf decides)
        if (s.Version < 35) s.WorldYear = new Core.GameDate(s.Day).ToDate().Year;   // YR1: the clock's year; the simulation catches it up with progress on load
        if (s.Version < 34)   // v34 (DR1): dreams; an older save has dreamt every dream up to its act (and after what it has built)
        {
            s.Dreamt ??= new();
            if (content is not null) foreach (var d in Town.DreamRules.Past(s, content)) s.Dreamt.Add(d.Id);
        }
        if (s.Version < 36)   // v36 (CAL1): full shelves, nothing in the post; the magazine knows what this year has made
        {
            s.Shelf ??= new(); s.SolOrdered ??= new(); s.Boxes ??= new(); s.Parcels ??= new(); s.Known ??= new();
            if (content is not null) Town.Stock.Start(s, content);
        }
        if (s.Version < 37)   // v37 (FIT1): every coil still in, no pair cleared
        {
            s.Deloaded ??= new(); s.Cleared ??= new();
        }
        // v38 (FX1): street faults; an older save has none open and has fixed none (the fields' defaults)
        if (s.Version < 39)   // v39 (NET1): cable pair gain, cut-overs and exchange port cards
        {
            s.PairGainUnits ??= new(); s.PairGainCustomers ??= new(); s.CutOver ??= new();
            s.PortCardsFitted ??= new(); s.PortCardsStock ??= new();
        }
        if (s.Version < 40) s.Plots ??= new();   // v40 (GROW1): building plots start empty on older saves
        if (s.Version < 41) s.DelegatedProjects ??= new();   // v41 (EA4): no projects handed to crews on older saves
        if (s.Version < 42) s.Racks ??= new();               // v42 (DC3): Halden & site racks initialised on demand
        if (s.Version < 43) s.Topology ??= new();            // v43 (DC4): pin board initialised on demand
        if (s.Version < 44) s.DcOps ??= new();               // v44 (DC7/DC8): cross-connects, remote hands, 2nd generator
        if (s.Version < 45) s.Migration ??= new();           // v45 (DC9b): Migration Night server checklist
        if (s.Version < 46) { s.FrameCutover ??= new(); s.RecordDrifts ??= new(); }   // v46 (SB4 + RC1)
        if (s.Version < 47) s.Gear ??= new();   // v47 (GEAR1): personal gear, fleet upgrades, workshop HQ & fuel
        if (s.Version < 48) { s.Fitness ??= new(); s.StreetLife ??= new(); s.TownInvest ??= new(); }   // v48 (WORLD-PACK1)
        if (s.Version < 49) s.Explore ??= new();   // v49 (WORLD-PACK2): planet wonder discoveries & specialist fleet
        if (s.Version < 50) s.Living ??= new();    // v50 (LIVE1): Route 42 bus, daily errands, Saturday market, Walkman tapes & overtime
        if (s.Version < 51) s.Inbox ??= new();     // v51 (IW4): Physical room event delivery inbox (mail tray, fax roll, desk radio)
        if (s.Version < 52) s.Contracts ??= new(); // v52 (CONTRACTS): Commercial tenders & monthly SLA retainers
        // v53 (FRONT1): Difficulty defaults to Standard, GodAssist defaults to false on older saves
        if (s.Version < 54)   // v54 (SB5): dead jumpers, frame twists & cable exhaustion alerts
        {
            s.Switch.DeadJumpers ??= new();
            s.Switch.ExhaustionAlerts ??= new();
            s.Switch.BlownLampPort = -1;
        }
        if (s.Version < 55)   // v55 (RICH1): founder's credit/bank loans, Chronicle ad state & street neighbours
        {
            s.Finance ??= new();
            s.Neighbours ??= new();
        }
        if (s.Version < 56)   // v56 (RICH2): weekly trade bulletins, warranty credits & crew morale/ranks
        {
            s.MarketEvents ??= new();
            s.CrewMorale ??= new();
        }
        if (s.Version < 57)   // v57 (RICH3): Act 6 live mobile masts & phone shop
            s.Mobile ??= new();
        if (s.Version < 58)   // v58 (RICH4): Act 7 orbital launch complex & satellites
            s.Orbit ??= new();
        if (s.Version < 59)   // v59 (RICH5): seasonal town festivals & lights
            s.Festivals ??= new();
        if (s.Version < 60)   // v60 (RICH6): Trade Guild certificates & Desk Fax courier orders
        {
            s.Certifications ??= new();
            s.FaxOrders ??= new();
        }
        if (s.Version < 61)   // v61 (FULL2): Act 6 tower aiming, RF hunts, Spectrum Auction & wholesale roaming
        {
            s.Mobile ??= new();
            s.Mobile.MastAims ??= new(StringComparer.Ordinal);
            s.Spectrum ??= new();
            s.Spectrum.Blocks ??= new(StringComparer.Ordinal);
            s.Spectrum.RivalFaxes ??= new();
        }
        if (s.Version < 62)   // v62 (FULL3): Act 7 Platform (Privacy, Regulator, NezTel fork, Solar DC / Edge CDN) & Halden NOC Alarm Storm
        {
            s.Platform ??= new();
            s.AlarmStorm ??= new();
        }
        if (s.Version < 63)   // v63 (FULL4): Act 8 Intelligent Infrastructure, 2034 Blackout Finale, Orbital Solar Shield & Exchange 0
        {
            s.Finale ??= new();
            s.Orbit ??= new();
        }
        s.Version = GameState.CurrentVersion;
        return s;
    }
}
