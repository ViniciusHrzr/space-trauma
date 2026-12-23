using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class SchematicCamera : Camera3D
{
    private Vector3 _focus = new(0f, 1.5f, 0f);
    private float _yaw = Mathf.Pi / 4f;

    public bool Active { get; private set; }
    public int Decks { get; set; } = 2;
    public int Deck { get; private set; } = 1;

    public override void _Ready()
    {
        Projection = ProjectionType.Orthogonal;
        Size = 30f;
        Far = 200f;
        Place();
    }

    public void SetActive(bool active)
    {
        Active = active;
        Deck = Mathf.Min(Deck, Decks - 1);
        if (active)
        {
            MakeCurrent();
        }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!Active)
        {
            return;
        }
        if (input is InputEventMouseButton { Pressed: true } wheel)
        {
            Size = wheel.ButtonIndex switch
            {
                MouseButton.WheelUp => Mathf.Max(6f, Size * 0.9f),
                MouseButton.WheelDown => Mathf.Min(45f, Size * 1.1f),
                _ => Size
            };
        }
        else if (input is InputEventMouseMotion motion && Input.IsActionPressed(Controls.Grab))
        {
            _yaw -= motion.Relative.X * 0.005f;
        }
        else if (input.IsActionPressed(Controls.Rise))
        {
            Deck = (Deck + 1) % Decks;
        }
    }

    public override void _Process(double delta)
    {
        if (!Active)
        {
            return;
        }
        var move = Input.GetVector(Controls.Left, Controls.Right, Controls.Forward, Controls.Back);
        _yaw += Input.GetAxis(Controls.RollLeft, Controls.RollRight) * (float)delta * 1.5f;
        var turned = new Basis(Vector3.Up, _yaw) * new Vector3(move.X, 0f, move.Y);
        _focus += turned * Size * 0.6f * (float)delta;
        _focus = _focus.Clamp(new Vector3(-10f, 0f, -20f), new Vector3(10f, 6f, 20f));
        _focus.Y = Deck == 1 ? ShipLayout.UpperFloor : ShipLayout.LowerFloor;
        Place();
    }

    private void Place()
    {
        var offset = new Basis(Vector3.Up, _yaw) * new Vector3(0f, 1f, 1.25f).Normalized() * 60f;
        LookAtFromPosition(_focus + offset, _focus);
    }
}
