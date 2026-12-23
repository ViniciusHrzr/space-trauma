namespace SpaceTrauma.Game;

public static class Synth
{
    public const int Rate = 44100;

    private static readonly Dictionary<char, float[]> Vowels = new()
    {
        ['a'] = [850f, 1350f, 2650f],
        ['e'] = [520f, 1950f, 2700f],
        ['i'] = [360f, 2350f, 3050f],
        ['o'] = [560f, 960f, 2500f],
        ['u'] = [400f, 820f, 2350f],
        ['~'] = [650f, 1150f, 2200f]
    };

    private static readonly Dictionary<char, (float Center, float Width, float Level, float Seconds, bool Stop)> Consonants = new()
    {
        ['s'] = (6200f, 2600f, 0.55f, 0.15f, false),
        ['x'] = (3300f, 1500f, 0.6f, 0.14f, false),
        ['f'] = (4500f, 5000f, 0.22f, 0.09f, false),
        ['v'] = (1700f, 2400f, 0.2f, 0.07f, false),
        ['r'] = (1500f, 900f, 0.35f, 0.06f, false),
        ['m'] = (350f, 300f, 0.25f, 0.08f, false),
        ['n'] = (1500f, 700f, 0.2f, 0.07f, false),
        ['t'] = (4200f, 3000f, 0.7f, 0.025f, true),
        ['d'] = (3000f, 2400f, 0.4f, 0.025f, true),
        ['k'] = (1900f, 1100f, 0.65f, 0.035f, true),
        ['p'] = (900f, 1200f, 0.55f, 0.02f, true),
        ['b'] = (700f, 900f, 0.4f, 0.02f, true)
    };

    public static readonly string[] Phrases =
    [
        "atrais di vose",
        "eu to aki",
        "abri a porta",
        "n~u dormi",
        "tem ali fora",
        "vose n~u ta sozinu"
    ];

    internal sealed class Band
    {
        private float _x1, _x2, _y1, _y2;

        public float Run(float input, float center, float width)
        {
            var omega = MathF.Tau * Math.Clamp(center, 20f, Rate * 0.45f) / Rate;
            var alpha = MathF.Sin(omega) * width / (2f * center);
            var scale = 1f / (1f + alpha);
            var output = (alpha * (input - _x2) + 2f * MathF.Cos(omega) * _y1 - (1f - alpha) * _y2) * scale;
            _x2 = _x1;
            _x1 = input;
            _y2 = _y1;
            _y1 = output;
            return output;
        }
    }

    public static float[] Whisper(string phrase, int seed)
    {
        var random = new Random(seed);
        var voice = new List<float>();
        var formants = new[] { new Band(), new Band(), new Band() };
        var hiss = new Band();
        var place = (float[])Vowels['a'].Clone();
        var level = 0f;
        foreach (var letter in phrase)
        {
            if (Vowels.TryGetValue(letter, out var vowel))
            {
                var length = (int)((0.11f + random.NextSingle() * 0.09f) * Rate);
                for (var i = 0; i < length; i++)
                {
                    var progress = i / (float)length;
                    for (var f = 0; f < 3; f++)
                    {
                        place[f] += (vowel[f] - place[f]) * 0.0009f;
                    }
                    level += ((0.55f + 0.45f * MathF.Sin(MathF.PI * progress)) - level) * 0.002f;
                    var noise = Noise(random);
                    voice.Add(level * (formants[0].Run(noise, place[0], 130f) * 2.2f +
                                       formants[1].Run(noise, place[1], 170f) * 2f +
                                       formants[2].Run(noise, place[2], 260f) * 1.1f +
                                       noise * 0.015f));
                }
            }
            else if (Consonants.TryGetValue(letter, out var shape))
            {
                if (shape.Stop)
                {
                    voice.AddRange(new float[(int)(0.045f * Rate)]);
                    level = 0f;
                }
                var length = (int)(shape.Seconds * (0.85f + random.NextSingle() * 0.4f) * Rate);
                for (var i = 0; i < length; i++)
                {
                    var progress = i / (float)length;
                    var shapeLevel = shape.Stop ? 1f - progress : MathF.Sin(MathF.PI * progress);
                    level *= 0.9993f;
                    voice.Add(hiss.Run(Noise(random), shape.Center, shape.Width) * shape.Level * shapeLevel);
                }
            }
            else
            {
                voice.AddRange(new float[(int)((0.05f + random.NextSingle() * 0.08f) * Rate)]);
                level = 0f;
            }
        }
        var output = new float[voice.Count + (int)(0.7f * Rate)];
        for (var i = 0; i < voice.Count; i++)
        {
            output[i] += voice[i];
            output[i + (int)(0.083f * Rate)] += voice[i] * 0.32f;
            output[i + (int)(0.31f * Rate)] += voice[voice.Count - 1 - i] * 0.16f;
        }
        return Finish(output, 0.8f);
    }

    public static float[] Step(int seed)
    {
        var random = new Random(seed);
        var output = new float[(int)(0.55f * Rate)];
        var pitch = 0.92f + random.NextSingle() * 0.16f;
        Strike(output, 0, random, pitch, 1f, [(82f, 0.05f, 1.6f), (180f, 0.05f, 1.1f), (347f, 0.06f, 0.25f), (497f, 0.03f, 0.5f), (1043f, 0.05f, 0.12f), (1790f, 0.03f, 0.07f)], 0.35f);
        var toe = (int)((0.075f + random.NextSingle() * 0.03f) * Rate);
        Strike(output, toe, random, pitch * 1.12f, 0.45f, [(96f, 0.04f, 1.2f), (196f, 0.045f, 0.8f), (541f, 0.03f, 0.35f), (870f, 0.04f, 0.2f)], 0.45f);
        return Finish(output, 0.85f);
    }

    public static float[] Knock(int seed)
    {
        var random = new Random(seed);
        var output = new float[(int)(2.6f * Rate)];
        var pitch = 0.88f + random.NextSingle() * 0.24f;
        Strike(output, 0, random, pitch, 1f,
            [(61f, 0.35f, 1.3f), (98f, 0.5f, 1f), (147f, 0.42f, 0.75f), (233f, 0.36f, 0.5f), (341f, 0.3f, 0.34f), (518f, 0.2f, 0.2f), (787f, 0.13f, 0.12f), (1290f, 0.07f, 0.06f)], 0.4f);
        return Finish(output, 0.95f);
    }

    public static float[] Relay(int seed)
    {
        var random = new Random(seed);
        var output = new float[(int)(0.5f * Rate)];
        Strike(output, 0, random, 1f, 1f, [(118f, 0.06f, 1f), (407f, 0.05f, 0.6f), (1130f, 0.03f, 0.3f), (2380f, 0.02f, 0.2f)], 0.7f);
        return Finish(output, 0.7f);
    }

    public static float[] Scrape(int seed, float seconds = 3.6f)
    {
        var random = new Random(seed);
        var output = new float[(int)(seconds * Rate)];
        var bands = new[] { new Band(), new Band(), new Band(), new Band() };
        float[] centers = [173f, 452f, 890f, 1720f];
        float[] widths = [22f, 45f, 80f, 190f];
        float[] levels = [3.4f, 2.6f, 1.6f, 0.7f];
        var grip = 0f;
        var next = 0;
        var bend = 0f;
        var target = 0f;
        for (var i = 0; i < output.Length; i++)
        {
            var progress = i / (float)output.Length;
            if (i >= next)
            {
                grip = 0.3f + random.NextSingle() * 0.7f;
                next = i + (int)(Rate / (14f + 34f * random.NextSingle()));
                target = random.NextSingle() * 2f - 1f;
            }
            grip *= 0.9988f;
            bend += (target - bend) * 0.0004f;
            var source = Noise(random) * grip;
            var envelope = MathF.Pow(MathF.Sin(MathF.PI * progress), 0.7f) * (0.7f + 0.3f * MathF.Sin(progress * 17f));
            for (var b = 0; b < bands.Length; b++)
            {
                output[i] += bands[b].Run(source, centers[b] * (1f + 0.09f * bend), widths[b]) * levels[b] * envelope;
            }
        }
        return Finish(output, 0.8f);
    }

    public static float[] Groan(int seed, float seconds = 4.5f)
    {
        var random = new Random(seed);
        var output = new float[(int)(seconds * Rate)];
        var bands = new[] { new Band(), new Band(), new Band() };
        var phase = 0f;
        var wander = 0f;
        var start = 54f + random.NextSingle() * 14f;
        for (var i = 0; i < output.Length; i++)
        {
            var progress = i / (float)output.Length;
            wander += (Noise(random) * 9f - wander) * 0.0015f;
            var frequency = start * (1f + 0.35f * MathF.Sin(MathF.PI * progress) - 0.25f * progress) + wander * 6f;
            phase = (phase + frequency / Rate) % 1f;
            var source = (phase * 2f - 1f) * 0.7f + Noise(random) * 0.12f;
            var envelope = MathF.Pow(MathF.Sin(MathF.PI * progress), 1.4f);
            var glide = 1f + 0.25f * MathF.Sin(MathF.PI * progress);
            output[i] = envelope * (bands[0].Run(source, 128f * glide, 30f) * 2.2f +
                                    bands[1].Run(source, 291f * glide, 45f) * 1.7f +
                                    bands[2].Run(source, 634f * glide, 90f) * 1.1f);
        }
        return Finish(output, 0.8f);
    }

    public static float[] Breath(int seed)
    {
        var random = new Random(seed);
        var output = new float[(int)(1.7f * Rate)];
        var low = new Band();
        var high = new Band();
        for (var i = 0; i < output.Length; i++)
        {
            var progress = i / (float)output.Length;
            var envelope = MathF.Min(1f, progress * 7f) * MathF.Pow(1f - progress, 1.6f);
            var noise = Noise(random);
            output[i] = envelope * (low.Run(noise, 620f - 180f * progress, 420f) * 1.6f + high.Run(noise, 1750f - 400f * progress, 800f));
        }
        return Finish(output, 0.7f);
    }

    public static float[] Heart()
    {
        var output = new float[(int)(0.6f * Rate)];
        foreach (var (at, level) in new[] { (0f, 1f), (0.21f, 0.7f) })
        {
            var phase = 0f;
            for (var i = 0; i < (int)(0.2f * Rate); i++)
            {
                var time = i / (float)Rate;
                phase += (46f + 46f * MathF.Exp(-time * 38f)) / Rate;
                output[(int)(at * Rate) + i] += MathF.Sin(MathF.Tau * phase) * MathF.Exp(-time * 21f) * MathF.Min(1f, time * 260f) * level;
            }
        }
        return Finish(output, 0.9f);
    }

    public static byte[] Encode(float[] samples)
    {
        var data = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            BitConverter.TryWriteBytes(data.AsSpan(i * 2), (short)(Math.Clamp(samples[i], -1f, 1f) * short.MaxValue));
        }
        return data;
    }

    internal static void Strike(float[] output, int offset, Random random, float pitch, float level,
        (float Frequency, float Decay, float Level)[] modes, float click)
    {
        foreach (var mode in modes)
        {
            var frequency = mode.Frequency * pitch * (0.985f + random.NextSingle() * 0.03f);
            var phase = random.NextSingle() * 0.4f;
            for (var i = offset; i < output.Length; i++)
            {
                var time = (i - offset) / (float)Rate;
                var envelope = MathF.Exp(-time / mode.Decay) * MathF.Min(1f, time * 900f);
                if (time > mode.Decay * 9f)
                {
                    break;
                }
                output[i] += MathF.Sin(MathF.Tau * (frequency * time) + phase) * envelope * mode.Level * level;
            }
        }
        var filter = new Band();
        for (var i = offset; i < Math.Min(output.Length, offset + (int)(0.05f * Rate)); i++)
        {
            var time = (i - offset) / (float)Rate;
            output[i] += filter.Run(Noise(random), 1500f * pitch, 1800f) * MathF.Exp(-time * 120f) * click * level * 2f;
        }
    }

    internal static float[] Finish(float[] samples, float peak, bool fadeOut = true)
    {
        var highest = 0f;
        foreach (var sample in samples)
        {
            highest = MathF.Max(highest, MathF.Abs(sample));
        }
        var fade = Math.Min(samples.Length / 4, Rate / 50);
        for (var i = 0; i < samples.Length; i++)
        {
            var tail = fadeOut ? MathF.Min(1f, (samples.Length - 1 - i) / (float)fade) : 1f;
            samples[i] *= peak / MathF.Max(highest, 0.0001f) * tail;
        }
        return samples;
    }

    internal static float Noise(Random random) => random.NextSingle() * 2f - 1f;
}
