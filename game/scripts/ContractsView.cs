using Godot;
using Telo.Game.Audio;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Planet;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// CONTRACTS in-world integration (DEPTH.md §5 Option A, D51/D80):
/// - Wall-mounted Brass Commercial Tenders Clipboard (room.tender-clip) on your west wall beside the Switchboard (unlocks Act 1+)
///   with live dark-ink tender summary, [E] HeldPaper Tender Folder ([1]/[2] to sign) and [R] quick-sign
/// - Real Commercial Leased-Line NTU cabinets (prop.contract-box) spawned at target settlements for every active/commissioned contract,
///   with blinking amber SYNC LED until you drive/sail there and hold [E] to commission (flips solid green + lump sum + monthly SLA!).
/// 100% grounded in-world under the crosshair — zero floating UI (INWORLD OK).
/// </summary>
public partial class GameRoot
{
    private Node3D? _tenderClipHost;
    private Label3D? _tenderSummaryLabel;
    private TenderView? _tenderView;
    private WorldScreen? _tenderScreen;
    private HeldPaper? _tenderPaper;
    private Interactable? _tenderHot;

    private readonly Dictionary<string, NtuView> _contractNtus = new(StringComparer.Ordinal);
    private string _contractsSig = "";

    private sealed class NtuView
    {
        public Node3D Host = null!;
        public Interactable Hot = null!;
        public MeshInstance3D SyncLed = null!;
        public OmniLight3D Light = null!;
        public Label3D Badge = null!;
    }

    private static readonly Dictionary<string, (string SiteId, float East, float South, float Yaw)> ContractSpots = new(StringComparer.Ordinal)
    {
        ["con-bakery-order"]        = ("town-start",  -16.5f,  12.1f,   0f),
        ["con-townhall-telex"]      = ("town-start",  -93.5f, -52.5f,   0f),
        ["con-library-index"]       = ("town-start",  -92.0f, -21.0f, 180f),
        ["con-bank-clearing"]       = ("eastgate",     12.5f,  12.1f,   0f),
        ["con-coldstore-telemetry"] = ("eastgate",    -14.5f,  12.1f,   0f),
        ["con-harbour-manifest"]    = ("wrenfold",     16.0f,  12.1f,   0f),
        ["con-millbrook-college"]   = ("millbrook",    11.5f,  12.1f,   0f),
        ["con-farland-customs"]     = ("farland",       8.5f,  12.1f,   0f),
        ["con-coastal-weather"]     = ("highmoor",      9.0f,  12.1f,   0f),
        ["con-regional-clearing"]   = ("town-start", -108.5f, -52.5f,   0f),
    };

    private void BuildContracts(Node3D room)
    {
        // 1. Wall-mounted Brass Commercial Tenders Clipboard on the wide-open north-west wall beside Switchboard & Ticket Rail
        _tenderClipHost = new Node3D
        {
            Name = "CommercialTendersClipboard",
            Position = new Vector3(-RoomBuilder.W / 2 + 0.055f, 1.50f, -2.08f),
            RotationDegrees = new Vector3(0, 90f, 0),
            Visible = false,
        };
        _tenderClipHost.AddChild(Props.Make("room.tender-clip"));

        _tenderClipHost.AddChild(new Label3D
        {
            Text = "COMMERCIAL TENDERS",
            Position = new Vector3(0, 0.205f, 0.041f),
            FontSize = 26,
            PixelSize = 0.00086f,
            Modulate = new Color(0.96f, 0.94f, 0.84f),
            OutlineSize = 0,
            HorizontalAlignment = HorizontalAlignment.Center,
            DoubleSided = false,
        });

        _tenderSummaryLabel = new Label3D
        {
            Text = "",
            Position = new Vector3(-0.185f, 0.145f, 0.040f),
            FontSize = 24,
            PixelSize = 0.00086f,
            Modulate = new Color(0.10f, 0.13f, 0.24f),
            OutlineSize = 0,
            Width = 435,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            DoubleSided = false,
        };
        _tenderClipHost.AddChild(_tenderSummaryLabel);

        _tenderHot = new Interactable
        {
            Name = "TenderClipboardHot",
            Position = new Vector3(0, 0, 0.03f),
            CollisionLayer = 0,
            CollisionMask = 0,
            Prompt = () =>
            {
                var open = ContractRules.OpenTenders(Sim.State);
                int active = Sim.State.Contracts?.Active.Count ?? 0;
                return open.Count > 0
                    ? $"Pick up Commercial Tenders ({open.Count} open bid{(open.Count == 1 ? "" : "s")}, {active} active)"
                    : $"Pick up Commercial Tenders ({Sim.State.Contracts?.Completed.Count ?? 0}/{ContractRules.Catalog.Count} live SLAs)";
            },
            AltPrompt = () =>
            {
                var open = ContractRules.OpenTenders(Sim.State);
                return open.Count > 0 ? $"Quick-sign {open[0].Client} (${open[0].LumpSum} + ${open[0].MonthlySla}/mo)" : null;
            },
            CanUse = () => _tenderClipHost.Visible,
            OnUse = () =>
            {
                if (_tenderPaper is not null)
                {
                    _tenderView?.Rebuild();
                    Lift(_tenderPaper);
                }
            },
            OnAlt = () =>
            {
                var open = ContractRules.OpenTenders(Sim.State);
                if (open.Count == 0) return;
                var (ok, msg) = ContractRules.Accept(Sim.State, open[0].Id);
                Sfx.Play(ok ? "paper.slip" : "ui.click", _tenderClipHost.GlobalPosition);
                _pip.Say(msg);
                SyncContracts();
                SyncEventDelivery();
            },
        };
        _tenderHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.54f, 0.70f, 0.12f) } });
        _tenderClipHost.AddChild(_tenderHot);
        room.AddChild(_tenderClipHost);

        _tenderView = new TenderView
        {
            Sim = Sim,
            OnChanged = msg => { _pip.Say(msg); SyncContracts(); SyncEventDelivery(); },
        };
        _tenderScreen = WorldScreen.Create(_tenderView, 0.24f, glows: false);
        _tenderScreen.Position = new Vector3(0, 0, 0.045f);
        _tenderScreen.Visible = false;
        _tenderClipHost.AddChild(_tenderScreen);
        _tenderView.Show(InterfaceTier.Paper);
        _tenderPaper = Paper(_tenderHot, _tenderScreen, "the Commercial Tenders", () => InterfaceTier.Paper, new Color(0.14f, 0.24f, 0.42f), 0.012f, fill: 0.48f);
        _tenderPaper.PickedUp += _ => _tenderScreen.Visible = true;

        // 2. Spawn Commercial Leased-Line NTU cabinets (prop.contract-box) across the planet (hidden until accepted/completed)
        var ntuRoot = new Node3D { Name = "CommercialContractNTUs" };
        _town.Root.AddChild(ntuRoot);
        foreach (var spec in ContractRules.Catalog)
        {
            if (!ContractSpots.TryGetValue(spec.Id, out var spot)) continue;
            Site? site = spot.SiteId == "town-start" ? _planet.Town : _planet.SiteById(spot.SiteId);
            if (site is null) continue;

            var host = new Node3D
            {
                Name = $"ContractNTU_{spec.Id}",
                Transform = TownBuilder.Place(_planet, site, spot.East, spot.South, spot.Yaw),
                Visible = false,
            };
            host.AddChild(Props.Make("prop.contract-box"));

            var badge = new Label3D
            {
                Text = spec.Client.ToUpperInvariant(),
                Position = new Vector3(0, 1.13f, 0.168f),
                FontSize = 28,
                PixelSize = 0.00088f,
                Modulate = new Color(0.98f, 0.96f, 0.88f),
                OutlineSize = 0,
                HorizontalAlignment = HorizontalAlignment.Center,
                DoubleSided = false,
            };
            host.AddChild(badge);

            var syncLed = new MeshInstance3D
            {
                Name = "SyncLedGlow",
                Position = new Vector3(-0.045f, 0.98f, 0.176f),
                Mesh = new BoxMesh { Size = new Vector3(0.026f, 0.026f, 0.006f) },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(1.0f, 0.72f, 0.16f),
                    EmissionEnabled = true,
                    Emission = new Color(1.0f, 0.72f, 0.16f),
                    EmissionEnergyMultiplier = 2.2f,
                },
            };
            host.AddChild(syncLed);

            var light = new OmniLight3D
            {
                Position = new Vector3(0, 1.05f, 0.36f),
                LightColor = new Color(1.0f, 0.72f, 0.18f),
                LightEnergy = 0.65f,
                OmniRange = 2.4f,
                DistanceFadeEnabled = true,
                DistanceFadeBegin = 22f,
                DistanceFadeLength = 8f,
            };
            host.AddChild(light);

            var captured = spec;
            var hot = new Interactable
            {
                Name = $"ContractNTUHot_{spec.Id}",
                CollisionLayer = 0,
                CollisionMask = 0,
                Prompt = () =>
                {
                    bool done = Sim.State.Contracts?.Completed.Contains(captured.Id) == true;
                    return done
                        ? $"{captured.Client} Leased-Line NTU — LIVE (${captured.MonthlySla}/mo SLA)"
                        : $"Commission {captured.Client} Leased-Line NTU (${captured.LumpSum} + ${captured.MonthlySla}/mo SLA)";
                },
                CanUse = () => Sim.State.Contracts?.Active.Any(a => a.ContractId == captured.Id) == true,
                HoldSeconds = () => 2.2f,
                DoneSound = () => "work.done",
                OnUse = () =>
                {
                    var (ok, msg, _) = ContractRules.Commission(Sim.State, captured.Id);
                    if (!ok) return;
                    Sfx.Play("cash.coins", host.GlobalPosition);
                    _pip.Say(msg);
                    SyncContracts();
                    SyncEventDelivery();
                },
            };
            hot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.62f, 1.32f, 0.46f) }, Position = new Vector3(0, 0.66f, 0) });
            host.AddChild(hot);
            ntuRoot.AddChild(host);

            _contractNtus[spec.Id] = new NtuView { Host = host, Hot = hot, SyncLed = syncLed, Light = light, Badge = badge };
        }

        SyncContracts();
    }

    private void SyncContracts()
    {
        if (_tenderClipHost is null) return;
        var s = Sim.State;
        s.Contracts ??= new();

        bool unlocked = ContractRules.IsUnlocked(s);
        string activeKey = string.Join(",", s.Contracts.Active.Select(a => $"{a.ContractId}:{a.DueDay - s.Day}"));
        string sig = $"{unlocked}|{s.ActIndex}|{s.TotalSubscribers}|{s.Contracts.Completed.Count}|{activeKey}|{s.Faults.Count}|{s.StreetFault is not null}";
        if (sig == _contractsSig) return;
        _contractsSig = sig;

        _tenderClipHost.Visible = unlocked;
        if (_tenderHot is not null) _tenderHot.CollisionLayer = unlocked ? 2u : 0u;
        if (_tenderSummaryLabel is not null && unlocked)
            _tenderSummaryLabel.Text = ContractRules.ClipboardSummary(s);
        if (_tenderView is not null && _tenderView.IsOpen) _tenderView.Rebuild();

        var activeSet = s.Contracts.Active.Select(a => a.ContractId).ToHashSet(StringComparer.Ordinal);
        foreach (var (id, view) in _contractNtus)
        {
            bool isActive = activeSet.Contains(id);
            bool isDone = s.Contracts.Completed.Contains(id);
            bool show = isActive || isDone;
            view.Host.Visible = show;
            view.Hot.CollisionLayer = show ? 2u : 0u;
            if (!show) continue;

            if (view.SyncLed.MaterialOverride is StandardMaterial3D mat)
            {
                var col = isDone ? new Color(0.18f, 0.92f, 0.36f) : new Color(1.0f, 0.72f, 0.16f);
                mat.AlbedoColor = col;
                mat.Emission = col;
                view.Light.LightColor = col;
                view.Light.LightEnergy = isDone ? 0.32f : 0.72f;
            }
        }
    }

    private void TickContracts(float dt)
    {
        if (_tenderScreen is not null) _tenderScreen.Visible = Reading == _tenderPaper;
        var active = Sim.State.Contracts?.Active;
        if (active is null || active.Count == 0) return;

        float t = (float)Time.GetTicksMsec() * 0.001f;
        bool blink = ((int)(t * 2.5f) % 2) == 0;
        foreach (var a in active)
            if (_contractNtus.TryGetValue(a.ContractId, out var v) && v.Host.Visible)
                v.Light.LightEnergy = blink ? 0.85f : 0.20f;
    }

    /// <summary>--shots=contracts showcase: Brass Commercial Tenders Clipboard in your room + live Leased-Line NTU cabinet on Main Street.</summary>
    private async Task ContractShots(string path, Camera3D cam)
    {
        cam.Current = true;
        string stem = path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? path[..^4] : path;

        // Seed Act 1 with 8 subscribers and sign Mavis's Bakery so both clipboard & Main Street NTU are live!
        Sim.State.ActIndex = 1;
        Sim.State.RegionSigned["main"] = 8;
        ContractRules.Accept(Sim.State, "con-bakery-order");
        _contractsSig = "";
        SyncContracts();

        // 1. Commercial Tenders Brass Clipboard on the west wall beside the Switchboard
        var atRoom = _town.Hq.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(-1.82f, 1.50f, -2.08f));
        cam.GlobalTransform = atRoom;
        cam.LookAt(_town.Hq.ToGlobal(new Vector3(-RoomBuilder.W / 2 + 0.055f, 1.50f, -2.08f)), _town.Hq.GlobalBasis.Y);
        await Frames(3);
        GetViewport().GetTexture().GetImage().SavePng(stem + "-contracts-clipboard.png");
        GD.Print($"SHOT {stem}-contracts-clipboard.png");

        // 2. Commercial Leased-Line NTU cabinet standing cleanly on the Main Street north pavement with glowing amber SYNC LED
        var ntuAt = TownBuilder.Place(_planet, _planet.Town, -16.5f, 14.8f, 0f, 1.25f);
        var ntuLook = TownBuilder.Place(_planet, _planet.Town, -16.5f, 12.1f, 0f, 0.86f).Origin;
        cam.GlobalTransform = ntuAt;
        cam.LookAt(ntuLook, ntuAt.Origin.Normalized());
        await Frames(3);
        GetViewport().GetTexture().GetImage().SavePng(stem + "-contracts-ntu.png");
        GD.Print($"SHOT {stem}-contracts-ntu.png");

        GD.Print("CONTRACTS SHOTS OK");
    }
}
