using Godot;
using Telo.Game.Audio;
using Telo.Game.World;
using Telo.Sim.Content;
using Telo.Sim.Net;

namespace Telo.Game;

/// <summary>
/// Street faults (FX1; the rules are <see cref="StreetFaults"/>). In the world: a joint pit on the pavement in front of the
/// first house of each terminal of every landed cable, its iron lid stencilled with the pairs it serves ("CL 5–8"). On a
/// cable with a wet joint, hold E on a pit to lift the lid and test each way: PIP's phone says which side reads wet, and the
/// lid stays up so you can see which pits you've done. In the wet one the sleeve sits in water: hold E with the toolbox by
/// you to re-make it, then again to test it each way, and the street comes back on. The frame's test set gives the distance
/// (<see cref="SwitchboardStation"/>); the line plan pins the dead homes.
/// </summary>
public partial class GameRoot
{
    private sealed record JointPit(CableDef Cable, int Terminal, Interactable Body, Node3D Lid, Node3D Water, Node3D Sleeve, Node3D EarthStrap);
    /// <summary>Every joint pit by its place id ("joint:cable-cl:1"); the autoplay presses these too.</summary>
    private readonly Dictionary<string, JointPit> _joints = new();

    /// <summary>The pavement stands a little above the ground it's laid on: the pit's rim sits just proud of it.</summary>
    private const float PitLift = 0.04f;

    private void BuildJoints()
    {
        var iron = new Color(0.26f, 0.28f, 0.27f);
        var concrete = new Color(0.62f, 0.61f, 0.58f);
        foreach (var k in _content.Cables)
            for (int t = 0; t < StreetFaults.Terminals(k); t++)
            {
                if (Telo.Sim.Act.Places.JointLot(_content, k.Id, t) is not { } lotId || !_content.Lots.TryGetValue(lotId, out var lot)
                    || _planet.SiteById(lot.Site) is not { } site) continue;
                var (east, south) = PitSpot(lot);
                var body = new Interactable { Name = $"JointPit-{k.Code}-{t}", CollisionLayer = 2, CollisionMask = 0, Visible = false };
                body.AddChild(new LowPoly()
                    .Box(new Vector3(0.0f, 0.06f, 0), new Vector3(0.8f, 0.12f, 0.6f), concrete)                    // the pit's rim, just proud of the pavement
                    .Box(new Vector3(0, 0.122f, 0), new Vector3(0.66f, 0.006f, 0.46f), new Color(0.08f, 0.08f, 0.07f))   // the dark inside, seen with the lid up
                    .Instance("Pit").MadeOf("concrete"));
                var sleeve = new LowPoly().Box(new Vector3(0, 0.14f, 0), new Vector3(0.42f, 0.05f, 0.06f), new Color(0.1f, 0.1f, 0.1f))   // the joint's sleeve
                    .Box(new Vector3(-0.3f, 0.132f, 0), new Vector3(0.18f, 0.03f, 0.04f), new Color(0.15f, 0.13f, 0.1f))
                    .Box(new Vector3(0.3f, 0.132f, 0), new Vector3(0.18f, 0.03f, 0.04f), new Color(0.15f, 0.13f, 0.1f)).Instance("Sleeve");
                sleeve.Visible = false;
                body.AddChild(sleeve);
                var water = new LowPoly().Box(new Vector3(0, 0.138f, 0), new Vector3(0.64f, 0.004f, 0.44f), new Color(0.3f, 0.4f, 0.44f)).Instance("Water");
                water.Visible = false;
                body.AddChild(water);
                var earthStrap = new LowPoly()
                    .Box(new Vector3(0.0f, 0.146f, 0.11f), new Vector3(0.46f, 0.016f, 0.032f), new Color(0.24f, 0.74f, 0.28f))
                    .Box(new Vector3(-0.20f, 0.156f, 0.11f), new Vector3(0.04f, 0.030f, 0.04f), new Color(0.84f, 0.67f, 0.26f))
                    .Instance("EarthStrap");
                earthStrap.Visible = false;
                body.AddChild(earthStrap);
                // the lid hinges on its back edge, so lifted it stands up behind the hole and still shows its stencil
                var lid = new Node3D { Name = "Lid", Position = new Vector3(0, 0.12f, -0.24f) };
                lid.AddChild(new LowPoly().Box(new Vector3(0, 0.006f, 0.24f), new Vector3(0.68f, 0.012f, 0.48f), iron)
                    .Box(new Vector3(-0.26f, 0.014f, 0.24f), new Vector3(0.06f, 0.006f, 0.1f), new Color(0.18f, 0.19f, 0.18f)).Instance());   // the lifting keyhole
                lid.AddChild(new Label3D
                {
                    Text = $"TELEPHONES\n{StreetFaults.PitName(k, t)}", Position = new Vector3(0.04f, 0.0135f, 0.24f), Rotation = new Vector3(-Mathf.Pi / 2, Mathf.Pi, 0),
                    FontSize = 40, PixelSize = 0.0018f, Modulate = new Color(0.5f, 0.52f, 0.48f), OutlineSize = 0, Shaded = true,
                });
                body.AddChild(lid);
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.8f, 0.3f, 0.6f) }, Position = new Vector3(0, 0.15f, 0) });
                int term = t;
                var pit = new JointPit(k, term, body, lid, water, sleeve, earthStrap);
                body.Prompt = () => JointPrompt(pit);
                body.CanUse = () => JointJob(pit) is not null;
                body.HoldSeconds = () => JointJob(pit) is { } j ? Hold(j.Minutes) * (float)Telo.Sim.Town.CertificationRules.FaultHoldMultiplier(Sim.State) : 0f;
                body.StartSound = () => "tool.clip";
                // no bar (HO1): the lid levered up at its keyhole and the test set clipped on each way; the sleeve cut off, the pairs
                // taped, a new sleeve set over; then the test set each way again
                WorkPoints.Attach(body, _ => Sim.State.StreetFault switch
                {
                    { } f when !f.Opened.Contains(term) => new WorkPlace[]
                        { new(new Vector3(-0.26f, 0.15f, 0), "lift"), new(new Vector3(-0.3f, 0.17f, 0), "clip"), new(new Vector3(0.3f, 0.17f, 0), "clip") },
                    { Remade: false } => new WorkPlace[]
                        { new(new Vector3(0, 0.18f, 0), "cut"), new(new Vector3(-0.14f, 0.17f, 0), "tape"), new(new Vector3(0.14f, 0.17f, 0), "tape"), new(new Vector3(0, 0.18f, 0), "place") },
                    _ => new WorkPlace[] { new(new Vector3(-0.3f, 0.17f, 0), "check"), new(new Vector3(0.3f, 0.17f, 0), "check") },
                });
                body.OnUse = () => DoJoint(pit);
                AddChild(body);
                body.GlobalTransform = TownBuilder.Place(_planet, site, east, south, (float)lot.Yaw, PitLift);
                _joints[Telo.Sim.Act.Places.Joint(k.Id, term)] = pit;
            }
    }

    /// <summary>On the pavement in front of the house, the far side from its drive (local z runs to the street, yaw 0 faces south).</summary>
    private static (float East, float South) PitSpot(LotDef lot)
    {
        int es = Mathf.Abs(Mathf.Wrap((float)lot.Yaw, -180f, 180f)) < 90 ? 1 : -1;
        float x = 2.2f, z = 9f;
        if (TownBuilder.StreetOf(lot) is { } street)
        {
            bool facingSouth = es == 1;
            float zStreet = facingSouth ? street.At - (float)lot.South : (float)lot.South - street.At;
            z = zStreet - TownBuilder.StreetHalfWidth - TownBuilder.PavementWidth * 0.5f;
            x = -TownBuilder.DriveSide(lot, facingSouth, street) * 2.2f;
        }
        return ((float)lot.East + es * x, (float)lot.South + es * z);
    }

    /// <summary>What holding E does at this pit now: lift and test, re-make the joint, or prove it (null: nothing to do here).</summary>
    private (int Minutes, string Verb)? JointJob(JointPit p)
    {
        var s = Sim.State;
        if (s.StreetFault is not { } f || f.CableId != p.Cable.Id) return null;
        if (!f.Opened.Contains(p.Terminal)) return (StreetFaults.OpenMinutes, "lift the lid and test each way");
        if (p.Terminal != f.Terminal) return null;
        if (!f.Remade) return StreetFaults.RemakeBlocked(s, KitOnSite()) is null ? (StreetFaults.RemakeMinutes, StreetFaults.RemakeVerb(f.Kind).ToLowerInvariant()) : null;
        return (StreetFaults.ProveMinutes, "test it each way");
    }

    private string JointPrompt(JointPit p)
    {
        var s = Sim.State;
        string name = $"Joint pit {StreetFaults.PitName(p.Cable, p.Terminal)}";
        if (s.StreetFault is not { } f || f.CableId != p.Cable.Id) return $"{name}: a jointed cable under an iron lid. Dry, as far as anyone knows";
        if (JointJob(p) is { } j) return $"{name}: hold E to {j.Verb} ({j.Minutes} minutes)";
        if (StreetFaults.Said(s, p.Cable.Id, p.Terminal) is { } side && side != JointSide.Here) return $"{name}: {StreetFaults.SideWords(side, f.Kind)}";
        return $"{name}: {StreetFaults.SideWords(JointSide.Here, f.Kind)}. Fix it: bring the toolbox";
    }

    private void DoJoint(JointPit p)
    {
        var s = Sim.State;
        if (JointJob(p) is not { } j) return;
        var at = p.Body.GlobalPosition;
        var kind = s.StreetFault?.Kind ?? Telo.Sim.World.StreetFaultKind.WetJoint;
        Worked(j.Minutes);   // held work passes its minutes when done (TIME2)
        if (s.StreetFault is { } f && !f.Opened.Contains(p.Terminal))
        {
            var side = StreetFaults.OpenPit(s, p.Cable.Id, p.Terminal);
            Sfx.Play(side == JointSide.Here ? "sw.test.bad" : "sw.test.ok", at);
            if (side == JointSide.Here && kind is Telo.Sim.World.StreetFaultKind.OpenCircuit or Telo.Sim.World.StreetFaultKind.ShortCircuit)
                Juice.Sparks(at + Vector3.Up * 0.25f, Vector3.Up, 14, new Color(1f, 0.8f, 0.22f), big: true);
            _pip.Once("sectionalise");
            if (side == JointSide.Here) _pip.Once("joint");
            string tdr = Telo.Sim.Town.GearRules.Has(s, "gear.tdr") ? $" [TDR {StreetFaults.PitM(_content, p.Cable, f.Terminal):0} m]" : "";
            _pip.Say($"Pit {StreetFaults.PitName(p.Cable, p.Terminal)}: {StreetFaults.SideWords(side!.Value, kind)}.{tdr}");
        }
        else if (s.StreetFault is { Remade: false }) { if (StreetFaults.Remake(s, KitOnSite())) Sfx.Play("tool.screw", at); }
        else if (StreetFaults.Prove(s, _content)) { Sfx.Play("sw.test.ok", at); _pip.Once("proved"); }
        WatchJoints();
    }

    /// <summary>The slow tick: pits show once their cable is landed; a lifted lid stays up until the fault's fixed; distinct visual per fault kind.</summary>
    private void WatchJoints()
    {
        var s = Sim.State;
        foreach (var p in _joints.Values)
        {
            p.Body.Visible = SwitchRules.IsLanded(s, p.Cable);
            bool onIt = s.StreetFault is { } f && f.CableId == p.Cable.Id;
            bool open = onIt && s.StreetFault!.Opened.Contains(p.Terminal);
            bool here = open && p.Terminal == s.StreetFault!.Terminal;
            var kind = s.StreetFault?.Kind ?? Telo.Sim.World.StreetFaultKind.WetJoint;
            bool unfixed = here && !s.StreetFault!.Remade;
            p.Lid.Rotation = new Vector3(open ? -1.75f : 0, 0, 0);
            p.Sleeve.Visible = open;
            p.Water.Visible = unfixed && kind == Telo.Sim.World.StreetFaultKind.WetJoint;
            p.EarthStrap.Visible = unfixed && kind == Telo.Sim.World.StreetFaultKind.EarthLeak;
        }
    }
}
