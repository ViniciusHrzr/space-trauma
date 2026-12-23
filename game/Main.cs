using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Main : Node3D
{
    private const float CabinAmbient = 0.35f;
    private const float SchematicAmbient = 4f;

    private readonly List<Crate> _crates = [];
    private readonly SchematicCamera _schematic = new();
    private readonly Hud _hud = new();
    private readonly Soundscape _sound = new();
    private readonly Godot.Environment _environment = new();

    public Ship Ship { get; private set; } = null!;
    public ShipView View { get; } = new();
    public Player Player { get; } = new();
    public IReadOnlyList<Crate> Crates => _crates;
    public int LostCrates { get; private set; }

    public override void _Ready()
    {
        Controls.Register();
        var arguments = OS.GetCmdlineUserArgs();
        var testing = arguments.Contains("--check") || arguments.Contains("--shots");
        Ship = new Ship(testing ? 7 : (int)(GD.Randi() & 0x7fffffff));
        Ship.Emergencies.Enabled = !testing;
        BuildSpace();
        AddChild(View);
        View.Build(Ship);
        Player.Build(Ship, new Vector3(0f, ShipLayout.UpperFloor + 0.95f, -1.5f));
        AddChild(Player);
        BuildCargo();
        AddChild(_schematic);
        AddChild(_hud);
        AddChild(_sound);
        Player.MakeCurrent();
        if (testing)
        {
            var probe = new Probe();
            probe.Build(this, arguments.Contains("--shots"));
            AddChild(probe);
        }
        else
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
            _hud.Say("Vocês acordaram. Eu nunca dormi.");
        }
    }

    public void SetSchematic(bool active)
    {
        _schematic.SetActive(active);
        Player.Controlled = !active;
        _environment.AmbientLightEnergy = active ? SchematicAmbient : CabinAmbient;
        _environment.VolumetricFogEnabled = !active;
        Input.MouseMode = active ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        if (!active)
        {
            Player.MakeCurrent();
        }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input.IsActionPressed(Controls.Schematic))
        {
            SetSchematic(!_schematic.Active);
        }
        else if (input.IsActionPressed(Controls.Meteor))
        {
            Ship.LaunchMeteor();
        }
        else if (input.IsActionPressed(Controls.Release))
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        else if (input.IsActionPressed(Controls.Restart) && Player.Crew.Down)
        {
            GetTree().ReloadCurrentScene();
        }
        else if (input is InputEventMouseButton { Pressed: true } && !_schematic.Active)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        foreach (var happened in Ship.Step((float)delta))
        {
            React(happened);
        }
        MoveCrates();
    }

    public override void _Process(double delta)
    {
        View.ShowSchematic(_schematic.Active, _schematic.Deck);
        _hud.Refresh(Ship, Player, _schematic.Active, _crates.Count, LostCrates);
        if (Player.Room is not { } id)
        {
            return;
        }
        _sound.Air = Mathf.Clamp(Ship.Room(id).Pressure / Tuning.StandardPressure, 0f, 1f);
        _sound.Wind = Mathf.Clamp(Ship.WindAt(id, Player.GlobalPosition.ToSim()).Length() / 18f, 0f, 1f);
        _sound.Power = Ship.Powered ? 1f : 0f;
        _sound.Welding = Player.Welding;
    }

    private void React(SimEvent happened)
    {
        switch (happened)
        {
            case MeteorImpact impact:
                var jolt = impact.Jolt.ToGodot();
                Player.Jolt(jolt);
                foreach (var crate in _crates)
                {
                    crate.LinearVelocity -= jolt;
                }
                _sound.Impact(impact.Room == Player.Room ? 1f : 0.55f);
                break;
            case HullBreached breached:
                View.AddBreach(breached.Breach);
                break;
            case BreachSealed closed:
                View.SealBreach(closed.Breach);
                break;
        }
        if (ShipVoice.Speak(happened, Ship.Working(SystemKind.Sensors)) is { } line)
        {
            _hud.Say(line);
        }
    }

    private void MoveCrates()
    {
        for (var i = _crates.Count - 1; i >= 0; i--)
        {
            var crate = _crates[i];
            var position = crate.GlobalPosition.ToSim();
            if (ShipLayout.RoomAt(position) is not { } def)
            {
                Lose(crate);
                continue;
            }
            var room = Ship.Room(def.Id);
            if (!crate.Held && Ship.Breaches.Any(breach => Swallows(breach, room, position)))
            {
                Lose(crate);
                continue;
            }
            if (crate.Held)
            {
                continue;
            }
            var wind = Ship.WindAt(def.Id, position).ToGodot();
            var relative = wind - crate.LinearVelocity;
            var drag = wind.Length() < 0.5f
                ? Vector3.Zero
                : relative * (relative.Length() * 0.5f * room.Density * 1.05f * Crate.Dimensions.X * Crate.Dimensions.Y);
            crate.ApplyCentralForce(Ship.GravityIn(def.Id).ToGodot() * crate.Mass + drag);
        }
    }

    private static bool Swallows(Breach breach, Room room, System.Numerics.Vector3 position) =>
        breach.Room == room.Def.Id &&
        breach.WeldProgress < 0.5f &&
        room.Pressure > 8_000f &&
        System.Numerics.Vector3.Distance(breach.Position, position) < breach.Radius + 0.35f;

    private void Lose(Crate crate)
    {
        _crates.Remove(crate);
        crate.QueueFree();
        LostCrates++;
    }

    private void BuildCargo()
    {
        for (var i = 0; i < 10; i++)
        {
            var crate = new Crate();
            var column = i % 5;
            crate.Build(new Vector3(2.2f - i / 5 * 0.8f, 0.31f, -14.8f + column * 0.85f));
            AddChild(crate);
            _crates.Add(crate);
        }
    }

    private void BuildSpace()
    {
        _environment.BackgroundMode = Godot.Environment.BGMode.Color;
        _environment.BackgroundColor = new Color("020306");
        _environment.AmbientLightSource = Godot.Environment.AmbientSource.Color;
        _environment.AmbientLightColor = new Color("33424f");
        _environment.AmbientLightEnergy = CabinAmbient;
        _environment.TonemapMode = Godot.Environment.ToneMapper.Filmic;
        _environment.GlowEnabled = true;
        _environment.GlowIntensity = 0.6f;
        _environment.VolumetricFogEnabled = true;
        _environment.VolumetricFogDensity = 0.012f;
        _environment.VolumetricFogLength = 40f;
        AddChild(new WorldEnvironment { Environment = _environment });
        var stars = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new BoxMesh { Size = Vector3.One * 0.5f, Material = Shapes.Glow("cfe0ff", 1.5f) },
            InstanceCount = 700
        };
        for (var i = 0; i < stars.InstanceCount; i++)
        {
            var direction = new Vector3(GD.Randf() - 0.5f, GD.Randf() - 0.5f, GD.Randf() - 0.5f).Normalized();
            var scale = Basis.Identity.Scaled(Vector3.One * (0.4f + GD.Randf()));
            stars.SetInstanceTransform(i, new Transform3D(scale, direction * (250f + GD.Randf() * 200f)));
        }
        AddChild(new MultiMeshInstance3D { Multimesh = stars });
    }
}
