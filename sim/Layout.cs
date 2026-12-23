using System.Numerics;

namespace SpaceTrauma.Sim;

public enum RoomId { Bridge, Quarters, Cargo, LifeSupport, Reactor, Engine, Dock, MedBay, Corridor }

public enum Face { Left, Right, Down, Up, Front, Back }

public enum GravityMode { Zero, Left, Right, Down, Up, Front, Back }

public enum SystemKind { Reactor, Engine, LifeSupport, Sensors, Helm, Gravity }

public sealed record RoomDef(RoomId Id, string Name, int Deck, Vector3 Min, Vector3 Max, Face[] ExteriorFaces)
{
    public Vector3 Size => Max - Min;
    public Vector3 Center => (Min + Max) * 0.5f;
    public float Volume => Size.X * Size.Y * Size.Z;

    public bool Contains(Vector3 point, float margin = 0f) =>
        point.X >= Min.X - margin && point.X <= Max.X + margin &&
        point.Y >= Min.Y - margin && point.Y <= Max.Y + margin &&
        point.Z >= Min.Z - margin && point.Z <= Max.Z + margin;
}

public sealed record DoorDef(int Id, RoomId A, RoomId B, Vector3 Center, Vector2 Size, Vector3 Axis)
{
    public bool IsHatch => Axis == Vector3.UnitY;
    public Vector3 Across => Axis == Vector3.UnitX ? Vector3.UnitZ : Vector3.UnitX;
    public float Area => Size.X * Size.Y;
}

public sealed record WindowDef(RoomId Room, Face Face, Vector3 Center, Vector2 Size);

public sealed record SystemDef(SystemKind Kind, RoomId Room, Vector3 Position);

public sealed record Spine(Vector3 Center, Vector3 Reach);

public sealed partial class ShipLayout
{
    public const int DockDoor = 6;
    public const float WallThickness = 0.3f;
    public const float LowerFloor = 0f;
    public const float LowerCeiling = 3f;
    public const float UpperFloor = 3.3f;
    public const float UpperCeiling = 6.3f;

    public static IReadOnlyList<ShipLayout> All => [Freighter, Manta];

    public required byte Id { get; init; }
    public required string Name { get; init; }
    public required RoomDef[] Rooms { get; init; }
    public required DoorDef[] Doors { get; init; }
    public required SystemDef[] Systems { get; init; }
    public required WindowDef[] Windows { get; init; }
    public required Vector3 Pivot { get; init; }
    public required Vector3 Turret { get; init; }
    public required Vector3 GunSeat { get; init; }
    public required Vector3 Spawn { get; init; }
    public required Vector3 Console { get; init; }
    public required Vector3 PilotEye { get; init; }
    public required Vector3 ChaseOffset { get; init; }
    public required Spine[] Spines { get; init; }
    public required float HullRadius { get; init; }
    public required float HullSpan { get; init; }
    public required Vector3[] DockSpots { get; init; }
    public required Vector3[] CargoSpots { get; init; }
    public required Vector3[] Litter { get; init; }

    public int ShipRoomCount => Rooms.Length - 1;
    public int Decks => Rooms.Max(room => room.Deck) + 1;

    public static ShipLayout Of(byte id) =>
        All.FirstOrDefault(layout => layout.Id == id) ?? throw new InvalidDataException($"Nave desconhecida: {id}");

    private static Vector3[] Stack(Vector3 first, Vector3 row, Vector3 step) =>
        Enumerable.Range(0, 10).Select(i => first + row * (i / 5) + step * (i % 5)).ToArray();

    public Vector3 AwayFromGlass(RoomDef room, Face face, Vector3 point)
    {
        const float margin = 0.6f;
        var lengthwise = face is Face.Left or Face.Right;
        foreach (var window in Windows.Where(window => window.Room == room.Id && window.Face == face))
        {
            var offset = point - window.Center;
            var along = lengthwise ? offset.Z : offset.X;
            var across = face is Face.Up or Face.Down ? offset.Z : offset.Y;
            var reach = window.Size.X * 0.5f + margin;
            if (MathF.Abs(along) >= reach || MathF.Abs(across) >= window.Size.Y * 0.5f + margin)
            {
                continue;
            }
            var center = lengthwise ? window.Center.Z : window.Center.X;
            var low = (lengthwise ? room.Min.Z : room.Min.X) + 0.4f;
            var high = (lengthwise ? room.Max.Z : room.Max.X) - 0.4f;
            var forward = along >= 0f ? center + reach <= high : center - reach < low;
            var moved = Math.Clamp(forward ? center + reach : center - reach, low, high);
            point = lengthwise ? point with { Z = moved } : point with { X = moved };
        }
        return point;
    }

    public RoomDef Room(RoomId id) => Rooms[IndexOf(id)];

    public bool Has(RoomId id) => Array.Exists(Rooms, room => room.Id == id);

    public int IndexOf(RoomId id) => Array.FindIndex(Rooms, room => room.Id == id);

    public RoomDef? RoomAt(Vector3 point) =>
        Rooms.FirstOrDefault(room => room.Contains(point, WallThickness * 0.5f + 0.01f));

    public static Vector3 Direction(GravityMode mode) => mode switch
    {
        GravityMode.Left => -Vector3.UnitX,
        GravityMode.Right => Vector3.UnitX,
        GravityMode.Down => -Vector3.UnitY,
        GravityMode.Up => Vector3.UnitY,
        GravityMode.Front => -Vector3.UnitZ,
        GravityMode.Back => Vector3.UnitZ,
        _ => Vector3.Zero
    };

    public static Vector3 InwardNormal(Face face) => face switch
    {
        Face.Left => Vector3.UnitX,
        Face.Right => -Vector3.UnitX,
        Face.Down => Vector3.UnitY,
        Face.Up => -Vector3.UnitY,
        Face.Front => Vector3.UnitZ,
        _ => -Vector3.UnitZ
    };

    public static Vector3 PointOnFace(RoomDef room, Face face, float u, float v)
    {
        var x = float.Lerp(room.Min.X, room.Max.X, u);
        var y = float.Lerp(room.Min.Y, room.Max.Y, v);
        var zu = float.Lerp(room.Min.Z, room.Max.Z, u);
        var zv = float.Lerp(room.Min.Z, room.Max.Z, v);
        return face switch
        {
            Face.Left => new(room.Min.X, y, zu),
            Face.Right => new(room.Max.X, y, zu),
            Face.Down => new(x, room.Min.Y, zv),
            Face.Up => new(x, room.Max.Y, zv),
            Face.Front => new(x, y, room.Min.Z),
            _ => new(x, y, room.Max.Z)
        };
    }
}
