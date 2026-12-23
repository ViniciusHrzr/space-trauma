using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public enum WorkKind { None, Weld, Repair, Revive, Extinguish, Burn }

public readonly record struct PlayerState(
    Vector3 Position,
    Quaternion Turn,
    float Pitch,
    bool Lantern,
    Stance Stance,
    WorkKind Work,
    int WorkTarget,
    int Carried,
    Vector3 Hold,
    bool Armed = false)
{
    public static PlayerState Of(Player player) => new(
        player.GlobalPosition,
        player.GlobalBasis.GetRotationQuaternion(),
        player.Pitch,
        player.LanternOn,
        player.Stance,
        player.Work,
        player.WorkTarget,
        player.CarriedCrate,
        player.HoldPoint,
        player.Armed);

    public int Flags => (Lantern ? 1 : 0) | (Armed ? 2 : 0) | (int)Stance << 2;

    public static PlayerState Unpack(Vector3 position, Quaternion turn, float pitch, int flags, int work, int workTarget, int carried, Vector3 hold) =>
        new(position, turn, pitch, (flags & 1) != 0, (Stance)(flags >> 2), (WorkKind)work, workTarget, carried, hold, (flags & 2) != 0);

    public bool Sane => Position.IsFinite() && Turn.IsFinite() && Turn.IsNormalized() && Hold.IsFinite() &&
                        float.IsFinite(Pitch) && Enum.IsDefined(Work) && Enum.IsDefined(Stance);
}

public partial class Avatar : AnimatableBody3D
{
    private readonly Figure _figure = new();
    private readonly SpotLight3D _lantern = new();
    private readonly Label3D _label = new();
    private Ship _ship = null!;
    private Vector3 _speed;

    public int Peer { get; private set; }
    public PlayerState State { get; private set; }
    public event Action<Avatar>? Stepped;

    public string Title => _label.Text;
    public Figure Figure => _figure;
    public ulong LastShot { get; set; }

    public void Build(Ship ship, int peer, string title, Vector3 position)
    {
        _ship = ship;
        Peer = peer;
        Position = position;
        State = new PlayerState(position, Quaternion.Identity, 0f, true, Stance.Stand, WorkKind.None, 0, -1, position);
        SyncToPhysics = false;
        CollisionLayer = Shapes.PlayerLayer;
        CollisionMask = 0;
        AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.75f } });
        AddChild(_figure);
        _figure.Stepped += () => Stepped?.Invoke(this);
        _lantern.Position = new Vector3(0.2f, 0.55f, -0.3f);
        _lantern.SpotRange = 16f;
        _lantern.SpotAngle = 32f;
        _lantern.LightEnergy = 3f;
        _lantern.LightColor = new Color("dfe9ff");
        AddChild(_lantern);
        _label.Text = title;
        _label.Position = new Vector3(0f, 1.15f, 0f);
        _label.Billboard = BaseMaterial3D.BillboardModeEnum.Enabled;
        _label.FontSize = 36;
        _label.PixelSize = 0.005f;
        _label.OutlineSize = 8;
        AddChild(_label);
    }

    public void Rename(string title) => _label.Text = title;

    public void Receive(PlayerState state)
    {
        if (state.Position.DistanceTo(GlobalPosition) > 4f)
        {
            GlobalPosition = state.Position;
        }
        State = state;
    }

    public override void _PhysicsProcess(double delta)
    {
        var before = GlobalPosition;
        var weight = Mathf.Min(1f, (float)delta * 15f);
        GlobalTransform = new Transform3D(
            new Basis(GlobalBasis.GetRotationQuaternion().Slerp(State.Turn, weight)),
            GlobalPosition.Lerp(State.Position, weight));
        var down = _ship.FindCrew(Peer) is { Down: true };
        var moved = (GlobalPosition - before) / (float)delta;
        _speed = _speed.Lerp(moved.LimitLength(9f), Mathf.Min(1f, (float)delta * 10f));
        _figure.Animate(new Motion(GlobalBasis.Inverse() * _speed, State.Stance, State.Work != WorkKind.None, State.Carried >= 0, down, State.Pitch, State.Armed), (float)delta);
        CollisionLayer = down ? Shapes.PlayerLayer | Shapes.TargetLayer : Shapes.PlayerLayer;
        _lantern.Visible = State.Lantern && !down;
        _lantern.Rotation = new Vector3(State.Pitch, 0f, 0f);
    }
}
