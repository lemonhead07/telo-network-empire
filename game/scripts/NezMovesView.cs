using Godot;
using Telo.Game.World;
using Telo.Sim.Core;
using Telo.Sim.Nez;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// NezTel's moves in the world (DP4): the council's notice on the wall outside your door (`piece.council-notice`) from the day
/// it goes up to the vote, and while the fee stands; NezTel's van parked on the street its loyalty man is working; PIP's line
/// the first time each move comes. The price cut is the leaflet inside your door (OldTownsView) and a choice in the company
/// notebook. The rules are `Nez/NezMoves.cs`.
/// </summary>
public partial class GameRoot
{
    private Node3D? _councilNotice;
    private Interactable? _councilHot;
    private Label3D? _councilText;
    private UI.NezPaperView? _councilPaperView;
    private WorldScreen? _councilScreen;
    private HeldPaper? _councilPaper;
    private Transform3D? _vanHome;
    private string? _vanOn;

    private const float NoticeX = 0.85f;
    private bool _noticePinned;

    /// <summary>The notice: an A4 sheet pinned to the outside of the front wall beside your door, at eye height.</summary>
    private void BuildCouncilNotice(Node3D room)
    {
        _councilNotice = Props.Make("piece.council-notice", () => new LowPoly()
            .Box(new Vector3(0, 0, 0), new Vector3(0.21f, 0.297f, 0.003f), new Color(0.97f, 0.96f, 0.9f))
            .Box(new Vector3(0, 0.118f, 0.002f), new Vector3(0.19f, 0.03f, 0.001f), new Color(0.15f, 0.3f, 0.2f))   // the council's green heading
            .Box(new Vector3(0, 0.15f, 0.004f), new Vector3(0.012f, 0.012f, 0.006f), new Color(0.8f, 0.15f, 0.15f))  // the drawing pin
            .Instance("Notice"));
        _councilNotice.Name = "CouncilNotice";
        _councilNotice.Position = new Vector3(RoomBuilder.DoorX + NoticeX, 1.5f, RoomBuilder.D / 2 + 0.06f);   // moved onto the wall's face on first sight (PinNotice)
        _councilNotice.Visible = false;
        _councilNotice.AddChild(new Label3D
        {
            Text = "PUBLIC NOTICE", FontSize = 22, PixelSize = 0.0009f, Modulate = Colors.White, OutlineSize = 0, Shaded = true,
            Position = new Vector3(0, 0.118f, 0.0035f),
        });
        _councilText = new Label3D
        {
            Text = "", FontSize = 17, PixelSize = 0.0009f, Modulate = new Color(0.12f, 0.12f, 0.12f), OutlineSize = 0, Shaded = true,
            Position = new Vector3(0, 0.09f, 0.0025f), Width = 200, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            VerticalAlignment = VerticalAlignment.Top,
        };
        _councilNotice.AddChild(_councilText);
        var hot = new Interactable { Name = "NoticeHot", CollisionLayer = 0, CollisionMask = 0 };
        hot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.22f, 0.3f, 0.02f) } });
        hot.Prompt = () =>
        {
            var (against, seats) = NezMoves.Vote(Sim.State, _content);
            return Sim.State.Campaign.PoleFee
                ? $"Council notice: the pole fee stands, ${NezMoves.PoleFeePerMonth} a month. It comes up again each month: {against} of {seats} councillors would vote it down today."
                : $"Council notice: a pole fee of ${NezMoves.PoleFeePerMonth} a month, the vote on {Sim.State.DateOf(Sim.State.Campaign.PoleVote)}. {against} of {seats} councillors would vote it down today.";
        };
        hot.CanUse = () => _councilPaper is not null;
        hot.OnUse = () =>
        {
            if (_councilPaper is null) return;
            Audio.Sfx.Play("paper.slip", _councilNotice!.GlobalPosition);
            _councilPaperView?.Rebuild();
            Lift(_councilPaper);
        };
        _councilHot = hot;
        _councilNotice.AddChild(hot);
        _councilPaperView = new UI.NezPaperView { Sim = Sim, Content = _content, Kind = UI.NezPaperView.PaperKind.Council };
        _councilScreen = Screen(_councilNotice, _councilPaperView, 0.34f, new Vector3(0, 0, 0.02f), Vector3.Zero, glows: false);
        _councilPaper = Paper(hot, _councilScreen, "the council notice", () => Telo.Sim.Content.InterfaceTier.Paper, new Color(0.97f, 0.96f, 0.9f), 0.012f);
        room.AddChild(_councilNotice);
    }

    /// <summary>
    /// The front wall's outer face is wherever the building's model puts it (the shop front is thicker than the room's own
    /// wall): a ray from the street finds it, and the notice goes a few millimetres proud of it.
    /// </summary>
    private void PinNotice()
    {
        var room = _town.Hq;
        var from = room.ToGlobal(new Vector3(RoomBuilder.DoorX + NoticeX, 1.5f, RoomBuilder.D / 2 + 2f));
        var to = room.ToGlobal(new Vector3(RoomBuilder.DoorX + NoticeX, 1.5f, RoomBuilder.D / 2 - 0.3f));
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to));
        if (hit.Count == 0) return;
        float z = room.ToLocal((Vector3)hit["position"]).Z;
        _councilNotice!.Position = new Vector3(RoomBuilder.DoorX + NoticeX, 1.5f, z + 0.006f);
        _noticePinned = true;
    }

    /// <summary>Twice a second: the notice up while a vote is coming or the fee stands, the van on its street, PIP once per move.</summary>
    private void WatchNezMoves()
    {
        var s = Sim.State; var n = s.Campaign;
        bool voteComing = n.PoleVote > 0 && s.Day < n.PoleVote;
        if (_councilNotice is not null)
        {
            if (!_noticePinned) PinNotice();
            _councilNotice.Visible = voteComing || n.PoleFee;
            if (_councilHot is not null) _councilHot.CollisionLayer = _councilNotice.Visible ? 2u : 0u;
            if (_councilText is not null)
                _councilText.Text = n.PoleFee
                    ? $"A fee of ${NezMoves.PoleFeePerMonth} a month on private telephone poles.\n\nAPPROVED.\nTo be reviewed monthly."
                    : $"Proposed: a fee of ${NezMoves.PoleFeePerMonth} a month on private telephone poles.\n\nThe council will vote on {Sim.State.DateOf(n.PoleVote)}.";
        }
        if (voteComing) _pip.Once("polefee");
        if (n.CutTown is not null && n.Matched == 0) _pip.Once("pricecut");

        // the van: parked on the driveway of the middle house of the street it's working, else back at the end of your street
        if (_nezVan is null) return;
        _vanHome ??= _nezVan.Transform;
        var street = NezMoves.VanStreet(s, _content);
        if (street?.Id == _vanOn) return;
        _vanOn = street?.Id;
        var homes = street is null ? new() : _town.Lots.Where(l => street.Lots.Contains(l.Lot.Id) && l.Park is not null).ToList();
        if (homes.Count > 0)
        {
            var lot = homes[homes.Count / 2];
            _nezVan.GlobalTransform = new Transform3D(lot.Body.GlobalBasis, lot.Park!.Value);
            _pip.Once("loyalty");
        }
        else _nezVan.Transform = _vanHome.Value;
    }
}

/// <summary>
/// --shots=nez (DP4, with --from=act5): all three moves at once. Saves x-nez-notice (the council notice by your door, from the
/// ramp), x-nez-leaflet (the price-cut leaflet inside the door) and x-nez-van (NezTel's van on the street it's working). Prints
/// a NEZ line with the vote as it stands and the notebook's line.
/// </summary>
public partial class GameRoot
{
    private async Task NezShots(Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var s = Sim.State; var n = s.Campaign;
        n.PoleVote = s.Day + 12;
        var town = OldTowns.Towns(s, _content).OrderByDescending(t => s.RegionSigned.GetValueOrDefault(t.Id)).FirstOrDefault();
        n.CutTown = town?.Id; n.CutUntil = s.Day + NezMoves.CutDays; n.Matched = 0;
        var street = _content.Cables.OrderByDescending(k => s.Customers.Count(x => x.Live && x.LotId is { } l && k.Lots.Contains(l))).First();
        n.LoyalCable = street.Id; n.LoyalUntil = s.Day + NezMoves.LoyalDays;
        SyncNez(); WatchOldTowns(); WatchNezMoves();
        await Frames(6);
        var (against, seats) = NezMoves.Vote(s, _content);
        GD.Print($"NEZ vote {against}/{seats} cut={n.CutTown} street={street.Name} van={_nezVan?.GlobalPosition} notebook=\"{NezMoves.Notebook(s, _content)}\"");
        var room = _town.Hq;
        await Frames(2); WatchNezMoves();
        var notice = _councilNotice!.GlobalPosition;
        GD.Print($"NEZ notice pinned={_noticePinned} at z={_councilNotice.Position.Z:0.000}");
        await shot("-nez-notice", room.ToGlobal(new Vector3(RoomBuilder.DoorX + 0.3f, 1.6f, RoomBuilder.D / 2 + 1.6f)), notice, null);
        var mat = room.ToGlobal(new Vector3(RoomBuilder.DoorX + 0.1f, 0, RoomBuilder.D / 2 - 0.42f));
        await shot("-nez-leaflet", room.ToGlobal(new Vector3(RoomBuilder.DoorX + 0.1f, 1.0f, RoomBuilder.D / 2 - 1.1f)), mat, null);
        if (_nezVan is not null)
        {
            var van = _nezVan.GlobalPosition; var up = van.Normalized();
            var side = _nezVan.GlobalBasis.X.Normalized();
            await shot("-nez-van", van + side * 9f + up * 3.5f + _nezVan.GlobalBasis.Z * 5f, van + up * 1f, null);
        }
    }
}
