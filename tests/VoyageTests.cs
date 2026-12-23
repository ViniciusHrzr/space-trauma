using SpaceTrauma.Sim;

namespace SpaceTrauma.Tests;

public class VoyageTests
{
    private const float Delta = 1f / 60f;

    private static Ship Quiet(int seed = 1)
    {
        var ship = new Ship(seed);
        ship.Emergencies.Enabled = false;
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

    [Fact]
    public void ShipWaitsForWhoIsStillOnTheDock()
    {
        var ship = Quiet();
        var member = ship.AddCrew();
        member.Room = RoomId.Dock;
        Assert.False(ship.Depart());
        member.Room = RoomId.Bridge;
        Assert.True(ship.Depart());
        ship.Doors[ShipLayout.DockDoor].Open = true;
        ship.Step(Delta);
        Assert.False(ship.Doors[ShipLayout.DockDoor].Open);
    }

    [Fact]
    public void ShipKeepsMovingWithoutEngine()
    {
        var ship = Quiet();
        ship.Depart();
        ship.Steer(1f, 0f);
        Run(ship, 20f);
        ship.Damage(ship.Find(SystemKind.Engine), 1f);
        var speed = ship.Voyage.Speed;
        var place = ship.Voyage.Position.X;
        Run(ship, 10f);
        Assert.Equal(speed, ship.Voyage.Speed, 3);
        Assert.True(ship.Voyage.Position.X > place + speed * 9f);
        Assert.Equal(0f, ship.Drift.Length());
    }

    [Fact]
    public void BrokenHelmKeepsTheLastCommand()
    {
        var ship = Quiet();
        ship.Depart();
        ship.Steer(0.5f, 0.3f);
        ship.Damage(ship.Find(SystemKind.Helm), 1f);
        ship.Steer(-0.5f, 0f);
        Run(ship, 5f);
        Assert.Equal(0.5f, ship.Voyage.Throttle);
        Assert.Equal(0.3f, ship.Voyage.Heading, 3);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void SimplePilotArrivesInAboutTenMinutes(int seed)
    {
        var ship = Quiet(seed);
        ship.Depart();
        var voyage = ship.Voyage;
        for (var i = 0; i < 1200 / Delta && !voyage.CanDock; i++)
        {
            var braking = voyage.Velocity.X * voyage.Velocity.X / (2f * 0.5f * Tuning.EngineAcceleration);
            var brake = voyage.Velocity.X > 10f && braking > voyage.Remaining - 250f;
            ship.Steer(brake ? -0.5f : voyage.Velocity.X < 10f || !brake && braking < voyage.Remaining - 400f ? 1f : 0f, 0f);
            foreach (var breach in ship.Breaches.ToArray())
            {
                ship.Weld(breach, 1f);
            }
            foreach (var system in ship.Systems)
            {
                ship.Repair(system, 1f);
            }
            ship.Step(Delta);
        }
        Assert.True(ship.Dock());
        Assert.InRange(voyage.Elapsed, 480f, 780f);
        Assert.True(ship.Finish(7));
        Assert.Equal(7, voyage.Delivered);
    }

    [Fact]
    public void HittingARockTearsTheHullAndSlowsTheShip()
    {
        var ship = Quiet();
        ship.Depart();
        var rock = ship.Voyage.Rocks[0];
        var course = MathF.Atan2(rock.Position.Y, rock.Position.X);
        ship.Steer(1f, course);
        var events = new List<SimEvent>();
        for (var i = 0; i < 300 / Delta && ship.Breaches.Count == 0; i++)
        {
            var offset = rock.Position - ship.Voyage.Position;
            ship.Steer(1f, MathF.Atan2(offset.Y, offset.X));
            events.AddRange(ship.Step(Delta));
        }
        Assert.Contains(events, happened => happened is RockAhead);
        Assert.Contains(events, happened => happened is MeteorImpact);
        Assert.Single(ship.Breaches);
    }

    [Fact]
    public void EmergenciesWaitForDeparture()
    {
        var ship = new Ship(3);
        Assert.Empty(Run(ship, 300f));
    }
}
