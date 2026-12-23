using System.Numerics;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Tests;

public class WorkTests
{
    private static Crew At(Ship ship, Vector3 place, int id = 1)
    {
        var member = ship.AddCrew(id);
        member.Position = place;
        return member;
    }

    [Fact]
    public void WeldingNeedsReachAndTheRightTarget()
    {
        var ship = new Ship(1);
        var breach = ship.TearHull(RoomId.Cargo);
        var member = At(ship, breach.Position + Vector3.UnitY * (Tuning.Reach + 0.1f));
        ship.Work(member, WorkKind.Weld, breach.Id, 1f);
        Assert.Equal(0f, breach.WeldProgress);
        member.Position = breach.Position + Vector3.UnitY * (Tuning.Reach - 0.1f);
        ship.Work(member, WorkKind.Weld, breach.Id + 1, 1f);
        Assert.Equal(0f, breach.WeldProgress);
        ship.Work(member, WorkKind.Weld, breach.Id, 1f);
        Assert.True(breach.WeldProgress > 0f);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1000)]
    public void UnknownMachineIsIgnored(int target)
    {
        var ship = new Ship(1);
        var helm = ship.Find(SystemKind.Helm);
        ship.Break(helm);
        ship.Work(At(ship, helm.Def.Position), WorkKind.Repair, target, 1f);
        Assert.Equal(0f, helm.Integrity);
        ship.Work(ship.AddCrew(), WorkKind.Repair, Array.IndexOf(ship.Systems, helm), 1f);
        Assert.True(helm.Integrity > 0f);
    }

    [Fact]
    public void FaintedCrewCannotWorkAndCanBeRevived()
    {
        var ship = new Ship(1);
        var fallen = At(ship, Vector3.Zero);
        var friend = At(ship, Vector3.UnitX, 2);
        ship.Harm(fallen, 1f);
        ship.Work(fallen, WorkKind.Revive, 1, 100f);
        Assert.True(fallen.Down);
        ship.Work(friend, WorkKind.Revive, 9, 100f);
        Assert.Equal(2, ship.Crew.Count);
        ship.Work(friend, WorkKind.Revive, 1, 100f);
        Assert.False(fallen.Down);
    }

    [Fact]
    public void SeatsStayWithWhoIsThereAndPassWhenTheyLeave()
    {
        var ship = new Ship(1);
        var helm = ship.Find(SystemKind.Helm).Def.Position;
        var first = At(ship, helm);
        At(ship, helm, 2);
        At(ship, ship.Layout.GunSeat, 3);
        ship.Man([2, 3]);
        Assert.Equal((2, 3), (ship.Voyage.Pilot, ship.Turret.Gunner));
        ship.Man([1, 2, 3]);
        Assert.Equal(2, ship.Voyage.Pilot);
        ship.Man([1]);
        Assert.Equal((1, 0), (ship.Voyage.Pilot, ship.Turret.Gunner));
        ship.Harm(first, 1f);
        ship.Man([1]);
        Assert.Equal(0, ship.Voyage.Pilot);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(99)]
    public void UnknownDoorIsIgnored(int id)
    {
        var ship = new Ship(1);
        var before = ship.Doors.Select(door => door.Open).ToArray();
        ship.ToggleDoor(id);
        Assert.Equal(before, ship.Doors.Select(door => door.Open));
    }

    [Fact]
    public void DockDoorOnlyMovesWhileDocked()
    {
        var ship = new Ship(1);
        var door = ship.Doors[ShipLayout.DockDoor];
        var open = door.Open;
        ship.ToggleDoor(ShipLayout.DockDoor);
        Assert.NotEqual(open, door.Open);
        ship.Depart();
        ship.ToggleDoor(ShipLayout.DockDoor);
        Assert.False(door.Open);
    }
}
