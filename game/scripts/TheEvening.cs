using Godot;
using Telo.Game.World;
using Telo.Sim.Net;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// The evening at the board, in the world (EV1, D66). The switchboard does the work (cords, lamps, the bell); this carries the
/// words to PIP's phone (who's ringing, who gave up) and seats Grace Okafor at the board on the evenings she minds it. The
/// rules are all in the sim's <see cref="EveningBoard"/>.
/// </summary>
public partial class GameRoot
{
    /// <summary>Rings and give-ups already said on the phone, so each is said once.</summary>
    private readonly HashSet<string> _eveningSaid = new();
    private int _eveningSaidDay = -1;
    private Node3D? _grace;

    /// <summary>Twice a second: name each caller as they ring (an evening that's yours), say when someone gives up, seat Grace.</summary>
    private void WatchTheEvening()
    {
        var s = Sim.State;
        if (_eveningSaidDay != s.Day) { _eveningSaidDay = s.Day; _eveningSaid.Clear(); }
        if (EveningBoard.Tonight(s) is { Minder: Minder.You, BedAt: < 0 } e)
        {
            foreach (var call in e.Calls)
            {
                if (call.RingingSince >= 0 && _eveningSaid.Add($"ring:{call.CustomerId}:{(call.Redialled ? 2 : 1)}"))
                {
                    _pip.Once("evening");
                    _phoneView.Say(EveningBoard.RingingText(s, call.CustomerId), "pip.text");
                }
                if (call.GaveUp && _eveningSaid.Add($"gave:{call.CustomerId}")) _phoneView.Say(EveningBoard.GaveUpText(s, call), "pip.beep");
            }
        }
        if (EveningBoard.Who(s, _content) == Minder.Grace) _pip.Once("grace");
        SeatGrace();
    }

    /// <summary>Grace at the board from six till eleven on the evenings she minds it: a chair, her knitting, a headset (`staff.grace`, a box first).</summary>
    private void SeatGrace()
    {
        bool there = EveningBoard.Who(Sim.State, _content) == Minder.Grace && Clock.Hour(Sim.State) is >= 18 and < 23;
        if (!there) { if (_grace is not null) _grace.Visible = false; return; }
        if (_grace is null)
        {
            // seated facing the board, a little to the left of its middle, so the ports stay in view over her shoulder
            _grace = Props.Make("staff.grace", GraceBox);
            _switch.AddChild(_grace);
            _grace.Position = new Vector3(-0.35f, -_switch.Position.Y, 0.62f);
        }
        _grace.Visible = true;
    }

    /// <summary>Grace as boxes until her model is made: a kitchen chair with her cushion, cardigan, curls, the headset, knitting in her lap.</summary>
    private static Node3D GraceBox()
    {
        var wood = new Color(0.45f, 0.3f, 0.18f); var cardigan = new Color(0.55f, 0.28f, 0.35f); var skirt = new Color(0.22f, 0.24f, 0.32f);
        var skin = new Color(0.36f, 0.24f, 0.17f); var hair = new Color(0.78f, 0.77f, 0.75f); var wool = new Color(0.3f, 0.55f, 0.6f);
        // she faces the board (-Z here); the chair's back is behind her (+Z)
        return new LowPoly()
            .Box(new Vector3(0, 0.44f, 0.02f), new Vector3(0.42f, 0.04f, 0.4f), wood)                                     // seat
            .Box(new Vector3(-0.18f, 0.21f, -0.16f), new Vector3(0.04f, 0.42f, 0.04f), wood).Box(new Vector3(0.18f, 0.21f, -0.16f), new Vector3(0.04f, 0.42f, 0.04f), wood)
            .Box(new Vector3(-0.18f, 0.45f, 0.2f), new Vector3(0.04f, 0.9f, 0.04f), wood).Box(new Vector3(0.18f, 0.45f, 0.2f), new Vector3(0.04f, 0.9f, 0.04f), wood)
            .Box(new Vector3(0, 0.82f, 0.2f), new Vector3(0.4f, 0.18f, 0.03f), wood)                                     // chair back
            .Box(new Vector3(0, 0.49f, 0.04f), new Vector3(0.38f, 0.06f, 0.34f), new Color(0.8f, 0.6f, 0.25f))         // her cushion from home
            .Box(new Vector3(0, 0.56f, -0.1f), new Vector3(0.36f, 0.12f, 0.36f), skirt)                                  // lap
            .Box(new Vector3(-0.09f, 0.27f, -0.27f), new Vector3(0.11f, 0.5f, 0.11f), skirt).Box(new Vector3(0.09f, 0.27f, -0.27f), new Vector3(0.11f, 0.5f, 0.11f), skirt)
            .Box(new Vector3(0, 0.84f, 0.04f), new Vector3(0.38f, 0.5f, 0.24f), cardigan)                                // body
            .Box(new Vector3(-0.22f, 0.76f, -0.06f), new Vector3(0.09f, 0.34f, 0.1f), cardigan).Box(new Vector3(0.22f, 0.76f, -0.06f), new Vector3(0.09f, 0.34f, 0.1f), cardigan)
            .Box(new Vector3(0, 0.66f, -0.2f), new Vector3(0.22f, 0.06f, 0.1f), wool)                                    // knitting in her lap
            .Box(new Vector3(0, 1.2f, 0.04f), new Vector3(0.2f, 0.23f, 0.2f), skin)                                      // head
            .Box(new Vector3(0, 1.3f, 0.06f), new Vector3(0.25f, 0.13f, 0.25f), hair)                                    // curls
            .Box(new Vector3(0, 1.35f, 0.04f), new Vector3(0.27f, 0.02f, 0.04f), new Color(0.1f, 0.1f, 0.1f))           // headset band
            .Box(new Vector3(-0.08f, 1.15f, -0.12f), new Vector3(0.02f, 0.02f, 0.1f), new Color(0.1f, 0.1f, 0.1f))      // its mouthpiece
            .Instance();
    }

    /// <summary>The line rack's lamps: by hand or with Grace, a line is busy while its cord is in; otherwise the overnight rules' lines in use.</summary>
    private int LinesBusyNow(EveningReport tonight, int slot)
    {
        var s = Sim.State;
        if (EveningBoard.Tonight(s) is not null) return s.Evening.Cords.Keys.Count(l => l < EveningBoard.Lines(s));
        return slot >= 0 && slot < BoardRules.Slots ? tonight.InUse[slot] : 0;
    }
}
