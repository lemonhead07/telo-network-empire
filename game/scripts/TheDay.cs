using Godot;
using Telo.Game.Player;
using Telo.Game.World;
using Telo.Sim.Phone;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// The day runs on the timesheet, in the world (TIME2, D63). Every frame the game lives the clock as <see cref="DayClock"/>
/// says for where you are: it waits while E is held, and a one-hold job's own minutes pass when it's done (<see cref="Worked"/>).
/// The wall clock and the sky show it racing at home; PIP's phone carries the words: walking off a job half done, a job
/// called off, and today's jobs done. The rules are all in the sim; this only feeds it and shows it.
/// </summary>
public partial class GameRoot
{
    private WallClock _wallClock = null!;
    /// <summary>The job PIP last warned you about leaving: said once each time you walk off, again only after you've been back.</summary>
    private string? _warnedFor;
    private int _doneSaidDay = -1;
    /// <summary>The clock is racing by itself at home right now (D63): the wall clock's hand blurs. Dev shots read it too.</summary>
    private bool _speedingUp;

    /// <summary>One frame of the day: where you are, what you're doing, and the clock moved by that.</summary>
    private void LiveTheDay(double delta)
    {
        SphereBody body = _van.Driven ? _van : _player;
        var here = PlanetBuilder.ToSim(body.GlobalPosition).Normalized();
        // holding E on something: the clock waits for the job (its minutes pass when it's done, or its step's mark moves)
        var at = DayClock.Where(Sim.State, _content, _planet, here, atHome: PlayerIndoorsAtHome(body.GlobalPosition), atDesk: AnyScreenOpen,
            working: !_van.Driven && _player.HoldProgress > 0);
        Sim.ClockPace = 8.0 / Mathf.Max(1, GameSettings.DayMinutes);   // the player's day length (D65)
        _speedingUp = DayClock.SpeedingUp(Sim.State, at);
        if (DayClock.Leaving(Sim.State, at))
        {
            if (_warnedFor != Sim.State.OnJob!.Key) { _warnedFor = Sim.State.OnJob.Key; _phoneView.Say(PhoneRules.Leaving(Sim.State, _content), "pip.beep"); }
        }
        else if (at.Away <= 0) _warnedFor = null;   // back at it: the next walk-off is warned again
        Sim.Live(delta, at);
    }

    /// <summary>
    /// A one-hold job is done (a pole, a project step, the line card, a repair or odd job at the door, the Yard): its minutes
    /// pass now, as the bot's <c>Pace.Work</c> does. Held, the clock waited; done, the work's time is on it.
    /// </summary>
    private void Worked(int minutes)
    {
        Sim.Worked(minutes);
    }

    /// <summary>Twice a second: PIP says when today's jobs are done (once a day).</summary>
    private void WatchTheDay()
    {
        if (_doneSaidDay == Sim.State.Day || !PhoneRules.DayDone(Sim.State, _content)) return;
        _doneSaidDay = Sim.State.Day;
        _phoneView.Say(PhoneRules.DoneForToday(Sim.State, _content));
    }

    /// <summary>The bed's offer: sleep through the quiet until something needs you, or till morning and the next thing on the timesheet.</summary>
    private string BedPrompt()
    {
        if (Guidance.IsQuiet(Sim.State, _content)) return "Sleep until something needs you (days may pass)";
        if (DayClock.Due(Sim.State) is { } due) return $"Sleep until morning (and miss today's {Telo.Sim.Plan.PlanRules.Clock(due.Start)} job)";
        var next = PhoneRules.Next(Sim.State);
        return PhoneRules.DayDone(Sim.State, _content)
            ? next is null ? "Done for today. Sleep until morning" : $"Done for today. Sleep until morning: next up {next}"
            : next is null ? "Sleep until morning" : $"Sleep until morning (next up {next})";
    }
}
