using Godot;

namespace SpaceTrauma.Game;

public partial class Soundscape : AudioStreamPlayer
{
    private const int Rate = 22050;

    private readonly Random _random = new();
    private AudioStreamGeneratorPlayback? _playback;
    private double _phase;
    private double _groan;
    private float _low;
    private float _rumble;
    private float _windFilter;
    private float _impact;
    private float _output;
    private float _windLevel;
    private float _humLevel;

    public float Wind { get; set; }
    public float Power { get; set; } = 1f;
    public float Air { get; set; } = 1f;
    public float Fire { get; set; }
    public float Alarm { get; set; }
    public bool Welding { get; set; }

    public void Impact(float strength) => _impact = Mathf.Max(_impact, strength);

    public override void _Ready()
    {
        Stream = new AudioStreamGenerator { MixRate = Rate, BufferLength = 0.12f };
        VolumeDb = -6f;
        Play();
        _playback = GetStreamPlayback() as AudioStreamGeneratorPlayback;
    }

    public override void _Process(double delta)
    {
        if (_playback is null)
        {
            return;
        }
        var count = _playback.GetFramesAvailable();
        if (count <= 0)
        {
            return;
        }
        var frames = new Vector2[count];
        for (var i = 0; i < count; i++)
        {
            var sample = Next();
            frames[i] = new Vector2(sample, sample);
        }
        _playback.PushBuffer(frames);
    }

    private float Next()
    {
        _phase += 1d / Rate;
        _groan += 1d / Rate;
        _windLevel += (Wind - _windLevel) * 0.0004f;
        _humLevel += (Power - _humLevel) * 0.0002f;
        _impact *= 0.99988f;
        var noise = _random.NextSingle() * 2f - 1f;
        _low += (noise - _low) * 0.02f;
        _rumble += (noise - _rumble) * 0.006f;
        _windFilter += (noise - _windFilter) * (0.05f + 0.2f * _windLevel);
        var hum = (float)(Math.Sin(Math.Tau * 48d * _phase) * 0.12 + Math.Sin(Math.Tau * 72.7d * _phase) * 0.05) * _humLevel;
        var drone = (float)(Math.Sin(Math.Tau * 31d * _phase) * (0.05 + 0.05 * Math.Sin(_groan * 0.21)));
        var weld = Welding && _random.NextSingle() > 0.97f ? noise * 0.5f : 0f;
        var mix = hum + drone + _low * 0.12f + _windFilter * _windLevel * 0.9f + _rumble * _impact * 9f + weld;
        var crackle = _random.NextSingle() > 0.992f ? noise : 0f;
        mix += (crackle * 0.8f + _low * 0.8f) * Fire;
        if (Alarm > 0f && _phase * (0.8 + Alarm) % 1d < 0.35)
        {
            mix += (float)Math.Sin(Math.Tau * 410d * _phase) * 0.09f;
        }
        var openness = 0.012f + 0.6f * Air * Air;
        _output += (mix - _output) * openness;
        return Math.Clamp(_output * (0.35f + 0.65f * Air), -1f, 1f);
    }
}
