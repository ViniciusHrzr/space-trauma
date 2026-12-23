namespace SpaceTrauma.Sim;

public sealed partial class Ship
{
    public bool Sandbox { get; private set; }
    public bool Immortal { get; set; }

    public bool Troubled => _breaches.Count > 0 || _fires.Count > 0;

    public void StartSandbox()
    {
        Sandbox = true;
        Emergencies.Enabled = false;
        Dread.Enabled = false;
    }

    public Breach TearHull(RoomId id)
    {
        var room = ShipLayout.Room(id);
        var face = room.ExteriorFaces[_random.Next(room.ExteriorFaces.Length)];
        var point = ShipLayout.PointOnFace(room, face, Between(0.15f, 0.85f), Between(0.2f, 0.7f));
        return OpenBreach(id, face, ShipLayout.AwayFromGlass(room, face, point), Between(0.3f, 0.5f));
    }

    public void SealHull(RoomId id)
    {
        foreach (var breach in _breaches.Where(breach => breach.Room == id).ToArray())
        {
            Weld(breach, Tuning.WeldSeconds);
        }
        Room(id).HullIntegrity = 1f;
    }

    public Fire IgniteIn(RoomId id)
    {
        var center = ShipLayout.Room(id).Center;
        return Ignite(id, FloorPoint(id, center, Between(0.8f, 2.4f)));
    }

    public void Smother(RoomId id)
    {
        if (_fires.RemoveAll(fire => fire.Room == id) > 0)
        {
            _events.Add(new FireOut(id));
        }
    }

    public ShipSystem GravityGenerator(RoomId id) => Generator(id);

    public void Break(ShipSystem system) => system.Integrity = 0f;

    public void Mend(ShipSystem system) => system.Integrity = 1f;

    public void Destabilize(ShipSystem system)
    {
        Mend(system);
        switch (system.Def.Kind)
        {
            case SystemKind.Reactor:
                UpsetReactor();
                break;
            case SystemKind.Gravity:
                UpsetGravity(system.Def.Room);
                break;
        }
    }

    public void FailClimate(bool cold)
    {
        Mend(Find(SystemKind.LifeSupport));
        UpsetClimate(cold);
    }

    public void SetAir(RoomId id, float fraction)
    {
        var room = Room(id);
        var moles = Sim.Room.StandardMoles(room.Def.Volume) * fraction * Tuning.StandardTemperature / room.Temperature;
        room.Oxygen = moles * Tuning.OxygenFraction;
        room.Inert = moles * (1f - Tuning.OxygenFraction);
    }

    public void SetAirReserve(float fraction) => AirReserve = Tuning.LifeSupportReserve * fraction;

    public void SetTemperature(RoomId id, float kelvin)
    {
        var room = Room(id);
        var scale = room.Temperature / kelvin;
        room.Oxygen *= scale;
        room.Inert *= scale;
        room.Temperature = kelvin;
        room.WallTemperature = kelvin;
    }

    public void SetDoors(RoomId id, bool open)
    {
        foreach (var door in DoorsOf(id))
        {
            _jammed[door.Def.Id] = 0f;
            door.Open = open;
        }
    }

    public void JamDoors(RoomId id)
    {
        foreach (var door in DoorsOf(id))
        {
            JamDoor(door.Def.Id);
        }
    }

    public void KillCreatures()
    {
        foreach (var creature in _creatures.Where(creature => creature.Alive).ToArray())
        {
            if (creature.Inside)
            {
                Wound(creature, 1f);
            }
            else
            {
                Banish(creature);
            }
        }
    }

    public void BanishCreatures()
    {
        foreach (var creature in _creatures.ToArray())
        {
            Banish(creature);
        }
    }

    public bool Scare(DreadKind kind, RoomId room, int crewId)
    {
        if (Troubled)
        {
            return false;
        }
        var personal = kind is DreadKind.Whisper or DreadKind.Footsteps;
        var cue = Dread.Make(this, kind, personal ? crewId : DreadCue.Everyone, personal ? null : room);
        _events.Add(new DreadStirred(cue));
        return true;
    }

    public void ReturnToDock()
    {
        Voyage.Stage = Stage.Loading;
        Voyage.Position = default;
        Voyage.Velocity = default;
        Voyage.Heading = 0f;
        Voyage.Throttle = 0f;
        Voyage.Course = 0f;
        Voyage.Thrust = 0f;
        Voyage.LastRock = -1;
        Voyage.Warned = false;
        _meteors.Clear();
    }

    public void HealCrew()
    {
        foreach (var member in _crew)
        {
            member.Health = 1f;
            member.Oxygenation = 1f;
            member.ReviveProgress = 0f;
        }
    }

    public void MendEverything()
    {
        ClearCrises();
        _meteors.Clear();
        _creatures.Clear();
        _breaches.Clear();
        _fires.Clear();
        foreach (var system in Systems)
        {
            Mend(system);
        }
        Array.Fill(_systemWorking, true);
        Tripped = false;
        ReactorHeat = 0f;
        AirReserve = Tuning.LifeSupportReserve;
        foreach (var room in Rooms)
        {
            room.Refill();
            room.HullIntegrity = 1f;
            room.GravityMode = GravityMode.Down;
            room.GravityFaulty = false;
        }
        foreach (var door in Doors)
        {
            door.Open = !door.Def.IsHatch && (door.Def.Id != ShipLayout.DockDoor || Voyage.Docked);
        }
        HealCrew();
    }

    private IEnumerable<Door> DoorsOf(RoomId id) =>
        Doors.Where(door => door.Def.Id != ShipLayout.DockDoor && (door.Def.A == id || door.Def.B == id));

    private void Banish(Creature creature)
    {
        _creatures.Remove(creature);
        _events.Add(new CreatureEjected(creature.Room));
    }
}
