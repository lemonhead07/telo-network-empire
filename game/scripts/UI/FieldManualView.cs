using Godot;
using Telo.Sim.Content;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// The progressive TELO Field Manual (PROG1): picked up off your desk or opened from the Story Board,
/// read in your hands (mousewheel turns pages, G puts it down).
/// Page 0 always shows your live Current Chapter + 3-step instructions + What's Next;
/// Pages 1..N grow automatically as you uncover new chapters and acts — zero future spoilers!
/// </summary>
public partial class FieldManualView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    private const int Big = 38, Small = 28;

    public override void Rebuild()
    {
        Clear(Body);
        Clear(Footer);
        var s = Sim.State;
        var c = Sim.Content;
        Body.AddThemeConstantOverride("separation", 6);

        var unlocked = StoryGuideRules.UnlockedManualPages(s, c);
        PageTotal = 1 + unlocked.Count;
        PageNo = Math.Clamp(PageNo, 0, PageTotal - 1);

        if (PageNo == 0)
        {
            int idx = StoryGuideRules.ChapterIndex(s, c);
            int total = StoryGuideRules.ChapterCount(c);
            var ch = c.Plot.Count > 0 ? Plot.Current(s, c) : null;
            var g = StoryGuideRules.CurrentGuide(s, c);
            var next = Guidance.Next(s, c).Text;

            Title.Text = $"TELO FIELD MANUAL — CH {idx + 1}/{total}";
            Title.AddThemeFontSizeOverride("font_size", Big);

            Text(Body, ch?.Title ?? "Your Network", Big);
            if (!string.IsNullOrWhiteSpace(ch?.Text))
                Text(Body, ch!.Text, Small);

            Text(Body, "HOW TO COMPLETE THIS CHAPTER:", Big);
            Text(Body, $"1. {g.Step1}\n2. {g.Step2}\n3. {g.Step3}", Small);
            Text(Body, $"RIGHT NOW: {next}", Small);
            Text(Body, $"LOOK FOR: {g.LookFor}", Small);
            Text(Body, StoryGuideRules.SealedNextLine(s, c), Small).Modulate = new Color(0.55f, 0.34f, 0.14f);
        }
        else
        {
            var page = unlocked[PageNo - 1];
            Title.Text = $"TELO FIELD MANUAL ({unlocked.Count}/8 UNLOCKED)";
            Title.AddThemeFontSizeOverride("font_size", Big);
            Text(Body, page.Title, Big);
            Text(Body, page.Body, Small);
            if (unlocked.Count < 8)
                Text(Body, "(More trade chapters unlock automatically as your story advances.)", Small).Modulate = new Color(0.45f, 0.38f, 0.28f);
        }

        PageNumber(28);
    }
}
