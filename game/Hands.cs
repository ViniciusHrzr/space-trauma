using Godot;

namespace SpaceTrauma.Game;

public partial class Hands : Node3D
{
    private readonly Node3D[] _arms = [new(), new()];
    private readonly Node3D _torch = new();
    private readonly OmniLight3D _arc = new();
    private float _time;

    public Hands()
    {
        var suit = Shapes.Steel("7a4a22", 0.34f, 9f, 9f, anchored: false, metal: 0f, rivets: false);
        var glove = Shapes.Paint("1d1c19", 0.1f, 0.85f);
        var brass = Shapes.Steel("8a6a34", 0.45f, 9f, 9f, anchored: false, metal: 0.85f, rivets: false);
        for (var i = 0; i < 2; i++)
        {
            AddChild(_arms[i]);
            _arms[i].AddChild(Shapes.Rod(new Vector3(0f, -0.06f, 0.42f), Vector3.Zero, 0.062f, suit, 12));
            _arms[i].AddChild(Shapes.Rod(new Vector3(0f, -0.012f, 0.07f), new Vector3(0f, -0.003f, 0.02f), 0.072f, brass, 12));
            _arms[i].AddChild(Shapes.Box(new Vector3(0.085f, 0.05f, 0.11f), new Vector3(0f, 0f, -0.05f), glove));
            for (var finger = 0; finger < 4; finger++)
            {
                var x = -0.033f + finger * 0.022f;
                _arms[i].AddChild(Shapes.Rod(new Vector3(x, 0.01f, -0.1f), new Vector3(x, -0.012f, -0.155f), 0.012f, glove, 6));
                _arms[i].AddChild(Shapes.Rod(new Vector3(x, -0.012f, -0.155f), new Vector3(x, -0.05f, -0.145f), 0.011f, glove, 6));
            }
        }
        _arms[1].AddChild(_torch);
        _torch.AddChild(Shapes.Rod(new Vector3(0f, -0.04f, -0.1f), new Vector3(0f, 0.05f, -0.42f), 0.022f, Shapes.Paint("55595a", 0.8f, 0.4f)));
        _torch.AddChild(Shapes.Rod(new Vector3(0f, 0.05f, -0.42f), new Vector3(0f, 0.045f, -0.5f), 0.012f, brass));
        _torch.AddChild(Shapes.Ball(0.018f, new Vector3(0f, 0.045f, -0.51f), Shapes.Glow("a8d8ff", 9f), 6));
        _arc.Position = new Vector3(0f, 0.08f, -0.6f);
        _arc.LightColor = new Color("9fd4ff");
        _arc.OmniRange = 3f;
        _torch.AddChild(_arc);
    }

    public void Animate(Motion motion, float phase, float stride, float delta)
    {
        _time += delta;
        _torch.Visible = motion.Working;
        _arc.LightEnergy = motion.Working ? 1f + GD.Randf() * 3f : 0f;
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1f : 1f;
            var swing = Mathf.Sin(phase + (i == 0 ? 0f : Mathf.Pi));
            var place = new Vector3(side * 0.27f, -0.33f + Mathf.Sin(_time * 1.7f) * 0.004f, -0.36f);
            var turn = new Vector3(0.12f, side * 0.12f, 0f);
            place += new Vector3(0f, Mathf.Abs(swing) * 0.03f, -swing * 0.13f) * stride;
            turn.X -= swing * 0.2f * stride;
            if (motion.Stance == Stance.Float)
            {
                place += new Vector3(side * 0.05f, 0.05f + Mathf.Sin(_time * 1.1f + i * 2f) * 0.03f, -0.06f);
            }
            else if (motion.Stance == Stance.Climb)
            {
                place = new Vector3(side * 0.22f, -0.05f + swing * 0.16f, -0.42f);
                turn = new Vector3(0.7f, 0f, 0f);
            }
            else if (motion.Stance == Stance.Hold)
            {
                place = new Vector3(side * 0.3f, -0.05f, -0.48f);
                turn = new Vector3(0.6f, side * -0.2f, 0f);
            }
            else if (motion.Stance == Stance.Pilot)
            {
                place = new Vector3(side * 0.22f, -0.3f, -0.5f);
                turn = new Vector3(0.05f, side * 0.25f, side * -0.4f);
            }
            if (motion.Carrying)
            {
                place = new Vector3(side * 0.34f, -0.36f, -0.55f);
                turn = new Vector3(0.1f, side * 0.15f, side * 1.2f);
            }
            if (motion.Working)
            {
                var shake = new Vector3(GD.Randf() - 0.5f, GD.Randf() - 0.5f, 0f) * 0.004f;
                place = i == 1 ? new Vector3(0.17f, -0.22f, -0.42f) + shake : new Vector3(-0.3f, -0.36f, -0.35f);
                turn = i == 1 ? new Vector3(0.1f, 0.25f, 0f) : turn;
            }
            _arms[i].Position = _arms[i].Position.Lerp(place, Mathf.Min(1f, delta * 14f));
            _arms[i].Rotation = _arms[i].Rotation.Lerp(turn, Mathf.Min(1f, delta * 14f));
        }
    }
}
