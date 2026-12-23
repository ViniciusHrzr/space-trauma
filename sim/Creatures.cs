using System.Numerics;

namespace SpaceTrauma.Sim;

public enum CreatureMood { Outside, Emerging, Stalking, Crouching, Leaping, Recoiling, Pounding, Gnawing, Stunned, Fleeing, Dead }

public sealed class Creature(int id, RoomId room, Face entryFace, Vector3 position)
{
    public int Id { get; } = id;
    public RoomId Room { get; internal set; } = room;
    public Face EntryFace { get; internal set; } = entryFace;
    public Vector3 Entry { get; internal set; } = position;
    public Vector3 Position { get; set; } = position;
    public Quaternion Turn { get; set; } = Quaternion.Identity;
    public Vector3 Velocity { get; set; }
    public bool Grounded { get; set; }
    public CreatureMood Mood { get; internal set; } = CreatureMood.Outside;
    public float Timer { get; internal set; }
    public float Health { get; internal set; } = 1f;
    public Vector3 Goal { get; internal set; } = position;
    public Vector3 Launch { get; internal set; }
    public int Leaps { get; internal set; }
    public int Bites { get; internal set; }
    public bool Passing => Passage is not null;
    public bool Alive => Mood != CreatureMood.Dead;
    public bool Loose => Mood is CreatureMood.Stunned or CreatureMood.Dead;
    public bool Inside => Mood is not (CreatureMood.Outside or CreatureMood.Emerging);
    public float Pace => Mood switch
    {
        CreatureMood.Fleeing => 5f,
        CreatureMood.Recoiling => 2.2f,
        CreatureMood.Pounding or CreatureMood.Gnawing => 2.6f,
        CreatureMood.Stalking => 3.9f,
        _ => 0f
    };

    internal (DoorDef Door, float Direction)? Passage { get; set; }
    internal float Cooldown { get; set; }
    internal float Pain { get; set; }
    internal bool Fled { get; set; }
    internal int Prey { get; set; }
}

public sealed partial class Ship
{
    private readonly List<Creature> _creatures = [];
    private int _nextCreatureId;

    public IReadOnlyList<Creature> Creatures => _creatures;

    public Creature? SummonCreature(RoomId? target = null)
    {
        if (_creatures.Any(creature => creature.Alive))
        {
            return null;
        }
        var room = target ?? AnyRoom();
        var (face, point) = ChooseEntry(room);
        var creature = new Creature(_nextCreatureId++, room, face, point) { Timer = Tuning.CreatureApproachSeconds };
        _creatures.Clear();
        _creatures.Add(creature);
        _events.Add(new CreatureNear(room));
        return creature;
    }

    public void Burn(Creature creature, float seconds) => Wound(creature, seconds / Tuning.CreatureBurnSeconds);

    public void Shoot(Creature creature) => Wound(creature, Tuning.RivetDamage);

    public void Batter(Creature creature, float speed)
    {
        if (!creature.Inside || !creature.Alive)
        {
            return;
        }
        Wound(creature, Math.Clamp((speed - 2f) * 0.05f, 0.05f, 0.3f));
        Stun(creature, 1.4f);
    }

    public void Stun(Creature creature, float seconds)
    {
        if (!creature.Inside || !creature.Alive)
        {
            return;
        }
        creature.Passage = null;
        Enter(creature, CreatureMood.Stunned, seconds);
    }

    public static Vector3 Arc(Vector3 from, Vector3 to, Vector3 gravity, float speed)
    {
        var time = MathF.Max(0.3f, Vector3.Distance(from, to) / speed);
        return (to - from) / time - gravity * (time * 0.5f);
    }

    private void AbandonCreatures()
    {
        foreach (var creature in _creatures.Where(creature => creature.Room == RoomId.Dock).ToArray())
        {
            _creatures.Remove(creature);
            _events.Add(new CreatureEjected(creature.Room));
        }
    }

    internal void ReplaceCreatures(IEnumerable<Creature> creatures)
    {
        _creatures.Clear();
        _creatures.AddRange(creatures);
    }

    private (Face, Vector3) ChooseEntry(RoomId id)
    {
        var room = Layout.Room(id);
        var walls = room.ExteriorFaces.Where(face => face is not (Face.Up or Face.Down)).ToArray();
        var sides = walls.Where(face => face is Face.Left or Face.Right).ToArray();
        var faces = sides.Length > 0 ? sides : walls.Length > 0 ? walls : [Face.Up];
        var best = (faces[0], ShipLayout.PointOnFace(room, faces[0], 0.5f, 0.3f));
        var clearance = -1f;
        for (var i = 0; i < 12; i++)
        {
            var face = faces[_random.Next(faces.Length)];
            var point = Layout.AwayFromGlass(room, face, ShipLayout.PointOnFace(room, face, Between(0.12f, 0.88f), Between(0.22f, 0.4f)));
            var nearest = Systems.Where(system => system.Def.Room == id)
                .Min(system => Vector3.Distance(system.Def.Position, point));
            if (nearest > clearance)
            {
                clearance = nearest;
                best = (face, point);
            }
        }
        return best;
    }

    private void StepCreatures(float delta)
    {
        foreach (var creature in _creatures.ToArray())
        {
            creature.Timer -= delta;
            creature.Cooldown -= delta;
            creature.Pain = MathF.Max(0f, creature.Pain - 0.05f * delta);
            if (creature.Inside)
            {
                creature.Room = Layout.RoomAt(creature.Position)?.Id ?? creature.Room;
                if (Swallowed(creature))
                {
                    _creatures.Remove(creature);
                    _events.Add(new CreatureEjected(creature.Room));
                    continue;
                }
            }
            if (creature.Inside && creature.Alive)
            {
                Scorch(creature, delta);
            }
            Behave(creature, delta);
        }
    }

    private void Behave(Creature creature, float delta)
    {
        switch (creature.Mood)
        {
            case CreatureMood.Outside:
                if (creature.Timer <= 0f)
                {
                    BreakIn(creature);
                }
                break;
            case CreatureMood.Emerging:
                Emerge(creature);
                break;
            case CreatureMood.Stalking:
                Stalk(creature);
                break;
            case CreatureMood.Crouching:
                Crouch(creature);
                break;
            case CreatureMood.Leaping:
                Fly(creature);
                break;
            case CreatureMood.Pounding:
            case CreatureMood.Gnawing:
                Vent(creature, delta);
                break;
            case CreatureMood.Fleeing:
                Flee(creature);
                break;
            case CreatureMood.Recoiling:
            case CreatureMood.Stunned:
                if (creature.Timer <= 0f)
                {
                    Enter(creature, CreatureMood.Stalking, 0f);
                }
                break;
            case CreatureMood.Dead:
                if (creature.Timer <= 0f)
                {
                    _creatures.Remove(creature);
                }
                break;
        }
    }

    private void BreakIn(Creature creature)
    {
        var hole = _breaches.Where(breach => breach.WeldProgress < 0.5f)
            .OrderBy(breach => Vector3.Distance(breach.Position, creature.Entry))
            .FirstOrDefault() ?? OpenBreach(creature.Room, creature.EntryFace, creature.Entry, Tuning.CreatureHoleRadius);
        creature.Room = hole.Room;
        creature.EntryFace = hole.Face;
        creature.Entry = hole.Position;
        Enter(creature, CreatureMood.Emerging, Tuning.CreatureEmergeSeconds);
        Emerge(creature);
        _events.Add(new CreatureEntered(hole.Room));
    }

    private void Emerge(Creature creature)
    {
        var progress = Math.Clamp(1f - creature.Timer / Tuning.CreatureEmergeSeconds, 0f, 1f);
        var normal = ShipLayout.InwardNormal(creature.EntryFace);
        creature.Position = creature.Entry + normal * float.Lerp(-0.7f, 0.75f, progress * progress);
        creature.Goal = creature.Entry + normal * 3f;
        if (creature.Timer <= 0f)
        {
            creature.Cooldown = 1f;
            Enter(creature, CreatureMood.Stalking, 0f);
        }
    }

    private void Stalk(Creature creature)
    {
        if (ContinuePassage(creature))
        {
            return;
        }
        if (NearestPrey(creature) is { } prey)
        {
            creature.Prey = prey.Id;
            var place = prey.Position!.Value;
            if (prey.Room == creature.Room && creature.Grounded && creature.Cooldown <= 0f &&
                Vector3.Distance(place, creature.Position) < Tuning.CreatureLeapRange)
            {
                creature.Goal = place;
                Enter(creature, CreatureMood.Crouching, Tuning.CreatureCrouchSeconds);
                return;
            }
            Travel(creature, prey.Room!.Value, place);
            return;
        }
        if (BlockedDoor(creature) is { } door)
        {
            creature.Goal = DoorFront(creature, door);
            Enter(creature, CreatureMood.Pounding, Tuning.CreaturePoundSeconds);
            _events.Add(new CreaturePounds(door.Id));
            return;
        }
        Gnaw(creature);
    }

    private void Crouch(Creature creature)
    {
        var prey = FindCrew(creature.Prey);
        if (prey is not { Down: false, Position: { } place } || prey.Room != creature.Room)
        {
            Enter(creature, CreatureMood.Stalking, 0f);
            return;
        }
        creature.Goal = place;
        if (creature.Timer > 0f)
        {
            return;
        }
        creature.Launch = Arc(creature.Position, place, GravityIn(creature.Room), Tuning.CreatureLeapSpeed);
        creature.Leaps++;
        creature.Grounded = false;
        Enter(creature, CreatureMood.Leaping, Tuning.CreatureLeapSeconds);
    }

    private void Fly(Creature creature)
    {
        foreach (var member in _crew.Where(member => !member.Down && member.Position is not null))
        {
            var offset = member.Position!.Value - creature.Position;
            if (offset.Length() > Tuning.CreatureBiteReach)
            {
                continue;
            }
            var push = Aim(creature.Launch + offset, Vector3.UnitY) * Tuning.CreatureBitePush -
                       Aim(GravityIn(creature.Room), Vector3.Zero) * 1.5f;
            Harm(member, Tuning.CreatureBiteDamage);
            creature.Bites++;
            _events.Add(new CreatureBit(member.Id, push));
            Withdraw(creature, member.Position.Value, 1.1f);
            return;
        }
        if (creature.Timer <= 0f || (creature.Grounded && creature.Timer < Tuning.CreatureLeapSeconds - 0.3f))
        {
            Withdraw(creature, creature.Position, 0.7f);
        }
    }

    private void Withdraw(Creature creature, Vector3 from, float seconds)
    {
        var away = Aim(creature.Position - from, Vector3.Zero);
        creature.Goal = creature.Position + away * 3f;
        creature.Cooldown = Between(1.4f, 2.6f);
        Enter(creature, CreatureMood.Recoiling, seconds);
    }

    private void Vent(Creature creature, float delta)
    {
        if (ContinuePassage(creature))
        {
            return;
        }
        if (NearestPrey(creature) is not null)
        {
            Enter(creature, CreatureMood.Stalking, 0f);
            return;
        }
        if (creature.Mood == CreatureMood.Pounding)
        {
            if (creature.Timer <= 0f)
            {
                Gnaw(creature);
            }
            return;
        }
        if (Vector3.Distance(creature.Position, creature.Goal) < 1.4f)
        {
            if (NearestSystem(creature) is { } system)
            {
                Damage(system, Tuning.CreatureGnawRate * delta);
            }
        }
        if (creature.Timer <= 0f)
        {
            Enter(creature, CreatureMood.Stalking, 0f);
        }
    }

    private void Gnaw(Creature creature)
    {
        var room = Layout.Room(creature.Room);
        var system = NearestSystem(creature)?.Def.Position ?? room.Center with { Y = room.Min.Y };
        var toward = Aim((room.Center - system) with { Y = 0f }, Vector3.UnitX);
        creature.Goal = system + toward * 1.8f + Vector3.UnitY * 0.45f;
        Enter(creature, CreatureMood.Gnawing, Tuning.CreatureGnawSeconds);
    }

    private void Flee(Creature creature)
    {
        if (ContinuePassage(creature))
        {
            return;
        }
        if (creature.Timer <= 0f)
        {
            Enter(creature, CreatureMood.Stalking, 0f);
            return;
        }
        var steps = Distances(creature.Room, false);
        var threats = _crew.Where(member => !member.Down && member.Room is not null)
            .Select(member => Distances(member.Room!.Value, true)).ToArray();
        var refuge = Rooms.Take(Layout.ShipRoomCount).Select(room => room.Def.Id)
            .Where(id => steps[(int)id] >= 0)
            .OrderByDescending(id => threats.Length == 0 ? 0 : threats.Min(map => map[(int)id]))
            .ThenBy(id => steps[(int)id])
            .FirstOrDefault(creature.Room);
        var place = Layout.Room(refuge);
        Travel(creature, refuge, place.Center with { Y = place.Min.Y + 0.45f });
    }

    private void Wound(Creature creature, float amount)
    {
        if (!creature.Inside || !creature.Alive)
        {
            return;
        }
        creature.Health = MathF.Max(0f, creature.Health - amount);
        creature.Pain += amount;
        if (creature.Health <= 0f)
        {
            creature.Passage = null;
            Enter(creature, CreatureMood.Dead, Tuning.CreatureCorpseSeconds);
            _events.Add(new CreatureDied(creature.Room));
        }
        else if (creature.Health < 0.4f && !creature.Fled)
        {
            creature.Fled = true;
            creature.Pain = 0f;
            Enter(creature, CreatureMood.Fleeing, Tuning.CreatureFleeSeconds);
        }
        else if (creature.Pain > 0.28f)
        {
            creature.Pain = 0f;
            Stun(creature, 0.9f);
        }
    }

    private void Scorch(Creature creature, float delta)
    {
        foreach (var fire in _fires)
        {
            if (Vector3.Distance(fire.Position + Vector3.UnitY * 0.5f, creature.Position) < 1.2f)
            {
                Wound(creature, 0.1f * fire.Intensity * delta);
            }
        }
    }

    private bool Swallowed(Creature creature) =>
        creature.Loose && _breaches.Any(breach =>
            breach.Room == creature.Room && breach.WeldProgress < 0.5f && Room(breach.Room).Pressure > 8_000f &&
            Vector3.Distance(breach.Position, creature.Position) < breach.Radius + 0.45f);

    private Crew? NearestPrey(Creature creature)
    {
        var steps = Distances(creature.Room, false);
        return _crew.Where(member => !member.Down && member is { Room: not null, Position: not null } &&
                                     steps[(int)member.Room.Value] >= 0)
            .OrderBy(member => steps[(int)member.Room!.Value])
            .ThenBy(member => Vector3.Distance(member.Position!.Value, creature.Position))
            .FirstOrDefault();
    }

    private DoorDef? BlockedDoor(Creature creature)
    {
        var prey = _crew.Where(member => !member.Down && member.Room is not null)
            .OrderBy(member => Distances(creature.Room, true)[(int)member.Room!.Value])
            .FirstOrDefault();
        return prey is null ? null
            : Doors.Where(door => !door.Open && !door.Def.IsHatch && Touches(door.Def, creature.Room))
                .Select(door => door.Def)
                .OrderBy(door => Distances(Beyond(door, creature.Room), true)[(int)prey.Room!.Value])
                .FirstOrDefault();
    }

    private ShipSystem? NearestSystem(Creature creature) =>
        Systems.Where(system => system.Def.Room == creature.Room)
            .OrderBy(system => Vector3.Distance(system.Def.Position, creature.Position))
            .FirstOrDefault();

    private void Travel(Creature creature, RoomId destination, Vector3 point)
    {
        if (destination == creature.Room)
        {
            creature.Goal = point;
            return;
        }
        var steps = Distances(destination, false);
        var here = steps[(int)creature.Room];
        var next = Doors.FirstOrDefault(door => door.Open && Touches(door.Def, creature.Room) &&
                                                steps[(int)Beyond(door.Def, creature.Room)] == here - 1);
        if (next is null)
        {
            creature.Goal = creature.Position;
            return;
        }
        var def = next.Def;
        var offset = creature.Position - def.Center;
        var along = Vector3.Dot(offset, def.Axis);
        var aligned = MathF.Abs(Vector3.Dot(offset, def.Across)) < 0.4f && (def.IsHatch
            ? MathF.Abs(offset.Z) < 0.4f
            : MathF.Abs(along) < 1.1f && MathF.Abs(offset.Y) < def.Size.Y * 0.5f);
        if (!aligned)
        {
            creature.Goal = def.IsHatch ? def.Center with { Y = creature.Position.Y } : DoorFront(creature, def);
            return;
        }
        creature.Passage = (def, -MathF.Sign(along));
        ContinuePassage(creature);
    }

    private bool ContinuePassage(Creature creature)
    {
        if (creature.Passage is not { } passage)
        {
            return false;
        }
        var (door, direction) = passage;
        var offset = creature.Position - door.Center;
        var axis = door.Axis;
        var along = Vector3.Dot(offset, axis) * direction;
        var climbing = door.IsHatch && direction > 0f;
        var aside = Vector3.UnitX * (-MathF.Sign(door.Center.X) * 1.25f);
        var cleared = along >= (door.IsHatch ? 0.55f : 0.75f);
        if (!Doors[door.Id].Open && along < 0f || cleared && (!climbing || MathF.Abs(offset.X) > 1.05f))
        {
            creature.Passage = null;
            return false;
        }
        var height = Math.Clamp(offset.Y, -door.Size.Y * 0.5f + 0.45f, door.Size.Y * 0.5f - 0.45f);
        creature.Goal = door.Center + axis * (direction * 0.9f) +
                        (door.IsHatch ? cleared ? aside : Vector3.Zero : Vector3.UnitY * height);
        return true;
    }

    private int[] Distances(RoomId from, bool throughClosed)
    {
        var steps = Enumerable.Repeat(-1, Enum.GetValues<RoomId>().Length).ToArray();
        var queue = new Queue<RoomId>([from]);
        steps[(int)from] = 0;
        while (queue.TryDequeue(out var room))
        {
            foreach (var door in Doors.Where(door => (door.Open || throughClosed) && Touches(door.Def, room)))
            {
                var next = Beyond(door.Def, room);
                if (steps[(int)next] < 0)
                {
                    steps[(int)next] = steps[(int)room] + 1;
                    queue.Enqueue(next);
                }
            }
        }
        return steps;
    }

    private Vector3 DoorFront(Creature creature, DoorDef door)
    {
        var side = MathF.Sign(Vector3.Dot(Layout.Room(creature.Room).Center - door.Center, door.Axis));
        var low = door.Center.Y - door.Size.Y * 0.5f + 0.45f;
        var high = door.Center.Y + door.Size.Y * 0.5f - 0.45f;
        return (door.Center + door.Axis * (side * 0.85f)) with { Y = Math.Clamp(creature.Position.Y, low, high) };
    }

    private static bool Touches(DoorDef door, RoomId room) => door.A == room || door.B == room;

    private static RoomId Beyond(DoorDef door, RoomId room) => door.A == room ? door.B : door.A;

    private static Vector3 Aim(Vector3 value, Vector3 fallback) =>
        value.LengthSquared() < 0.0001f ? fallback : Vector3.Normalize(value);

    private static void Enter(Creature creature, CreatureMood mood, float seconds)
    {
        creature.Mood = mood;
        creature.Timer = seconds;
    }
}
