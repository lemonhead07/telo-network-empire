using System.Text.Json;
using Godot;
using Telo.Game.World;
using Telo.Sim.Minigames.Install;
using Telo.Sim.Net;
using Telo.Sim.Planet;
using Telo.Sim.Town;
using Telo.Sim.World;

namespace Telo.Game;

/// <summary>
/// --shots=press (MK1): the store pictures. Staged shots of the real game with nothing on screen but the world (no HUD
/// strip, crosshair, prompts, markers, floating names or PIP's handset), each at its hour, from tools/press/shots.json.
///   tools/press/make.sh                       every shot, then the capsules and the contact sheet (tools/press/compose.py)
///   xvfb-run -a -s "-screen 0 3840x2160x24" godot --path game --resolution 1920x1080 -- [--from=hire] --shots=press --shot=/abs/dir/x.png [--press=id,id]
/// One run takes the shots whose "from" is this run's --from ("start" for none) and saves dir/&lt;id&gt;.png; make.sh runs once per
/// start. Nothing here changes what a player sees: the hiding is for this flag only.
/// </summary>
public partial class GameRoot
{
    /// <summary>The press run is on: every overlay stays hidden (checked at the end of _Process).</summary>
    private bool _press;

    private sealed record PressShot(string Id, string From, float Hour, string? Setup, string? Frame, float[]? Camera, float[]? Target,
        float Fov = 60, int[]? Size = null, bool RealHours = false, string? Note = null);

    /// <summary>Hidden every frame while the press run is on (the game's own syncing shows them again): the HUD, the handset,
    /// and everything that floats over the world.</summary>
    private void PressHide()
    {
        _hud.Visible = false;
        _phone.Visible = false;
        HideFloating(this);
    }

    /// <summary>Floating labels (billboarded: names over staff and sites, the ▼ $ ! markers), the badges over people's heads,
    /// and the pole line's "plant here" pegs.</summary>
    private static void HideFloating(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is Label3D { Billboard: not BaseMaterial3D.BillboardModeEnum.Disabled } label)
            {
                label.Visible = false;
                if (label.GetParent() is Node3D peg && peg.GetParent() is PoleLineView) peg.Visible = false;
            }
            else if (c is MeshInstance3D { Name: var name } badge && name == "Badge") badge.Visible = false;
            HideFloating(c);
        }
    }

    private async Task PressShots(string path, Camera3D cam)
    {
        _press = true; _holdClock = true;
        var file = ProjectSettings.GlobalizePath("res://").TrimEnd('/') + "/../tools/press/shots.json";
        var list = JsonSerializer.Deserialize<List<PressShot>>(System.IO.File.ReadAllText(file),
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip })!;
        var args = OS.GetCmdlineUserArgs();
        string from = args.FirstOrDefault(a => a.StartsWith("--from="))?["--from=".Length..] ?? "start";
        var only = args.FirstOrDefault(a => a.StartsWith("--press="))?["--press=".Length..].Split(',');
        var dir = path.GetBaseDir();
        var size = GetWindow().Size;
        int taken = 0;
        foreach (var shot in list.Where(s => s.From == from && (only is null || only.Contains(s.Id))))
        {
            _ignoreHours = true;   // staging: doors open, Jory at work, whatever the hour
            At(shot.Hour);
            await Frames(2);
            var frame = await PressSetup(shot);
            if (frame is null) { GD.PrintErr($"PRESS {shot.Id}: skipped ({shot.Setup ?? shot.Frame} isn't there at --from={from})"); continue; }
            if (shot.Setup != "walkers") At(shot.Hour);   // staging can pass time (an install's steps); the walkers chose their own minute
            Vector3 at = Point(shot.Frame!, frame, shot.Camera!), look = Point(shot.Frame!, frame, shot.Target!);
            _ignoreHours = !shot.RealHours;
            if (shot.Size is [int w, int h]) GetWindow().Size = new Vector2I(w, h);
            cam.Fov = shot.Fov;
            cam.Current = true;
            cam.LookAtFromPosition(at, look, at.Normalized());
            _slowTick = 0;
            await Frames(14);
            HideFloating(this);
            await Frames(3);
            var image = GetViewport().GetTexture().GetImage();
            image.SavePng($"{dir}/{shot.Id}.png");
            GD.Print($"PRESS {shot.Id} at {Clock.TextAt(Sim.State.Minute)} on {Sim.State.Date}: {image.GetWidth()}x{image.GetHeight()}");
            if (GetWindow().Size != size) { GetWindow().Size = size; await Frames(3); }
            if (frame.Name == "PressFrame") frame.QueueFree();   // only the frames made here, never Jory or the van
            taken++;
        }
        GD.Print($"PRESS OK {taken} shot(s) from {from}");
    }

    /// <summary>A shot's point: "site:&lt;id&gt;" is [east, south, lift] on that site's ground, curve and all (TownBuilder.Place);
    /// anything else is [x, y, z] in the frame node.</summary>
    private Vector3 Point(string frameName, Node3D frame, float[] p) =>
        frameName.StartsWith("site:") && PressSite(frameName["site:".Length..]) is { } site
            ? TownBuilder.Place(_planet, site, p[0], p[1], 0, p[2]).Origin
            : frame.ToGlobal(new Vector3(p[0], p[1], p[2]));

    /// <summary>A place by its id; "town" is the town (its site has no id of its own).</summary>
    private Site? PressSite(string id) => id == "town" ? _planet.Town : _planet.SiteById(id);

    /// <summary>A node standing at a site's middle: x east, y up, z south (for points high above it, where the curve doesn't matter).</summary>
    private Node3D Above(Site site, float east = 0, float south = 0)
    {
        var n = new Node3D { Name = "PressFrame" };
        AddChild(n);
        n.GlobalTransform = TownBuilder.Place(_planet, site, east, south);
        return n;
    }

    /// <summary>Puts the world in the state a shot needs, and says what its camera and target are measured from (null: it can't be had here).</summary>
    private async Task<Node3D?> PressSetup(PressShot shot)
    {
        var s = Sim.State;
        var frame = shot.Frame ?? "";
        Node3D? SiteFrame(string id) => PressSite(id) is { } site ? Above(site) : null;
        switch (shot.Setup)
        {
            case null:
                return frame.StartsWith("site:") || frame.StartsWith("above:") ? SiteFrame(frame[(frame.IndexOf(':') + 1)..]) : null;
            case "room":
                return _town.Hq;
            case "switchboard":
            {
                // mid-patch on a busy evening: one line done properly, one hot-wired, one still to do, and the callers' lamps lit
                if (SwitchRules.Pending(s).Count < 3) QuickCustomers(4);
                if (SwitchRules.Pending(s) is { Count: >= 2 } todo)
                {
                    SwitchRules.Jumper(s, todo[0].CustomerId, todo[0].AssignedPort);
                    Sim.ThrowSwitch();
                    SwitchRules.HotWire(s, todo[1].CustomerId);
                }
                _switch.OnLineNow = () => s.Customers.Where(c => c.Live).Select(c => c.Id).ToHashSet();
                RefreshIdleScreens();
                return _switch;
            }
            case "install":
            {
                // a house part-way through an install: the kit carried over and put down by the wall, the first steps done
                Customer? shown = null;
                for (int i = 0; i < 10 && (shown is null || _town.Lots.First(l => l.Lot.Id == shown.LotId).Install is null); i++) { s.MessagesWaiting = 1; shown = Sim.TakeEnquiry(); }
                if (shown is null || _town.Lots.First(l => l.Lot.Id == shown.LotId) is not { Install: { } site } home) return null;
                home.Door.OnUse!();
                var order = site.WorkOrder.ToList();
                Vector3 L(float x, float y, float z) => home.Body.ToGlobal(new Vector3(x, y, z));
                foreach (var item in _cargo.Items.Where(i => i.Tool != Tools.ModemBox))
                {
                    _player.PlaceAt(L(-3.6f + 0.75f * _cargo.Items.IndexOf(item), 0.05f, 5.4f), -home.Body.GlobalBasis.Z);
                    item.OnUse!(); _cargo.Drop();
                }
                _player.PlaceAt(_town.PlayerSpawn.Origin, -_town.Hq.GlobalBasis.Z);   // out of the picture
                _kitEverywhere = true;
                for (int i = 0; i < 3; i++) order[i].OnUse!();
                return home.Body;
            }
            case "jory":
                if (s.Staff == 0) return null;
                SyncPaper();
                await Frames(2);
                return _figures.TryGetValue("install", out var jory) && jory.Visible ? jory : null;
            case "poles":
            {
                if (HalfBuiltLine() is not { } line) return null;
                await Frames(2);
                // measured from the second pole: z back along the line towards the town, y up
                Vector3 a = line.PolePosition(1), b = line.PolePosition(5), up = a.Normalized();
                var along = (b - a); along = (along - up * along.Dot(up)).Normalized();
                var n = new Node3D { Name = "PressFrame" }; AddChild(n);
                n.GlobalTransform = new Transform3D(new Basis(up.Cross(-along).Normalized(), up, -along), a);
                GD.Print("PRESS poles in the frame: " + string.Join("  ", Enumerable.Range(0, 7).Select(i => n.ToLocal(line.PolePosition(i)).Round())));
                return n;
            }
            case "walkers":
            {
                // Main Street at its busiest in the hour or so before the shot's hour: x along the street from that stretch
                var (day, minute, east, _) = BusiestMainStreet(28, (int)((shot.Hour - 6f) * 60) - 45, (int)((shot.Hour - 6f) * 60) + 30, latest: true);
                while (s.Day < day) Sim.AdvanceDay();
                s.Minute = minute; _minuteFrac = 0.5f;
                await Frames(4);
                return Above(_planet.Town, east, TownBuilder.StreetSouth);
            }
            case "van-coast":
            {
                // the road point with the sea closest beside it (but the road on dry land), the van on it facing along the road;
                // the frame: x along the road, z from the sea towards the land, y up
                float R = (float)_planet.RadiusM;
                (float Score, Vector3 At, Vector3 Along, Vector3 Land) best = (float.MinValue, default, default, default);
                foreach (var road in _planet.Roads)
                    for (int k = 4; k < road.Points.Count - 4; k++)
                    {
                        var p = PlanetBuilder.ToGodot(road.Points[k]); var q = PlanetBuilder.ToGodot(road.Points[k + 1]);
                        if (_planet.Height(road.Points[k]) < 1.5) continue;
                        var along = (q - p).Normalized(); var side = along.Cross(p).Normalized();
                        foreach (var sign in new[] { 1f, -1f })
                        {
                            float seaAt = 0;
                            for (float d = 10; d <= 90; d += 10)
                                if (_planet.Height(PlanetBuilder.ToSim((p * R + side * sign * d).Normalized())) < -1) { seaAt = d; break; }
                            if (seaAt == 0) continue;
                            float score = -Mathf.Abs(seaAt - 35);
                            if (score > best.Score) best = (score, p, along, -side * sign);
                        }
                    }
                if (best.Score == float.MinValue) return null;
                var ground = best.At * (R + (float)_planet.Height(PlanetBuilder.ToSim(best.At)));
                _van.PlaceAt(ground + best.At * 0.6f, best.Along);
                for (int i = 0; i < 30; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                var vp = _van.GlobalPosition; var u = vp.Normalized();
                var f = new Node3D { Name = "PressFrame" }; AddChild(f);
                f.GlobalTransform = new Transform3D(new Basis(best.Along, u, best.Land), vp);
                return f;
            }
            case "ferry":
                _showFerry = true; SyncQuays();
                return _quayViews.FirstOrDefault(v => v.Quay.Land == PlanetGen.Mainland)?.Node;
            case "dc":
                return _dc;
            default:
                GD.PrintErr($"PRESS {shot.Id}: no setup called {shot.Setup}");
                return null;
        }
    }
}
