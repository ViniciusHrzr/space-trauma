using System.Numerics;

namespace SpaceTrauma.Sim;

public static class Snapshot
{
    public static byte[] Write(Ship ship)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(ship.Layout.Id);
        writer.Write(ship.AirReserve);
        writer.Write(ship.ReactorHeat);
        writer.Write(ship.Tripped);
        var voyage = ship.Voyage;
        writer.Write(voyage.Seed);
        writer.Write((byte)voyage.Stage);
        writer.Write((byte)voyage.Guidance);
        writer.Write(voyage.Pilot);
        Write(writer, voyage.Position);
        Write(writer, voyage.Velocity);
        Write(writer, voyage.Acceleration);
        Write(writer, voyage.Attitude);
        Write(writer, voyage.Spin);
        Write(writer, voyage.Twist);
        Write(writer, voyage.Stick);
        writer.Write(voyage.Throttle);
        writer.Write((short)voyage.Gate);
        writer.Write(voyage.Elapsed);
        writer.Write((byte)voyage.Delivered);
        foreach (var room in ship.Rooms)
        {
            writer.Write(room.Oxygen);
            writer.Write(room.Inert);
            writer.Write(room.Temperature);
            writer.Write(room.WallTemperature);
            writer.Write(room.HullIntegrity);
            writer.Write((byte)room.GravityMode);
        }
        foreach (var door in ship.Doors)
        {
            writer.Write(door.Open);
            writer.Write(door.Flow);
        }
        foreach (var system in ship.Systems)
        {
            writer.Write(system.Integrity);
        }
        foreach (var cargo in ship.Cargo)
        {
            Write(writer, cargo.Position);
            Write(writer, cargo.Turn);
            writer.Write(cargo.Holder);
            writer.Write(cargo.Lost);
        }
        writer.Write((byte)ship.Crew.Count);
        foreach (var member in ship.Crew)
        {
            writer.Write(member.Id);
            writer.Write(member.Health);
            writer.Write(member.Oxygenation);
            writer.Write(member.ReviveProgress);
        }
        writer.Write((ushort)ship.Breaches.Count);
        foreach (var breach in ship.Breaches)
        {
            writer.Write(breach.Id);
            writer.Write((byte)breach.Room);
            writer.Write((byte)breach.Face);
            writer.Write(breach.Position.X);
            writer.Write(breach.Position.Y);
            writer.Write(breach.Position.Z);
            writer.Write(breach.Radius);
            writer.Write(breach.WeldProgress);
            writer.Write(breach.VolumetricFlow);
        }
        writer.Write((byte)ship.Fires.Count);
        foreach (var fire in ship.Fires)
        {
            writer.Write(fire.Id);
            writer.Write((byte)fire.Room);
            writer.Write(fire.Position.X);
            writer.Write(fire.Position.Y);
            writer.Write(fire.Position.Z);
            writer.Write(fire.Intensity);
        }
        WriteCreatures(ship, writer);
        writer.Write((byte)ship.Meteors.Count);
        foreach (var meteor in ship.Meteors)
        {
            writer.Write((byte)meteor.Room);
            writer.Write((byte)meteor.Face);
            Write(writer, meteor.Target);
            writer.Write(meteor.Mass);
            writer.Write(meteor.Speed);
            writer.Write(meteor.Remaining);
        }
        WriteCombat(ship, writer);
        writer.Flush();
        return stream.ToArray();
    }

    public static void Apply(Ship ship, byte[] data)
    {
        using var reader = new BinaryReader(new MemoryStream(data));
        var layout = ShipLayout.Of(reader.ReadByte());
        if (ship.Layout != layout)
        {
            ship.Refit(layout);
        }
        ship.AirReserve = reader.ReadSingle();
        ship.ReactorHeat = reader.ReadSingle();
        ship.Tripped = reader.ReadBoolean();
        var voyage = ship.Voyage;
        voyage.Seed = reader.ReadInt32();
        voyage.Stage = (Stage)reader.ReadByte();
        voyage.Guidance = (Guidance)reader.ReadByte();
        voyage.Pilot = reader.ReadInt32();
        voyage.Position = ReadVector(reader);
        voyage.Velocity = ReadVector(reader);
        voyage.Acceleration = ReadVector(reader);
        voyage.Attitude = ReadTurn(reader);
        voyage.Spin = ReadVector(reader);
        voyage.Twist = ReadVector(reader);
        voyage.Stick = ReadVector(reader);
        voyage.Throttle = reader.ReadSingle();
        voyage.Gate = reader.ReadInt16();
        voyage.Elapsed = reader.ReadSingle();
        voyage.Delivered = reader.ReadByte();
        foreach (var room in ship.Rooms)
        {
            room.Oxygen = reader.ReadSingle();
            room.Inert = reader.ReadSingle();
            room.Temperature = reader.ReadSingle();
            room.WallTemperature = reader.ReadSingle();
            room.HullIntegrity = reader.ReadSingle();
            room.GravityMode = (GravityMode)reader.ReadByte();
        }
        foreach (var door in ship.Doors)
        {
            door.Open = reader.ReadBoolean();
            door.Flow = reader.ReadSingle();
        }
        foreach (var system in ship.Systems)
        {
            system.Integrity = reader.ReadSingle();
        }
        foreach (var cargo in ship.Cargo)
        {
            cargo.Position = ReadVector(reader);
            cargo.Turn = ReadTurn(reader);
            cargo.Holder = reader.ReadInt32();
            cargo.Lost = reader.ReadBoolean();
        }
        ReadCrew(ship, reader);
        ReadBreaches(ship, reader);
        ReadFires(ship, reader);
        ReadCreatures(ship, reader);
        ReadMeteors(ship, reader);
        ReadCombat(ship, reader);
    }

    private static void WriteCombat(Ship ship, BinaryWriter writer)
    {
        writer.Write(ship.Turret.Gunner);
        writer.Write(ship.Turret.Fired);
        Write(writer, ship.Turret.Aim);
        writer.Write((byte)ship.Hostiles.Count);
        foreach (var hostile in ship.Hostiles)
        {
            writer.Write(hostile.Id);
            writer.Write(hostile.Health);
            Write(writer, hostile.Position);
            Write(writer, hostile.Velocity);
        }
        writer.Write((byte)ship.Shots.Count);
        foreach (var shot in ship.Shots)
        {
            writer.Write(shot.Id);
            writer.Write(shot.Hostile);
            Write(writer, shot.Position);
            Write(writer, shot.Velocity);
        }
    }

    private static void ReadCombat(Ship ship, BinaryReader reader)
    {
        ship.Turret.Gunner = reader.ReadInt32();
        ship.Turret.Fired = reader.ReadInt32();
        ship.Turret.Aim = ReadVector(reader);
        var hostiles = new Hostile[reader.ReadByte()];
        for (var i = 0; i < hostiles.Length; i++)
        {
            var id = reader.ReadInt32();
            var health = reader.ReadSingle();
            hostiles[i] = new Hostile(id, ReadVector(reader)) { Health = health, Velocity = ReadVector(reader) };
        }
        var shots = new Shot[reader.ReadByte()];
        for (var i = 0; i < shots.Length; i++)
        {
            shots[i] = new Shot(reader.ReadInt32(), reader.ReadBoolean(), ReadVector(reader), ReadVector(reader));
        }
        ship.ReplaceCombat(hostiles, shots);
    }

    private static void ReadMeteors(Ship ship, BinaryReader reader)
    {
        var current = new Meteor[reader.ReadByte()];
        for (var i = 0; i < current.Length; i++)
        {
            current[i] = new Meteor((RoomId)reader.ReadByte(), (Face)reader.ReadByte(), ReadVector(reader), reader.ReadSingle(), reader.ReadSingle())
            {
                Remaining = reader.ReadSingle()
            };
        }
        ship.ReplaceMeteors(current);
    }

    private static void WriteCreatures(Ship ship, BinaryWriter writer)
    {
        writer.Write((byte)ship.Creatures.Count);
        foreach (var creature in ship.Creatures)
        {
            writer.Write(creature.Id);
            writer.Write((byte)creature.Room);
            writer.Write((byte)creature.EntryFace);
            writer.Write((byte)creature.Mood);
            writer.Write(creature.Grounded);
            writer.Write(creature.Timer);
            writer.Write(creature.Health);
            writer.Write(creature.Bites);
            Write(writer, creature.Entry);
            Write(writer, creature.Position);
            Write(writer, creature.Velocity);
            Write(writer, creature.Goal);
            Write(writer, creature.Turn);
        }
    }

    private static void ReadCreatures(Ship ship, BinaryReader reader)
    {
        var known = ship.Creatures.ToDictionary(creature => creature.Id);
        var current = new List<Creature>();
        var count = reader.ReadByte();
        for (var i = 0; i < count; i++)
        {
            var id = reader.ReadInt32();
            var room = (RoomId)reader.ReadByte();
            var face = (Face)reader.ReadByte();
            var creature = known.GetValueOrDefault(id) ?? new Creature(id, room, face, Vector3.Zero);
            creature.Room = room;
            creature.EntryFace = face;
            creature.Mood = (CreatureMood)reader.ReadByte();
            creature.Grounded = reader.ReadBoolean();
            creature.Timer = reader.ReadSingle();
            creature.Health = reader.ReadSingle();
            creature.Bites = reader.ReadInt32();
            creature.Entry = ReadVector(reader);
            creature.Position = ReadVector(reader);
            creature.Velocity = ReadVector(reader);
            creature.Goal = ReadVector(reader);
            creature.Turn = ReadTurn(reader);
            current.Add(creature);
        }
        ship.ReplaceCreatures(current);
    }

    private static void Write(BinaryWriter writer, Vector3 value)
    {
        writer.Write(value.X);
        writer.Write(value.Y);
        writer.Write(value.Z);
    }

    private static void Write(BinaryWriter writer, Quaternion value)
    {
        writer.Write(value.X);
        writer.Write(value.Y);
        writer.Write(value.Z);
        writer.Write(value.W);
    }

    private static Quaternion ReadTurn(BinaryReader reader) =>
        new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

    private static Vector3 ReadVector(BinaryReader reader) =>
        new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

    private static void ReadFires(Ship ship, BinaryReader reader)
    {
        var known = ship.Fires.ToDictionary(fire => fire.Id);
        var current = new List<Fire>();
        var count = reader.ReadByte();
        for (var i = 0; i < count; i++)
        {
            var id = reader.ReadInt32();
            var room = (RoomId)reader.ReadByte();
            var position = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            var fire = known.GetValueOrDefault(id) ?? new Fire(id, room, position);
            fire.Intensity = reader.ReadSingle();
            current.Add(fire);
        }
        ship.ReplaceFires(current);
    }

    private static void ReadCrew(Ship ship, BinaryReader reader)
    {
        var present = new HashSet<int>();
        var count = reader.ReadByte();
        for (var i = 0; i < count; i++)
        {
            var member = ship.AddCrew(reader.ReadInt32());
            member.Health = reader.ReadSingle();
            member.Oxygenation = reader.ReadSingle();
            member.ReviveProgress = reader.ReadSingle();
            present.Add(member.Id);
        }
        foreach (var gone in ship.Crew.Where(member => !present.Contains(member.Id)).ToArray())
        {
            ship.RemoveCrew(gone.Id);
        }
    }

    private static void ReadBreaches(Ship ship, BinaryReader reader)
    {
        var known = ship.Breaches.ToDictionary(breach => breach.Id);
        var current = new List<Breach>();
        var count = reader.ReadUInt16();
        for (var i = 0; i < count; i++)
        {
            var id = reader.ReadInt32();
            var room = (RoomId)reader.ReadByte();
            var face = (Face)reader.ReadByte();
            var position = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            var radius = reader.ReadSingle();
            if (!known.Remove(id, out var breach))
            {
                breach = new Breach(id, room, face, position, radius);
            }
            breach.WeldProgress = reader.ReadSingle();
            breach.VolumetricFlow = reader.ReadSingle();
            current.Add(breach);
        }
        foreach (var closed in known.Values)
        {
            closed.WeldProgress = 1f;
        }
        ship.ReplaceBreaches(current);
    }
}
