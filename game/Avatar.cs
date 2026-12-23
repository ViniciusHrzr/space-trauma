using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public enum WorkKind { None, Weld, Repair, Revive, Extinguish }

public readonly record struct PlayerState(
    Vector3 Position,
    Quaternion Turn,
    float Pitch,
    bool Lantern,
    WorkKind Work,
    int WorkTarget,
    int Carried,
    Vector3 Hold)
{
    public static PlayerState Of(Player player) => new(
        player.GlobalPosition,
        player.GlobalBasis.GetRotationQuaternion(),
        player.Pitch,
        player.LanternOn,
        player.Work,
        player.WorkTarget,
        player.CarriedCrate,
        player.HoldPoint);

    public bool Sane => Position.IsFinite() && Turn.IsFinite() && Turn.IsNormalized() && Hold.IsFinite() &&
                        float.IsFinite(Pitch) && Enum.IsDefined(Work);
}

public partial class Avatar : AnimatableBody3D
{
    private readonly Figure _figure = new();
    private readonly SpotLight3D _lantern = new();
    private readonly Label3D _label = new();
    private Ship _ship = null!;

    public int Peer { get; private set; }
    public PlayerState State { get; private set; }
    public string Title => _label.Text;

    public void Build(Ship ship, int peer, string title, Vector3 position)
    {
        _ship = ship;
        Peer = peer;
        Position = position;
        State = new PlayerState(position, Quaternion.Identity, 0f, true, WorkKind.None, 0, -1, position);
        SyncToPhysics = false;
        CollisionLayer = Shapes.PlayerLayer;
        CollisionMask = 0;
        AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.75f } });
        AddChild(_figure);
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
        var weight = Mathf.Min(1f, (float)delta * 15f);
        GlobalTransform = new Transform3D(
            new Basis(GlobalBasis.GetRotationQuaternion().Slerp(State.Turn, weight)),
            GlobalPosition.Lerp(State.Position, weight));
        var down = _ship.FindCrew(Peer) is { Down: true };
        _figure.SetDown(down);
        CollisionLayer = down ? Shapes.PlayerLayer | Shapes.TargetLayer : Shapes.PlayerLayer;
        _lantern.Visible = State.Lantern && !down;
        _lantern.Rotation = new Vector3(State.Pitch, 0f, 0f);
    }
}
