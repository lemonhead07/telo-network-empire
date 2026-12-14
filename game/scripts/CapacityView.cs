using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Build;
using Telo.Sim.Content;
using Telo.Sim.Net;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// Pairs and ports in the world (NET1, D80; the rules are <see cref="CapacityRules"/>).
/// <para>
/// At each street pillar or village pole-head whose cable has a pair limit or pair gain unit, a small mounting post holds the
/// real <c>net.pair-gain</c> model when fitted (or its work point when the pillar is full). Hold E with the toolbox to fit a
/// pair gain unit ($85, cheap now, slow modems) or, once the cable's augmentation project is built, to cut those lines over
/// onto clean copper and take the unit down.
/// </para>
/// <para>
/// Beside the room's line rack, a small shelf displays the exchange port cards (<c>net.card-modem</c>, <c>net.card-isdn</c>,
/// <c>net.card-dslam</c>) once each port bank is unlocked or bought.
/// </para>
/// </summary>
public partial class GameRoot
{
    private sealed record PillarUnit(CableDef Cable, Interactable Body, Node3D? UnitModel, Node3D Ghost);
    private readonly Dictionary<string, PillarUnit> _pillars = new();
    private readonly Dictionary<PortKind, Node3D> _portCardModels = new();

    private void BuildPillars()
    {
        foreach (var k in _content.Cables)
        {
            if (k.PillarPairs <= 0 && k.PairGain <= 0 && k.AugmentProject is null) continue;
            if (k.Project is not { } pid || _content.Project(pid) is not { } pd || _planet.SiteById(pd.Site) is not { } site) continue;

            var body = new Interactable { Name = $"PillarCapacity-{k.Code}", CollisionLayer = 2, CollisionMask = 0, Visible = false };
            // small galvanised mounting post beside the pillar/pole-head
            body.AddChild(new LowPoly().Box(new Vector3(0, 0.55f, 0), new Vector3(0.08f, 1.1f, 0.08f), new Color(0.62f, 0.64f, 0.66f)).Instance("Post"));

            Node3D? unit = null;
            if (Props.HasModel("net.pair-gain"))
            {
                unit = Props.Make("net.pair-gain");
                unit.Position = new Vector3(0, 1.05f, 0.05f);
                unit.Visible = false;
                body.AddChild(unit);
            }
            var ghost = new LowPoly().Box(new Vector3(0, 1.05f, 0.08f), new Vector3(0.32f, 0.42f, 0.16f), new Color(0.85f, 0.85f, 0.6f, 0.45f)).Instance("Ghost");
            ghost.Visible = false;
            body.AddChild(ghost);

            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.5f, 1.4f, 0.4f) }, Position = new Vector3(0, 0.7f, 0.05f) });

            var cable = k;
            var pu = new PillarUnit(cable, body, unit, ghost);
            body.Prompt = () => PillarPrompt(cable);
            body.CanUse = () => PillarJob(cable) is not null;
            body.HoldSeconds = () => PillarJob(cable) is { } j ? Hold(j.Minutes) : 0f;
            body.StartSound = () => "tool.clip";
            WorkPoints.Attach(body, w => w.FromModel(unit) is { Count: > 0 } at ? at : new WorkPlace[]
            {
                new(new Vector3(0, 1.15f, 0.14f), "mount"),
                new(new Vector3(0, 0.92f, 0.14f), "connect"),
            });
            body.OnUse = () => DoPillar(pu);
            AddChild(body);
            body.GlobalTransform = TownBuilder.Place(_planet, site, (float)pd.East + 1.35f, (float)pd.South);
            _pillars[cable.Id] = pu;
        }
    }

    /// <summary>Display shelf beside the line rack showing fitted/stocked exchange port cards (D80 models).</summary>
    private void BuildPortTray(Node3D room, float back)
    {
        var tray = new Node3D { Name = "ExchangePortTray", Position = new Vector3(-0.22f, 0.84f, back + 0.09f) };
        tray.AddChild(new LowPoly().Box(Vector3.Zero, new Vector3(0.62f, 0.025f, 0.16f), RoomBuilder.Wood).Instance("Shelf"));
        room.AddChild(tray);

        float[] xs = { -0.2f, 0f, 0.2f };
        for (int i = 0; i < CapacityRules.ExchangeKinds.Length; i++)
        {
            var kind = CapacityRules.ExchangeKinds[i];
            var spec = CapacityRules.Specs[kind];
            Node3D card = Props.HasModel(spec.ModelId)
                ? Props.Make(spec.ModelId)
                : new LowPoly().Box(new Vector3(0, 0.03f, 0), new Vector3(0.16f, 0.05f, 0.12f), new Color(0.15f, 0.45f, 0.25f)).Instance(spec.ModelId);
            card.Position = new Vector3(xs[i], 0.015f, 0);
            card.Scale = new Vector3(0.55f, 0.55f, 0.55f);
            card.Visible = false;
            tray.AddChild(card);
            _portCardModels[kind] = card;
        }
    }

    private (int Minutes, bool CutOver)? PillarJob(CableDef k)
    {
        var s = Sim.State;
        if (CapacityRules.NeedsCutOver(s, _content, k))
            return (KitOnSite() & CapacityRules.CutOverNeeds) == CapacityRules.CutOverNeeds ? (CapacityRules.CutOverMinutes, true) : null;
        if (CapacityRules.IsFull(s, _content, k) && CapacityRules.CanFitPairGain(s, _content, k))
            return (KitOnSite() & CapacityRules.PairGainNeeds) == CapacityRules.PairGainNeeds ? (CapacityRules.PairGainMinutes, false) : null;
        return null;
    }

    private string PillarPrompt(CableDef k)
    {
        var s = Sim.State;
        int used = CapacityRules.UsedPairs(s, _content, k), cap = CapacityRules.PairCapacity(s, k);
        if (CapacityRules.NeedsCutOver(s, _content, k))
            return (KitOnSite() & CapacityRules.CutOverNeeds) == CapacityRules.CutOverNeeds
                ? $"{k.Name} pillar ({used}/{cap} pairs): hold E to cut over pair-gained lines onto the new copper ({CapacityRules.CutOverMinutes} min)"
                : $"{k.Name} pillar: new copper is up. Bring the toolbox to cut the pair-gained lines over";
        if (CapacityRules.IsFull(s, _content, k) && CapacityRules.CanFitPairGain(s, _content, k))
            return (KitOnSite() & CapacityRules.PairGainNeeds) == CapacityRules.PairGainNeeds
                ? $"{k.Name} pillar is FULL ({used}/{cap} pairs): hold E to fit a pair gain unit (${CapacityRules.PairGainPrice}, {CapacityRules.PairGainMinutes} min) — or build the cable augmentation"
                : $"{k.Name} pillar is FULL ({used}/{cap} pairs): bring the toolbox to fit a pair gain unit (${CapacityRules.PairGainPrice}), or augment the cable";
        string state = CapacityRules.IsAugmented(s, k) ? "augmented, clean copper"
            : s.PairGainUnits.GetValueOrDefault(k.Id) > 0 || k.PairGain > 0 ? "pair gain fitted (caps fast modems)"
            : "clean copper";
        return $"{k.Name} pillar: {used}/{cap} pairs ({state})";
    }

    private void DoPillar(PillarUnit pu)
    {
        var s = Sim.State;
        if (PillarJob(pu.Cable) is not { } job) return;
        var at = pu.Body.GlobalPosition;
        if (job.CutOver)
        {
            if (!CapacityRules.CutOverCable(s, _content, pu.Cable, KitOnSite())) return;
            Worked(CapacityRules.CutOverMinutes);
            Sfx.Play("sw.jumper.in", at);
            _pip.Once("cutover");
        }
        else
        {
            if (!CapacityRules.FitPairGain(s, _content, pu.Cable, KitOnSite())) return;
            Worked(CapacityRules.PairGainMinutes);
            Sfx.Play("tool.screw", at);
            _pip.Once("pairgain");
        }
        WatchPillars();
    }

    private void WatchPillars()
    {
        var s = Sim.State;
        foreach (var pu in _pillars.Values)
        {
            bool arrived = SwitchRules.Arrived(s, pu.Cable);
            bool hasPg = !s.CutOver.Contains(pu.Cable.Id) && (s.PairGainUnits.GetValueOrDefault(pu.Cable.Id) > 0 || pu.Cable.PairGain > 0);
            bool full = arrived && CapacityRules.IsFull(s, _content, pu.Cable) && CapacityRules.CanFitPairGain(s, _content, pu.Cable);
            pu.Body.Visible = arrived && (hasPg || full || CapacityRules.IsAugmented(s, pu.Cable));
            if (pu.UnitModel is not null) pu.UnitModel.Visible = hasPg;
            pu.Ghost.Visible = !hasPg && full;
        }
        foreach (var (kind, card) in _portCardModels)
            card.Visible = CapacityRules.PortUnlocked(s, _content, kind) || s.PortCardsStock.GetValueOrDefault(kind) > 0;
    }
}
