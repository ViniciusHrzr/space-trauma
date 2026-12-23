using System.Numerics;

namespace SpaceTrauma.Sim;

public sealed class Fire(int id, RoomId room, Vector3 position)
{
    public int Id { get; } = id;
    public RoomId Room { get; } = room;
    public Vector3 Position { get; } = position;
    public float Intensity { get; internal set; } = 0.3f;
    internal float SpreadIn { get; set; } = Tuning.FireSpreadSeconds;
}

public sealed partial class Ship
{
    private readonly List<Fire> _fires = [];
    private float[] _jammed = [];
    private float _gravityFlip;
    private int _nextFireId;
    private bool _reactorWarned;
    private float _climateTarget = Tuning.StandardTemperature;

    public IReadOnlyList<Fire> Fires => _fires;
    public float ReactorHeat { get; internal set; }
    public bool Tripped { get; internal set; }

    public Fire Ignite(RoomId room, Vector3 position)
    {
        var fire = new Fire(_nextFireId++, room, position);
        _fires.Add(fire);
        _events.Add(new FireStarted(room));
        return fire;
    }

    public void Extinguish(Fire fire, float seconds) =>
        fire.Intensity -= seconds / Tuning.ExtinguishSeconds;

    public void TripPower()
    {
        if (Tripped || !Find(SystemKind.Reactor).Intact)
        {
            return;
        }
        Tripped = true;
        _events.Add(new PowerTripped());
    }

    public void ResetPower()
    {
        if (!Tripped || !Find(SystemKind.Reactor).Intact)
        {
            return;
        }
        Tripped = false;
        _events.Add(new PowerRestored());
    }

    public void UpsetReactor()
    {
        var reactor = Find(SystemKind.Reactor);
        if (reactor.Intact)
        {
            reactor.Integrity = MathF.Min(reactor.Integrity, 0.5f);
        }
    }

    public void UpsetGravity(RoomId room)
    {
        var generator = Generator(room);
        if (generator.Intact)
        {
            generator.Integrity = MathF.Min(generator.Integrity, 0.4f);
            FlipGravity(Room(room));
        }
    }

    public void JamDoor(int id)
    {
        _jammed[id] = Tuning.JamSeconds;
        Doors[id].Open = !Doors[id].Open;
        _events.Add(new DoorJammed(id));
    }

    public void UpsetClimate(bool cold)
    {
        var support = Find(SystemKind.LifeSupport);
        if (!support.Intact)
        {
            return;
        }
        support.Integrity = MathF.Min(support.Integrity, 0.5f);
        _climateTarget = cold ? Tuning.ColdFault : Tuning.HotFault;
        _events.Add(new ClimateUpset(cold));
    }

    internal void ReplaceFires(IEnumerable<Fire> fires)
    {
        _fires.Clear();
        _fires.AddRange(fires);
    }

    private ShipSystem Generator(RoomId room) =>
        Systems.First(system => system.Def.Kind == SystemKind.Gravity && system.Def.Room == room);

    private RoomId AnyRoom() => Layout.Rooms[_random.Next(Layout.ShipRoomCount)].Id;

    private void RegisterCrises()
    {
        Emergencies.Register(new EmergencyKind("Meteorito", 3f, () => LaunchMeteor()));
        Emergencies.Register(new EmergencyKind("Fogo", 2f, IgniteSomewhere));
        Emergencies.Register(new EmergencyKind("Reator", 1.5f, UpsetReactor));
        Emergencies.Register(new EmergencyKind("Energia", 1.5f, TripPower));
        Emergencies.Register(new EmergencyKind("Gravidade", 1.5f, () => UpsetGravity(AnyRoom())));
        Emergencies.Register(new EmergencyKind("Criatura", 1.5f, () => SummonCreature()));
        Emergencies.Register(new EmergencyKind("Nave inimiga", 1.5f, Raid));
        Emergencies.Register(new EmergencyKind("Antepara", 1f, () => JamDoor(_random.Next(ShipLayout.DockDoor))));
        Emergencies.Register(new EmergencyKind("Temperatura", 1f, () => UpsetClimate(_random.Next(2) == 0)));
    }

    private void ClearCrises()
    {
        Array.Clear(_jammed);
        _gravityFlip = 0f;
        _reactorWarned = false;
        _climateTarget = Tuning.StandardTemperature;
    }

    private void IgniteSomewhere()
    {
        var system = Systems[_random.Next(Systems.Length)].Def;
        Ignite(system.Room, FloorPoint(system.Room, system.Position, 1.4f));
    }

    private Vector3 FloorPoint(RoomId id, Vector3 near, float distance)
    {
        var room = Layout.Room(id);
        var angle = Between(0f, MathF.Tau);
        return new Vector3(
            Math.Clamp(near.X + MathF.Cos(angle) * distance, room.Min.X + 0.5f, room.Max.X - 0.5f),
            room.Min.Y,
            Math.Clamp(near.Z + MathF.Sin(angle) * distance, room.Min.Z + 0.5f, room.Max.Z - 0.5f));
    }

    private void StepCrises(float delta)
    {
        StepFires(delta);
        StepReactor(delta);
        StepGravityFaults(delta);
        StepJams(delta);
        if (Find(SystemKind.LifeSupport).Integrity > 0.95f)
        {
            _climateTarget = Tuning.StandardTemperature;
        }
    }

    private void StepFires(float delta)
    {
        foreach (var fire in _fires.ToArray())
        {
            var room = Room(fire.Room);
            var breath = Math.Clamp((room.OxygenPressure - Tuning.FireOxygenPressure) / 8_000f, -1f, 1f);
            fire.Intensity = MathF.Min(1f, fire.Intensity + (breath > 0f ? breath / 25f : breath / 4f) * delta);
            if (fire.Intensity <= 0f)
            {
                _fires.Remove(fire);
                if (_fires.All(other => other.Room != fire.Room))
                {
                    _events.Add(new FireOut(fire.Room));
                }
                continue;
            }
            var burned = MathF.Min(room.Oxygen, Tuning.FireOxygenUse * fire.Intensity * delta);
            room.Oxygen -= burned;
            room.Inert += burned;
            room.Temperature = MathF.Min(1200f, room.Temperature + Tuning.FirePower * fire.Intensity * delta /
                MathF.Max(room.Moles * Tuning.HeatCapacityVolume, 1000f));
            foreach (var system in Systems.Where(system => system.Def.Room == fire.Room &&
                                                           Vector3.Distance(system.Def.Position, fire.Position) < 2.5f))
            {
                Damage(system, 0.02f * fire.Intensity * delta);
            }
            foreach (var member in _crew)
            {
                if (member.Position is { } place && Vector3.Distance(place, fire.Position + Vector3.UnitY * 0.6f) < 1.2f)
                {
                    Harm(member, 0.12f * fire.Intensity * delta);
                }
            }
            Spread(fire, delta);
        }
    }

    private void Spread(Fire fire, float delta)
    {
        if (fire.Intensity < 0.8f)
        {
            return;
        }
        fire.SpreadIn -= delta;
        if (fire.SpreadIn > 0f)
        {
            return;
        }
        fire.SpreadIn = Tuning.FireSpreadSeconds;
        if (_fires.Count(other => other.Room == fire.Room) < 4)
        {
            _fires.Add(new Fire(_nextFireId++, fire.Room, FloorPoint(fire.Room, fire.Position, 1.8f)));
        }
    }

    private void StepReactor(float delta)
    {
        var reactor = Find(SystemKind.Reactor);
        var racing = reactor.Intact && reactor.Integrity < Tuning.ReactorStableIntegrity;
        ReactorHeat = Math.Clamp(ReactorHeat + delta / (racing ? Tuning.MeltdownSeconds : -30f), 0f, 1f);
        if (ReactorHeat > 0.35f && !_reactorWarned)
        {
            _reactorWarned = true;
            _events.Add(new ReactorHot());
        }
        else if (ReactorHeat < 0.05f)
        {
            _reactorWarned = false;
        }
        var room = Room(RoomId.Reactor);
        room.Temperature += ReactorHeat * 250_000f * delta / MathF.Max(room.Moles * Tuning.HeatCapacityVolume, 5000f);
        if (ReactorHeat < 1f)
        {
            return;
        }
        ReactorHeat = 0.6f;
        reactor.Integrity = 0f;
        _events.Add(new Meltdown());
        var def = room.Def;
        var side = def.ExteriorFaces[0];
        var along = (reactor.Def.Position.Z - def.Min.Z) / def.Size.Z;
        OpenBreach(RoomId.Reactor, side, ShipLayout.PointOnFace(def, side, along, 1.3f / def.Size.Y), 0.45f);
        Ignite(RoomId.Reactor, FloorPoint(RoomId.Reactor, reactor.Def.Position, 1.6f));
    }

    private void StepGravityFaults(float delta)
    {
        _gravityFlip -= delta;
        var flip = _gravityFlip <= 0f;
        if (flip)
        {
            _gravityFlip = Tuning.GravityFlipSeconds;
        }
        foreach (var room in Rooms.Take(Layout.ShipRoomCount))
        {
            var generator = Generator(room.Def.Id);
            var faulty = generator.Integrity < Tuning.GravityStableIntegrity;
            if (faulty && generator.Intact && flip && Powered)
            {
                FlipGravity(room);
            }
            if (!faulty && room.GravityFaulty)
            {
                room.GravityMode = GravityMode.Down;
                room.GravityFaulty = false;
            }
        }
    }

    private void FlipGravity(Room room)
    {
        if (!room.GravityFaulty)
        {
            _events.Add(new GravityUpset(room.Def.Id));
        }
        room.GravityFaulty = true;
        _gravityFlip = Tuning.GravityFlipSeconds;
        var count = Enum.GetValues<GravityMode>().Length;
        room.GravityMode = (GravityMode)(((int)room.GravityMode + 1 + _random.Next(count - 1)) % count);
    }

    private void StepJams(float delta)
    {
        for (var i = 0; i < _jammed.Length; i++)
        {
            if (_jammed[i] <= 0f)
            {
                continue;
            }
            var before = (int)(_jammed[i] / Tuning.JamFlipSeconds);
            _jammed[i] -= delta;
            if (before != (int)(MathF.Max(0f, _jammed[i]) / Tuning.JamFlipSeconds))
            {
                Doors[i].Open = !Doors[i].Open;
            }
        }
    }
}
