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
    private readonly Lens _lens = new();
    private readonly MiniMap _map = new();
    private readonly Markers _markers = new();
    private readonly SpaceView _space = new();
    private HullView _hull = new();
    private ShipLayout? _fitted;
    private readonly Menu _menu = new();
    private readonly Godot.Environment _environment = new();

    public Ship Ship { get; private set; } = null!;
    public ShipView View { get; private set; } = new();
    public Vector3 SpawnPoint => Ship.Layout.Spawn.ToGodot();
    public Nest Nest { get; } = new();
    public Trinkets Trinkets { get; } = new();
    public Player Player { get; } = new();
    public DreadNode Dread { get; } = new() { Name = "Dread" };
    public Ambience Ambience { get; } = new();
    public Range Range { get; } = new();
    public TurretView Cannon { get; } = new();
    public CombatView Combat => _space.Combat;
    public int HostilesMarked => _hud.HostilesMarked;
    public Link Link { get; } = new() { Name = "Link" };
    public IReadOnlyList<Crate> Crates => _crates;
    public int SoundSkips => _sound.Skips;
    public float SpaceError => _space.Locate(Ship.Voyage.Goal.ToGodot()).DistanceTo(Ship.Voyage.Local(Ship.Voyage.Goal).ToGodot() + Ship.Layout.Pivot.ToGodot());
    public bool GateMarked => _hud.GateMarked;
    public SandboxPanel? Sandbox { get; private set; }
    public bool Plan => _schematic.Active;
    public bool Running { get; private set; }
    public string LastLine { get; private set; } = "";
    public int Shakes { get; private set; }
    private float _rattle;

    public override void _Ready()
    {
        Controls.Register();
        var arguments = OS.GetCmdlineUserArgs();
        if (arguments.FirstOrDefault() == Installer.Command)
        {
            var installer = new Installer();
            installer.Build(arguments);
            AddChild(installer);
            ProcessMode = ProcessModeEnum.Disabled;
            return;
        }
        var testing = arguments.Any(argument => argument.StartsWith("--check") || argument is "--shots" or "--dread-demo");
        Ship = new Ship(testing ? 7 : (int)(GD.Randi() & 0x7fffffff));
        Ship.Emergencies.Enabled = !testing;
        Ship.Dread.Enabled = !testing;
        BuildSpace();
        _space.Build(Ship);
        AddChild(_space);
        Cannon.Build(Ship);
        AddChild(Cannon);
        Cannon.Fired += () => _sound.Shot(Player.Gunning ? 0.9f : 0.35f, 58f);
        Combat.Burst += () => _sound.Impact(0.3f);
        Range.Build(this);
        AddChild(Range);
        Range.Fired += place => _sound.Shot(0.8f * Nearness(place), 165f);
        Dread.Build(this);
        AddChild(Dread);
        Ambience.Build(this);
        AddChild(Ambience);
        Nest.Build(this);
        AddChild(Nest);
        AddChild(Trinkets);
        Link.Build(this);
        AddChild(Link);
        Link.Closed += Leave;
        Player.Build(Ship, Link, SpawnPoint);
        Player.Controlled = false;
        AddChild(Player);
        BuildCargo();
        Fit();
        AddChild(_schematic);
        _schematic.CullMask = ~(SpaceView.SpaceLayer | HullView.HullLayer);
        AddChild(_lens);
        _hud.Build(Ship, Player, _space);
        AddChild(_hud);
        _map.Build(Ship, Player, Link, () => _crates.Where(crate => !crate.Lost).Select(crate => crate.GlobalPosition));
        _hud.AddChild(_map);
        _markers.Build(Ship, Player, _crates);
        _hud.AddChild(_markers);
        _hud.MoveChild(_markers, 0);
        Player.Sky = () => _space.Attitude;
        Player.Loose = () => _crates.Where(crate => !crate.Lost && crate.Holder == 0).Concat(Trinkets.Bodies);
        Player.Stepped += () => _sound.Step(0.8f);
        Player.Landed += strength => _sound.Step(1f + strength);
        AddChild(_sound);
        BuildMenu();
        Player.MakeCurrent();
        if (arguments.Contains("--check-dread") || arguments.Contains("--dread-demo"))
        {
            var probe = new DreadProbe();
            probe.Build(this);
            AddChild(probe);
        }
        else if (testing)
        {
            var probe = new Probe();
            probe.Build(this, arguments);
            AddChild(probe);
        }
    }

    public override void _ExitTree()
    {
        Shapes.Forget();
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    public void Begin()
    {
        Running = true;
        _menu.Visible = false;
        SetSchematic(false);
    }

    public void OpenSandbox()
    {
        Ship.StartSandbox();
        Swap(ShipLayout.Manta);
    }

    public void Swap(ShipLayout layout)
    {
        Ship.Refit(layout);
        Fit();
        Restart(true);
        Sandbox?.QueueFree();
        Sandbox = new SandboxPanel();
        Sandbox.Build(this);
        AddChild(Sandbox);
    }

    public void Fit()
    {
        if (_fitted == Ship.Layout)
        {
            return;
        }
        var first = _fitted is null;
        _fitted = Ship.Layout;
        if (!first)
        {
            Nest.Sync();
            Player.Respawn(SpawnPoint);
            Dread.Clear();
            Ambience.Fit();
            _space.Fit();
            foreach (var old in new Node3D[] { View, _hull })
            {
                RemoveChild(old);
                old.QueueFree();
            }
            View = new ShipView();
            _hull = new HullView();
        }
        _hull.Build(Ship);
        AddChild(_hull);
        AddChild(View);
        View.Build(Ship);
        View.Dimmer = Dread.LightFactor;
        View.Torn += node =>
        {
            Trinkets.Scatter(node.GlobalPosition, node.GlobalBasis.Y, Vector3.Zero);
            _sound.Impact(0.8f);
        };
        foreach (var door in View.Doors)
        {
            door.Moved += place => _sound.Door(Nearness(place));
        }
        Trinkets.Build(Ship);
        Cannon.Position = Ship.Layout.Turret.ToGodot();
        _schematic.Decks = Ship.Layout.Decks;
        foreach (var crate in _crates)
        {
            crate.ReturnHome();
        }
    }

    public void Joined()
    {
        foreach (var crate in _crates)
        {
            crate.BecomeMirror();
        }
        Player.Respawn(SpawnPoint);
        Begin();
    }

    public void SetSchematic(bool active)
    {
        _schematic.SetActive(active);
        Player.Controlled = !active;
        _environment.AmbientLightEnergy = active ? SchematicAmbient : CabinAmbient;
        Input.MouseMode = active ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        if (!active)
        {
            Player.MakeCurrent();
        }
    }

    public void Fulfil(RequestKind kind, int id)
    {
        switch (kind)
        {
            case RequestKind.Depart:
                Ship.Depart();
                break;
            case RequestKind.Dock:
                Ship.Dock();
                break;
            case RequestKind.Finish:
                Ship.Finish();
                break;
            case RequestKind.Door:
                Ship.ToggleDoor(id);
                break;
            case RequestKind.Gravity when Ship.Layout.Has((RoomId)id):
                Ship.TurnGravity((RoomId)id);
                break;
            case RequestKind.ShipGravity when Enum.IsDefined((GravityMode)id):
                Ship.TurnAllGravity((GravityMode)id);
                break;
            case RequestKind.Power:
                Ship.ResetPower();
                break;
            case RequestKind.Meteor:
                Ship.LaunchMeteor();
                break;
            case RequestKind.Creature:
                Ship.SummonCreature();
                break;
            case RequestKind.Hostile:
                if (Ship.LaunchHostile() is null)
                {
                    Link.Announce("Aqui ninguém me persegue. Só na viagem.");
                }
                break;
        }
    }

    public void Hear(string line)
    {
        LastLine = line;
        _hud.Say(line);
    }

    public void Feel(RoomId room, Vector3 jolt)
    {
        Shakes++;
        Player.Jolt(jolt);
        Trinkets.Kick(jolt);
        View.Kick(room, jolt);
        _sound.Impact(room == Player.Room ? 1f : 0.55f);
    }

    public void Struck(Vector3 push)
    {
        Player.Jolt(-push);
        Nest.Flash();
        _sound.Impact(0.7f);
    }

    public void Respawn()
    {
        Player.Respawn(SpawnPoint);
        View.Clean();
        Dread.Clear();
        Trinkets.ReturnHome();
    }

    public void Restart(bool forced = false)
    {
        if (!Link.Hosting || (!forced && Ship.Voyage.Stage != Stage.Delivered && !Ship.Crew.All(member => member.Down)))
        {
            return;
        }
        Ship.Restart((int)(GD.Randi() & 0x7fffffff));
        foreach (var crate in _crates)
        {
            crate.ReturnHome();
        }
        Link.RestartEveryone();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!Running)
        {
            return;
        }
        if (input.IsActionPressed(Controls.Schematic))
        {
            SetSchematic(!_schematic.Active);
        }
        else if (input.IsActionPressed(Controls.Sandbox))
        {
            Sandbox?.Toggle();
        }
        else if (input.IsActionPressed(Controls.Meteor))
        {
            Link.Request(RequestKind.Meteor, 0);
        }
        else if (input.IsActionPressed(Controls.Creature))
        {
            Link.Request(RequestKind.Creature, 0);
        }
        else if (input.IsActionPressed(Controls.Hostile))
        {
            Link.Request(RequestKind.Hostile, 0);
        }
        else if (input.IsActionPressed(Controls.RoomGravity) && Player.Room is { } here)
        {
            Link.Request(RequestKind.Gravity, (int)here);
        }
        else if (input.IsActionPressed(Controls.ShipGravity) && Player.Room is { } there)
        {
            Link.Request(RequestKind.ShipGravity, (int)Ship.After(Ship.Room(there).GravityMode));
        }
        else if (input.IsActionPressed(Controls.Release))
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        else if (input.IsActionPressed(Controls.Restart))
        {
            Restart();
        }
        else if (input is InputEventMouseButton { Pressed: true } && !_schematic.Active)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Running)
        {
            return;
        }
        if (Link.Hosting)
        {
            Direct((float)delta);
        }
        Rattle((float)delta);
        View.SyncBreaches();
        View.SyncFires();
        ShowWork(PlayerState.Of(Player));
        foreach (var avatar in Link.Avatars.Values)
        {
            ShowWork(avatar.State);
        }
    }

    public override void _Process(double delta)
    {
        View.ShowSchematic(_schematic.Active, _schematic.Deck);
        _hud.Visible = Running;
        Cannon.Held = Player.Gunning ? Player.Barrel : null;
        _hull.Canopy = Player.Piloting && !Player.Outside;
        _environment.VolumetricFogEnabled = !_schematic.Active && !Player.Seated;
        _map.Visible = !_schematic.Active && Sandbox is not { Opened: true };
        _markers.Visible = !_schematic.Active;
        _lens.Refresh(Player, Player.Room is { } here ? Ship.Room(here) : null, Running && !_schematic.Active, (float)delta);
        _hud.Refresh(Ship, Player, _schematic.Active, _crates.Count - Ship.CargoLost - Ship.CargoOnDock, Ship.CargoLost, _crates.Count, Link.Hosting);
        if (Player.Room is not { } id)
        {
            return;
        }
        _sound.Wind = Mathf.Clamp(Ship.WindAt(id, Player.GlobalPosition.ToSim()).Length() / 18f, 0f, 1f);
        _sound.Power = Ship.Powered ? 1f : 0f;
        _sound.Fire = Mathf.Clamp(Ship.Fires.Where(fire => fire.Room == id).Sum(fire => fire.Intensity), 0f, 1f);
        _sound.Alarm = Ship.ReactorHeat > 0.35f ? Ship.ReactorHeat : 0f;
        _sound.Welding = Player.Welding;
        _sound.Clutter = Mathf.Clamp(Trinkets.Restlessness * 0.5f, 0f, 1f);
        _sound.Engine = Ship.Working(SystemKind.Engine) ? Mathf.Abs(Ship.Voyage.Throttle) : 0f;
    }

    public void Watch(Avatar avatar) => avatar.Stepped += who => _sound.Step(0.8f * Nearness(who.GlobalPosition));

    private float Nearness(Vector3 place) => Mathf.Clamp(1f - Player.GlobalPosition.DistanceTo(place) / 14f, 0f, 1f);

    private void Direct(float delta)
    {
        foreach (var crate in _crates)
        {
            crate.Report();
        }
        Player.Crew.Position = Player.GlobalPosition.ToSim();
        var states = new Dictionary<int, PlayerState> { [Player.Peer] = PlayerState.Of(Player) };
        foreach (var avatar in Link.Avatars.Values)
        {
            states[avatar.Peer] = avatar.State;
            var member = Ship.AddCrew(avatar.Peer);
            member.Position = avatar.State.Position.ToSim();
            member.Room = Ship.Layout.RoomAt(member.Position.Value)?.Id;
        }
        foreach (var (peer, state) in states)
        {
            var member = Ship.AddCrew(peer);
            Ship.Work(member, state.Work, state.WorkTarget, delta);
            Ship.Carry(member, state.Carried);
        }
        Ship.Man(states.Where(pair => pair.Value.Stance == Stance.Pilot).Select(pair => pair.Key).ToArray());
        foreach (var happened in Ship.Step(delta))
        {
            React(happened);
        }
        MoveCrates(states, delta);
    }

    private void Rattle(float delta)
    {
        var strength = Ship.Voyage.Turbulence;
        _rattle -= delta * (0.4f + strength);
        if (strength < 0.1f || _rattle > 0f)
        {
            return;
        }
        _rattle = 0.5f + GD.Randf();
        var push = new Vector3(GD.Randf() - 0.5f, 0f, GD.Randf() - 0.5f) * strength;
        Trinkets.Kick(push);
        View.Kick(RoomId.Bridge, push);
        _sound.Impact(0.2f * strength);
    }

    private void ShowWork(PlayerState state)
    {
        if (state.Work == WorkKind.Weld && View.Breaches.TryGetValue(state.WorkTarget, out var node))
        {
            node.ShowWelding();
        }
        else if (state.Work == WorkKind.Extinguish && View.Fires.TryGetValue(state.WorkTarget, out var fire))
        {
            fire.ShowFoam();
        }
        else if (state.Work == WorkKind.Burn && Nest.Nodes.TryGetValue(state.WorkTarget, out var creature))
        {
            creature.ShowBurn();
        }
    }

    private void React(SimEvent happened)
    {
        if (happened is DreadStirred stirred)
        {
            Link.Stir(stirred.Cue);
        }
        Nest.React(happened);
        if (happened is MeteorImpact impact)
        {
            var jolt = impact.Jolt.ToGodot();
            foreach (var crate in _crates.Where(crate => !crate.Lost))
            {
                crate.LinearVelocity -= jolt;
            }
            Link.Shake(impact.Room, jolt);
        }
        if (happened is HullHit hit)
        {
            Link.Shake(hit.Room, hit.Jolt.ToGodot());
        }
        if (ShipVoice.Speak(happened, Ship.Layout, Ship.Working(SystemKind.Sensors)) is { } line)
        {
            Link.Announce(line);
        }
    }

    private void MoveCrates(Dictionary<int, PlayerState> states, float delta)
    {
        foreach (var crate in _crates)
        {
            var held = states.TryGetValue(crate.Holder, out var holder);
            crate.Follow(!held ? null : crate.Holder == Player.Peer ? Player : Link.Avatars[crate.Holder]);
            var position = crate.GlobalPosition.ToSim();
            if (crate.Lost)
            {
                continue;
            }
            if (held)
            {
                crate.LinearVelocity = ((holder.Hold - crate.GlobalPosition) * 14f).LimitLength(9f);
                crate.AngularVelocity = crate.AngularVelocity.MoveToward(Vector3.Zero, 12f * delta);
            }
            else if (Ship.Layout.RoomAt(position) is { } room)
            {
                var drag = Ship.DragAt(room.Id, position, crate.LinearVelocity.ToSim(), 1.05f * Crate.Dimensions.X * Crate.Dimensions.Y).ToGodot();
                var pull = Ship.GravityIn(room.Id) + Ship.DriftAt(room.Id, position);
                crate.ApplyCentralForce(pull.ToGodot() * crate.Mass + drag);
            }
        }
    }

    private void BuildMenu()
    {
        AddChild(_menu);
        _menu.Show(LastReason);
        LastReason = "";
        _menu.Alone += () =>
        {
            WakeUp("Você acordou. Eu nunca dormi.");
        };
        _menu.Hosted += name =>
        {
            var error = Link.Host(name, Link.DefaultPort);
            if (error != Error.Ok)
            {
                _menu.Show($"Não consegui abrir a porta {Link.DefaultPort} ({error}).");
                return;
            }
            WakeUp("Vocês acordaram. Eu nunca dormi.");
        };
        _menu.Joined += (name, address) =>
        {
            var error = Link.Join(name, address, Link.DefaultPort);
            _menu.Show(error == Error.Ok ? "Conectando..." : $"Endereço inválido ({error}).", error == Error.Ok);
        };
    }

    private void WakeUp(string line)
    {
        Begin();
        Hear(line);
        if (_menu.Sandbox)
        {
            OpenSandbox();
        }
    }

    private void Leave(string reason)
    {
        LastReason = reason;
        GetTree().ReloadCurrentScene();
    }

    public static string LastReason { get; private set; } = "";

    private void BuildCargo()
    {
        for (var i = 0; i < Ship.Cargo.Length; i++)
        {
            var crate = new Crate();
            crate.Build(Ship, i);
            AddChild(crate);
            _crates.Add(crate);
        }
    }

    private void BuildSpace()
    {
        _environment.BackgroundMode = Godot.Environment.BGMode.Color;
        _environment.BackgroundColor = new Color("020306");
        _environment.AmbientLightSource = Godot.Environment.AmbientSource.Color;
        _environment.AmbientLightColor = new Color("2c4240");
        _environment.AmbientLightEnergy = CabinAmbient;
        _environment.TonemapMode = Godot.Environment.ToneMapper.Aces;
        _environment.TonemapExposure = 1.15f;
        _environment.TonemapWhite = 5f;
        _environment.GlowEnabled = true;
        _environment.GlowIntensity = 0.8f;
        _environment.GlowBloom = 0.06f;
        _environment.GlowHdrThreshold = 0.9f;
        _environment.SsaoEnabled = true;
        _environment.SsaoRadius = 0.8f;
        _environment.SsaoIntensity = 3.2f;
        _environment.VolumetricFogEnabled = true;
        _environment.VolumetricFogDensity = 0.028f;
        _environment.VolumetricFogAlbedo = new Color("8a9a90");
        _environment.VolumetricFogLength = 28f;
        _environment.VolumetricFogAnisotropy = 0.35f;
        _environment.VolumetricFogAmbientInject = 0.15f;
        _environment.VolumetricFogSkyAffect = 0f;
        AddChild(new WorldEnvironment { Environment = _environment });
    }
}
