using System.Numerics;

namespace SpaceTrauma.Sim;

internal static class Atmosphere
{
    public static void Step(Ship ship, float delta)
    {
        foreach (var door in ship.Doors)
        {
            door.Flow = 0f;
        }
        foreach (var breach in ship.Breaches)
        {
            breach.VolumetricFlow = 0f;
        }
        var step = delta / Tuning.AtmosphereSubsteps;
        for (var i = 0; i < Tuning.AtmosphereSubsteps; i++)
        {
            foreach (var breach in ship.Breaches)
            {
                Vent(ship.Room(breach.Room), breach, step);
            }
            foreach (var door in ship.Doors)
            {
                if (door.Open)
                {
                    Exchange(ship.Room(door.Def.A), ship.Room(door.Def.B), door, step);
                }
            }
        }
        foreach (var door in ship.Doors)
        {
            door.Flow /= Tuning.AtmosphereSubsteps;
        }
        foreach (var breach in ship.Breaches)
        {
            breach.VolumetricFlow /= Tuning.AtmosphereSubsteps;
        }
    }

    public static Vector3 WindAt(Ship ship, RoomId roomId, Vector3 point)
    {
        var wind = Vector3.Zero;
        foreach (var breach in ship.Breaches)
        {
            if (breach.Room == roomId)
            {
                wind += Pull(point, breach.Position, breach.VolumetricFlow);
            }
        }
        foreach (var door in ship.Doors)
        {
            if (door.Def.A == roomId)
            {
                wind += Pull(point, door.Def.Center, door.Flow);
            }
            else if (door.Def.B == roomId)
            {
                wind += Pull(point, door.Def.Center, -door.Flow);
            }
        }
        var speed = wind.Length();
        return speed > Tuning.WindMaximum ? wind * (Tuning.WindMaximum / speed) : wind;
    }

    private static Vector3 Pull(Vector3 point, Vector3 opening, float flow)
    {
        var offset = opening - point;
        var distance = offset.Length();
        return distance < 0.05f
            ? Vector3.Zero
            : offset / distance * (Tuning.WindScale * flow / (distance + 1f));
    }

    private static void Vent(Room room, Breach breach, float step)
    {
        if (room.Moles < 0.01f)
        {
            return;
        }
        var flow = Tuning.BreachDischarge * breach.LeakArea * room.Pressure * Tuning.ChokedFactor /
                   MathF.Sqrt(Tuning.MolarMass * Tuning.GasConstant * room.Temperature);
        var moved = MathF.Min(flow * step, room.Moles * 0.5f);
        breach.VolumetricFlow += moved / step * room.Def.Volume / room.Moles;
        Remove(room, moved);
    }

    private static void Exchange(Room a, Room b, Door door, float step)
    {
        var difference = a.Pressure - b.Pressure;
        var source = difference >= 0f ? a : b;
        var target = difference >= 0f ? b : a;
        if (source.Moles < 0.01f || MathF.Abs(difference) < 0.01f)
        {
            return;
        }
        var drop = MathF.Min(MathF.Abs(difference), source.Pressure * 0.47f);
        var flow = Tuning.DoorDischarge * door.Def.Area * MathF.Sqrt(2f * source.Density * drop) / Tuning.MolarMass;
        var balance = MathF.Abs(difference) /
                      (1.4f * Tuning.GasConstant * source.Temperature * (1f / a.Def.Volume + 1f / b.Def.Volume));
        var moved = MathF.Min(flow * step, MathF.Min(balance * 0.5f, source.Moles * 0.5f));
        door.Flow += moved / step * source.Def.Volume / source.Moles * MathF.Sign(difference);
        var oxygen = moved * source.Oxygen / source.Moles;
        var temperature = source.Temperature;
        Remove(source, moved);
        target.Add(oxygen, moved - oxygen, temperature, Tuning.HeatCapacityPressure);
    }

    private static void Remove(Room room, float moles)
    {
        var oxygen = moles * room.Oxygen / room.Moles;
        room.Add(-oxygen, oxygen - moles, room.Temperature, Tuning.HeatCapacityPressure);
    }
}
