using System.Numerics;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Tests;

public class ShipTests
{
    private const float Delta = 1f / 60f;

    private static Ship Quiet(int seed = 1)
    {
        var ship = new Ship(seed);
        ship.Emergencies.Enabled = false;
        ship.Depart();
        ship.Step(Delta);
        return ship;
    }

    private static Ship Leaving(int seed)
    {
        var ship = new Ship(seed);
        ship.Depart();
        return ship;
    }

    private static Room[] Hull(Ship ship) => ship.Rooms.Take(ShipLayout.Freighter.ShipRoomCount).ToArray();

    private static List<SimEvent> Run(Ship ship, float seconds)
    {
        var events = new List<SimEvent>();
        for (var i = 0; i < seconds / Delta; i++)
        {
            events.AddRange(ship.Step(Delta));
        }
        return events;
    }

    private static Breach Puncture(Ship ship, RoomId id, float radius = 0.4f)
    {
        var room = ShipLayout.Freighter.Room(id);
        var face = room.ExteriorFaces[0];
        return ship.OpenBreach(id, face, ShipLayout.PointOnFace(room, face, 0.5f, 0.5f), radius);
    }

    private static void SetDoors(Ship ship, bool open)
    {
        foreach (var door in ship.Doors)
        {
            door.Open = open;
        }
    }

    private static void Break(Ship ship, SystemKind kind) => ship.Damage(ship.Find(kind), 1f);

    [Fact]
    public void IntactShipStaysHabitable()
    {
        var ship = Quiet();
        ship.AddCrew().Room = RoomId.Quarters;
        Run(ship, 600f);
        Assert.All(ship.Rooms, room =>
        {
            Assert.InRange(room.Pressure, 98_000f, 104_000f);
            Assert.InRange(room.Temperature, 291f, 297f);
        });
        Assert.Equal(1f, ship.Crew[0].Health);
    }

    [Fact]
    public void SealedRoomVentsAloneAndGetsCold()
    {
        var ship = Quiet();
        Break(ship, SystemKind.LifeSupport);
        SetDoors(ship, false);
        Puncture(ship, RoomId.Cargo);
        Run(ship, 90f);
        Assert.True(ship.Room(RoomId.Cargo).Pressure < 15_000f);
        Assert.True(ship.Room(RoomId.Cargo).Temperature < 285f);
        Assert.True(ship.Room(RoomId.Reactor).Pressure > 98_000f);
    }

    [Fact]
    public void OpenDoorsSpreadTheLeak()
    {
        var ship = Quiet();
        Break(ship, SystemKind.LifeSupport);
        SetDoors(ship, true);
        Puncture(ship, RoomId.Cargo);
        Run(ship, 60f);
        var pressures = Hull(ship).Select(room => room.Pressure).ToArray();
        Assert.True(pressures.Max() < 90_000f);
        Assert.True(pressures.Max() - pressures.Min() < 2_000f);
    }

    [Fact]
    public void ClosedShipConservesGas()
    {
        var ship = Quiet();
        Break(ship, SystemKind.LifeSupport);
        SetDoors(ship, false);
        var breach = Puncture(ship, RoomId.Cargo);
        Run(ship, 20f);
        ship.Weld(breach, Tuning.WeldSeconds);
        SetDoors(ship, true);
        var before = Hull(ship).Sum(room => (double)room.Moles);
        Run(ship, 30f);
        var after = Hull(ship).Sum(room => (double)room.Moles);
        Assert.InRange(after / before, 0.999, 1.001);
        Assert.True(Hull(ship).Max(room => room.Pressure) - Hull(ship).Min(room => room.Pressure) < 1_000f);
    }

    [Fact]
    public void WindPointsToTheBreachAndFadesWithDistance()
    {
        var ship = Quiet();
        SetDoors(ship, false);
        var breach = Puncture(ship, RoomId.Cargo);
        ship.Step(Delta);
        var inward = ShipLayout.InwardNormal(breach.Face);
        var near = ship.WindAt(RoomId.Cargo, breach.Position + inward);
        var far = ship.WindAt(RoomId.Cargo, breach.Position + inward * 5f);
        Assert.True(Vector3.Dot(near, inward) < 0f);
        Assert.True(near.Length() > far.Length());
        Assert.True(near.Length() > 10f);
        Assert.Equal(0f, ship.WindAt(RoomId.Engine, ShipLayout.Freighter.Room(RoomId.Engine).Center).Length(), 3);
    }

    [Fact]
    public void WeldingSealsAndLifeSupportRefills()
    {
        var ship = Quiet();
        SetDoors(ship, false);
        var breach = Puncture(ship, RoomId.LifeSupport);
        Run(ship, 20f);
        var low = ship.Room(RoomId.LifeSupport).Pressure;
        ship.Weld(breach, Tuning.WeldSeconds);
        var events = Run(ship, 240f);
        Assert.Contains(events, happened => happened is BreachSealed);
        Assert.Empty(ship.Breaches);
        Assert.True(ship.Room(RoomId.LifeSupport).Pressure > low);
        Assert.True(ship.Room(RoomId.LifeSupport).Pressure > 98_000f);
        Assert.True(ship.AirReserve < Tuning.LifeSupportReserve);
    }

    [Fact]
    public void LosingTheReactorStopsDependents()
    {
        var ship = Quiet();
        Break(ship, SystemKind.Reactor);
        Assert.False(ship.Working(SystemKind.Engine));
        Assert.False(ship.Working(SystemKind.LifeSupport));
        Assert.False(ship.Working(SystemKind.Sensors));
        Assert.All(Hull(ship), room => Assert.Equal(Vector3.Zero, ship.GravityIn(room.Def.Id)));
        ship.Repair(ship.Find(SystemKind.Reactor), Tuning.RepairSeconds);
        Assert.True(ship.Working(SystemKind.LifeSupport));
        Assert.True(ship.GravityIn(RoomId.Cargo).Y < -9f);
    }

    [Fact]
    public void GravityHasSixDirectionsPerRoom()
    {
        var ship = Quiet();
        ship.Room(RoomId.Cargo).GravityMode = GravityMode.Left;
        Assert.True(ship.GravityIn(RoomId.Cargo).X < -9f);
        Assert.True(ship.GravityIn(RoomId.Engine).Y < -9f);
        ship.Room(RoomId.Cargo).GravityMode = GravityMode.Zero;
        Assert.Equal(Vector3.Zero, ship.GravityIn(RoomId.Cargo));
    }

    [Fact]
    public void MeteorWarnsThenOpensTheHull()
    {
        var ship = Quiet(7);
        ship.LaunchMeteor(RoomId.Cargo);
        var events = Run(ship, 10f);
        Assert.Contains(events, happened => happened is MeteorIncoming { Room: RoomId.Cargo });
        Assert.Contains(events, happened => happened is MeteorImpact impact && impact.Jolt.Length() > 0f);
        var breach = Assert.Single(ship.Breaches);
        Assert.InRange(breach.Radius, 0.28f, 0.6f);
        Assert.True(ship.Room(RoomId.Cargo).HullIntegrity < 1f);
    }

    [Fact]
    public void DirectorMixesEmergencies()
    {
        var events = Enumerable.Range(1, 4).SelectMany(seed => Run(Leaving(seed), 400f)).ToArray();
        Assert.Contains(events, happened => happened is MeteorIncoming);
        Assert.Contains(events, happened => happened is FireStarted);
        Assert.Contains(events, happened => happened is PowerTripped or ReactorHot or GravityUpset);
    }

    [Fact]
    public void SameSeedGivesTheSameStory()
    {
        var first = Run(Leaving(42), 200f).Select(happened => happened.GetType()).ToArray();
        var second = Run(Leaving(42), 200f).Select(happened => happened.GetType()).ToArray();
        Assert.NotEmpty(first);
        Assert.Equal(first, second);
    }

    [Fact]
    public void CrewCollapsesInVacuumButHasTimeToWeld()
    {
        var ship = Quiet();
        Break(ship, SystemKind.LifeSupport);
        SetDoors(ship, false);
        Puncture(ship, RoomId.LifeSupport, 0.6f);
        var member = ship.AddCrew();
        member.Room = RoomId.LifeSupport;
        Run(ship, 20f);
        Assert.False(member.Down);
        Run(ship, 100f);
        Assert.True(member.Down);
    }

    [Fact]
    public void ColleagueRevivesTheFallen()
    {
        var ship = Quiet();
        SetDoors(ship, false);
        var member = ship.AddCrew(5);
        member.Room = null;
        Run(ship, 60f);
        Assert.True(member.Down);
        member.Room = RoomId.Quarters;
        for (var i = 0; i < Tuning.ReviveSeconds * 1.6f / Delta && member.Down; i++)
        {
            ship.Revive(member, Delta);
            ship.Step(Delta);
        }
        Assert.False(member.Down);
        Run(ship, 10f);
        Assert.True(member.Health > 0.4f);
    }

    [Fact]
    public void SnapshotCopiesTheWholeShip()
    {
        var host = Quiet();
        var breach = Puncture(host, RoomId.Cargo);
        host.AddCrew(1);
        host.AddCrew(77);
        host.Doors[2].Open = false;
        host.Room(RoomId.Engine).GravityMode = GravityMode.Up;
        host.Damage(host.Find(SystemKind.Sensors), 0.9f);
        host.Ignite(RoomId.Engine, ShipLayout.Freighter.Room(RoomId.Engine).Center);
        host.TripPower();
        Run(host, 5f);
        host.Weld(breach, 3f);
        var guest = Quiet(99);
        guest.AddCrew(500);
        Snapshot.Apply(guest, Snapshot.Write(host));
        Assert.Equal(Snapshot.Write(host), Snapshot.Write(guest));
        Assert.Equal([1, 77], guest.Crew.Select(member => member.Id));
        Assert.False(guest.Working(SystemKind.Sensors));
        var copy = Assert.Single(guest.Breaches);
        host.Weld(breach, Tuning.WeldSeconds);
        Snapshot.Apply(guest, Snapshot.Write(host));
        Assert.Empty(guest.Breaches);
        Assert.True(copy.Sealed);
        Assert.True(Snapshot.Write(host).Length < 1200);
    }

    [Fact]
    public void RestartHealsShipAndKeepsCrew()
    {
        var ship = Quiet();
        ship.AddCrew(1);
        ship.AddCrew(9);
        Puncture(ship, RoomId.Cargo);
        Break(ship, SystemKind.Reactor);
        ship.LaunchMeteor(RoomId.Engine);
        Run(ship, 60f);
        ship.Restart(4);
        Assert.Empty(ship.Breaches);
        Assert.Empty(ship.Meteors);
        Assert.True(ship.Powered);
        Assert.Equal(2, ship.Crew.Count);
        Assert.All(ship.Crew, member => Assert.Equal(1f, member.Health));
        Assert.Empty(ship.Step(Delta));
    }

    [Fact]
    public void BlindShipDoesNotKnowWhereItHurts()
    {
        var ship = Quiet();
        var breached = new HullBreached(Puncture(ship, RoomId.Cargo));
        Assert.Equal("Abriram meu casco. Carga.", ShipVoice.Speak(breached, ShipLayout.Freighter, true));
        Assert.DoesNotContain("Carga", ShipVoice.Speak(breached, ShipLayout.Freighter, false));
    }

    [Fact]
    public void EveryDoorAndMachineBelongsToItsRooms()
    {
        Assert.All(ShipLayout.Freighter.Doors, door =>
        {
            Assert.True(ShipLayout.Freighter.Room(door.A).Contains(door.Center, 0.2f));
            Assert.True(ShipLayout.Freighter.Room(door.B).Contains(door.Center, 0.2f));
        });
        Assert.All(ShipLayout.Freighter.Systems, system =>
            Assert.True(ShipLayout.Freighter.Room(system.Room).Contains(system.Position)));
    }

    [Fact]
    public void ImpactsAvoidGlass()
    {
        foreach (var window in ShipLayout.Freighter.Windows)
        {
            var room = ShipLayout.Freighter.Room(window.Room);
            for (var u = 0.05f; u < 1f; u += 0.05f)
            {
                for (var v = 0.1f; v < 1f; v += 0.1f)
                {
                    var point = ShipLayout.Freighter.AwayFromGlass(room, window.Face, ShipLayout.PointOnFace(room, window.Face, u, v));
                    var offset = Vector3.Abs(point - window.Center);
                    var along = window.Face is Face.Left or Face.Right ? offset.Z : offset.X;
                    var across = window.Face is Face.Up ? offset.Z : offset.Y;
                    Assert.True(along >= window.Size.X * 0.5f + 0.35f || across >= window.Size.Y * 0.5f + 0.35f);
                    Assert.True(room.Contains(point, 0.01f));
                }
            }
        }
    }
}
