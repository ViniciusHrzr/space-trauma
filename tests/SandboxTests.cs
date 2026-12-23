using SpaceTrauma.Sim;

namespace SpaceTrauma.Tests;

public class SandboxTests
{
    private const float Delta = 1f / 60f;

    private static Ship Open()
    {
        var ship = new Ship(11);
        ship.StartSandbox();
        ship.AddCrew().Room = RoomId.Bridge;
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NothingHappensAlone(bool travelling)
    {
        var ship = Open();
        if (travelling)
        {
            Assert.True(ship.Depart());
        }
        var events = Run(ship, 400f);
        Assert.DoesNotContain(events, happened => happened is not (Departed or TurbulenceMet));
    }

    [Fact]
    public void EmergenciesCanBeTurnedOnAtTheDock()
    {
        var ship = Open();
        ship.Emergencies.Enabled = true;
        Assert.NotEmpty(Run(ship, 200f));
    }

    [Fact]
    public void DeliveryNeverEndsInSandbox()
    {
        var ship = Open();
        ship.Depart();
        ship.Teleport(Tuning.RouteLength - 20f);
        Assert.True(ship.Dock());
        Assert.False(ship.Finish(5));
        Assert.Equal(Stage.Unloading, ship.Voyage.Stage);
        ship.ReturnToDock();
        Assert.Equal(Stage.Loading, ship.Voyage.Stage);
        Assert.True(ship.Depart());
    }

    [Theory]
    [InlineData(RoomId.Bridge)]
    [InlineData(RoomId.Quarters)]
    [InlineData(RoomId.Cargo)]
    [InlineData(RoomId.LifeSupport)]
    [InlineData(RoomId.Reactor)]
    [InlineData(RoomId.Engine)]
    public void HullTearsAndSealsInTheChosenRoom(RoomId room)
    {
        var ship = Open();
        for (var i = 0; i < 20; i++)
        {
            Assert.Equal(room, ship.TearHull(room).Room);
        }
        ship.SealHull(room);
        Assert.Empty(ship.Breaches);
    }

    [Fact]
    public void AirAndTemperatureObeyThePanel()
    {
        var ship = Open();
        var room = ship.Room(RoomId.Engine);
        ship.SetTemperature(RoomId.Engine, Tuning.ColdFault);
        Assert.Equal(Tuning.StandardPressure, room.Pressure, 50f);
        ship.SetAir(RoomId.Engine, 0.4f);
        Assert.Equal(Tuning.StandardPressure * 0.4f, room.Pressure, 50f);
        ship.SetAir(RoomId.Engine, 0.001f);
        ship.SetTemperature(RoomId.Engine, Tuning.HotFault);
        Run(ship, 5f);
        Assert.All(ship.Rooms, each => Assert.True(float.IsFinite(each.Pressure) && float.IsFinite(each.Temperature)));
    }

    [Fact]
    public void EveryMachineBreaksAndMends()
    {
        var ship = Open();
        foreach (var system in ship.Systems)
        {
            ship.Break(system);
            Assert.Contains(Run(ship, Delta), happened => happened is SystemFailed);
            ship.Mend(system);
            Assert.Contains(Run(ship, Delta), happened => happened is SystemRestored);
        }
    }

    [Fact]
    public void BrokenMachinesCanStillBeDestabilized()
    {
        var ship = Open();
        var reactor = ship.Find(SystemKind.Reactor);
        ship.Break(reactor);
        ship.Destabilize(reactor);
        Assert.Contains(Run(ship, Tuning.MeltdownSeconds + 1f), happened => happened is Meltdown);
        ship.MendEverything();
        ship.Destabilize(ship.GravityGenerator(RoomId.Cargo));
        Assert.NotEqual(GravityMode.Down, ship.Room(RoomId.Cargo).GravityMode);
        ship.Break(ship.Find(SystemKind.LifeSupport));
        ship.FailClimate(true);
        Assert.Contains(Run(ship, Delta), happened => happened is ClimateUpset { Cold: true });
    }

    [Fact]
    public void ImmortalCrewSurvivesVacuum()
    {
        var ship = Open();
        ship.Immortal = true;
        foreach (var room in ship.Rooms)
        {
            ship.SetAir(room.Def.Id, 0f);
        }
        ship.SetAirReserve(0f);
        Assert.DoesNotContain(Run(ship, 120f), happened => happened is CrewDown);
        ship.Harm(ship.Crew[0], 1f);
        Assert.False(ship.Crew[0].Down);
    }

    [Fact]
    public void ScaresNeedAWholeShip()
    {
        var ship = Open();
        Assert.True(ship.Scare(DreadKind.Knock, RoomId.Engine, 1));
        Assert.True(ship.Scare(DreadKind.Whisper, RoomId.Engine, 1));
        var cues = Run(ship, Delta).OfType<DreadStirred>().Select(stirred => stirred.Cue).ToArray();
        Assert.Equal(RoomId.Engine, cues[0].Room);
        Assert.Equal(1, cues[1].CrewId);
        ship.TearHull(RoomId.Engine);
        Assert.False(ship.Scare(DreadKind.Knock, RoomId.Engine, 1));
    }

    [Fact]
    public void CreatureLeavesOnCommand()
    {
        var ship = Open();
        ship.SummonCreature(RoomId.Engine);
        ship.KillCreatures();
        Assert.Empty(ship.Creatures);
        ship.SummonCreature(RoomId.Engine);
        Run(ship, Tuning.CreatureApproachSeconds + Tuning.CreatureEmergeSeconds + 1f);
        ship.KillCreatures();
        Assert.False(ship.Creatures.Single().Alive);
        ship.BanishCreatures();
        Assert.Empty(ship.Creatures);
    }

    [Fact]
    public void MendEverythingLeavesTheShipQuiet()
    {
        var ship = Open();
        foreach (var room in ship.Rooms.Take(ShipLayout.Freighter.ShipRoomCount).Select(room => room.Def.Id))
        {
            ship.TearHull(room);
            ship.IgniteIn(room);
            ship.JamDoors(room);
            ship.Break(ship.GravityGenerator(room));
            ship.SetTemperature(room, Tuning.HotFault);
        }
        ship.Destabilize(ship.Find(SystemKind.Reactor));
        ship.FailClimate(false);
        ship.TripPower();
        ship.LaunchMeteor();
        ship.SummonCreature();
        Run(ship, 30f);
        ship.MendEverything();
        Run(ship, Delta);
        Assert.Empty(Run(ship, 60f));
        Assert.True(ship.Powered);
        Assert.All(ship.Systems, system => Assert.Equal(1f, system.Integrity));
        Assert.All(ship.Rooms, room => Assert.Equal(Tuning.StandardPressure, room.Pressure, 500f));
        Assert.All(ship.Crew, member => Assert.False(member.Down));
    }

    [Fact]
    public void RestartKeepsTheSandbox()
    {
        var ship = Open();
        ship.Immortal = true;
        ship.TearHull(RoomId.Cargo);
        ship.Restart(3);
        Assert.True(ship.Sandbox && ship.Immortal);
        Assert.False(ship.Emergencies.Enabled || ship.Dread.Enabled);
        Assert.Empty(ship.Breaches);
    }
}
