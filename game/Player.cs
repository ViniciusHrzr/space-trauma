using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Player : CharacterBody3D
{
    private const float WalkSpeed = 3.6f;
    private const float SprintSpeed = 5.6f;
    private const float FloatPush = 2.2f;
    private const float FloatSpeed = 3.5f;
    private const float JumpSpeed = 4.2f;
    private const float HeadHeight = 0.65f;
    private const float Reach = 2.6f;
    private const float WindArea = 0.7f;
    private const float WindGain = 2f;
    private const float Mass = 80f;
    private const float CrawlSpeed = 1.6f;
    public const float DeadZone = 0.07f;

    private static readonly Vector3 NoseEye = new(0f, ShipLayout.UpperFloor + 1.6f, -14.4f);
    private static readonly Vector3 ChaseOffset = new(0f, 10f, 42f);

    private readonly Node3D _head = new();
    private readonly Camera3D _camera = new();
    private readonly SpringArm3D _arm = new();
    private readonly SpotLight3D _lantern = new();
    private readonly Figure _figure = new();
    private readonly Hands _hands = new();
    private Ship _ship = null!;
    private Link _link = null!;
    private Crate? _carried;
    private RigidBody3D? _held;
    private RigidBody3D? _near;
    private bool _gripped;
    private float _carryTime;
    private float _throttle;
    private Vector2 _aim;
    private Vector2 _look;
    private Vector3 _sway;
    private bool _outside;
    private Vector3 _sight = Vector3.Forward;
    private float _reload;
    private int _displaced;
    private double _time;
    private float _pitch;
    private float _shake;
    private float _landing;
    private float _fall;
    private float _tilt;
    private bool _thirdPerson;
    private bool _anchored;

    public int Peer { get; private set; } = 1;
    public Crew Crew => _ship.AddCrew(Peer);
    public WorkKind Work { get; private set; }
    public int WorkTarget { get; private set; }
    public int CarriedCrate => _carried?.Id ?? -1;
    public Vector3 HoldPoint => _head.GlobalPosition - _head.GlobalBasis.Z * 1.25f - GlobalBasis.Y * 0.35f;
    public float Pitch => _pitch;
    public bool LanternOn => _lantern.Visible;
    public bool Controlled { get; set; } = true;
    public bool Distracted { get; set; }
    public bool Piloting { get; private set; }
    public bool Gunning { get; private set; }
    public bool Seated => Piloting || Gunning;
    public bool Armed { get; private set; }
    public int Rivets { get; private set; } = Tuning.RivetClip;
    public Vector3 Barrel => Turret.Reach((Sky().Inverse() * _sight).ToSim()).ToGodot();
    public Vector3 Muzzle => _thirdPerson ? _figure.Muzzle : _hands.Muzzle;
    public Func<Quaternion> Sky { get; set; } = () => Quaternion.Identity;
    public bool Outside => Piloting && _outside;
    public Vector2 Cursor => _aim;
    public bool MagneticBoots { get; private set; }
    public bool Grabbing { get; private set; }
    public bool Floating { get; private set; }
    public bool Climbing { get; private set; }
    public Stance Stance => Seated ? Stance.Pilot : Grabbing ? Stance.Hold : Climbing ? Stance.Climb : Floating ? Stance.Float : Stance.Stand;
    public Figure Figure => _figure;
    public Func<IEnumerable<RigidBody3D>> Loose { get; set; } = () => [];
    public bool Holding => _carried is not null || _held is not null;
    public event Action? Stepped;
    public event Action<float>? Landed;
    public bool Welding => Work is WorkKind.Weld or WorkKind.Repair or WorkKind.Burn;
    public GodotObject? Target { get; private set; }
    public RoomId? Room { get; private set; }

    public void Assign(int peer)
    {
        _ship.RemoveCrew(Peer);
        Peer = peer;
    }

    public void Respawn(Vector3 position)
    {
        Drop();
        Velocity = Vector3.Zero;
        GlobalTransform = new Transform3D(Basis.Identity, position);
        MagneticBoots = false;
        Piloting = false;
        Gunning = false;
        Armed = false;
        Rivets = Tuning.RivetClip;
        _reload = 0f;
        Work = WorkKind.None;
    }

    public void Build(Ship ship, Link link, Vector3 position)
    {
        _ship = ship;
        _link = link;
        Position = position;
        CollisionLayer = Shapes.PlayerLayer;
        CollisionMask = Shapes.Hard | Shapes.LooseLayer;
        FloorSnapLength = 0.25f;
        AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.75f } });
        AddChild(_figure);
        _figure.Stepped += () => Stepped?.Invoke();
        _head.Position = new Vector3(0f, HeadHeight, 0f);
        AddChild(_head);
        _arm.Position = new Vector3(0.4f, 0.15f, 0f);
        _arm.CollisionMask = Shapes.WorldLayer;
        _arm.Shape = new SphereShape3D { Radius = 0.15f };
        _arm.AddExcludedObject(GetRid());
        _head.AddChild(_arm);
        _camera.Fov = 78f;
        _camera.Near = 0.05f;
        _camera.Far = 40000f;
        _arm.AddChild(_camera);
        _camera.AddChild(_hands);
        _lantern.SpotRange = 16f;
        _lantern.SpotAngle = 32f;
        _lantern.LightEnergy = 3.5f;
        _lantern.LightColor = new Color("dfe9ff");
        _lantern.ShadowEnabled = true;
        _lantern.Position = new Vector3(0.2f, -0.1f, -0.3f);
        _head.AddChild(_lantern);
        ApplyView();
    }

    public void MakeCurrent() => _camera.MakeCurrent();

    public void LookAlong(Vector3 direction)
    {
        var up = GlobalBasis.Y;
        var level = (direction - up * direction.Dot(up)).Normalized();
        if (level.IsZeroApprox())
        {
            return;
        }
        GlobalBasis = new Basis(level.Cross(up), up, -level).Orthonormalized();
        _pitch = Mathf.Asin(Mathf.Clamp(direction.Normalized().Dot(up), -0.99f, 0.99f));
        _head.Rotation = new Vector3(_pitch, 0f, 0f);
    }

    public void Jolt(Vector3 change)
    {
        if (!_anchored)
        {
            Velocity -= change;
        }
        _shake = 1f;
    }

    public void ToggleBoots() => MagneticBoots = !MagneticBoots;

    public void SetThirdPerson(bool enabled)
    {
        _thirdPerson = enabled;
        ApplyView();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!Controlled || Crew.Down)
        {
            return;
        }
        if (input is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            if (Piloting)
            {
                Point(motion.Relative);
                return;
            }
            if (Gunning)
            {
                Sweep(motion.Relative);
                return;
            }
            RotateObjectLocal(Vector3.Up, -motion.Relative.X * 0.0025f);
            _pitch = Mathf.Clamp(_pitch - motion.Relative.Y * 0.0025f, -1.45f, 1.45f);
            _head.Rotation = new Vector3(_pitch, 0f, 0f);
        }
        else if (input.IsActionPressed(Controls.View) && Piloting)
        {
            _outside = !_outside;
        }
        else if (input.IsActionPressed(Controls.Weapon) && !Seated)
        {
            Armed = !Armed;
        }
        else if (input.IsActionPressed(Controls.View) && !Gunning)
        {
            SetThirdPerson(!_thirdPerson);
        }
        else if (input.IsActionPressed(Controls.Boots))
        {
            ToggleBoots();
        }
        else if (input.IsActionPressed(Controls.Lantern))
        {
            _lantern.Visible = !_lantern.Visible;
        }
        else if (input.IsActionPressed(Controls.Use))
        {
            Interact();
        }
    }

    public override void _Process(double delta)
    {
        _figure.Visible = !_camera.Current || Seated || (_thirdPerson && _arm.GetHitLength() > 1f);
        _hands.Visible = Controlled && _camera.Current && !_thirdPerson && !Crew.Down && !Seated;
        var local = GlobalBasis.Inverse() * Velocity;
        var motion = new Motion(local, Stance, Work != WorkKind.None, Holding, Crew.Down, _pitch, Armed && !Seated && !Holding);
        _figure.Animate(motion, (float)delta);
        _hands.Animate(motion, _figure.Phase, _figure.Stride, (float)delta);
        _landing = Mathf.MoveToward(_landing, 0f, (float)delta * 0.9f);
        _tilt = Mathf.Lerp(_tilt, -Mathf.Clamp(local.X / 5f, -1f, 1f) * 0.02f, Mathf.Min(1f, (float)delta * 6f));
        var bob = _thirdPerson ? 0.35f : 1f;
        var sway = new Vector3(Mathf.Sin(_figure.Phase) * 0.028f, -Mathf.Abs(Mathf.Cos(_figure.Phase)) * 0.045f, 0f) * (_figure.Stride * bob);
        _arm.Position = (_thirdPerson ? new Vector3(0.45f, 0.2f, 0f) : Vector3.Zero) + sway + Vector3.Down * _landing;
        _camera.Rotation = new Vector3(0f, 0f, _tilt + Mathf.Sin(_figure.Phase) * 0.004f * _figure.Stride);
        _camera.Fov = Mathf.Lerp(_camera.Fov, 78f + 6f * Mathf.Clamp(_figure.Stride - 1f, 0f, 0.6f), Mathf.Min(1f, (float)delta * 5f));
        _shake = Mathf.Max(0f, _shake - (float)delta * 1.4f);
        var strength = _shake * _shake * 0.12f;
        _time += delta;
        var rough = _ship.Voyage.Turbulence * 0.03f;
        var beat = (float)_time;
        _camera.HOffset = (GD.Randf() - 0.5f) * strength + (Mathf.Sin(beat * 23f) + Mathf.Sin(beat * 37f + 1f)) * 0.5f * rough;
        _camera.VOffset = (GD.Randf() - 0.5f) * strength + (Mathf.Sin(beat * 29f + 2f) + Mathf.Sin(beat * 41f)) * 0.5f * rough;
        _camera.TopLevel = Seated;
        if (Piloting)
        {
            PlaceFlightCamera((float)delta, rough + strength * 0.5f);
        }
        else if (Gunning)
        {
            PlaceGunCamera((float)delta);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        var step = (float)delta;
        Room = ShipLayout.RoomAt(GlobalPosition.ToSim())?.Id ?? Room;
        Crew.Room = Room;
        var present = Controlled && !Crew.Down;
        Piloting = Piloting && !Crew.Down && NearHelm();
        Gunning = Gunning && !Crew.Down && GlobalPosition.DistanceTo(ShipLayout.GunSeat.ToGodot()) < 3.2f;
        if (Gunning)
        {
            Gun(present && !Distracted && Input.IsActionPressed(Controls.Weld));
        }
        if (Piloting && present)
        {
            Pilot(step);
        }
        else if (Piloting && Engine.GetPhysicsFrames() % 4 == 0)
        {
            _link.Steer(_throttle, Vector3.Zero);
        }
        var active = present && !Seated;
        var gravity = Room is { } room ? _ship.GravityIn(room).ToGodot() : Vector3.Zero;
        var wind = WindAcceleration();
        Grip(active);
        var steady = IsOnFloor() && !gravity.IsZeroApprox() && wind.Length() < 1f;
        Grabbing = active && !steady && !Holding && Input.IsActionPressed(Controls.Grab) && NearSurface();
        Climbing = active && !Grabbing && OnLadder();
        var surface = MagneticBoots && gravity.IsZeroApprox() ? BootSurface() : null;
        Floating = gravity.IsZeroApprox() && surface is null && !Climbing;
        _anchored = Grabbing || (MagneticBoots && !Floating);
        var up = surface ?? (gravity.IsZeroApprox() ? GlobalBasis.Y : -gravity.Normalized());
        Align(up, step);
        UpDirection = up;
        var move = active
            ? Input.GetVector(Controls.Left, Controls.Right, Controls.Forward, Controls.Back)
            : Vector2.Zero;
        if (Grabbing)
        {
            Velocity = Velocity.MoveToward(Crawl(move), 30f * step);
        }
        else if (Seated && Floating)
        {
            Velocity = Velocity.MoveToward(Vector3.Zero, 8f * step);
        }
        else if (Climbing)
        {
            Climb(move);
        }
        else if (Floating)
        {
            Float(move, wind, active, step);
        }
        else
        {
            Walk(move, gravity, surface, wind, active, step);
        }
        MotionMode = Floating || Climbing ? MotionModeEnum.Floating : MotionModeEnum.Grounded;
        _fall = -Velocity.Dot(UpDirection);
        var airborne = !IsOnFloor();
        MoveAndSlide();
        if (airborne && IsOnFloor() && !Climbing && _fall > 2.2f)
        {
            _landing = Mathf.Min(0.3f, _fall * 0.035f);
            Landed?.Invoke(Mathf.Clamp(_fall / 7f, 0.3f, 1f));
        }
        PushLoose();
        FindTarget();
        ChooseWork(active);
        Fire(active, step);
        CheckCarry(step);
        MoveHeld();
    }

    private Vector3 Crawl(Vector2 move)
    {
        var look = _head.GlobalBasis;
        var lift = GlobalBasis.Y * Input.GetAxis(Controls.Sink, Controls.Rise);
        return (look.X * move.X + look.Z * move.Y + lift).LimitLength() * CrawlSpeed;
    }

    private void Grip(bool active)
    {
        if (active && !Holding && Input.IsActionJustPressed(Controls.Grab) && _near is { } body && IsInstanceValid(body))
        {
            Take(body);
            _gripped = true;
        }
        else if (_gripped && (!active || !Input.IsActionPressed(Controls.Grab)))
        {
            Drop();
        }
    }

    private void Take(RigidBody3D body)
    {
        AddCollisionExceptionWith(body);
        if (body is Crate crate)
        {
            _carried = crate;
            _carryTime = 0f;
            return;
        }
        _held = body;
        body.AddCollisionExceptionWith(this);
    }

    private void Drop()
    {
        _gripped = false;
        if (_carried is not null)
        {
            RemoveCollisionExceptionWith(_carried);
            _carried = null;
        }
        if (_held is not null && IsInstanceValid(_held))
        {
            RemoveCollisionExceptionWith(_held);
            _held.RemoveCollisionExceptionWith(this);
        }
        _held = null;
    }

    private void MoveHeld()
    {
        if (_held is null)
        {
            return;
        }
        if (!IsInstanceValid(_held) || _held.Freeze || Crew.Down || _held.GlobalPosition.DistanceTo(HoldPoint) > 3f)
        {
            Drop();
            return;
        }
        _held.LinearVelocity = ((HoldPoint - _held.GlobalPosition) * 14f).LimitLength(9f) + Velocity;
        _held.AngularVelocity *= 0.85f;
    }

    private void Walk(Vector2 move, Vector3 gravity, Vector3? surface, Vector3 wind, bool active, float step)
    {
        var up = UpDirection;
        var vertical = Velocity.Dot(up);
        var flat = Velocity - up * vertical;
        var speed = Input.IsActionPressed(Controls.Sprint) && active ? SprintSpeed : WalkSpeed;
        if (_carried is not null)
        {
            speed *= 0.7f;
        }
        if (MagneticBoots)
        {
            speed *= 0.65f;
        }
        var wish = (GlobalBasis.X * move.X + GlobalBasis.Z * move.Y).Slide(up) * speed;
        var grounded = IsOnFloor() || surface is not null;
        flat = flat.MoveToward(wish, (grounded ? 28f : 5f) * step);
        if (!MagneticBoots)
        {
            flat += wind.Slide(up) * (grounded ? 1.6f : 1f) * step;
        }
        vertical = surface is not null ? -2f : vertical + (-gravity.Length() + wind.Dot(up)) * step;
        if (active && grounded && Input.IsActionJustPressed(Controls.Rise))
        {
            if (surface is not null)
            {
                MagneticBoots = false;
            }
            vertical = surface is not null ? 2f : JumpSpeed;
        }
        Velocity = flat + up * vertical;
    }

    private void Float(Vector2 move, Vector3 wind, bool active, float step)
    {
        var look = _head.GlobalBasis;
        var wish = look.X * move.X + look.Z * move.Y;
        if (active)
        {
            wish += look.Y * Input.GetAxis(Controls.Sink, Controls.Rise);
            RotateObjectLocal(Vector3.Forward, Input.GetAxis(Controls.RollLeft, Controls.RollRight) * 1.6f * step);
        }
        var next = Velocity + wish.LimitLength() * FloatPush * step;
        if (next.Length() <= Mathf.Max(FloatSpeed, Velocity.Length()))
        {
            Velocity = next;
        }
        var drift = Room is { } here ? _ship.DriftAt(here, GlobalPosition.ToSim()).ToGodot() * 0.4f : Vector3.Zero;
        Velocity += (wind + drift) * step;
    }

    private bool NearHelm() =>
        GlobalPosition.DistanceTo(_ship.Find(SystemKind.Helm).Def.Position.ToGodot()) < 3.2f;

    private void Point(Vector2 relative)
    {
        if (Input.IsActionPressed(Controls.Grab))
        {
            _look -= relative * 0.0025f;
            _look.Y = Mathf.Clamp(_look.Y, -1.3f, 1.3f);
            return;
        }
        _aim = (_aim + relative * 0.0035f).LimitLength();
    }

    private void Sweep(Vector2 relative)
    {
        var local = Barrel;
        var turn = relative * (0.0025f * _camera.Fov / 75f);
        var yaw = Mathf.Atan2(-local.X, -local.Z) - turn.X;
        var pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(local.Y, -1f, 1f)) - turn.Y, Tuning.CannonLowest, Tuning.CannonHighest);
        _sight = Sky() * (Basis.FromEuler(new Vector3(pitch, yaw, 0f)) * Vector3.Forward);
    }

    public void AimAt(Vector3 direction) => _sight = Sky() * direction.Normalized();

    private void PlaceGunCamera(float step)
    {
        var local = Barrel;
        var frame = Basis.FromEuler(new Vector3(Mathf.Asin(Mathf.Clamp(local.Y, -1f, 1f)), Mathf.Atan2(-local.X, -local.Z), 0f));
        _camera.Fov = Mathf.Lerp(_camera.Fov, Input.IsActionPressed(Controls.Grab) && Controlled ? 34f : 75f, Mathf.Min(1f, step * 10f));
        _camera.GlobalTransform = new Transform3D(frame, ShipLayout.Turret.ToGodot());
    }

    private void Gun(bool firing)
    {
        if (Engine.GetPhysicsFrames() % 4 == 0)
        {
            _link.Aim(Sky() * Barrel, firing);
        }
        var gunner = _ship.Turret.Gunner;
        _displaced = gunner != 0 && gunner != Peer ? _displaced + 1 : 0;
        if (_displaced > 30)
        {
            Gunning = false;
        }
    }

    private void Fire(bool active, float step)
    {
        _reload = Mathf.Max(0f, _reload - step);
        if (Rivets == 0 && _reload <= 0f)
        {
            Rivets = Tuning.RivetClip;
        }
        if (!active || !Armed || Holding || Distracted || _reload > 0f || !Input.IsActionPressed(Controls.Weld))
        {
            return;
        }
        Rivets--;
        _reload = Rivets == 0 ? Tuning.RivetClipSeconds : Tuning.RivetReload;
        var from = _head.GlobalPosition;
        var aim = Aim(from);
        _link.Shoot(from, aim);
        if (Floating && !_anchored)
        {
            Velocity -= aim * Tuning.RivetRecoil;
        }
    }

    public void Kick()
    {
        _hands.Kick();
        _figure.Kick();
    }

    private void PlaceFlightCamera(float step, float tremble)
    {
        if (!Input.IsActionPressed(Controls.Grab))
        {
            _look = _look.Lerp(Vector2.Zero, Mathf.Min(1f, step * 6f));
        }
        var spin = _ship.Voyage.Stage == Stage.Travel ? _ship.Voyage.Spin.ToGodot() : Vector3.Zero;
        _sway = _sway.Lerp(spin * 0.2f, 1f - Mathf.Exp(-step * 5f));
        var shudder = new Vector3(Mathf.Sin((float)_time * 31f), Mathf.Sin((float)_time * 26f + 1f), Mathf.Sin((float)_time * 19f + 2f)) * (tremble * 0.25f);
        var look = Basis.FromEuler(new Vector3(_look.Y, _look.X, 0f) + shudder);
        _camera.Fov = 75f;
        if (!_outside)
        {
            _camera.GlobalTransform = new Transform3D(look, NoseEye);
            return;
        }
        var frame = Basis.FromEuler(-_sway) * look;
        _camera.GlobalTransform = new Transform3D(frame * new Basis(Vector3.Right, -0.1f), ShipLayout.Pivot.ToGodot() + frame * ChaseOffset);
    }

    private void Pilot(float step)
    {
        _throttle = Mathf.Clamp(_throttle + Input.GetAxis(Controls.Back, Controls.Forward) * 0.8f * step, -0.4f, 1f);
        if (Input.IsActionJustPressed(Controls.Halt))
        {
            _throttle = 0f;
            _aim = Vector2.Zero;
        }
        if (Input.IsActionJustPressed(Controls.Rise))
        {
            _link.Request(_ship.Voyage.Stage == Stage.Loading ? RequestKind.Depart : RequestKind.Dock, 0);
        }
        if (Engine.GetPhysicsFrames() % 4 == 0)
        {
            _link.Steer(_throttle, Stick());
        }
        var pilot = _ship.Voyage.Pilot;
        _displaced = pilot != 0 && pilot != Peer ? _displaced + 1 : 0;
        if (_displaced > 30)
        {
            Piloting = false;
        }
    }

    private Vector3 Stick()
    {
        var strength = Mathf.Max(0f, _aim.Length() - DeadZone) / (1f - DeadZone);
        var aim = _aim.Normalized() * Mathf.Pow(strength, 1.4f);
        var roll = Input.GetAxis(Controls.Right, Controls.Left) + Input.GetAxis(Controls.RollRight, Controls.RollLeft);
        return new Vector3(-aim.Y, -aim.X, Mathf.Clamp(roll, -1f, 1f));
    }

    private void Climb(Vector2 move)
    {
        var direction = _pitch < -0.6f ? -1f : 1f;
        var lift = -move.Y * direction * 2.6f;
        var feet = FeetHeight;
        var atTop = feet > ShipLayout.UpperFloor - 0.05f;
        var leaving = (atTop && lift >= 0f) || (feet < ShipLayout.LowerFloor + 0.1f && lift < 0f);
        if (atTop && lift > 0f)
        {
            lift = feet < ShipLayout.UpperFloor + 0.12f ? 0.8f : 0f;
        }
        var flat = GlobalBasis.X * move.X + (leaving ? GlobalBasis.Z * move.Y : Vector3.Zero);
        Velocity = flat.Slide(Vector3.Up) * 2f + Vector3.Up * lift;
    }

    private float FeetHeight => GlobalPosition.Y - 0.875f;

    private bool OnLadder()
    {
        if (FeetHeight > ShipLayout.UpperFloor + 0.3f || Room is null || _ship.GravityIn(Room.Value).Y >= 0f)
        {
            return false;
        }
        return _ship.Doors.Any(door => door.Def.IsHatch &&
            (door.Open || GlobalPosition.Y + 0.875f < ShipLayout.LowerCeiling - 0.05f) &&
            Mathf.Abs(GlobalPosition.X - door.Def.Center.X) < 0.75f &&
            Mathf.Abs(GlobalPosition.Z - door.Def.Center.Z) < 0.75f);
    }

    private Vector3 WindAcceleration()
    {
        if (Room is not { } id)
        {
            return Vector3.Zero;
        }
        var wind = _ship.WindAt(id, GlobalPosition.ToSim()).ToGodot() - Velocity;
        if (_ship.WindAt(id, GlobalPosition.ToSim()).Length() < 0.5f)
        {
            return Vector3.Zero;
        }
        return wind * (wind.Length() * 0.5f * _ship.Room(id).Density * WindArea * WindGain / Mass);
    }

    private bool NearSurface()
    {
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = new SphereShape3D { Radius = 1.05f },
            Transform = GlobalTransform,
            CollisionMask = Shapes.Hard
        };
        return GetWorld3D().DirectSpaceState.IntersectShape(query, 1).Count > 0;
    }

    private Vector3? BootSurface()
    {
        var from = GlobalPosition;
        var query = PhysicsRayQueryParameters3D.Create(from, from - GlobalBasis.Y * 1.7f, Shapes.Hard);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count > 0 ? hit["normal"].AsVector3() : null;
    }

    private void Align(Vector3 up, float step)
    {
        var current = GlobalBasis.Y;
        var angle = current.AngleTo(up);
        if (angle < 0.001f)
        {
            return;
        }
        var axis = current.Cross(up);
        axis = axis.LengthSquared() < 0.0001f ? GlobalBasis.Z : axis.Normalized();
        GlobalBasis = (new Basis(axis, Mathf.Min(angle, 5f * step)) * GlobalBasis).Orthonormalized();
    }

    private void FindTarget()
    {
        var from = _head.GlobalPosition;
        var aim = Aim(from);
        _near = Nearest(from, aim);
        var query = PhysicsRayQueryParameters3D.Create(from, from + aim * Reach, Shapes.WorldLayer | Shapes.TargetLayer);
        query.CollideWithAreas = true;
        query.Exclude = _carried is null ? [GetRid()] : [GetRid(), _carried.GetRid()];
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        Target = hit.Count > 0 ? hit["collider"].AsGodotObject() : null;
        if (_near is not null && Target is not (DoorNode or MachineNode or BreachNode or FireNode or ConsoleNode or GunStation or Crate or Avatar))
        {
            Target = _near;
        }
    }

    private Vector3 Aim(Vector3 from)
    {
        var forward = -_head.GlobalBasis.Z;
        if (!_thirdPerson)
        {
            return forward;
        }
        var start = _camera.GlobalPosition + forward * (from - _camera.GlobalPosition).Dot(forward);
        var query = PhysicsRayQueryParameters3D.Create(start, start + forward * 6f, Shapes.WorldLayer | Shapes.TargetLayer);
        query.CollideWithAreas = true;
        query.Exclude = [GetRid()];
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        var point = hit.Count > 0 ? hit["position"].AsVector3() : start + forward * 6f;
        return (point - from).Normalized();
    }

    private RigidBody3D? Nearest(Vector3 from, Vector3 aim)
    {
        RigidBody3D? best = null;
        var least = 0.5f;
        foreach (var body in Loose())
        {
            var offset = body.GlobalPosition - from;
            if (offset.Length() > Reach || body == _carried)
            {
                continue;
            }
            var angle = aim.AngleTo(offset) * (body is Crate ? 0.7f : 1f);
            if (angle >= least)
            {
                continue;
            }
            var query = PhysicsRayQueryParameters3D.Create(from, body.GlobalPosition, Shapes.WorldLayer);
            if (GetWorld3D().DirectSpaceState.IntersectRay(query).Count == 0)
            {
                least = angle;
                best = body;
            }
        }
        return best;
    }

    public void Interact()
    {
        if (Seated)
        {
            Piloting = false;
            Gunning = false;
            return;
        }
        if (Holding)
        {
            Drop();
            return;
        }
        switch (Target)
        {
            case DoorNode door:
                _link.Request(RequestKind.Door, door.Door.Def.Id);
                break;
            case Crate { Holder: 0 } crate:
                Take(crate);
                break;
            case MachineNode { System: { Def.Kind: SystemKind.Helm, Integrity: > 0.25f } }:
                if (_ship.Voyage.Pilot != 0 && _ship.Voyage.Pilot != Peer)
                {
                    break;
                }
                Piloting = true;
                _outside = false;
                _displaced = 0;
                _throttle = _ship.Voyage.Throttle;
                (_aim, _look, _sway) = (Vector2.Zero, Vector2.Zero, Vector3.Zero);
                break;
            case GunStation when _ship.Turret.Gunner == 0 || _ship.Turret.Gunner == Peer:
                Gunning = true;
                _displaced = 0;
                _sight = Sky() * Vector3.Forward;
                break;
            case ConsoleNode:
                _link.Request(RequestKind.Finish, 0);
                break;
            case MachineNode { System.Def.Kind: SystemKind.Reactor } when _ship.Tripped:
                _link.Request(RequestKind.Power, 0);
                break;
            case MachineNode { System: { Def.Kind: SystemKind.Gravity, Integrity: > 0.95f } system }:
                _link.Request(RequestKind.Gravity, (int)system.Def.Room);
                break;
        }
    }

    private void ChooseWork(bool active)
    {
        Work = WorkKind.None;
        if (!active || Armed || Distracted || !Input.IsActionPressed(Controls.Weld))
        {
            return;
        }
        (Work, WorkTarget) = Target switch
        {
            BreachNode breach => (WorkKind.Weld, breach.Breach.Id),
            MachineNode { System.Integrity: < 1f } machine => (WorkKind.Repair, machine.Index),
            CreatureNode { Creature.Alive: true } creature => (WorkKind.Burn, creature.Creature.Id),
            FireNode fire => (WorkKind.Extinguish, fire.Fire.Id),
            Avatar avatar when _ship.FindCrew(avatar.Peer) is { Down: true } => (WorkKind.Revive, avatar.Peer),
            _ => (WorkKind.None, 0)
        };
    }

    private void CheckCarry(float step)
    {
        if (_carried is null)
        {
            return;
        }
        _carryTime += step;
        var refused = _carryTime > 0.6f && _carried.Holder != Peer;
        if (refused || Crew.Down || _carried.Lost || HoldPoint.DistanceTo(_carried.GlobalPosition) > 2.6f)
        {
            Drop();
        }
    }

    private void PushLoose()
    {
        for (var i = 0; i < GetSlideCollisionCount(); i++)
        {
            var hit = GetSlideCollision(i);
            if (hit.GetCollider() is Crate { Freeze: false } crate)
            {
                crate.ApplyCentralImpulse(-hit.GetNormal() * 2.5f);
            }
        }
    }

    private void ApplyView()
    {
        _arm.SpringLength = _thirdPerson ? 2.4f : 0f;
    }
}
