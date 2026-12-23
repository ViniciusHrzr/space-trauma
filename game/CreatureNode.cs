using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class CreatureNode : CharacterBody3D
{
    public const float Radius = 0.42f;

    private readonly CreatureBody _body = new();
    private readonly Feeler _feeler = new();
    private Ship _ship = null!;
    private int _leaps;
    private float _stuck;
    private float _hop;
    private float _hitPause;
    private Vector3 _anchor;

    public Creature Creature { get; private set; } = null!;
    public bool Veiled { get; set; }

    public void Build(Ship ship, Creature creature, ShipView view)
    {
        _ship = ship;
        Creature = creature;
        _leaps = creature.Leaps;
        CollisionLayer = 0;
        CollisionMask = Shapes.Hard | Shapes.LooseLayer;
        FloorSnapLength = 0.2f;
        FloorMaxAngle = 0.9f;
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = Radius } });
        _body.Build(ship, creature, view);
        AddChild(_body);
        Position = creature.Position.ToGodot();
        _anchor = Position;
        Visible = creature.Mood != CreatureMood.Outside;
    }

    public override void _ExitTree() => _feeler.Dispose();

    public void ShowBurn() => _body.ShowBurn();

    public void Jolt(Vector3 change)
    {
        if (Creature.Inside)
        {
            Velocity -= change;
        }
    }

    public void Mirror(float step)
    {
        Reveal();
        var goal = Creature.Position.ToGodot();
        var weight = GlobalPosition.DistanceTo(goal) > 3f ? 1f : Mathf.Min(1f, step * 16f);
        var turn = Creature.Turn.ToGodot();
        GlobalTransform = new Transform3D(
            new Basis(GlobalBasis.GetRotationQuaternion().Slerp(turn, weight)).Orthonormalized(),
            GlobalPosition.Lerp(goal, weight));
        Velocity = Creature.Velocity.ToGodot();
    }

    public void Drive(float step, IEnumerable<Crate> crates)
    {
        Reveal();
        if (!Creature.Inside)
        {
            GlobalPosition = Creature.Position.ToGodot();
            Velocity = Vector3.Zero;
            Face(ShipLayout.InwardNormal(Creature.EntryFace).ToGodot(), GlobalBasis.Y, 1f);
            Report(false);
            return;
        }
        var gravity = _ship.GravityIn(Creature.Room).ToGodot();
        var weightless = gravity.IsZeroApprox();
        var hold = weightless ? Surface() : null;
        var up = weightless ? hold ?? GlobalBasis.Y : -gravity.Normalized();
        var grounded = weightless ? hold is not null : IsOnFloor();
        UpDirection = up;
        if (Creature.Leaps != _leaps)
        {
            _leaps = Creature.Leaps;
            Launch(Creature.Launch.ToGodot());
            grounded = false;
        }
        _hop -= step;
        if (_hop > 0f)
        {
            grounded = false;
        }
        var goal = Creature.Goal.ToGodot();
        var offset = goal - GlobalPosition;
        if (Creature.Loose)
        {
            Tumble(gravity, up, grounded, step);
        }
        else if (Creature.Passing)
        {
            Velocity = Velocity.MoveToward(offset.Normalized() * Creature.Pace, 40f * step);
            grounded = true;
            _hop = 0f;
        }
        else if (Creature.Mood == CreatureMood.Leaping || !grounded)
        {
            Velocity += (gravity + (weightless ? offset.LimitLength() * 1.5f : Vector3.Zero)) * step;
        }
        else
        {
            Walk(offset, gravity, up, weightless, step);
        }
        MotionMode = Creature.Passing || (weightless && !grounded) ? MotionModeEnum.Floating : MotionModeEnum.Grounded;
        MoveAndSlide();
        Shove();
        Turn(offset, up, grounded, step);
        Unstick(offset, gravity, grounded, step);
        TakeHits(crates, step);
        Report(grounded);
    }

    private void Reveal()
    {
        var present = Creature.Mood != CreatureMood.Outside;
        if (present && !Visible)
        {
            GlobalPosition = Creature.Position.ToGodot();
            _body.ResetPose();
        }
        Visible = present;
        _body.Visible = !Veiled;
        CollisionLayer = Creature.Inside ? Shapes.LooseLayer | Shapes.TargetLayer : 0;
    }

    private void Walk(Vector3 offset, Vector3 gravity, Vector3 up, bool weightless, float step)
    {
        var flat = offset.Slide(up);
        var rise = offset.Dot(up);
        if (flat.Length() < 0.6f && rise > 1f && Creature.Mood is (CreatureMood.Stalking or CreatureMood.Fleeing))
        {
            Launch(Ship.Arc(GlobalPosition.ToSim(), Creature.Goal, gravity.ToSim(), 6f).ToGodot());
            return;
        }
        var near = Creature.Mood is CreatureMood.Pounding or CreatureMood.Gnawing ? 0.15f : 0.4f;
        var wish = flat.Length() > near ? flat.Normalized() * Creature.Pace : Vector3.Zero;
        var vertical = Velocity.Dot(up);
        var moving = (Velocity - up * vertical).MoveToward(wish, 22f * step);
        Velocity = moving + up * (weightless ? -1.5f : vertical - gravity.Length() * step);
    }

    private void Tumble(Vector3 gravity, Vector3 up, bool grounded, float step)
    {
        var place = GlobalPosition.ToSim();
        var wind = _ship.WindAt(Creature.Room, place).ToGodot();
        var relative = wind - Velocity;
        var drag = wind.Length() < 0.5f
            ? Vector3.Zero
            : relative * (relative.Length() * 0.5f * _ship.Room(Creature.Room).Density * 1.2f / 45f);
        Velocity += (gravity + drag + _ship.DriftAt(Creature.Room, place).ToGodot()) * step;
        if (grounded && !gravity.IsZeroApprox())
        {
            var vertical = up * Velocity.Dot(up);
            Velocity = (Velocity - vertical).MoveToward(Vector3.Zero, 5f * step) + vertical;
        }
    }

    private void Launch(Vector3 velocity)
    {
        Velocity = velocity;
        _hop = 0.25f;
    }

    private Vector3? Surface()
    {
        var space = GetWorld3D().DirectSpaceState;
        var from = GlobalPosition;
        foreach (var direction in new[] { -GlobalBasis.Y, Vector3.Down, Vector3.Up, Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Back })
        {
            if (_feeler.Touch(space, from, from + direction * (Radius + 0.35f)) is { } hit)
            {
                return hit.Normal;
            }
        }
        return null;
    }

    private void Turn(Vector3 offset, Vector3 up, bool grounded, float step)
    {
        if (Creature.Loose)
        {
            Face(-GlobalBasis.Z, up, step * 2f);
            return;
        }
        var retreating = Creature.Mood == CreatureMood.Recoiling;
        var heading = Creature.Mood is CreatureMood.Crouching or CreatureMood.Pounding or CreatureMood.Gnawing || Velocity.Slide(up).Length() < 0.5f
            ? offset
            : Velocity;
        Face(retreating ? -offset : heading, up, step * (grounded ? 9f : 6f));
    }

    private void Face(Vector3 forward, Vector3 up, float weight)
    {
        var level = forward.Slide(up);
        level = level.LengthSquared() < 0.01f ? (-GlobalBasis.Z).Slide(up) : level;
        level = level.LengthSquared() < 0.01f ? GlobalBasis.Y.Slide(up) : level;
        level = level.LengthSquared() < 0.01f ? GlobalBasis.X.Slide(up) : level;
        var back = -level.Normalized();
        var goal = new Basis(up.Cross(back), up, back).Orthonormalized().GetRotationQuaternion();
        GlobalBasis = new Basis(GlobalBasis.GetRotationQuaternion().Slerp(goal, Mathf.Min(1f, weight))).Orthonormalized();
    }

    private void Unstick(Vector3 offset, Vector3 gravity, bool grounded, float step)
    {
        if (Creature.Mood is not (CreatureMood.Stalking or CreatureMood.Fleeing) || offset.Length() < 1f)
        {
            _stuck = 0f;
            _anchor = GlobalPosition;
            return;
        }
        _stuck += step;
        if (GlobalPosition.DistanceTo(_anchor) > 0.7f)
        {
            _stuck = 0f;
            _anchor = GlobalPosition;
        }
        else if (_stuck > 6f)
        {
            GlobalPosition = _ship.Layout.Room(Creature.Room).Center.ToGodot();
            _stuck = 0f;
        }
        else if (grounded && _stuck % 1.2f + step >= 1.2f)
        {
            var center = _ship.Layout.Room(Creature.Room).Center;
            Launch(Ship.Arc(GlobalPosition.ToSim(), center, gravity.ToSim(), 5f).ToGodot());
        }
    }

    private void Shove()
    {
        for (var i = 0; i < GetSlideCollisionCount(); i++)
        {
            using var hit = GetSlideCollision(i);
            if (hit.GetCollider() is Crate { Freeze: false } crate)
            {
                crate.ApplyImpulse(-hit.GetNormal() * 9f, hit.GetPosition() - crate.GlobalPosition);
            }
        }
    }

    private void TakeHits(IEnumerable<Crate> crates, float step)
    {
        _hitPause -= step;
        if (_hitPause > 0f || !Creature.Alive)
        {
            return;
        }
        foreach (var crate in crates.Where(crate => !crate.Lost))
        {
            var offset = GlobalPosition - crate.GlobalPosition;
            if (offset.Length() > 1f)
            {
                continue;
            }
            var closing = crate.LinearVelocity.Dot(offset.Normalized());
            if (closing < 3.2f)
            {
                continue;
            }
            _hitPause = 0.8f;
            _ship.Batter(Creature, closing);
            Velocity += crate.LinearVelocity * 0.45f;
            return;
        }
    }

    private void Report(bool grounded)
    {
        Creature.Position = GlobalPosition.ToSim();
        Creature.Velocity = Velocity.ToSim();
        Creature.Turn = GlobalBasis.GetRotationQuaternion().ToSim();
        Creature.Grounded = grounded;
    }
}
