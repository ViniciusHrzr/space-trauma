using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Lens : CanvasLayer
{
    private readonly ShaderMaterial _glass = new();
    private float _hurt;
    private float _cold;
    private float _health = 1f;

    public override void _Ready()
    {
        Layer = 0;
        _glass.Shader = GD.Load<Shader>("res://shaders/lens.gdshader");
        var cover = new ColorRect { Material = _glass, MouseFilter = Control.MouseFilterEnum.Ignore };
        cover.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(cover);
    }

    public void Refresh(Player player, Room? room, bool shown, float delta)
    {
        Visible = shown;
        var health = player.Crew.Health;
        _hurt = Mathf.Clamp(_hurt + (_health - health) * 6f - delta * 0.7f, 0f, 1f);
        _health = health;
        var frost = room is null ? 0f : Mathf.Clamp((268f - room.Temperature) / 40f, 0f, 1f);
        _cold = Mathf.MoveToward(_cold, frost, delta * 0.4f);
        _glass.SetShaderParameter("breath", player.Crew.Oxygenation);
        _glass.SetShaderParameter("hurt", Mathf.Max(_hurt, (1f - health) * 0.45f));
        _glass.SetShaderParameter("cold", _cold);
    }
}
