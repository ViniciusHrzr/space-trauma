using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class SpaceView : Node3D
{
    private const float VisibleRange = 3500f;

    private readonly Node3D _sky = new();
    private readonly List<MeshInstance3D> _rocks = [];
    private readonly Node3D _station = new();
    private readonly StandardMaterial3D _stone = Shapes.Paint("4b4541", 0.05f, 1f);
    private Ship _ship = null!;

    public void Build(Ship ship)
    {
        _ship = ship;
        AddChild(_sky);
        AddChild(_station);
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-35f, 60f, 0f),
            LightColor = new Color("8fa3c8"),
            LightEnergy = 0.5f,
            LightCullMask = 2
        });
        BuildStars();
        BuildStation();
        for (var i = 0; i < Tuning.RockCount; i++)
        {
            var rock = new MeshInstance3D
            {
                Mesh = new SphereMesh { RadialSegments = 7, Rings = 4 },
                MaterialOverride = _stone,
                Layers = 2,
                Visible = false
            };
            AddChild(rock);
            _rocks.Add(rock);
        }
    }

    public override void _Process(double delta)
    {
        var voyage = _ship.Voyage;
        _sky.Rotation = new Vector3(0f, voyage.Heading, 0f);
        for (var i = 0; i < _rocks.Count; i++)
        {
            var rock = voyage.Rocks[i];
            var relative = voyage.Relative(rock.Position);
            var distance = relative.Length();
            _rocks[i].Visible = voyage.Stage == Stage.Travel && distance < VisibleRange && distance > rock.Radius + 20f;
            if (_rocks[i].Visible)
            {
                _rocks[i].Position = new Vector3(relative.X, Mathf.Sin(i * 2.4f) * rock.Radius * 0.3f, -relative.Y);
                _rocks[i].Rotation = new Vector3(i, (float)voyage.Elapsed * 0.05f * (i % 3 - 1) + voyage.Heading, i * 0.7f);
                _rocks[i].Scale = new Vector3(1f, 0.7f + i % 4 * 0.12f, 0.9f) * rock.Radius * 2f;
            }
        }
        var goal = voyage.Relative(Voyage.Destination);
        _station.Visible = voyage.Stage == Stage.Travel && goal.Length() < VisibleRange && goal.Length() > 90f;
        _station.Position = new Vector3(goal.X, 0f, -goal.Y);
    }

    private void BuildStation()
    {
        var hull = Shapes.Paint("39424a", 0.5f, 0.7f);
        var light = Shapes.Glow("9fd4ff", 4f);
        foreach (var part in new[]
                 {
                     Shapes.Box(new Vector3(60f, 24f, 60f), Vector3.Zero, hull),
                     Shapes.Box(new Vector3(160f, 8f, 14f), Vector3.Zero, hull),
                     Shapes.Cylinder(10f, 110f, Vector3.Zero, hull, 6),
                     Shapes.Box(new Vector3(62f, 2f, 62f), new Vector3(0f, 5f, 0f), light),
                     Shapes.Box(new Vector3(3f, 3f, 3f), new Vector3(80f, 6f, 0f), light),
                     Shapes.Box(new Vector3(3f, 3f, 3f), new Vector3(-80f, 6f, 0f), light)
                 })
        {
            part.Layers = 2;
            _station.AddChild(part);
        }
    }

    private void BuildStars()
    {
        var stars = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new BoxMesh { Size = Vector3.One * 4f, Material = Shapes.Glow("cfe0ff", 1.5f) },
            InstanceCount = 700
        };
        for (var i = 0; i < stars.InstanceCount; i++)
        {
            var direction = new Vector3(GD.Randf() - 0.5f, GD.Randf() - 0.5f, GD.Randf() - 0.5f).Normalized();
            var scale = Basis.Identity.Scaled(Vector3.One * (0.4f + GD.Randf()));
            stars.SetInstanceTransform(i, new Transform3D(scale, direction * (3400f + GD.Randf() * 300f)));
        }
        _sky.AddChild(new MultiMeshInstance3D { Multimesh = stars });
    }
}
