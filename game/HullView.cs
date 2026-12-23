using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class HullView : Node3D
{
    public const uint HullLayer = 4;

    private readonly List<MeshInstance3D> _plumes = [];
    private readonly StandardMaterial3D _fire = new()
    {
        AlbedoColor = new Color(0.35f, 0.75f, 1f, 0.5f),
        EmissionEnabled = true,
        Emission = new Color("6fc8ff"),
        EmissionEnergyMultiplier = 4f,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        DisableFog = true
    };
    private readonly StandardMaterial3D _red = Shapes.Glow("ff2a18", 4f);
    private readonly StandardMaterial3D _green = Shapes.Glow("3aff7a", 4f);
    private readonly Node3D _canopy = new() { Visible = false };
    private Ship _ship = null!;
    private double _time;
    private float _burn;

    public bool Canopy { set => _canopy.Visible = value; }

    public void Build(Ship ship)
    {
        _ship = ship;
        if (ship.Layout == ShipLayout.Manta)
        {
            BuildManta();
        }
        else
        {
            BuildFreighter();
        }
        BuildPilotView();
        foreach (var part in FindChildren("*", "GeometryInstance3D", true, false).Cast<GeometryInstance3D>())
        {
            part.Layers = HullLayer;
        }
    }

    private void BuildFreighter()
    {
        var plate = Shapes.Steel("4b545c", 0.4f, 3f, 2f);
        var dark = Shapes.Steel("262c32", 0.5f, 4f, 3f, rivets: false);
        var accent = Shapes.Steel("5a646c", 0.4f, 4f, 3f, rivets: false);
        AddChild(Shapes.Box(new Vector3(5.4f, 0.7f, 30f), new Vector3(0f, -0.7f, 0f), dark));
        AddChild(Shapes.Box(new Vector3(6.4f, 2f, 8.4f), new Vector3(0f, 4.4f, 11.6f), plate));
        AddChild(Shapes.Box(new Vector3(4.2f, 0.7f, 6.4f), new Vector3(0f, 5.7f, 11f), dark));
        foreach (var z in new[] { -10.1f, -5f, 0.3f })
        {
            AddChild(Shapes.Box(new Vector3(9.4f, 0.3f, 0.35f), new Vector3(0f, 6.75f, z), accent));
            foreach (var side in new[] { -1f, 1f })
            {
                AddChild(Shapes.Box(new Vector3(0.35f, 7.2f, 0.35f), new Vector3(side * 4.5f, 3.2f, z), accent));
            }
        }
        foreach (var side in new[] { -1f, 1f })
        {
            AddChild(Shapes.Box(new Vector3(0.35f, 3.4f, 0.35f), new Vector3(side * 4.5f, 1.5f, 10.2f), accent));
            AddChild(Shapes.Rod(new Vector3(side * 5f, -0.35f, -11f), new Vector3(side * 5f, -0.35f, 9f), 0.62f, plate, 12));
            AddChild(Shapes.Rod(new Vector3(side * 5f, -0.35f, -12f), new Vector3(side * 5f, -0.35f, -11f), 0.45f, dark, 12));
            foreach (var z in new[] { -8f, -2f, 4f })
            {
                AddChild(Shapes.Rod(new Vector3(side * 5f, -0.35f, z), new Vector3(side * 5f, -0.35f, z + 0.4f), 0.7f, accent, 12));
            }
            var fin = Shapes.Box(new Vector3(6f, 0.14f, 6.5f), new Vector3(side * 7.2f, 4.1f, 11.6f), dark);
            fin.RotationDegrees = new Vector3(0f, 0f, side * 14f);
            AddChild(fin);
            for (var i = 0; i < 5; i++)
            {
                var vane = Shapes.Box(new Vector3(5.6f, 0.06f, 0.12f), new Vector3(side * 7.2f, 4.22f, 9.2f + i * 1.2f), accent);
                vane.RotationDegrees = fin.RotationDegrees;
                AddChild(vane);
            }
            AddChild(Shapes.Ball(0.16f, new Vector3(side * 10.1f, 4.9f, 8.4f), side < 0f ? _red : _green, 8));
            Nozzle(new Vector3(side * 2.4f, 1.5f, 16.4f), 1.15f, dark, accent);
        }
        Nozzle(new Vector3(0f, 4.4f, 15.9f), 0.85f, dark, accent);
        AddChild(Shapes.Rod(new Vector3(-2.8f, 6.6f, -1.6f), new Vector3(-2.8f, 8.3f, -1.6f), 0.09f, dark));
        var dish = Shapes.Cone(0.95f, 0.15f, 0.45f, new Vector3(-2.8f, 8.4f, -1.6f), plate, 14);
        dish.RotationDegrees = new Vector3(-50f, 20f, 0f);
        AddChild(dish);
        AddChild(Shapes.Rod(new Vector3(2.9f, 6.6f, 3.4f), new Vector3(2.9f, 10f, 3.8f), 0.05f, dark));
        AddChild(Shapes.Ball(0.12f, new Vector3(2.9f, 10f, 3.8f), _red, 6));
        AddChild(Shapes.Box(new Vector3(2.4f, 0.8f, 3f), new Vector3(1.6f, 6.9f, -2.4f), dark));
    }

    private void BuildPilotView()
    {
        var plate = Shapes.Steel("4b545c", 0.4f, 3f, 2f);
        var dark = Shapes.Steel("262c32", 0.5f, 4f, 3f, rivets: false);
        var eye = _ship.Layout.PilotEye.ToGodot();
        var nose = _ship.Layout == ShipLayout.Manta ? new Vector3(2.4f, 0.2f, -17f) : new Vector3(3.4f, 3.1f, -16.6f);
        AddChild(_canopy);
        foreach (var side in new[] { -1f, 1f })
        {
            if (_ship.Layout == ShipLayout.Freighter)
            {
                _canopy.AddChild(Shapes.Box(new Vector3(0.12f, 3.4f, 0.1f), eye + new Vector3(side * 0.66f, 0f, -1.2f), dark));
                _canopy.AddChild(Shapes.Box(new Vector3(0.03f, 3.4f, 0.12f), eye + new Vector3(side * 0.6f, 0f, -1.2f), plate));
            }
            AddChild(new SpotLight3D
            {
                Position = nose with { X = side * nose.X },
                SpotRange = 320f,
                SpotAngle = 24f,
                SpotAttenuation = 0.4f,
                LightEnergy = 5f,
                LightColor = new Color("dce8ff"),
                LightCullMask = SpaceView.SpaceLayer,
                LightVolumetricFogEnergy = 0f
            });
        }
    }

    public override void _Process(double delta)
    {
        _time += delta;
        var voyage = _ship.Voyage;
        _flank.Visible = !voyage.Docked;
        var burning = voyage.Stage == Stage.Travel && _ship.Working(SystemKind.Engine);
        _burn = Mathf.Lerp(_burn, burning ? 0.12f + Mathf.Abs(voyage.Throttle) : 0f, Mathf.Min(1f, (float)delta * 5f));
        foreach (var plume in _plumes)
        {
            plume.Visible = _burn > 0.02f;
            var length = _burn * (0.92f + 0.08f * Mathf.Sin((float)_time * 47f)) + 0.01f;
            plume.Scale = new Vector3(1f, length, 1f);
            plume.Position = new Vector3(0f, 3.5f * length, 0f);
        }
        var blink = _time % 1.6d < 0.18d ? 6f : 0.6f;
        _red.EmissionEnergyMultiplier = blink;
        _green.EmissionEnergyMultiplier = blink;
    }

    private void Nozzle(Vector3 place, float radius, Material dark, Material accent)
    {
        var bell = Shapes.Cone(radius * 0.6f, radius, 1.5f, place + Vector3.Back * 0.75f, dark, 14);
        bell.RotationDegrees = new Vector3(-90f, 0f, 0f);
        AddChild(bell);
        var collar = Shapes.Cylinder(radius * 0.75f, 0.3f, place, accent, 14);
        collar.RotationDegrees = new Vector3(90f, 0f, 0f);
        AddChild(collar);
        var root = new Node3D { Position = place + Vector3.Back * 1.4f, RotationDegrees = new Vector3(90f, 0f, 0f) };
        var plume = Shapes.Cone(0.02f, radius * 0.8f, 7f, Vector3.Zero, _fire, 12);
        plume.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        ((CylinderMesh)plume.Mesh).CapTop = false;
        root.AddChild(plume);
        AddChild(root);
        _plumes.Add(plume);
    }
}
