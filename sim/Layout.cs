using System.Numerics;

namespace SpaceTrauma.Sim;

public enum RoomId { Bridge, Quarters, Cargo, LifeSupport, Reactor, Engine, Dock }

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

public sealed record DoorDef(int Id, RoomId A, RoomId B, Vector3 Center, Vector2 Size, bool IsHatch)
{
    public float Area => Size.X * Size.Y;
}

public sealed record WindowDef(RoomId Room, Face Face, Vector3 Center, Vector2 Size);

public sealed record SystemDef(SystemKind Kind, RoomId Room, Vector3 Position);

public static class ShipLayout
{
    public const int ShipRoomCount = 6;
    public const int DockDoor = 6;
    public const float HalfWidth = 4f;
    public const float WallThickness = 0.3f;
    public const float LowerFloor = 0f;
    public const float LowerCeiling = 3f;
    public const float UpperFloor = 3.3f;
    public const float UpperCeiling = 6.3f;

    public static readonly Vector3 Pivot = new(0f, 3.2f, 0f);
    public static readonly Vector3 Turret = new(0f, 9f, 4.4f);
    public static readonly Vector3 GunSeat = new(0f, UpperFloor, 4.4f);

    public static readonly RoomDef[] Rooms =
    [
        new(RoomId.Bridge, "Ponte", 1, new(-HalfWidth, UpperFloor, -14f), new(HalfWidth, UpperCeiling, -4.15f),
            [Face.Left, Face.Right, Face.Up, Face.Front]),
        new(RoomId.Quarters, "Alojamento", 1, new(-HalfWidth, UpperFloor, -3.85f), new(HalfWidth, UpperCeiling, 6f),
            [Face.Left, Face.Right, Face.Up, Face.Back]),
        new(RoomId.Cargo, "Carga", 0, new(-HalfWidth, LowerFloor, -16f), new(HalfWidth, LowerCeiling, -6.15f),
            [Face.Left, Face.Right, Face.Down]),
        new(RoomId.LifeSupport, "Suporte de vida", 0, new(-HalfWidth, LowerFloor, -5.85f), new(HalfWidth, LowerCeiling, -0.15f),
            [Face.Left, Face.Right, Face.Down]),
        new(RoomId.Reactor, "Reator", 0, new(-HalfWidth, LowerFloor, 0.15f), new(HalfWidth, LowerCeiling, 7.85f),
            [Face.Left, Face.Right, Face.Down]),
        new(RoomId.Engine, "Motor", 0, new(-HalfWidth, LowerFloor, 8.15f), new(HalfWidth, LowerCeiling, 16f),
            [Face.Left, Face.Right, Face.Down, Face.Back]),
        new(RoomId.Dock, "Doca", 0, new(-HalfWidth, LowerFloor, -27f), new(HalfWidth, LowerCeiling, -16.3f), [])
    ];

    public static readonly DoorDef[] Doors =
    [
        new(0, RoomId.Bridge, RoomId.Quarters, new(0f, UpperFloor + 1.1f, -4f), new(1.4f, 2.2f), false),
        new(1, RoomId.Cargo, RoomId.LifeSupport, new(0f, 1.1f, -6f), new(1.4f, 2.2f), false),
        new(2, RoomId.LifeSupport, RoomId.Reactor, new(0f, 1.1f, 0f), new(1.4f, 2.2f), false),
        new(3, RoomId.Reactor, RoomId.Engine, new(0f, 1.1f, 8f), new(1.4f, 2.2f), false),
        new(4, RoomId.Bridge, RoomId.Cargo, new(-2.9f, 3.15f, -9f), new(1.4f, 1.4f), true),
        new(5, RoomId.Quarters, RoomId.LifeSupport, new(2.9f, 3.15f, -2f), new(1.4f, 1.4f), true),
        new(DockDoor, RoomId.Cargo, RoomId.Dock, new(0f, 1.1f, -16.15f), new(1.8f, 2.2f), false)
    ];

    public static readonly SystemDef[] Systems =
    [
        new(SystemKind.Reactor, RoomId.Reactor, new(-2.2f, 0f, 4f)),
        new(SystemKind.Engine, RoomId.Engine, new(0f, 0f, 13.5f)),
        new(SystemKind.LifeSupport, RoomId.LifeSupport, new(-2.8f, 0f, -3f)),
        new(SystemKind.Sensors, RoomId.Bridge, new(2.6f, UpperFloor, -12.6f)),
        new(SystemKind.Helm, RoomId.Bridge, new(0f, UpperFloor, -12.4f)),
        new(SystemKind.Gravity, RoomId.Bridge, new(3.5f, UpperFloor, -6f)),
        new(SystemKind.Gravity, RoomId.Quarters, new(-3.5f, UpperFloor, 5f)),
        new(SystemKind.Gravity, RoomId.Cargo, new(3.5f, 0f, -7f)),
        new(SystemKind.Gravity, RoomId.LifeSupport, new(3.5f, 0f, -4.9f)),
        new(SystemKind.Gravity, RoomId.Reactor, new(3.5f, 0f, 1.2f)),
        new(SystemKind.Gravity, RoomId.Engine, new(3.5f, 0f, 9.2f))
    ];

    public static readonly WindowDef[] Windows =
    [
        new(RoomId.Bridge, Face.Front, new(0f, UpperFloor + 1.65f, -14f), new(6f, 2.1f)),
        new(RoomId.Bridge, Face.Up, new(0f, UpperCeiling, -12.3f), new(4.4f, 2.2f)),
        new(RoomId.Bridge, Face.Left, new(-HalfWidth, UpperFloor + 1.65f, -11.9f), new(2.6f, 1.3f)),
        new(RoomId.Bridge, Face.Right, new(HalfWidth, UpperFloor + 1.65f, -11.9f), new(2.6f, 1.3f)),
        new(RoomId.Quarters, Face.Left, new(-HalfWidth, UpperFloor + 1.6f, 3.2f), new(2.4f, 1.2f)),
        new(RoomId.Quarters, Face.Right, new(HalfWidth, UpperFloor + 1.6f, -2.2f), new(2f, 1.2f)),
        new(RoomId.Cargo, Face.Left, new(-HalfWidth, 1.6f, -7.6f), new(1.8f, 1.2f)),
        new(RoomId.Cargo, Face.Right, new(HalfWidth, 1.6f, -14.1f), new(2.4f, 1.2f)),
        new(RoomId.LifeSupport, Face.Right, new(HalfWidth, 1.6f, -3.1f), new(1.6f, 1.1f)),
        new(RoomId.Reactor, Face.Left, new(-HalfWidth, 1.6f, 6.7f), new(1.4f, 1.1f)),
        new(RoomId.Engine, Face.Right, new(HalfWidth, 1.6f, 13.8f), new(2.2f, 1.2f)),
        new(RoomId.Engine, Face.Left, new(-HalfWidth, 1.6f, 13.8f), new(2.2f, 1.2f))
    ];

    public static Vector3 AwayFromGlass(RoomDef room, Face face, Vector3 point)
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

    public static RoomDef Room(RoomId id) => Rooms[(int)id];

    public static RoomDef? RoomAt(Vector3 point) =>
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
