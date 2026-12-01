using Godot;
using Telo.Sim.Content;

namespace Telo.Game.World.Verbs;

/// <summary>
/// Hand over (HO2): walk the paper to a person and give it to them, as with Jory's tickets. The instructions you typed out are
/// pinned to the signboard; take them, then hold E on the person whose turn it is (one per click: "Show the Thursday club how
/// to log in" is two of the club). Whoever has been shown holds the card. The people are here only while the step is.
/// </summary>
public partial class HandOverVerb : Verb
{
    public override StepKind Kind => StepKind.HandOver;
    public override bool Owns(string what) => what == "card";

    private readonly Interactable _card;
    private readonly Node3D _pinned;
    private readonly List<(Node3D Body, Interactable Hot, Node3D Card)> _people = new();
    private int _step, _click;
    private bool _live;

    private static readonly Color[] Coats = { new(0.55f, 0.32f, 0.3f), new(0.3f, 0.42f, 0.36f), new(0.42f, 0.38f, 0.55f), new(0.6f, 0.5f, 0.3f) };

    public HandOverVerb(VerbSite site) : base(site)
    {
        _pinned = new LowPoly().Box(Vector3.Zero, new Vector3(0.21f, 0.15f, 0.004f), VerbKit.Paper)
            .Box(new Vector3(0, 0.04f, 0.003f), new Vector3(0.15f, 0.01f, 0.002f), VerbKit.Cable * 2f).Instance("Instructions");
        AddChild(_pinned);
        _card = VerbKit.Hot("TakeCard", new Vector3(0.3f, 0.25f, 0.15f));
        AddChild(_card);
        _card.Prompt = () => Holding ? "The instructions are in your hand: give them to whoever's next"
            : WhyNot is { } why ? $"{Def.Name}: {why}" : $"{StepDef(_step).Verb}: take the instructions you typed out";
        _card.CanUse = () => _live && !Holding && WhyNot is null;
        _card.OnUse = () => W.Hand.Take(Def.Id, "card", 0, Card(), VerbHand.OneHand);
        _card.DoneSound = () => "paper.slip";
    }

    private bool Holding => W.Hand.Holds(Def.Id, "card");

    public override void Sync(int step, int click, bool live)
    {
        _step = step; _click = click; _live = live;
        int clicks = StepDef(step).Clicks;
        while (live && _people.Count < clicks) AddPerson(_people.Count, clicks);
        var at = Site.View.SignAt + new Vector3(0, -0.6f, -0.005f);   // pinned to the post, under the board's words
        _pinned.Position = at;
        _pinned.Visible = live && !Holding;
        _card.Position = at;
        VerbKit.Live(_card, live && !Holding);
        for (int k = 0; k < _people.Count; k++)
        {
            var (body, hot, card) = _people[k];
            body.Visible = live && k < clicks;
            card.Visible = k < click;
            VerbKit.Live(hot, live && k == click);
        }
    }

    public override Interactable? Next() => !_live ? null : Holding ? _people.ElementAtOrDefault(_click).Hot : _card;

    public override void Tick(double delta)
    {
        if (_live && _pinned.Visible == Holding) { _pinned.Visible = !Holding; VerbKit.Live(_card, !Holding); }
    }

    /// <summary>One of the people to be shown: standing in front of the site, facing it.</summary>
    private void AddPerson(int k, int count)
    {
        var coat = Coats[k % Coats.Length];
        var skin = new Color(0.8f, 0.62f, 0.5f) * (k % 2 == 0 ? 1f : 0.8f);
        var body = Props.Make("person.club-member", () => new LowPoly()
            .Box(new Vector3(-0.1f, 0.42f, 0), new Vector3(0.16f, 0.84f, 0.2f), new Color(0.25f, 0.24f, 0.28f))
            .Box(new Vector3(0.1f, 0.42f, 0), new Vector3(0.16f, 0.84f, 0.2f), new Color(0.25f, 0.24f, 0.28f))
            .Box(new Vector3(0, 1.14f, 0), new Vector3(0.46f, 0.62f, 0.26f), coat)
            .Box(new Vector3(-0.3f, 1.1f, 0), new Vector3(0.12f, 0.58f, 0.14f), coat).Box(new Vector3(0.3f, 1.1f, 0), new Vector3(0.12f, 0.58f, 0.14f), coat)
            .Box(new Vector3(0, 1.6f, 0), new Vector3(0.24f, 0.26f, 0.24f), skin)
            .Box(new Vector3(0, 1.74f, -0.02f), new Vector3(0.26f, 0.06f, 0.26f), new Color(0.75f, 0.74f, 0.72f)).Instance("Person"));
        float x = (k - (count - 1) / 2f) * 1.1f;
        body.Position = new Vector3(x, 0, Site.View.Front + 2.4f);
        body.Rotation = new Vector3(0, Mathf.Pi + (k % 2 == 0 ? 0.25f : -0.25f), 0);   // facing the site, chatting
        AddChild(body);
        var card = Card();
        card.Position = new Vector3(0.22f, 0.98f, -0.16f);
        card.Rotation = new Vector3(-1.1f, 0, 0);
        body.AddChild(card);
        int index = k;
        var hot = VerbKit.Hot($"Person{k}", new Vector3(0.7f, 1.8f, 0.6f));
        hot.Position = new Vector3(0, 0.95f, 0);
        hot.Prompt = () => !Holding ? $"{StepDef(_step).Verb}: take the instructions off the signpost first"
            : WhyNot is { } why ? $"{Def.Name}: {why}" : $"{StepDef(_step).Verb}: give them the instructions and show them {Of}";
        hot.CanUse = () => _live && index == _click && Holding && WhyNot is null;
        hot.HoldSeconds = () => hot.CanUse() ? HoldNow : 0f;
        hot.HoldSound = () => "paper.page";
        hot.DoneSound = () => "paper.slip";
        // the work shows on the thing (no bar, HO1): they take the card and look it over
        hot.OnHold = t => { card.Visible = t > 0 || index < _click; card.Scale = Vector3.One * Mathf.Max(0.05f, t > 0 ? t : 1f); };
        hot.OnUse = () => { if (W.Done(Def, false)) W.Hand.Used(); };
        body.AddChild(hot);
        _people.Add((body, hot, card));
    }

    private static Node3D Card() => new LowPoly().Box(Vector3.Zero, new Vector3(0.15f, 0.21f, 0.004f), VerbKit.Paper)
        .Box(new Vector3(0, 0.06f, 0.003f), new Vector3(0.1f, 0.01f, 0.002f), VerbKit.Cable * 2f)
        .Box(new Vector3(0, 0.02f, 0.003f), new Vector3(0.11f, 0.006f, 0.002f), VerbKit.Cable * 2f).Instance("Card");
}
