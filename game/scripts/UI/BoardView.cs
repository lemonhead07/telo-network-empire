using Godot;
using Telo.Sim.Net;
using Telo.Sim.World;

namespace Telo.Game.UI;

/// <summary>
/// The sysop's console: the first screen in the game that is a screen in the story too. Rules are in the sim's BoardService.
/// It is read from standing (IW1): forty columns of big letters, as a 1983 terminal had. You work it where it stands: type a
/// line's number, or look at the line (the blinking block is your pointer) and click. Walk away and it logs you off.
/// </summary>
public partial class BoardView : ModalView
{
    public Simulation Sim { get; set; } = null!;
    /// <summary>Work at the terminal takes in-game time.</summary>
    public Action<float> SpendMinutes { get; set; } = _ => { };

    /// <summary>Letters big enough to read from standing at the table: forty columns across the screen.</summary>
    public const int Letters = 48, Columns = 40;
    private enum Page { Main, Callers, Files, OneFile, LinePlan, MemoryWall, FrameCards }
    private Page _page = Page.Main;
    private string? _fileId;
    private string _status = "";
    private readonly Dictionary<int, Action> _keys = new();

    public override void Rebuild()
    {
        Clear(Body); Clear(Footer); ClearChoices(); _keys.Clear();
        var s = Sim.State;
        if (!IsOpen) { _page = Page.Main; _status = ""; }
        Body.AddThemeConstantOverride("separation", 0);
        Title.Text = Fit($"TELO BOARD{Pad(s.Date.ToString().ToUpperInvariant(), 30)}");
        Title.AddThemeFontSizeOverride("font_size", Letters);

        void Line(string text) => Text(Body, Fit(text), Letters);
        void Key(string text, Action act, int key = -1)
        {
            Choice(Body, Fit(text, 37), () => Do(act), size: Letters, key: key);
            _keys[key >= 0 ? key : _keys.Count(k => k.Key > 0) + 1] = act;
        }

        switch (_page)
        {
            case Page.Main:
                var ex = BoardRules.Home(s);
                int waiting = BoardService.Waiting(s).Count, fresh = BoardService.NewFiles(s).Count;
                Line($"{s.Customers.Count(c => c.Live && c.Installed && c.HasAccount)} CALLERS   {ex.LinesIn} LINES IN");
                Line(s.LastEvening is { } eve ? $"LAST NIGHT {eve.Attempts} CALLS, {eve.Engaged} ENGAGED" : "NO CALLS YET");
                Line($"FILES {BoardService.Shelf(s).Count} ON SHELF  APPEAL {BoardService.Appeal(s)}/{BoardService.AppealCap}");
                if (BoardService.MailOpen(s))
                    Line($"MAIL {(BoardService.MailRunToday(s) ? "SWAPPED" : "NOT RUN")}  BILL ${s.MailBillCents / 100.0:0.00}");
                if (s.BoardWarned) Line("** SOLICITOR'S LETTER ON FILE **");
                if (BoardService.Delegated(Sim.State, Sim.Content)) Line("TOBI IS LOGGED IN AND LOOKING AFTER IT");
                Line("");
                Key($"LET CALLERS IN ({waiting} WAITING)", () => { if (waiting > 0) _page = Page.Callers; else _status = "nobody is waiting."; });
                Key($"FILE AREA ({fresh} NEW)", () => { if (fresh > 0) _page = Page.Files; else _status = "nothing new on the shelf."; });
                if (BoardService.MailOpen(s))
                    Key($"RUN TONIGHT'S MAIL (~{BoardService.MailMinutes(s)} MIN)", () =>
                    {
                        int min = BoardService.RunMail(s);
                        if (min == 0) { _status = "tonight's mail has already gone."; return; }
                        SpendMinutes(BoardService.MailSetupMinutes + min);
                        _status = $"dialling... {min} min... swapped. ${min * BoardService.CentsPerMinute / 100.0:0.00} on the bill.";
                    });
                // WALL2 + SB5: green-text terminal views once Act 2+ digital era arrives
                if (s.ActIndex >= 2)
                {
                    Key("LINE PLAN (NETWORK MAP)", () => _page = Page.LinePlan);
                    Key("MEMORY WALL (ERA ROADMAP)", () => _page = Page.MemoryWall);
                    Key(s.ActIndex >= 3 ? "DIGITAL SWITCH PANEL" : "FRAME CARDS (SB5)", () => _page = Page.FrameCards);
                }
                break;

            case Page.LinePlan:
                foreach (var ln in TopologyRules.NetPlanTerminalLines(s, Sim.Content).Take(9)) Line(ln);
                Key("BACK", Back, key: 0);
                break;

            case Page.MemoryWall:
                foreach (var ln in TopologyRules.MemoryWallTerminalLines(s, Sim.Content).Take(9)) Line(ln);
                Key("BACK", Back, key: 0);
                break;

            case Page.FrameCards:
                foreach (var ln in SwitchRules.FrameTerminalLines(s, Sim.Content).Take(7)) Line(ln);
                if (s.Switch.DeadJumpers?.Count > 0)
                    Key($"RECOVER DEAD JUMPER (+${SwitchRules.ScrapCopperValue})", () =>
                    {
                        var dead = s.Switch.DeadJumpers[0];
                        if (SwitchRules.RecoverDeadJumper(s, dead.Id))
                            _status = $"pulled dead #{SwitchRules.NumberName(dead.Port)}. +${SwitchRules.ScrapCopperValue} scrap.";
                    });
                if (s.Switch.MouseNest)
                    Key("CLEAR MOUSE NEST", () =>
                    {
                        if (SwitchRules.ClearMouseNest(s)) _status = "trough cleared. no more chewing.";
                    });
                if (s.Switch.BlownLampPort >= 0)
                    Key($"REPLACE LAMP NO. {SwitchRules.NumberName(s.Switch.BlownLampPort)}", () =>
                    {
                        int p = s.Switch.BlownLampPort;
                        if (SwitchRules.ReplaceLamp(s, p)) _status = $"new bulb on No. {SwitchRules.NumberName(p)}.";
                    });
                Key("BACK", Back, key: 0);
                break;

            case Page.Callers:
                Line("WAITING TO BE LET IN");
                foreach (var cust in BoardService.Waiting(s).Take(7))
                    Key(cust.Name, () => { if (BoardService.LetIn(s, cust.Id)) { SpendMinutes(BoardService.LetInMinutes); _status = $"{cust.Name} has an account."; } if (BoardService.Waiting(s).Count == 0) _page = Page.Main; });
                Key("BACK", Back, key: 0);
                break;

            case Page.Files:
                Line("NEW UPLOADS");
                foreach (var f in BoardService.NewFiles(s).Take(7)) Key(f.Title, () => { _fileId = f.Id; _page = Page.OneFile; });
                Key("BACK", Back, key: 0);
                break;

            case Page.OneFile:
                var file = s.BoardFiles.FirstOrDefault(f => f.Id == _fileId);
                if (file is null) { _page = Page.Files; Rebuild(); return; }
                Text(Body, file.Title, Letters);
                Text(Body, file.Kind switch
                {
                    FileKind.Useful => "Somebody made this. It is what it says.",
                    FileKind.Fun => "Harmless. The most downloaded thing on the Board by Friday.",
                    _ => "Everyone will want it. It isn't, strictly, anyone's to give.",
                }, Letters - 6);
                void Decide(FileStatus st, string said)
                {
                    if (BoardService.Decide(s, file.Id, st)) { SpendMinutes(BoardService.FileMinutes); _status = said; }
                    _page = BoardService.NewFiles(s).Count > 0 ? Page.Files : Page.Main;
                }
                Key("ON THE SHELF", () => Decide(FileStatus.Kept, "on the shelf."));
                Key("UNDER THE COUNTER", () => Decide(FileStatus.Hidden, "under the counter, regulars only."));
                Key("BIN IT", () => Decide(FileStatus.Binned, "gone."));
                Key("BACK", Back, key: 0);
                break;
        }
        if (_status.Length > 0) Text(Body, "> " + _status, Letters - 6);
        else if (IsOpen) Text(Body, "> _", Letters);
    }

    private void Back() => _page = _page == Page.OneFile ? Page.Files : Page.Main;

    /// <summary>A line's action, from its key or a click: the status line is for what this one did.</summary>
    private void Do(Action act) { _status = ""; act(); }

    /// <summary>A number key while the terminal is under your crosshair: every key you type clacks.</summary>
    public override bool OnKey(InputEventKey key)
    {
        int n = Digit(key);
        if (n < 0) return false;
        Telo.Game.Audio.Sfx.Play("ui.key");
        if (!_keys.ContainsKey(n)) { Telo.Game.Audio.Sfx.PlayAfter(0.08, "ui.error"); return true; }   // nothing on that number
        Press(n);
        return true;
    }

    /// <summary>Press line <paramref name="n"/> now (0 is back), as its key does. Automated checks call this too.</summary>
    public void Press(int n)
    {
        if (_keys.TryGetValue(n, out var act)) Do(act);
        Rebuild();
    }

    /// <summary>Cut to the screen's width (a terminal doesn't wrap a line it can't fit: it just ends).</summary>
    private static string Fit(string text, int cols = Columns) => text.Length <= cols ? text : text[..(cols - 1)] + "~";
    private static string Pad(string text, int width) => text.Length >= width ? " " + text : new string(' ', width - text.Length) + text;
}
