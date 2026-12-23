using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class GunStation : StaticBody3D
{
    public void Build(ShipLayout layout)
    {
        Position = layout.GunSeat.ToGodot();
        CollisionLayer = Shapes.WorldLayer | Shapes.TargetLayer;
        CollisionMask = 0;
        var frame = Shapes.Steel("4b545c", 0.4f, 3f, 3f, rivets: false);
        var dark = Shapes.Paint("23282b", 0.2f, 0.7f);
        AddChild(Shapes.Cylinder(0.42f, 0.08f, new Vector3(0f, 0.04f, 0f), frame, 16));
        AddChild(Shapes.Cylinder(0.13f, 3f, new Vector3(0f, 1.5f, 0f), frame, 12));
        AddChild(Shapes.Cylinder(0.34f, 0.3f, new Vector3(0f, 2.85f, 0f), dark, 16));
        AddChild(Shapes.Box(new Vector3(0.62f, 0.42f, 0.4f), new Vector3(0f, 1.45f, 0f), dark));
        AddChild(Shapes.Box(new Vector3(0.4f, 0.16f, 0.12f), new Vector3(0f, 1.52f, -0.24f), frame));
        AddChild(Shapes.Box(new Vector3(0.3f, 0.07f, 0.02f), new Vector3(0f, 1.52f, -0.305f), Shapes.Glow("ff5a3c", 2.5f)));
        foreach (var side in new[] { -1f, 1f })
        {
            AddChild(Shapes.Rod(new Vector3(side * 0.28f, 1.3f, -0.1f), new Vector3(side * 0.36f, 1.18f, -0.34f), 0.025f, frame));
            AddChild(Shapes.Rod(new Vector3(side * 0.36f, 1.12f, -0.34f), new Vector3(side * 0.36f, 1.28f, -0.34f), 0.035f, dark));
        }
        AddChild(Shapes.Stencil("CANHÃO", new Vector3(0f, 1.32f, -0.205f), new Vector3(0f, 180f, 0f), 34, "ffb060"));
        AddChild(Shapes.BoxCollider(new Vector3(0.7f, 1.9f, 0.6f), new Vector3(0f, 0.95f, 0f)));
    }
}
