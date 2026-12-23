using System.Numerics;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Tests;

public class LayoutTests
{
    private const float Delta = 1f / 60f;

    public static TheoryData<byte> Ships => [.. ShipLayout.All.Select(layout => layout.Id)];

    private static Ship Quiet(ShipLayout layout, int seed = 5)
    {
        var ship = new Ship(seed, layout);
        ship.Emergencies.Enabled = false;
        ship.Dread.Enabled = false;
        return ship;
    }

    private static Face Side(RoomDef room, DoorDef door)
    {
        var toward = Vector3.Dot(door.Center - room.Center, door.Axis) > 0f;
        return door.IsHatch ? toward ? Face.Up : Face.Down
            : door.Axis == Vector3.UnitX ? toward ? Face.Right : Face.Left
            : toward ? Face.Back : Face.Front;
    }

    [Theory]
    [MemberData(nameof(Ships))]
    public void RoomsAreSeparateAndTheDockComesLast(byte id)
    {
        var layout = ShipLayout.Of(id);
        Assert.Equal(RoomId.Dock, layout.Rooms[^1].Id);
        Assert.Equal(layout.Rooms.Length, layout.Rooms.Select(room => room.Id).Distinct().Count());
        foreach (var room in layout.Rooms)
        {
            foreach (var other in layout.Rooms.Where(other => other != room))
            {
                var gap = Vector3.Max(room.Min - other.Max, other.Min - room.Max);
                Assert.True(MathF.Max(gap.X, MathF.Max(gap.Y, gap.Z)) > 0.29f, $"{room.Name} e {other.Name}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Ships))]
    public void EachDoorJoinsItsTwoRooms(byte id)
    {
        var layout = ShipLayout.Of(id);
        Assert.Equal(Enumerable.Range(0, layout.Doors.Length), layout.Doors.Select(door => door.Id));
        Assert.Equal(RoomId.Dock, layout.Doors[ShipLayout.DockDoor].B);
        foreach (var door in layout.Doors)
        {
            var directions = new[] { door.A, door.B }.Select(room =>
            {
                var def = layout.Room(room);
                Assert.True(def.Contains(door.Center, 0.2f), $"porta {door.Id} fora de {def.Name}");
                Assert.DoesNotContain(Side(def, door), def.ExteriorFaces);
                return MathF.Sign(Vector3.Dot(def.Center - door.Center, door.Axis));
            }).ToArray();
            Assert.Equal(0, directions.Sum());
        }
    }

    [Theory]
    [MemberData(nameof(Ships))]
    public void EveryWallHasAtMostOneOpening(byte id)
    {
        var layout = ShipLayout.Of(id);
        var openings = layout.Windows.Select(window => (window.Room, window.Face))
            .Concat(layout.Doors.SelectMany(door => new[] { door.A, door.B }.Select(room => (room, Side(layout.Room(room), door)))))
            .ToArray();
        Assert.Equal(openings.Length, openings.Distinct().Count());
        Assert.All(layout.Windows, window => Assert.Contains(window.Face, layout.Room(window.Room).ExteriorFaces));
    }

    [Theory]
    [MemberData(nameof(Ships))]
    public void EverythingStartsInItsPlace(byte id)
    {
        var layout = ShipLayout.Of(id);
        foreach (var kind in Enum.GetValues<SystemKind>().Where(kind => kind != SystemKind.Gravity))
        {
            Assert.Single(layout.Systems, system => system.Kind == kind);
        }
        Assert.Equal(layout.Rooms.SkipLast(1).Select(room => room.Id).Order(),
            layout.Systems.Where(system => system.Kind == SystemKind.Gravity).Select(system => system.Room).Order());
        Assert.All(layout.Systems, system => Assert.True(layout.Room(system.Room).Contains(system.Position)));
        Assert.True(layout.Room(RoomId.Dock).Contains(layout.Console));
        Assert.All(layout.DockSpots, spot => Assert.True(layout.Room(RoomId.Dock).Contains(spot, -0.3f)));
        Assert.All(layout.CargoSpots, spot => Assert.True(layout.Room(RoomId.Cargo).Contains(spot, -0.3f)));
        Assert.All(layout.Litter, spot => Assert.NotNull(layout.RoomAt(spot)));
        Assert.NotEqual(RoomId.Dock, layout.RoomAt(layout.Spawn)!.Id);
        Assert.Equal(10, layout.DockSpots.Length);
        Assert.Equal(10, layout.CargoSpots.Length);
    }

    [Fact]
    public void MantaFollowsThePlan()
    {
        var layout = ShipLayout.Manta;
        Assert.Equal(["Cockpit", "Corredor", "Med bay", "Estoque", "O2", "Motores", "Reator", "Doca"], layout.Rooms.Select(room => room.Name));
        Assert.Equal(1, layout.Decks);
        Assert.DoesNotContain(layout.Doors, door => door.IsHatch);
        Assert.Equal(
            [(RoomId.Bridge, RoomId.Corridor), (RoomId.MedBay, RoomId.Corridor), (RoomId.Corridor, RoomId.Cargo),
             (RoomId.Corridor, RoomId.Engine), (RoomId.LifeSupport, RoomId.Engine), (RoomId.Engine, RoomId.Reactor), (RoomId.Cargo, RoomId.Dock)],
            layout.Doors.Select(door => (door.A, door.B)));
    }

    [Theory]
    [MemberData(nameof(Ships))]
    public void CreatureEntersThroughTheHullAndReachesEveryRoom(byte id)
    {
        var layout = ShipLayout.Of(id);
        foreach (var start in layout.Rooms.SkipLast(1))
        {
            foreach (var end in layout.Rooms.SkipLast(1))
            {
                var ship = Quiet(layout);
                ship.Doors.ToList().ForEach(door => door.Open = true);
                var member = ship.AddCrew();
                member.Room = end.Id;
                member.Position = end.Center with { Y = end.Min.Y + 0.9f };
                var creature = ship.SummonCreature(start.Id)!;
                Assert.Contains(creature.EntryFace, start.ExteriorFaces);
                for (var i = 0; i < 60 * 60 && creature.Bites == 0; i++)
                {
                    ship.Step(Delta);
                    if (creature is { Inside: true, Loose: false })
                    {
                        var offset = creature.Goal - creature.Position;
                        var step = (creature.Mood == CreatureMood.Leaping ? Tuning.CreatureLeapSpeed : creature.Pace) * Delta;
                        creature.Position += offset.Length() <= step ? offset : Vector3.Normalize(offset) * step;
                        creature.Grounded = creature.Mood != CreatureMood.Leaping;
                    }
                }
                Assert.True(creature.Bites > 0, $"{start.Name} até {end.Name}: parou em {creature.Room}, {creature.Mood}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Ships))]
    public void MeltdownOpensTheOuterWall(byte id)
    {
        var ship = Quiet(ShipLayout.Of(id));
        ship.UpsetReactor();
        for (var i = 0; i < (Tuning.MeltdownSeconds + 2f) / Delta; i++)
        {
            ship.Step(Delta);
        }
        var breach = Assert.Single(ship.Breaches);
        Assert.Contains(breach.Face, ship.Layout.Room(RoomId.Reactor).ExteriorFaces);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void MantaArrivesAloneWithoutHittingAnything(int seed)
    {
        var ship = Quiet(ShipLayout.Manta, seed);
        ship.Depart();
        var events = new List<SimEvent>();
        for (var i = 0; i < 900 / Delta && ship.Voyage.Stage == Stage.Travel; i++)
        {
            events.AddRange(ship.Step(Delta));
        }
        Assert.Equal(Stage.Unloading, ship.Voyage.Stage);
        Assert.DoesNotContain(events, happened => happened is MeteorImpact);
        Assert.InRange(ship.Voyage.Elapsed, 540f, 720f);
    }

    [Fact]
    public void GuestReceivesTheShipOfTheHost()
    {
        var host = Quiet(ShipLayout.Manta);
        host.AddCrew(1);
        host.AddCrew(2);
        host.TearHull(RoomId.MedBay);
        host.IgniteIn(RoomId.Corridor);
        host.Doors[4].Open = false;
        var guest = Quiet(ShipLayout.Freighter);
        guest.TearHull(RoomId.Quarters);
        Snapshot.Apply(guest, Snapshot.Write(host));
        Assert.Same(ShipLayout.Manta, guest.Layout);
        Assert.Equal(RoomId.MedBay, Assert.Single(guest.Breaches).Room);
        Assert.Equal(RoomId.Corridor, Assert.Single(guest.Fires).Room);
        Assert.False(guest.Doors[4].Open);
        Assert.Equal(2, guest.Crew.Count);
        guest.Step(Delta);
    }

    [Fact]
    public void SwappingTheShipLeavesNothingBehind()
    {
        var ship = Quiet(ShipLayout.Freighter);
        ship.AddCrew().Room = RoomId.Quarters;
        ship.TearHull(RoomId.Quarters);
        ship.IgniteIn(RoomId.Quarters);
        ship.SummonCreature(RoomId.Quarters);
        ship.LaunchMeteor(RoomId.Quarters);
        ship.JamDoors(RoomId.Quarters);
        ship.TripPower();
        ship.Refit(ShipLayout.Manta);
        Assert.False(ship.Troubled);
        Assert.Empty(ship.Creatures);
        Assert.Empty(ship.Meteors);
        Assert.True(ship.Powered);
        Assert.Null(ship.Crew[0].Room);
        Assert.DoesNotContain(Enumerable.Range(0, 1800).SelectMany(_ => ship.Step(Delta)), happened => happened is not CrewDown);
        ship.Restart(9);
        Assert.Same(ShipLayout.Manta, ship.Layout);
        ship.Refit(ShipLayout.Freighter);
        Assert.Equal(6, ship.Layout.ShipRoomCount);
    }

    [Fact]
    public void RocksHitTheWideHullOfTheManta()
    {
        Assert.True(Hits(ShipLayout.Manta, new Vector3(12f, 0f, 6f)));
        Assert.False(Hits(ShipLayout.Freighter, new Vector3(12f, 0f, 6f)));
        Assert.False(Hits(ShipLayout.Manta, new Vector3(0f, 14f, 0f)));
    }

    private static bool Hits(ShipLayout layout, Vector3 offset)
    {
        var ship = Quiet(layout);
        var rock = ship.Voyage.Course.Rocks.First(rock => rock.Radius is > 2f and < 4f);
        ship.Voyage.Position = rock.Position - offset;
        return ship.Voyage.Collide() is not null;
    }

    [Fact]
    public void SwapEndsTheFight()
    {
        var ship = new Ship(3, ShipLayout.Manta);
        ship.Depart();
        ship.Teleport(3000f);
        Assert.NotNull(ship.LaunchHostile());
        ship.SetGunner(1);
        ship.Refit(ShipLayout.Freighter);
        Assert.Empty(ship.Hostiles);
        Assert.Equal(0, ship.Turret.Gunner);
    }
}
