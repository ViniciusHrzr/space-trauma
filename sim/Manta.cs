using System.Numerics;

namespace SpaceTrauma.Sim;

public sealed partial class ShipLayout
{
    public static readonly ShipLayout Manta = new()
    {
        Id = 1,
        Name = "Arraia",
        Pivot = new(0f, 1.6f, 1f),
        Turret = new(0f, 7.5f, 8.9f),
        GunSeat = new(0f, 0f, 8.9f),
        Spawn = new(0f, 0.95f, 1.2f),
        Console = new(16.8f, 0f, -8.1f),
        PilotEye = new(0f, 1.8f, -12.6f),
        ChaseOffset = new(0f, 14f, 42f),
        Spines = [new(new(0f, 0f, -2f), new(0f, 0f, 13f)), new(new(0f, 0f, 6f), new(7f, 0f, 0f))],
        HullRadius = 4f,
        HullSpan = 8f,
        DockSpots = Stack(new(15f, 0.31f, -4.6f), new(0.8f, 0f, 0f), new(0f, 0f, 0.85f)),
        CargoSpots = Stack(new(6f, 0.31f, 3.1f), new(0f, 0f, -0.8f), new(0.85f, 0f, 0f)),
        Rooms =
        [
            new(RoomId.Bridge, "Cockpit", 0, new(-3.1f, 0f, -11.9f), new(3.1f, 3f, -3.9f),
                [Face.Left, Face.Right, Face.Up, Face.Front, Face.Down]),
            new(RoomId.Corridor, "Corredor", 0, new(-3.6f, 0f, -3.6f), new(3.6f, 3f, 3.6f),
                [Face.Up, Face.Down]),
            new(RoomId.MedBay, "Med bay", 0, new(-10.5f, 0f, -3.6f), new(-3.9f, 3f, 3.6f),
                [Face.Left, Face.Front, Face.Up, Face.Down]),
            new(RoomId.Cargo, "Estoque", 0, new(3.9f, 0f, -3.6f), new(10.5f, 3f, 3.6f),
                [Face.Front, Face.Up, Face.Down]),
            new(RoomId.LifeSupport, "O2", 0, new(-10.5f, 0f, 3.9f), new(-3.9f, 3f, 10.5f),
                [Face.Left, Face.Back, Face.Up, Face.Down]),
            new(RoomId.Engine, "Motores", 0, new(-3.6f, 0f, 3.9f), new(3.6f, 3f, 13.3f),
                [Face.Back, Face.Up, Face.Down]),
            new(RoomId.Reactor, "Reator", 0, new(3.9f, 0f, 3.9f), new(10.5f, 3f, 10.5f),
                [Face.Right, Face.Back, Face.Up, Face.Down]),
            new(RoomId.Dock, "Doca", 0, new(10.8f, 0f, -8.7f), new(18.8f, 3f, 2f), [])
        ],
        Doors =
        [
            new(0, RoomId.Bridge, RoomId.Corridor, new(0f, 1.1f, -3.75f), new(1.4f, 2.2f), Vector3.UnitZ),
            new(1, RoomId.MedBay, RoomId.Corridor, new(-3.75f, 1.1f, 0f), new(1.4f, 2.2f), Vector3.UnitX),
            new(2, RoomId.Corridor, RoomId.Cargo, new(3.75f, 1.1f, 0f), new(1.4f, 2.2f), Vector3.UnitX),
            new(3, RoomId.Corridor, RoomId.Engine, new(0f, 1.1f, 3.75f), new(1.4f, 2.2f), Vector3.UnitZ),
            new(4, RoomId.LifeSupport, RoomId.Engine, new(-3.75f, 1.1f, 7.2f), new(1.4f, 2.2f), Vector3.UnitX),
            new(5, RoomId.Engine, RoomId.Reactor, new(3.75f, 1.1f, 7.2f), new(1.4f, 2.2f), Vector3.UnitX),
            new(DockDoor, RoomId.Cargo, RoomId.Dock, new(10.65f, 1.1f, 0f), new(1.8f, 2.2f), Vector3.UnitX)
        ],
        Systems =
        [
            new(SystemKind.Reactor, RoomId.Reactor, new(7.5f, 0f, 7.2f)),
            new(SystemKind.Engine, RoomId.Engine, new(0f, 0f, 11.4f)),
            new(SystemKind.LifeSupport, RoomId.LifeSupport, new(-9.3f, 0f, 6.2f)),
            new(SystemKind.Sensors, RoomId.Bridge, new(2.1f, 0f, -10.9f)),
            new(SystemKind.Helm, RoomId.Bridge, new(0f, 0f, -10.4f)),
            new(SystemKind.Gravity, RoomId.Bridge, new(-2.6f, 0f, -4.6f)),
            new(SystemKind.Gravity, RoomId.Corridor, new(3.1f, 0f, -3.1f)),
            new(SystemKind.Gravity, RoomId.MedBay, new(-4.5f, 0f, -3f)),
            new(SystemKind.Gravity, RoomId.Cargo, new(4.5f, 0f, -3f)),
            new(SystemKind.Gravity, RoomId.LifeSupport, new(-4.5f, 0f, 9.9f)),
            new(SystemKind.Gravity, RoomId.Reactor, new(9.8f, 0f, 4.6f)),
            new(SystemKind.Gravity, RoomId.Engine, new(-3f, 0f, 4.6f))
        ],
        Windows =
        [
            new(RoomId.Bridge, Face.Front, new(0f, 1.65f, -11.9f), new(4.8f, 2.1f)),
            new(RoomId.Bridge, Face.Up, new(0f, 3f, -10.3f), new(3.6f, 2.2f)),
            new(RoomId.Bridge, Face.Left, new(-3.1f, 1.65f, -9.9f), new(2.6f, 1.3f)),
            new(RoomId.Bridge, Face.Right, new(3.1f, 1.65f, -9.9f), new(2.6f, 1.3f)),
            new(RoomId.Corridor, Face.Up, new(0f, 3f, 0f), new(2.4f, 2.4f)),
            new(RoomId.MedBay, Face.Front, new(-8.4f, 1.6f, -3.6f), new(2.2f, 1.2f)),
            new(RoomId.MedBay, Face.Left, new(-10.5f, 1.6f, -0.6f), new(1.8f, 1.2f)),
            new(RoomId.Cargo, Face.Front, new(8.4f, 1.6f, -3.6f), new(2.2f, 1.2f)),
            new(RoomId.LifeSupport, Face.Left, new(-10.5f, 1.6f, 8.7f), new(1.6f, 1.1f)),
            new(RoomId.Reactor, Face.Right, new(10.5f, 1.6f, 7.2f), new(2f, 1.2f))
        ],
        Litter =
        [
            new(-1.4f, 0f, -8.6f), new(1.2f, 0f, -6.8f), new(-0.7f, 0f, -5.2f), new(1.6f, 0f, -5f),
            new(-2.2f, 0f, 1.8f), new(1.7f, 0f, 2.4f), new(-1.8f, 0f, -2.2f), new(2.4f, 0f, 1.6f),
            new(-5.6f, 0f, 1.4f), new(-7.2f, 0f, -0.4f), new(-6.2f, 0f, 2.3f), new(-8.1f, 0f, 0.9f),
            new(5.2f, 0f, 1.5f), new(9.4f, 0f, -1.4f), new(5.6f, 0f, -1.7f), new(9.2f, 0f, 0.9f), new(6.6f, 0f, 0.6f),
            new(-6.4f, 0f, 5.4f), new(-5.2f, 0f, 6f), new(-7.1f, 0f, 8f),
            new(5.2f, 0f, 5.2f), new(5f, 0f, 8.6f), new(6.4f, 0f, 9.6f), new(9.5f, 0f, 9.4f),
            new(-1.9f, 0f, 6.3f), new(1.9f, 0f, 5.4f), new(1f, 0f, 8.6f), new(-1.2f, 0f, 8.4f)
        ]
    };
}
