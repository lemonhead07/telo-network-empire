using Godot;
using Telo.Sim.Almanac;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// A page's card taken off the memory wall (TREE1) and read in your hands: the Almanac's own page, written out by Nez. A page
/// you can recall is recalled from here as from PIP's handset. G beside the wall pins it back in its slot.
/// </summary>
public partial class WallPageView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    public string? EntryId { get; set; }

    public override void Rebuild()
    {
        Clear(Body); Clear(Footer); ClearChoices();
        PageTotal = 1; PageNo = 0;
        var s = Sim.State; var c = Sim.Content;
        if (EntryId is null || !c.Almanac.TryGetValue(EntryId, out var e)) { Title.Text = ""; return; }
        Title.Text = e.Title;
        Title.AddThemeFontSizeOverride("font_size", 50);
        Body.AddThemeConstantOverride("separation", 8);
        Text(Body, $"{AlmanacRules.PublicDate(s, c, e.Announcement).Year}, the year the world hears of it", 32).Modulate = new Color(1, 1, 1, 0.7f);
        Text(Body, e.Blurb, 40);
        switch (s.Entries.GetValueOrDefault(e.Id))
        {
            case EntryStatus.Recalled:
                Text(Body, "Recalled. PIP has it, and so do you.", 36);
                break;
            case EntryStatus.Drifting:
                Text(Body, "Drifting: the world went another way, and your notes no longer quite match it.", 36);
                break;
            case EntryStatus.Readable:
                int years = AlmanacRules.YearsEarly(s, c, e);
                string when = years > 0 ? $"{years} yr early, +{AlmanacRules.EchoCost(s, c, e)} Echo" : "on time";
                Choice(Body, $"Recall: {e.ArchiveCost} Archive, {when} (you have {s.Archive})", () => AlmanacRules.Recall(s, c, e.Id), s.Archive >= e.ArchiveCost, 40);
                break;
            default:
                Text(Body, "In your own hand, from the start. You know how it ends; not the way there.", 36);
                break;
        }
    }

    public override bool OnKey(InputEventKey key) => ChoiceKey(key);
}
