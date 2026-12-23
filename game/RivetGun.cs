using Godot;

namespace SpaceTrauma.Game;

public partial class RivetGun : Node3D
{
    private readonly Node3D _slide = new();
    private readonly MeshInstance3D _flash = Shapes.Ball(0.035f, new Vector3(0f, 0.06f, -0.36f), Shapes.Glow("ffe0a0", 10f), 6);
    private readonly OmniLight3D _light = new() { Position = new Vector3(0f, 0.08f, -0.42f), OmniRange = 5f, LightColor = new Color("ffd8a0"), LightEnergy = 0f };
    private float _kick;

    public RivetGun()
    {
        var steel = Shapes.Paint("343b40", 0.4f, 0.75f);
        var dark = Shapes.Paint("1e2326", 0.3f, 0.7f);
        var orange = Shapes.Paint("b0602a", 0.1f, 0.6f);
        AddChild(Shapes.Box(new Vector3(0.045f, 0.13f, 0.06f), new Vector3(0f, -0.03f, 0.02f), dark));
        AddChild(Shapes.Box(new Vector3(0.06f, 0.05f, 0.24f), new Vector3(0f, 0.04f, -0.07f), dark));
        AddChild(Shapes.Cylinder(0.038f, 0.1f, new Vector3(0f, -0.03f, -0.1f), orange, 12));
        AddChild(_slide);
        _slide.AddChild(Shapes.Box(new Vector3(0.056f, 0.05f, 0.27f), new Vector3(0f, 0.085f, -0.08f), steel));
        _slide.AddChild(Shapes.Rod(new Vector3(0f, 0.065f, -0.2f), new Vector3(0f, 0.065f, -0.33f), 0.019f, steel, 10));
        _slide.AddChild(Shapes.Box(new Vector3(0.012f, 0.012f, 0.02f), new Vector3(0f, 0.115f, -0.2f), Shapes.Glow("ff7a30", 3f)));
        _flash.Visible = false;
        AddChild(_flash);
        AddChild(_light);
    }

    public Vector3 Muzzle => ToGlobal(new Vector3(0f, 0.065f, -0.36f));

    public void Kick() => _kick = 1f;

    public override void _Process(double delta)
    {
        _kick = Mathf.MoveToward(_kick, 0f, (float)delta * 7f);
        _slide.Position = new Vector3(0f, 0f, _kick * 0.05f);
        _flash.Visible = _kick > 0.65f;
        _light.LightEnergy = _kick > 0.4f ? _kick * 3f : 0f;
    }
}
