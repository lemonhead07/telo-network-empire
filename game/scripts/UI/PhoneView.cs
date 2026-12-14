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
    public void Say(string text, string sound = "pip.text")
    {
        // A long saying comes in parts, a sentence or two each, one sound for the lot: one block of eight rows pushed the
        // counters off the phone (the junction box tip). Each part stays up for its own reading time.
        foreach (var part in Parts(text)) { _live.Enqueue((part, sound)); sound = ""; }
    }

    internal const int PartMax = 150;

    /// <summary>The saying cut at sentence ends into parts of at most <see cref="PartMax"/> characters (a sentence longer than
    /// that stays whole).</summary>
    internal static List<string> Parts(string text)
    {
        var parts = new List<string>();
        if (text.Length <= PartMax) { parts.Add(text); return parts; }
        var cur = new System.Text.StringBuilder();
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            bool end = (text[i] is '.' or '!' or '?') && (i + 1 == text.Length || text[i + 1] == ' ');
            if (!end && i + 1 < text.Length) continue;
            var sentence = text[start..(i + 1)].Trim();
            start = i + 1;
            if (sentence.Length == 0) continue;
            if (cur.Length > 0 && cur.Length + 1 + sentence.Length > PartMax) { parts.Add(cur.ToString()); cur.Clear(); }
            if (cur.Length > 0) cur.Append(' ');
            cur.Append(sentence);
        }
        if (cur.Length > 0) parts.Add(cur.ToString());
        return parts;
    }

    /// <param name="here">What the crosshair is on and what E does ("E  Pick up the company notebook"), or empty.</param>
    public void Tick(float delta, float hour, string next, string where, string here = "")
    {
        _hour = hour; _next = next; _where = where;
        if (here != _here)
        {
            _here = here;   // the line under your eye changes as you look round: just that line, not the whole phone
            if (_hereLine is not null && IsInstanceValid(_hereLine)) { _hereLine.Text = here; _hereLine.Visible = here.Length > 0; World.WorldScreen.Of(this)?.MarkDirty(); }
        }
        _sayLeft -= delta;
        if (_sayLeft <= 0)
        {
            _saying = null;
            if (_live.Count > 0) { var (text, sound) = _live.Dequeue(); _saying = text; if (sound.Length > 0) Telo.Game.Audio.Sfx.Play(sound); }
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
            + (step >= OnboardingStep.Free && BookingRules.JobsToday(s) >= BookingRules.PlayerCap ? "   done for today" : "")
            + (Telo.Sim.Town.SleepRules.Describe(s) is { } tired ? $"   [{tired}]" : "");
        // A glance down, not a page (the phone pass, from IW1's IDEAS line): what the crosshair is on and what E does first, in
        // the accent colour; what PIP is saying; what's next; the job the clock follows; the numbers; then ONE more line, the
        // most pressing of the next appointment, the service figure and the chapter. Up to eleven lines overflowed the phone
        // (it scrolled, the last lines at small type); bookings and capacity are on the ads board by the door. Bigger type
        // was tried: the screen is a fixed size, so it only overflowed again.
        _hereLine = Text(Body, _here, 50);
        _hereLine.Visible = _here.Length > 0;
        if (Sheet.Theme is { } theme) _hereLine.AddThemeColorOverride("font_color", TierStyle.Accent(theme));
        // what PIP is saying right now, else today's text
        if (_saying is not null) Text(Body, $"» {_saying}", 46);
        else if (PhoneRules.Recent(s, 1).FirstOrDefault() is { } t) Text(Body, $"{(t.Out ? "you" : t.From)}: {t.Body}", 46);
        if (_next.Length > 0) Text(Body, _next, 50);
        // the job the clock is following (D63): it moves as the steps get done, so there's no rush; on an install, Nez's par beside it
        if (s.OnJob is { } onJob)
        {
            string par = Sim.Installs.Values.FirstOrDefault(j => j.ElapsedMinutes > 0) is { } job
                ? $"   (you {job.ElapsedMinutes / 60}h{job.ElapsedMinutes % 60:00}, Nez's par {Telo.Sim.Nez.NezRules.InstallPar / 60}h{Telo.Sim.Nez.NezRules.InstallPar % 60:00})" : "";
            Text(Body, $"On the job: {onJob.Title}, {onJob.Done} of {onJob.Total} done, till {Telo.Sim.Plan.PlanRules.Clock(onJob.End)}{par}", 46);
        }
        Text(Body, counters, 50);
        // The extra line only while PIP is quiet: a saying wraps to three or four rows and pushed it off the screen.
        if (_saying is null && OneMore(s, step) is { } more) Text(Body, more, 44);
    }

    /// <summary>The phone's last line: the next appointment or planned job, else how your service compares, else the chapter.</summary>
    private string? OneMore(GameState s, OnboardingStep step)
    {
        if (Telo.Sim.Plan.AppointmentRules.Today(s).FirstOrDefault(a => a.End > s.Minute) is { } a)
            return $"Booked {Telo.Sim.Plan.PlanRules.Clock(a.Start)}-{Telo.Sim.Plan.PlanRules.Clock(a.End)} {a.Title}";
        if (Telo.Sim.Plan.PlanRules.Next(s) is { } plan) return $"Plan: {Telo.Sim.Plan.PlanRules.Clock(plan.Start)} {plan.Title}";
        if (step >= OnboardingStep.Free && s.Customers.Any(x => x.Installed))
        {
            int ppm = Telo.Sim.Town.ServiceRules.Ppm(s);
            return $"Service {Telo.Sim.Town.ServiceRules.Percent(ppm)}   NezTel {Telo.Sim.Town.ServiceRules.Percent(Telo.Sim.Town.ServiceRules.NezTelPpm)}{(ppm >= 999_000 ? "   (they're switching to you)" : "")}";
        }
        return Sim.Content.Plot.Count > 0 ? $"Ch {Plot.Index(s, Sim.Content) + 1}: {Plot.Current(s, Sim.Content).Title}" : null;
    }
}
