using Godot;
using Telo.Game.World;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// Old towns in the world (DP6): while a town of yours is left on dial-up and NezTel is taking its lines, their leaflet lies on
/// the floor inside your door (piece.neztel-leaflet), and PIP says what it means the first time. The line plan pencils
/// "dial-up: losing lines" beside the town (NetPlan); the upgrade itself is an ordinary project site at the town's exchange.
/// </summary>
public partial class GameRoot
{
    private Node3D? _leaflet;
    private Interactable? _leafletHot;
    private Label3D? _leafletPrint;
    private UI.NezPaperView? _leafletPaperView;
    private WorldScreen? _leafletScreen;
    private HeldPaper? _leafletPaper;

    /// <summary>The leaflet, just inside the room's door: shown while a town is restless and its upgrade isn't under way.</summary>
    private void BuildLeaflet(Node3D room)
    {
        _leaflet = Props.Make("piece.neztel-leaflet", () => new LowPoly()
            .Box(new Vector3(0, 0.002f, 0), new Vector3(0.15f, 0.002f, 0.21f), new Color(0.96f, 0.93f, 0.86f))
            .Box(new Vector3(0, 0.0035f, -0.065f), new Vector3(0.15f, 0.001f, 0.075f), new Color(0.85f, 0.18f, 0.16f))      // the red band
            .Box(new Vector3(0.035f, 0.0035f, 0.045f), new Vector3(0.06f, 0.001f, 0.06f), new Color(0.95f, 0.78f, 0.2f))     // the yellow starburst
            .Instance("Leaflet"));
        _leaflet.Name = "NezTelLeaflet";
        _leaflet.Position = new Vector3(RoomBuilder.DoorX + 0.1f, 0.005f, RoomBuilder.D / 2 - 0.42f);
        _leaflet.Rotation = new Vector3(0, 0.35f + Mathf.Pi, 0);   // reads the right way up as you head out of the door
        _leaflet.Visible = false;
        var print = new Label3D
        {
            Text = "BROADBAND\nIS HERE!", FontSize = 40, PixelSize = 0.0007f, Modulate = Colors.White, OutlineSize = 0,
            Position = new Vector3(0, 0.0045f, -0.065f), RotationDegrees = new Vector3(-90, 0, 0), Shaded = true,
        };
        _leaflet.AddChild(print);
        _leafletPrint = print;
        var hot = new Interactable { Name = "LeafletHot", CollisionLayer = 0, CollisionMask = 0, Position = new Vector3(0, 0.01f, 0) };
        hot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.16f, 0.02f, 0.22f) } });
        hot.Prompt = () => CutLeaflet() is { } cut
            ? $"NezTel leaflet: \"${Telo.Sim.Nez.NezMoves.CutPerLine} off your line rental in {cut.Reward.RegionName}! Twelve weeks only.\""
            : OldTowns.RestlessTowns(Sim.State, _content).FirstOrDefault() is { } t
            ? $"NezTel leaflet: \"Broadband is here! Why wait for {t.Reward.RegionName}'s old exchange?\"" : "";
        hot.CanUse = () => _leafletPaper is not null;
        hot.OnUse = () =>
        {
            if (_leafletPaper is null) return;
            Audio.Sfx.Play("paper.page", _leaflet!.GlobalPosition);
            _leafletPaperView?.Rebuild();
            Lift(_leafletPaper);
        };
        _leafletHot = hot;
        _leaflet.AddChild(hot);
        _leafletPaperView = new UI.NezPaperView
        {
            Sim = Sim, Content = _content, Kind = UI.NezPaperView.PaperKind.Leaflet,
            OnChanged = msg => { _pip.Say(msg); WatchOldTowns(); SyncPaper(); },
        };
        _leafletScreen = Screen(_leaflet, _leafletPaperView, 0.34f, new Vector3(0, 0.02f, 0), new Vector3(-90, 0, 0), glows: false);
        _leafletPaper = Paper(hot, _leafletScreen, "the NezTel leaflet", () => Telo.Sim.Content.InterfaceTier.Paper, new Color(0.96f, 0.93f, 0.86f), 0.010f);
        room.AddChild(_leaflet);
    }

    /// <summary>The town NezTel has cut its price in, while you hold yours (DP4).</summary>
    private Telo.Sim.Content.ProjectDef? CutLeaflet() =>
        Sim.State.Campaign is { CutTown: { } t, Matched: 0 } ? _content.Project(t) : null;

    /// <summary>Twice a second: the leaflet lies there while a town is losing lines with nothing started for it; PIP once.</summary>
    private void WatchOldTowns()
    {
        var s = Sim.State;
        bool losing = OldTowns.RestlessTowns(s, _content).Any(t => OldTowns.UpgradeOf(_content, t) is not { } up
            || !Telo.Sim.Build.ProjectRules.Started(s, up.Id) && !Telo.Sim.Build.ProjectRules.Done(s, up.Id));
        var cut = CutLeaflet();   // DP4: the same leaflet, NezTel's price cut, while you hold your price
        if (_leaflet is not null) _leaflet.Visible = losing || cut is not null;
        if (_leafletHot is not null) _leafletHot.CollisionLayer = (_leaflet?.Visible ?? false) ? 2u : 0u;
        if (_leafletPrint is not null) _leafletPrint.Text = cut is not null ? $"${Telo.Sim.Nez.NezMoves.CutPerLine} OFF\nLINE RENTAL" : "BROADBAND\nIS HERE!";
        if (losing) _pip.Once("oldtown");
    }
}

/// <summary>
/// --shots=oldtowns (DP6, with --from=act4): broadband a month old, so Millbrook and the Farland coast are losing lines. Saves
/// x-oldtown-leaflet (inside your door), x-oldtown-plan (the line plan's pencil), x-oldtown-millbrook and x-oldtown-coast (each
/// upgrade's cabinet beside its exchange). Prints an OLDTOWN line with the "what next" line and what each town has signed.
/// </summary>
public partial class GameRoot
{
    private async Task OldTownShots(Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var s = Sim.State;
        s.ProjectsDone.Add("proj-dslam");
        s.Arrived["prod-broadband"] = s.Day - 40;
        _slowTick = 0; SyncProjects(); WatchOldTowns(); _plan.Sync();
        await Frames(6);
        GD.Print($"OLDTOWN restless={string.Join(",", OldTowns.RestlessTowns(s, _content).Select(t => t.Id))} leaflet={_leaflet?.Visible} next=\"{Guidance.Next(s, _content).Text}\"");
        var room = _town.Hq;
        var mat = room.ToGlobal(new Vector3(RoomBuilder.DoorX + 0.1f, 0, RoomBuilder.D / 2 - 0.42f));
        await shot("-oldtown-leaflet", room.ToGlobal(new Vector3(RoomBuilder.DoorX - 0.4f, 1.5f, RoomBuilder.D / 2 - 1.3f)), mat, null);
        await shot("-oldtown-plan", room.ToGlobal(new Vector3(1.3f, 1.65f, -0.75f)), _plan.ToGlobal(Vector3.Zero), null);
        foreach (var (id, suffix) in new[] { ("proj-up-millbrook", "-oldtown-millbrook"), ("proj-up-farland-coast", "-oldtown-coast") })
        {
            if (!_projects.TryGetValue(id, out var view)) { GD.Print($"OLDTOWN no site view for {id}"); continue; }
            await shot(suffix, view.ToGlobal(new Vector3(-6f, 4f, 9f)), view.ToGlobal(new Vector3(0, 1f, 0)), null);
        }
    }
}
