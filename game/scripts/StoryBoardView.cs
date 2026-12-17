using Godot;
using Telo.Game.Audio;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// PROG1 in-world visual readability & progressive story discovery:
/// - Door-side 'WHAT'S NEXT' Story & Instruction Board (room.story-board) with overhead brass reading lamp,
///   crisp dark-ink step-by-step chapter instructions & sealed mystery envelopes for future chapters
/// - Desk TELO Field Manual (room.field-manual) held in your hands (HeldPaper) that grows page-by-page without spoilers
/// - Laminated Quick-Ref Instruction Plaques (room.guide-plaque) at the Switchboard Frame (Ch 3+) & Van Tailboard (Ch 2+)
/// - Subtle warm pulsing diegetic NextBeacon light illuminating whichever room station needs you right now
/// - Progressive room tool reveal (Ticket Rail, Calendar, Timesheet, Line Plan & Memory Wall appear as chapters advance).
/// 100% grounded in-world under the crosshair — zero floating UI (D51/INWORLD OK).
/// </summary>
public partial class GameRoot
{
    private Node3D? _storyBoardHost;
    private Label3D? _storySheetLabel;
    private Label3D? _storySealedLabel;
    private FieldManualView? _manualView;
    private HeldPaper? _manualPaper;
    private Node3D? _switchPlaque;
    private Node3D? _vanPlaque;
    private OmniLight3D? _nextBeacon;
    private string _storySig = "";
    private int _lastAnnouncedChapter = -1;
    private bool _storyAllowChime;

    private void BuildStoryPass(Node3D room)
    {
        // 1. 'WHAT'S NEXT' Story & Instruction Board on wide-open North-East wall right beside your desk & Line Plan!
        _storyBoardHost = new Node3D
        {
            Name = "StoryBoard",
            Position = new Vector3(2.38f, 1.64f, -RoomBuilder.D / 2 + 0.055f),
            RotationDegrees = Vector3.Zero,
        };
        _storyBoardHost.AddChild(Props.Make("room.story-board"));

        // Warm brass reading lamp built right into the top shade of the Story Board
        _storyBoardHost.AddChild(new OmniLight3D
        {
            Name = "BoardLamp",
            Position = new Vector3(0, 0.50f, 0.24f),
            LightColor = new Color(1.0f, 0.90f, 0.68f),
            LightEnergy = 0.65f,
            OmniRange = 2.2f,
            DistanceFadeEnabled = true,
            DistanceFadeBegin = 10f,
            DistanceFadeLength = 4f,
        });

        // Header enamel plaque text
        _storyBoardHost.AddChild(new Label3D
        {
            Text = "WHAT'S NEXT — THE LINE",
            Position = new Vector3(0, 0.475f, 0.041f),
            FontSize = 36,
            PixelSize = 0.00125f,
            Modulate = new Color(0.96f, 0.94f, 0.84f),
            OutlineSize = 0,
            HorizontalAlignment = HorizontalAlignment.Center,
            DoubleSided = false,
        });

        // Crisp readable dark-ink sheet text printed straight onto the cream paper card
        _storySheetLabel = new Label3D
        {
            Text = "",
            Position = new Vector3(-0.41f, 0.365f, 0.040f),
            FontSize = 24,
            PixelSize = 0.00095f,
            Modulate = new Color(0.10f, 0.12f, 0.22f),
            OutlineSize = 0,
            Width = 860,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            DoubleSided = false,
        };
        _storyBoardHost.AddChild(_storySheetLabel);

        // Teaser strip above the sealed wax envelopes at the bottom
        _storySealedLabel = new Label3D
        {
            Text = "",
            Position = new Vector3(0, -0.315f, 0.043f),
            FontSize = 24,
            PixelSize = 0.00088f,
            Modulate = new Color(0.97f, 0.92f, 0.78f),
            OutlineSize = 0,
            Width = 940,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Center,
            DoubleSided = false,
        };
        _storyBoardHost.AddChild(_storySealedLabel);

        var boardHot = new Interactable
        {
            Name = "StoryBoardHot",
            Position = new Vector3(0, 0, 0.04f),
            CollisionLayer = 2,
            CollisionMask = 0,
            Prompt = () =>
            {
                int idx = StoryGuideRules.ChapterIndex(Sim.State, _content) + 1;
                int tot = StoryGuideRules.ChapterCount(_content);
                int pages = StoryGuideRules.UnlockedManualPages(Sim.State, _content).Count;
                return $"Story & Task Board (Ch {idx}/{tot}) — [E] open Field Manual ({pages}/8 pages)";
            },
            AltPrompt = () => "Show a plain-English hint for this chapter on PIP's phone",
            OnUse = () =>
            {
                if (_manualPaper is not null)
                {
                    _manualView?.Rebuild();
                    Lift(_manualPaper);
                }
            },
            OnAlt = () =>
            {
                var g = StoryGuideRules.CurrentGuide(Sim.State, _content);
                Sfx.Play("ui.click", _storyBoardHost.GlobalPosition);
                _pip.Say($"HINT: {g.Hint}");
            },
        };
        boardHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.02f, 1.14f, 0.14f) } });
        _storyBoardHost.AddChild(boardHot);
        room.AddChild(_storyBoardHost);

        // 2. Desk TELO Field Manual (room.field-manual): flush on timber desk cleanly in front of PIP's Handset
        var manualProp = new Interactable
        {
            Name = "FieldManual",
            Position = new Vector3(1.26f, 0.742f, -RoomBuilder.D / 2 + 0.77f),
            RotationDegrees = new Vector3(0, -6f, 0),
            CollisionLayer = 2,
            CollisionMask = 0,
            Prompt = () =>
            {
                int pages = StoryGuideRules.UnlockedManualPages(Sim.State, _content).Count;
                return $"Pick up TELO Field Manual ({pages}/8 unlocked trade guides)";
            },
            OnUse = () =>
            {
                if (_manualPaper is not null)
                {
                    _manualView?.Rebuild();
                    Lift(_manualPaper);
                }
            },
        };
        manualProp.AddChild(Props.Make("room.field-manual"));
        manualProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.32f, 0.10f, 0.38f) }, Position = new Vector3(0, 0.04f, 0) });
        room.AddChild(manualProp);

        _manualView = new FieldManualView { Sim = Sim };
        var manualScreen = WorldScreen.Create(_manualView, 0.22f, glows: false);
        manualScreen.Position = new Vector3(0.01f, 0.055f, 0);
        manualScreen.RotationDegrees = new Vector3(-90, 0, 0);
        manualProp.AddChild(manualScreen);
        _manualView.Show(InterfaceTier.Paper);
        _manualPaper = Paper(manualProp, manualScreen, "the Field Manual", () => InterfaceTier.Paper, new Color(0.12f, 0.40f, 0.44f), 0.014f, fill: 0.46f);

        // 3. Laminated Switchboard Quick-Ref Plaque (flips visible at Ch 3 right beside THE BOARD rack!)
        _switchPlaque = BuildGuidePlaque(
            "SwitchGuidePlaque",
            "HOW TO WIRE THE FRAME",
            "1. Read job card in top clip\n2. Pick jumper wire [E]\n3. Street pair -> free number\n4. Flip red test switch!\nEve: plug cords on flashing lamps",
            new Vector3(0.44f, 1.48f, -RoomBuilder.D / 2 + 0.055f),
            Vector3.Zero);
        room.AddChild(_switchPlaque);

        // 4. Laminated Van Field Kit Quick-Ref Plaque mounted inside the Van's rear tailboard (Ch 2+)
        _vanPlaque = BuildGuidePlaque(
            "VanGuidePlaque",
            "FIELD KIT (VAN)",
            "[E] Take / stow tool\n[G] Drop held item\n[E] Cab door to drive\nYellow = required step\nPale = trade standard",
            new Vector3(0.68f, 1.28f, 2.04f),
            Vector3.Zero);
        _vanPlaque.Scale = new Vector3(0.85f, 0.85f, 0.85f);
        _van.AddChild(_vanPlaque);

        // 5. Subtle warm pulsing diegetic guidance lamp inside your rented room (highlights what needs you right now)
        _nextBeacon = new OmniLight3D
        {
            Name = "RoomNextBeacon",
            LightColor = new Color(1.0f, 0.78f, 0.36f),
            LightEnergy = 0.55f,
            OmniRange = 1.65f,
            DistanceFadeEnabled = true,
            DistanceFadeBegin = 10f,
            DistanceFadeLength = 4f,
        };
        room.AddChild(_nextBeacon);

        _lastAnnouncedChapter = StoryGuideRules.ChapterIndex(Sim.State, _content);
        SyncStoryPass();
        // Enable discovery chimes only after initial load/bootstrap finishes
        _storyAllowChime = !OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--smoke") || a.StartsWith("--shot") || a.StartsWith("--from="));
    }

    private static Node3D BuildGuidePlaque(string name, string header, string body, Vector3 pos, Vector3 rotDeg)
    {
        var host = new Node3D { Name = name, Position = pos, RotationDegrees = rotDeg };
        host.AddChild(Props.Make("room.guide-plaque"));
        host.AddChild(new Label3D
        {
            Text = header,
            Position = new Vector3(0, 0.112f, 0.020f),
            FontSize = 26,
            PixelSize = 0.00078f,
            Modulate = new Color(0.96f, 0.95f, 0.88f),
            OutlineSize = 0,
            HorizontalAlignment = HorizontalAlignment.Center,
            DoubleSided = false,
        });
        host.AddChild(new Label3D
        {
            Text = body,
            Position = new Vector3(-0.19f, 0.075f, 0.020f),
            FontSize = 22,
            PixelSize = 0.00072f,
            Modulate = new Color(0.10f, 0.12f, 0.22f),
            OutlineSize = 0,
            Width = 520,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            DoubleSided = false,
        });
        return host;
    }

    private void SyncStoryPass()
    {
        if (_storyBoardHost is null) return;
        var s = Sim.State;
        var c = _content;
        int chIdx = StoryGuideRules.ChapterIndex(s, c);
        var next = Guidance.Next(s, c).Text;
        var beacon = StoryGuideRules.RoomBeacon(s, c);
        int manualCount = StoryGuideRules.UnlockedManualPages(s, c).Count;

        string sig = $"{chIdx}|{s.ActIndex}|{next}|{beacon}|{manualCount}|{s.ProjectsDone.Count}";
        if (sig == _storySig) return;
        _storySig = sig;

        // Celebrate chapter discovery in live play when player organically uncovers the next chapter!
        if (_storyAllowChime && chIdx > _lastAnnouncedChapter && c.Plot.Count > chIdx)
        {
            var ch = c.Plot[chIdx];
            var g = StoryGuideRules.CurrentGuide(s, c);
            Sfx.Play("work.done", _player.GlobalPosition, db: -4, pitch: 1.15f);
            _pip.Say($"CHAPTER {chIdx + 1} UNCOVERED — {ch.Title}: {g.Step1}");
        }
        _lastAnnouncedChapter = chIdx;

        // Update crisp readable Story Board text
        if (_storySheetLabel is not null) _storySheetLabel.Text = StoryGuideRules.StoryBoardText(s, c);
        if (_storySealedLabel is not null) _storySealedLabel.Text = StoryGuideRules.SealedNextLine(s, c);
        if (_manualView is not null && _manualView.IsOpen) _manualView.Rebuild();

        // Progressive room tool reveal (skip hiding wall/plan during their dedicated dev shots)
        bool devWallShot = OS.GetCmdlineUserArgs().Any(a => a is "--shots=wall" or "--shots=plan" or "--shots=rooms" or "--shots=hands");
        if (_switchPlaque is not null) _switchPlaque.Visible = StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.SwitchGuidePlaque);
        if (_vanPlaque is not null) _vanPlaque.Visible = StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.VanGuidePlaque);
        if (_rail is not null) _rail.Visible = devWallShot || StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.TicketRail);
        if (_calendar is not null) _calendar.Visible = devWallShot || StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.WallCalendar);
        if (_sheet is not null) _sheet.Visible = devWallShot || StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.Timesheet);
        if (_plan is not null) _plan.Visible = devWallShot || StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.LinePlan);
        if (_wall is not null) _wall.Visible = devWallShot || StoryGuideRules.IsRoomToolVisible(s, c, RoomTool.MemoryWall);

        // Aim the warm diegetic guidance lamp at whichever room station needs attention right now
        if (_nextBeacon is not null)
        {
            _nextBeacon.Visible = beacon != RoomBeaconTarget.None;
            _nextBeacon.Position = beacon switch
            {
                RoomBeaconTarget.AnsweringMachine => new Vector3(0.72f, 1.15f, -RoomBuilder.D / 2 + 0.50f),
                RoomBeaconTarget.DoorAndVan       => new Vector3(RoomBuilder.DoorX, 1.95f, RoomBuilder.D / 2 - 0.35f),
                RoomBeaconTarget.Switchboard      => new Vector3(-1.25f, 1.65f, -RoomBuilder.D / 2 + 0.55f),
                RoomBeaconTarget.Notebook         => new Vector3(1.85f, 1.15f, -RoomBuilder.D / 2 + 0.60f),
                RoomBeaconTarget.Almanac          => new Vector3(1.30f, 1.22f, -RoomBuilder.D / 2 + 0.50f),
                _                                 => new Vector3(2.38f, 1.72f, -RoomBuilder.D / 2 + 0.48f),
            };
        }
    }

    private void TickStoryPass(float dt)
    {
        if (_nextBeacon is null || !_nextBeacon.Visible) return;
        float t = (float)Time.GetTicksMsec() * 0.001f;
        _nextBeacon.LightEnergy = 0.45f + 0.30f * (0.5f + 0.5f * Mathf.Sin(t * 2.8f));
    }

    /// <summary>--shots=story showcase: Day 1 focused room + Story Board close-up + Ch 3 Switchboard Plaque + Act 1 uncovered room.</summary>
    private async Task StoryShots(string path, Camera3D cam)
    {
        cam.Current = true;
        string stem = path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? path[..^4] : path;
        async Task Take(string suffix, Vector3 localAt, Vector3 localLook)
        {
            var at = _town.Hq.GlobalTransform * new Transform3D(Basis.Identity, localAt);
            var look = _town.Hq.ToGlobal(localLook);
            cam.GlobalTransform = at;
            cam.LookAt(look, _town.Hq.GlobalBasis.Y);
            await Frames(3);
            GetViewport().GetTexture().GetImage().SavePng(stem + suffix + ".png");
            GD.Print($"SHOT {stem}{suffix}.png");
        }

        // 1. Day 1 Story & Instruction Board close-up right beside your desk (Ch 1 of 16, wide open & crisp!)
        _storySig = "";
        SyncStoryPass();
        await Take("-story-board-ch1", new Vector3(2.25f, 1.62f, -1.15f), new Vector3(2.38f, 1.62f, -RoomBuilder.D / 2 + 0.05f));

        // 2. Day 1 clean focused Desk + TELO Field Manual + blinking Answering Machine + Story Board
        await Take("-story-desk-day1", new Vector3(1.10f, 1.48f, -0.55f), new Vector3(1.30f, 1.05f, -RoomBuilder.D / 2 + 0.40f));

        // 3. Advance to Ch 3 (Switchboard) -> Switchboard Quick-Ref Plaque flips visible right beside THE BOARD rack!
        Sim.TakeEnquiry();
        if (Sim.State.Customers.Count > 0) Sim.State.Customers[0].SocketFitted = true;
        _storySig = "";
        SyncStoryPass();
        await Take("-story-switch-plaque", new Vector3(0.32f, 1.48f, -1.55f), new Vector3(0.42f, 1.46f, -RoomBuilder.D / 2 + 0.05f));

        // 4. Advance to Act 1 -> Room tools + Memory Wall uncover (with Acts 3-6 sealed in kraft '???' envelopes!)
        Sim.State.ActIndex = 1;
        _storySig = "";
        SyncStoryPass();
        _wall.Sync();
        await Take("-story-wall-act1", new Vector3(-0.53f, 1.62f, 0.35f), new Vector3(-0.53f, 1.56f, RoomBuilder.D / 2 - 0.05f));

        GD.Print("STORY SHOTS OK");
    }
}
