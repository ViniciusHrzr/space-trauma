using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class DreadNode : Node3D
{
    private const float LookLimit = 0.55f;
    private const float StalkNear = 1.3f;

    private readonly List<(float At, Action Play)> _pending = [];
    private readonly Dictionary<RoomId, (float Off, float On)> _dark = [];
    private Main _main = null!;
    private DreadCue? _stalk;
    private Vector3 _stalker;
    private Random _stalkRandom = new();
    private float _stalkEnd;
    private float _nextStep;
    private float _silenceEnd;
    private float _flickerEnd;
    private RoomId _flickerRoom;
    private float _flickerLevel = 1f;
    private float _flickerNext;
    private float _nextBeat;
    private float _clock;

    public int Heard { get; private set; }
    public DreadCue? LastCue { get; private set; }
    public bool Stalking => _stalk is not null;
    public bool Silenced => _clock < _silenceEnd;
    public int StepsPlayed { get; private set; }

    public void Build(Main main)
    {
        _main = main;
        AudioSpace.Setup();
        DreadSounds.Prepare();
        main.View.Dimmer = LightFactor;
    }

    public void Announce(DreadCue cue)
    {
        if (!cue.Personal || cue.CrewId == _main.Player.Peer)
        {
            Begin(cue);
        }
        if (!_main.Link.Online || !_main.Link.Hosting)
        {
            return;
        }
        foreach (var peer in _main.Link.Avatars.Keys)
        {
            if (!cue.Personal || cue.CrewId == peer)
            {
                RpcId(peer, MethodName.Stir, (int)cue.Kind, cue.CrewId, (int)cue.Room, cue.Position.ToGodot(), cue.Seconds, cue.Seed);
            }
        }
    }

    private void BreakSilence()
    {
        _silenceEnd = 0f;
        AudioSpace.Break();
    }

    public void Clear()
    {
        if (Silenced)
        {
            BreakSilence();
        }
        _pending.Clear();
        _dark.Clear();
        _stalk = null;
        _flickerEnd = 0f;
    }

    public float LightFactor(RoomId room)
    {
        if (Troubled())
        {
            return 1f;
        }
        var factor = _dark.TryGetValue(room, out var dark) && _clock >= dark.Off && _clock < dark.On ? 0.015f : 1f;
        return _clock < _flickerEnd && room == _flickerRoom ? factor * _flickerLevel : factor;
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        _clock += step;
        if (Troubled())
        {
            Clear();
        }
        var player = _main.Player;
        var air = player.Room is { } id ? _main.Ship.Room(id).Pressure / Tuning.StandardPressure : 1f;
        AudioSpace.Blend(air, Silenced, step);
        if (!_main.Running || !DreadSounds.Ready)
        {
            return;
        }
        foreach (var (_, play) in _pending.Where(item => item.At <= _clock).ToArray())
        {
            play();
        }
        _pending.RemoveAll(item => item.At <= _clock);
        Flicker();
        Stalk();
        Beat();
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Stir(int kind, int crew, int room, Vector3 position, float seconds, int seed)
    {
        if (_main.Link.Settled && Enum.IsDefined((DreadKind)kind) && Enum.IsDefined((RoomId)room))
        {
            Begin(new DreadCue((DreadKind)kind, crew, (RoomId)room, position.ToSim(), seconds, seed));
        }
    }

    private bool Troubled() => _main.Ship.Breaches.Count > 0 || _main.Ship.Fires.Count > 0;

    private void Begin(DreadCue cue)
    {
        Heard++;
        LastCue = cue;
        if (Silenced && !cue.Personal)
        {
            BreakSilence();
        }
        var random = new Random(cue.Seed);
        var place = cue.Position.ToGodot();
        switch (cue.Kind)
        {
            case DreadKind.Whisper:
                BeginWhisper(random);
                break;
            case DreadKind.Footsteps:
                BeginStalk(cue, random);
                break;
            case DreadKind.Knock:
                BeginKnock(place, random);
                break;
            case DreadKind.Scrape:
                After(0f, () => Crawl(place, cue.Room, cue.Seed));
                break;
            case DreadKind.Groan:
                After(0f, () => Play(DreadSound.Groan, cue.Seed, place, 3f, 12f));
                break;
            case DreadKind.Silence:
                _silenceEnd = _clock + cue.Seconds;
                break;
            case DreadKind.Flicker:
                _flickerRoom = cue.Room;
                _flickerEnd = _clock + cue.Seconds;
                _flickerNext = _clock;
                After(0f, () => Play(DreadSound.Relay, cue.Seed, LampOf(cue.Room), -4f, 5f));
                break;
            case DreadKind.Blackout:
                BeginBlackout(cue);
                break;
        }
    }

    private void BeginWhisper(Random random)
    {
        var side = random.Next(2) == 0 ? -1f : 1f;
        var seed = random.Next();
        After(0f, () =>
        {
            if (Ears() is { } ears)
            {
                Play(DreadSound.Whisper, seed, ears * new Vector3(side * 0.7f, 0f, 0.5f), -3f, 1.5f, AudioSpace.BodyBus);
            }
        });
    }

    private void BeginKnock(Vector3 place, Random random)
    {
        var count = 2 + random.Next(3);
        var gap = 0.42f + random.NextSingle() * 0.4f;
        var seed = random.Next();
        for (var i = 0; i < count; i++)
        {
            var level = 5f + i;
            var pitch = 0.97f + random.NextSingle() * 0.05f;
            After(i * gap, () => Play(DreadSound.Knock, seed, place, level, 14f, pitch: pitch));
        }
    }

    private void Crawl(Vector3 place, RoomId room, int seed)
    {
        var player = Play(DreadSound.Scrape, seed, place, 3f, 9f);
        var def = ShipLayout.Room(room);
        var end = place + Vector3.Back * (seed % 2 == 0 ? 3f : -3f);
        end.Z = Mathf.Clamp(end.Z, def.Min.Z, def.Max.Z);
        player.CreateTween().TweenProperty(player, "position", end, 3.4d);
    }

    private void BeginBlackout(DreadCue cue)
    {
        var center = LampOf(cue.Room);
        var rooms = _main.Ship.Rooms.Select(room => room.Def.Id).Where(id => id != RoomId.Dock).OrderByDescending(id => LampOf(id).DistanceTo(center)).ToArray();
        var on = _clock + cue.Seconds;
        for (var i = 0; i < rooms.Length; i++)
        {
            var room = rooms[i];
            var delay = i * 0.38f;
            _dark[room] = (_clock + delay, on);
            After(delay, () => Play(DreadSound.Relay, cue.Seed, LampOf(room), 2f, 8f, pitch: 0.7f));
        }
        After(cue.Seconds, () => Play(DreadSound.Relay, cue.Seed + 1, center, 4f, 9f));
    }

    private void BeginStalk(DreadCue cue, Random random)
    {
        if (Ears() is not { } ears || _main.Player.Room is not { } id)
        {
            return;
        }
        var up = _main.Player.GlobalBasis.Y;
        var back = ears.Basis.Z.Slide(up).Normalized();
        _stalker = Inside(id, Victim(ears) + back * (4f + random.NextSingle() * 1.5f));
        if (Seen(ears))
        {
            return;
        }
        _stalk = cue;
        _stalkRandom = random;
        _stalkEnd = _clock + cue.Seconds;
        _nextStep = _clock + 0.2f;
    }

    private void Stalk()
    {
        if (_stalk is null)
        {
            return;
        }
        var player = _main.Player;
        if (Ears() is not { } ears || player.Room is not { } id || player.Crew.Down || player.Floating || Seen(ears) || _clock > _stalkEnd)
        {
            _stalk = null;
            return;
        }
        if (_clock < _nextStep)
        {
            return;
        }
        var offset = Victim(ears) - _stalker;
        var distance = offset.Length();
        if (distance < StalkNear + 0.2f)
        {
            Play(DreadSound.Breath, _stalkRandom.Next(), ears * new Vector3(0.25f, -0.1f, 0.55f), 0f, 1.5f, AudioSpace.BodyBus);
            _stalk = null;
            return;
        }
        var hurried = distance > 4.5f;
        _stalker = Inside(id, _stalker + offset.Normalized() * Mathf.Min(distance - StalkNear, hurried ? 1.7f : 0.48f));
        var ground = _stalker - player.GlobalBasis.Y * 0.85f;
        Play(DreadSound.Step, _stalkRandom.Next(), ground, 2f, 5f, pitch: 0.9f + _stalkRandom.NextSingle() * 0.1f);
        StepsPlayed++;
        _nextStep = _clock + (hurried ? 0.34f : 0.62f + _stalkRandom.NextSingle() * 0.12f);
    }

    private void Beat()
    {
        var crew = _main.Player.Crew;
        var fear = Mathf.Max(1f - crew.Oxygenation, (1f - crew.Health) * 0.8f);
        fear = Mathf.Max(fear, Silenced ? 0.45f : 0f);
        fear = Mathf.Max(fear, _stalk is not null ? 0.3f : 0f);
        if (crew.Down || fear < 0.2f || _clock < _nextBeat)
        {
            return;
        }
        var player = new AudioStreamPlayer
        {
            Stream = DreadSounds.Pick(DreadSound.Heart, 0),
            Bus = AudioSpace.BodyBus,
            VolumeDb = Mathf.Lerp(-16f, -3f, fear)
        };
        AddChild(player);
        player.Finished += player.QueueFree;
        player.Play();
        _nextBeat = _clock + Mathf.Lerp(1.05f, 0.62f, fear);
    }

    private void Flicker()
    {
        if (_clock >= _flickerEnd || _clock < _flickerNext)
        {
            return;
        }
        _flickerLevel = GD.Randf() < 0.55f ? 0.03f + GD.Randf() * 0.2f : 0.8f + GD.Randf() * 0.5f;
        _flickerNext = _clock + 0.03f + GD.Randf() * GD.Randf() * 0.35f;
    }

    private void After(float seconds, Action play) => _pending.Add((_clock + seconds, play));

    private AudioStreamPlayer3D Play(DreadSound sound, int seed, Vector3 place, float volume, float size,
        string bus = AudioSpace.ShipBus, float pitch = 1f)
    {
        var player = new AudioStreamPlayer3D
        {
            Stream = DreadSounds.Pick(sound, seed),
            Position = place,
            VolumeDb = volume,
            MaxDb = 6f,
            UnitSize = size,
            PitchScale = pitch,
            Bus = bus
        };
        AddChild(player);
        player.Finished += player.QueueFree;
        player.Play();
        return player;
    }

    private Transform3D? Ears()
    {
        var camera = GetViewport().GetCamera3D();
        return camera is not null && _main.Player.IsAncestorOf(camera) ? camera.GlobalTransform : null;
    }

    private Vector3 Victim(Transform3D ears)
    {
        var place = _main.Player.GlobalPosition;
        return place + (ears.Origin - place).Slide(_main.Player.GlobalBasis.Y);
    }

    private bool Seen(Transform3D ears) =>
        (-ears.Basis.Z).Dot((_stalker - ears.Origin).Normalized()) > LookLimit;

    private static Vector3 Inside(RoomId room, Vector3 place)
    {
        var def = ShipLayout.Room(room);
        var margin = Vector3.One * 0.4f;
        return place.Clamp(def.Min.ToGodot() + margin, def.Max.ToGodot() - margin);
    }

    private static Vector3 LampOf(RoomId room)
    {
        var def = ShipLayout.Room(room);
        return new Vector3(def.Center.X, def.Max.Y - 0.45f, def.Center.Z);
    }
}
