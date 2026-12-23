using System.Numerics;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Tests;

public class CreatureTests
{
    private const float Delta = 1f / 60f;

    private static Ship Quiet()
    {
        var ship = new Ship(5);
        ship.Emergencies.Enabled = false;
        return ship;
    }

    private static Crew Place(Ship ship, int id, RoomId room)
    {
        var def = ShipLayout.Freighter.Room(room);
        var member = ship.AddCrew(id);
        member.Room = room;
        member.Position = def.Center with { Y = def.Min.Y + 0.9f };
        return member;
    }

    private static List<SimEvent> Run(Ship ship, float seconds, Func<bool>? until = null)
    {
        var events = new List<SimEvent>();
        for (var i = 0; i < seconds / Delta && until?.Invoke() != true; i++)
        {
            events.AddRange(ship.Step(Delta));
            foreach (var creature in ship.Creatures)
            {
                Move(creature);
            }
        }
        return events;
    }

    private static void Move(Creature creature)
    {
        if (!creature.Inside || creature.Loose)
        {
            return;
        }
        var offset = creature.Goal - creature.Position;
        var speed = creature.Mood == CreatureMood.Leaping ? Tuning.CreatureLeapSpeed : creature.Pace;
        var step = speed * Delta;
        creature.Position += offset.Length() <= step ? offset : Vector3.Normalize(offset) * step;
        creature.Grounded = creature.Mood != CreatureMood.Leaping;
    }

    private static Creature Released(Ship ship, RoomId room)
    {
        var creature = ship.SummonCreature(room)!;
        Run(ship, 30f, () => creature.Inside);
        return creature;
    }

    [Fact]
    public void TearsTheHullWhenThereIsNoBreach()
    {
        var ship = Quiet();
        var creature = ship.SummonCreature(RoomId.Cargo)!;
        var events = Run(ship, 30f, () => creature.Inside);
        Assert.Contains(events, happened => happened is CreatureNear { Room: RoomId.Cargo });
        Assert.Contains(events, happened => happened is CreatureEntered { Room: RoomId.Cargo });
        Assert.Single(ship.Breaches);
        Assert.Equal(RoomId.Cargo, ShipLayout.Freighter.RoomAt(creature.Position)?.Id);
    }

    [Fact]
    public void UsesAnOpenBreach()
    {
        var ship = Quiet();
        var engine = ShipLayout.Freighter.Room(RoomId.Engine);
        ship.OpenBreach(RoomId.Engine, Face.Left, ShipLayout.PointOnFace(engine, Face.Left, 0.3f, 0.4f), 0.4f);
        var creature = Released(ship, RoomId.Bridge);
        Assert.Single(ship.Breaches);
        Assert.Equal(RoomId.Engine, creature.Room);
    }

    [Fact]
    public void OnlyOneLivesAtATime()
    {
        var ship = Quiet();
        Assert.NotNull(ship.SummonCreature());
        Assert.Null(ship.SummonCreature());
    }

    [Theory]
    [InlineData(RoomId.Engine, RoomId.Cargo)]
    [InlineData(RoomId.Cargo, RoomId.Bridge)]
    [InlineData(RoomId.Bridge, RoomId.Engine)]
    public void CrossesTheShipAndBites(RoomId start, RoomId end)
    {
        var ship = Quiet();
        foreach (var door in ship.Doors)
        {
            door.Open = true;
        }
        var member = Place(ship, 1, end);
        Released(ship, start);
        var events = Run(ship, 40f, () => member.Health < 0.9f);
        Assert.Contains(events, happened => happened is CreatureBit { CrewId: 1 });
    }

    [Fact]
    public void ClosedDoorsHoldItAndItTurnsOnTheMachines()
    {
        var ship = Quiet();
        foreach (var door in ship.Doors)
        {
            door.Open = false;
        }
        var member = Place(ship, 1, RoomId.LifeSupport);
        var creature = Released(ship, RoomId.Reactor);
        var events = Run(ship, 40f);
        Assert.Equal(RoomId.Reactor, creature.Room);
        Assert.False(member.Down);
        Assert.Contains(events, happened => happened is CreaturePounds);
        Assert.DoesNotContain(events, happened => happened is CreatureBit);
        Assert.Contains(ship.Systems, system => system.Def.Room == RoomId.Reactor && system.Integrity < 0.9f);
    }

    [Fact]
    public void TorchMakesItFleeOnceThenKillsIt()
    {
        var ship = Quiet();
        var creature = Released(ship, RoomId.Cargo);
        ship.Burn(creature, Tuning.CreatureBurnSeconds * 0.65f);
        Assert.Equal(CreatureMood.Fleeing, creature.Mood);
        ship.Burn(creature, Tuning.CreatureBurnSeconds);
        Assert.Equal(CreatureMood.Dead, creature.Mood);
        Assert.Contains(ship.Step(Delta), happened => happened is CreatureDied);
        Run(ship, Tuning.CreatureCorpseSeconds + 1f);
        Assert.Empty(ship.Creatures);
    }

    [Fact]
    public void StunnedNearABreachIsSuckedOut()
    {
        var ship = Quiet();
        var creature = Released(ship, RoomId.Cargo);
        creature.Position = ship.Breaches[0].Position + ShipLayout.InwardNormal(ship.Breaches[0].Face) * 0.5f;
        ship.Step(Delta);
        Assert.Single(ship.Creatures);
        ship.Batter(creature, 6f);
        Assert.Contains(ship.Step(Delta), happened => happened is CreatureEjected);
        Assert.Empty(ship.Creatures);
    }

    [Fact]
    public void StaysBehindWhenTheShipLeavesItOnTheDock()
    {
        var ship = Quiet();
        ship.Doors[ShipLayout.DockDoor].Open = true;
        var creature = Released(ship, RoomId.Cargo);
        creature.Position = ShipLayout.Freighter.Room(RoomId.Dock).Center;
        Run(ship, 20f);
        creature.Position = ShipLayout.Freighter.Room(RoomId.Dock).Center;
        ship.Step(Delta);
        Assert.True(ship.Depart());
        Assert.Empty(ship.Creatures);
    }

    [Fact]
    public void FireHurtsIt()
    {
        var ship = Quiet();
        var creature = Released(ship, RoomId.Cargo);
        ship.Ignite(RoomId.Cargo, creature.Position with { Y = 0f });
        ship.Step(Delta);
        Assert.True(creature.Health < 1f);
    }

    [Fact]
    public void ArcLandsOnTheTarget()
    {
        var gravity = new Vector3(0f, -9.81f, 0f);
        var from = new Vector3(1f, 0.4f, 0f);
        var to = new Vector3(-2f, 1f, 3f);
        var position = from;
        var velocity = Ship.Arc(from, to, gravity, 8f);
        var closest = float.MaxValue;
        for (var i = 0; i < 2000; i++)
        {
            velocity += gravity * 0.001f;
            position += velocity * 0.001f;
            closest = MathF.Min(closest, Vector3.Distance(position, to));
        }
        Assert.True(closest < 0.05f);
    }

    [Fact]
    public void SnapshotCarriesTheCreature()
    {
        var host = Quiet();
        var guest = Quiet();
        var creature = Released(host, RoomId.Engine);
        creature.Turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1f);
        host.Burn(creature, 1f);
        Snapshot.Apply(guest, Snapshot.Write(host));
        var copy = Assert.Single(guest.Creatures);
        Assert.Equal((creature.Id, creature.Room, creature.Mood, creature.Health, creature.Position, creature.Turn),
            (copy.Id, copy.Room, copy.Mood, copy.Health, copy.Position, copy.Turn));
        Snapshot.Apply(guest, Snapshot.Write(host));
        Assert.Same(copy, guest.Creatures[0]);
        host.Restart(3);
        Assert.Empty(host.Creatures);
    }
}
