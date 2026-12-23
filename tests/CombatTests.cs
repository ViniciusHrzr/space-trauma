using System.Numerics;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Tests;

public class CombatTests
{
    private const float Delta = 1f / 60f;

    private static Ship Flying(int seed = 1)
    {
        var ship = new Ship(seed);
        ship.Emergencies.Enabled = false;
        ship.Dread.Enabled = false;
        ship.Depart();
        ship.Teleport(3000f);
        return ship;
    }

    private static List<SimEvent> Run(Ship ship, float seconds, Action? act = null)
    {
        var events = new List<SimEvent>();
        for (var i = 0; i < seconds / Delta; i++)
        {
            act?.Invoke();
            events.AddRange(ship.Step(Delta));
        }
        return events;
    }

    private static void Track(Ship ship, Hostile hostile)
    {
        var muzzle = ship.Voyage.Position + Vector3.Transform(ShipLayout.Freighter.Turret - ShipLayout.Freighter.Pivot, ship.Voyage.Attitude);
        var offset = hostile.Position - muzzle;
        var drift = hostile.Velocity - ship.Voyage.Velocity;
        ship.AimCannon(1, offset + drift * Ship.Intercept(offset, drift, Tuning.CannonShotSpeed), true);
    }

    [Fact]
    public void HostileOnlyComesDuringTheTrip()
    {
        var ship = new Ship(1);
        Assert.Null(ship.LaunchHostile());
        ship.Depart();
        Assert.NotNull(ship.LaunchHostile());
        ship.Teleport(Tuning.RouteLength - 300f);
        Assert.Null(ship.LaunchHostile());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void IgnoredHostileWoundsTheHullAndThenLeaves(int seed)
    {
        var ship = Flying(seed);
        ship.LaunchHostile();
        var events = Run(ship, 130f);
        Assert.Empty(ship.Hostiles);
        Assert.Contains(events, happened => happened is HullHit);
        Assert.InRange(events.Count(happened => happened is HullBreached), 1, 6);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void GunnerWhoLeadsTheTargetDestroysTheHostile(int seed)
    {
        var ship = Flying(seed);
        var hostile = ship.LaunchHostile()!;
        ship.SetGunner(1);
        var events = Run(ship, 45f, () => Track(ship, hostile));
        Assert.False(hostile.Alive);
        Assert.Single(events, happened => happened is HostileDestroyed);
        Assert.Empty(ship.Hostiles);
    }

    [Fact]
    public void CannonNeedsPowerAndItsOwnGunner()
    {
        var ship = Flying();
        ship.SetGunner(2);
        ship.AimCannon(1, Vector3.UnitY, true);
        Run(ship, 0.5f);
        Assert.Equal(0, ship.Turret.Fired);
        ship.AimCannon(2, Vector3.UnitY, true);
        Run(ship, 0.5f);
        Assert.True(ship.Turret.Fired > 0);
        var fired = ship.Turret.Fired;
        ship.TripPower();
        Run(ship, 0.5f);
        Assert.Equal(fired, ship.Turret.Fired);
        ship.ResetPower();
        ship.SetGunner(0);
        Run(ship, 0.5f);
        Assert.Equal(fired, ship.Turret.Fired);
    }

    [Fact]
    public void CannonIgnoresBrokenAim()
    {
        var ship = Flying();
        ship.SetGunner(1);
        ship.AimCannon(1, new Vector3(float.NaN, 0f, 0f), true);
        ship.AimCannon(1, Vector3.Zero, true);
        Run(ship, 0.3f);
        Assert.Equal(0, ship.Turret.Fired);
    }

    [Fact]
    public void AimDoesNotFollowThePilot()
    {
        var ship = Flying();
        ship.SetGunner(1);
        ship.AimCannon(1, -Vector3.UnitZ, false);
        ship.SetPilot(2);
        Run(ship, 2f, () => ship.Steer(2, 1f, new Vector3(0f, 1f, 0f)));
        Assert.True(Vector3.Dot(ship.Voyage.Forward, -Vector3.UnitZ) < 0.7f);
        Assert.Equal(-Vector3.UnitZ, ship.Turret.Aim);
    }

    [Fact]
    public void CannonCannotAimThroughTheHull()
    {
        var low = Turret.Reach(-Vector3.UnitY);
        Assert.Equal(Tuning.CannonLowest, MathF.Asin(low.Y), 0.001f);
        var high = Turret.Reach(Vector3.UnitY);
        Assert.Equal(1f, high.Length(), 0.001f);
    }

    [Fact]
    public void ArrivingEndsTheFight()
    {
        var ship = Flying();
        ship.LaunchHostile();
        ship.Teleport(Tuning.RouteLength - 120f);
        Run(ship, 40f);
        Assert.Equal(Stage.Unloading, ship.Voyage.Stage);
        Assert.Empty(ship.Hostiles);
        Assert.Empty(ship.Shots);
    }

    [Fact]
    public void FightTravelsInTheSnapshot()
    {
        var ship = Flying();
        var hostile = ship.LaunchHostile()!;
        ship.SetGunner(7);
        ship.AimCannon(7, new Vector3(1f, 1f, 0f), true);
        Run(ship, 1f);
        var copy = new Ship(9);
        Snapshot.Apply(copy, Snapshot.Write(ship));
        Assert.Equal(7, copy.Turret.Gunner);
        Assert.Equal(ship.Turret.Aim, copy.Turret.Aim);
        Assert.Equal(hostile.Position, copy.Hostiles.Single().Position);
        Assert.NotEmpty(copy.Shots);
        Assert.Equal(ship.Shots.Select(shot => shot.Position), copy.Shots.Select(shot => shot.Position));
        Assert.Equal(Snapshot.Write(ship), Snapshot.Write(copy));
    }

    [Fact]
    public void RivetsKillTheCreature()
    {
        var ship = Flying();
        var creature = ship.SummonCreature(RoomId.Engine)!;
        ship.Shoot(creature);
        Assert.Equal(1f, creature.Health);
        Run(ship, Tuning.CreatureApproachSeconds + Tuning.CreatureEmergeSeconds + 1f);
        for (var i = 0; i < 9; i++)
        {
            ship.Shoot(creature);
        }
        Assert.False(creature.Alive);
    }
}
