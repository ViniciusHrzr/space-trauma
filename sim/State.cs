using System.Numerics;

namespace SpaceTrauma.Sim;

public sealed class Room(RoomDef def)
{
    public RoomDef Def { get; } = def;
    public float Oxygen { get; internal set; } =
        Tuning.OxygenFraction * StandardMoles(def.Volume);
    public float Inert { get; internal set; } =
        (1f - Tuning.OxygenFraction) * StandardMoles(def.Volume);
    public float Temperature { get; internal set; } = Tuning.StandardTemperature;
    public float WallTemperature { get; internal set; } = Tuning.StandardTemperature;
    public float HullIntegrity { get; internal set; } = 1f;
    public GravityMode GravityMode { get; internal set; } = GravityMode.Down;
    internal bool GravityFaulty { get; set; }

    public float Moles => Oxygen + Inert;
    public float Pressure => Moles * Tuning.GasConstant * Temperature / Def.Volume;
    public float OxygenPressure => Oxygen * Tuning.GasConstant * Temperature / Def.Volume;
    public float Density => Moles * Tuning.MolarMass / Def.Volume;

    public static float StandardMoles(float volume) =>
        Tuning.StandardPressure * volume / (Tuning.GasConstant * Tuning.StandardTemperature);

    internal void Refill()
    {
        Oxygen = Tuning.OxygenFraction * StandardMoles(Def.Volume);
        Inert = (1f - Tuning.OxygenFraction) * StandardMoles(Def.Volume);
        Temperature = Tuning.StandardTemperature;
        WallTemperature = Tuning.StandardTemperature;
    }

    internal void Add(float oxygen, float inert, float temperature, float heatCapacity)
    {
        var before = Moles;
        var added = oxygen + inert;
        var after = before + added;
        Oxygen = MathF.Max(0f, Oxygen + oxygen);
        Inert = MathF.Max(0f, Inert + inert);
        if (after <= 0.001f)
        {
            return;
        }
        var energy = before * Temperature + added * temperature * heatCapacity / Tuning.HeatCapacityVolume;
        Temperature = Math.Clamp(energy / after, 60f, 2000f);
    }
}

public sealed class Door(DoorDef def)
{
    public DoorDef Def { get; } = def;
    public bool Open { get; internal set; } = !def.IsHatch;
    public float Flow { get; internal set; }
}

public sealed class Breach(int id, RoomId room, Face face, Vector3 position, float radius)
{
    public int Id { get; } = id;
    public RoomId Room { get; } = room;
    public Face Face { get; } = face;
    public Vector3 Position { get; } = position;
    public float Radius { get; } = radius;
    public float WeldProgress { get; internal set; }
    public float VolumetricFlow { get; internal set; }
    public float OpenArea => MathF.PI * Radius * Radius * (1f - WeldProgress);
    public float LeakArea => OpenArea * Tuning.BreachLeakFraction;
    public bool Sealed => WeldProgress >= 1f;
}

public sealed class ShipSystem(SystemDef def)
{
    public SystemDef Def { get; } = def;
    public float Integrity { get; internal set; } = 1f;
    public bool Intact => Integrity > Tuning.FailureThreshold;
}

public sealed class Crew(int id)
{
    public int Id { get; } = id;
    public RoomId? Room { get; set; }
    public Vector3? Position { get; set; }
    public float Oxygenation { get; internal set; } = 1f;
    public float Health { get; internal set; } = 1f;
    public float ReviveProgress { get; internal set; }
    public bool Down => Health <= 0f;
}

public sealed class Cargo(int id, Vector3 position)
{
    public int Id { get; } = id;
    public Vector3 Position { get; set; } = position;
    public Quaternion Turn { get; set; } = Quaternion.Identity;
    public int Holder { get; internal set; }
    public bool Lost { get; internal set; }
}

public sealed record Meteor(RoomId Room, Face Face, Vector3 Target, float Mass, float Speed)
{
    public float Remaining { get; internal set; }
    public float EnergyMegajoules => 0.5f * Mass * Speed * Speed / 1_000_000f;
}
