using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// RICH6 — Trade Guild Certificates Board (HQ South Wall, left of MemoryWall):
/// - Mounts room.guild-frame at (-2.36, 1.62, RoomBuilder.D / 2 - 0.055), facing north into the room (Y=180).
/// - 4 recessed baize certificate slots render dark velvet when unearned, or warm cream parchment + crimson/gold wax seal when earned.
/// - [E] inspects earned diplomas &amp; next requirement on PIP's phone; [R] sits the next eligible Guild exam.
/// Zero floating HUD (INWORLD OK).
/// </summary>
public partial class GameRoot
{
    private Node3D? _guildHost;
    private Interactable? _guildHot;
    private OmniLight3D? _guildGlow;
    private readonly List<Node3D> _guildSlots = new();
    private string _guildSig = "";

    private void BuildGuildBoard(Node3D room)
    {
        _guildHost = new Node3D
        {
            Name = "TradeGuildBoard",
            Position = new Vector3(-2.36f, 1.62f, RoomBuilder.D / 2 - 0.055f),
            RotationDegrees = new Vector3(0f, 180f, 0f),
        };
        _guildHost.AddChild(Props.Make("room.guild-frame"));

        // Engraved brass header caption above the four certificate slots
        _guildHost.AddChild(new Label3D
        {
            Text = "TRADE GUILD CERTIFICATES",
            Position = new Vector3(0f, 0.164f, 0.030f),
            FontSize = 32,
            PixelSize = 0.00078f,
            Modulate = new Color(0.16f, 0.11f, 0.06f),
            OutlineSize = 0,
            Shaded = true,
            DoubleSided = false,
        });

        _guildGlow = new OmniLight3D
        {
            Name = "GuildWarmGlow",
            Position = new Vector3(0f, 0.24f, 0.28f),
            LightColor = new Color(1.0f, 0.88f, 0.62f),
            LightEnergy = 0.28f,
            OmniRange = 1.65f,
            Visible = false,
            DistanceFadeEnabled = true,
            DistanceFadeBegin = 9f,
            DistanceFadeLength = 3f,
        };
        _guildHost.AddChild(_guildGlow);

        _guildHot = new Interactable
        {
            Name = "GuildBoardHot",
            Position = new Vector3(0f, 0f, 0.04f),
            CollisionLayer = 2,
            CollisionMask = 0,
            Prompt = () =>
            {
                int n = CertificationRules.EarnedCount(Sim.State);
                var next = CertificationRules.NextEligible(Sim.State);
                return next is not null
                    ? $"Trade Guild Board ({n}/4 certificates) — next: {next.ShortTitle}"
                    : $"Trade Guild Board ({n}/4 certificates)";
            },
            AltPrompt = () =>
            {
                if (CertificationRules.NextEligible(Sim.State) is not { } next) return null;
                long fee = DifficultyRules.IsGod(Sim.State) ? 0 : next.Cost;
                return fee == 0
                    ? $"Sit {next.Title} exam (waived)"
                    : $"Sit {next.Title} exam (${fee})";
            },
            OnUse = ShowGuildStatusOnPip,
            OnAlt = TrySitNextGuildExam,
        };
        _guildHot.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.96f, 0.42f, 0.12f) } });
        _guildHost.AddChild(_guildHot);

        _guildSlots.Clear();
        float[] xs = { -0.33f, -0.11f, 0.11f, 0.33f };
        for (int i = 0; i < CertificationRules.All.Count; i++)
        {
            var holder = new Node3D { Name = $"CertSlot_{i}", Position = new Vector3(xs[i], -0.018f, 0.020f) };
            _guildHost.AddChild(holder);
            _guildSlots.Add(holder);
        }

        room.AddChild(_guildHost);
        _guildSig = "";
        SyncGuildBoard();
    }

    private void ShowGuildStatusOnPip()
    {
        var s = Sim.State;
        int n = CertificationRules.EarnedCount(s);
        if (n == 0)
        {
            var next = CertificationRules.NextEligible(s);
            string hint = next is not null
                ? $" Press R here (or at Millbrook Trade Counter) to sit {next.Title} (${next.Cost})."
                : " First exam (Linecraft, $65) opens in Act 1.";
            _pip.Say($"Trade Guild Board: 0/4 diplomas earned.{hint}");
            return;
        }
        var names = CertificationRules.All.Where(c => CertificationRules.Has(s, c.Id)).Select(c => c.ShortTitle);
        var up = CertificationRules.NextEligible(s);
        string tail = up is not null ? $" Next: {up.ShortTitle} (${up.Cost}) — press R." : " Full Chartered honour achieved!";
        _pip.Say($"Trade Guild ({n}/4): {string.Join(", ", names)}.{tail}");
    }

    private void TrySitNextGuildExam()
    {
        if (CertificationRules.NextEligible(Sim.State) is not { } next)
        {
            Sfx.Play("ui.error", _player.GlobalPosition);
            _pip.Say("No further Guild exams available at your current act.");
            return;
        }
        var (ok, msg) = CertificationRules.Enrol(Sim.State, next.Id);
        if (!ok)
        {
            Sfx.Play("ui.error", _player.GlobalPosition);
            _pip.Say(msg);
            return;
        }
        Sfx.Play("ui.milestone", _guildHost is not null ? _guildHost.GlobalPosition : _player.GlobalPosition);
        if (_guildHost is not null)
        {
            Juice.ConfettiBurst(_guildHost.GlobalPosition + _guildHost.GlobalBasis.Z * 0.25f, 26);
            Juice.PopScale(_guildHost, 1.07f, 0.28f);
        }
        _pip.Say(msg);
        SyncGuildBoard();
        SyncEventDelivery();
        RefreshViews();
    }

    private void SyncGuildBoard()
    {
        if (_guildHost is null || _guildSlots.Count == 0) return;
        var s = Sim.State;
        string sig = $"{s.ActIndex}|{DifficultyRules.IsGod(s)}|{string.Join(",", s.Certifications?.Earned ?? new())}";
        if (sig == _guildSig) return;
        _guildSig = sig;

        var parchmentMat = new StandardMaterial3D { AlbedoColor = new Color(0.96f, 0.93f, 0.84f), Roughness = 0.86f };
        var borderMat = new StandardMaterial3D { AlbedoColor = new Color(0.76f, 0.60f, 0.24f), Roughness = 0.55f };
        var sealMat = new StandardMaterial3D { AlbedoColor = new Color(0.76f, 0.16f, 0.14f), Roughness = 0.50f };
        var goldMat = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.74f, 0.22f), Roughness = 0.42f };

        for (int i = 0; i < CertificationRules.All.Count && i < _guildSlots.Count; i++)
        {
            var def = CertificationRules.All[i];
            bool earned = CertificationRules.Has(s, def.Id);
            var slot = _guildSlots[i];
            foreach (Node ch in slot.GetChildren()) ch.QueueFree();

            if (earned)
            {
                slot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.166f, 0.244f, 0.003f) }, MaterialOverride = borderMat });
                slot.AddChild(new MeshInstance3D
                {
                    Position = new Vector3(0f, 0f, 0.0018f),
                    Mesh = new BoxMesh { Size = new Vector3(0.156f, 0.234f, 0.002f) },
                    MaterialOverride = parchmentMat,
                });
                slot.AddChild(new Label3D
                {
                    Text = $"DIPLOMA\n\n{def.ShortTitle.ToUpperInvariant()}",
                    Position = new Vector3(0f, 0.036f, 0.0045f),
                    FontSize = 26,
                    PixelSize = 0.00068f,
                    Modulate = new Color(0.14f, 0.11f, 0.08f),
                    OutlineSize = 0,
                    Shaded = true,
                    DoubleSided = false,
                });
                // Crimson wax seal with gold ribbon centre
                slot.AddChild(new MeshInstance3D
                {
                    Position = new Vector3(0f, -0.068f, 0.0045f),
                    RotationDegrees = new Vector3(90f, 0f, 0f),
                    Mesh = new CylinderMesh { TopRadius = 0.022f, BottomRadius = 0.024f, Height = 0.005f, RadialSegments = 12 },
                    MaterialOverride = sealMat,
                });
                slot.AddChild(new MeshInstance3D
                {
                    Position = new Vector3(0f, -0.068f, 0.0068f),
                    RotationDegrees = new Vector3(90f, 0f, 0f),
                    Mesh = new CylinderMesh { TopRadius = 0.011f, BottomRadius = 0.011f, Height = 0.003f, RadialSegments = 10 },
                    MaterialOverride = goldMat,
                });
            }
            else
            {
                bool open = s.ActIndex >= def.MinAct || DifficultyRules.IsGod(s);
                slot.AddChild(new Label3D
                {
                    Text = open ? $"{def.ShortTitle}\n${def.Cost}\n[R] Sit" : $"{def.ShortTitle}\nAct {def.MinAct}",
                    Position = new Vector3(0f, 0f, 0.0025f),
                    FontSize = 26,
                    PixelSize = 0.00072f,
                    Modulate = open ? new Color(0.88f, 0.74f, 0.36f) : new Color(0.55f, 0.62f, 0.56f),
                    OutlineSize = 0,
                    Shaded = true,
                    DoubleSided = false,
                });
            }
        }

        if (_guildGlow is not null)
            _guildGlow.Visible = CertificationRules.EarnedCount(s) > 0;
    }
}
