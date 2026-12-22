using Godot;
using Telo.Game.World;
using Telo.Sim.Town;

namespace Telo.Game;

/// <summary>
/// JUICE1 screenshot showcase (--shots=juice):
///   (a) switchboard arc flash + blue-white sparks + ring pulse
///   (b) van off-road dust/gravel plume + exhaust puff
///   (c) Walkman cassette tape pickup golden sparkle burst + ring pulse + confetti
///   (d) build pop dust/ring burst + storm lightning flash + angled rain streaks
/// </summary>
public partial class GameRoot
{
    private async Task JuiceShots(string path, Camera3D cam)
    {
        var s = Sim.State;
        s.ActIndex = Math.Max(s.ActIndex, 2);
        s.Day = Math.Max(s.Day, 7);
        _liveSig = "";
        SyncLivingWorld();
        cam.Current = true;
        string stem = path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? path[..^4] : path;

        async Task Take(string suffix, Vector3 from, Vector3 to, int waitFrames = 5)
        {
            cam.GlobalPosition = from;
            cam.LookAt(to, from.Normalized());
            await Frames(waitFrames);
            GetViewport().GetTexture().GetImage().SavePng(stem + suffix + ".png");
            GD.Print($"SHOT {stem}{suffix}.png");
        }

        // (a) Switchboard arc flash + blue-white spark shower + ring pulse
        var swOrigin = _switch.GlobalPosition;
        var swFwd = _switch.GlobalBasis.Z;
        var swRight = _switch.GlobalBasis.X;
        var swUp = _switch.GlobalBasis.Y;
        var arcPos = swOrigin + swRight * 0.55f + swUp * -0.42f + swFwd * 0.14f;
        Juice.Sparks(arcPos, swFwd + swUp * 0.25f, 28, new Color(0.72f, 0.94f, 1.0f), big: true);
        Juice.Sparks(arcPos + swRight * -0.32f, swFwd, 16, new Color(1.0f, 0.78f, 0.28f), big: true);
        Juice.ArcFlash(arcPos + swFwd * 0.18f, new Color(0.62f, 0.90f, 1.0f), 3.6f, 0.85f, 6.5f);
        Juice.RingPulse(arcPos + swFwd * 0.04f, new Color(1.0f, 0.78f, 0.22f), 0.56f, 1.1f, swFwd);
        await Take("-juice-switchboard",
            swOrigin + swFwd * 1.95f + swRight * 0.15f + swUp * 0.18f,
            swOrigin + swRight * 0.22f + swUp * -0.18f, waitFrames: 6);

        // (b) Van off-road billowing dust/gravel plume + exhaust puff (open road edge along Main St)
        var vanTf = TownBuilder.Place(_planet, _planet.Town, 32f, TownBuilder.StreetSouth - 0.8f, -76f, 0.15f);
        _van.PlaceAt(vanTf.Origin, vanTf.Basis.Z);
        _van.SetRadioDial(true, new Color(1.0f, 0.72f, 0.22f));
        _van.SetHeadlights(1f);
        var vPos = _van.GlobalPosition;
        var vBack = _van.GlobalBasis.Z;
        var vRight = _van.GlobalBasis.X;
        var vUp = _van.Up;
        for (int k = 0; k < 4; k++)
        {
            Juice.DustPuff(vPos + vBack * (1.6f + k * 1.1f) + vRight * -0.9f + vUp * 0.35f, 1.15f + k * 0.22f, 3, new Color(0.80f, 0.71f, 0.56f, 0.65f), vBack * 2.2f + vUp * 0.8f);
            Juice.DustPuff(vPos + vBack * (1.6f + k * 1.1f) + vRight * 0.9f + vUp * 0.35f, 1.1f + k * 0.2f, 3, new Color(0.78f, 0.69f, 0.54f, 0.62f), vBack * 2.2f + vUp * 0.8f);
        }
        Juice.DustPuff(vPos + vBack * 2.45f + vRight * -0.58f + vUp * 0.38f, 0.85f, 4, new Color(0.74f, 0.74f, 0.78f, 0.55f), vBack * 1.8f + vUp * 0.5f);
        await Take("-juice-van",
            vPos + vBack * 6.8f + vRight * 5.2f + vUp * 2.7f,
            vPos + vBack * 0.9f + vUp * 1.0f, waitFrames: 6);

        // (c) Walkman cassette tape pickup golden sparkle burst + upward ring pulse + confetti
        var tapeSite = _planet.SiteById("farm-hollow") ?? _planet.Town;
        var tapePos = TownBuilder.Place(_planet, tapeSite, -20.0f, -21.5f, 0f, 0.55f).Origin;
        var tUp = tapePos.Normalized();
        Juice.Sparks(tapePos, tUp, 28, new Color(1.0f, 0.86f, 0.26f), big: true);
        Juice.ArcFlash(tapePos + tUp * 0.35f, new Color(1.0f, 0.84f, 0.30f), 6.2f, 0.9f, 6.5f);
        Juice.RingPulse(tapePos, new Color(1.0f, 0.82f, 0.24f), 1.9f, 1.2f, tUp);
        Juice.ConfettiBurst(tapePos + tUp * 0.25f, 32);
        await Take("-juice-pickup",
            TownBuilder.Place(_planet, tapeSite, -16.8f, -18.5f, 0f, 1.85f).Origin,
            tapePos + tUp * 0.35f, waitFrames: 6);

        // (d) Build pop dust/ring burst + storm lightning flash + angled rain streaks
        _stormForced = 0.92f;
        _stormLevel = 0.92f;
        _sky.Storm = 0.92f;
        Juice.LightningFlash(1.1f);
        var buildPos = TownBuilder.Place(_planet, _planet.Town, 6.0f, TownBuilder.StreetSouth - 4.0f, 0f, 0.5f).Origin;
        var bUp = buildPos.Normalized();
        var camFrom = TownBuilder.Place(_planet, _planet.Town, 16.5f, TownBuilder.StreetSouth + 9.5f, 0f, 3.8f).Origin;
        Juice.DustPuff(buildPos + bUp * 0.8f, 2.4f, 10, new Color(0.84f, 0.78f, 0.68f, 0.62f));
        Juice.RingPulse(buildPos + bUp * 0.2f, new Color(0.24f, 0.94f, 0.82f), 5.2f, 1.2f, bUp);
        Juice.ConfettiBurst(buildPos + bUp * 2.8f, 32);
        Juice.SetRain(0.95f, camFrom, camFrom.Normalized(), 0.016f);
        await Take("-juice-build-storm", camFrom, buildPos + bUp * 1.9f, waitFrames: 6);

        _stormForced = null;
        _stormLevel = 0f;
        _sky.Storm = 0f;
        _sky.Lightning = 0f;
        GD.Print("JUICE SHOTS OK");
    }
}
