using Godot;
using Telo.Game.Audio;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// RICH1 Founder's Desk &amp; Town Chronicle:
/// - room.ledger-book: Dark-green cloth-bound Bank &amp; Credit Ledger on the desk apron (unlocks Act 1+ or 1 project)
/// - room.chronicle-stack: Folded stack of The Halden Chronicle inside by the doormat AND on Main Street Town Square
/// - room.road-atlas: 1983 Valley &amp; Coast Road Atlas on the desk (live compass, distances, hilltop masts &amp; wonders)
/// - Interactive room props + portable line test + live dynamic WindowPane + storm rain/lightning &amp; fallen branches.
/// 100% grounded in-world under the crosshair — zero floating UI (INWORLD OK).
/// </summary>
public partial class GameRoot
{
    private Interactable? _ledgerProp;
    private LedgerView? _ledgerView;
    private WorldScreen? _ledgerScreen;
    private HeldPaper? _ledgerPaper;

    private Interactable? _chronicleProp;
    private ChronicleView? _chronicleView;
    private WorldScreen? _chronicleScreen;
    private HeldPaper? _chroniclePaper;

    private Interactable? _atlasProp;
    private RoadAtlasView? _atlasView;
    private WorldScreen? _atlasScreen;
    private HeldPaper? _atlasPaper;

    private float _lightningTimer = 16f;
    private float _lastWindowLightning = -1f;
    private int _lastWindowBucket = -1;
    private bool _lastWindowStorm;
    private StandardMaterial3D? _windowMat;
    private readonly Dictionary<string, Node3D> _stormBranches = new(StringComparer.Ordinal);

    private void BuildFounderDesk(Node3D room)
    {
        float back = -RoomBuilder.D / 2;

        // 1. Founder's Bank Ledger (desk centre-back open spot between AnsweringMachine & Handset, clear of TradeCatalogue!)
        _ledgerProp = new Interactable
        {
            Name = "LedgerBook",
            Position = new Vector3(1.00f, 0.742f, back + 0.22f),
            RotationDegrees = new Vector3(0, 8f, 0),
            CollisionLayer = 0,
            CollisionMask = 0,
            Visible = false,
            Prompt = () =>
            {
                var l = Sim.State.Finance?.Loan;
                return l is not null
                    ? $"Open Bank Ledger ({l.Name}: ${l.RemainingTotal} left, {Sim.State.Finance!.Rating})"
                    : $"Open Bank Ledger (Cash ${Sim.State.Cash}, Credit: {Sim.State.Finance?.Rating ?? CreditRating.Good})";
            },
            AltPrompt = () => MarketEventsRules.HasPendingWarranty(Sim.State)
                ? $"Claim warranty batch credit (+${MarketEventsRules.WarrantyCreditAmount(Sim.State)})"
                : null,
            OnAlt = () =>
            {
                var res = MarketEventsRules.ClaimWarrantyBatch(Sim.State);
                Sfx.Play(res.Ok ? "coin.chime" : "ui.no", _ledgerProp!.GlobalPosition);
                if (res.Ok) Juice.Sparks(_ledgerProp!.GlobalPosition + Vector3.Up * 0.14f, Vector3.Up, 12, new Color(1f, 0.86f, 0.24f));
                _pip.Say(res.Message);
                SyncEventDelivery();
            },
            OnUse = () =>
            {
                if (_ledgerPaper is null) return;
                Sfx.Play("paper.slip", _ledgerProp!.GlobalPosition);
                Juice.PopScale(_ledgerProp, 1.08f, 0.16f);
                _ledgerView?.Rebuild();
                Lift(_ledgerPaper);
            },
        };
        _ledgerProp.AddChild(Props.Make("room.ledger-book"));
        _ledgerProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.38f, 0.10f, 0.28f) }, Position = new Vector3(0, 0.04f, 0) });
        room.AddChild(_ledgerProp);

        _ledgerView = new LedgerView
        {
            Sim = Sim,
            Content = _content,
            OnChanged = msg =>
            {
                _pip.Say(msg);
                SyncEventDelivery();
                if (_ledgerProp is not null) Juice.PopScale(_ledgerProp, 1.12f, 0.2f);
            },
        };
        _ledgerScreen = Screen(_ledgerProp, _ledgerView, 0.34f, new Vector3(0, 0.07f, 0), new Vector3(-90, 0, 0), glows: false);
        _ledgerPaper = Paper(_ledgerProp, _ledgerScreen, "the bank ledger", () => InterfaceTier.Paper, new Color(0.10f, 0.25f, 0.17f), 0.022f);

        // 2. The Halden Chronicle stack inside by the doormat (clear of MailTray at x=1.92)
        _chronicleProp = new Interactable
        {
            Name = "ChronicleStack",
            Position = new Vector3(2.48f, 0.002f, 1.86f),
            RotationDegrees = new Vector3(0, -14f, 0),
            CollisionLayer = 2,
            CollisionMask = 0,
            Prompt = () =>
            {
                int no = ChronicleRules.IssueNumber(Sim.State);
                bool unread = Sim.State.Finance?.LastChronicleIssueRead != no;
                return unread
                    ? $"Read The Halden Chronicle (Issue #{no} — NEW)"
                    : $"Read The Halden Chronicle (Issue #{no})";
            },
            OnUse = () =>
            {
                if (_chroniclePaper is null) return;
                Sim.State.Finance ??= new();
                Sim.State.Finance.LastChronicleIssueRead = ChronicleRules.IssueNumber(Sim.State);
                Sfx.Play("paper.page", _chronicleProp!.GlobalPosition);
                _chronicleView?.Rebuild();
                Lift(_chroniclePaper);
            },
        };
        _chronicleProp.AddChild(Props.Make("room.chronicle-stack"));
        _chronicleProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.40f, 0.16f, 0.32f) }, Position = new Vector3(0, 0.07f, 0) });
        room.AddChild(_chronicleProp);

        _chronicleView = new ChronicleView
        {
            Sim = Sim,
            Content = _content,
            OnChanged = msg =>
            {
                _pip.Say(msg);
                SyncEventDelivery();
            },
        };
        _chronicleScreen = Screen(_chronicleProp, _chronicleView, 0.36f, new Vector3(0, 0.12f, 0), new Vector3(-90, 0, 0), glows: false);
        _chroniclePaper = Paper(_chronicleProp, _chronicleScreen, "The Halden Chronicle", () => InterfaceTier.Paper, new Color(0.88f, 0.85f, 0.78f), 0.018f);

        // Outdoor Main Street Town Square Chronicle newsstand stack
        var stand = new Interactable
        {
            Name = "SquareChronicle",
            CollisionLayer = 2,
            CollisionMask = 0,
            Prompt = () => $"Read The Halden Chronicle (Issue #{ChronicleRules.IssueNumber(Sim.State)})",
            OnUse = () =>
            {
                if (_chroniclePaper is null) return;
                Sfx.Play("paper.page", _player.GlobalPosition);
                _chronicleView?.Rebuild();
                Lift(_chroniclePaper);
            },
        };
        stand.AddChild(new LowPoly().Box(new Vector3(0, 0.36f, 0), new Vector3(0.46f, 0.72f, 0.36f), new Color(0.48f, 0.36f, 0.22f)).Instance("Crate"));
        var standPaper = Props.Make("room.chronicle-stack");
        standPaper.Position = new Vector3(0, 0.72f, 0);
        stand.AddChild(standPaper);
        stand.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.50f, 0.90f, 0.40f) }, Position = new Vector3(0, 0.45f, 0) });
        AddChild(stand);
        stand.GlobalTransform = TownBuilder.Place(_planet, _planet.Town, -12.6f, 11.4f, 12f, 0f);

        // 3. 1983 Valley & Coast Road Atlas (desk right-back spot, clear of Handset, Notebook & DeskRadio)
        _atlasProp = new Interactable
        {
            Name = "RoadAtlas",
            Position = new Vector3(1.62f, 0.742f, back + 0.22f),
            RotationDegrees = new Vector3(0, -10f, 0),
            CollisionLayer = 2,
            CollisionMask = 0,
            Prompt = () => $"Open Valley & Coast Road Atlas ({Sim.State.Gear.OdometerKm:0.1} km driven)",
            OnUse = () =>
            {
                if (_atlasPaper is null) return;
                Sfx.Play("paper.page", _atlasProp!.GlobalPosition);
                _atlasView?.Rebuild();
                Lift(_atlasPaper);
            },
        };
        _atlasProp.AddChild(Props.Make("room.road-atlas"));
        _atlasProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.34f, 0.08f, 0.26f) }, Position = new Vector3(0, 0.03f, 0) });
        room.AddChild(_atlasProp);

        _atlasView = new RoadAtlasView
        {
            Sim = Sim,
            Planet = _planet,
            PlayerPos = () => _van.Driven ? _van.GlobalPosition : _player.GlobalPosition,
        };
        _atlasScreen = Screen(_atlasProp, _atlasView, 0.34f, new Vector3(0, 0.05f, 0), new Vector3(-90, 0, 0), glows: false);
        _atlasPaper = Paper(_atlasProp, _atlasScreen, "the road atlas", () => InterfaceTier.Paper, new Color(0.15f, 0.40f, 0.44f), 0.014f);

        // Wire Room Window material for live sky/dusk/night/storm glow
        _windowMat = room.GetNodeOrNull<MeshInstance3D>("WindowPane")?.MaterialOverride as StandardMaterial3D;

        // Wire storm fallen branches beside houses & portable butt-in line test on customer doors
        BuildStormBranchesAndLineTest();

        // Wire living street neighbour greetings & pavement pitches on Walkers
        _walkers.CanGreet = lot => NeighbourRules.CanGreet(Sim.State, lot);
        _walkers.CanPitch = lot => NeighbourRules.CanPitch(Sim.State, _content, lot);
        _walkers.OnGreet = (lot, pos) =>
        {
            var res = NeighbourRules.Greet(Sim.State, _content, lot);
            bool hasFault = TownRules.FaultAt(Sim.State, lot.Id) is not null;
            TownVoice.SayAt(hasFault ? "fault_grumble" : "greet", pos, cooldownMin: 3f, cooldownMax: 6f);
            if (res.Tip > 0)
            {
                Sfx.Play("coin.chime", pos);
                Juice.Sparks(pos + _player.Up * 1.4f, _player.Up, 10, new Color(1.0f, 0.85f, 0.28f));
            }
            _pip.Say(res.Line);
        };
        _walkers.OnPitch = (lot, pos) =>
        {
            var res = NeighbourRules.Pitch(Sim.State, _content, lot);
            if (res.Won)
            {
                Sfx.Play("coin.chime", pos);
                Juice.ConfettiBurst(pos + _player.Up * 1.6f, 22);
            }
            else
            {
                Sfx.Play("ui.move", pos);
            }
            _pip.Say(res.Line);
        };

        // Sync initial van dashboard readout
        _van.SetDashReadout(Sim.State.Gear.OdometerKm, Sim.State.Gear.Fuel);
    }

    private void BuildStormBranchesAndLineTest()
    {
        var bark = new Color(0.28f, 0.21f, 0.14f);
        var leaf = new Color(0.24f, 0.34f, 0.19f);

        foreach (var lot in _town.Lots)
        {
            if (lot.Lot.Kind != LotKind.House || lot.Lot.Premise is not null) continue;

            // Fallen gum branch shown only while a storm fault is active at this house
            var br = new LowPoly()
                .Box(new Vector3(0.0f, 0.08f, 0.0f), new Vector3(1.15f, 0.10f, 0.14f), bark)
                .Box(new Vector3(0.45f, 0.16f, 0.18f), new Vector3(0.55f, 0.07f, 0.09f), bark)
                .Box(new Vector3(0.52f, 0.24f, 0.22f), new Vector3(0.36f, 0.22f, 0.34f), leaf)
                .Box(new Vector3(-0.35f, 0.18f, -0.10f), new Vector3(0.30f, 0.18f, 0.28f), leaf)
                .Instance("StormBranch");
            br.Position = new Vector3(2.15f, 0.0f, 4.95f);
            br.RotationDegrees = new Vector3(0, 22f, 0);
            br.Visible = false;
            lot.Body.AddChild(br);
            _stormBranches[lot.Lot.Id] = br;

            // Portable butt-in line test on customer doors when no other [R] alt action is bound
            var prevAltPrompt = lot.Door.AltPrompt;
            var prevOnAlt = lot.Door.OnAlt;
            string lotId = lot.Lot.Id;
            lot.Door.AltPrompt = () =>
            {
                if (prevAltPrompt?.Invoke() is { } existing) return existing;
                return TownRules.CustomerAt(Sim.State, lotId) is { Live: true } ? "Clip line test set" : null;
            };
            lot.Door.OnAlt = () =>
            {
                if (prevAltPrompt?.Invoke() is not null && prevOnAlt is not null) { prevOnAlt(); return; }
                var report = Telo.Sim.Net.LineReadings.FieldTestReport(Sim.State, _content, lotId);
                Sfx.Play("tool.clip", lot.Door.GlobalPosition);
                Juice.ArcFlash(lot.Door.GlobalPosition + lot.Door.GlobalBasis.Y * 1.1f, new Color(0.28f, 0.94f, 0.56f), 1.4f, 0.16f, 2.2f);
                _pip.Say(report);
            };
        }
    }

    private void SyncFounderDesk()
    {
        if (_ledgerProp is not null)
        {
            bool open = FinanceRules.IsUnlocked(Sim.State);
            _ledgerProp.Visible = open;
            _ledgerProp.CollisionLayer = open ? 2u : 0u;
        }

        // Storm fallen branch visibility (dust puff when a storm fault gets mended!)
        foreach (var (lotId, branch) in _stormBranches)
        {
            bool stormFault = TownRules.FaultAt(Sim.State, lotId) is { Source: StormRules.Source };
            if (branch.Visible && !stormFault)
                Juice.DustPuff(branch.GlobalPosition, 0.65f, 8, new Color(0.62f, 0.56f, 0.44f));
            branch.Visible = stormFault;
        }
    }

    /// <summary>Live room window tinting + rain streaks &amp; periodic distant thunder during active storms.</summary>
    private void TickAtmosphere(float dt)
    {
        bool stormActive = (StormRules.Tonight(Sim.State, _content) && ClockHour >= 17.5f)
                        || (Sim.State.Faults.Any(f => f.Source == StormRules.Source) && ClockHour < 10.5f)
                        || _stormLevel > 0.35f;

        // Live WindowPane glow (yields cleanly to TheNight sleep cutscene)
        if (!_night && _windowMat is not null)
        {
            float lightning = Juice.LightningLevel;
            int bucket = (int)(ClockHour * 4f);
            if (bucket != _lastWindowBucket || stormActive != _lastWindowStorm || Mathf.Abs(lightning - _lastWindowLightning) > 0.02f)
            {
                _lastWindowBucket = bucket;
                _lastWindowStorm = stormActive;
                _lastWindowLightning = lightning;

                float hh = ClockHour;
                float day = Mathf.SmoothStep(5.2f, 7.2f, hh) * (1f - Mathf.SmoothStep(18.2f, 20.8f, hh));
                float dusk = Mathf.Clamp(Mathf.Sin(Mathf.Clamp((hh - 17.5f) / 3.5f, 0f, 1f) * Mathf.Pi), 0f, 1f) * (stormActive ? 0.25f : 1f);
                var baseCol = new Color(0.03f, 0.04f, 0.10f).Lerp(new Color(0.48f, 0.62f, 0.80f), day);
                if (dusk > 0.02f) baseCol = baseCol.Lerp(new Color(0.95f, 0.56f, 0.28f), dusk * 0.7f);
                if (stormActive) baseCol = baseCol.Lerp(new Color(0.24f, 0.30f, 0.36f), 0.65f);
                if (lightning > 0.01f) baseCol = baseCol.Lerp(new Color(0.92f, 0.96f, 1.0f), Mathf.Clamp(lightning * 0.85f, 0f, 1f));

                _windowMat.AlbedoColor = baseCol;
                _windowMat.Emission = baseCol * (0.45f + day * 0.45f + lightning * 2.2f);
            }
        }

        // Rain streaks & distant lightning flashes (skipped during automated checks so logs stay clean)
        if (GameSettings.Automated) return;
        var cam = GetViewport().GetCamera3D();
        if (cam is null) return;
        bool outdoors = !PlayerIndoors(cam.GlobalPosition);
        Juice.SetRain(stormActive && outdoors ? MathF.Max(_stormLevel, 0.72f) : 0f, cam.GlobalPosition, cam.GlobalPosition.Normalized(), dt);

        if (stormActive)
        {
            _lightningTimer -= dt;
            if (_lightningTimer <= 0f)
            {
                _lightningTimer = 14f + (float)GD.RandRange(0.0, 12.0);
                Juice.LightningFlash(0.85f);
                Sfx.Play("storm.thunder", db: -4f);
            }
        }
        else if (_lightningTimer > 8f)
        {
            _lightningTimer = 6f;
        }
    }
}
