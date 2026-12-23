using Godot;

namespace SpaceTrauma.Game;

public partial class Figure : Node3D
{
    public Figure()
    {
        var suit = Shapes.Paint("8a6f3e", 0.1f, 0.85f);
        var gear = Shapes.Paint("2b2e30", 0.5f, 0.6f);
        AddChild(Shapes.Box(new Vector3(0.5f, 0.6f, 0.3f), new Vector3(0f, 0.2f, 0f), suit));
        AddChild(Shapes.Box(new Vector3(0.34f, 0.34f, 0.34f), new Vector3(0f, 0.68f, 0f), gear));
        AddChild(Shapes.Box(new Vector3(0.26f, 0.12f, 0.04f), new Vector3(0f, 0.7f, -0.18f), Shapes.Glow("7fd6c4", 0.8f)));
        AddChild(Shapes.Box(new Vector3(0.36f, 0.5f, 0.18f), new Vector3(0f, 0.22f, 0.23f), gear));
        foreach (var side in new[] { -1f, 1f })
        {
            AddChild(Shapes.Box(new Vector3(0.15f, 0.6f, 0.18f), new Vector3(side * 0.34f, 0.18f, 0f), suit));
            AddChild(Shapes.Box(new Vector3(0.19f, 0.7f, 0.22f), new Vector3(side * 0.13f, -0.45f, 0f), suit));
            AddChild(Shapes.Box(new Vector3(0.2f, 0.12f, 0.32f), new Vector3(side * 0.13f, -0.81f, -0.04f), gear));
        }
    }

    public void SetDown(bool down)
    {
        Rotation = down ? new Vector3(Mathf.Pi / 2f, 0f, 0f) : Vector3.Zero;
        Position = down ? new Vector3(0f, -0.65f, 0f) : Vector3.Zero;
    }
}
