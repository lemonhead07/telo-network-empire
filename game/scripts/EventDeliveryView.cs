using Godot;
using Telo.Game.Audio;
using Telo.Game.UI;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// IW4 — Story Events Delivered By Things (D51 Rule 6):
/// Physical objects in your rented room receive and display story/business events:
/// - Door-Mat Post &amp; Mail Tray (room.mail-tray): bank notices, accounts, subscriber letters &amp; company charters
/// - 1985 Thermal Desk Fax (room.fax-machine, Ch 6+ / Act 1+): fault dispatches, crew reports &amp; network milestones
/// - 1983 Transistor Desk Radio (room.desk-radio): Valley FM world news, valley chatter &amp; live storm warnings.
/// 100% grounded in-world under the crosshair — zero floating UI (INWORLD OK).
/// </summary>
public partial class GameRoot
{
    private Interactable? _mailTrayProp;
    private Node3D? _mailUnreadStack;
    private OmniLight3D? _mailGlow;
    private DeliveryPaperView? _mailView;
    private WorldScreen? _mailScreen;
    private HeldPaper? _mailPaper;

    private Interactable? _faxProp;
    private Node3D? _faxSlip;
    private MeshInstance3D? _faxLed;
    private OmniLight3D? _faxGlow;
    private DeliveryPaperView? _faxView;
    private WorldScreen? _faxScreen;
    private HeldPaper? _faxPaper;

    private Interactable? _deskRadioProp;
    private MeshInstance3D? _deskRadioGlowDial;
    private OmniLight3D? _deskRadioLight;
    private DeliveryPaperView? _radioLogView;
    private WorldScreen? _radioScreen;
    private HeldPaper? _radioLogPaper;

    private string _deliverySig = "";
    private int _lastDeliverySeq = -1;
    private bool _deliveryAllowSfx;

    private void BuildEventDelivery(Node3D room)
    {
        // 1. Door-Mat Post & Mail Tray just inside the front door (clear of doorway, leaflet, magazine & cabinet)
        _mailTrayProp = new Interactable
        {
            Name = "MailTray",
            Position = new Vector3(1.92f, 0.002f, 1.88f),
            RotationDegrees = new Vector3(0, 180f, 0),
            CollisionLayer = 2,
            CollisionMask = 0,
            Prompt = () =>
            {
                int unread = EventDeliveryRules.UnreadCount(Sim.State, DeliveryChannel.MailMat);
                int total = EventDeliveryRules.ForChannel(Sim.State, DeliveryChannel.MailMat).Count;
                return unread > 0
                    ? $"Pick up Doormat Post ({unread} unread letter{(unread == 1 ? "" : "s")})"
                    : total > 0
                        ? $"Browse Doormat Post ({total} saved letter{(total == 1 ? "" : "s")})"
                        : "Doormat Post & Mail Tray (no letters yet)";
            },
            AltPrompt = () => EventDeliveryRules.ForChannel(Sim.State, DeliveryChannel.MailMat).Count > 0
                ? "Read latest letter headline on PIP's phone & mark read"
                : null,
            OnUse = () =>
            {
                EventDeliveryRules.MarkRead(Sim.State, DeliveryChannel.MailMat);
                SyncEventDelivery();
                if (_mailPaper is not null)
                {
                    _mailView?.Rebuild();
                    Lift(_mailPaper);
                }
            },
            OnAlt = () =>
            {
                var items = EventDeliveryRules.ForChannel(Sim.State, DeliveryChannel.MailMat);
                if (items.Count == 0) return;
                EventDeliveryRules.MarkRead(Sim.State, DeliveryChannel.MailMat);
                Sfx.Play("paper.slip", _mailTrayProp!.GlobalPosition);
                _pip.Say($"POST ({items[0].Heading}): {items[0].Text}");
                SyncEventDelivery();
            },
        };
        _mailTrayProp.AddChild(Props.Make("room.mail-tray"));
        _mailTrayProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.62f, 0.14f, 0.40f) }, Position = new Vector3(0, 0.07f, 0) });

        // Dynamic unread envelope stack rising neatly in the oak tray
        _mailUnreadStack = new Node3D { Name = "UnreadEnvelopes", Visible = false };
        var envColors = new[]
        {
            new Color(0.97f, 0.95f, 0.88f),
            new Color(0.95f, 0.90f, 0.78f),
            new Color(0.98f, 0.96f, 0.91f),
            new Color(0.94f, 0.82f, 0.78f), // red-ink bank envelope on top!
        };
        for (int i = 0; i < envColors.Length; i++)
        {
            var env = new MeshInstance3D
            {
                Name = $"Env{i}",
                Position = new Vector3(-0.015f + (i % 2) * 0.024f, 0.046f + i * 0.010f, -0.006f + (i % 3 - 1) * 0.010f),
                RotationDegrees = new Vector3(0, (i - 1.5f) * 7f, 0),
                Mesh = new BoxMesh { Size = new Vector3(0.22f, 0.008f, 0.135f) },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = envColors[i], Roughness = 0.85f },
            };
            // Little crimson wax / postage stamp on each envelope
            env.AddChild(new MeshInstance3D
            {
                Position = new Vector3(0.068f, 0.005f, -0.036f),
                Mesh = new BoxMesh { Size = new Vector3(0.028f, 0.003f, 0.032f) },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.80f, 0.16f, 0.14f), Roughness = 0.6f },
            });
            _mailUnreadStack.AddChild(env);
        }
        _mailTrayProp.AddChild(_mailUnreadStack);

        _mailGlow = new OmniLight3D
        {
            Name = "MailUnreadGlow",
            Position = new Vector3(0, 0.28f, 0),
            LightColor = new Color(1.0f, 0.86f, 0.56f),
            LightEnergy = 0.35f,
            OmniRange = 1.15f,
            Visible = false,
            DistanceFadeEnabled = true,
            DistanceFadeBegin = 9f,
            DistanceFadeLength = 3f,
        };
        _mailTrayProp.AddChild(_mailGlow);
        room.AddChild(_mailTrayProp);

        _mailView = new DeliveryPaperView { Sim = Sim, Channel = DeliveryChannel.MailMat };
        _mailScreen = WorldScreen.Create(_mailView, 0.22f, glows: false);
        _mailScreen.Position = new Vector3(0, 0.08f, 0);
        _mailScreen.RotationDegrees = new Vector3(-90, 0, 0);
        _mailScreen.Visible = false;
        _mailTrayProp.AddChild(_mailScreen);
        _mailView.Show(InterfaceTier.Paper);
        _mailPaper = Paper(_mailTrayProp, _mailScreen, "the doormat post", () => InterfaceTier.Paper, new Color(0.88f, 0.82f, 0.68f), 0.010f, fill: 0.46f);
        _mailPaper.PickedUp += _ => _mailScreen.Visible = true;

        // 2. 1985 Thermal Desk Fax Machine on its own oak-and-steel stand under the Ad Board (unlocks Ch 6 / Act 1+)
        _faxProp = new Interactable
        {
            Name = "FaxMachine",
            Position = new Vector3(2.58f, 0f, -1.18f),
            RotationDegrees = new Vector3(0, -90f, 0),
            CollisionLayer = 2,
            CollisionMask = 0,
            Visible = false,
            Prompt = () =>
            {
                int unread = EventDeliveryRules.UnreadCount(Sim.State, DeliveryChannel.FaxRoll);
                int total = EventDeliveryRules.ForChannel(Sim.State, DeliveryChannel.FaxRoll).Count;
                return unread > 0
                    ? $"Tear off Thermal Fax ({unread} unread dispatch{(unread == 1 ? "" : "es")})"
                    : total > 0
                        ? $"Read Thermal Fax Roll ({total} saved slip{(total == 1 ? "" : "s")})"
                        : "1985 Thermal Fax Machine (standing by)";
            },
            AltPrompt = () =>
            {
                if (EventDeliveryRules.UnreadCount(Sim.State, DeliveryChannel.FaxRoll) > 0)
                    return "Read latest fax summary on PIP's phone & mark read";
                var q = FaxOrderRules.Quote(Sim.State, _content);
                if (q.Available)
                    return $"Fax courier restock (+{q.ModemsToAdd} modems{(q.TopUpFuel ? " + fuel" : "")}, ${q.TotalCost})";
                return EventDeliveryRules.ForChannel(Sim.State, DeliveryChannel.FaxRoll).Count > 0
                    ? "Read latest fax summary on PIP's phone"
                    : null;
            },
            CanUse = () => _faxProp!.Visible,
            OnUse = () =>
            {
                EventDeliveryRules.MarkRead(Sim.State, DeliveryChannel.FaxRoll);
                SyncEventDelivery();
                if (_faxPaper is not null)
                {
                    _faxView?.Rebuild();
                    Lift(_faxPaper);
                }
            },
            OnAlt = () =>
            {
                if (EventDeliveryRules.UnreadCount(Sim.State, DeliveryChannel.FaxRoll) > 0)
                {
                    var items = EventDeliveryRules.ForChannel(Sim.State, DeliveryChannel.FaxRoll);
                    if (items.Count == 0) return;
                    EventDeliveryRules.MarkRead(Sim.State, DeliveryChannel.FaxRoll);
                    Sfx.Play("paper.slip", _faxProp!.GlobalPosition);
                    _pip.Say($"FAX ({items[0].Heading}): {items[0].Text}");
                    SyncEventDelivery();
                    return;
                }
                var q = FaxOrderRules.Quote(Sim.State, _content);
                if (q.Available)
                {
                    var (ok, msg) = FaxOrderRules.OrderRestock(Sim.State, _content);
                    Sfx.Play(ok ? "fax.whir" : "ui.error", _faxProp!.GlobalPosition);
                    if (ok) Juice.PopScale(_faxProp, 1.08f, 0.24f);
                    _pip.Say(msg);
                    SyncEventDelivery();
                    RefreshViews();
                    return;
                }
                var saved = EventDeliveryRules.ForChannel(Sim.State, DeliveryChannel.FaxRoll);
                if (saved.Count > 0)
                {
                    Sfx.Play("paper.slip", _faxProp!.GlobalPosition);
                    _pip.Say($"FAX ({saved[0].Heading}): {saved[0].Text}");
                }
                else
                {
                    _pip.Say(q.Reason);
                }
            },
        };
        _faxProp.AddChild(Props.Make("room.fax-machine"));
        _faxProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.52f, 0.94f, 0.44f) }, Position = new Vector3(0, 0.47f, 0) });

        // Curling thermal paper slip sticking out of the front feed slot when unread faxes arrive!
        _faxSlip = new Node3D { Name = "FaxThermalSlip", Position = new Vector3(0.03f, 0.755f, 0.21f), Visible = false };
        var slipPaper = new MeshInstance3D
        {
            Position = new Vector3(0, -0.055f, 0.035f),
            RotationDegrees = new Vector3(26f, 0, 0),
            Mesh = new BoxMesh { Size = new Vector3(0.20f, 0.16f, 0.004f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.96f, 0.95f, 0.90f), Roughness = 0.72f },
        };
        _faxSlip.AddChild(slipPaper);
        for (int line = 0; line < 4; line++)
        {
            slipPaper.AddChild(new MeshInstance3D
            {
                Position = new Vector3(-0.01f, 0.048f - line * 0.028f, 0.003f),
                Mesh = new BoxMesh { Size = new Vector3(line == 0 ? 0.15f : 0.13f, 0.009f, 0.002f) },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = line == 0 ? new Color(0.10f, 0.36f, 0.22f) : new Color(0.18f, 0.20f, 0.24f) },
            });
        }
        _faxProp.AddChild(_faxSlip);

        // Glowing green RECEIVE LED + subtle emerald indicator glow
        _faxLed = new MeshInstance3D
        {
            Name = "FaxReceiveLed",
            Position = new Vector3(0.125f, 0.848f, 0.095f),
            Mesh = new BoxMesh { Size = new Vector3(0.044f, 0.010f, 0.034f) },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.20f, 0.95f, 0.40f),
                EmissionEnabled = true,
                Emission = new Color(0.20f, 0.95f, 0.40f),
                EmissionEnergyMultiplier = 2.0f,
            },
            Visible = false,
        };
        _faxProp.AddChild(_faxLed);

        _faxGlow = new OmniLight3D
        {
            Name = "FaxLedGlow",
            Position = new Vector3(0.06f, 0.94f, 0.14f),
            LightColor = new Color(0.32f, 0.98f, 0.48f),
            LightEnergy = 0.42f,
            OmniRange = 1.25f,
            Visible = false,
            DistanceFadeEnabled = true,
            DistanceFadeBegin = 9f,
            DistanceFadeLength = 3f,
        };
        _faxProp.AddChild(_faxGlow);
        room.AddChild(_faxProp);

        _faxView = new DeliveryPaperView { Sim = Sim, Channel = DeliveryChannel.FaxRoll };
        _faxScreen = WorldScreen.Create(_faxView, 0.22f, glows: false);
        _faxScreen.Position = new Vector3(0.03f, 0.88f, 0.10f);
        _faxScreen.RotationDegrees = new Vector3(-60, 0, 0);
        _faxScreen.Visible = false;
        _faxProp.AddChild(_faxScreen);
        _faxView.Show(InterfaceTier.Paper);
        _faxPaper = Paper(_faxProp, _faxScreen, "the thermal fax roll", () => InterfaceTier.Paper, new Color(0.92f, 0.92f, 0.88f), 0.008f, fill: 0.46f);
        _faxPaper.PickedUp += _ => _faxScreen.Visible = true;

        // 3. 1983 Transistor Desk Radio on the back-right corner of your desk (behind open Notebook, clear of every prop)
        float back = -RoomBuilder.D / 2 + 0.1f;
        _deskRadioProp = new Interactable
        {
            Name = "DeskRadio",
            Position = new Vector3(1.94f, 0.74f, back + 0.17f),
            RotationDegrees = new Vector3(0, -24f, 0),
            CollisionLayer = 2,
            CollisionMask = 0,
            Prompt = () =>
            {
                bool storm = StormRules.Tonight(Sim.State, _content);
                int unread = EventDeliveryRules.UnreadCount(Sim.State, DeliveryChannel.DeskRadio);
                if (storm) return "Tune Desk Radio — STORM WARNING on Valley FM [E]";
                return unread > 0
                    ? $"Tune Desk Radio — {unread} new Valley FM bulletin{(unread == 1 ? "" : "s")} [E]"
                    : "Tune 1983 Transistor Desk Radio (Valley FM & weather) [E]";
            },
            AltPrompt = () => EventDeliveryRules.ForChannel(Sim.State, DeliveryChannel.DeskRadio).Count > 0
                ? "Read Valley FM broadcast log in your hands"
                : null,
            OnUse = () =>
            {
                Sfx.Play("radio.tune", _deskRadioProp!.GlobalPosition);
                string msg = EventDeliveryRules.TuneRadio(Sim.State, _content);
                _pip.Say(msg);
                SyncEventDelivery();
            },
            OnAlt = () =>
            {
                EventDeliveryRules.MarkRead(Sim.State, DeliveryChannel.DeskRadio);
                SyncEventDelivery();
                if (_radioLogPaper is not null)
                {
                    _radioLogView?.Rebuild();
                    Lift(_radioLogPaper);
                }
            },
        };
        _deskRadioProp.AddChild(Props.Make("room.desk-radio"));
        _deskRadioProp.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.30f, 0.22f, 0.14f) }, Position = new Vector3(0, 0.11f, 0) });

        // Warm backlit amber tuning window overlay when a bulletin or storm warning is live
        _deskRadioGlowDial = new MeshInstance3D
        {
            Name = "RadioAmberDial",
            Position = new Vector3(0.068f, 0.112f, 0.061f),
            Mesh = new BoxMesh { Size = new Vector3(0.098f, 0.042f, 0.004f) },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(1.0f, 0.80f, 0.34f),
                EmissionEnabled = true,
                Emission = new Color(1.0f, 0.74f, 0.26f),
                EmissionEnergyMultiplier = 1.9f,
            },
            Visible = false,
        };
        _deskRadioProp.AddChild(_deskRadioGlowDial);

        _deskRadioLight = new OmniLight3D
        {
            Name = "RadioDialLight",
            Position = new Vector3(0.06f, 0.12f, 0.16f),
            LightColor = new Color(1.0f, 0.76f, 0.32f),
            LightEnergy = 0.38f,
            OmniRange = 0.95f,
            Visible = false,
            DistanceFadeEnabled = true,
            DistanceFadeBegin = 9f,
            DistanceFadeLength = 3f,
        };
        _deskRadioProp.AddChild(_deskRadioLight);
        room.AddChild(_deskRadioProp);

        _radioLogView = new DeliveryPaperView { Sim = Sim, Channel = DeliveryChannel.DeskRadio };
        _radioScreen = WorldScreen.Create(_radioLogView, 0.22f, glows: false);
        _radioScreen.Position = new Vector3(0, 0.20f, 0);
        _radioScreen.RotationDegrees = new Vector3(-90, 0, 0);
        _radioScreen.Visible = false;
        _deskRadioProp.AddChild(_radioScreen);
        _radioLogView.Show(InterfaceTier.Paper);
        _radioLogPaper = Paper(_deskRadioProp, _radioScreen, "the Valley FM log", () => InterfaceTier.Paper, new Color(0.84f, 0.76f, 0.56f), 0.010f, fill: 0.44f);
        _radioLogPaper.PickedUp += _ => _radioScreen.Visible = true;

        _lastDeliverySeq = Sim.State.Inbox?.TotalEmitted ?? 0;
        SyncEventDelivery();
        _deliveryAllowSfx = !OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--smoke") || a.StartsWith("--shot") || a.StartsWith("--from="));
    }

    private void SyncEventDelivery()
    {
        if (_mailTrayProp is null) return;
        var s = Sim.State;
        var c = _content;

        // Play diegetic room arrival sounds when a brand-new event lands on a physical deliverer during live play
        int totalSeq = s.Inbox?.TotalEmitted ?? 0;
        if (_deliveryAllowSfx && totalSeq > _lastDeliverySeq && s.Inbox is not null)
        {
            foreach (var note in s.Inbox.Items)
            {
                if (note.Seq <= _lastDeliverySeq) continue;
                switch (note.Channel)
                {
                    case DeliveryChannel.MailMat:
                        Sfx.Play("mail.drop", _mailTrayProp.GlobalPosition, db: -3);
                        break;
                    case DeliveryChannel.FaxRoll when _faxProp is not null && _faxProp.Visible:
                        Sfx.Play("fax.whir", _faxProp.GlobalPosition, db: -4);
                        break;
                    case DeliveryChannel.DeskRadio when _deskRadioProp is not null:
                        Sfx.Play("radio.tune", _deskRadioProp.GlobalPosition, db: -5);
                        break;
                }
            }
        }
        _lastDeliverySeq = totalSeq;

        bool faxOpen = EventDeliveryRules.FaxUnlocked(s, c);
        int mailUnread = EventDeliveryRules.UnreadCount(s, DeliveryChannel.MailMat);
        int faxUnread = EventDeliveryRules.UnreadCount(s, DeliveryChannel.FaxRoll);
        int radioUnread = EventDeliveryRules.UnreadCount(s, DeliveryChannel.DeskRadio);
        bool storm = StormRules.Tonight(s, c);

        string sig = $"{faxOpen}|{mailUnread}|{faxUnread}|{radioUnread}|{storm}|{totalSeq}";
        if (sig == _deliverySig) return;
        _deliverySig = sig;

        // Mail Tray unread envelope pile (1..4 visible envelopes stacked cleanly)
        if (_mailUnreadStack is not null)
        {
            _mailUnreadStack.Visible = mailUnread > 0;
            int show = Math.Clamp(mailUnread, 0, 4);
            for (int i = 0; i < _mailUnreadStack.GetChildCount(); i++)
                if (_mailUnreadStack.GetChild(i) is Node3D n) n.Visible = i < show;
        }
        if (_mailGlow is not null) _mailGlow.Visible = mailUnread > 0;

        // Thermal Fax visibility + curling unread slip + blinking green RECEIVE LED
        if (_faxProp is not null)
        {
            _faxProp.Visible = faxOpen;
            _faxProp.CollisionLayer = faxOpen ? 2u : 0u;
        }
        if (_faxSlip is not null) _faxSlip.Visible = faxOpen && faxUnread > 0;
        if (_faxLed is not null) _faxLed.Visible = faxOpen && faxUnread > 0;
        if (_faxGlow is not null) _faxGlow.Visible = faxOpen && faxUnread > 0;

        // Desk Radio warm amber dial glow when news or a storm warning is on air
        bool radioLit = radioUnread > 0 || storm;
        if (_deskRadioGlowDial is not null) _deskRadioGlowDial.Visible = radioLit;
        if (_deskRadioLight is not null) _deskRadioLight.Visible = radioLit;
    }

    private void TickEventDelivery(float dt)
    {
        // Hide resting WorldScreen quads when not actively held in your hands
        if (_mailScreen is not null) _mailScreen.Visible = Reading == _mailPaper;
        if (_faxScreen is not null) _faxScreen.Visible = Reading == _faxPaper;
        if (_radioScreen is not null) _radioScreen.Visible = Reading == _radioLogPaper;

        float t = (float)Time.GetTicksMsec() * 0.001f;
        if (_faxLed is not null && _faxLed.Visible && _faxGlow is not null)
        {
            bool blink = ((int)(t * 2.2f) % 2) == 0;
            _faxGlow.LightEnergy = blink ? 0.50f : 0.14f;
        }
        if (_deskRadioLight is not null && _deskRadioLight.Visible)
            _deskRadioLight.LightEnergy = 0.28f + 0.18f * (0.5f + 0.5f * Mathf.Sin(t * 3.1f));
    }

    /// <summary>--shots=delivery showcase: Doormat Mail Tray, 1985 Thermal Fax Machine, and 1983 Transistor Desk Radio live in the room.</summary>
    private async Task DeliveryShots(string path, Camera3D cam)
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

        // Seed realistic unread events across all 3 physical deliverers (Act 1 so Thermal Fax is live too)
        Sim.State.ActIndex = 1;
        Sim.State.Emit(Telo.Sim.Core.EventKind.Money, "The bank has written. In red ink, which feels personal.");
        Sim.State.Emit(Telo.Sim.Core.EventKind.ActChanged, "Act 1: The Round. Monthly billing opens across Main Street.", "act-1");
        Sim.State.Emit(Telo.Sim.Core.EventKind.Defect, "Fault on Ruth Adeyemi's line — wet drop wire at Hollow Farm.");
        Sim.State.Emit(Telo.Sim.Core.EventKind.Work, "Line Crew finished Church Lane overhead pole run overnight.");
        Sim.State.Emit(Telo.Sim.Core.EventKind.Announcement, "1984: Home microcomputers sweep the valley high street.");
        _deliverySig = "";
        SyncEventDelivery();

        // 1. Doormat Post & Mail Tray inside front door with unread red-stamped letters stacked neatly
        await Take("-delivery-mail", new Vector3(1.42f, 0.86f, 0.92f), new Vector3(1.92f, 0.08f, 1.88f));

        // 2. 1985 Thermal Desk Fax Machine beside desk (under Ad Board) with glowing green RECEIVE LED & curling thermal slip
        await Take("-delivery-fax", new Vector3(1.42f, 1.18f, -1.06f), new Vector3(2.58f, 0.72f, -1.18f));

        // 3. 1983 Transistor Desk Radio on back-right corner of desk with glowing warm amber tuning dial
        await Take("-delivery-radio", new Vector3(1.56f, 1.18f, -1.48f), new Vector3(1.94f, 0.85f, -2.23f));

        GD.Print("DELIVERY SHOTS OK");
    }
}
