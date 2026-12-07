using Godot;
using Telo.Sim.Content;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// The trade catalogue on your desk (CAL1): Brannock &amp; Hale's, a new edition each world year. Picked up and read in your
/// hands (IW1): the wheel turns its pages, a number key fills in the order form for that line (paid now; the parcel is on your
/// step in its days). Its first page is what's on order and what's on the step; then what comes by post; then what Sol has on
/// his shelf this week, and what the trade is talking about this year that nobody sells you yet.
/// </summary>
public partial class TradeCatalogueView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    private const int Big = 40, Small = 32, PerPage = 3;

    public override void Rebuild()
    {
        Clear(Body); Clear(Footer); ClearChoices();
        var s = Sim.State; var c = Sim.Content;
        Body.AddThemeConstantOverride("separation", 6);
        Title.Text = $"BRANNOCK & HALE   Trade Catalogue {s.WorldYear}";
        Title.AddThemeFontSizeOverride("font_size", Big + 4);

        var post = c.Catalogue.Values.Where(i => i.Store == Store.Post && Stock.Sold(s, c, i)).OrderBy(i => i.Arrives).ToList();
        var shelf = c.Catalogue.Values.Where(i => i.Store == Store.Sols && Stock.OnShelf(s, c, i)).OrderBy(i => i.Town).ThenBy(i => i.Arrives).ToList();
        var news = c.Catalogue.Values.Where(i => i.Store is null && Stock.Arrived(s, i) && !Stock.Gone(s, i) && i.Arrives >= s.WorldYear - 1).OrderBy(i => i.Arrives).ToList();
        int postPages = Math.Max(1, (post.Count + PerPage - 1) / PerPage), shelfPages = (shelf.Count + 3) / 4;
        PageTotal = 1 + postPages + shelfPages + (news.Count > 0 ? 1 : 0);
        PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);

        if (PageNo == 0)
        {
            Text(Body, "Order form inside the back cover. Post it, pay on order, the parcel comes to your step.", Small).Modulate = new Color(1, 1, 1, 0.75f);
            var coming = s.Parcels.Where(p => p.Day > s.Day).ToList();
            var step = Stock.OnStep(s).ToList();
            if (step.Count > 0) Text(Body, $"On your step now: {string.Join(", ", step.Select(p => $"{p.Count} × {ItemName(c, p.ItemId)}"))}.", Big);
            foreach (var p in coming) Text(Body, $"On order: {p.Count} × {ItemName(c, p.ItemId)}, due {Clock.Weekday(p.Day)} {s.DateOf(p.Day).Shown.Day}.", Small);
            if (step.Count == 0 && coming.Count == 0) Text(Body, "Nothing on order.", Small);
            var waiting = s.Orders.Where(o => c.Products.TryGetValue(o.ProductId, out var p) && !Stock.HaveFor(s, c, p)).ToList();
            if (waiting.Count > 0)
                Text(Body, $"Customers waiting on a box: {string.Join(", ", waiting.Select(o => Telo.Sim.Core.Words.Mid(c.Products[o.ProductId].Name)))}.", Small);
        }
        else if (PageNo <= postPages)
        {
            Text(Body, "BY POST", Small).Modulate = new Color(1, 1, 1, 0.6f);
            if (post.Count == 0) Text(Body, "Nothing you'd need by post this year. Sol has the rest.", Small);
            foreach (var i in post.Skip((PageNo - 1) * PerPage).Take(PerPage))
            {
                int n = Math.Max(1, Stock.Wanted(s, c, i.Id));
                long price = Stock.Price(s, c, i);
                Text(Body, $"{i.Name}   ${price}", Big);
                Text(Body, $"{i.Spec}  ({i.LeadDays} days)", Small);
                string? why = Stock.CantPost(s, c, i, n);
                Choice(Body, why is null ? $"Order {n}: ${price * n}" : $"Order {n}: {why}", () => Stock.Post(s, c, i.Id, n), why is null, Big);
            }
        }
        else if (PageNo <= postPages + shelfPages)
        {
            Text(Body, "AT SOL'S THIS WEEK", Small).Modulate = new Color(1, 1, 1, 0.6f);
            foreach (var i in shelf.Skip((PageNo - 1 - postPages) * 4).Take(4))
            {
                int n = Stock.Count(s, c, i);
                Text(Body, $"{i.Name}   ${Stock.Price(s, c, i)}   {(n > 0 ? $"{n} on the shelf" : "sold out")}{(i.Town ? "" : "   (for fitting)")}", Small + 2);
            }
        }
        else
        {
            Text(Body, "IN THE TRADE THIS YEAR", Small).Modulate = new Color(1, 1, 1, 0.6f);
            foreach (var i in news.Take(5)) Text(Body, $"{i.Name}: {i.Spec}{(i.Where is { } w ? $" ({w})" : "")}", Small);
        }
        PageNumber(30);
    }

    private static string ItemName(ContentDb c, string id) => c.Catalogue.TryGetValue(id, out var i) ? i.Name : id;

    public override bool OnKey(InputEventKey key) => ChoiceKey(key);
}
