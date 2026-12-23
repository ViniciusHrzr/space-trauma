using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public sealed partial class Dressing
{
    private void FurnishManta()
    {
        switch (_room.Id)
        {
            case RoomId.Bridge:
                Seat(At(0f, -8.8f));
                Desk(At(-2.15f, -10.75f), 25f, 1.5f);
                Bank(At(-2.75f, -7.3f), 90f, 1.7f, "58c8d8");
                Bank(At(2.75f, -7.3f), -90f, 1.7f, "e0a24f");
                Locker(At(-2.84f, -5.75f), 90f);
                Extinguisher(At(3.1f, -5.5f), -90f);
                break;
            case RoomId.Corridor:
                Extinguisher(At(-3.6f, -2.9f), 90f);
                Extinguisher(At(-3.6f, 2.9f), 90f);
                Extinguisher(At(3.6f, 2f), -90f);
                break;
            case RoomId.MedBay:
                Bed(At(-9.2f, -2.3f), -45f);
                Bed(At(-9.85f, 2.2f), 180f);
                Desk(At(-6.3f, -3.25f), 0f, 1.7f);
                Desk(At(-6.85f, -2.4f), 90f, 1f);
                Seat(At(-5.9f, -2.3f));
                Vitals(At(-10.15f, 0.75f));
                Locker(At(-8.1f, 3.34f), 180f);
                Locker(At(-7.4f, 3.34f), 180f);
                Cross(At(-6.35f, 3.55f));
                Extinguisher(At(-3.9f, 2.1f), -90f);
                break;
            case RoomId.Cargo:
                Shelf(At(6f, -3.25f), 0f);
                Box(At(9.95f, -3.05f), 0f, "8a5428");
                Box(At(9.15f, -3.1f), 8f, "4a6a74");
                Box(At(9.95f, -2.25f), -6f, "6a5a2a");
                Box(At(4.4f, 3.15f), 4f, "6a5a2a");
                Box(At(5.15f, 3.2f), -5f, "8a5428");
                Box(At(4.4f, 2.4f), -3f, "4a6a74");
                break;
            case RoomId.LifeSupport:
                Sphere(At(-7.1f, 4.75f));
                Sphere(At(-5.5f, 4.75f));
                floor.AddChild(Shapes.Rod(At(-8.7f, 4.4f) + Vector3.Up * 1.7f, At(-3.9f, 4.4f) + Vector3.Up * 1.7f, 0.07f, Pipe));
                Tanks(At(-9.4f, 10.45f));
                Bank(At(-6.3f, 10.12f), 180f, 1.4f, "7fe07a");
                Extinguisher(At(-3.9f, 5.3f), -90f);
                break;
            case RoomId.Engine:
                Barrels(At(-3.2f, 9.5f));
                Extinguisher(At(3.6f, 5f), -90f);
                Extinguisher(At(3.6f, 9.3f), -90f);
                break;
            case RoomId.Reactor:
                Switches(At(6f, 3.9f));
                Bank(At(7.5f, 10.12f), 180f, 2.2f, "b070ff");
                Locker(At(4.7f, 10.24f), 180f);
                Extinguisher(At(3.9f, 5.1f), 90f);
                break;
            default:
                Container(At(17.7f, 0.4f), "8a5428");
                Container(At(12.1f, -7.2f), "4a6a74");
                Barrels(At(11.4f, -4.6f));
                break;
        }
    }

    private Vector3 At(float x, float z) => new(x - def.Center.X, Low, z);

    private void Desk(Vector3 position, float turn, float width)
    {
        var body = Block(position, turn, new Vector3(width, 0.8f, 0.6f), new Vector3(0f, 0.4f, 0f));
        body.AddChild(Shapes.Box(new Vector3(width, 0.06f, 0.62f), new Vector3(0f, 0.78f, 0f), Shapes.Steel("949890", 0.28f, 2f, 2f, rivets: false, metal: 0.2f)));
        foreach (var side in new[] { -1f, 1f })
        {
            body.AddChild(Shapes.Box(new Vector3(0.3f, 0.75f, 0.54f), new Vector3(side * (width * 0.5f - 0.17f), 0.375f, 0f), Trim));
        }
        body.AddChild(Shapes.Box(new Vector3(0.5f, 0.34f, 0.04f), new Vector3(0f, 1.02f, -0.16f), Trim));
        body.AddChild(Shapes.Screen(new Vector2(0.44f, 0.28f), new Vector3(0f, 1.02f, -0.135f), Accent, 0, width * 3f));
    }

    private void Bed(Vector3 position, float turn)
    {
        var body = Block(position, turn, new Vector3(0.95f, 0.65f, 2.1f), new Vector3(0f, 0.325f, 0f));
        var pale = Shapes.Steel("949890", 0.28f, 2f, 2f, rivets: false, metal: 0.2f);
        body.AddChild(Shapes.Box(new Vector3(0.7f, 0.4f, 1.6f), new Vector3(0f, 0.2f, 0f), Trim));
        body.AddChild(Shapes.Box(new Vector3(0.95f, 0.1f, 2.1f), new Vector3(0f, 0.45f, 0f), pale));
        body.AddChild(Shapes.Box(new Vector3(0.85f, 0.14f, 1.95f), new Vector3(0f, 0.56f, 0f), Shapes.Paint("c4ced0", 0f, 1f)));
        body.AddChild(Shapes.Box(new Vector3(0.87f, 0.05f, 1.05f), new Vector3(0f, 0.63f, 0.42f), Shapes.Paint("3f7f8c", 0f, 1f)));
        body.AddChild(Shapes.Box(new Vector3(0.55f, 0.1f, 0.34f), new Vector3(0f, 0.68f, -0.72f), Shapes.Paint("e6eaea", 0f, 1f)));
        body.AddChild(Shapes.Box(new Vector3(0.95f, 0.85f, 0.07f), new Vector3(0f, 0.62f, -1.05f), pale));
        body.AddChild(Shapes.Box(new Vector3(0.6f, 0.03f, 0.02f), new Vector3(0f, 0.95f, -1f), Shapes.Glow(Accent, 1.4f)));
    }

    private void Vitals(Vector3 position)
    {
        var stand = new Node3D { Position = position, RotationDegrees = new Vector3(0f, 55f, 0f) };
        floor.AddChild(stand);
        stand.AddChild(Shapes.Cylinder(0.2f, 0.05f, new Vector3(0f, 0.03f, 0f), Trim));
        stand.AddChild(Shapes.Cylinder(0.025f, 1.3f, new Vector3(0f, 0.65f, 0f), Trim));
        stand.AddChild(Shapes.Box(new Vector3(0.5f, 0.38f, 0.08f), new Vector3(0f, 1.45f, 0f), Trim));
        stand.AddChild(Shapes.Screen(new Vector2(0.42f, 0.3f), new Vector3(0f, 1.45f, 0.045f), "62d8a0", 1, 6f));
    }

    private void Cross(Vector3 position)
    {
        var red = Shapes.Glow("e02a22", 0.9f);
        var middle = position + Vector3.Up * 1.95f;
        floor.AddChild(Shapes.Box(new Vector3(0.7f, 0.7f, 0.04f), middle, Shapes.Paint("dfe5e5", 0.1f, 0.6f)));
        floor.AddChild(Shapes.Box(new Vector3(0.5f, 0.17f, 0.06f), middle, red));
        floor.AddChild(Shapes.Box(new Vector3(0.17f, 0.5f, 0.06f), middle, red));
    }

    private void Box(Vector3 position, float turn, string color)
    {
        var body = Block(position, turn, Vector3.One * 0.7f, Vector3.Up * 0.35f);
        body.AddChild(Shapes.Box(Vector3.One * 0.66f, Vector3.Up * 0.34f, Shapes.Steel(color, 0.4f, 4f, 4f, rivets: false, metal: 0.2f)));
        foreach (var (x, z) in new[] { (-1f, -1f), (-1f, 1f), (1f, -1f), (1f, 1f) })
        {
            body.AddChild(Shapes.Box(new Vector3(0.08f, 0.7f, 0.08f), new Vector3(x * 0.31f, 0.35f, z * 0.31f), Trim));
        }
        body.AddChild(Shapes.Box(new Vector3(0.72f, 0.06f, 0.72f), new Vector3(0f, 0.36f, 0f), Trim));
    }

    private void Sphere(Vector3 position)
    {
        var body = Block(position, 0f, new Vector3(1.2f, 1.7f, 1.2f), new Vector3(0f, 0.85f, 0f));
        body.AddChild(Shapes.Ball(0.62f, new Vector3(0f, 0.95f, 0f), Shapes.Steel("a4b4ac", 0.3f, 3f, 3f, rivets: false), 16));
        body.AddChild(Shapes.Ring(0.6f, 0.7f, new Vector3(0f, 0.95f, 0f), Trim));
        body.AddChild(Shapes.Cylinder(0.45f, 0.35f, new Vector3(0f, 0.18f, 0f), Trim, 12));
        body.AddChild(Shapes.Rod(new Vector3(0f, 1.5f, 0f), new Vector3(0f, High - Low, 0f), 0.07f, Pipe));
        body.AddChild(Shapes.Stencil("O2", new Vector3(0f, 1f, 0.635f), Vector3.Zero, 60, "1d5a44"));
    }

    private void Switches(Vector3 position)
    {
        var red = Shapes.Steel("a02018", 0.3f, 3f, 3f, rivets: false, metal: 0.2f);
        var middle = position + new Vector3(0f, 1.45f, 0.1f);
        floor.AddChild(Shapes.Box(new Vector3(0.7f, 0.9f, 0.2f), middle, red));
        foreach (var x in new[] { -0.18f, 0f, 0.18f })
        {
            floor.AddChild(Shapes.Box(new Vector3(0.08f, 0.3f, 0.04f), middle + new Vector3(x, 0.05f, 0.11f), Trim));
            floor.AddChild(Shapes.Box(new Vector3(0.05f, 0.08f, 0.1f), middle + new Vector3(x, 0.13f, 0.15f), Shapes.Paint("d8d8d0", 0.2f, 0.5f)));
            floor.AddChild(Shapes.Box(new Vector3(0.04f, 0.04f, 0.02f), middle + new Vector3(x, 0.32f, 0.105f), Shapes.Glow("b070ff", 2f)));
        }
    }

    private void Extinguisher(Vector3 position, float turn)
    {
        var mount = new Node3D { Position = position, RotationDegrees = new Vector3(0f, turn, 0f) };
        floor.AddChild(mount);
        var black = Shapes.Paint("0d0d0c", 0.05f, 0.6f);
        mount.AddChild(Shapes.Box(new Vector3(0.3f, 0.75f, 0.03f), new Vector3(0f, 1.15f, 0.02f), Shapes.Paint("d8d8d0", 0.1f, 0.7f)));
        mount.AddChild(Shapes.Pill(0.1f, 0.52f, new Vector3(0f, 1.08f, 0.15f), Shapes.Paint("c01c14", 0.2f, 0.4f)));
        mount.AddChild(Shapes.Cylinder(0.035f, 0.1f, new Vector3(0f, 1.38f, 0.15f), black));
        mount.AddChild(Shapes.Box(new Vector3(0.05f, 0.03f, 0.16f), new Vector3(0f, 1.43f, 0.19f), black));
        mount.AddChild(Shapes.Rod(new Vector3(0.04f, 1.38f, 0.17f), new Vector3(0.12f, 1.02f, 0.19f), 0.014f, black, 5));
        mount.AddChild(Shapes.Box(new Vector3(0.22f, 0.04f, 0.12f), new Vector3(0f, 1.02f, 0.1f), Trim));
    }
}
