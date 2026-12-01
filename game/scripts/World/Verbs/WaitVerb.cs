using Godot;
using Telo.Sim.Content;

namespace Telo.Game.World.Verbs;

/// <summary>
/// Wait (HO2): nothing to hold while you wait. The signboard says what for and until when, and PIP's morning text says when
/// it's over (PhoneRules.WaitOver). Then the letter that ends it is pinned to the signboard: read it (the step's own minutes)
/// and the work goes on.
/// </summary>
public partial class WaitVerb : Verb
{
    public override StepKind Kind => StepKind.Wait;

    private readonly Interactable _letter;
    private readonly Node3D _paper;
    private int _step;
    private bool _live;

    public WaitVerb(VerbSite site) : base(site)
    {
        _paper = new LowPoly().Box(Vector3.Zero, new Vector3(0.21f, 0.28f, 0.004f), new Color(0.97f, 0.96f, 0.9f))
            .Box(new Vector3(0, 0.1f, 0.003f), new Vector3(0.12f, 0.02f, 0.002f), new Color(0.2f, 0.25f, 0.45f))   // the letterhead
            .Box(new Vector3(0, 0.02f, 0.003f), new Vector3(0.16f, 0.008f, 0.002f), VerbKit.Cable * 2f)
            .Box(new Vector3(0, -0.02f, 0.003f), new Vector3(0.16f, 0.008f, 0.002f), VerbKit.Cable * 2f)
            .Box(new Vector3(0, -0.06f, 0.003f), new Vector3(0.1f, 0.008f, 0.002f), VerbKit.Cable * 2f).Instance("LetterPaper");
        AddChild(_paper);
        _letter = VerbKit.Hot("Letter", new Vector3(0.3f, 0.35f, 0.15f));
        AddChild(_letter);
        _letter.Prompt = () => WhyNot is { } why ? $"{Def.Name}: {why}" : $"The wait is over: read the letter pinned to the signpost {Of}";
        _letter.CanUse = () => _live && WhyNot is null;
        _letter.HoldSeconds = () => _letter.CanUse() ? HoldNow : 0f;
        _letter.HoldSound = () => "paper.page";
        _letter.DoneSound = () => "paper.slip";
        // the work shows on the thing (no bar, HO1): the letter lifts off its pin towards you as you read it
        _letter.OnHold = t => { _paper.Position = _letter.Position + new Vector3(0, 0.05f * t, 0.12f * t); _paper.Rotation = new Vector3(-0.5f * t, 0, 0); };
        _letter.OnUse = () => W.Done(Def, false);
    }

    public override void Sync(int step, int click, bool live)
    {
        _step = step; _live = live;
        var at = Site.View.SignAt + new Vector3(0, -0.58f, -0.005f);   // pinned to the post, under the board's words
        _paper.Position = at;
        _paper.Visible = live;
        _letter.Position = at;
        VerbKit.Live(_letter, live);
    }

    public override Interactable? Next() => _live ? _letter : null;
}
