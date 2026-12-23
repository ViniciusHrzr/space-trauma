using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public enum RequestKind { Door, Gravity, Meteor, Power, Depart, Dock, Finish, ShipGravity, Creature, Hostile }

public partial class Link : Node
{
    public const int DefaultPort = 24565;
    public const int MaximumPlayers = 6;
    public const int Protocol = 11;
    private const int TicksPerUpdate = 3;
    private const float JoinSeconds = 8f;

    private readonly Dictionary<int, Avatar> _avatars = [];
    private Main _main = null!;
    private string _name = "";
    private int _tick;
    private float _joinTime;

    public bool Hosting { get; private set; } = true;
    public bool Online { get; private set; }
    public bool Settled { get; private set; } = true;
    public IReadOnlyDictionary<int, Avatar> Avatars => _avatars;

    public event Action<string>? Closed;

    public void Build(Main main) => _main = main;

    public override void _Ready()
    {
        Multiplayer.PeerDisconnected += OnPeerLeft;
        Multiplayer.ConnectedToServer += OnConnected;
        Multiplayer.ConnectionFailed += OnFailed;
        Multiplayer.ServerDisconnected += OnHostLeft;
    }

    public override void _ExitTree()
    {
        Multiplayer.PeerDisconnected -= OnPeerLeft;
        Multiplayer.ConnectedToServer -= OnConnected;
        Multiplayer.ConnectionFailed -= OnFailed;
        Multiplayer.ServerDisconnected -= OnHostLeft;
    }

    public Error Host(string name, int port)
    {
        var peer = new ENetMultiplayerPeer();
        var error = peer.CreateServer(port, MaximumPlayers + 1);
        if (error != Error.Ok)
        {
            return error;
        }
        Multiplayer.MultiplayerPeer = peer;
        _name = Clean(name);
        Hosting = true;
        Online = true;
        Settled = true;
        return Error.Ok;
    }

    public Error Join(string name, string address, int port)
    {
        var peer = new ENetMultiplayerPeer();
        var error = peer.CreateClient(address, port);
        if (error != Error.Ok)
        {
            return error;
        }
        Multiplayer.MultiplayerPeer = peer;
        _name = Clean(name);
        _joinTime = 0f;
        Hosting = false;
        Online = true;
        Settled = false;
        return Error.Ok;
    }

    public void Close(string reason)
    {
        if (!Online)
        {
            return;
        }
        Online = false;
        Settled = false;
        foreach (var avatar in _avatars.Values)
        {
            avatar.QueueFree();
        }
        _avatars.Clear();
        Multiplayer.MultiplayerPeer?.Close();
        Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
        Closed?.Invoke(reason);
    }

    public void Request(RequestKind kind, int id)
    {
        if (Hosting)
        {
            _main.Fulfil(kind, id);
        }
        else if (Settled)
        {
            RpcId(1, MethodName.Ask, (int)kind, id);
        }
    }

    public void Steer(float throttle, Vector3 stick)
    {
        if (Hosting)
        {
            _main.Ship.Steer(_main.Player.Peer, throttle, stick.ToSim());
        }
        else if (Settled)
        {
            RpcId(1, MethodName.Command, throttle, stick);
        }
    }

    public void Aim(Vector3 direction, bool firing)
    {
        if (Hosting)
        {
            _main.Ship.AimCannon(_main.Player.Peer, direction.ToSim(), firing);
        }
        else if (Settled)
        {
            RpcId(1, MethodName.Gun, direction, firing);
        }
    }

    public void Shoot(Vector3 from, Vector3 direction)
    {
        if (Hosting)
        {
            Resolve(_main.Player.Peer, from, direction);
        }
        else if (Settled)
        {
            RpcId(1, MethodName.Trigger, from, direction);
        }
    }

    private void Resolve(int peer, Vector3 from, Vector3 direction)
    {
        var (to, struck) = _main.Range.Resolve(from, direction, peer == _main.Player.Peer ? _main.Player : _avatars[peer]);
        _main.Range.Show(peer, to, struck);
        if (Online)
        {
            Rpc(MethodName.Traced, peer, to, struck);
        }
    }

    public void Announce(string line)
    {
        _main.Hear(line);
        if (Online && Hosting)
        {
            Rpc(MethodName.Hear, line);
        }
    }

    public void Shake(RoomId room, Vector3 jolt)
    {
        _main.Feel(room, jolt);
        if (Online && Hosting)
        {
            Rpc(MethodName.Feel, (int)room, jolt);
        }
    }

    public void Strike(int peer, Vector3 push)
    {
        if (peer == _main.Player.Peer)
        {
            _main.Struck(push);
        }
        else if (Online && Hosting && _avatars.ContainsKey(peer))
        {
            RpcId(peer, MethodName.Struck, push);
        }
    }

    public void Stir(DreadCue cue)
    {
        if (!cue.Personal || cue.CrewId == _main.Player.Peer)
        {
            _main.Dread.Begin(cue);
        }
        if (!Online || !Hosting)
        {
            return;
        }
        foreach (var peer in _avatars.Keys.Where(peer => !cue.Personal || cue.CrewId == peer))
        {
            RpcId(peer, MethodName.Stirred, (int)cue.Kind, cue.CrewId, (int)cue.Room, cue.Position.ToGodot(), cue.Seconds, cue.Seed);
        }
    }

    public static string[] Addresses() => IP.GetLocalAddresses()
        .Where(address => address.Contains('.') && !address.StartsWith("127.") && !address.StartsWith("169.254."))
        .Select(address => address.StartsWith("26.") ? $"{address}  (Radmin)" : address)
        .OrderByDescending(address => address.EndsWith(')'))
        .ToArray();

    public void RestartEveryone()
    {
        _main.Respawn();
        if (Online && Hosting)
        {
            Rpc(MethodName.Respawn);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Online)
        {
            return;
        }
        if (!Hosting && !Settled)
        {
            _joinTime += (float)delta;
            if (_joinTime > JoinSeconds)
            {
                Close("O anfitrião não respondeu.");
            }
            return;
        }
        if (++_tick % TicksPerUpdate != 0)
        {
            return;
        }
        var own = PlayerState.Of(_main.Player);
        if (!Hosting)
        {
            SendState(1, MethodName.Report, null, own);
            return;
        }
        if (_avatars.Count == 0)
        {
            return;
        }
        var ship = Snapshot.Write(_main.Ship);
        foreach (var target in _avatars.Keys)
        {
            RpcId(target, MethodName.Receive, ship);
            SendState(target, MethodName.Mirror, 1, own);
            foreach (var (peer, avatar) in _avatars)
            {
                if (peer != target)
                {
                    SendState(target, MethodName.Mirror, peer, avatar.State);
                }
            }
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Hello(int protocol, string name)
    {
        var sender = Multiplayer.GetRemoteSenderId();
        if (!Hosting || _avatars.ContainsKey(sender))
        {
            return;
        }
        if (protocol != Protocol)
        {
            RpcId(sender, MethodName.Refuse, "O anfitrião usa outra versão do jogo.");
            return;
        }
        if (_avatars.Count >= MaximumPlayers - 1)
        {
            RpcId(sender, MethodName.Refuse, $"A nave já está cheia, com {MaximumPlayers} pessoas.");
            return;
        }
        var title = Clean(name);
        RpcId(sender, MethodName.Meet, 1, _name);
        foreach (var (peer, avatar) in _avatars)
        {
            RpcId(sender, MethodName.Meet, peer, avatar.Title);
            RpcId(peer, MethodName.Meet, sender, title);
        }
        AddAvatar(sender, title);
        _main.Ship.AddCrew(sender);
        RpcId(sender, MethodName.Welcome, Snapshot.Write(_main.Ship));
        Announce($"{title} entrou em mim.");
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Welcome(byte[] ship)
    {
        _main.Player.Assign(Multiplayer.GetUniqueId());
        Settled = true;
        Receive(ship);
        _main.Joined();
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Refuse(string reason) => Close(reason);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Meet(int peer, string title) => AddAvatar(peer, title);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Part(int peer) => RemoveAvatar(peer);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    private void Receive(byte[] ship)
    {
        if (!Settled)
        {
            return;
        }
        Snapshot.Apply(_main.Ship, ship);
        _main.Fit();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered, TransferChannel = 1)]
    private void Report(Vector3 position, Quaternion turn, float pitch, int flags, int work, int workTarget, int carried, Vector3 hold)
    {
        if (Hosting)
        {
            Store(Multiplayer.GetRemoteSenderId(), PlayerState.Unpack(position, turn, pitch, flags, work, workTarget, carried, hold));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable, TransferChannel = 1)]
    private void Mirror(int peer, Vector3 position, Quaternion turn, float pitch, int flags, int work, int workTarget, int carried, Vector3 hold) =>
        Store(peer, PlayerState.Unpack(position, turn, pitch, flags, work, workTarget, carried, hold));

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Ask(int kind, int id)
    {
        if (Hosting && _avatars.ContainsKey(Multiplayer.GetRemoteSenderId()))
        {
            _main.Fulfil((RequestKind)kind, id);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered, TransferChannel = 2)]
    private void Command(float throttle, Vector3 stick)
    {
        if (Hosting)
        {
            _main.Ship.Steer(Multiplayer.GetRemoteSenderId(), throttle, stick.ToSim());
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered, TransferChannel = 2)]
    private void Gun(Vector3 direction, bool firing)
    {
        if (Hosting)
        {
            _main.Ship.AimCannon(Multiplayer.GetRemoteSenderId(), direction.ToSim(), firing);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Trigger(Vector3 from, Vector3 direction)
    {
        var sender = Multiplayer.GetRemoteSenderId();
        if (!Hosting || !_avatars.TryGetValue(sender, out var avatar) || !from.IsFinite() || !direction.IsFinite() || direction.LengthSquared() < 0.01f ||
            avatar.State.Position.DistanceTo(from) > 2.5f || _main.Ship.FindCrew(sender) is not { Down: false })
        {
            return;
        }
        var now = Time.GetTicksMsec();
        if (avatar.LastShot != 0 && now - avatar.LastShot < Tuning.RivetReload * 500f)
        {
            return;
        }
        avatar.LastShot = now;
        Resolve(sender, from, direction.Normalized());
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Traced(int peer, Vector3 to, bool struck) => _main.Range.Show(peer, to, struck);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Hear(string line) => _main.Hear(line);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Feel(int room, Vector3 jolt) => _main.Feel((RoomId)room, jolt);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Struck(Vector3 push) => _main.Struck(push);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Stirred(int kind, int crew, int room, Vector3 position, float seconds, int seed)
    {
        if (Settled && Enum.IsDefined((DreadKind)kind) && _main.Ship.Layout.Has((RoomId)room))
        {
            _main.Dread.Begin(new DreadCue((DreadKind)kind, crew, (RoomId)room, position.ToSim(), seconds, seed));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Respawn() => _main.Respawn();

    private void OnFailed() => Close("Não consegui conectar ao anfitrião.");

    private void OnHostLeft() => Close("O anfitrião encerrou a partida.");

    private void OnConnected() => RpcId(1, MethodName.Hello, Protocol, _name);

    private void OnPeerLeft(long id)
    {
        var peer = (int)id;
        if (!Hosting || !_avatars.TryGetValue(peer, out var avatar))
        {
            return;
        }
        var title = avatar.Title;
        RemoveAvatar(peer);
        _main.Ship.RemoveCrew(peer);
        foreach (var other in _avatars.Keys)
        {
            RpcId(other, MethodName.Part, peer);
        }
        Announce($"{title} saiu. Ainda sinto os passos.");
    }

    private void AddAvatar(int peer, string title)
    {
        if (_avatars.TryGetValue(peer, out var known))
        {
            known.Rename(title);
            return;
        }
        var avatar = new Avatar();
        avatar.Build(_main.Ship, peer, title, _main.SpawnPoint);
        _main.AddChild(avatar);
        _avatars[peer] = avatar;
        _main.Watch(avatar);
    }

    private void RemoveAvatar(int peer)
    {
        if (_avatars.Remove(peer, out var avatar))
        {
            avatar.QueueFree();
        }
    }

    private void Store(int peer, PlayerState state)
    {
        if (state.Sane && _avatars.TryGetValue(peer, out var avatar))
        {
            avatar.Receive(state);
        }
    }

    private void SendState(int target, StringName method, int? subject, PlayerState state)
    {
        if (subject is { } peer)
        {
            RpcId(target, method, peer, state.Position, state.Turn, state.Pitch, state.Flags, (int)state.Work, state.WorkTarget, state.Carried, state.Hold);
        }
        else
        {
            RpcId(target, method, state.Position, state.Turn, state.Pitch, state.Flags, (int)state.Work, state.WorkTarget, state.Carried, state.Hold);
        }
    }

    private static string Clean(string name)
    {
        var text = new string(name.Where(letter => !char.IsControl(letter)).Take(20).ToArray()).Trim();
        return text.Length == 0 ? "Tripulante" : text;
    }
}
