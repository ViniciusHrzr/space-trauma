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

    private readonly Node3D _head = new();
    private readonly Camera3D _camera = new();
    private readonly SpringArm3D _arm = new();
    private readonly SpotLight3D _lantern = new();
    private readonly Node3D _figure = new();
    private Ship _ship = null!;
    private Crate? _carried;
    private float _pitch;
    private float _shake;
    private bool _thirdPerson = true;
    private bool _anchored;

    public Crew Crew { get; private set; } = null!;
    public bool Controlled { get; set; } = true;
    public bool MagneticBoots { get; private set; }
    public bool Grabbing { get; private set; }
    public bool Floating { get; private set; }
    public bool Climbing { get; private set; }
    public bool Welding { get; private set; }
    public GodotObject? Target { get; private set; }
    public RoomId? Room { get; private set; }

    public void Build(Ship ship, Vector3 position)
    {
        _ship = ship;
        Crew = ship.AddCrew();
        Position = position;
        CollisionLayer = Shapes.PlayerLayer;
        CollisionMask = Shapes.WorldLayer | Shapes.LooseLayer;
        FloorSnapLength = 0.25f;
        AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.75f } });
        BuildFigure();
        _head.Position = new Vector3(0f, HeadHeight, 0f);
        AddChild(_head);
        _arm.Position = new Vector3(0.4f, 0.15f, 0f);
        _arm.CollisionMask = Shapes.WorldLayer;
        _arm.Shape = new SphereShape3D { Radius = 0.15f };
        _arm.AddExcludedObject(GetRid());
        _head.AddChild(_arm);
        _camera.Fov = 78f;
        _camera.Near = 0.05f;
        _arm.AddChild(_camera);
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
            RotateObjectLocal(Vector3.Up, -motion.Relative.X * 0.0025f);
            _pitch = Mathf.Clamp(_pitch - motion.Relative.Y * 0.0025f, -1.45f, 1.45f);
            _head.Rotation = new Vector3(_pitch, 0f, 0f);
        }
        else if (input.IsActionPressed(Controls.View))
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
        _figure.Visible = !Controlled || (_thirdPerson && _arm.GetHitLength() > 1f);
        _shake = Mathf.Max(0f, _shake - (float)delta * 1.4f);
        var strength = _shake * _shake * 0.12f;
        _camera.HOffset = (GD.Randf() - 0.5f) * strength;
        _camera.VOffset = (GD.Randf() - 0.5f) * strength;
    }

    public override void _PhysicsProcess(double delta)
    {
        var step = (float)delta;
        Room = ShipLayout.RoomAt(GlobalPosition.ToSim())?.Id ?? Room;
        Crew.Room = Room;
        var active = Controlled && !Crew.Down;
        var gravity = Room is { } room ? _ship.GravityIn(room).ToGodot() : Vector3.Zero;
        var wind = WindAcceleration();
        Grabbing = active && Input.IsActionPressed(Controls.Grab) && NearSurface();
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
            Velocity = Velocity.MoveToward(Vector3.Zero, 30f * step);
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
        MoveAndSlide();
        PushLoose();
        FindTarget();
        Work(active, step);
        Carry(step);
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
        Velocity += wind * step;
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
            CollisionMask = Shapes.WorldLayer
        };
        return GetWorld3D().DirectSpaceState.IntersectShape(query, 1).Count > 0;
    }

    private Vector3? BootSurface()
    {
        var from = GlobalPosition;
        var query = PhysicsRayQueryParameters3D.Create(from, from - GlobalBasis.Y * 1.7f, Shapes.WorldLayer);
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
        var query = PhysicsRayQueryParameters3D.Create(from, from - _head.GlobalBasis.Z * Reach, Shapes.WorldLayer | Shapes.TargetLayer);
        query.CollideWithAreas = true;
        query.Exclude = _carried is null ? [GetRid()] : [GetRid(), _carried.GetRid()];
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        Target = hit.Count > 0 ? hit["collider"].AsGodotObject() : null;
    }

    public void Interact()
    {
        if (_carried is not null)
        {
            Drop();
            return;
        }
        switch (Target)
        {
            case DoorNode door:
                door.Toggle();
                break;
            case Crate crate:
                _carried = crate;
                crate.Held = true;
                crate.AddCollisionExceptionWith(this);
                break;
            case MachineNode { System: { Def.Kind: SystemKind.Gravity, Integrity: > 0.95f } system }:
                var room = _ship.Room(system.Def.Room);
                room.GravityMode = (GravityMode)(((int)room.GravityMode + 1) % Enum.GetValues<GravityMode>().Length);
                break;
        }
    }

    private void Work(bool active, float step)
    {
        Welding = false;
        if (!active)
        {
            return;
        }
        if (Target is BreachNode breach && Input.IsActionPressed(Controls.Weld))
        {
            _ship.Weld(breach.Breach, step);
            breach.ShowWelding();
            Welding = true;
        }
        else if (Target is MachineNode machine && machine.System.Integrity < 1f && Input.IsActionPressed(Controls.Weld))
        {
            _ship.Repair(machine.System, step);
            Welding = true;
        }
    }

    private void Carry(float step)
    {
        if (_carried is null)
        {
            return;
        }
        if (!IsInstanceValid(_carried) || Crew.Down)
        {
            Drop();
            return;
        }
        var goal = _head.GlobalPosition - _head.GlobalBasis.Z * 1.25f - GlobalBasis.Y * 0.35f;
        var offset = goal - _carried.GlobalPosition;
        if (offset.Length() > 2.2f)
        {
            Drop();
            return;
        }
        _carried.LinearVelocity = Velocity + (offset * 12f).LimitLength(8f);
        _carried.AngularVelocity = _carried.AngularVelocity.MoveToward(Vector3.Zero, 12f * step);
    }

    private void Drop()
    {
        if (_carried is not null && IsInstanceValid(_carried))
        {
            _carried.Held = false;
            _carried.RemoveCollisionExceptionWith(this);
        }
        _carried = null;
    }

    private void PushLoose()
    {
        for (var i = 0; i < GetSlideCollisionCount(); i++)
        {
            var hit = GetSlideCollision(i);
            if (hit.GetCollider() is Crate crate)
            {
                crate.ApplyCentralImpulse(-hit.GetNormal() * 2.5f);
            }
        }
    }

    private void ApplyView()
    {
        _arm.SpringLength = _thirdPerson ? 2.4f : 0f;
        _arm.Position = _thirdPerson ? new Vector3(0.4f, 0.15f, 0f) : Vector3.Zero;
    }

    private void BuildFigure()
    {
        var suit = Shapes.Paint("8a6f3e", 0.1f, 0.85f);
        var gear = Shapes.Paint("2b2e30", 0.5f, 0.6f);
        _figure.AddChild(Shapes.Box(new Vector3(0.5f, 0.6f, 0.3f), new Vector3(0f, 0.2f, 0f), suit));
        _figure.AddChild(Shapes.Box(new Vector3(0.34f, 0.34f, 0.34f), new Vector3(0f, 0.68f, 0f), gear));
        _figure.AddChild(Shapes.Box(new Vector3(0.26f, 0.12f, 0.04f), new Vector3(0f, 0.7f, -0.18f), Shapes.Glow("7fd6c4", 0.8f)));
        _figure.AddChild(Shapes.Box(new Vector3(0.36f, 0.5f, 0.18f), new Vector3(0f, 0.22f, 0.23f), gear));
        foreach (var side in new[] { -1f, 1f })
        {
            _figure.AddChild(Shapes.Box(new Vector3(0.15f, 0.6f, 0.18f), new Vector3(side * 0.34f, 0.18f, 0f), suit));
            _figure.AddChild(Shapes.Box(new Vector3(0.19f, 0.7f, 0.22f), new Vector3(side * 0.13f, -0.45f, 0f), suit));
            _figure.AddChild(Shapes.Box(new Vector3(0.2f, 0.12f, 0.32f), new Vector3(side * 0.13f, -0.81f, -0.04f), gear));
        }
        AddChild(_figure);
    }
}
