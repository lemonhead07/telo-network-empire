using Godot;
using Telo.Sim.Almanac;
using Telo.Sim.Phone;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// PIP in your hand (spine step 4): the clock, the money, today's texts and the "next" line, on a phone held at the edge of view.
/// It replaces the status strip and the speech bubbles, and (IW1) the words that used to float under the crosshair: what you
/// are looking at and what E does are its top line. It is for reading only: nothing on it is pressed.
/// </summary>
public partial class PhoneView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    private string _next = "", _where = "", _here = "";
    private Label? _hereLine;
    private float _hour;
    private readonly Queue<(string Text, string Sound)> _live = new();
    private string? _saying;
    private float _sayLeft;
    private TextMessage? _lastText;
    private bool _textsSeen;

    /// <summary>What PIP is saying on the phone right now (null between sayings).</summary>
    public string? Saying => _saying;

    /// <summary>PIP says something now (a tip, a pager beep). Shown on the phone for its reading time, with its sound as it comes up.</summary>
    public void Say(string text, string sound = "pip.text") => _live.Enqueue((text, sound));

    /// <param name="here">What the crosshair is on and what E does ("E  Pick up the company notebook"), or empty.</param>
    public void Tick(float delta, float hour, string next, string where, string here = "")
    {
        _hour = hour; _next = next; _where = where;
        if (here != _here)
        {
            _here = here;   // the line under your eye changes as you look round: just that line, not the whole phone
            if (_hereLine is not null && IsInstanceValid(_hereLine)) { _hereLine.Text = here; _hereLine.Visible = here.Length > 0; }
        }
        _sayLeft -= delta;
        if (_sayLeft <= 0)
        {
            _saying = null;
            if (_live.Count > 0) { var (text, sound) = _live.Dequeue(); _saying = text; Telo.Game.Audio.Sfx.Play(sound); }
            _sayLeft = _saying is null ? 0 : Mathf.Clamp(_saying.Length * 0.07f, 4.5f, 9f);
        }
        // a text from someone (the morning's): one blip however many came in while you slept
        var last = Sim.State.Texts.Count > 0 ? Sim.State.Texts[^1] : null;
        if (_textsSeen && last != _lastText && last is { Out: false }) Telo.Game.Audio.Sfx.Play("pip.text");
        _lastText = last; _textsSeen = true;
    }

    public override void Rebuild()
    {
        Clear(Body); Clear(Footer);
        var s = Sim.State; var c = Sim.Content;
        Title.Text = $"PIP  {(int)_hour:00}:{(int)(_hour * 60) % 60 / 10 * 10:00}  {s.Date}";
        Title.AddThemeFontSizeOverride("font_size", 62);
        var step = Onboarding.Current(s, c);
        string counters = $"${s.Cash}"
            + (step >= OnboardingStep.OddJob ? $"   {s.TotalSubscribers} on the network" : "")
            + (step >= OnboardingStep.Install ? $"   {s.PendingInstalls} waiting   {s.Modems} modem{(s.Modems == 1 ? "" : "s")}" : "")
            + (s.Faults.Count > 0 ? $"   {s.Faults.Count} fault{(s.Faults.Count == 1 ? "" : "s")}" : "")
            + (Telo.Sim.Town.SleepRules.Describe(s) is { } tired ? $"   [{tired}]" : "");
        // IW1: what the crosshair is on and what E does first, in the accent colour, so a glance down finds it; then what PIP
        // is saying and what's next; the numbers last (the phone shows what fits, top first)
        _hereLine = Text(Body, _here, 50);
        _hereLine.Visible = _here.Length > 0;
        if (Sheet.Theme is { } theme) _hereLine.AddThemeColorOverride("font_color", TierStyle.Accent(theme));
        // what PIP is saying right now, else today's text
        if (_saying is not null) Text(Body, $"» {_saying}", 46);
        else if (PhoneRules.Recent(s, 1).FirstOrDefault() is { } t) Text(Body, $"{(t.Out ? "you" : t.From)}: {t.Body}", 46);
        if (_next.Length > 0) Text(Body, _next, 50);
        // the job the clock is following (D63): it moves as the steps get done, so there's no rush
        if (s.OnJob is { } onJob)
            Text(Body, $"On the job: {onJob.Title}, {onJob.Done} of {onJob.Total} done, till {Telo.Sim.Plan.PlanRules.Clock(onJob.End)}", 46);
        // working on an install: your time against Nez's by-the-book par
        if (Sim.Installs.Values.FirstOrDefault(j => j.ElapsedMinutes > 0) is { } job)
            Text(Body, $"You {job.ElapsedMinutes / 60}h{job.ElapsedMinutes % 60:00}   Nez's par {Telo.Sim.Nez.NezRules.InstallPar / 60}h{Telo.Sim.Nez.NezRules.InstallPar % 60:00}", 44);
        Text(Body, counters, 50);
        foreach (var a in Telo.Sim.Plan.AppointmentRules.Today(s).Where(a => a.End > s.Minute).Take(2))
            Text(Body, $"Booked {Telo.Sim.Plan.PlanRules.Clock(a.Start)}-{Telo.Sim.Plan.PlanRules.Clock(a.End)} {a.Title}", 40);
        if (Telo.Sim.Plan.PlanRules.Next(s) is { } plan) Text(Body, $"Plan: {Telo.Sim.Plan.PlanRules.Clock(plan.Start)} {plan.Title}", 40);
        if (step >= OnboardingStep.Free)
            Text(Body, $"Booked {BookingRules.Booked(s, c)}   can do {BookingRules.WeeklyCapacity(s)}/wk   {(BookingRules.JobsToday(s) >= BookingRules.PlayerCap ? "done for today" : $"{BookingRules.PlayerCap - BookingRules.JobsToday(s)} jobs left today")}", 40);
        if (step >= OnboardingStep.Free && s.Customers.Any(x => x.Installed))
        {
            int ppm = Telo.Sim.Town.ServiceRules.Ppm(s);
            Text(Body, $"Service {Telo.Sim.Town.ServiceRules.Percent(ppm)}   NezTel {Telo.Sim.Town.ServiceRules.Percent(Telo.Sim.Town.ServiceRules.NezTelPpm)}{(ppm >= 999_000 ? "   (they're switching to you)" : "")}", 40);
        }
        if (Telo.Sim.Plan.PlanRules.Next(s) is null && c.Plot.Count > 0) Text(Body, $"Ch {Plot.Index(s, c) + 1}: {Plot.Current(s, c).Title}", 40);
    }
}
