using Godot;
using Telo.Game.World;
using Telo.Sim.Content;

namespace Telo.Game;

/// <summary>
/// Install types in the world (JOB1; the steps are installs.json, fitted as a bench job like any order): what's being fitted
/// sits on top of the job's box on the rug, so a key system looks like a key system and a router like a router. Placeholders
/// in code (D15), a few colours each, its name on a label.
/// </summary>
public partial class GameRoot
{
    private static Node3D InstallThing(InstallDef def)
    {
        var lp = new LowPoly();
        Color cream = new(0.92f, 0.9f, 0.84f), grey = new(0.45f, 0.47f, 0.5f), dark = new(0.14f, 0.14f, 0.16f), red = new(0.8f, 0.15f, 0.12f), green = new(0.2f, 0.75f, 0.3f);
        switch (def.Thing)
        {
            case "socket":      // a new socket and a coil of white internal cable
                lp.Box(new Vector3(-0.06f, 0.03f, 0), new Vector3(0.08f, 0.06f, 0.03f), cream).Box(new Vector3(-0.06f, 0.035f, 0.016f), new Vector3(0.03f, 0.015f, 0.004f), dark);
                for (int a = 0; a < 6; a++) lp.Box(new Vector3(0.07f + Mathf.Cos(a) * 0.04f, 0.012f, Mathf.Sin(a) * 0.04f), new Vector3(0.03f, 0.012f, 0.012f), cream);
                break;
            case "booster":     // a small grey box with a lamp, and a telephone turned over to read its label
                lp.Box(new Vector3(-0.07f, 0.025f, 0), new Vector3(0.07f, 0.05f, 0.05f), grey).Box(new Vector3(-0.07f, 0.052f, 0.015f), new Vector3(0.012f, 0.006f, 0.012f), green)
                  .Box(new Vector3(0.06f, 0.02f, 0), new Vector3(0.12f, 0.04f, 0.09f), new Color(0.75f, 0.2f, 0.18f)).Box(new Vector3(0.06f, 0.041f, 0), new Vector3(0.06f, 0.002f, 0.04f), cream);
                break;
            case "keysystem":   // the wall box with its row of line lamps, and a key telephone with a button per line
                lp.Box(new Vector3(-0.05f, 0.07f, 0), new Vector3(0.12f, 0.14f, 0.04f), cream);
                for (int i = 0; i < 4; i++) lp.Box(new Vector3(-0.08f + i * 0.02f, 0.11f, 0.021f), new Vector3(0.012f, 0.012f, 0.004f), i < 2 ? green : dark);
                lp.Box(new Vector3(0.09f, 0.02f, 0.02f), new Vector3(0.09f, 0.04f, 0.1f), dark);
                for (int i = 0; i < 3; i++) lp.Box(new Vector3(0.065f + i * 0.025f, 0.042f, 0.05f), new Vector3(0.016f, 0.006f, 0.012f), cream);
                break;
            case "fax":         // the fax machine, its paper roll showing
                lp.Box(new Vector3(0, 0.035f, 0), new Vector3(0.22f, 0.07f, 0.18f), cream).Box(new Vector3(0, 0.07f, -0.05f), new Vector3(0.16f, 0.02f, 0.05f), new Color(0.97f, 0.97f, 0.95f))
                  .Box(new Vector3(0.07f, 0.072f, 0.04f), new Vector3(0.05f, 0.004f, 0.06f), dark);
                break;
            case "linedriver":  // a beige box with a dial of lamps and a fat data lead
                lp.Box(new Vector3(-0.04f, 0.03f, 0), new Vector3(0.12f, 0.06f, 0.08f), new Color(0.82f, 0.76f, 0.62f))
                  .Box(new Vector3(-0.07f, 0.045f, 0.041f), new Vector3(0.012f, 0.012f, 0.004f), red).Box(new Vector3(-0.05f, 0.045f, 0.041f), new Vector3(0.012f, 0.012f, 0.004f), green)
                  .Box(new Vector3(0.08f, 0.012f, 0), new Vector3(0.12f, 0.014f, 0.014f), grey);
                break;
            case "alarm":       // the alarm panel with its keypad, and the dialler beside it
                lp.Box(new Vector3(-0.04f, 0.07f, 0), new Vector3(0.14f, 0.14f, 0.04f), cream).Box(new Vector3(-0.04f, 0.11f, 0.021f), new Vector3(0.08f, 0.02f, 0.004f), new Color(0.2f, 0.35f, 0.2f));
                for (int i = 0; i < 9; i++) lp.Box(new Vector3(-0.065f + i % 3 * 0.025f, 0.075f - i / 3 * 0.02f, 0.021f), new Vector3(0.016f, 0.012f, 0.004f), grey);
                lp.Box(new Vector3(0.09f, 0.03f, 0), new Vector3(0.07f, 0.06f, 0.05f), red);
                break;
            case "ntbox":       // the NT box, its lamps, and two new sockets
                lp.Box(new Vector3(-0.04f, 0.03f, 0), new Vector3(0.13f, 0.06f, 0.04f), new Color(0.9f, 0.88f, 0.8f))
                  .Box(new Vector3(-0.08f, 0.045f, 0.021f), new Vector3(0.01f, 0.01f, 0.004f), green).Box(new Vector3(-0.06f, 0.045f, 0.021f), new Vector3(0.01f, 0.01f, 0.004f), green)
                  .Box(new Vector3(0.07f, 0.025f, -0.03f), new Vector3(0.06f, 0.05f, 0.025f), cream).Box(new Vector3(0.07f, 0.025f, 0.03f), new Vector3(0.06f, 0.05f, 0.025f), cream);
                break;
            case "router":      // the broadband box with its sync light, and a little pile of line filters
                lp.Box(new Vector3(-0.04f, 0.025f, 0), new Vector3(0.16f, 0.05f, 0.11f), dark).Box(new Vector3(-0.09f, 0.052f, 0.04f), new Vector3(0.012f, 0.006f, 0.012f), green)
                  .Box(new Vector3(-0.06f, 0.052f, 0.04f), new Vector3(0.012f, 0.006f, 0.012f), green);
                for (int i = 0; i < 3; i++) lp.Box(new Vector3(0.09f, 0.012f + i * 0.026f, 0), new Vector3(0.05f, 0.024f, 0.035f), cream);
                break;
            default:
                lp.Box(new Vector3(0, 0.04f, 0), new Vector3(0.12f, 0.08f, 0.1f), grey);
                break;
        }
        var node = lp.Instance($"Install-{def.Thing}");
        node.AddChild(new Label3D
        {
            Text = def.Name, Position = new Vector3(0, 0.0f, 0.16f), FontSize = 28, PixelSize = 0.0007f, Modulate = new Color(0.2f, 0.16f, 0.1f),
            OutlineSize = 0, Shaded = true,
        });
        return node;
    }
}
