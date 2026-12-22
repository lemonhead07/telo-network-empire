namespace Telo.Game.Audio;

/// <summary>
/// AUDIO2: Punchy procedural synth fallbacks for the 8 Lyria 4 hero SFX slots + FM radio static loop.
/// Automatically overridden the instant a matching <c>res://assets/audio/sfx/&lt;id&gt;.ogg</c> file is dropped in!
/// </summary>
public static partial class Sounds
{
    static partial void RegisterHero()
    {
        const string H = "hero";

        Add(H, "switch.throw.big", "heavy steel knife-switch slam + relay cascade + warm power hum", _ =>
        {
            var x = Synth.Silence(0.95);
            x.MixAt(Synth.Sweep(0.24, 92, 38).Env(0.002, 0.14), 0.0, 0.9);
            x.MixAt(Synth.Noise(0.14, 0xA101UL).BandPass(1800, 1.4).Env(0.001, 0.06), 0.0, 0.7);
            x.MixAt(Synth.Sweep(0.12, 240, 110).Env(0.001, 0.04), 0.04, 0.55);
            x.MixAt(Synth.Sine(0.55, 110).Env(0.04, 0.35), 0.08, 0.32);
            x.MixAt(Synth.Sine(0.45, 165).Env(0.04, 0.30), 0.08, 0.22);
            return x.Normalize(0.92f);
        }, gainDb: -4);

        Add(H, "fault.short.arc", "crackling electrical arc snap + sizzling spark tail + breaker pop", _ =>
        {
            var r = new Synth.Rng(0xA102UL);
            var x = Synth.Silence(0.65);
            x.MixAt(Synth.Noise(0.09, ref r).BandPass(3400, 0.8).Env(0.001, 0.05), 0.0, 0.95);
            x.MixAt(Synth.Sweep(0.11, 140, 42).Env(0.001, 0.07), 0.0, 0.75);
            for (int k = 0; k < 12; k++)
                x.MixAt(Synth.Noise(0.018, ref r).BandPass(2600 + 2200 * r.Next(), 1.6).Env(0.0005, 0.012), 0.03 + k * 0.042 + r.Next() * 0.015, 0.45 * (1f - k / 14f));
            return x.Normalize(0.9f);
        }, gainDb: -4);

        Add(H, "fault.mend.success", "crisp metallic click + warm analog triad chime", _ =>
        {
            var x = Synth.Silence(0.75);
            x.MixAt(Synth.Noise(0.025, 0xA103UL).BandPass(2600, 1.8).Env(0.0005, 0.015), 0.0, 0.55);
            x.MixAt(Synth.Sine(0.55, 392).Env(0.006, 0.26), 0.02, 0.42);
            x.MixAt(Synth.Sine(0.55, 494).Env(0.006, 0.28), 0.07, 0.36);
            x.MixAt(Synth.Sine(0.60, 587).Env(0.006, 0.32), 0.12, 0.40);
            return x.Normalize(0.88f);
        }, gainDb: -6);

        Add(H, "van.start.beefy", "1983 carburetted engine crank, exhaust cough, low rumble settle", _ =>
        {
            var x = Synth.Silence(1.35);
            for (int c = 0; c < 3; c++)
                x.MixAt(Synth.Saw(0.11, 78 + c * 9).LowPass(420).Env(0.01, 0.06), c * 0.16, 0.5);
            x.MixAt(Synth.Noise(0.18, 0xA104UL).LowPass(320).Env(0.01, 0.12), 0.46, 0.65);
            x.MixAt(Synth.Saw(0.82, 52).LowPass(260).Env(0.04, 0.45), 0.50, 0.62);
            return x.Normalize(0.9f);
        }, gainDb: -6);

        Add(H, "van.boost.whoosh", "electric turbo-whine swell + gravel spray rush", _ =>
        {
            var x = Synth.Silence(0.75);
            x.MixAt(Synth.Sweep(0.68, 220, 620).Env(0.12, 0.35), 0.0, 0.28);
            x.MixAt(Synth.Noise(0.65, 0xA105UL).BandPass(1100, 0.7).Env(0.08, 0.35), 0.0, 0.45);
            return x.Normalize(0.8f);
        }, gainDb: -9);

        Add(H, "build.complete.pop", "hydraulic thud + bright rising analog arpeggio hit", _ =>
        {
            var x = Synth.Silence(0.9);
            x.MixAt(Synth.Sweep(0.22, 130, 44).Env(0.002, 0.12), 0.0, 0.75);
            double[] notes = { 329.6, 440.0, 554.4, 659.3 };
            for (int i = 0; i < notes.Length; i++)
                x.MixAt(Synth.Triangle(0.32, notes[i]).Env(0.005, 0.16), 0.04 + i * 0.075, 0.42);
            return x.Normalize(0.9f);
        }, gainDb: -5);

        Add(H, "pickup.tape.sparkle", "cassette clack + glittering synth shimmer", _ =>
        {
            var x = Synth.Silence(0.85);
            x.MixAt(Synth.Noise(0.03, 0xA106UL).BandPass(2200, 1.5).Env(0.001, 0.015), 0.0, 0.65);
            double[] notes = { 523.3, 659.3, 784.0, 1046.5, 1318.5 };
            for (int i = 0; i < notes.Length; i++)
                x.MixAt(Synth.Sine(0.38, notes[i]).Env(0.004, 0.19), 0.03 + i * 0.06, 0.35);
            return x.Normalize(0.88f);
        }, gainDb: -6);

        Add(H, "storm.thunder.close", "sharp lightning crack into rolling canyon sub-bass boom", _ =>
        {
            var x = Synth.Silence(2.8);
            x.MixAt(Synth.Noise(0.22, 0xA107UL).BandPass(2400, 0.6).Env(0.001, 0.12), 0.0, 0.9);
            x.MixAt(Synth.Noise(2.4, 0xA108UL).LowPass(190).Env(0.02, 1.3), 0.04, 0.85);
            x.MixAt(Synth.Sweep(1.8, 62, 30).Env(0.01, 0.9), 0.03, 0.55);
            return x.Normalize(0.92f);
        }, gainDb: -3);

        Add(H, "radio.static", "soft analog FM hiss between masts", _ =>
        {
            var x = Synth.Noise(1.6, 0xA109UL).BandPass(2400, 0.55);
            return x.LoopSeam(0.18).Normalize(0.45f);
        }, gainDb: -16, loop: true, bus: "Radio");
    }
}
