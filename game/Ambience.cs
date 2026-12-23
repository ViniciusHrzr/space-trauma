using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Ambience : Node3D
{
    private const float Quiet = -60f;
    private const float WallLoss = 9f;

    private static readonly Task<(byte[][] Loops, byte[][][] Shots)> Data = Task.Run(Render);

    private readonly List<AudioStreamPlayer3D> _machines = [];
    private readonly AudioStreamPlayer _hull = new();
    private readonly AudioStreamPlayer _vents = new();
    private readonly AudioStreamPlayer _hum = new();
    private Main _main = null!;
    private (AmbientLoop Loop, RoomId Room, Vector3 Place, float Level)[] _sources = [];
    private AudioStreamWav[][] _shots = [];
    private float _wait = 2f;

    public bool Started { get; private set; }
    public int Loops => _machines.Count(machine => machine.Playing) + new[] { _hull, _vents, _hum }.Count(bed => bed.Playing);
    public int Shots { get; private set; }

    public static Task Prepare() => Data;

    public void Build(Main main)
    {
        _main = main;
        Fit();
    }

    public void Fit()
    {
        var layout = _main.Ship.Layout;
        var quiet = layout.Has(RoomId.Quarters) ? RoomId.Quarters : RoomId.MedBay;
        _sources =
        [
            Source(AmbientLoop.Reactor, SystemKind.Reactor, 3f),
            Source(AmbientLoop.Engine, SystemKind.Engine, 3f),
            Source(AmbientLoop.Bellows, SystemKind.LifeSupport, 2f),
            Source(AmbientLoop.Electronics, SystemKind.Helm, 0f),
            (AmbientLoop.Pipes, quiet, Corner(layout.Room(quiet)), -3f),
            (AmbientLoop.Pipes, RoomId.Cargo, Corner(layout.Room(RoomId.Cargo)), -4f)
        ];
        for (var i = 0; i < _machines.Count; i++)
        {
            _machines[i].Position = _sources[i].Place;
        }
    }

    private (AmbientLoop, RoomId, Vector3, float) Source(AmbientLoop loop, SystemKind kind, float level)
    {
        var def = _main.Ship.Find(kind).Def;
        return (loop, def.Room, def.Position.ToGodot() + Vector3.Up * 1.2f, level);
    }

    private static Vector3 Corner(RoomDef room) => new(room.Max.X - 0.6f, room.Max.Y - 0.3f, room.Center.Z);

    public override void _Process(double delta)
    {
        if (!Started)
        {
            if (Data.IsCompletedSuccessfully)
            {
                Start();
            }
            return;
        }
        var step = (float)delta;
        var ship = _main.Ship;
        var here = _main.Player.Room;
        var docked = here == RoomId.Dock;
        var powered = ship.Powered || docked;
        Fade(_hull, powered ? -12f : -7f, step);
        Fade(_vents, docked || ship.Working(SystemKind.LifeSupport) ? -14f : Quiet, step);
        Fade(_hum, powered ? -20f : Quiet, step);
        for (var i = 0; i < _machines.Count; i++)
        {
            var (loop, room, _, level) = _sources[i];
            var target = Alive(loop) ? level - 4f - (room == here ? 0f : WallLoss) : Quiet;
            if (loop == AmbientLoop.Engine && target > Quiet)
            {
                target -= 6f * (1f - Mathf.Abs(ship.Voyage.Throttle));
            }
            _machines[i].VolumeDb = Mathf.MoveToward(_machines[i].VolumeDb, target, step * 30f);
        }
        _wait -= step;
        if (_wait <= 0f)
        {
            _wait = 2.5f + GD.Randf() * 5.5f;
            Scatter();
        }
    }

    private bool Alive(AmbientLoop loop) => loop switch
    {
        AmbientLoop.Reactor => _main.Ship.Powered,
        AmbientLoop.Engine => _main.Ship.Working(SystemKind.Engine),
        AmbientLoop.Bellows => _main.Ship.Working(SystemKind.LifeSupport),
        AmbientLoop.Electronics => _main.Ship.Powered,
        _ => true
    };

    private void Start()
    {
        Started = true;
        var loops = Data.Result.Loops.Select(data => Wave(data, true)).ToArray();
        _shots = Data.Result.Shots.Select(kind => kind.Select(data => Wave(data, false)).ToArray()).ToArray();
        foreach (var (bed, loop) in new[] { (_hull, AmbientLoop.Hull), (_vents, AmbientLoop.Vents), (_hum, AmbientLoop.Hum) })
        {
            bed.Stream = loops[(int)loop];
            bed.Bus = AudioSpace.ShipBus;
            bed.VolumeDb = -30f;
            AddChild(bed);
            bed.Play();
        }
        foreach (var (loop, _, place, _) in _sources)
        {
            var machine = new AudioStreamPlayer3D
            {
                Stream = loops[(int)loop],
                Bus = AudioSpace.ShipBus,
                Position = place,
                UnitSize = 4f,
                MaxDb = 3f,
                VolumeDb = -30f
            };
            AddChild(machine);
            machine.Play();
            _machines.Add(machine);
        }
    }

    private void Scatter()
    {
        if (_main.Player.Room is not { } room)
        {
            return;
        }
        var kind = (AmbientShot)(GD.Randi() % (uint)_shots.Length);
        var options = _shots[(int)kind];
        var def = _main.Ship.Layout.Room(room);
        var side = GD.Randf() < 0.5f ? def.Min.X : def.Max.X;
        var player = new AudioStreamPlayer3D
        {
            Stream = options[(int)(GD.Randi() % (uint)options.Length)],
            Bus = AudioSpace.ShipBus,
            Position = new Vector3(side, Mathf.Lerp(def.Min.Y, def.Max.Y, GD.Randf()), Mathf.Lerp(def.Min.Z - 3f, def.Max.Z + 3f, GD.Randf())),
            UnitSize = 4f,
            VolumeDb = -9f + GD.Randf() * 7f,
            PitchScale = 0.85f + GD.Randf() * 0.3f
        };
        AddChild(player);
        player.Finished += player.QueueFree;
        player.Play();
        Shots++;
    }

    private static void Fade(AudioStreamPlayer bed, float target, float step) =>
        bed.VolumeDb = Mathf.MoveToward(bed.VolumeDb, target, step * 30f);

    private static AudioStreamWav Wave(byte[] data, bool loop) => new()
    {
        Format = AudioStreamWav.FormatEnum.Format16Bits,
        MixRate = Synth.Rate,
        Data = data,
        LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled,
        LoopEnd = loop ? data.Length / 2 : 0
    };

    private static (byte[][], byte[][][]) Render() => (
        Enum.GetValues<AmbientLoop>().AsParallel().AsOrdered().Select(loop => Synth.Encode(AmbientSynth.Loop(loop))).ToArray(),
        Enum.GetValues<AmbientShot>().Select(kind =>
            Enumerable.Range(1, 4).Select(seed => Synth.Encode(AmbientSynth.Shot(kind, seed * 53))).ToArray()).ToArray());
}
