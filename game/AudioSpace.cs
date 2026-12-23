using Godot;

namespace SpaceTrauma.Game;

public static class AudioSpace
{
    public const string ShipBus = "Ship";
    public const string BodyBus = "Body";

    private const float VacuumCutoff = 260f;
    private const float OpenCutoff = 16000f;
    private const float VacuumVolume = -16f;
    private const float SilentVolume = -60f;

    private static AudioEffectLowPassFilter _filter = null!;
    private static AudioEffectReverb _reverb = null!;
    private static float _air = 1f;
    private static float _hush;

    public static float Cutoff => _filter.CutoffHz;
    public static float ShipVolume => AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex(ShipBus));
    public static float Hush => _hush;

    public static void Setup()
    {
        if (AudioServer.GetBusIndex(ShipBus) < 0)
        {
            var ship = AddBus(ShipBus);
            AudioServer.AddBusEffect(ship, new AudioEffectReverb { RoomSize = 0.62f, Damping = 0.55f, Wet = 0.16f, Dry = 0.95f, Hipass = 0.12f });
            AudioServer.AddBusEffect(ship, new AudioEffectLowPassFilter { CutoffHz = OpenCutoff, Resonance = 0.4f });
            AddBus(BodyBus);
            AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -0.5f });
        }
        var bus = AudioServer.GetBusIndex(ShipBus);
        _reverb = (AudioEffectReverb)AudioServer.GetBusEffect(bus, 0);
        _filter = (AudioEffectLowPassFilter)AudioServer.GetBusEffect(bus, 1);
        _air = 1f;
        _hush = 0f;
        Apply();
    }

    public static void Blend(float air, bool hushed, float delta)
    {
        _air = Mathf.Lerp(_air, Mathf.Clamp(air, 0f, 1f), Mathf.Min(1f, delta * 4f));
        _hush = Mathf.MoveToward(_hush, hushed ? 1f : 0f, delta * (hushed ? 5f : 0.7f));
        Apply();
    }

    public static void Break()
    {
        _hush = 0f;
        Apply();
    }

    private static void Apply()
    {
        var open = Mathf.Pow(_air, 0.6f);
        _filter.CutoffHz = VacuumCutoff * Mathf.Pow(OpenCutoff / VacuumCutoff, open);
        _reverb.Wet = 0.16f * open;
        var volume = Mathf.Lerp(VacuumVolume, 0f, open);
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(ShipBus), Mathf.Lerp(volume, SilentVolume, _hush));
    }

    private static int AddBus(string name)
    {
        AudioServer.AddBus();
        var index = AudioServer.BusCount - 1;
        AudioServer.SetBusName(index, name);
        AudioServer.SetBusSend(index, "Master");
        return index;
    }
}
