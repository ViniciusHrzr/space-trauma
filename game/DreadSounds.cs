using Godot;

namespace SpaceTrauma.Game;

public enum DreadSound { Whisper, Step, Knock, Relay, Scrape, Groan, Breath, Heart }

public static class DreadSounds
{
    private static readonly Task<Dictionary<DreadSound, byte[][]>> Data = Task.Run(Render);
    private static readonly Dictionary<(DreadSound, int), AudioStreamWav> Streams = [];

    public static bool Ready => Data.IsCompletedSuccessfully;

    public static Task Prepare() => Data;

    public static AudioStreamWav Pick(DreadSound sound, int seed)
    {
        var options = Data.Result[sound];
        var index = (int)((uint)seed % (uint)options.Length);
        if (!Streams.TryGetValue((sound, index), out var stream))
        {
            stream = new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits,
                MixRate = Synth.Rate,
                Data = options[index]
            };
            Streams[(sound, index)] = stream;
        }
        return stream;
    }

    private static Dictionary<DreadSound, byte[][]> Render() => new()
    {
        [DreadSound.Whisper] = Synth.Phrases.Select((phrase, i) => Synth.Encode(Synth.Whisper(phrase, 100 + i))).ToArray(),
        [DreadSound.Step] = Make(5, Synth.Step),
        [DreadSound.Knock] = Make(4, Synth.Knock),
        [DreadSound.Relay] = Make(2, Synth.Relay),
        [DreadSound.Scrape] = Make(3, seed => Synth.Scrape(seed)),
        [DreadSound.Groan] = Make(3, seed => Synth.Groan(seed)),
        [DreadSound.Breath] = Make(2, Synth.Breath),
        [DreadSound.Heart] = Make(1, _ => Synth.Heart())
    };

    private static byte[][] Make(int count, Func<int, float[]> render) =>
        Enumerable.Range(1, count).Select(seed => Synth.Encode(render(seed * 37))).ToArray();
}
