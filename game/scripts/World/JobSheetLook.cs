using Godot;
using Telo.Sim.World;

namespace Telo.Game.World;

/// <summary>
/// How a signed job sheet looks (IN3, D76): five biro stars, the customer's line, their name. Drawn on the sheet by the door
/// when they sign it, and on the top sheet of the spike on your desk. It shows the sheet; the sim wrote it (<c>JobSheets</c>).
/// </summary>
public static class JobSheetLook
{
    public static readonly Color Ink = new(0.12f, 0.16f, 0.42f), Faint = new(0.78f, 0.78f, 0.76f);

    /// <summary>Five stars in a row across <paramref name="right"/>, the first <paramref name="filled"/> inked in, facing <paramref name="outward"/>.</summary>
    public static MeshInstance3D Stars(int filled, Vector3 centre, Vector3 right, Vector3 up, float r)
    {
        var lp = new LowPoly();
        var outward = right.Cross(up).Normalized();
        for (int i = 0; i < 5; i++)
        {
            var c = centre + right * ((i - 2) * r * 2.3f);
            var col = i < filled ? Ink : Faint;
            for (int k = 0; k < 10; k++)
            {
                Vector3 P(int j)
                {
                    float a = Mathf.Pi / 2 + j * Mathf.Pi / 5, rad = j % 2 == 0 ? r : r * 0.42f;
                    return c + right * (-Mathf.Cos(a) * rad) + up * (Mathf.Sin(a) * rad);
                }
                lp.Tri(c, P(k), P(k + 1), col, outward);
            }
        }
        return lp.Instance("Stars");
    }

    /// <summary>The customer's line and their name, as the sheet has them.</summary>
    public static string Words(JobSheet sheet, string name) =>
        $"\"{sheet.Line}\"\n- {name}" + (sheet.By is { } by ? $"\n(fitted by {by})" : "") + (sheet.CalledBack ? "\nCALLED BACK" : "");
}

/// <summary>
/// The job spike on your desk (IN3): every signed sheet goes on it, yours and your staff's, the newest on top. The top one
/// shows its stars and its line; E on it reads down the last few. Nothing adds them up.
/// </summary>
public partial class JobSpike : Node3D
{
    private const int Drawn = 14;
    private const float Size = 0.13f, Pierce = 0.05f;
    private readonly Node3D _stack = new() { Name = "Stack" };
    private readonly Label3D _top;
    private Node3D? _stars;
    private string _shown = "";
    public Interactable Hot { get; }

    public JobSpike()
    {
        Name = "JobSpike";
        AddChild(Props.Make("room.job-spike", () => new LowPoly()
            .Cylinder(Vector3.Zero, 0.05f, 0.045f, 0.022f, 10, new Color(0.42f, 0.28f, 0.16f))       // the wooden base
            .Cylinder(new Vector3(0, 0.022f, 0), 0.0035f, 0.001f, 0.16f, 6, new Color(0.7f, 0.72f, 0.74f))   // the spike
            .Instance()));
        AddChild(_stack);
        _top = new Label3D
        {
            RotationDegrees = new Vector3(-90, 0, 0), FontSize = 32, PixelSize = 0.00042f, Modulate = new Color(0.12f, 0.12f, 0.16f), OutlineSize = 0,
            Width = 260, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center,
        };
        AddChild(_top);
        Hot = new Interactable { CollisionLayer = 2, CollisionMask = 0, Position = new Vector3(0, 0.06f, Pierce) };
        Hot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Size + 0.02f, 0.14f, Size + 0.02f) } });
        AddChild(Hot);
        Visible = false;
    }

    /// <summary>Catch up with the sheets (cheap when nothing changed).</summary>
    public void Show(IReadOnlyList<JobSheet> sheets, Func<string, string> nameOf)
    {
        var top = sheets.Count > 0 ? sheets[^1] : null;
        string key = top is null ? "" : $"{sheets.Count}:{top.Id}:{top.Stars}:{top.CalledBack}";
        if (key == _shown) return;
        _shown = key;
        Visible = top is not null;
        foreach (var n in _stack.GetChildren()) n.QueueFree();
        _stars?.QueueFree(); _stars = null;
        if (top is null) return;
        int n2 = Math.Min(Drawn, sheets.Count);
        var paper = new LowPoly();
        for (int i = 0; i < n2; i++)
        {
            // each sheet a little askew on the spike, the way they go on
            float y = 0.024f + i * 0.0035f, yaw = ((i * 37) % 23 - 11) * 0.02f;
            var basis = new Basis(Vector3.Up, yaw);
            var shade = 0.93f - (n2 - 1 - i) * 0.006f;
            var a = basis * new Vector3(-Size / 2, 0, -Size / 2); var b = basis * new Vector3(Size / 2, 0, -Size / 2);
            var c = basis * new Vector3(Size / 2, 0, Size / 2); var d = basis * new Vector3(-Size / 2, 0, Size / 2);
            var lift = new Vector3(0, y, Pierce);   // the spike goes through the top margin
            paper.Quad(a + lift, d + lift, c + lift, b + lift, new Color(shade, shade * 0.98f, shade * 0.9f), Vector3.Up);
        }
        _stack.AddChild(paper.Instance("Sheets"));
        float topY = 0.024f + (n2 - 1) * 0.0035f + 0.0015f;
        _stars = JobSheetLook.Stars(top.Stars, new Vector3(0, topY, 0.012f), Vector3.Right, Vector3.Forward, 0.009f);
        AddChild(_stars);
        _top.Position = new Vector3(0, topY, 0.068f);
        _top.Text = JobSheetLook.Words(top, nameOf(top.CustomerId));
    }
}
