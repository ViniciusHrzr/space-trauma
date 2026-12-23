using System.Numerics;

namespace SpaceTrauma.Sim;

public sealed partial class ShipLayout
{
    public static readonly ShipLayout Freighter = new()
    {
        Id = 0,
        Name = "Cargueiro",
        Pivot = new(0f, 3.2f, 0f),
        Turret = new(0f, 9f, 4.4f),
        GunSeat = new(0f, UpperFloor, 4.4f),
        Spawn = new(0f, UpperFloor + 0.95f, -1.5f),
        Console = new(0f, 0f, -26.4f),
        PilotEye = new(0f, UpperFloor + 1.6f, -14.4f),
        ChaseOffset = new(0f, 10f, 42f),
        Spines = [new(Vector3.Zero, new(0f, 0f, 13f))],
        HullRadius = 5.5f,
        HullSpan = 5.5f,
        DockSpots = Stack(new(-3.2f, 0.31f, -22f), new(0.8f, 0f, 0f), new(0f, 0f, 0.85f)),
        CargoSpots = Stack(new(2.2f, 0.31f, -14.8f), new(-0.8f, 0f, 0f), new(0f, 0f, 0.85f)),
        Rooms =
        [
            new(RoomId.Bridge, "Ponte", 1, new(-4f, UpperFloor, -14f), new(4f, UpperCeiling, -4.15f),
                [Face.Left, Face.Right, Face.Up, Face.Front]),
            new(RoomId.Quarters, "Alojamento", 1, new(-4f, UpperFloor, -3.85f), new(4f, UpperCeiling, 6f),
                [Face.Left, Face.Right, Face.Up, Face.Back]),
            new(RoomId.Cargo, "Carga", 0, new(-4f, LowerFloor, -16f), new(4f, LowerCeiling, -6.15f),
                [Face.Left, Face.Right, Face.Down]),
            new(RoomId.LifeSupport, "Suporte de vida", 0, new(-4f, LowerFloor, -5.85f), new(4f, LowerCeiling, -0.15f),
                [Face.Left, Face.Right, Face.Down]),
            new(RoomId.Reactor, "Reator", 0, new(-4f, LowerFloor, 0.15f), new(4f, LowerCeiling, 7.85f),
                [Face.Left, Face.Right, Face.Down]),
            new(RoomId.Engine, "Motor", 0, new(-4f, LowerFloor, 8.15f), new(4f, LowerCeiling, 16f),
                [Face.Left, Face.Right, Face.Down, Face.Back]),
            new(RoomId.Dock, "Doca", 0, new(-4f, LowerFloor, -27f), new(4f, LowerCeiling, -16.3f), [])
        ],
        Doors =
        [
            new(0, RoomId.Bridge, RoomId.Quarters, new(0f, UpperFloor + 1.1f, -4f), new(1.4f, 2.2f), Vector3.UnitZ),
            new(1, RoomId.Cargo, RoomId.LifeSupport, new(0f, 1.1f, -6f), new(1.4f, 2.2f), Vector3.UnitZ),
            new(2, RoomId.LifeSupport, RoomId.Reactor, new(0f, 1.1f, 0f), new(1.4f, 2.2f), Vector3.UnitZ),
            new(3, RoomId.Reactor, RoomId.Engine, new(0f, 1.1f, 8f), new(1.4f, 2.2f), Vector3.UnitZ),
            new(4, RoomId.Bridge, RoomId.Cargo, new(-2.9f, 3.15f, -9f), new(1.4f, 1.4f), Vector3.UnitY),
            new(5, RoomId.Quarters, RoomId.LifeSupport, new(2.9f, 3.15f, -2f), new(1.4f, 1.4f), Vector3.UnitY),
            new(DockDoor, RoomId.Cargo, RoomId.Dock, new(0f, 1.1f, -16.15f), new(1.8f, 2.2f), Vector3.UnitZ)
        ],
        Systems =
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
        ],
        Windows =
        [
            new(RoomId.Bridge, Face.Front, new(0f, UpperFloor + 1.65f, -14f), new(6f, 2.1f)),
            new(RoomId.Bridge, Face.Up, new(0f, UpperCeiling, -12.3f), new(4.4f, 2.2f)),
            new(RoomId.Bridge, Face.Left, new(-4f, UpperFloor + 1.65f, -11.9f), new(2.6f, 1.3f)),
            new(RoomId.Bridge, Face.Right, new(4f, UpperFloor + 1.65f, -11.9f), new(2.6f, 1.3f)),
            new(RoomId.Quarters, Face.Left, new(-4f, UpperFloor + 1.6f, 3.2f), new(2.4f, 1.2f)),
            new(RoomId.Quarters, Face.Right, new(4f, UpperFloor + 1.6f, -2.2f), new(2f, 1.2f)),
            new(RoomId.Cargo, Face.Left, new(-4f, 1.6f, -7.6f), new(1.8f, 1.2f)),
            new(RoomId.Cargo, Face.Right, new(4f, 1.6f, -14.1f), new(2.4f, 1.2f)),
            new(RoomId.LifeSupport, Face.Right, new(4f, 1.6f, -3.1f), new(1.6f, 1.1f)),
            new(RoomId.Reactor, Face.Left, new(-4f, 1.6f, 6.7f), new(1.4f, 1.1f)),
            new(RoomId.Engine, Face.Right, new(4f, 1.6f, 13.8f), new(2.2f, 1.2f)),
            new(RoomId.Engine, Face.Left, new(-4f, 1.6f, 13.8f), new(2.2f, 1.2f))
        ],
        Litter =
        [
            new(-1.6f, UpperFloor, -11.6f), new(1.4f, UpperFloor, -8.2f), new(-0.6f, UpperFloor, -5.4f), new(3.1f, UpperFloor, -9.8f),
            new(-2.2f, UpperFloor, 1.9f), new(-1.7f, UpperFloor, 3.9f), new(1.8f, UpperFloor, 0.8f), new(1.7f, UpperFloor, 2.9f),
            new(-3.1f, UpperFloor, 1.6f), new(0.9f, UpperFloor, 5.2f), new(1.5f, UpperFloor, -3f), new(-1.5f, LowerFloor, -12.6f),
            new(-2.2f, LowerFloor, -14.9f), new(1.7f, LowerFloor, -8.4f), new(2.6f, LowerFloor, -9.9f), new(-1.3f, LowerFloor, -7.1f),
            new(1.4f, LowerFloor, -4.6f), new(-1.2f, LowerFloor, -1.2f), new(1.9f, LowerFloor, -0.9f), new(1.6f, LowerFloor, 2.2f),
            new(2.5f, LowerFloor, 5.9f), new(-0.4f, LowerFloor, 6.8f), new(0.9f, LowerFloor, 1f), new(2.6f, LowerFloor, 11.2f),
            new(-2.5f, LowerFloor, 11.6f), new(1.2f, LowerFloor, 9.6f), new(-1.1f, LowerFloor, 9.1f), new(2.9f, LowerFloor, 15.2f)
        ]
    };
}
