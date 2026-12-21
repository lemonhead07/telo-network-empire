using Godot;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// In-hand viewer for the stacked signed customer Job Sheets on your desk spike (RICH1, extends IN3 HeldPaper).
/// Lists newest sheets first with stars, customer remarks, worker credit &amp; highlighted open callbacks.
/// </summary>
public partial class JobSheetPaperView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    public Func<string, string> NameOf { get; set; } = id => id;

    private const int PerPage = 3;
    private const int Big = 34, Med = 26, Small = 23;

    public override void Rebuild()
    {
        Clear(Body);
        Clear(Footer);
        var s = Sim.State;
        var sheets = s.Sheets.AsEnumerable().Reverse().ToList();
        Body.AddThemeConstantOverride("separation", 8);

        PageTotal = Math.Max(1, (sheets.Count + PerPage - 1) / PerPage);
        PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);

        int openCb = sheets.Count(x => JobSheets.Open(s, x));
        Title.Text = $"JOB SHEETS ({sheets.Count}){(openCb > 0 ? $" · {openCb} CALLBACK" : "")}";
        Title.AddThemeFontSizeOverride("font_size", Big);

        if (sheets.Count == 0)
        {
            Text(Body, "The brass spike is empty. Signed sheets stack here after every install.", Small);
            PageNumber(26);
            return;
        }

        foreach (var sh in sheets.Skip(PageNo * PerPage).Take(PerPage))
        {
            string who = NameOf(sh.CustomerId);
            string stars = new string('★', Math.Clamp(sh.Stars, 0, 5)) + new string('☆', Math.Clamp(5 - sh.Stars, 0, 5));
            string by = string.IsNullOrEmpty(sh.By) ? "You" : sh.By;
            bool open = JobSheets.Open(s, sh);
            var date = s.DateOf(sh.Day);

            var hdr = Text(Body, $"{who}   {stars}   ({date}, by {by})", Med);
            hdr.Modulate = open ? new Color(0.68f, 0.14f, 0.14f) : new Color(0.10f, 0.16f, 0.28f);
            Text(Body, $"  \"{sh.Line}\"", Small);
            if (open)
                Text(Body, $"  OPEN CALLBACK: fix {sh.Callback ?? "finish issue"} (~{sh.CallbackMinutes} min) to restore star!", Small).Modulate = new Color(0.68f, 0.14f, 0.14f);
            else if (!string.IsNullOrEmpty(sh.Callback) && sh.CalledBack)
                Text(Body, $"  Callback completed ({sh.Callback}).", Small).Modulate = new Color(0.14f, 0.42f, 0.22f);
        }

        PageNumber(26);
    }
}
