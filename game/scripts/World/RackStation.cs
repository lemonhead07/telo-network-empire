using Godot;
using Telo.Game.Audio;
using Telo.Sim.Net;
using Telo.Sim.World;

namespace Telo.Game.World;

/// <summary>
/// Interactive 42U Core Rack station in Halden's Hall (DC3, DATA_CENTRE_DESIGN.md §4).
/// Worked standing in front of <c>dc.rack-42u</c> under the crosshair (D51: no lean-in, no floating GUI).
/// Mounts real <c>dc.box-*</c> models at exact rack U slots, vertical A/B <c>dc.pdu</c> power strips,
/// <c>dc.trolley</c> with <c>dc.fibre-pen</c> and <c>dc.test-plug</c>, real curved 3D patch leads
/// (tidy side-channel dressed vs draped front spaghetti), glowing per-port status LEDs, and live
/// Bring It Up + Sunday Generator Test breakers.
/// </summary>
public partial class RackStation : Node3D
{
    public const float UnitM = 0.04445f;
    public const float RailY0 = 0.10f;
    public const float RailFrontZ = 0.40f;

    private readonly Node3D _dynamic = new() { Name = "RackDynamic" };
    private readonly StandardMaterial3D _ledGreen, _ledAmber, _ledTwoTone, _ledOff, _ledRed;
    private readonly StandardMaterial3D _cableCopper, _cableFibre, _cablePowerA, _cablePowerB;
    private RackState? _rack;
    private Action<string>? _say;
    private Action? _onChanged;

    // In-hand station state (lightweight, non-saved interaction state)
    private (string BoxId, int Port)? _pendingFrom;
    private bool _dressLeads = true;
    private bool _holdingPen;
    private bool _holdingPlug;
    private double _blinkTime;

    public RackStation()
    {
        Name = "CoreRackStation";
        _ledGreen = Glow(new Color(0.22f, 0.98f, 0.35f), 2.8f);
        _ledAmber = Glow(new Color(1.00f, 0.68f, 0.12f), 2.6f);
        _ledTwoTone = Glow(new Color(0.25f, 0.85f, 1.00f), 2.8f);
        _ledRed = Glow(new Color(0.98f, 0.22f, 0.18f), 2.4f);
        _ledOff = new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.13f, 0.14f), Roughness = 0.7f };

        _cableCopper = CableMat(new Color(0.16f, 0.44f, 0.92f));
        _cableFibre = CableMat(new Color(0.96f, 0.82f, 0.12f));
        _cablePowerA = CableMat(new Color(0.84f, 0.16f, 0.14f));
        _cablePowerB = CableMat(new Color(0.14f, 0.16f, 0.20f));

        // Base 42U rack frame + twin vertical 0U PDUs (Power A left, Power B right)
        AddChild(Props.Make("dc.rack-42u"));
        var pduA = Props.Make("dc.pdu"); pduA.Name = "PduA"; pduA.Position = new Vector3(-0.268f, 0.10f, 0.42f); AddChild(pduA);
        var pduB = Props.Make("dc.pdu"); pduB.Name = "PduB"; pduB.Position = new Vector3(0.268f, 0.10f, 0.42f); AddChild(pduB);

        // Side cable-management arms + PDU A/B badges on the front frame posts
        AddSign("PWR A", new Vector3(-0.268f, 1.94f, 0.506f), new Color(0.95f, 0.32f, 0.28f));
        AddSign("PWR B", new Vector3(0.268f, 1.94f, 0.506f), new Color(0.45f, 0.72f, 1.00f));

        // Kit trolley right beside the rack (boxes, reels, fibre pen, loopback test plug)
        var trolley = new Node3D { Name = "KitTrolley", Position = new Vector3(0.96f, 0, 0.24f), RotationDegrees = new Vector3(0, -24, 0) };
        trolley.AddChild(Props.Make("dc.trolley"));
        var pen = Props.Make("dc.fibre-pen"); pen.Position = new Vector3(-0.22f, 0.98f, 0.12f); pen.RotationDegrees = new Vector3(0, 18, 90); trolley.AddChild(pen);
        var plug = Props.Make("dc.test-plug"); plug.Position = new Vector3(0.20f, 0.98f, 0.14f); trolley.AddChild(plug);
        AddChild(trolley);

        // Trolley interactables (D51: click physical tools on the trolley)
        var penSpot = Spot("FibrePenSpot", new Vector3(0.84f, 1.02f, 0.34f), new Vector3(0.26f, 0.18f, 0.24f));
        penSpot.Prompt = () => _holdingPen ? "Put down the fibre cleaning pen" : "Pick up the fibre cleaning pen (clean yellow fibre ports before patching)";
        penSpot.OnUse = () => { _holdingPen = !_holdingPen; _holdingPlug = false; _pendingFrom = null; _say?.Invoke(_holdingPen ? "Holding the fibre pen — click any yellow fibre port to clean it." : "Fibre pen back on the trolley."); };
        AddChild(penSpot);

        var plugSpot = Spot("TestPlugSpot", new Vector3(1.14f, 1.02f, 0.26f), new Vector3(0.26f, 0.18f, 0.24f));
        plugSpot.Prompt = () => _holdingPlug ? "Put down the loopback test plug" : "Pick up the loopback test plug (reads who is on the far end of any port)";
        plugSpot.OnUse = () => { _holdingPlug = !_holdingPlug; _holdingPen = false; _pendingFrom = null; _say?.Invoke(_holdingPlug ? "Holding the loopback test plug — click any rack port to test it." : "Test plug back on the trolley."); };
        AddChild(plugSpot);

        var dressSpot = Spot("LeadModeSpot", new Vector3(0.96f, 0.56f, 0.28f), new Vector3(0.55f, 0.28f, 0.36f));
        dressSpot.Prompt = () => _dressLeads
            ? "Patch leads: TIDY (routed through side cable arms). Press E to quick-plug straight across (spaghetti)"
            : "Patch leads: QUICK-PLUG (spaghetti across front). Press E to switch back to tidy side routing";
        dressSpot.OnUse = () => { _dressLeads = !_dressLeads; _say?.Invoke(_dressLeads ? "Patching neatly through the side cable arms." : "Quick-plugging straight across the front — faster now, messier later."); };
        AddChild(dressSpot);

        // PDU Breakers: Bring It Up + Sunday Generator Test
        var breaker = Spot("BringItUpBreaker", new Vector3(0.32f, 1.46f, 0.45f), new Vector3(0.14f, 0.22f, 0.14f));
        breaker.Prompt = () => _rack is null ? "" : _rack.Powered ? "PDU Main Breaker: ON (press E to power down rack)" : "BRING IT UP — throw the PDU main breaker";
        breaker.OnUse = () =>
        {
            if (_rack is null) return;
            _rack.Powered = !_rack.Powered;
            var bAt = breaker.GlobalPosition;
            Sfx.Play("switch.throw.big", bAt);
            Juice.Sparks(bAt, GlobalBasis.Z, 22, _rack.Powered ? new Color(0.58f, 0.94f, 1.0f) : new Color(1.0f, 0.62f, 0.25f), big: true);
            Juice.ArcFlash(bAt + GlobalBasis.Z * 0.12f, _rack.Powered ? new Color(0.35f, 0.92f, 1.0f) : new Color(1.0f, 0.48f, 0.2f), 5.8f, 0.28f, 8f);
            Juice.RingPulse(bAt + GlobalBasis.Z * 0.08f, _rack.Powered ? new Color(0.22f, 0.98f, 0.56f) : new Color(1.0f, 0.36f, 0.22f), 1.4f, 0.55f, GlobalBasis.Z);
            Juice.PunchShake(0.1f, 0.2f);
            if (_rack.Powered) Juice.Hitstop(0.045f);
            _say?.Invoke(_rack.Powered ? "Core rack powered up. Watch the port lamps." : "Core rack powered down.");
            Rebuild();
            _onChanged?.Invoke();
        };
        AddChild(breaker);

        var genTest = Spot("GeneratorTestSwitch", new Vector3(-0.32f, 1.46f, 0.45f), new Vector3(0.14f, 0.22f, 0.14f));
        genTest.Prompt = () => _rack is null ? "" : _rack.GeneratorTestActive
            ? "SUNDAY GENERATOR TEST ACTIVE — press E to restore grid mains"
            : "Pull mains for Sunday Generator Test (single-fed boxes will go dark!)";
        genTest.OnUse = () =>
        {
            if (_rack is null) return;
            bool next = !_rack.GeneratorTestActive;
            var dark = RackRules.RunGeneratorTest(_rack, next);
            var gAt = genTest.GlobalPosition;
            Sfx.Play("switch.throw.big", gAt);
            Juice.Sparks(gAt, GlobalBasis.Z, 18, dark.Count == 0 ? new Color(0.42f, 0.98f, 0.62f) : new Color(1.0f, 0.42f, 0.20f), big: true);
            Juice.ArcFlash(gAt + GlobalBasis.Z * 0.12f, dark.Count == 0 ? new Color(0.3f, 0.95f, 0.5f) : new Color(1.0f, 0.32f, 0.18f), 5.2f, 0.26f, 7f);
            Juice.PunchShake(0.09f, 0.18f);
            _say?.Invoke(next
                ? (dark.Count == 0 ? "Generator caught cleanly — every box stayed lit on B power!" : $"Mains off! {dark.Count} single-fed box{(dark.Count == 1 ? "" : "es")} went dark without a B feed.")
                : "Grid mains restored.");
            Rebuild();
            _onChanged?.Invoke();
        };
        AddChild(genTest);

        AddChild(_dynamic);
    }

    public override void _Process(double delta)
    {
        _blinkTime += delta;
        bool alt = ((int)(_blinkTime * 2.4)) % 2 == 0;
        _ledTwoTone.AlbedoColor = alt ? new Color(0.20f, 0.85f, 1.00f) : new Color(1.00f, 0.45f, 0.10f);
        _ledTwoTone.Emission = _ledTwoTone.AlbedoColor;
    }

    public void Bind(RackState rack, Action<string> say, Action onChanged)
    {
        _rack = rack;
        _say = say;
        _onChanged = onChanged;
        Rebuild();
    }

    public void Rebuild()
    {
        foreach (var c in _dynamic.GetChildren()) { _dynamic.RemoveChild(c); c.QueueFree(); }
        if (_rack is null) return;

        // Status plate on rack top showing heat, spaghetti count, and generator test state
        string status = _rack.GeneratorTestActive
            ? $"GEN TEST  ·  {RackRules.RackTempC(_rack)}°C"
            : $"{_rack.Name}  ·  {RackRules.RackTempC(_rack)}°C  ·  {RackRules.SpaghettiCount(_rack)} UNDRESSED";
        AddDynamicSign(status, new Vector3(0, 2.02f, 0.51f), _rack.GeneratorTestActive ? new Color(1f, 0.55f, 0.18f) : new Color(0.82f, 0.94f, 0.86f), 0.0018f);

        // 1. Mount each RackBox model + port LEDs + interactive ports + power feed indicators
        foreach (var box in _rack.Boxes)
        {
            float y = SlotY(box.Unit);
            float h = box.HeightU * UnitM;
            string propId = box.Kind switch
            {
                RackBoxKind.Router => "dc.box-router",
                RackBoxKind.Switch => "dc.box-switch",
                RackBoxKind.FibreTray => "dc.box-fibretray",
                _ => "dc.box-patch",
            };
            var model = Props.Make(propId);
            model.Name = $"Box-{box.Id}";
            float sagZ = box.Screws < 4 ? 0.015f : 0f;
            float sagRot = box.Screws < 4 ? -3.5f : 0f;
            model.Position = new Vector3(0, y, RailFrontZ + sagZ);
            model.RotationDegrees = new Vector3(sagRot, 0, 0);
            _dynamic.AddChild(model);

            bool powered = RackRules.IsBoxPowered(_rack, box);
            // Box nameplate + A/B power badge (sized cleanly inside 19-inch rails, z = 0.445f in front of bezel)
            string pwrTag = !RackRules.NeedsPower(box.Kind) ? "" : (box.PowerA && box.PowerB ? " [A+B]" : box.PowerA ? " [A ONLY]" : box.PowerB ? " [B ONLY]" : " [NO PWR]");
            AddDynamicSign($"{box.Label}{pwrTag}", new Vector3(0, y + h + 0.014f, RailFrontZ + 0.045f),
                !powered ? new Color(0.95f, 0.30f, 0.25f) : (RackRules.NeedsPower(box.Kind) && !(box.PowerA && box.PowerB) ? new Color(1f, 0.78f, 0.22f) : new Color(0.94f, 0.94f, 0.90f)),
                0.00072f);

            // Power feed cords to PDU A (left) and PDU B (right) + clickable power-feed spot if missing A or B
            if (RackRules.NeedsPower(box.Kind))
            {
                if (box.PowerA) DrawLead(new Vector3(-0.225f, y + h * 0.5f, RailFrontZ + 0.01f), new Vector3(-0.265f, y + h * 0.5f, 0.43f), _cablePowerA, dressed: true, sideX: -0.255f);
                if (box.PowerB) DrawLead(new Vector3(0.225f, y + h * 0.5f, RailFrontZ + 0.01f), new Vector3(0.265f, y + h * 0.5f, 0.43f), _cablePowerB, dressed: true, sideX: 0.255f);
                if (!box.PowerA || !box.PowerB)
                {
                    bool needB = box.PowerA;
                    var pwrSpot = Spot($"Power-{box.Id}", new Vector3(needB ? 0.25f : -0.25f, y + h * 0.5f, RailFrontZ + 0.02f), new Vector3(0.08f, h + 0.02f, 0.08f));
                    pwrSpot.Prompt = () => $"Plug Power {(needB ? "B" : "A")} lead into {box.Label} (for generator redundancy)";
                    pwrSpot.OnUse = () =>
                    {
                        if (RackRules.ConnectPower(_rack, box.Id, needB))
                        {
                            Sfx.Play("tool.clip", pwrSpot.GlobalPosition);
                            Juice.Sparks(pwrSpot.GlobalPosition, GlobalBasis.Z, 10, new Color(0.58f, 0.94f, 1.0f));
                            Juice.ArcFlash(pwrSpot.GlobalPosition + GlobalBasis.Z * 0.06f, new Color(0.4f, 0.9f, 1.0f), 2.4f, 0.16f, 2.5f);
                            _say?.Invoke($"Plugged Power {(needB ? "B" : "A")} into {box.Label} — now dual-fed.");
                            Rebuild(); _onChanged?.Invoke();
                        }
                    };
                    _dynamic.AddChild(pwrSpot);
                }
            }

            // Per-port LEDs + clickable interactables
            for (int i = 0; i < box.Ports.Count; i++)
            {
                var port = box.Ports[i];
                var pPos = PortPos(box, i);
                var lamp = RackRules.PortLamp(_rack, box, i);
                var led = new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.014f, 0.010f, 0.008f) },
                    Position = pPos + new Vector3(0, 0.015f, 0.004f),
                    MaterialOverride = lamp switch
                    {
                        LampState.Green => _ledGreen,
                        LampState.Amber => _ledAmber,
                        LampState.TwoTone => _ledTwoTone,
                        _ => !powered && RackRules.NeedsPower(box.Kind) ? _ledRed : _ledOff,
                    },
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                _dynamic.AddChild(led);

                int idx = i;
                var spot = Spot($"Port-{box.Id}-{idx}", pPos, new Vector3(0.044f, 0.036f, 0.04f));
                spot.Prompt = () => PortPrompt(box, idx);
                spot.OnUse = () => ClickPort(box, idx, spot.GlobalPosition);
                spot.AltPrompt = () => PortAltPrompt(box, idx);
                spot.OnAlt = () => AltPort(box, idx, spot.GlobalPosition);
                _dynamic.AddChild(spot);
            }
        }

        // 2. Draw every patch lead as a real 3D cable mesh (dressed through side channels vs draped front spaghetti!)
        int leadIdx = 0;
        foreach (var lead in _rack.Leads)
        {
            var b1 = _rack.Boxes.FirstOrDefault(b => b.Id == lead.FromBoxId);
            var b2 = _rack.Boxes.FirstOrDefault(b => b.Id == lead.ToBoxId);
            if (b1 is null || b2 is null) continue;
            var a = PortPos(b1, lead.FromPort);
            var b = PortPos(b2, lead.ToPort);
            var mat = lead.Kind == LeadKind.Fibre ? _cableFibre : _cableCopper;
            float sideX = (leadIdx % 2 == 0 ? -0.238f : 0.238f) + (leadIdx % 3 - 1) * 0.006f;
            DrawLead(a, b, mat, lead.Dressed, sideX, lead.Loose ? 0.03f : 0f);
            leadIdx++;
        }
    }

    private string PortPrompt(RackBox box, int portIdx)
    {
        if (_rack is null) return "";
        var p = box.Ports[portIdx];
        var lead = RackRules.LeadAt(_rack, box.Id, portIdx);
        var lamp = RackRules.PortLamp(_rack, box, portIdx);
        string state = lamp switch { LampState.Green => "GREEN", LampState.Amber => "AMBER", LampState.TwoTone => "CROSSED (two-tone)", _ => "OFF" };

        if (_holdingPen)
            return box.Kind == RackBoxKind.FibreTray ? $"Clean fibre port {p.Label} with cleaning pen" : $"{box.Label} / {p.Label} ({state}) — copper port, no fibre pen needed";
        if (_holdingPlug)
            return $"Test {box.Label} / {p.Label} with loopback plug ({state})";
        if (_pendingFrom is { } from)
        {
            if (from.BoxId == box.Id && from.Port == portIdx) return $"Cancel patch from {p.Label}";
            return lead is null
                ? $"Patch {(_dressLeads ? "neatly" : "straight across")} to {box.Label} / {p.Label}"
                : $"{box.Label} / {p.Label} already patched ({state})";
        }
        if (lead is not null)
        {
            if (lead.Loose) return $"Reseat loose lead on {box.Label} / {p.Label}";
            return $"Unpatch {(lead.Kind == LeadKind.Fibre ? "yellow fibre" : "blue copper")} lead on {box.Label} / {p.Label} ({state}{(lead.Dressed ? ", tidy" : ", SPAGHETTI")})";
        }
        string cleanHint = box.Kind == RackBoxKind.FibreTray && !p.Cleaned ? " [dusty — clean first]" : "";
        return $"Start patch lead at {box.Label} / {p.Label}{cleanHint}";
    }

    private string? PortAltPrompt(RackBox box, int portIdx)
    {
        if (_rack is null) return null;
        if (RackRules.PortLamp(_rack, box, portIdx) == LampState.TwoTone)
            return $"Re-label port sticker to match wrong cable (chaos bodge — fast now, lies to next tech)";
        var lead = RackRules.LeadAt(_rack, box.Id, portIdx);
        if (lead is { Dressed: false }) return "Dress this spaghetti lead neatly through the side cable arms";
        if (box.Screws < 4) return $"Fasten loose mounting screw on {box.Label} ({box.Screws}/4)";
        return null;
    }

    private void ClickPort(RackBox box, int portIdx, Vector3 at)
    {
        if (_rack is null) return;
        var p = box.Ports[portIdx];
        if (_holdingPen)
        {
            if (box.Kind == RackBoxKind.FibreTray)
            {
                RackRules.CleanPort(_rack, box.Id, portIdx);
                Sfx.Play("tool.clip", at);
                _say?.Invoke($"Cleaned fibre port {p.Label} — click.");
                Rebuild(); _onChanged?.Invoke();
            }
            return;
        }
        if (_holdingPlug)
        {
            Sfx.Play("tone.ok", at);
            var lamp = RackRules.PortLamp(_rack, box, portIdx);
            string msg = p.DeadModule ? $"Loopback FAILED inside {box.Label} / {p.Label} — dead module!"
                : lamp == LampState.TwoTone ? $"Test plug on {p.Label}: hearing the WRONG far end (crossed patch!)."
                : lamp == LampState.Amber ? $"Test plug on {p.Label}: amber errors — check fibre cleanliness or swap lead."
                : lamp == LampState.Green ? $"Test plug on {p.Label}: steady green — clean link."
                : $"Test plug on {p.Label}: dead — check power, loose lead, or far end.";
            _say?.Invoke(msg);
            return;
        }

        var existing = RackRules.LeadAt(_rack, box.Id, portIdx);
        if (_pendingFrom is { } from)
        {
            if (from.BoxId == box.Id && from.Port == portIdx) { _pendingFrom = null; return; }
            if (existing is not null) return;
            var fromBox = _rack.Boxes.FirstOrDefault(b => b.Id == from.BoxId);
            var kind = (fromBox?.Kind == RackBoxKind.FibreTray || box.Kind == RackBoxKind.FibreTray) ? LeadKind.Fibre : LeadKind.Copper;
            var created = RackRules.Patch(_rack, from.BoxId, from.Port, box.Id, portIdx, kind, _dressLeads);
            _pendingFrom = null;
            if (created is not null)
            {
                Sfx.Play("tool.clip", at);
                Juice.Sparks(at, GlobalBasis.Z, created.DirtyFibre ? 12 : 7, created.DirtyFibre ? new Color(1.0f, 0.72f, 0.18f) : new Color(0.35f, 0.98f, 0.62f));
                if (created.DirtyFibre) _say?.Invoke("Amber flicker! Dirty fibre end — use the yellow fibre pen on the trolley.");
                else if (!created.Dressed) _say?.Invoke("Quick-plugged straight across the front. Works today — adds to spaghetti.");
                else _say?.Invoke("Patched and dressed neatly through the side cable arms.");
                Rebuild(); _onChanged?.Invoke();
            }
            return;
        }

        if (existing is not null)
        {
            if (existing.Loose) { RackRules.ReseatLead(_rack, existing.Id); Sfx.Play("tool.clip", at); _say?.Invoke("Pushed loose lead home."); }
            else { RackRules.Unpatch(_rack, existing.Id); Sfx.Play("tool.clip", at); }
            Rebuild(); _onChanged?.Invoke();
            return;
        }

        _pendingFrom = (box.Id, portIdx);
        Sfx.Play("tool.clip", at);
        _say?.Invoke($"Lead in hand from {box.Label} / {p.Label} — click the destination port.");
    }

    private void AltPort(RackBox box, int portIdx, Vector3 at)
    {
        if (_rack is null) return;
        if (RackRules.PortLamp(_rack, box, portIdx) == LampState.TwoTone && RackRules.LeadAt(_rack, box.Id, portIdx) is { } crossedLead)
        {
            var otherBoxId = crossedLead.FromBoxId == box.Id ? crossedLead.ToBoxId : crossedLead.FromBoxId;
            int otherPortIdx = crossedLead.FromBoxId == box.Id ? crossedLead.ToPort : crossedLead.FromPort;
            var otherPort = RackRules.PortOf(_rack, otherBoxId, otherPortIdx);
            if (otherPort is not null)
            {
                box.Ports[portIdx].ExpectedLinkId = otherPort.LinkId;
                otherPort.ExpectedLinkId = box.Ports[portIdx].LinkId;
                Sfx.Play("paper.page", at);
                _say?.Invoke($"Re-labelled {box.Ports[portIdx].Label} to match the crossed lead. Looks green today — trouble for whoever traces this rack next.");
                Rebuild(); _onChanged?.Invoke();
                return;
            }
        }
        var lead = RackRules.LeadAt(_rack, box.Id, portIdx);
        if (lead is { Dressed: false })
        {
            RackRules.DressLead(_rack, lead.Id);
            Sfx.Play("tool.clip", at);
            _say?.Invoke("Dressed lead neatly into the side cable arm.");
            Rebuild(); _onChanged?.Invoke();
        }
        else if (box.Screws < 4)
        {
            RackRules.FastenScrew(_rack, box.Id);
            Sfx.Play("tool.clip", at);
            Rebuild(); _onChanged?.Invoke();
        }
    }

    private static float SlotY(int unit) => RailY0 + (unit - 1) * UnitM;

    private static Vector3 PortPos(RackBox box, int portIdx)
    {
        int n = Math.Max(1, box.Ports.Count);
        float span = 0.36f;
        float x = n == 1 ? 0f : -span / 2 + span * portIdx / (n - 1);
        float y = SlotY(box.Unit) + box.HeightU * UnitM * 0.45f;
        return new Vector3(x, y, RailFrontZ + 0.015f);
    }

    /// <summary>Draw a 3D multi-segment patch cable: dressed routes cleanly through the side arm; undressed drapes across the front.</summary>
    private void DrawLead(Vector3 a, Vector3 b, Material mat, bool dressed, float sideX, float proudZ = 0f)
    {
        var pts = new List<Vector3>();
        if (dressed)
        {
            var aOut = a + new Vector3(0, 0, 0.032f + proudZ);
            var bOut = b + new Vector3(0, 0, 0.032f + proudZ);
            pts.Add(a);
            pts.Add(aOut);
            pts.Add(new Vector3(sideX, a.Y, RailFrontZ + 0.048f));
            pts.Add(new Vector3(sideX, b.Y, RailFrontZ + 0.048f));
            pts.Add(bOut);
            pts.Add(b);
        }
        else
        {
            // Spaghetti catenary draped right across the front of the rack
            const int segs = 10;
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                var p = a.Lerp(b, t);
                float sag = Mathf.Sin(t * Mathf.Pi);
                p.Y -= sag * 0.14f;
                p.Z += sag * 0.11f + 0.018f + proudZ;
                pts.Add(p);
            }
        }
        for (int i = 0; i < pts.Count - 1; i++)
        {
            var p0 = pts[i]; var p1 = pts[i + 1];
            var diff = p1 - p0;
            float len = diff.Length();
            if (len < 0.002f) continue;
            var seg = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.0045f, BottomRadius = 0.0045f, Height = len, RadialSegments = 6 },
                MaterialOverride = mat,
                Position = (p0 + p1) * 0.5f,
            };
            var dir = diff / len;
            var up = Mathf.Abs(dir.Y) > 0.98f ? Vector3.Right : Vector3.Up;
            var xAxis = up.Cross(dir).Normalized();
            var zAxis = xAxis.Cross(dir).Normalized();
            seg.Basis = new Basis(xAxis, dir, zAxis);
            _dynamic.AddChild(seg);
        }
    }

    private void AddSign(string text, Vector3 pos, Color col) => AddChild(new Label3D
    {
        Text = text, Position = pos, FontSize = 32, PixelSize = 0.00085f, Modulate = col, OutlineSize = 4, OutlineModulate = Colors.Black,
    });

    private void AddDynamicSign(string text, Vector3 pos, Color col, float px) => _dynamic.AddChild(new Label3D
    {
        Text = text, Position = pos, FontSize = 32, PixelSize = px, Modulate = col, OutlineSize = 4, OutlineModulate = Colors.Black,
    });

    private static Interactable Spot(string name, Vector3 pos, Vector3 size)
    {
        var i = new Interactable { Name = name, Position = pos, CollisionLayer = 2, CollisionMask = 0 };
        i.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        return i;
    }

    private static StandardMaterial3D Glow(Color c, float energy) => new()
    {
        AlbedoColor = c, EmissionEnabled = true, Emission = c, EmissionEnergyMultiplier = energy,
    };

    private static StandardMaterial3D CableMat(Color c) => new()
    {
        AlbedoColor = c, Roughness = 0.45f, Metallic = 0.08f,
    };
}
