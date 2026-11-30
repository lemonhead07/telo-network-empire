using Godot;
using Telo.Sim.Almanac;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// PIP's corrupted handset. Research is recall: spend Archive to remember the future; too early and the world notices (Echo).
/// Read in your hands (IW1): the wheel turns its pages, a page's number keys recall what is on it.
/// </summary>
public partial class AlmanacView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    /// <summary>Readable pages shown on each page of the handset (big type, so a few at a time).</summary>
    private const int PerPage = 2, Big = 44, Small = 36;

    public override void Rebuild()
    {
        Clear(Body); Clear(Footer); ClearChoices();
        var s = Sim.State; var c = Sim.Content;
        Body.AddThemeConstantOverride("separation", 6);
        Title.Text = $"ALMANAC   Archive {s.Archive}   Echo {s.Echo} ({AlmanacRules.Band(s.Echo).ToString().ToLowerInvariant()})";
        Title.AddThemeFontSizeOverride("font_size", Big);

        var byDate = c.Almanac.Values.OrderBy(e => AlmanacRules.PublicDate(s, c, e.Announcement).Day).ToList();
        var readable = byDate.Where(e => s.Entries.GetValueOrDefault(e.Id) == EntryStatus.Readable).ToList();
        int readPages = Math.Max(1, (readable.Count + PerPage - 1) / PerPage);
        PageTotal = readPages + 1;   // then one page for what's done, drifting and still corrupted
        PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);

        if (PageNo < readPages)
        {
            if (readable.Count == 0) Text(Body, "Nothing readable yet. Archive grows from the network you build: customers, staff, traffic.", Small);
            else if (PageNo == 0) Text(Body, "Recall a page before the world announces it and you start ahead. Early costs Echo.", Small).Modulate = new Color(1, 1, 1, 0.75f);
            foreach (var e in readable.Skip(PageNo * PerPage).Take(PerPage))
            {
                int years = AlmanacRules.YearsEarly(s, c, e);
                Text(Body, $"{e.Title}, {AlmanacRules.PublicDate(s, c, e.Announcement).Year}", Big);
                Text(Body, e.Blurb, Small);
                string when = years > 0 ? $"{years} yr early, +{AlmanacRules.EchoCost(s, c, e)} Echo" : "on time";
                Choice(Body, $"Recall: {e.ArchiveCost} Archive, {when}", () => AlmanacRules.Recall(s, c, e.Id), s.Archive >= e.ArchiveCost, Big);
            }
        }
        else
        {
            var done = byDate.Where(e => s.Entries.GetValueOrDefault(e.Id) == EntryStatus.Recalled).ToList();
            var drift = byDate.Where(e => s.Entries.GetValueOrDefault(e.Id) == EntryStatus.Drifting).ToList();
            int sealedCount = byDate.Count(e => s.Entries.GetValueOrDefault(e.Id) == EntryStatus.Sealed);
            Text(Body, done.Count > 0 ? "Recalled: " + string.Join(", ", done.Select(e => e.Title)) + "." : "Nothing recalled yet.", Small);
            if (drift.Count > 0) Text(Body, "Drifting, your notes no longer match the world: " + string.Join(", ", drift.Select(e => e.Title)) + ".", Small);
            if (sealedCount > 0) Text(Body, $"▓▓▒▒ {sealedCount} more page{(sealedCount == 1 ? "" : "s")} still corrupted ▒▒▓▓", Small);
        }
        PageNumber(32);
    }

    public override bool OnKey(InputEventKey key) => ChoiceKey(key);
}
