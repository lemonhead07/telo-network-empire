using Godot;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Content;

namespace Telo.Game;

/// <summary>
/// The demo (DEMO1, Steam Next Fest): the same game, stopped at the end of Act 0. A build exported with the <c>demo</c>
/// feature (or run with <c>--demo</c>) sets the sim's act cap (<see cref="Telo.Sim.World.GameState.ActCap"/>, never saved),
/// so a demo save loaded into the full game carries straight on into Act 1. Once Act 0's work is done a card turns up on the
/// desk, propped against the answering machine: that's the demo, the save carries on, where to wishlist it. It is picked up and
/// read in your hands (IW1); PIP's phone says where it is. The player can keep on with Act 0 as long as they like.
/// </summary>
public partial class GameRoot
{
    /// <summary>This copy is the demo: decided once, at the first launch (a reload after a load keeps it).</summary>
    private static bool? _demo;
    public static bool IsDemo => _demo == true;

    private Interactable? _demoCard;
    private HeldPaper? _demoPaper;
    private bool _demoRead;
    private bool _demoDreaming;

    private static readonly CardView.Side[] DemoSides =
    {
        new("THAT'S THE DEMO",
            "Two people pay you every month. That was the hard part.",
            "The full game carries on from 1983 to 2035: a bulletin board in the back room, villages over the hill, a data centre on the flats, mobile masts, orbit, and back to Exchange 0.",
            "Your save carries straight on in the full game."),
        new("WHERE TO FIND IT",
            "TELO: Network Empire, on Steam. Wishlist it there and Steam tells you the day it opens.",
            "Until then the town is still yours: knock on doors, take odd jobs, wire the frame.",
            "P.S. Sol says the modems won't sell themselves. They might, though."),
    };

    /// <summary>Read the demo flag once (the exported feature, or <c>--demo</c>) and put the cap on this game's state.</summary>
    private void SetUpDemo(string[] args)
    {
        _demo ??= OS.HasFeature("demo") || args.Contains("--demo");
        Sim.State.ActCap = IsDemo ? 0 : null;
    }

    /// <summary>The card on the desk (demo only): hidden until the demo is played out.</summary>
    private void BuildDemoCard(Node3D room, float back)
    {
        if (!IsDemo) return;
        // an A5 card (21 x 15 cm, on its side) leaning back against the front of the answering machine
        _demoCard = new Interactable { Name = "DemoCard", Position = new Vector3(0.72f, 0.813f, back + 0.525f), RotationDegrees = new Vector3(-14, 0, 0), Visible = false, CollisionLayer = 0, CollisionMask = 0 };
        _demoCard.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.23f, 0.17f, 0.03f) } });
        _demoCard.AddChild(new LowPoly().Box(new Vector3(0, 0, -0.002f), new Vector3(0.21f, 0.15f, 0.003f), new Color(0.9f, 0.86f, 0.76f)).Instance());
        _demoCard.Prompt = () => "Pick up the card propped on the answering machine";
        _demoCard.CanUse = () => _demoCard.Visible;
        _demoCard.OnUse = () => { if (!_demoCard.Visible) return; _demoRead = true; Lift(_demoPaper!); };
        room.AddChild(_demoCard);
        Dress(_demoCard, "room.demo-card");
        var view = new CardView(DemoSides, heading: 64, first: 52, rest: 44);
        var screen = WorldScreen.Create(view, 0.2f, glows: false);
        screen.Position = new Vector3(0, 0, 0.001f);
        _demoCard.AddChild(screen);
        view.Show(InterfaceTier.Paper);
        _demoPaper = Paper(_demoCard, screen, "the card", () => InterfaceTier.Paper, new Color(0.9f, 0.86f, 0.76f), 0.008f, fill: 0.46f);
    }

    /// <summary>The slow tick: once Act 0's work is done, trigger <c>dream-act0</c> (in interactive play) before revealing the wishlist card on the desk.</summary>
    private void WatchDemo()
    {
        if (_demoCard is null || _demoCard.Visible || _demoDreaming || !Sim.State.AtActCap(_content)) return;
        if (!GameSettings.Automated && GameSettings.Dreams && !_night
            && !Sim.State.Dreamt.Contains("dream-act0")
            && _content.Dreams.FirstOrDefault(d => d.Id == "dream-act0") is { } dream)
        {
            Sim.Dreamt(dream);
            _demoDreaming = true;
            _ = PlayDemoDreamFinale(dream);
            return;
        }
        ShowDemoCard();
    }

    private void ShowDemoCard()
    {
        if (_demoCard is null || _demoCard.Visible) return;
        _demoCard.Visible = true;
        _demoCard.CollisionLayer = 2;
        _pip.Once("demo");
    }

    /// <summary>Plays <c>dream-act0</c> as the Act 0 demo finale, then returns to the room with the wishlist card propped on the desk.</summary>
    private async Task PlayDemoDreamFinale(DreamDef dream)
    {
        _night = true; _nightSkip = false; _stepsStop = false;
        _holdClock = true;
        bool hud = _hud.Visible;
        _hud.Visible = false;
        EyeCamera();
        _clipCam.Fov = _player.Camera.Fov;
        _clipCam.GlobalTransform = _player.Camera.GlobalTransform;
        _player.SetActive(false);
        try
        {
            await Fade(1f, 0.9f, new Color(0.10f, 0.13f, 0.24f));
            if (!_nightSkip)
            {
                _dreaming = true;
                var play = PlayDream(dream);
                await Fade(0f, 1.0f);
                await play;
                _dreaming = false;
                await Fade(1f, 0.7f, new Color(0.10f, 0.13f, 0.24f));
            }
        }
        finally
        {
            _dreaming = false; _stepsStop = true;
            _nightHour = null;
            _clipCam.Current = false;
            _player.SetActive(true);
            _hud.Visible = hud;
            await Fade(0f, 0.6f, skippable: false);
            _holdClock = false;
            _night = false;
            _demoDreaming = false;
            ShowDemoCard();
        }
    }
}
