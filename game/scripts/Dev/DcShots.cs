using Godot;
using Telo.Game.World;
using Telo.Sim.Build;
using Telo.Sim.Net;

namespace Telo.Game;

/// <summary>
/// --shots=rack (DC3) & --shots=pinboard (DC4): visual verification shots of Halden's interactive 42U Core Rack
/// (dressed blue/yellow leads vs spaghetti, A/B power + live Sunday Generator Test) and Planning Room Pin Board.
/// </summary>
public partial class GameRoot
{
    private async Task RackShots(string path, Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        if (_dc is null) return;
        var s = Sim.State;
        foreach (var id in new[] { "proj-dc-slab", "proj-dc-shell", "proj-dc-power", "proj-dc-cooling", "proj-dc-meetme", "proj-dc-core" })
            if (_content.Project(id) is { } p && !ProjectRules.Done(s, id)) ProjectRules.GodBuild(s, _content, p);

        var rack = RackRules.EnsureCoreRack(s);
        // Add one dirty fibre lead (amber) + one crossed patch (two-tone) so every lamp state & lead style is visible
        var odf = rack.Boxes.FirstOrDefault(b => b.Id == "box-fibre");
        var rtrA = rack.Boxes.FirstOrDefault(b => b.Id == "box-router-a");
        if (odf is not null && rtrA is not null)
        {
            if (RackRules.LeadAt(rack, odf.Id, 2) is null)
                RackRules.Patch(rack, odf.Id, 2, rtrA.Id, 2, LeadKind.Fibre, dressed: true);    // amber dirty fibre
            if (RackRules.LeadAt(rack, odf.Id, 3) is null)
            {
                odf.Ports[3].Cleaned = true;
                RackRules.Patch(rack, odf.Id, 3, rtrA.Id, 4, LeadKind.Fibre, dressed: false);   // crossed spaghetti lead
            }
        }
        _dc.CoreRack.Bind(rack, _ => { }, () => { });
        SyncProjects();

        Vector3 L(float x, float y, float z) => _dc.ToGlobal(new Vector3(x, y, z));
        // 1. Half-built Core Rack + trolley (tidy dressed leads on top, spaghetti on bottom, green/amber/two-tone lamps)
        await shot("-rack-half", L(0.45f, 1.38f, -4.15f), L(0.18f, 1.24f, -5.85f), null);

        // 2. Sunday Generator Test live: mains pulled, single-fed Hall Access Switch goes dark while dual-fed Routers stay green!
        RackRules.RunGeneratorTest(rack, true);
        _dc.CoreRack.Rebuild();
        await shot("-rack-gentest", L(0.22f, 1.44f, -4.10f), L(0.0f, 1.32f, -5.85f), null);
        RackRules.RunGeneratorTest(rack, false);
        _dc.CoreRack.Rebuild();
        GD.Print("RACK SHOTS OK");
    }

    private async Task PinBoardShots(string path, Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        if (_dc is null) return;
        var s = Sim.State;
        foreach (var id in new[] { "proj-dc-slab", "proj-dc-shell", "proj-dc-power", "proj-dc-cooling", "proj-dc-meetme", "proj-dc-core" })
            if (_content.Project(id) is { } p && !ProjectRules.Done(s, id)) ProjectRules.GodBuild(s, _content, p);

        TopologyRules.EnsureBoard(s);
        // 1. Mid-Act 5 board: dual-homed Valley/Eastgate (green), single-homed Cold/Millbrook/Kestrel/Farland (amber),
        //    one pencil-grey planned ring string (millbrook <-> eastgate), and one red cable-cut string (cold <-> valley)!
        TopologyRules.PlanString(s, "millbrook", "eastgate", LinkKind.Fibre);
        TopologyRules.CutString(s, "link-cold-valley", "NezTel digger");
        _dc.PinBoard.Bind(s, _ => { }, () => { });
        SyncProjects();

        Vector3 L(float x, float y, float z) => _dc.ToGlobal(new Vector3(x, y, z));
        await shot("-pinboard-mid", L(-10.8f, 1.56f, 6.25f), L(-10.9f, 1.48f, 4.10f), null);

        // 2. Full dual-homed ring mesh + Big Switch thrown: every site steady green, every string & border blazing with fairy lights!
        TopologyRules.RepairCut(s, "link-cold-valley");
        foreach (var str in s.Topology.Strings.Where(x => x.Stage == StringStage.Planned).ToList())
            TopologyRules.BuildString(s, str.Id, autoLight: true);
        foreach (var (a, b, k) in new[] { ("cold", "core", LinkKind.Fibre), ("kestrel", "millbrook", LinkKind.Fibre), ("farland", "core", LinkKind.Ocean) })
        {
            var wo = TopologyRules.PlanString(s, a, b, k);
            if (wo is not null) TopologyRules.BuildString(s, wo.StringId, autoLight: true);
        }
        s.Topology.BigSwitchThrown = true;
        _dc.PinBoard.Rebuild();
        await shot("-pinboard-lit", L(-10.8f, 1.56f, 6.25f), L(-10.9f, 1.48f, 4.10f), null);
        GD.Print("PINBOARD SHOTS OK");
    }

    private async Task PlantShots(string path, Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        if (_dc is null) return;
        var s = Sim.State;
        foreach (var id in new[] { "proj-dc-slab", "proj-dc-shell", "proj-dc-power", "proj-dc-cooling", "proj-dc-meetme", "proj-dc-core" })
            if (_content.Project(id) is { } p && !ProjectRules.Done(s, id)) ProjectRules.GodBuild(s, _content, p);

        RackRules.EnsureCoreRack(s);
        s.ColoRacks = 2;
        s.DcOps.HasSecondGenerator = false;
        SyncProjects();
        Vector3 L(float x, float y, float z) => _dc.ToGlobal(new Vector3(x, y, z));
        // 1. Normal load on the Plant Room dial (needle green, 1 generator)
        await shot("-plant-normal", L(9.2f, 1.72f, -6.5f), L(7.16f, 1.60f, -7.0f), null);

        // 2. Heavy Colo load -> OVERLOAD red needle, then commission 2nd Standby Generator!
        s.ColoRacks = 8;
        SyncProjects();
        await shot("-plant-overload", L(9.2f, 1.72f, -6.5f), L(7.16f, 1.60f, -7.0f), null);

        s.Cash = 10000;
        DataCentreOps.InstallSecondGenerator(s);
        SyncProjects();
        await shot("-plant-gen2", L(8.4f, 1.85f, -3.4f), L(11.4f, 1.15f, -7.4f), null);
        GD.Print("PLANT SHOTS OK");
    }

    private async Task MastShots(string path, Func<string, Vector3, Vector3, Vector3?, Task> shot)
    {
        var masts = MastCoverage.FindHilltops(_planet, 5);
        var view = Telo.Game.World.MastView.Build(_planet, masts);
        _town.Root.AddChild(view);
        _sky.SetHour(19.6f);   // golden sunset light makes cyan terrain-clipped rings & red beacons pop!
        SyncNightLights();

        // High aerial shot looking over Town, ridges, and sea with hilltop masts + terrain-clipped coverage rings
        var c = PlanetBuilder.ToGodot(_planet.Town.Dir).Normalized();
        var east = Vector3.Up.Cross(c).Normalized();
        var north = c.Cross(east).Normalized();
        float R = (float)_planet.RadiusM;
        var camPos = c * (R + 680f) + east * 420f - north * 680f;
        var lookAt = c * (R + 20f) - east * 80f + north * 120f;
        await shot("-masts-aerial", camPos, lookAt, null);

        // Close hilltop shot of Home Ridge Mast overlooking the valley
        if (masts.Count > 0)
        {
            var m0 = masts[0];
            var mu = PlanetBuilder.ToGodot(m0.Dir).Normalized();
            var me = Vector3.Up.Cross(mu).Normalized();
            var mn = mu.Cross(me).Normalized();
            float mh = (float)m0.GroundHeightM;
            await shot("-masts-hilltop", mu * (R + mh + 34f) + me * 42f - mn * 48f, mu * (R + mh + 16f), null);
        }

        view.QueueFree();
        GD.Print($"MASTS SHOTS OK ({masts.Count} masts, {MastCoverage.CoveredSites(_planet, masts).Count} sites covered)");
    }
}
