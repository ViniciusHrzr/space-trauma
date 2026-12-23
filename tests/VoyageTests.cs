using System.Numerics;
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

    private static Ship Flying(int seed = 1, float along = 3000f)
    {
        var ship = Quiet(seed);
        ship.Depart();
        ship.Teleport(along);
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

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void ShipArrivesAloneInAboutTenMinutesWithoutHittingAnything(int seed)
    {
        var ship = Quiet(seed);
        ship.Depart();
        var events = new List<SimEvent>();
        for (var i = 0; i < 900 / Delta && ship.Voyage.Stage == Stage.Travel; i++)
        {
            events.AddRange(ship.Step(Delta));
        }
        Assert.Equal(Stage.Unloading, ship.Voyage.Stage);
        Assert.DoesNotContain(events, happened => happened is MeteorImpact);
        Assert.InRange(ship.Voyage.Elapsed, 540f, 720f);
        Assert.True(ship.Finish(7));
        Assert.Equal(7, ship.Voyage.Delivered);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void ShipFindsTheRouteAgainAfterThePilotLeavesIt(int seed)
    {
        var ship = Flying(seed);
        ship.SetPilot(1);
        ship.Steer(1, 1f, new Vector3(0.7f, 0.5f, 0.3f));
        Run(ship, 2f);
        ship.Steer(1, 1f, Vector3.Zero);
        Run(ship, 12f);
        ship.SetPilot(0);
        var hits = ship.Breaches.Count;
        var gate = ship.Voyage.Gate;
        Run(ship, 90f);
        Assert.Equal(Guidance.Automatic, ship.Voyage.Guidance);
        Assert.True(ship.Voyage.Gate > gate + 3);
        Assert.InRange(Vector3.Distance(ship.Voyage.Position, ship.Voyage.Goal), 0f, Tuning.GateSpacing + 60f);
        Assert.Equal(hits, ship.Breaches.Count);
    }

    [Fact]
    public void RollAndSpeedFollowTheMeasuredCurve()
    {
        var ship = Flying();
        ship.SetPilot(1);
        ship.Steer(1, 1f, Vector3.UnitZ);
        Run(ship, 0.2f);
        Assert.InRange(ship.Voyage.Spin.Z * 180f / MathF.PI, 60f, 75f);
        Run(ship, 0.55f);
        Assert.InRange(ship.Voyage.Speed, 14f, 18f);
        Run(ship, 0.75f);
        Assert.InRange(ship.Voyage.Spin.Z * 180f / MathF.PI, 106f, 111f);
        ship.Steer(1, 1f, Vector3.Zero);
        Run(ship, 1f);
        Assert.InRange(ship.Voyage.Spin.Z * 180f / MathF.PI, 0f, 2f);
    }

    [Fact]
    public void ShipTurnsUpsideDownWithoutChangingGravityInside()
    {
        var ship = Flying();
        ship.SetPilot(1);
        for (var i = 0; i < 300 && Vector3.Transform(Vector3.UnitY, ship.Voyage.Attitude).Y > -0.95f; i++)
        {
            ship.Steer(1, 0f, Vector3.UnitZ);
            ship.Step(Delta);
        }
        Assert.True(Vector3.Transform(Vector3.UnitY, ship.Voyage.Attitude).Y < -0.9f);
        Assert.Equal(-Tuning.StandardGravity, ship.GravityIn(RoomId.Cargo).Y, 3);
        Assert.InRange(ship.DriftAt(RoomId.Cargo, new Vector3(3f, 0f, -14f)).Length(), 0f, 1f);
    }

    [Fact]
    public void ManeuverThrowsLooseThingsOnlyWithoutGravity()
    {
        var ship = Flying();
        ship.SetPilot(1);
        ship.Steer(1, 0f, Vector3.UnitY);
        ship.Step(Delta);
        var place = new Vector3(3f, 0f, -14f);
        Assert.True(ship.DriftAt(RoomId.Cargo, place).Length() < 1.01f);
        ship.Room(RoomId.Cargo).GravityMode = GravityMode.Zero;
        Assert.InRange(ship.DriftAt(RoomId.Cargo, place).Length(), 2f, Tuning.DriftLimit + 0.01f);
    }

    [Fact]
    public void ShipKeepsMovingWithoutEngine()
    {
        var ship = Flying();
        Run(ship, 5f);
        ship.Damage(ship.Find(SystemKind.Engine), 1f);
        var velocity = ship.Voyage.Velocity;
        Run(ship, 3f);
        Assert.Equal(velocity, ship.Voyage.Velocity);
        Assert.Equal(0f, ship.Drift.Length(), 3);
    }

    [Fact]
    public void BrokenHelmKeepsTheLastCommand()
    {
        var ship = Flying(2);
        ship.SetPilot(1);
        ship.Steer(1, 0.5f, new Vector3(0f, 0.3f, 0f));
        Run(ship, 2f);
        ship.Damage(ship.Find(SystemKind.Helm), 1f);
        ship.Steer(1, -0.4f, Vector3.Zero);
        ship.SetPilot(0);
        Run(ship, 2f);
        Assert.Equal(Guidance.Locked, ship.Voyage.Guidance);
        Assert.Equal(0.5f, ship.Voyage.Throttle);
        Assert.Equal(0.3f * Tuning.TurnRate, ship.Voyage.Spin.Y, 3);
    }

    [Fact]
    public void BlindShipGoesStraight()
    {
        var ship = Flying();
        Run(ship, 5f);
        ship.Damage(ship.Find(SystemKind.Sensors), 1f);
        Run(ship, 2f);
        var forward = ship.Voyage.Forward;
        Run(ship, 2f);
        Assert.Equal(Guidance.Blind, ship.Voyage.Guidance);
        Assert.True(Vector3.Dot(forward, ship.Voyage.Forward) > 0.9999f);
        Assert.True(ship.Voyage.Speed > 15f);
    }

    [Fact]
    public void OnlyThePilotSteers()
    {
        var ship = Flying();
        ship.SetPilot(2);
        ship.Steer(1, 1f, Vector3.One);
        Assert.Equal(0f, ship.Voyage.Throttle);
        ship.Steer(2, 1f, Vector3.One);
        Assert.Equal(1f, ship.Voyage.Throttle);
    }

    [Fact]
    public void HittingARockTearsTheHullAndPushesTheShipBack()
    {
        var ship = Flying();
        var voyage = ship.Voyage;
        var rock = voyage.Course.Rocks.Where(rock => rock.Radius > 5f).Where(rock => Vector3.Distance(rock.Position, voyage.Position) > 90f).MinBy(rock => Vector3.Distance(rock.Position, voyage.Position));
        ship.SetPilot(1);
        var events = new List<SimEvent>();
        for (var i = 0; i < 120 / Delta && ship.Breaches.Count == 0; i++)
        {
            var local = Vector3.Normalize(voyage.Local(rock.Position));
            ship.Steer(1, local.Z < -0.98f ? 1f : 0f, new Vector3(local.Y, -local.X, 0f) * 2f + (local.Z > 0f ? Vector3.UnitY : Vector3.Zero));
            events.AddRange(ship.Step(Delta));
        }
        Assert.Contains(events, happened => happened is RockAhead);
        Assert.Contains(events, happened => happened is MeteorImpact);
        Assert.Single(ship.Breaches);
    }

    [Fact]
    public void RouteIsClearAndTurbulenceStaysInsideTheClouds()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var course = new Course(seed);
            Assert.True(course.Rocks.Count > 1000);
            foreach (var gate in course.Gates)
            {
                Assert.All(course.Rocks, rock => Assert.True(Vector3.Distance(rock.Position, gate.Position) > rock.Radius + Tuning.GateRadius));
            }
            Assert.Equal(0f, course.TurbulenceAt(Vector3.Zero));
            Assert.All(course.Clouds, cloud => Assert.Equal(1f, course.TurbulenceAt(cloud.Position)));
        }
    }

    [Fact]
    public void EveryoneReceivesTheSameSpace()
    {
        var host = Flying(5);
        host.LaunchMeteor(RoomId.Cargo);
        Run(host, 2f);
        var guest = new Ship(99);
        Snapshot.Apply(guest, Snapshot.Write(host));
        Assert.Equal(host.Voyage.Position, guest.Voyage.Position);
        Assert.Equal(host.Voyage.Attitude, guest.Voyage.Attitude);
        Assert.Equal(host.Voyage.Course.Rocks, guest.Voyage.Course.Rocks);
        Assert.Equal(host.Meteors, guest.Meteors);
    }

    [Fact]
    public void EmergenciesWaitForDeparture()
    {
        var ship = new Ship(3);
        Assert.Empty(Run(ship, 300f));
    }
}
