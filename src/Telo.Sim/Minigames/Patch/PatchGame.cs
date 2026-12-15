using Telo.Sim.Core;
using Telo.Sim.Net;

namespace Telo.Sim.Minigames.Patch;

public enum PatchPortState { Live, Dead, Crossed }

public sealed class PatchSlot
{
    public int PortIndex { get; set; }
    /// <summary>What the printed patch sheet says should be connected to this port.</summary>
    public required string ExpectedSite { get; set; }
    /// <summary>Who is actually arriving on the cable currently plugged into this port (null = dead/unplugged).</summary>
    public string? ActualSite { get; set; }
    /// <summary>The sticker currently written on the port (changes if the player uses the chaos re-label bodge).</summary>
    public required string Label { get; set; }
    public bool Tested { get; set; }
    public bool Relabelled { get; set; }

    public PatchPortState State => ActualSite is null ? PatchPortState.Dead
        : (ActualSite == ExpectedSite || (Relabelled && Label == ActualSite)) ? PatchPortState.Live
        : PatchPortState.Crossed;
}

public sealed record PatchOutcome(
    bool Complete,
    int Minutes,
    int OvertimeMinutes,
    IReadOnlyList<string> Defects,
    bool Delegated);

/// <summary>
/// Crossed Patches minigame (DC5, DATA_CENTRE_DESIGN.md §5a).
/// Played on a rack after Bring It Up: some leads arrived crossed (from a crew's 85% accuracy, factory-patched loom,
/// or smudged cold-store tags). Use the test plug to hear who is actually on the far end, then Swap leads cleanly —
/// or take the chaos shortcut (Re-label the port to match the wrong cable), which finishes in seconds and leaves a
/// latent defect that surfaces later as a hard DC6 fault. Soft clock, never a fail screen.
/// </summary>
public sealed class PatchGame
{
    private static readonly string[] SitePool =
    {
        "VALLEY", "EASTGATE", "MILLBROOK", "KESTREL", "FARLAND", "COLD STORE",
        "PEERING", "COLO 1", "COLO 2", "COLO 3", "COLO 4", "LIBRARY",
    };

    public ulong Seed { get; }
    public int ParMinutes { get; }
    public int SpaghettiCount { get; }
    public int ElapsedMinutes { get; private set; }
    public List<PatchSlot> Slots { get; }

    private PatchGame(ulong seed, List<PatchSlot> slots, int spaghettiCount)
    {
        Seed = seed;
        Slots = slots;
        SpaghettiCount = spaghettiCount;
        ParMinutes = Math.Max(8, slots.Count * 3);
    }

    /// <summary>Generate a deterministic crossed-patches puzzle of 4–12 leads.</summary>
    public static PatchGame Generate(ulong seed, int leads = 6, bool fromCrew = false, int spaghettiCount = 0)
    {
        leads = Math.Clamp(leads, 4, SitePool.Length);
        var rng = new DetRng(DetRng.Derive(seed, fromCrew ? "patch-crew" : "patch-bringup"));
        var slots = new List<PatchSlot>(leads);
        for (int i = 0; i < leads; i++)
        {
            string site = SitePool[i];
            slots.Add(new PatchSlot { PortIndex = i, ExpectedSite = site, ActualSite = site, Label = site });
        }

        // Cross 1 to 3 pairs (always at least 1 pair crossed so Bring It Up gives a real puzzle)
        int pairsToCross = fromCrew ? Math.Max(1, leads / 4) : Math.Clamp(1 + rng.Next(2), 1, leads / 2);
        var indices = Enumerable.Range(0, leads).ToList();
        rng.Shuffle(indices);
        for (int k = 0; k < pairsToCross && k * 2 + 1 < indices.Count; k++)
        {
            int a = indices[k * 2], b = indices[k * 2 + 1];
            (slots[a].ActualSite, slots[b].ActualSite) = (slots[b].ActualSite, slots[a].ActualSite);
        }
        return new PatchGame(seed, slots, Math.Max(0, spaghettiCount));
    }

    /// <summary>
    /// Have a crew patch a physical <see cref="RackState"/> at <paramref name="accuracyPermille"/> (default 850‰).
    /// Returns the number of crossed pairs left behind (which light up as <see cref="LampState.TwoTone"/> on the rack!).
    /// </summary>
    public static int CrewPatchRack(RackState rack, string panelBoxId, string routerBoxId, ulong seed, int accuracyPermille = 850)
    {
        var panel = rack.Boxes.FirstOrDefault(b => b.Id == panelBoxId);
        var router = rack.Boxes.FirstOrDefault(b => b.Id == routerBoxId);
        if (panel is null || router is null) return 0;

        int n = Math.Min(panel.Ports.Count, router.Ports.Count);
        var order = Enumerable.Range(0, n).ToList();
        var rng = new DetRng(DetRng.Derive(seed, $"crew-patch:{rack.Id}"));
        int crossed = 0;
        for (int i = 0; i + 1 < n; i += 2)
        {
            if (!rng.ChancePermille(accuracyPermille))
            {
                (order[i], order[i + 1]) = (order[i + 1], order[i]);
                crossed++;
            }
        }
        for (int i = 0; i < n; i++)
        {
            if (RackRules.LeadAt(rack, panel.Id, i) is not null) continue;
            if (RackRules.LeadAt(rack, router.Id, order[i]) is not null) continue;
            panel.Ports[i].Cleaned = true;
            var kind = panel.Kind == RackBoxKind.FibreTray ? LeadKind.Fibre : LeadKind.Copper;
            RackRules.Patch(rack, panel.Id, i, router.Id, order[i], kind, dressed: true);
        }
        return crossed;
    }

    /// <summary>Plug the tone/loopback test plug into port <paramref name="portIndex"/> to hear who is actually on the far end.</summary>
    public string TestPlug(int portIndex)
    {
        var slot = Slots.FirstOrDefault(s => s.PortIndex == portIndex) ?? throw new ArgumentOutOfRangeException(nameof(portIndex));
        slot.Tested = true;
        ElapsedMinutes += SpaghettiCount >= 3 ? 2 : 1;   // spaghetti racks take longer to trace by eye!
        if (slot.ActualSite is null) return $"Port {slot.Label}: dead silence.";
        return slot.ActualSite == slot.ExpectedSite
            ? $"Port {slot.Label}: hearing {slot.ActualSite} — matches patch sheet."
            : $"Port {slot.Label}: hearing {slot.ActualSite} (sheet says {slot.ExpectedSite}) — CROSSED!";
    }

    /// <summary>Swap the two patch leads between ports <paramref name="portA"/> and <paramref name="portB"/> cleanly.</summary>
    public bool Swap(int portA, int portB)
    {
        if (portA == portB) return false;
        var a = Slots.FirstOrDefault(s => s.PortIndex == portA);
        var b = Slots.FirstOrDefault(s => s.PortIndex == portB);
        if (a is null || b is null) return false;
        (a.ActualSite, b.ActualSite) = (b.ActualSite, a.ActualSite);
        a.Relabelled = false; b.Relabelled = false;
        a.Label = a.ExpectedSite; b.Label = b.ExpectedSite;
        ElapsedMinutes += SpaghettiCount >= 3 ? 3 : 2;
        return true;
    }

    /// <summary>Chaos option: scribble the wrong name on the port sticker to match what's plugged in. Fast now, latent defect later.</summary>
    public bool RelabelBodge(int portIndex)
    {
        var slot = Slots.FirstOrDefault(s => s.PortIndex == portIndex);
        if (slot is null || slot.ActualSite is null || slot.ActualSite == slot.ExpectedSite) return false;
        slot.Label = slot.ActualSite;
        slot.Relabelled = true;
        ElapsedMinutes += 1;
        return true;
    }

    public int CrossedCount => Slots.Count(s => s.State == PatchPortState.Crossed);
    public bool AllUp => Slots.All(s => s.State == PatchPortState.Live);

    public PatchOutcome Evaluate()
    {
        var defects = Slots.Where(s => s.Relabelled)
            .Select(s => $"re-labelled crossed port ({s.ExpectedSite} actually patched to {s.ActualSite})")
            .ToList();
        int overtime = Math.Max(0, ElapsedMinutes - ParMinutes);
        return new PatchOutcome(AllUp, ElapsedMinutes, overtime, defects, Delegated: false);
    }

    /// <summary>Delegate bringing up & fixing crossed patches to Dana Wilke / DC crew at <paramref name="accuracyPermille"/>.</summary>
    public PatchOutcome Delegate(ulong seed, int accuracyPermille = 850)
    {
        var rng = new DetRng(DetRng.Derive(seed, "patch-delegate"));
        var defects = new List<string>();
        foreach (var s in Slots.Where(x => x.State == PatchPortState.Crossed))
        {
            if (rng.ChancePermille(accuracyPermille))
            {
                s.ActualSite = s.ExpectedSite;
                s.Label = s.ExpectedSite;
                s.Relabelled = false;
            }
            else
            {
                s.Label = s.ActualSite ?? s.ExpectedSite;
                s.Relabelled = true;
                defects.Add($"crew left crossed patch on {s.ExpectedSite} (re-labelled)");
            }
        }
        ElapsedMinutes += Slots.Count * 4;   // staff dress every lead beautifully and slowly
        return new PatchOutcome(AllUp, ElapsedMinutes, 0, defects, Delegated: true);
    }
}
