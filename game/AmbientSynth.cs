namespace SpaceTrauma.Game;

public enum AmbientLoop { Hull, Vents, Hum, Reactor, Engine, Bellows, Electronics, Pipes }

public enum AmbientShot { Tick, Drip, Steam, Clunk }

public static class AmbientSynth
{
    private const int Seconds = 8;
    private const int Length = Seconds * Synth.Rate;
    private const int Blend = Synth.Rate;

    public static float[] Loop(AmbientLoop kind) => Synth.Finish(kind switch
    {
        AmbientLoop.Hull => Hull(),
        AmbientLoop.Vents => Vents(),
        AmbientLoop.Hum => Hum(),
        AmbientLoop.Reactor => Reactor(),
        AmbientLoop.Engine => Engine(),
        AmbientLoop.Bellows => Bellows(),
        AmbientLoop.Electronics => Electronics(),
        _ => Pipes()
    }, 0.6f, false);

    public static float[] Shot(AmbientShot kind, int seed)
    {
        var random = new Random(seed);
        var pitch = 0.8f + random.NextSingle() * 0.45f;
        float[] output;
        switch (kind)
        {
            case AmbientShot.Tick:
                output = new float[Synth.Rate];
                Synth.Strike(output, 0, random, pitch, 1f, [(640f, 0.12f, 1f), (1490f, 0.08f, 0.5f), (2630f, 0.05f, 0.25f)], 0.4f);
                Synth.Strike(output, (int)(0.19f * Synth.Rate), random, pitch * 1.05f, 0.4f, [(640f, 0.1f, 1f), (1490f, 0.06f, 0.5f)], 0.3f);
                break;
            case AmbientShot.Drip:
                output = new float[Synth.Rate / 2];
                var phase = 0f;
                for (var i = 0; i < output.Length; i++)
                {
                    var time = i / (float)Synth.Rate;
                    phase += (700f + 900f * MathF.Min(1f, time * 18f)) * pitch / Synth.Rate;
                    output[i] = MathF.Sin(MathF.Tau * phase) * MathF.Exp(-time * 34f) * MathF.Min(1f, time * 700f);
                }
                break;
            case AmbientShot.Steam:
                output = new float[(int)(2.2f * Synth.Rate)];
                var low = new Synth.Band();
                var high = new Synth.Band();
                for (var i = 0; i < output.Length; i++)
                {
                    var progress = i / (float)output.Length;
                    var noise = Synth.Noise(random);
                    output[i] = (low.Run(noise, 1900f * pitch, 1400f) + high.Run(noise, 4600f * pitch, 3000f) * 0.6f) *
                                MathF.Min(1f, progress * 25f) * MathF.Pow(1f - progress, 1.8f);
                }
                break;
            default:
                output = new float[(int)(1.4f * Synth.Rate)];
                Synth.Strike(output, 0, random, pitch, 1f, [(132f, 0.16f, 1f), (247f, 0.2f, 0.8f), (418f, 0.16f, 0.5f), (703f, 0.09f, 0.3f)], 0.5f);
                Synth.Strike(output, (int)(0.31f * Synth.Rate), random, pitch * 0.9f, 0.6f, [(132f, 0.16f, 1f), (247f, 0.2f, 0.7f), (418f, 0.12f, 0.4f)], 0.4f);
                break;
        }
        return Synth.Finish(output, 0.7f);
    }

    private static float[] Hull()
    {
        var air = Noise(11, (165f, 40f, 2.2f), (270f, 50f, 1.5f), (440f, 70f, 0.8f));
        return Mix(air, (time, noise) => noise * (0.6f + 0.4f * Wave(time, 0.125f)) +
            0.05f * Wave(time, 110f) * (0.6f + 0.4f * Wave(time, 0.25f)) +
            0.035f * Wave(time, 164.5f) * (0.6f + 0.4f * Wave(time, 0.375f)) +
            0.02f * Wave(time, 233f) * (0.5f + 0.5f * Wave(time, 0.125f)));
    }

    private static float[] Vents()
    {
        var air = Noise(12, (320f, 260f, 1f), (850f, 700f, 0.7f), (2300f, 1900f, 0.28f));
        return Mix(air, (time, noise) => noise * (0.85f + 0.15f * Wave(time, 0.25f)) +
            0.025f * Wave(time, 118f) + 0.02f * Wave(time, 236f) + 0.012f * Wave(time, 354.5f));
    }

    private static float[] Hum() => Mix(Noise(13, (600f, 300f, 0.15f)), (time, noise) => noise +
        0.3f * Wave(time, 100f) + 0.26f * Wave(time, 200f) + 0.16f * Wave(time, 300.125f) +
        0.1f * Wave(time, 400f) * (0.7f + 0.3f * Wave(time, 0.25f)) + 0.05f * Wave(time, 600.25f));

    private static float[] Reactor() => Mix(Noise(14, (240f, 120f, 1f), (620f, 300f, 0.5f)), (time, noise) =>
    {
        var pulse = MathF.Pow(0.5f + 0.5f * Wave(time, 0.75f), 2.5f);
        return (0.3f + pulse) * (noise * 0.6f + 0.2f * Wave(time, 75f) + 0.24f * Wave(time, 150f) +
                                 0.18f * Wave(time, 225.5f) + 0.1f * Wave(time, 301f) + 0.06f * Wave(time, 452f));
    });

    private static float[] Engine() => Mix(Noise(15, (145f, 60f, 1.6f), (330f, 110f, 1.2f), (720f, 260f, 0.7f)), (time, noise) =>
    {
        var stroke = MathF.Exp(-(time * 5.5f % 1f) * 4f) + 0.5f * MathF.Exp(-((time * 5.5f + 0.4f) % 1f) * 6f);
        return noise * (0.25f + stroke) + 0.12f * Wave(time, 88f) + 0.1f * Wave(time, 176f) + 0.05f * Wave(time, 264.5f);
    });

    private static float[] Bellows()
    {
        var output = Mix(Noise(16, (480f, 380f, 1.1f), (1300f, 900f, 0.5f)), (time, noise) =>
        {
            var cycle = time % 4f;
            var breath = cycle < 1.7f ? MathF.Sin(MathF.PI * cycle / 1.7f) * 0.7f
                : cycle is > 2f and < 3.8f ? MathF.Sin(MathF.PI * (cycle - 2f) / 1.8f) : 0f;
            return noise * (0.08f + breath) + 0.05f * Wave(time, 140f);
        });
        var random = new Random(17);
        foreach (var at in new[] { 1.8f, 3.4f, 5.8f, 6.9f })
        {
            Synth.Strike(output, (int)(at * Synth.Rate), random, 1f, 0.2f, [(150f, 0.08f, 1f), (310f, 0.08f, 0.7f), (560f, 0.05f, 0.4f)], 0.4f);
        }
        return output;
    }

    private static float[] Electronics()
    {
        var output = Mix(Noise(18, (1400f, 500f, 0.12f)), (time, noise) => noise +
            0.03f * Wave(time, 240f) + 0.025f * Wave(time, 480f) + 0.01f * Wave(time, 1210f) * (0.5f + 0.5f * Wave(time, 0.5f)));
        var random = new Random(19);
        for (var i = 0; i < 26; i++)
        {
            Synth.Strike(output, (int)(random.NextSingle() * 7.6f * Synth.Rate), random, 1f, 0.04f + random.NextSingle() * 0.05f,
                [(1300f, 0.012f, 1f), (3100f, 0.008f, 0.6f)], 0.6f);
        }
        foreach (var at in new[] { 1f, 5f })
        {
            Synth.Strike(output, (int)(at * Synth.Rate), random, 1f, 0.09f, [(880f, 0.28f, 1f), (1760f, 0.12f, 0.2f)], 0f);
        }
        return output;
    }

    private static float[] Pipes()
    {
        var output = Mix(Noise(20, (380f, 160f, 1f), (760f, 220f, 0.6f)), (time, noise) =>
            noise * (0.35f + 0.35f * MathF.Abs(Wave(time, 1.375f) * Wave(time, 0.875f)) + 0.2f * MathF.Abs(Wave(time, 3.125f))));
        var random = new Random(21);
        for (var i = 0; i < 9; i++)
        {
            Synth.Strike(output, (int)(random.NextSingle() * 7f * Synth.Rate), random, 0.8f + random.NextSingle() * 0.5f, 0.05f,
                [(420f, 0.09f, 1f), (910f, 0.06f, 0.6f)], 0.2f);
        }
        return output;
    }

    private static float[] Noise(int seed, params (float Center, float Width, float Level)[] bands)
    {
        var random = new Random(seed);
        var filters = bands.Select(_ => new Synth.Band()).ToArray();
        var raw = new float[Length + Blend];
        for (var i = 0; i < raw.Length; i++)
        {
            var noise = Synth.Noise(random);
            for (var b = 0; b < bands.Length; b++)
            {
                raw[i] += filters[b].Run(noise, bands[b].Center, bands[b].Width) * bands[b].Level;
            }
        }
        var output = raw[..Length];
        for (var i = 0; i < Blend; i++)
        {
            var share = i / (float)Blend * MathF.PI * 0.5f;
            output[i] = raw[i] * MathF.Sin(share) + raw[Length + i] * MathF.Cos(share);
        }
        return output;
    }

    private static float[] Mix(float[] noise, Func<float, float, float> shape)
    {
        for (var i = 0; i < noise.Length; i++)
        {
            noise[i] = shape(i / (float)Synth.Rate, noise[i]);
        }
        return noise;
    }

    private static float Wave(float time, float frequency) => (float)Math.Sin(Math.Tau * ((double)time * frequency % 1d));
}
