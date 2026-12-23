using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Main : Node3D
{
    private const float CabinAmbient = 0.35f;
    private const float SchematicAmbient = 4f;

    private const float WorkReach = 3.6f;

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
    public int MarkersShown => _markers.Shown;
    public int LostCrates => _crates.Count(crate => crate.Lost);
    public int CratesOnDock => _crates.Count(crate => !crate.Lost && Ship.Layout.Room(RoomId.Dock).Contains(crate.GlobalPosition.ToSim(), 0.1f));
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
            crate.Settle(Ship.Layout.DockSpots[crate.Id].ToGodot());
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
                Ship.Finish(CratesOnDock);
                break;
            case RequestKind.Door when id == ShipLayout.DockDoor && !Ship.Voyage.Docked:
                break;
            case RequestKind.Door when id >= 0 && id < Ship.Doors.Length:
                Ship.Doors[id].Open = !Ship.Doors[id].Open;
                break;
            case RequestKind.Gravity when (RoomId)id != RoomId.Dock && Ship.Layout.Has((RoomId)id):
                Ship.TurnGravity((RoomId)id);
                break;
            case RequestKind.RoomGravity when Ship.Layout.Has((RoomId)id):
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
            Link.Request(RequestKind.RoomGravity, (int)here);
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
        _hud.Refresh(Ship, Player, _schematic.Active, _crates.Count - LostCrates - CratesOnDock, LostCrates, _crates.Count, Link.Hosting);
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
        Player.Crew.Position = Player.GlobalPosition.ToSim();
        Assist(1, PlayerState.Of(Player), delta);
        foreach (var avatar in Link.Avatars.Values)
        {
            var member = Ship.AddCrew(avatar.Peer);
            member.Position = avatar.GlobalPosition.ToSim();
            member.Room = Ship.Layout.RoomAt(member.Position.Value)?.Id;
            Assist(avatar.Peer, avatar.State, delta);
        }
        ChoosePilot();
        ChooseGunner();
        foreach (var happened in Ship.Step(delta))
        {
            React(happened);
        }
        MoveCrates(delta);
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

    private void ChoosePilot()
    {
        var current = Ship.Voyage.Pilot;
        Ship.SetPilot(Steering(current) ? current : Link.Avatars.Keys.Prepend(1).FirstOrDefault(Steering));
    }

    private void ChooseGunner()
    {
        var current = Ship.Turret.Gunner;
        Ship.SetGunner(Shooting(current) ? current : Link.Avatars.Keys.Prepend(1).FirstOrDefault(Shooting));
    }

    private bool Shooting(int peer) =>
        HolderState(peer) is { Stance: Stance.Pilot } state && state.Position.DistanceTo(Ship.Layout.GunSeat.ToGodot()) < WorkReach;

    private bool Steering(int peer) =>
        HolderState(peer) is { Stance: Stance.Pilot } state && AtHelm(state.Position);

    private void Assist(int peer, PlayerState state, float delta)
    {
        if (Ship.AddCrew(peer).Down)
        {
            return;
        }
        switch (state.Work)
        {
            case WorkKind.Weld when Ship.Breaches.FirstOrDefault(breach => breach.Id == state.WorkTarget) is { } breach
                                    && breach.Position.ToGodot().DistanceTo(state.Position) < WorkReach:
                Ship.Weld(breach, delta);
                break;
            case WorkKind.Repair when state.WorkTarget >= 0 && state.WorkTarget < Ship.Systems.Length
                                      && Ship.Systems[state.WorkTarget] is var system
                                      && system.Def.Position.ToGodot().DistanceTo(state.Position) < WorkReach + 1f:
                Ship.Repair(system, delta);
                break;
            case WorkKind.Extinguish when Ship.Fires.FirstOrDefault(fire => fire.Id == state.WorkTarget) is { } fire
                                          && fire.Position.ToGodot().DistanceTo(state.Position) < WorkReach:
                Ship.Extinguish(fire, delta);
                break;
            case WorkKind.Burn when Ship.Creatures.FirstOrDefault(creature => creature.Id == state.WorkTarget) is { } creature
                                    && creature.Position.ToGodot().DistanceTo(state.Position) < WorkReach:
                Ship.Burn(creature, delta);
                break;
            case WorkKind.Revive when PlaceOf(state.WorkTarget) is { } place && place.DistanceTo(state.Position) < WorkReach:
                Ship.Revive(Ship.AddCrew(state.WorkTarget), delta);
                break;
        }
    }

    public bool AtHelm(Vector3 place) =>
        place.DistanceTo(Ship.Find(SystemKind.Helm).Def.Position.ToGodot()) < WorkReach;

    private Vector3? PlaceOf(int peer) =>
        peer == 1 ? Player.GlobalPosition
        : Link.Avatars.TryGetValue(peer, out var avatar) ? avatar.GlobalPosition
        : null;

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
            Dread.Announce(stirred.Cue);
        }
        Nest.React(happened);
        if (happened is Departed)
        {
            foreach (var crate in _crates.Where(crate => !crate.Lost && Ship.Layout.Room(RoomId.Dock).Contains(crate.GlobalPosition.ToSim(), 0.1f)))
            {
                crate.SetLost(true);
            }
        }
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

    private PlayerState? HolderState(int peer)
    {
        if (peer == 0 || Ship.FindCrew(peer) is not { Down: false })
        {
            return null;
        }
        return peer == 1 ? PlayerState.Of(Player)
            : Link.Avatars.TryGetValue(peer, out var avatar) ? avatar.State
            : null;
    }

    private void AssignHolders()
    {
        foreach (var crate in _crates)
        {
            if (crate.Holder != 0 && HolderState(crate.Holder)?.Carried != crate.Id)
            {
                Release(crate);
            }
        }
        foreach (var peer in Link.Avatars.Keys.Prepend(1))
        {
            if (HolderState(peer) is not { Carried: >= 0 } state || state.Carried >= _crates.Count)
            {
                continue;
            }
            var crate = _crates[state.Carried];
            if (crate.Holder == 0 && !crate.Lost && _crates.All(other => other.Holder != peer) &&
                crate.GlobalPosition.DistanceTo(state.Position) < WorkReach)
            {
                crate.Holder = peer;
                crate.AddCollisionExceptionWith(BodyOf(peer));
            }
        }
    }

    private void Release(Crate crate)
    {
        if (BodyOf(crate.Holder) is { } body)
        {
            crate.RemoveCollisionExceptionWith(body);
        }
        crate.Holder = 0;
    }

    private PhysicsBody3D? BodyOf(int peer) => peer == 1 ? Player : Link.Avatars.GetValueOrDefault(peer);

    private void MoveCrates(float delta)
    {
        AssignHolders();
        foreach (var crate in _crates.Where(crate => !crate.Lost))
        {
            if (HolderState(crate.Holder) is { } holder)
            {
                var offset = holder.Hold - crate.GlobalPosition;
                crate.LinearVelocity = (offset * 14f).LimitLength(9f);
                crate.AngularVelocity = crate.AngularVelocity.MoveToward(Vector3.Zero, 12f * delta);
                continue;
            }
            var position = crate.GlobalPosition.ToSim();
            if (Ship.Layout.RoomAt(position) is not { } def)
            {
                crate.SetLost(true);
                continue;
            }
            var room = Ship.Room(def.Id);
            if (Ship.Breaches.Any(breach => Swallows(breach, room, position)))
            {
                crate.SetLost(true);
                continue;
            }
            var wind = Ship.WindAt(def.Id, position).ToGodot();
            var relative = wind - crate.LinearVelocity;
            var drag = wind.Length() < 0.5f
                ? Vector3.Zero
                : relative * (relative.Length() * 0.5f * room.Density * 1.05f * Crate.Dimensions.X * Crate.Dimensions.Y);
            var drift = Ship.DriftAt(def.Id, position).ToGodot();
            crate.ApplyCentralForce((Ship.GravityIn(def.Id).ToGodot() + drift) * crate.Mass + drag);
        }
    }

    private void BuildMenu()
    {
        AddChild(_menu);
        _menu.Show(LastReason);
        LastReason = "";
        _menu.Alone += () =>
        {
            Begin();
            Hear("Você acordou. Eu nunca dormi.");
            if (_menu.Sandbox)
            {
                OpenSandbox();
            }
        };
        _menu.Hosted += name =>
        {
            var error = Link.Host(name, Link.DefaultPort);
            if (error != Error.Ok)
            {
                _menu.Show($"Não consegui abrir a porta {Link.DefaultPort} ({error}).");
                return;
            }
            Begin();
            Hear("Vocês acordaram. Eu nunca dormi.");
            if (_menu.Sandbox)
            {
                OpenSandbox();
            }
        };
        _menu.Joined += (name, address) =>
        {
            var error = Link.Join(name, address, Link.DefaultPort);
            _menu.Show(error == Error.Ok ? "Conectando..." : $"Endereço inválido ({error}).", error == Error.Ok);
        };
    }

    private void Leave(string reason)
    {
        LastReason = reason;
        GetTree().ReloadCurrentScene();
    }

    public static string LastReason { get; private set; } = "";

    private static bool Swallows(Breach breach, Room room, System.Numerics.Vector3 position) =>
        breach.Room == room.Def.Id &&
        breach.WeldProgress < 0.5f &&
        room.Pressure > 8_000f &&
        System.Numerics.Vector3.Distance(breach.Position, position) < breach.Radius + 0.35f;

    private void BuildCargo()
    {
        for (var i = 0; i < 10; i++)
        {
            var crate = new Crate();
            crate.Build(i, Ship.Layout.DockSpots[i].ToGodot());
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
