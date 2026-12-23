using Godot;

namespace SpaceTrauma.Game;

public static class CreatureSounds
{
    private const int Rate = 22050;

    public static readonly AudioStreamWav Hiss = Make(0.7f, (time, noise) => noise * Swell(time, 0.12f, 0.7f) * (0.5f + 0.2f * Tone(time, 27f)));
    public static readonly AudioStreamWav Growl = Make(1.3f, (time, noise) =>
        (Tone(time, 52f + 6f * Tone(time, 3f)) * 0.5f + Tone(time, 79f) * 0.25f + noise * 0.12f) * Swell(time, 0.3f, 1.3f) * (0.6f + 0.4f * Tone(time, 23f)));
    public static readonly AudioStreamWav Screech = Make(0.75f, (time, noise) =>
        (Tone(time, 620f - 380f * time + 60f * Tone(time, 41f)) * 0.4f + Tone(time, 911f - 520f * time) * 0.2f + noise * 0.25f) * Swell(time, 0.04f, 0.75f));
    public static readonly AudioStreamWav Bite = Make(0.28f, (time, noise) =>
        noise * (MathF.Exp(-time * 28f) + 0.8f * MathF.Exp(-MathF.Abs(time - 0.09f) * 70f)) + Tone(time, 95f) * MathF.Exp(-time * 16f) * 0.7f);
    public static readonly AudioStreamWav Claw = Make(0.07f, (time, noise) => noise * MathF.Exp(-time * 90f) * 0.7f + Tone(time, 1750f) * MathF.Exp(-time * 120f) * 0.3f);
    public static readonly AudioStreamWav Thud = Make(0.6f, (time, noise) =>
        Tone(time, 66f - 30f * time) * MathF.Exp(-time * 9f) + noise * MathF.Exp(-time * 45f) * 0.6f + Tone(time, 213f) * MathF.Exp(-time * 13f) * 0.25f);
    public static readonly AudioStreamWav Scrape = Make(0.9f, (time, noise) =>
        (noise * 0.4f + Tone(time, 340f + 90f * Tone(time, 7f)) * 0.2f) * Swell(time, 0.2f, 0.9f) * (0.5f + 0.5f * Tone(time, 11f)));

    private static float Tone(float time, float frequency) => MathF.Sin(MathF.Tau * frequency * time);

    private static float Swell(float time, float rise, float length) =>
        time < rise ? time / rise : MathF.Max(0f, 1f - (time - rise) / (length - rise));

    private static AudioStreamWav Make(float seconds, Func<float, float, float> shape)
    {
        var random = new Random(11);
        var data = new byte[(int)(seconds * Rate) * 2];
        for (var i = 0; i < data.Length / 2; i++)
        {
            var sample = shape(i / (float)Rate, random.NextSingle() * 2f - 1f);
            BitConverter.TryWriteBytes(data.AsSpan(i * 2), (short)(Math.Clamp(sample, -1f, 1f) * 30000f));
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = data };
    }
}
