using Godot;
using Telo.Sim.Act;
using Telo.Sim.Net;

namespace Telo.Game.UI;

/// <summary>
/// The line plan's paper (MAP1): draws a <see cref="PlanSheet"/> in ink and pencil on cartridge paper. Cables are rows in their
/// colour bands with their terminals; every home that is yours has a lead-in; far links are drawn in their medium's line
/// (poles ticked, microwave dashed, fibre doubled, the sea cable wavy). Lives in a SubViewport on the sheet in the room
/// (<see cref="World.LinePlan"/>); it decides nothing.
/// </summary>
public partial class LinePlanView : Control
{
    public const int PxW = 2048, PxH = 1446;
    /// <summary>What to draw; setting it chooses the scale (so pins and aiming agree with the paper before it is redrawn).</summary>
    public PlanSheet? Sheet { get => _sheet; set { _sheet = value; if (value is not null) Fit(value); } }
    private PlanSheet? _sheet;
    /// <summary>The title block's date line.</summary>
    public string Asof { get; set; } = "";

    private static readonly Color Paper = new(0.95f, 0.93f, 0.86f), InkC = new(0.1f, 0.13f, 0.3f), PencilC = new(0.48f, 0.48f, 0.5f),
        FaintC = new(0.72f, 0.71f, 0.68f), Red = new(0.78f, 0.1f, 0.08f), Rule = new(0.55f, 0.66f, 0.8f), Tea = new(0.55f, 0.36f, 0.18f, 0.22f);

    private readonly Font _font = new SystemFont { FontNames = new[] { "DejaVu Sans Condensed", "Liberation Sans Narrow", "Arial Narrow", "sans-serif" } };
    private readonly Font _bold = new SystemFont { FontNames = new[] { "DejaVu Sans Condensed", "Liberation Sans Narrow", "sans-serif" }, FontWeight = 700 };

    public override void _Ready()
    {
        Size = new Vector2(PxW, PxH);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    private static Vector2 P(double x, double y) => new((float)(x * PxW), (float)(y * PxH));

    // the scale it is drawn at: a small network is drawn large (one street fills the sheet), and redrawn smaller as it grows
    private float _k = 1;
    private Vector2 _o = Vector2.Zero;
    public const float MaxScale = 2.2f;

    /// <summary>A point on the paper (0..1 from the top left) as a point in the plan's own fractions, at today's scale.</summary>
    public Vector2 PlanAt(Vector2 paper) => (paper * new Vector2(PxW, PxH) - _o) / _k / new Vector2(PxW, PxH);
    /// <summary>A point in the plan's fractions as a point on the paper (0..1), at today's scale.</summary>
    public Vector2 PaperAt(double x, double y) => (P(x, y) * _k + _o) / new Vector2(PxW, PxH);

    /// <summary>Choose the scale: everything drawn (with room for its writing) fits above the title block, no larger than <see cref="MaxScale"/>.</summary>
    private void Fit(PlanSheet sheet)
    {
        _k = 1; _o = Vector2.Zero;
        if (sheet.Nodes.Count == 0) return;
        float x0 = sheet.Nodes.Min(n => (float)n.X) * PxW - 90, x1 = sheet.Nodes.Max(n => (float)Math.Max(n.X, n.X2)) * PxW + 130;
        if (sheet.Nodes.Any(n => n.Kind == PlanKind.Place)) x1 = Math.Max(x1, sheet.Nodes.Where(n => n.Kind == PlanKind.Place).Max(n => (float)n.X) * PxW + 300);
        float y0 = sheet.Nodes.Min(n => (float)n.Y) * PxH - 80, y1 = sheet.Nodes.Max(n => (float)n.Y) * PxH + 170;
        var room = new Rect2(60, 60, PxW - 120, PxH * 0.82f - 60);
        float k = Mathf.Min(MaxScale, Mathf.Min(room.Size.X / (x1 - x0), room.Size.Y / (y1 - y0)));
        if (k < 1.08f) return;   // the whole network: drawn at the sheet's own scale
        _k = k;
        _o = room.Position - new Vector2(x0, y0) * k + new Vector2((room.Size.X - (x1 - x0) * k) / 2, 0);
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(0, 0, PxW, PxH), Paper);
        // the draughtsman's border
        DrawRect(new Rect2(24, 24, PxW - 48, PxH - 48), Rule, false, 3);
        DrawRect(new Rect2(34, 34, PxW - 68, PxH - 68), Rule, false, 1);
        if (Sheet is not { } sheet) return;
        var at = sheet.Nodes.ToDictionary(n => n.Id);
        DrawSetTransform(_o, 0, new Vector2(_k, _k));

        // a tea ring over Hollow Farm, from a mug put down on it one wet afternoon
        if (at.TryGetValue("lot-hollow-farm", out var farm)) DrawArc(P(farm.X, farm.Y) + new Vector2(-30, 18), 62, 0.4f, 6.0f, 48, Tea, 7);

        // who rings whom (DP1): soft pencil threads, bowed so they never lie along a row
        foreach (var (ta, tb) in sheet.Ties ?? Array.Empty<(string, string)>())
            if (at.TryGetValue(ta, out var na) && at.TryGetValue(tb, out var nb)) Thread(P(na.X, na.Y), P(nb.X, nb.Y));

        foreach (var l in sheet.Links)
            if (at.TryGetValue(l.From, out var a) && at.TryGetValue(l.To, out var b))
                Link(l, End(a, true), End(b, false), b.Kind == PlanKind.Home);

        foreach (var n in sheet.Nodes.Where(n => n.Kind == PlanKind.Cable)) Cable(n);
        foreach (var n in sheet.Nodes.Where(n => n.Kind != PlanKind.Cable)) Mark(n);

        var notes = sheet.Nodes.Where(n => n.Kind == PlanKind.Note).ToList();
        if (notes.Count > 0) Text(P(notes[0].X, notes[0].Y) + new Vector2(0, -44), "By arrangement (the Ledger):", 20, InkC, _bold);

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        TitleBlock();
    }

    private static readonly Color ThreadC = new(0.48f, 0.48f, 0.5f, 0.45f);

    /// <summary>A pencil thread between two homes that ring each other: a shallow arc, bowed by a fifth of its length.</summary>
    private void Thread(Vector2 a, Vector2 b)
    {
        var d = b - a;
        if (d.Length() < 4) return;
        var bow = new Vector2(-d.Y, d.X).Normalized() * (d.Length() * 0.2f + 12);
        var mid = (a + b) / 2 + bow;
        var pts = new Vector2[13];
        for (int i = 0; i <= 12; i++)
        {
            float t = i / 12f;
            pts[i] = a * (1 - t) * (1 - t) + mid * 2 * t * (1 - t) + b * t * t;
        }
        DrawPolyline(pts, ThreadC, 1.6f, true);
    }

    /// <summary>Where a line meets a mark: a cable's line starts at its band and ends at its row's head.</summary>
    private static Vector2 End(PlanNode n, bool from) => n.Kind == PlanKind.Cable && from ? P(n.X2, n.Y) : P(n.X, n.Y);

    private static Color InkOf(PlanInk ink, Color own) => ink switch
    {
        PlanInk.Ink => own,
        PlanInk.Pencil => PencilC,
        PlanInk.Faint => FaintC,
        _ => own.Lerp(Paper, 0.55f),
    };

    private static Color MediumColour(LinkMedium m) => m switch
    {
        LinkMedium.Copper => new Color(0.55f, 0.32f, 0.15f),
        LinkMedium.PoleCable => new Color(0.3f, 0.22f, 0.14f),
        LinkMedium.Microwave => new Color(0.18f, 0.45f, 0.25f),
        LinkMedium.Fibre => new Color(0.88f, 0.48f, 0.08f),
        LinkMedium.SeaCable => new Color(0.1f, 0.25f, 0.6f),
        LinkMedium.Cell => new Color(0.5f, 0.2f, 0.6f),
        _ => InkC,
    };

    private void Link(PlanLink l, Vector2 a, Vector2 b, bool leadIn)
    {
        var own = l.Owner is not null ? new Color(0.6f, 0.25f, 0.2f) : l.Colour.Length > 0 ? new Color(l.Colour) : MediumColour(l.Medium);
        var col = InkOf(l.Ink, own);
        float w = leadIn ? 2.5f : l.Elbow ? 6f : 4f;
        // a project's line down the duct runs beside the cables' feeds, not on top of them
        if (l.Elbow && l.Colour.Length == 0) { a += new Vector2(9, 0); b += new Vector2(0, 7); }
        var pts = l.Elbow ? new[] { a, new Vector2(a.X, b.Y), b } : new[] { a, b };
        for (int i = 0; i + 1 < pts.Length; i++)
        {
            var (p, q) = (pts[i], pts[i + 1]);
            if (p.DistanceTo(q) < 1) continue;
            if (l.Ink == PlanInk.Pencil) { Dashed(p, q, PencilC, 2.5f, 14, 10); continue; }
            switch (l.Medium)
            {
                case LinkMedium.PoleCable:
                    DrawLine(p, q, col, w, true);
                    Ticks(p, q, col, 26, 9);
                    break;
                case LinkMedium.Microwave:
                    Dashed(p, q, col, w, 22, 12);
                    break;
                case LinkMedium.Fibre:
                {
                    var side = (q - p).Normalized().Orthogonal() * 3.5f;
                    DrawLine(p + side, q + side, col, 2.5f, true);
                    DrawLine(p - side, q - side, col, 2.5f, true);
                    break;
                }
                case LinkMedium.SeaCable:
                    Wavy(p, q, col, w);
                    break;
                case LinkMedium.Cell or LinkMedium.Radio or LinkMedium.Satellite:
                    Dashed(p, q, col, w, 5, 10);
                    break;
                default:
                    DrawLine(p, q, col, w, true);
                    break;
            }
            if (l.Ink == PlanInk.Struck) Cross((p + q) / 2, col.Darkened(0.3f), 14);
        }
    }

    private void Cable(PlanNode n)
    {
        var col = new Color(n.Colour);
        var head = P(n.X, n.Y); var end = P(n.X2, n.Y);
        if (n.Ink == PlanInk.Pencil) Dashed(head, end, col, 6, 18, 10);
        else DrawLine(head, end, col, 7, true);
        var band = new Rect2(head + new Vector2(-30, -17), new Vector2(60, 34));
        DrawRect(band, col);
        DrawRect(band, InkC, false, 2);
        Text(band.Position + new Vector2(0, 26), n.Label, 24, Colors.White, _bold, 60, HorizontalAlignment.Center);
        int i = 0;
        foreach (var note in n.Notes ?? Array.Empty<string>())
        {
            bool tag = note is "COIL" or "PG" or "WET" or "DIS" or "SHORT" or "EARTH";
            var nc = note is "WET" or "DIS" or "SHORT" or "EARTH" ? Red : tag ? new Color(0.16f, 0.38f, 0.24f) : InkC;
            Text(end + new Vector2(14, -6 + 22 * i++), tag ? $"[{note}]" : note, 19, nc, tag ? _bold : _font);
        }
    }

    private void Mark(PlanNode n)
    {
        var p = P(n.X, n.Y);
        var ink = InkOf(n.Ink, InkC);
        switch (n.Kind)
        {
            case PlanKind.Frame:
            {
                DrawRect(new Rect2(p + new Vector2(-20, -40), new Vector2(40, 80)), InkC);
                for (int r = 0; r < 6; r++) DrawLine(p + new Vector2(-14, -30 + r * 12), p + new Vector2(14, -30 + r * 12), Paper.Darkened(0.2f), 2);
                // written to the right of the duct that runs down from it
                Text(p + new Vector2(14, 60), "THE FRAME", 22, InkC, _bold);
                Text(p + new Vector2(14, 82), "1 Main Street", 18, InkC);
                int i = 0;
                foreach (var note in n.Notes ?? Array.Empty<string>()) Text(p + new Vector2(14, 104 + 21 * i++), "+ " + note, 18, InkC);
                break;
            }
            case PlanKind.Terminal:
                DrawCircle(p, 9, new Color(n.Colour));
                DrawArc(p, 9, 0, Mathf.Tau, 20, InkC, 2.5f, true);
                break;
            case PlanKind.Home:
            {
                var fill = n.Ink == PlanInk.Ink ? (n.Colour.Length > 0 ? new Color(n.Colour) : InkC).Lerp(Paper, 0.55f) : Paper;
                float s = n.Id.Contains("farm") ? 1.5f : 1f;
                var body = new Rect2(p + new Vector2(-12, -6) * s, new Vector2(24, 16) * s);
                var roof = new[] { p + new Vector2(-15, -6) * s, p + new Vector2(0, -18) * s, p + new Vector2(15, -6) * s };
                DrawRect(body, fill);
                DrawColoredPolygon(roof, fill);
                if (n.Ink == PlanInk.Pencil)
                {
                    Dashed(body.Position, body.Position + new Vector2(body.Size.X, 0), PencilC, 2, 5, 4);
                    Dashed(body.Position + body.Size, body.Position + new Vector2(0, body.Size.Y), PencilC, 2, 5, 4);
                    Dashed(roof[0], roof[1], PencilC, 2, 5, 4); Dashed(roof[1], roof[2], PencilC, 2, 5, 4);
                }
                else
                {
                    DrawRect(body, ink, false, n.Ink == PlanInk.Ink ? 2.5f : 1.5f);
                    DrawPolyline(roof, ink, n.Ink == PlanInk.Ink ? 2.5f : 1.5f, true);
                }
                float ty = (n.Above ? -24 * s : 31 * s) + (n.Far ? (n.Above ? -18 : 18) : 0);
                Text(p + new Vector2(-70, ty), n.Label, 17, n.Ink == PlanInk.Faint ? FaintC.Darkened(0.15f) : ink, null, 140, HorizontalAlignment.Center);
                break;
            }
            case PlanKind.Place:
            {
                if (n.Ink == PlanInk.Pencil) { for (int k = 0; k < 12; k += 2) DrawArc(p, 15, k * Mathf.Tau / 12, (k + 1) * Mathf.Tau / 12, 4, PencilC, 3); }
                else { DrawCircle(p, 15, Paper); DrawArc(p, 15, 0, Mathf.Tau, 28, ink, 3.5f, true); DrawCircle(p, 6, ink); }
                // written above-right, clear of the lines that leave it sideways
                Text(p + new Vector2(18, -14), n.Label + (n.Ink == PlanInk.Pencil ? " (under way)" : ""), 22, ink, _bold, 300);
                if (n.Ink == PlanInk.Struck) DrawLine(p + new Vector2(16, -21), p + new Vector2(20 + _bold.GetStringSize(n.Label, HorizontalAlignment.Left, -1, 22).X, -21), Red, 3);
                int i = 0;
                foreach (var note in n.Notes ?? Array.Empty<string>()) Text(p + new Vector2(18, 34 + 21 * i++), "+ " + note, 18, InkC, null, 300);
                break;
            }
            case PlanKind.Note:
                Text(p + new Vector2(0, -16), "• " + n.Label, 19, InkC, null, 380);
                break;
        }
        // a fault is ringed in red pencil (the pin itself is a real pin, World.LinePlan)
        if (n.Fault) DrawArc(p, 30, 0, Mathf.Tau, 32, Red, 3.5f, true);
    }

    private void TitleBlock()
    {
        var r = new Rect2(P(0.755, 0.835), P(0.985, 0.975) - P(0.755, 0.835));
        DrawRect(r, Paper);
        DrawRect(r, InkC, false, 3);
        DrawLine(r.Position + new Vector2(0, 58), r.Position + new Vector2(r.Size.X, 58), InkC, 2);
        Text(r.Position + new Vector2(16, 44), "LINE PLAN", 34, InkC, _bold);
        Text(r.Position + new Vector2(16, r.Size.Y - 14), Asof + (_k > 1 ? $", drawn at {_k:0.#} times" : ""), 18, InkC);
        // the legend
        var o = r.Position + new Vector2(16, 84);
        (LinkMedium M, string Name)[] keys = { (LinkMedium.Copper, "copper"), (LinkMedium.PoleCable, "on poles"), (LinkMedium.Microwave, "microwave"),
            (LinkMedium.Fibre, "fibre"), (LinkMedium.SeaCable, "under the sea"), (LinkMedium.Cell, "radio") };
        for (int i = 0; i < keys.Length; i++)
        {
            var q = o + new Vector2(i % 2 * 225, i / 2 * 30);
            Link(new PlanLink("", "", keys[i].M, PlanInk.Ink), q + new Vector2(0, -7), q + new Vector2(60, -7), false);
            Text(q + new Vector2(72, 0), keys[i].Name, 18, InkC);
        }
        var pq = o + new Vector2(225, 60);
        Dashed(pq + new Vector2(0, -7), pq + new Vector2(60, -7), PencilC, 2.5f, 14, 10);
        Text(pq + new Vector2(72, 0), "pencil: under way", 18, InkC);
    }

    private void Text(Vector2 at, string s, int size, Color col, Font? font = null, float width = -1, HorizontalAlignment align = HorizontalAlignment.Left) =>
        DrawString(font ?? _font, at, s, align, width, size, col);

    private void Dashed(Vector2 a, Vector2 b, Color col, float w, float on, float off)
    {
        float len = a.DistanceTo(b); var d = (b - a) / Mathf.Max(len, 0.001f);
        for (float t = 0; t < len; t += on + off) DrawLine(a + d * t, a + d * Mathf.Min(t + on, len), col, w, true);
    }

    private void Ticks(Vector2 a, Vector2 b, Color col, float every, float half)
    {
        float len = a.DistanceTo(b); var d = (b - a) / Mathf.Max(len, 0.001f); var n = d.Orthogonal() * half;
        for (float t = every / 2; t < len; t += every) DrawLine(a + d * t - n, a + d * t + n, col, 2.5f, true);
    }

    private void Wavy(Vector2 a, Vector2 b, Color col, float w)
    {
        float len = a.DistanceTo(b); var d = (b - a) / Mathf.Max(len, 0.001f); var n = d.Orthogonal();
        int steps = Mathf.Max(2, (int)(len / 6));
        var pts = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++) { float t = len * i / steps; pts[i] = a + d * t + n * Mathf.Sin(t / 14f) * 6; }
        DrawPolyline(pts, col, w, true);
    }

    private void Cross(Vector2 c, Color col, float r)
    {
        DrawLine(c + new Vector2(-r, -r), c + new Vector2(r, r), col, 3, true);
        DrawLine(c + new Vector2(-r, r), c + new Vector2(r, -r), col, 3, true);
    }
}
