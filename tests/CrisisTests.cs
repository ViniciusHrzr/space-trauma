using System.Numerics;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Tests;

public class CrisisTests
{
    private const float Delta = 1f / 60f;

    private static Ship Quiet()
    {
        var ship = new Ship(5);
        ship.Emergencies.Enabled = false;
        ship.Depart();
        ship.Step(Delta);
        return ship;
    }

    private static List<SimEvent> Run(Ship ship, float seconds)
    {
        var events = new List<SimEvent>();
        for (var i = 0; i < seconds / Delta; i++)
        {
            events.AddRange(ship.Step(Delta));
        }
        return events;
    }

    private static Vector3 Floor(RoomId id)
    {
        var room = ShipLayout.Freighter.Room(id);
        return room.Center with { Y = room.Min.Y };
    }

    private static void Seal(Ship ship)
    {
        foreach (var door in ship.Doors)
        {
            door.Open = false;
        }
    }

    [Fact]
    public void FireGrowsHeatsAndEatsOxygen()
    {
        var ship = Quiet();
        Seal(ship);
        ship.Ignite(RoomId.LifeSupport, Floor(RoomId.LifeSupport));
        var room = ship.Room(RoomId.LifeSupport);
        var oxygen = room.Oxygen;
        Run(ship, 60f);
        Assert.True(ship.Fires.Count > 1);
        Assert.True(room.Temperature > 305f);
        Assert.True(room.Oxygen < oxygen * 0.95f);
    }

    [Fact]
    public void VacuumKillsFire()
    {
        var ship = Quiet();
        Seal(ship);
        ship.Damage(ship.Find(SystemKind.LifeSupport), 1f);
        ship.Ignite(RoomId.LifeSupport, Floor(RoomId.LifeSupport));
        ship.OpenBreach(RoomId.LifeSupport, Face.Left, ShipLayout.PointOnFace(ShipLayout.Freighter.Room(RoomId.LifeSupport), Face.Left, 0.5f, 0.5f), 0.6f);
        var events = Run(ship, 60f);
        Assert.Empty(ship.Fires);
        Assert.Contains(events, happened => happened is FireOut);
    }

    [Fact]
    public void ExtinguishingEndsFire()
    {
        var ship = Quiet();
        var fire = ship.Ignite(RoomId.Cargo, Floor(RoomId.Cargo));
        for (var i = 0; i < Tuning.ExtinguishSeconds / Delta && ship.Fires.Count > 0; i++)
        {
            ship.Extinguish(fire, Delta);
            ship.Step(Delta);
        }
        Assert.Empty(ship.Fires);
    }

    [Fact]
    public void FireBurnsWhoStandsInIt()
    {
        var ship = Quiet();
        var member = ship.AddCrew();
        member.Room = RoomId.Cargo;
        member.Position = Floor(RoomId.Cargo) + Vector3.UnitY;
        ship.Ignite(RoomId.Cargo, Floor(RoomId.Cargo));
        Run(ship, 5f);
        Assert.True(member.Health < 0.95f);
    }

    [Fact]
    public void NeglectedReactorTearsTheHullAndBurns()
    {
        var ship = Quiet();
        ship.UpsetReactor();
        var events = Run(ship, Tuning.MeltdownSeconds + 2f);
        Assert.Contains(events, happened => happened is ReactorHot);
        Assert.Contains(events, happened => happened is Meltdown);
        Assert.Contains(ship.Breaches, breach => breach.Room == RoomId.Reactor);
        Assert.Contains(events, happened => happened is FireStarted { Room: RoomId.Reactor });
        Assert.False(ship.Powered);
    }

    [Fact]
    public void RepairedReactorCools()
    {
        var ship = Quiet();
        ship.UpsetReactor();
        Run(ship, 40f);
        ship.Repair(ship.Find(SystemKind.Reactor), Tuning.RepairSeconds);
        Run(ship, 40f);
        Assert.Equal(0f, ship.ReactorHeat);
        Assert.Empty(ship.Breaches);
    }

    [Fact]
    public void TrippedPowerStopsEverythingUntilReset()
    {
        var ship = Quiet();
        ship.TripPower();
        Assert.False(ship.Working(SystemKind.LifeSupport));
        Assert.Equal(Vector3.Zero, ship.GravityIn(RoomId.Bridge));
        ship.ResetPower();
        Assert.True(ship.Working(SystemKind.LifeSupport));
    }

    [Fact]
    public void FaultyGravityFlipsUntilRepaired()
    {
        var ship = Quiet();
        ship.UpsetGravity(RoomId.Cargo);
        var seen = new HashSet<GravityMode>();
        for (var i = 0; i < 40; i++)
        {
            Run(ship, 1f);
            seen.Add(ship.Room(RoomId.Cargo).GravityMode);
        }
        Assert.True(seen.Count > 2);
        ship.Repair(ship.Systems.First(system => system.Def is { Kind: SystemKind.Gravity, Room: RoomId.Cargo }), Tuning.RepairSeconds);
        Run(ship, 20f);
        Assert.Equal(GravityMode.Down, ship.Room(RoomId.Cargo).GravityMode);
    }

    [Fact]
    public void JammedDoorMovesAloneThenStops()
    {
        var ship = Quiet();
        ship.JamDoor(1);
        var changes = 0;
        var before = ship.Doors[1].Open;
        for (var i = 0; i < 60 * 60; i++)
        {
            ship.Step(Delta);
            changes += ship.Doors[1].Open != before ? 1 : 0;
            before = ship.Doors[1].Open;
            Assert.True(changes == 0 || i < Tuning.JamSeconds * 60f + 60f || changes < 9);
        }
        Assert.InRange(changes, 3, 8);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ClimateFaultBecomesDangerousAndRecovers(bool cold)
    {
        var ship = Quiet();
        ship.UpsetClimate(cold);
        Run(ship, 150f);
        var temperature = ship.Room(RoomId.Quarters).Temperature;
        Assert.True(cold ? temperature < Tuning.ColdLimit : temperature > Tuning.HotLimit);
        ship.Repair(ship.Find(SystemKind.LifeSupport), Tuning.RepairSeconds);
        Run(ship, 600f);
        Assert.InRange(ship.Room(RoomId.Quarters).Temperature, 288f, 300f);
    }
}
