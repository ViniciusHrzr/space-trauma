using System.Numerics;

namespace SpaceTrauma.Sim;

public enum DreadKind { Whisper, Footsteps, Knock, Scrape, Groan, Silence, Flicker, Blackout }

public sealed record DreadCue(DreadKind Kind, int CrewId, RoomId Room, Vector3 Position, float Seconds, int Seed)
{
    public const int Everyone = 0;
    public bool Personal => CrewId != Everyone;
}

public sealed record DreadStirred(DreadCue Cue) : SimEvent;

public sealed class DreadDirector(int seed)
{
    private const float FirstSharedMinimum = 25f;
    private const float FirstSharedMaximum = 45f;
    private const float SharedMinimum = 28f;
    private const float SharedMaximum = 65f;
    private const float PersonalMinimum = 45f;
    private const float PersonalMaximum = 100f;
    private const float CalmSeconds = 6f;
    private const float SilenceGap = 240f;

    private static readonly DreadKind[] QuietKinds =
        [DreadKind.Knock, DreadKind.Scrape, DreadKind.Groan, DreadKind.Silence, DreadKind.Flicker, DreadKind.Blackout];

    private static readonly DreadKind[] DarkKinds =
        [DreadKind.Knock, DreadKind.Scrape, DreadKind.Groan, DreadKind.Silence];

    private readonly Random _random = new(seed ^ 0x5eed);
    private readonly Dictionary<int, float> _personal = [];
    private readonly Dictionary<int, DreadKind> _lastPersonal = [];
    private DreadKind? _lastShared;
    private DreadKind? _afterSilence;
    private float _afterSilenceIn;
    private float _shared = -1f;
    private float _calm;
    private float _sinceSilence;

    public bool Enabled { get; set; } = true;

    public void Restart()
    {
        _personal.Clear();
        _lastPersonal.Clear();
        _lastShared = null;
        _afterSilence = null;
        _shared = -1f;
        _calm = 0f;
        _sinceSilence = 0f;
    }

    public static float Tension(Ship ship, Crew member)
    {
        if (member.Down)
        {
            return 0f;
        }
        var alone = member.Room is { } room &&
                    ship.Crew.All(other => other == member || other.Down || other.Room != room);
        var tension = alone ? 0.35f : 0f;
        tension += ship.Powered ? 0f : 0.3f;
        tension += (1f - member.Health) * 0.3f;
        tension += (1f - member.Oxygenation) * 0.3f;
        return Math.Clamp(tension, 0f, 1f);
    }

    public DreadCue Make(Ship ship, DreadKind kind, int crewId = DreadCue.Everyone, RoomId? target = null)
    {
        var def = target is { } chosen
            ? ship.Layout.Room(chosen)
            : ship.Layout.Room(ship.FindCrew(crewId)?.Room ?? OccupiedRoom(ship));
        if (def.ExteriorFaces.Length == 0)
        {
            def = ship.Layout.Room(RoomId.Cargo);
        }
        var position = def.Center;
        if (kind is DreadKind.Knock or DreadKind.Scrape or DreadKind.Groan)
        {
            var face = def.ExteriorFaces[_random.Next(def.ExteriorFaces.Length)];
            position = ShipLayout.PointOnFace(def, face, Between(0.15f, 0.85f), Between(0.2f, 0.8f));
        }
        var seconds = kind switch
        {
            DreadKind.Whisper => 4f,
            DreadKind.Footsteps => Between(8f, 13f),
            DreadKind.Silence => Between(3f, 4.5f),
            DreadKind.Flicker => Between(2f, 4f),
            DreadKind.Blackout => Between(5f, 8f),
            _ => 4f
        };
        return new DreadCue(kind, crewId, def.Id, position, seconds, _random.Next());
    }

    internal IEnumerable<DreadCue> Step(Ship ship, float delta)
    {
        var cues = new List<DreadCue>();
        if (!Enabled || !ship.Crew.Any(Aboard))
        {
            return cues;
        }
        _sinceSilence += delta;
        var trouble = ship.Breaches.Count > 0 || ship.Fires.Count > 0 || ship.ReactorHeat > 0.35f || ship.Meteors.Count > 0 ||
                      ship.Creatures.Any(creature => creature.Alive);
        _calm = trouble ? 0f : _calm + delta;
        if (trouble)
        {
            _afterSilence = null;
        }
        if (_afterSilence is { } waiting)
        {
            _afterSilenceIn -= delta;
            if (_afterSilenceIn <= 0f)
            {
                _afterSilence = null;
                cues.Add(Make(ship, waiting));
            }
            return cues;
        }
        if (_calm < CalmSeconds)
        {
            return cues;
        }
        StepShared(ship, delta, cues);
        if (cues.Count == 0)
        {
            StepPersonal(ship, delta, cues);
        }
        return cues;
    }

    private void StepShared(Ship ship, float delta, List<DreadCue> cues)
    {
        if (_shared < 0f)
        {
            _shared = Between(FirstSharedMinimum, FirstSharedMaximum);
        }
        _shared -= delta;
        if (_shared > 0f)
        {
            return;
        }
        _shared = Between(SharedMinimum, SharedMaximum);
        var kind = Pick(ship.Powered ? QuietKinds : DarkKinds, _lastShared);
        _lastShared = kind;
        var cue = Make(ship, kind);
        cues.Add(cue);
        if (kind == DreadKind.Silence)
        {
            _sinceSilence = 0f;
        }
        if (kind == DreadKind.Silence && _random.NextSingle() < 0.6f)
        {
            _afterSilence = _random.NextSingle() < 0.6f ? DreadKind.Knock : DreadKind.Scrape;
            _afterSilenceIn = cue.Seconds * 0.7f;
        }
    }

    private void StepPersonal(Ship ship, float delta, List<DreadCue> cues)
    {
        foreach (var gone in _personal.Keys.Where(id => ship.FindCrew(id) is null).ToArray())
        {
            _personal.Remove(gone);
            _lastPersonal.Remove(gone);
        }
        foreach (var member in ship.Crew)
        {
            if (!Aboard(member) || member.Room is not { } id)
            {
                continue;
            }
            if (!_personal.TryGetValue(member.Id, out var left))
            {
                left = Between(PersonalMinimum, PersonalMaximum);
            }
            left -= delta * (1f + 1.5f * Tension(ship, member));
            if (left <= 0f)
            {
                left = Between(PersonalMinimum, PersonalMaximum);
                var walkable = ship.GravityIn(id) != Vector3.Zero &&
                               ship.Room(id).Pressure > Tuning.StandardPressure * 0.3f;
                var repeated = _lastPersonal.TryGetValue(member.Id, out var last) && last == DreadKind.Footsteps;
                var chance = repeated ? 0.25f : 0.65f;
                var kind = walkable && _random.NextSingle() < chance ? DreadKind.Footsteps : DreadKind.Whisper;
                _lastPersonal[member.Id] = kind;
                cues.Add(Make(ship, kind, member.Id));
            }
            _personal[member.Id] = left;
        }
    }

    private static bool Aboard(Crew member) => !member.Down && member.Room is { } room && room != RoomId.Dock;

    private RoomId OccupiedRoom(Ship ship)
    {
        var rooms = ship.Crew.Where(Aboard)
            .Select(member => member.Room!.Value).ToArray();
        return rooms.Length > 0 ? rooms[_random.Next(rooms.Length)] : RoomId.Cargo;
    }

    private DreadKind Pick(DreadKind[] kinds, DreadKind? last)
    {
        var options = kinds.Where(kind => kind != last && (kind != DreadKind.Silence || _sinceSilence > SilenceGap)).ToArray();
        return options[_random.Next(options.Length)];
    }

    private float Between(float minimum, float maximum) => float.Lerp(minimum, maximum, _random.NextSingle());
}
