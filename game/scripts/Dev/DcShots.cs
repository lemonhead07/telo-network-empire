using Godot;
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
}
