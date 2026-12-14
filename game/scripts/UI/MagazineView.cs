using Godot;
using Telo.Sim.Content;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// The trade magazine (CAL1): <i>The Linesman</i>, on the mat on the first of each month. Picked up and read in your hands:
/// what came into the world since last month, where it's sold and what's printed on its box, and what's going. A month with
/// nothing new has a letter from a reader instead.
/// </summary>
public partial class MagazineView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    private const int Big = 40, Small = 32, PerPage = 3;

    private static readonly string[] Letters =
    {
        "\"Sir, a customer asked me why the telephone is called a handset when it has no hands. I had no answer.\" (A reader, Millbrook)",
        "\"Sir, my van has done ninety thousand miles on one ladder. Is this a record?\" (Name and address supplied)",
        "\"Sir, the cable is always one metre short. Always. Why?\" (Twenty years in the trade)",
        "\"Sir, I found a frame strip from 1961 still working. I did not touch it. Was I right?\" (Yes. Editor.)",
        "\"Sir, a dog ate my test set's lead. The dog is fine. The test set is not.\" (A reader, the coast)",
    };

    public override void Rebuild()
    {
        Clear(Body); Clear(Footer);
        var s = Sim.State; var c = Sim.Content;
        Body.AddThemeConstantOverride("separation", 6);
        if (s.Magazine is not { } m) { Title.Text = "THE LINESMAN"; Text(Body, "Last month's. You've read it.", Small); return; }
        var d = s.DateOf(m.Day);
        Title.Text = $"THE LINESMAN   No. {m.Number}   {d.Shown.ToString("MMMM", System.Globalization.CultureInfo.InvariantCulture)} {m.Year}";
        Title.AddThemeFontSizeOverride("font_size", Big);
        var lines = m.New.Select(id => c.Catalogue.GetValueOrDefault(id)).Where(i => i is not null).Select(i => i!).ToList();
        int pages = Math.Max(1, (lines.Count + PerPage - 1) / PerPage) + (m.Going.Count > 0 ? 1 : 0);
        PageTotal = pages;
        PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);
        int newPages = Math.Max(1, (lines.Count + PerPage - 1) / PerPage);
        if (PageNo < newPages)
        {
            if (lines.Count == 0)
            {
                Text(Body, "Nothing new this month.", Big);
                Text(Body, Letters[m.Number % Letters.Length], Small);
            }
            else if (PageNo == 0) Text(Body, "NEW THIS MONTH", Small).Modulate = new Color(1, 1, 1, 0.6f);
            foreach (var i in lines.Skip(PageNo * PerPage).Take(PerPage))
            {
                Text(Body, $"{i.Name}{Where(s, c, i)}", Big);
                Text(Body, i.Spec, Small);
            }
        }
        else
        {
            Text(Body, "LAST OF THE LINE", Small).Modulate = new Color(1, 1, 1, 0.6f);
            foreach (var id in m.Going) if (c.Catalogue.TryGetValue(id, out var i)) Text(Body, $"{i.Name}: no more made after this year. Buy spares now.", Small);
        }
        PageNumber(30);
    }

    private static string Where(GameState s, ContentDb c, CatalogueItemDef i) => i.Store switch
    {
        Store.Sols => $"   Sol's, ${Stock.Price(s, c, i)}",
        Store.Post => $"   by post, ${Stock.Price(s, c, i)}",
        Store.Yard => $"   the Yard, ${Stock.Price(s, c, i)}",
        _ => i.Where is { } w ? $"   {w}" : "   not stocked yet",
    };
}
