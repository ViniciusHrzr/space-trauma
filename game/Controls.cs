using Godot;

namespace SpaceTrauma.Game;

public static class Controls
{
    public const string Forward = "forward";
    public const string Back = "back";
    public const string Left = "left";
    public const string Right = "right";
    public const string Rise = "rise";
    public const string Sink = "sink";
    public const string Sprint = "sprint";
    public const string RollLeft = "roll_left";
    public const string RollRight = "roll_right";
    public const string Use = "use";
    public const string Weld = "weld";
    public const string Grab = "grab";
    public const string Halt = "halt";
    public const string Boots = "boots";
    public const string View = "view";
    public const string Schematic = "schematic";
    public const string Lantern = "lantern";
    public const string Help = "help";
    public const string Meteor = "meteor";
    public const string Creature = "creature";
    public const string Hostile = "hostile";
    public const string Weapon = "weapon";
    public const string RoomGravity = "room_gravity";
    public const string ShipGravity = "ship_gravity";
    public const string Restart = "restart";
    public const string Release = "release";
    public const string Sandbox = "sandbox";

    public static void Register()
    {
        Bind(Forward, Key.W);
        Bind(Back, Key.S);
        Bind(Left, Key.A);
        Bind(Right, Key.D);
        Bind(Rise, Key.Space);
        Bind(Sink, Key.C);
        Bind(Sprint, Key.Shift);
        Bind(RollLeft, Key.Z);
        Bind(RollRight, Key.X);
        Bind(Use, Key.E);
        Bind(Halt, Key.Q);
        Bind(Boots, Key.B);
        Bind(View, Key.V);
        Bind(Schematic, Key.Tab);
        Bind(Lantern, Key.F);
        Bind(Help, Key.H);
        Bind(Meteor, Key.F9);
        Bind(Creature, Key.F10);
        Bind(Hostile, Key.F8);
        Bind(Weapon, Key.Key1);
        Bind(RoomGravity, Key.G);
        Bind(ShipGravity, Key.T);
        Bind(Restart, Key.R);
        Bind(Release, Key.Escape);
        Bind(Sandbox, Key.F1);
        Add(Weld, new InputEventMouseButton { ButtonIndex = MouseButton.Left });
        Add(Grab, new InputEventMouseButton { ButtonIndex = MouseButton.Right });
    }

    private static void Bind(string action, Key key) => Add(action, new InputEventKey { PhysicalKeycode = key });

    private static void Add(string action, InputEvent trigger)
    {
        if (!InputMap.HasAction(action))
        {
            InputMap.AddAction(action);
        }
        InputMap.ActionAddEvent(action, trigger);
    }
}
