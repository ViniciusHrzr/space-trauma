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
    private float _step;
    private float _stepTone;
    private double _stepTime;
    private float _door;
    private double _doorTime;
    private float _creak;
    private double _creakTime;
    private double _creakWait = 6d;
    private float _creakPitch = 90f;
    private float _clink;
    private double _clinkTime;
    private float _clinkPitch = 1200f;
    private float _engineLevel;
    private double _enginePhase;
    private float _shot;
    private float _shotTone;
    private double _shotTime;

    public float Wind { get; set; }
    public float Power { get; set; } = 1f;
    public float Fire { get; set; }
    public float Alarm { get; set; }
    public bool Welding { get; set; }
    public float Clutter { get; set; }
    public float Engine { get; set; }

    public void Step(float strength)
    {
        _step = Mathf.Max(_step, strength);
        _stepTime = 0d;
        _stepTone = 150f + _random.NextSingle() * 60f;
    }

    public void Door(float strength)
    {
        _door = Mathf.Max(_door, strength);
        _doorTime = 0d;
    }

    public void Impact(float strength) => _impact = Mathf.Max(_impact, strength);

    public void Shot(float strength, float tone)
    {
        _shot = strength;
        _shotTone = tone;
        _shotTime = 0d;
    }

    public int Skips => _playback?.GetSkips() ?? 0;

    public override void _Ready()
    {
        Stream = new AudioStreamGenerator { MixRate = Rate, BufferLength = 0.12f };
        VolumeDb = -3f;
        Bus = AudioSpace.ShipBus;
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
        var hum = (float)(Math.Sin(Math.Tau * 48d * _phase) * 0.07 + Math.Sin(Math.Tau * 72.7d * _phase) * 0.05) * _humLevel;
        var drone = (float)(Math.Sin(Math.Tau * 31d * _phase) * (0.03 + 0.03 * Math.Sin(_groan * 0.21)));
        var weld = Welding && _random.NextSingle() > 0.97f ? noise * 0.5f : 0f;
        var mix = hum + drone + _low * 0.12f + _windFilter * _windLevel * 0.9f + _rumble * _impact * 9f + weld;
        var crackle = _random.NextSingle() > 0.992f ? noise : 0f;
        mix += (crackle * 0.8f + _low * 0.8f) * Fire;
        if (Alarm > 0f && _phase * (0.8 + Alarm) % 1d < 0.35)
        {
            mix += (float)Math.Sin(Math.Tau * 410d * _phase) * 0.09f;
        }
        mix += Steps(noise) + Doors(noise) + Creaks() + Clinks() + Motor() + Shots(noise);
        _output += (mix - _output) * 0.61f;
        return Math.Clamp(_output, -1f, 1f);
    }

    private float Steps(float noise)
    {
        if (_step < 0.001f)
        {
            return 0f;
        }
        _stepTime += 1d / Rate;
        var ring = Math.Sin(Math.Tau * _stepTone * _stepTime) * 0.4 + Math.Sin(Math.Tau * _stepTone * 2.76 * _stepTime) * 0.22 * Math.Exp(-_stepTime * 18d);
        var value = (float)(ring + noise * 0.5 * Math.Exp(-_stepTime * 90d)) * _step * (float)Math.Exp(-_stepTime * 22d);
        if (_stepTime > 0.35d)
        {
            _step = 0f;
        }
        return value * 0.75f;
    }

    private float Doors(float noise)
    {
        if (_door < 0.001f)
        {
            return 0f;
        }
        _doorTime += 1d / Rate;
        var motor = _doorTime < 0.4d ? Math.Sign(Math.Sin(Math.Tau * (70d + 90d * _doorTime) * _doorTime)) * 0.09 + noise * 0.1 : 0d;
        var after = _doorTime - 0.4d;
        var clunk = after > 0d ? (Math.Sin(Math.Tau * 62d * after) * 0.7 + noise * 0.3 * Math.Exp(-after * 60d)) * Math.Exp(-after * 9d) : 0d;
        var value = (float)(motor + clunk) * _door;
        if (_doorTime > 1.2d)
        {
            _door = 0f;
        }
        return value;
    }

    private float Creaks()
    {
        _creakWait -= 1d / Rate;
        if (_creakWait <= 0d)
        {
            _creakWait = 7d + _random.NextDouble() * 18d;
            _creak = 0.35f + _random.NextSingle() * 0.65f;
            _creakTime = 0d;
            _creakPitch = 55f + _random.NextSingle() * 90f;
        }
        if (_creak < 0.001f)
        {
            return 0f;
        }
        _creakTime += 1d / Rate;
        var bend = _creakPitch * (_creakTime + 0.02 * Math.Sin(Math.Tau * 3.1 * _creakTime) - 0.06 * _creakTime * _creakTime);
        var body = Math.Sin(Math.Tau * bend + 2.2 * Math.Sin(Math.Tau * bend * 1.51));
        var shape = Math.Sin(Math.PI * Math.Min(1d, _creakTime / 2.2d));
        if (_creakTime > 2.2d)
        {
            _creak = 0f;
        }
        return (float)(body * shape * shape) * _creak * 0.11f;
    }

    private float Clinks()
    {
        if (_clink < 0.002f && _random.NextDouble() < Clutter * 9d / Rate)
        {
            _clink = 0.2f + _random.NextSingle() * 0.5f;
            _clinkTime = 0d;
            _clinkPitch = 700f + _random.NextSingle() * 1900f;
        }
        _clink *= 0.9991f;
        _clinkTime += 1d / Rate;
        return (float)(Math.Sin(Math.Tau * _clinkPitch * _clinkTime) + 0.5 * Math.Sin(Math.Tau * _clinkPitch * 1.73 * _clinkTime)) * _clink * 0.12f;
    }

    private float Shots(float noise)
    {
        if (_shot < 0.001f)
        {
            return 0f;
        }
        _shotTime += 1d / Rate;
        var fall = _shotTone * (1d + 1.4 * Math.Exp(-_shotTime * 34d));
        var body = Math.Sin(Math.Tau * fall * _shotTime) * Math.Exp(-_shotTime * 15d);
        var value = (float)(body * 0.6 + noise * 0.55 * Math.Exp(-_shotTime * 48d)) * _shot;
        if (_shotTime > 0.4d)
        {
            _shot = 0f;
        }
        return value;
    }

    private float Motor()
    {
        _engineLevel += (Engine - _engineLevel) * 0.00006f;
        _enginePhase += (26d + 34d * _engineLevel) / Rate;
        var beat = Math.Sin(Math.Tau * _enginePhase);
        return (float)(beat + 0.4 * Math.Sin(Math.Tau * _enginePhase * 2.02)) * 0.13f * _engineLevel;
    }
}
