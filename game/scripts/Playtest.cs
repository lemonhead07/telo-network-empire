using Godot;
using Telo.Game.Player;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Playtest;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// PT2, the playtest notebook (P5): while you play, a page of notes builds up in your TELO folder under playtest/, one folder
/// per session. F8 marks a moment: a picture of the screen plus where you were, what the crosshair was on and what the game
/// wanted. Acts and days are timed in real minutes and slow patches are noted by themselves. Quitting adds a summary.
/// The words come from <see cref="PlaytestNotes"/> (pure, tested); this file only takes the picture and writes the page.
/// On in normal and playtest starts (Esc → Difficulty, Era Jump &amp; God Mode turns it off); never in the demo or in automated
/// checks unless <c>--playtest-notes</c> is given.
/// </summary>
public partial class GameRoot
{
    /// <summary>Where every session's notes folder goes (a check points it elsewhere).</summary>
    public static string PlaytestRoot { get; set; } = "user://playtest";

    private PlaytestNotes? _notes;
    private string _notesDir = "";
    private readonly System.Text.StringBuilder _notesPage = new();
    private double _notesClock;
    private ulong _notesLastMs;
    private float _notesWriteIn;
    private bool _notesDirty, _notesFinished;
    private string _notesNext = "", _notesWhere = "", _notesHere = "";

    /// <summary>This session's notes folder on disk, or null before the notebook opens.</summary>
    public string? PlaytestFolder => _notes is null ? null : ProjectSettings.GlobalizePath(_notesDir);

    /// <summary>Notes are kept for this launch: the player's own game or a playtest starter (--from=), not the demo, not a check.</summary>
    private bool PlaytestWanted()
    {
        var args = OS.GetCmdlineUserArgs();
        if (args.Contains("--playtest-notes")) return true;
        if (!GameSettings.PlaytestNotes || OS.HasFeature("demo") || args.Contains("--demo")) return false;
        return args.All(a => a.StartsWith("--from=") || !DevFlags.Any(a.StartsWith));
    }

    /// <summary>Called each frame with what PIP's phone shows: opens the notebook once the game proper starts, then watches.</summary>
    private void TickPlaytest(string next, string where, string here)
    {
        if (_frontDoor || _notesFinished) return;
        if (_notes is null)
        {
            if (!PlaytestWanted()) { _notesFinished = true; return; }   // asked once a launch
            OpenPlaytestNotes();
        }
        _notesNext = next; _notesWhere = where; _notesHere = here;
        ulong now = Time.GetTicksMsec();
        _notesClock += Math.Min(2.0, (now - _notesLastMs) / 1000.0);   // a pause (the tree stops) is not play time
        _notesLastMs = now;
        if (_notes!.Watch(PlaytestMoment(next, where, here)) is { Length: > 0 } lines) { _notesPage.Append(lines); _notesDirty = true; }
        _notesWriteIn -= 1f / Math.Max(1, (float)Engine.GetFramesPerSecond());
        if (_notesDirty && _notesWriteIn <= 0) WritePlaytestPage();
    }

    private void OpenPlaytestNotes()
    {
        _notesFinished = false;
        _notes = new PlaytestNotes();
        string stamp = Time.GetDatetimeStringFromSystem().Replace(':', '-').Replace('T', '_');
        _notesDir = $"{PlaytestRoot}/{stamp}";
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(_notesDir));
        var s = Sim.State;
        var size = DisplayServer.WindowGetSize();
        string start = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--from=")) is { } from ? $"playtest start {from["--from=".Length..]}" : "own game";
        _notesPage.Clear();
        _notesPage.Append(PlaytestNotes.Header(Time.GetDatetimeStringFromSystem(true).Replace('T', ' '), Version.Length > 0 ? Version : "dev",
            $"{OS.GetName()} {size.X}×{size.Y} {(GameSettings.Fullscreen ? "fullscreen" : "window")}",
            GameSettings.QualityName(GameSettings.Graphics), GameSettings.DayMinutes, DifficultyRules.Name(s.Difficulty), start));
        _notesLastMs = Time.GetTicksMsec();
        _notesDirty = true;
        _pip.Say("Playtest notes are on. Press F8 whenever something feels off, and I'll mark the moment with a picture.");
    }

    private PlaytestNotes.Moment PlaytestMoment(string next, string where, string here)
    {
        var s = Sim.State;
        SphereBody who = _van.Driven ? _van : RidingBike ? _bike! : _player;
        string place = Fingerposts.SiteAt(_planet, who.GlobalPosition) is { } site ? Fingerposts.Said(site) : "the open road";
        var p = who.GlobalPosition;
        return new PlaytestNotes.Moment(_notesClock, s.ActIndex, _content.ActAt(s.ActIndex).Name, s.Day, s.Date.ToString(), Clock.Text(s),
            s.Cash, s.TotalSubscribers, $"{place} ({where.Replace("  ", " ")}; at {p.X:0}, {p.Y:0}, {p.Z:0})", here, next.TrimStart('▶', ' '),
            Engine.GetFramesPerSecond());
    }

    /// <summary>F8: a picture and a numbered mark on the page. PIP says which number, so it can be talked about later.</summary>
    public void MarkPlaytest()
    {
        if (_notes is null)
        {
            _pip.Say(GameSettings.PlaytestNotes ? "Playtest notes start once you're in the game." : "Playtest notes are off. Esc, then Difficulty, Era Jump & God Mode, turns them on.");
            return;
        }
        string picture = $"mark-{_notes.Marks + 1:00}.jpg";
        var image = GetViewport().GetTexture()?.GetImage();   // none when headless (the smoke check)
        if (image is not null && !image.IsEmpty())
        {
            if (image.GetWidth() > 1280) image.Resize(1280, image.GetHeight() * 1280 / image.GetWidth(), Image.Interpolation.Bilinear);
            image.SaveJpg(ProjectSettings.GlobalizePath($"{_notesDir}/{picture}"), 0.82f);
        }
        else picture = "no-picture-headless.jpg";
        _notesPage.Append(_notes.Mark(PlaytestMoment(_notesNext, _notesWhere, _notesHere), picture));
        WritePlaytestPage();
        _pip.Say($"Marked {_notes.Marks} in your playtest notes. Later, tell Claude what felt off, like \"mark {_notes.Marks}: ...\".", "pip.beep");
    }

    private void WritePlaytestPage()
    {
        _notesDirty = false;
        _notesWriteIn = 5f;   // a few seconds between writes: the page is small, but the disk needn't be touched every frame
        using var f = Godot.FileAccess.Open($"{_notesDir}/notes.md", Godot.FileAccess.ModeFlags.Write);
        f?.StoreString(_notesPage.ToString());
    }

    /// <summary>On quitting (to the title, the desktop or by closing the window): the summary goes on the end, once.</summary>
    private void FinishPlaytest()
    {
        if (_notes is null || _notesFinished) return;
        _notesFinished = true;
        _notesPage.Append(_notes.Summary(_notesClock));
        WritePlaytestPage();
    }

    /// <summary>The playtest notes rows on the Difficulty, Era Jump &amp; God Mode page.</summary>
    private IEnumerable<MenuView.Item> PlaytestNoteItems()
    {
        yield return new MenuView.Item($"Playtest notes: {(GameSettings.PlaytestNotes ? "ON  (F8 marks a moment)" : "OFF")}", () =>
        {
            GameSettings.PlaytestNotes = !GameSettings.PlaytestNotes;
            GameSettings.Save();
            _pause.Say(GameSettings.PlaytestNotes
                ? "Playtest notes ON from your next start. F8 marks a moment with a picture."
                : _notes is null ? "Playtest notes OFF." : "Playtest notes OFF from your next start (this session's page carries on).");
        });
        if (PlaytestFolder is { } folder)
            yield return new MenuView.Item("Open this session's playtest notes folder", () => OS.ShellOpen(folder));
    }
}
