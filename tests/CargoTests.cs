using System.Numerics;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Tests;

public class CargoTests
{
    private const float Delta = 1f / 60f;

    private static Ship Quiet(ShipLayout? layout = null)
    {
        var ship = new Ship(1, layout);
        ship.Emergencies.Enabled = false;
        ship.Dread.Enabled = false;
        return ship;
    }

    private static Crew Beside(Ship ship, Vector3 place, int id = 1)
    {
        var member = ship.AddCrew(id);
        member.Position = place + Vector3.UnitY;
        member.Room = ship.Layout.RoomAt(place)?.Id;
        return member;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void OnlyCargoTakenAboardIsDelivered(int index)
    {
        var ship = Quiet(ShipLayout.All[index]);
        Assert.Equal(10, ship.CargoOnDock);
        for (var i = 0; i < 6; i++)
        {
            ship.Cargo[i].Position = ship.Layout.CargoSpots[i];
        }
        Assert.True(ship.Depart());
        Assert.Equal(4, ship.CargoLost);
        ship.Teleport(Tuning.RouteLength - 20f);
        Assert.True(ship.Dock());
        for (var i = 0; i < 10; i++)
        {
            ship.Cargo[i].Position = i < 5 || i > 7 ? ship.Layout.DockSpots[i] : ship.Layout.CargoSpots[i];
        }
        Assert.True(ship.Finish());
        Assert.Equal(5, ship.Voyage.Delivered);
    }

    [Fact]
    public void OneCrateHasOneCarrierAndOneCarrierHasOneCrate()
    {
        var ship = Quiet();
        var first = Beside(ship, ship.Cargo[0].Position);
        var second = Beside(ship, ship.Cargo[0].Position, 2);
        ship.Carry(first, 0);
        ship.Carry(second, 0);
        Assert.Equal(1, ship.Cargo[0].Holder);
        ship.Carry(first, 1);
        Assert.Equal(0, ship.Cargo[0].Holder);
        Assert.Equal(1, ship.Cargo[1].Holder);
        ship.Carry(first, -1);
        Assert.All(ship.Cargo, cargo => Assert.Equal(0, cargo.Holder));
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(10)]
    [InlineData(int.MaxValue)]
    public void UnknownCrateIsIgnored(int id)
    {
        var ship = Quiet();
        ship.Carry(Beside(ship, ship.Cargo[0].Position), id);
        Assert.All(ship.Cargo, cargo => Assert.Equal(0, cargo.Holder));
    }

    [Fact]
    public void FarLostOrFaintedHandsHoldNothing()
    {
        var ship = Quiet();
        var member = Beside(ship, ship.Cargo[0].Position + Vector3.UnitX * 5f);
        ship.Carry(member, 0);
        Assert.Equal(0, ship.Cargo[0].Holder);
        member.Position = ship.Cargo[0].Position;
        ship.Carry(member, 0);
        Assert.Equal(1, ship.Cargo[0].Holder);
        ship.Harm(member, 1f);
        ship.Step(Delta);
        Assert.Equal(0, ship.Cargo[0].Holder);
        ship.Cargo[1].Position = new Vector3(0f, 0f, 500f);
        ship.Step(Delta);
        Assert.True(ship.Cargo[1].Lost);
        var other = Beside(ship, ship.Cargo[1].Position, 2);
        ship.Carry(other, 1);
        Assert.Equal(0, ship.Cargo[1].Holder);
    }

    [Fact]
    public void WhoLeavesTheGameLetsGo()
    {
        var ship = Quiet();
        ship.Carry(Beside(ship, ship.Cargo[0].Position, 4), 0);
        ship.RemoveCrew(4);
        ship.Step(Delta);
        Assert.Equal(0, ship.Cargo[0].Holder);
    }

    [Fact]
    public void BreachTakesLooseCargoButNotWhatIsHeldOrWelded()
    {
        var ship = Quiet();
        var room = ship.Layout.Room(RoomId.Cargo);
        var breach = ship.OpenBreach(room.Id, Face.Right, ShipLayout.PointOnFace(room, Face.Right, 0.25f, 0.25f), 0.5f);
        var edge = breach.Position - Vector3.UnitX * 0.5f;
        ship.Cargo[0].Position = edge;
        ship.Cargo[1].Position = edge;
        ship.Carry(Beside(ship, edge), 0);
        ship.Step(Delta);
        Assert.False(ship.Cargo[0].Lost);
        Assert.True(ship.Cargo[1].Lost);
        ship.RecoverCargo(1);
        ship.Weld(breach, Tuning.WeldSeconds * 0.6f);
        ship.Step(Delta);
        Assert.False(ship.Cargo[1].Lost);
    }

    [Fact]
    public void GuestsReceiveCargoAndRestartBringsItBack()
    {
        var host = Quiet();
        var guest = Quiet();
        host.Cargo[3].Position = host.Layout.CargoSpots[3];
        host.Cargo[3].Turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1f);
        host.Carry(Beside(host, host.Cargo[3].Position), 3);
        host.Depart();
        Snapshot.Apply(guest, Snapshot.Write(host));
        Assert.Equal(9, guest.CargoLost);
        Assert.Equal(host.Cargo[3].Position, guest.Cargo[3].Position);
        Assert.Equal(host.Cargo[3].Turn, guest.Cargo[3].Turn);
        Assert.Equal(1, guest.Cargo[3].Holder);
        host.Restart(2);
        Assert.Equal(10, host.CargoOnDock);
        Assert.All(host.Cargo, cargo => Assert.Equal(0, cargo.Holder));
    }
}
