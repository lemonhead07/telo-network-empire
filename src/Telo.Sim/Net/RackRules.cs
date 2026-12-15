using Telo.Sim.World;

namespace Telo.Sim.Net;

public enum RackBoxKind { PatchPanel, Router, Switch, FibreTray, Server }
public enum LeadKind { Copper, Fibre, PowerA, PowerB }
public enum LampState { Off, Green, Amber, TwoTone }

public sealed class RackPort
{
    public int Index { get; set; }
    public string Label { get; set; } = "";
    /// <summary>Fibre tray ports need cleaning with the fibre pen before connecting (else amber flicker).</summary>
    public bool Cleaned { get; set; } = true;
    /// <summary>The topology link id terminating on this panel/tray port, if any (e.g. "link-valley-core").</summary>
    public string? LinkId { get; set; }
    /// <summary>Expected link id (when a crossed patch puts the wrong cable into a labelled port, DC5).</summary>
    public string? ExpectedLinkId { get; set; }
    /// <summary>Dead transceiver/port module (DC6): loopback test plug fails right inside the box.</summary>
    public bool DeadModule { get; set; }
}

public sealed class RackBox
{
    public required string Id { get; set; }
    public RackBoxKind Kind { get; set; }
    public string Label { get; set; } = "";
    /// <summary>Bottom rack unit (1-based, 1..42).</summary>
    public int Unit { get; set; }
    public int HeightU { get; set; } = 1;
    /// <summary>0..4 mounting screws fastened (fewer than 4 sags visually).</summary>
    public int Screws { get; set; } = 4;
    public bool PowerA { get; set; }
    public bool PowerB { get; set; }
    public List<RackPort> Ports { get; set; } = new();
}

public sealed class PatchLead
{
    public required string Id { get; set; }
    public required string FromBoxId { get; set; }
    public int FromPort { get; set; }
    public required string ToBoxId { get; set; }
    public int ToPort { get; set; }
    public LeadKind Kind { get; set; }
    /// <summary>True = neatly routed through side cable arms; false = draped straight across front (spaghetti).</summary>
    public bool Dressed { get; set; } = true;
    /// <summary>Latent/active fault flags (DC5/DC6).</summary>
    public bool Loose { get; set; }
    public bool Bad { get; set; }
    public bool DirtyFibre { get; set; }
}

public sealed class RackState
{
    public required string Id { get; set; }
    public string Site { get; set; } = "halden";
    public string Name { get; set; } = "RACK 1";
    public int Units { get; set; } = 42;
    /// <summary>Main PDU breaker: Bring It Up (DC3/DC5).</summary>
    public bool Powered { get; set; } = true;
    /// <summary>True during the Sunday generator test: mains are off, so any box lacking BOTH A and B power goes dark.</summary>
    public bool GeneratorTestActive { get; set; }
    /// <summary>True if placed hot-to-cold backwards (runs hot).</summary>
    public bool Reversed { get; set; }
    public List<RackBox> Boxes { get; set; } = new();
    public List<PatchLead> Leads { get; set; } = new();
}

/// <summary>
/// Pure simulation rules for Data Centre and remote site racks (DC3, DATA_CENTRE_DESIGN.md §4).
/// Boxes sit in 1U/2U slots with A/B power feeds; copper (blue) and fibre (yellow) leads connect ports;
/// a link is up ONLY when patched cleanly at both ends and powered; single-fed boxes go dark in a generator test;
/// undressed leads accumulate spaghetti (heat and knocked-loose risk).
/// </summary>
public static class RackRules
{
    public const string CoreRackId = "rack-core";
    public const string DepotRackId = "rack-depot-12u";

    /// <summary>DC0: compact 12U rack at 1 Main Street (Acts 2–3: Modem Bank & Cold Store servers) so players learn racks early.</summary>
    public static RackState EnsureDepotRack(GameState s)
    {
        if (s.Racks.TryGetValue(DepotRackId, out var existing) && existing.Boxes.Count > 0) return existing;
        var r = EnsureRack(s, DepotRackId, "town-start", "1 MAIN ST · 12U RACK", 12);
        var panel = MountBox(r, "dep-patch", RackBoxKind.PatchPanel, 10, "EXCHANGE PATCH", 4,
            new[] { "MODEM 1", "MODEM 2", "MODEM 3", "MODEM 4", "ISDN 1", "DSLAM", "UPLINK", "SPARE" });
        var router = MountBox(r, "dep-modem", RackBoxKind.Router, 6, "MODEM BANK (2U)", 4,
            new[] { "LINE 1", "LINE 2", "LINE 3", "LINE 4", "ISDN", "ADSL", "TRUNK", "SPARE" });
        var sw = MountBox(r, "dep-switch", RackBoxKind.Switch, 3, "HOSTING SWITCH", 4,
            new[] { "SRV 1", "SRV 2", "SRV 3", "SRV 4", "UPLINK", "ADMIN", "SPARE 1", "SPARE 2" });
        if (router is not null) { router.PowerA = true; router.PowerB = true; }
        if (sw is not null) { sw.PowerA = true; sw.PowerB = false; }
        if (panel is not null && router is not null)
        {
            Patch(r, panel.Id, 0, router.Id, 0, LeadKind.Copper, dressed: true);
            Patch(r, panel.Id, 1, router.Id, 1, LeadKind.Copper, dressed: true);
        }
        return r;
    }

    public static int HeightOf(RackBoxKind kind) => kind is RackBoxKind.Router or RackBoxKind.Server ? 2 : 1;

    public static int PortCountOf(RackBoxKind kind) => kind switch
    {
        RackBoxKind.PatchPanel => 8,
        RackBoxKind.Router => 8,
        RackBoxKind.Switch => 8,
        RackBoxKind.FibreTray => 6,
        RackBoxKind.Server => 2,
        _ => 4,
    };

    public static double KwOf(RackBoxKind kind) => kind switch
    {
        RackBoxKind.Router => 0.45,
        RackBoxKind.Switch => 0.25,
        RackBoxKind.Server => 0.65,
        RackBoxKind.PatchPanel => 0.02,
        RackBoxKind.FibreTray => 0.04,
        _ => 0.1,
    };

    public static bool NeedsPower(RackBoxKind kind) => kind is RackBoxKind.Router or RackBoxKind.Switch or RackBoxKind.Server;

    public static RackState EnsureRack(GameState s, string rackId, string site, string name, int units = 42)
    {
        if (s.Racks.TryGetValue(rackId, out var existing)) return existing;
        var r = new RackState { Id = rackId, Site = site, Name = name, Units = units };
        s.Racks[rackId] = r;
        return r;
    }

    /// <summary>Seed the Core 42U rack in Halden's Hall with a realistic starting layout when first entered or built.</summary>
    public static RackState EnsureCoreRack(GameState s)
    {
        if (s.Racks.TryGetValue(CoreRackId, out var existing) && existing.Boxes.Count > 0) return existing;
        var r = EnsureRack(s, CoreRackId, "halden", "CORE RACK 1", 42);
        if (r.Boxes.Count > 0) return r;

        var odf = MountBox(r, "box-fibre", RackBoxKind.FibreTray, 38, "MEET-ME FIBRE ODF", 4,
            new[] { "TO VALLEY", "TO EASTGATE", "TO MILLBROOK", "TO KESTREL", "TO FARLAND", "SPARE FIBRE" },
            new[] { "link-valley-core", "link-eastgate-core", "link-millbrook-core", "link-kestrel-core", "link-farland-core", null });
        var patch = MountBox(r, "box-patch", RackBoxKind.PatchPanel, 34, "COPPER PATCH PANEL", 4,
            new[] { "VALLEY CU", "EASTGATE CU", "COLD STORE", "MILLBROOK MW", "COLO 1", "COLO 2", "NOC DESK", "SPARE" },
            new[] { "link-valley-cu", "link-eastgate-cu", "link-cold-valley", "link-millbrook-mw", null, null, null, null });
        var rtrA = MountBox(r, "box-router-a", RackBoxKind.Router, 28, "CORE ROUTER A", 4,
            new[] { "VALLEY", "EASTGATE", "MILLBROOK", "KESTREL", "FARLAND", "COLD STORE", "PEERING", "SPARE" },
            new[] { "link-valley-core", "link-eastgate-core", "link-millbrook-core", "link-kestrel-core", "link-farland-core", "link-cold-valley", null, null });
        var sw = MountBox(r, "box-switch", RackBoxKind.Switch, 24, "HALL ACCESS SWITCH", 4,
            new[] { "UPLINK", "COLO 1", "COLO 2", "COLO 3", "COLO 4", "LIBRARY", "NOC", "SPARE" });
        var rtrB = MountBox(r, "box-router-b", RackBoxKind.Router, 18, "CORE ROUTER B (SPARE)", 4,
            new[] { "VALLEY B", "EASTGATE B", "MILLBROOK B", "KESTREL B", "FARLAND B", "RING 1", "RING 2", "SPARE" });

        // Power A + B on Core Router A and Router B; Switch starts single-fed on A only (teaches the Sunday generator test!)
        if (rtrA is not null) { rtrA.PowerA = true; rtrA.PowerB = true; }
        if (rtrB is not null) { rtrB.PowerA = true; rtrB.PowerB = true; }
        if (sw is not null) { sw.PowerA = true; sw.PowerB = false; }
        // Mark first 3 fibre ports clean and pre-patch Valley & Eastgate neatly, leaving Millbrook/Kestrel/Farland to patch
        if (odf is not null && rtrA is not null)
        {
            odf.Ports[0].Cleaned = true; odf.Ports[1].Cleaned = true;
            odf.Ports[2].Cleaned = false; odf.Ports[3].Cleaned = false; odf.Ports[4].Cleaned = false;
            Patch(r, odf.Id, 0, rtrA.Id, 0, LeadKind.Fibre, dressed: true);
            Patch(r, odf.Id, 1, rtrA.Id, 1, LeadKind.Fibre, dressed: true);
        }
        if (patch is not null && sw is not null)
        {
            Patch(r, patch.Id, 4, sw.Id, 1, LeadKind.Copper, dressed: false);   // one draped spaghetti lead as a visible tell
            Patch(r, patch.Id, 6, sw.Id, 6, LeadKind.Copper, dressed: true);
        }
        return r;
    }

    /// <summary>Ensure a 12U remote rack exists for a non-Halden site (valley, eastgate, millbrook, kestrel, farland, cold).</summary>
    public static RackState EnsureRemoteRack(GameState s, string siteId, string label, string[] linkIds)
    {
        string id = $"rack-{siteId}";
        if (s.Racks.TryGetValue(id, out var existing) && existing.Boxes.Count > 0) return existing;
        var r = EnsureRack(s, id, siteId, label, 12);
        var panel = MountBox(r, $"{siteId}-panel", RackBoxKind.PatchPanel, 10, $"{label} PANEL", 4,
            linkIds.Select(x => x.Replace("link-", "").ToUpperInvariant()).ToArray(), linkIds);
        var rtr = MountBox(r, $"{siteId}-router", RackBoxKind.Router, 6, $"{label} ROUTER", 4,
            linkIds.Select(x => x.Replace("link-", "").ToUpperInvariant()).ToArray(), linkIds);
        if (rtr is not null) { rtr.PowerA = true; rtr.PowerB = true; }
        if (panel is not null && rtr is not null)
        {
            for (int i = 0; i < Math.Min(linkIds.Length, Math.Min(panel.Ports.Count, rtr.Ports.Count)); i++)
                Patch(r, panel.Id, i, rtr.Id, i, LeadKind.Fibre, dressed: true);
        }
        return r;
    }

    public static bool CanMount(RackState r, RackBoxKind kind, int unit)
    {
        int h = HeightOf(kind);
        if (unit < 1 || unit + h - 1 > r.Units) return false;
        foreach (var b in r.Boxes)
            if (unit <= b.Unit + b.HeightU - 1 && b.Unit <= unit + h - 1) return false;
        return true;
    }

    public static RackBox? MountBox(RackState r, string boxId, RackBoxKind kind, int unit, string label, int screws = 4, string[]? portLabels = null, string?[]? linkIds = null)
    {
        if (!CanMount(r, kind, unit)) return null;
        int n = PortCountOf(kind);
        var box = new RackBox
        {
            Id = boxId, Kind = kind, Label = label, Unit = unit, HeightU = HeightOf(kind),
            Screws = Math.Clamp(screws, 0, 4),
            PowerA = !NeedsPower(kind), PowerB = !NeedsPower(kind),
        };
        for (int i = 0; i < n; i++)
        {
            string pl = portLabels is not null && i < portLabels.Length ? portLabels[i] : $"P{i + 1}";
            string? lid = linkIds is not null && i < linkIds.Length ? linkIds[i] : null;
            box.Ports.Add(new RackPort
            {
                Index = i, Label = pl,
                Cleaned = kind != RackBoxKind.FibreTray,
                LinkId = lid, ExpectedLinkId = lid,
            });
        }
        r.Boxes.Add(box);
        return box;
    }

    public static bool FastenScrew(RackState r, string boxId)
    {
        var b = r.Boxes.FirstOrDefault(x => x.Id == boxId);
        if (b is null || b.Screws >= 4) return false;
        b.Screws++;
        return true;
    }

    public static bool ConnectPower(RackState r, string boxId, bool feedB)
    {
        var b = r.Boxes.FirstOrDefault(x => x.Id == boxId);
        if (b is null || !NeedsPower(b.Kind)) return false;
        if (feedB) { if (b.PowerB) return false; b.PowerB = true; }
        else { if (b.PowerA) return false; b.PowerA = true; }
        return true;
    }

    public static bool IsBoxPowered(RackState r, RackBox b)
    {
        if (!NeedsPower(b.Kind)) return true;
        if (!r.Powered) return false;
        return r.GeneratorTestActive ? (b.PowerA && b.PowerB) : (b.PowerA || b.PowerB);
    }

    public static bool CleanPort(RackState r, string boxId, int portIndex)
    {
        var port = PortOf(r, boxId, portIndex);
        if (port is null) return false;
        port.Cleaned = true;
        foreach (var l in r.Leads.Where(x => (x.FromBoxId == boxId && x.FromPort == portIndex) || (x.ToBoxId == boxId && x.ToPort == portIndex)))
            l.DirtyFibre = false;
        return true;
    }

    public static RackPort? PortOf(RackState r, string boxId, int portIndex) =>
        r.Boxes.FirstOrDefault(b => b.Id == boxId)?.Ports.FirstOrDefault(p => p.Index == portIndex);

    public static PatchLead? LeadAt(RackState r, string boxId, int portIndex) =>
        r.Leads.FirstOrDefault(l => (l.FromBoxId == boxId && l.FromPort == portIndex) || (l.ToBoxId == boxId && l.ToPort == portIndex));

    /// <summary>Patch two free ports together with a copper or fibre lead.</summary>
    public static PatchLead? Patch(RackState r, string fromBoxId, int fromPort, string toBoxId, int toPort, LeadKind kind, bool dressed = true)
    {
        if (fromBoxId == toBoxId && fromPort == toPort) return null;
        var b1 = r.Boxes.FirstOrDefault(b => b.Id == fromBoxId);
        var b2 = r.Boxes.FirstOrDefault(b => b.Id == toBoxId);
        var p1 = b1?.Ports.FirstOrDefault(p => p.Index == fromPort);
        var p2 = b2?.Ports.FirstOrDefault(p => p.Index == toPort);
        if (b1 is null || b2 is null || p1 is null || p2 is null) return null;
        if (LeadAt(r, fromBoxId, fromPort) is not null || LeadAt(r, toBoxId, toPort) is not null) return null;

        bool dirty = (b1.Kind == RackBoxKind.FibreTray && !p1.Cleaned) || (b2.Kind == RackBoxKind.FibreTray && !p2.Cleaned);
        var lead = new PatchLead
        {
            Id = $"lead-{r.Leads.Count + 1}-{fromBoxId}-{fromPort}-{toBoxId}-{toPort}",
            FromBoxId = fromBoxId, FromPort = fromPort,
            ToBoxId = toBoxId, ToPort = toPort,
            Kind = kind, Dressed = dressed, DirtyFibre = dirty,
        };
        r.Leads.Add(lead);
        return lead;
    }

    public static bool Unpatch(RackState r, string leadId) => r.Leads.RemoveAll(l => l.Id == leadId) > 0;

    public static bool DressLead(RackState r, string leadId)
    {
        var l = r.Leads.FirstOrDefault(x => x.Id == leadId);
        if (l is null || l.Dressed) return false;
        l.Dressed = true;
        return true;
    }

    public static bool ReseatLead(RackState r, string leadId)
    {
        var l = r.Leads.FirstOrDefault(x => x.Id == leadId);
        if (l is null || !l.Loose) return false;
        l.Loose = false;
        return true;
    }

    /// <summary>Run the Sunday generator test (mains pulled): returns the IDs of single-fed boxes that went dark.</summary>
    public static List<string> RunGeneratorTest(RackState r, bool active)
    {
        r.GeneratorTestActive = active;
        if (!active) return new();
        return r.Boxes.Where(b => NeedsPower(b.Kind) && !IsBoxPowered(r, b)).Select(b => b.Id).ToList();
    }

    public static int SpaghettiCount(RackState r) => r.Leads.Count(l => !l.Dressed);

    /// <summary>Estimated rack heat in °C: cool ~22°C tidy, rises with spaghetti, reversed airflow, and powered boxes.</summary>
    public static int RackTempC(RackState r)
    {
        int baseC = 21 + r.Boxes.Count(b => NeedsPower(b.Kind) && IsBoxPowered(r, b)) * 2;
        baseC += SpaghettiCount(r) * 3;
        if (r.Reversed) baseC += 14;
        return baseC;
    }

    /// <summary>Whether a specific link is cleanly patched from a panel/tray to a powered router port on this single rack.</summary>
    public static bool IsLinkPatchedAt(RackState r, string linkId)
    {
        if (!r.Powered) return false;
        foreach (var lead in r.Leads)
        {
            if (lead.Loose || lead.Bad || lead.DirtyFibre) continue;
            var b1 = r.Boxes.FirstOrDefault(b => b.Id == lead.FromBoxId);
            var b2 = r.Boxes.FirstOrDefault(b => b.Id == lead.ToBoxId);
            if (b1 is null || b2 is null) continue;
            var p1 = b1.Ports.FirstOrDefault(p => p.Index == lead.FromPort);
            var p2 = b2.Ports.FirstOrDefault(p => p.Index == lead.ToPort);
            if (p1 is null || p2 is null || p1.DeadModule || p2.DeadModule) continue;
            if (!IsBoxPowered(r, b1) || !IsBoxPowered(r, b2)) continue;

            bool matchA = (b1.Kind is RackBoxKind.PatchPanel or RackBoxKind.FibreTray) && p1.LinkId == linkId
                          && (b2.Kind is RackBoxKind.Router or RackBoxKind.Switch)
                          && (p2.ExpectedLinkId is null || p2.ExpectedLinkId == linkId);
            bool matchB = (b2.Kind is RackBoxKind.PatchPanel or RackBoxKind.FibreTray) && p2.LinkId == linkId
                          && (b1.Kind is RackBoxKind.Router or RackBoxKind.Switch)
                          && (p1.ExpectedLinkId is null || p1.ExpectedLinkId == linkId);
            if (matchA || matchB) return true;
        }
        return false;
    }

    /// <summary>A link between two sites is UP only when patched cleanly and powered at BOTH ends.</summary>
    public static bool IsLinkUp(GameState s, string linkId, string rackIdA, string rackIdB) =>
        s.Racks.TryGetValue(rackIdA, out var a) && s.Racks.TryGetValue(rackIdB, out var b)
        && IsLinkPatchedAt(a, linkId) && IsLinkPatchedAt(b, linkId);

    /// <summary>Visual lamp state of a port on a rack box (used by RackStation and DC5/DC6).</summary>
    public static LampState PortLamp(RackState r, RackBox b, int portIndex)
    {
        if (!IsBoxPowered(r, b)) return LampState.Off;
        var p = b.Ports.FirstOrDefault(x => x.Index == portIndex);
        if (p is null || p.DeadModule) return LampState.Off;
        var lead = LeadAt(r, b.Id, portIndex);
        if (lead is null || lead.Loose) return LampState.Off;
        var otherBoxId = lead.FromBoxId == b.Id ? lead.ToBoxId : lead.FromBoxId;
        int otherPortIdx = lead.FromBoxId == b.Id ? lead.ToPort : lead.FromPort;
        var otherBox = r.Boxes.FirstOrDefault(x => x.Id == otherBoxId);
        var otherPort = otherBox?.Ports.FirstOrDefault(x => x.Index == otherPortIdx);
        if (otherBox is null || otherPort is null || !IsBoxPowered(r, otherBox) || otherPort.DeadModule) return LampState.Off;
        if (lead.DirtyFibre || lead.Bad) return LampState.Amber;
        // Crossed patch detection: panel/tray has a LinkId that doesn't match the router port's ExpectedLinkId
        if (p.LinkId is not null && otherPort.ExpectedLinkId is not null && p.LinkId != otherPort.ExpectedLinkId) return LampState.TwoTone;
        if (otherPort.LinkId is not null && p.ExpectedLinkId is not null && otherPort.LinkId != p.ExpectedLinkId) return LampState.TwoTone;
        return LampState.Green;
    }

    /// <summary>Total power draw in kW across all powered boxes in Halden (plus base cooling load).</summary>
    public static double HallLoadKw(GameState s)
    {
        double kw = 1.8;   // base CRAC cooling + Hall lighting
        foreach (var r in s.Racks.Values.Where(x => x.Site == "halden"))
            foreach (var b in r.Boxes.Where(b => IsBoxPowered(r, b)))
                kw += KwOf(b.Kind) * (r.Reversed ? 1.35 : 1.0);
        kw += s.ColoRacks * 2.4;
        return Math.Round(kw, 2);
    }
}
