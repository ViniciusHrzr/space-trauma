using Godot;

namespace SpaceTrauma.Game;

public partial class Hands : Node3D
{
    private readonly Node3D[] _arms = [new(), new()];
    private readonly Node3D _torch = new();
    private readonly OmniLight3D _arc = new();
    private readonly RivetGun _gun = new() { Visible = false, Position = new Vector3(0f, 0.01f, -0.1f) };
    private float _kick;
    private float _time;

    public Hands()
    {
        var cloth = Shapes.Paint("8f9290", 0f, 0.95f);
        var shell = Shapes.Paint("bdbeb6", 0.05f, 0.5f);
        var orange = Shapes.Paint("b0602a", 0.05f, 0.6f);
        var glove = Shapes.Paint("23282b", 0.1f, 0.8f);
        for (var i = 0; i < 2; i++)
        {
            AddChild(_arms[i]);
            _arms[i].AddChild(Shapes.Rod(new Vector3(0f, -0.06f, 0.42f), Vector3.Zero, 0.058f, cloth, 14));
            _arms[i].AddChild(Shapes.Rod(new Vector3(0f, -0.035f, 0.24f), new Vector3(0f, -0.01f, 0.06f), 0.07f, shell, 14));
            _arms[i].AddChild(Shapes.Rod(new Vector3(0f, -0.03f, 0.2f), new Vector3(0f, -0.026f, 0.175f), 0.073f, orange, 14));
            _arms[i].AddChild(Shapes.Rod(new Vector3(0f, -0.008f, 0.06f), new Vector3(0f, -0.003f, 0.02f), 0.062f, glove, 14));
            var panel = Shapes.Box(new Vector3(0.07f, 0.02f, 0.09f), new Vector3(0f, 0.052f, 0.13f), glove);
            panel.RotationDegrees = new Vector3(8f, 0f, 0f);
            _arms[i].AddChild(panel);
            var screen = Shapes.Box(new Vector3(0.05f, 0.005f, 0.06f), new Vector3(0f, 0.064f, 0.13f), Shapes.Glow("58c8d8", 0.7f));
            screen.RotationDegrees = new Vector3(8f, 0f, 0f);
            _arms[i].AddChild(screen);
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
        _torch.AddChild(Shapes.Rod(new Vector3(0f, 0.05f, -0.42f), new Vector3(0f, 0.045f, -0.5f), 0.012f, glove));
        _torch.AddChild(Shapes.Ball(0.018f, new Vector3(0f, 0.045f, -0.51f), Shapes.Glow("a8d8ff", 9f), 6));
        _arc.Position = new Vector3(0f, 0.08f, -0.6f);
        _arc.LightColor = new Color("9fd4ff");
        _arc.OmniRange = 3f;
        _torch.AddChild(_arc);
        _arms[1].AddChild(_gun);
    }

    public Vector3 Muzzle => _gun.Muzzle;

    public void Kick()
    {
        _gun.Kick();
        _kick = 1f;
    }

    public void Animate(Motion motion, float phase, float stride, float delta)
    {
        _time += delta;
        _torch.Visible = motion.Working;
        _gun.Visible = motion.Armed;
        _kick = Mathf.MoveToward(_kick, 0f, delta * 6f);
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
            if (motion.Armed)
            {
                place = new Vector3(i == 1 ? 0.19f : 0.02f, i == 1 ? -0.2f : -0.27f, i == 1 ? -0.5f : -0.43f) + new Vector3(0f, swing * 0.006f * stride, _kick * 0.07f);
                turn = i == 1 ? new Vector3(_kick * 0.22f, 0.03f, 0f) : new Vector3(0.1f, -0.5f, 0.35f);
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
