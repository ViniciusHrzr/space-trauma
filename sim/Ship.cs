using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace SpaceTrauma.Sim;

public sealed partial class Ship
{
    private readonly Random _random;
    private readonly List<Breach> _breaches = [];
    private readonly List<Meteor> _meteors = [];
    private readonly List<Crew> _crew = [];
    private readonly List<SimEvent> _events = [];
    private bool[] _pressureWarned = [];
    private bool[] _systemWorking = [];
    private int _nextBreachId;

    public Ship(int seed, ShipLayout? layout = null)
    {
        _random = new Random(seed);
        Assemble(layout ?? ShipLayout.Freighter);
        Voyage = new Voyage(_random.Next(), Layout);
        Emergencies = new EmergencyDirector(_random, 45f, 110f, 0.2f);
        Dread = new DreadDirector(seed);
        RegisterCrises();
    }

    public ShipLayout Layout { get; private set; }
    public Room[] Rooms { get; private set; }
    public Door[] Doors { get; private set; }
    public ShipSystem[] Systems { get; private set; }
    public EmergencyDirector Emergencies { get; }
    public DreadDirector Dread { get; }
    public IReadOnlyList<Breach> Breaches => _breaches;
    public IReadOnlyList<Meteor> Meteors => _meteors;
    public IReadOnlyList<Crew> Crew => _crew;
    public float AirReserve { get; internal set; } = Tuning.LifeSupportReserve;
    public bool Powered => !Tripped && Find(SystemKind.Reactor).Intact;

    public Room Room(RoomId id) => Rooms[Layout.IndexOf(id)];

    public ShipSystem Find(SystemKind kind) => Systems.First(system => system.Def.Kind == kind);

    public bool Working(ShipSystem system) =>
        system.Intact && (system.Def.Kind == SystemKind.Reactor || Powered);

    public bool Working(SystemKind kind) => Working(Find(kind));

    public void ToggleDoor(int id)
    {
        if (id >= 0 && id < Doors.Length && (id != ShipLayout.DockDoor || Voyage.Docked))
        {
            SetDoor(id, !Doors[id].Open);
        }
    }

    public void SetDoor(int id, bool open) => Doors[id].Open = open;

    public void TurnGravity(RoomId id) => SetGravity(id, After(Room(id).GravityMode));

    public void SetGravity(RoomId id, GravityMode mode) => Room(id).GravityMode = mode;

    public void TurnAllGravity(GravityMode mode)
    {
        foreach (var room in Rooms.Where(room => room.Def.Id != RoomId.Dock || Voyage.Docked))
        {
            room.GravityMode = mode;
        }
    }

    public static GravityMode After(GravityMode mode) =>
        (GravityMode)(((int)mode + 1) % Enum.GetValues<GravityMode>().Length);

    public Vector3 GravityIn(RoomId id)
    {
        if (id == RoomId.Dock)
        {
            return ShipLayout.Direction(Room(id).GravityMode) * Tuning.StandardGravity;
        }
        return Working(Generator(id))
            ? ShipLayout.Direction(Room(id).GravityMode) * Tuning.StandardGravity
            : Vector3.Zero;
    }

    public Vector3 WindAt(RoomId room, Vector3 point) => Atmosphere.WindAt(this, room, point);

    public Vector3 DragAt(RoomId room, Vector3 point, Vector3 velocity, float area, float calm = 0.5f)
    {
        var wind = WindAt(room, point);
        if (wind.Length() < calm)
        {
            return Vector3.Zero;
        }
        var relative = wind - velocity;
        return relative * (relative.Length() * 0.5f * Room(room).Density * area);
    }

    public Crew AddCrew(int id = 1)
    {
        if (FindCrew(id) is { } known)
        {
            return known;
        }
        var member = new Crew(id);
        _crew.Add(member);
        return member;
    }

    public Crew? FindCrew(int id) => _crew.Find(member => member.Id == id);

    public void RemoveCrew(int id) => _crew.RemoveAll(member => member.Id == id);

    public void Revive(Crew member, float seconds)
    {
        if (!member.Down)
        {
            return;
        }
        member.ReviveProgress += seconds / Tuning.ReviveSeconds;
        if (member.ReviveProgress < 1f)
        {
            return;
        }
        member.ReviveProgress = 0f;
        member.Health = 0.4f;
        member.Oxygenation = 0.7f;
        _events.Add(new CrewRevived(member.Id));
    }

    public void Refit(ShipLayout layout)
    {
        Assemble(layout);
        Voyage.Fit(layout);
        Voyage.Moor();
        _meteors.Clear();
        _breaches.Clear();
        _fires.Clear();
        _creatures.Clear();
        _events.Clear();
        EndCombat();
        Turret.Leave();
        ClearCrises();
        Tripped = false;
        ReactorHeat = 0f;
        AirReserve = Tuning.LifeSupportReserve;
        Dread.Restart();
        foreach (var member in _crew)
        {
            member.Room = null;
            member.Position = null;
        }
    }

    public void Restart(int seed)
    {
        var crew = _crew.Select(member => member.Id).ToArray();
        Snapshot.Apply(this, Snapshot.Write(new Ship(seed, Layout)));
        EndCombat();
        _events.Clear();
        Array.Fill(_pressureWarned, false);
        Array.Fill(_systemWorking, true);
        ClearCrises();
        Emergencies.Restart();
        Dread.Restart();
        foreach (var id in crew)
        {
            AddCrew(id);
        }
    }

    [MemberNotNull(nameof(Layout), nameof(Rooms), nameof(Doors), nameof(Systems), nameof(Cargo))]
    private void Assemble(ShipLayout layout)
    {
        Layout = layout;
        Rooms = layout.Rooms.Select(def => new Room(def)).ToArray();
        Doors = layout.Doors.Select(def => new Door(def)).ToArray();
        Systems = layout.Systems.Select(def => new ShipSystem(def)).ToArray();
        Cargo = layout.DockSpots.Select((spot, id) => new Cargo(id, spot)).ToArray();
        _pressureWarned = new bool[Rooms.Length];
        _systemWorking = Enumerable.Repeat(true, Systems.Length).ToArray();
        _jammed = new float[Doors.Length];
    }

    internal void ReplaceBreaches(IEnumerable<Breach> breaches)
    {
        _breaches.Clear();
        _breaches.AddRange(breaches);
    }

    public Meteor LaunchMeteor(RoomId? target = null)
    {
        var room = target is { } id ? Room(id).Def : Layout.Rooms[_random.Next(Layout.ShipRoomCount)];
        var face = room.ExteriorFaces[_random.Next(room.ExteriorFaces.Length)];
        var point = HullPoint(room, face);
        var meteor = new Meteor(room.Id, face, point, Between(0.5f, 6f), Between(2000f, 6000f))
        {
            Remaining = Between(5f, 9f)
        };
        _meteors.Add(meteor);
        _events.Add(new MeteorIncoming(room.Id, meteor.Remaining));
        return meteor;
    }

    public Breach OpenBreach(RoomId room, Face face, Vector3 position, float radius)
    {
        var breach = new Breach(_nextBreachId++, room, face, position, radius);
        _breaches.Add(breach);
        _events.Add(new HullBreached(breach));
        return breach;
    }

    public void Weld(Breach breach, float seconds)
    {
        if (breach.Sealed)
        {
            return;
        }
        breach.WeldProgress = MathF.Min(1f, breach.WeldProgress + seconds / Tuning.WeldSeconds);
        if (!breach.Sealed)
        {
            return;
        }
        _breaches.Remove(breach);
        var room = Room(breach.Room);
        room.HullIntegrity = MathF.Min(1f, room.HullIntegrity + 0.1f);
        _events.Add(new BreachSealed(breach));
    }

    public void Repair(ShipSystem system, float seconds) =>
        system.Integrity = MathF.Min(1f, system.Integrity + seconds / Tuning.RepairSeconds);

    public void Damage(ShipSystem system, float amount) =>
        system.Integrity = MathF.Max(0f, system.Integrity - amount);

    public void Harm(Crew member, float amount)
    {
        if (member.Down || Immortal)
        {
            return;
        }
        member.Health = MathF.Max(0f, member.Health - amount);
        if (member.Down)
        {
            _events.Add(new CrewDown(member.Id));
        }
    }

    public IReadOnlyList<SimEvent> Step(float delta)
    {
        StepVoyage(delta);
        StepCombat(delta);
        if (Voyage.Stage == Stage.Travel || Sandbox)
        {
            Emergencies.Step(delta);
        }
        StepMeteors(delta);
        StepCrises(delta);
        StepCreatures(delta);
        Atmosphere.Step(this, delta);
        StepCargo();
        StepHeat(delta);
        StepLifeSupport(delta);
        StepCrew(delta);
        if (Immortal)
        {
            HealCrew();
        }
        ReportSystems();
        ReportPressure();
        _events.AddRange(Dread.Step(this, delta).Select(cue => new DreadStirred(cue)));
        var happened = _events.ToArray();
        _events.Clear();
        return happened;
    }

    private void StepMeteors(float delta)
    {
        for (var i = _meteors.Count - 1; i >= 0; i--)
        {
            _meteors[i].Remaining -= delta;
            if (_meteors[i].Remaining <= 0f)
            {
                var meteor = _meteors[i];
                _meteors.RemoveAt(i);
                Strike(meteor);
            }
        }
    }

    private void Strike(Meteor meteor)
    {
        var room = Room(meteor.Room);
        var energy = meteor.EnergyMegajoules;
        var weakness = 1f + (1f - room.HullIntegrity) * 0.5f;
        var radius = Math.Clamp((0.25f + 0.05f * MathF.Cbrt(energy)) * weakness, 0.28f, 0.6f);
        var jolt = ShipLayout.InwardNormal(meteor.Face) *
                   (meteor.Mass * meteor.Speed / Tuning.ShipMass * Tuning.JoltGain);
        _events.Add(new MeteorImpact(meteor.Room, meteor.Target, jolt, energy));
        room.HullIntegrity = MathF.Max(0f, room.HullIntegrity - 0.12f - energy * 0.002f);
        OpenBreach(meteor.Room, meteor.Face, meteor.Target, radius);
        foreach (var system in Systems.Where(system => system.Def.Room == meteor.Room))
        {
            var distance = Vector3.Distance(system.Def.Position, meteor.Target);
            Damage(system, MathF.Max(0f, 1f - distance / 6f) * Between(0.4f, 1f));
        }
    }

    private void StepHeat(float delta)
    {
        var heating = Working(SystemKind.LifeSupport);
        var climatePower = _climateTarget == Tuning.StandardTemperature ? Tuning.HeaterPower : Tuning.FaultyClimatePower;
        foreach (var room in Rooms.Take(Layout.ShipRoomCount))
        {
            var open = _breaches.Any(breach => breach.Room == room.Def.Id);
            var capacity = MathF.Max(room.Moles * Tuning.HeatCapacityVolume, 1f);
            var fullness = MathF.Min(1f, room.Pressure / Tuning.StandardPressure);
            var conductance = Tuning.WallConductance * fullness;
            var share = 1f - MathF.Exp(-conductance * delta / capacity);
            var exchanged = (room.WallTemperature - room.Temperature) * share * capacity;
            room.Temperature += exchanged / capacity;
            var loss = Tuning.WallHeatLoss * (open ? Tuning.BreachHeatLossFactor : 1f);
            var heat = heating
                ? Math.Clamp((_climateTarget - room.WallTemperature) * 40_000f + loss, -climatePower, climatePower)
                : 0f;
            room.WallTemperature = MathF.Max(60f,
                room.WallTemperature + ((heat - loss) * delta - exchanged) / Tuning.WallHeatCapacity);
        }
    }

    private void StepLifeSupport(float delta)
    {
        if (!Working(SystemKind.LifeSupport) || AirReserve <= 0f)
        {
            return;
        }
        var needs = Rooms.Take(Layout.ShipRoomCount).Select(room =>
            MathF.Max(0f, (Tuning.StandardPressure - room.Pressure) * room.Def.Volume /
                          (Tuning.GasConstant * Tuning.StandardTemperature))).ToArray();
        var total = needs.Sum();
        if (total > 0.01f)
        {
            var supply = MathF.Min(MathF.Min(Tuning.LifeSupportRate * delta, total), AirReserve);
            AirReserve -= supply;
            for (var i = 0; i < needs.Length; i++)
            {
                var amount = supply * needs[i] / total;
                Rooms[i].Add(amount * Tuning.OxygenFraction, amount * (1f - Tuning.OxygenFraction),
                    Tuning.StandardTemperature, Tuning.HeatCapacityVolume);
            }
        }
        foreach (var room in Rooms)
        {
            var missing = MathF.Max(0f, room.Moles * Tuning.OxygenFraction - room.Oxygen);
            var scrubbed = MathF.Min(missing, 0.2f * delta);
            room.Oxygen += scrubbed;
            room.Inert -= scrubbed;
        }
    }

    private void StepCrew(float delta)
    {
        foreach (var member in _crew.Where(member => member.Down))
        {
            member.ReviveProgress = MathF.Max(0f, member.ReviveProgress - 0.3f * delta / Tuning.ReviveSeconds);
        }
        foreach (var member in _crew.Where(member => !member.Down))
        {
            var oxygenPressure = 0f;
            var pressure = 0f;
            var temperature = Tuning.StandardTemperature;
            if (member.Room is { } id)
            {
                var room = Room(id);
                var breathed = MathF.Min(room.Oxygen, Tuning.CrewOxygenUse * delta);
                room.Oxygen -= breathed;
                room.Inert += breathed;
                oxygenPressure = room.OxygenPressure;
                pressure = room.Pressure;
                temperature = pressure > Tuning.VacuumPressure ? room.Temperature : room.WallTemperature;
            }
            var lack = Math.Clamp(1f - oxygenPressure / Tuning.HypoxiaPressure, 0f, 1f);
            member.Oxygenation = Math.Clamp(member.Oxygenation + (lack > 0f ? -lack / 25f : 0.125f) * delta, 0f, 1f);
            var harm = member.Oxygenation <= 0f ? 0.05f : 0f;
            harm += pressure < Tuning.VacuumPressure ? 0.02f : 0f;
            harm += temperature < Tuning.ColdLimit ? Math.Clamp((Tuning.ColdLimit - temperature) / 2000f, 0f, 0.03f) : 0f;
            harm += temperature > Tuning.HotLimit ? Math.Clamp((temperature - Tuning.HotLimit) / 1000f, 0f, 0.1f) : 0f;
            member.Health = Math.Clamp(member.Health + (harm > 0f ? -harm : 0.01f) * delta, 0f, 1f);
            if (member.Down)
            {
                _events.Add(new CrewDown(member.Id));
            }
        }
    }

    private void ReportSystems()
    {
        for (var i = 0; i < Systems.Length; i++)
        {
            var intact = Systems[i].Intact;
            if (intact == _systemWorking[i])
            {
                continue;
            }
            _systemWorking[i] = intact;
            var def = Systems[i].Def;
            _events.Add(intact ? new SystemRestored(def.Kind, def.Room) : new SystemFailed(def.Kind, def.Room));
        }
    }

    private void ReportPressure()
    {
        for (var i = 0; i < Rooms.Length; i++)
        {
            var pressure = Rooms[i].Pressure;
            if (!_pressureWarned[i] && pressure < Tuning.StandardPressure * 0.6f)
            {
                _pressureWarned[i] = true;
                _events.Add(new PressureLow(Rooms[i].Def.Id));
            }
            else if (_pressureWarned[i] && pressure > Tuning.StandardPressure * 0.85f)
            {
                _pressureWarned[i] = false;
            }
        }
    }

    private bool Swallows(RoomId room, Vector3 point, float reach) =>
        Room(room).Pressure > 8_000f && _breaches.Any(breach =>
            breach.Room == room && breach.WeldProgress < 0.5f && Vector3.Distance(breach.Position, point) < breach.Radius + reach);

    private Vector3 HullPoint(RoomDef room, Face face) =>
        Layout.AwayFromGlass(room, face, ShipLayout.PointOnFace(room, face, Between(0.15f, 0.85f), Between(0.2f, 0.7f)));

    private float Between(float minimum, float maximum) => float.Lerp(minimum, maximum, _random.NextSingle());
}
