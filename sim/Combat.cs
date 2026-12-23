using System.Numerics;

namespace SpaceTrauma.Sim;

public sealed class Hostile(int id, Vector3 position)
{
    public int Id { get; } = id;
    public Vector3 Position { get; internal set; } = position;
    public Vector3 Velocity { get; internal set; }
    public float Health { get; internal set; } = 1f;
    public bool Alive => Health > 0f;
    internal float Wreck { get; set; } = Tuning.HostileWreckSeconds;
    internal float Patience { get; set; } = Tuning.HostilePatience;
    internal Vector3 Station { get; set; }
    internal float Shift { get; set; }
    internal float Reload { get; set; } = Tuning.HostileReload;
    internal int Burst { get; set; }
}

public sealed class Shot(int id, bool hostile, Vector3 position, Vector3 velocity)
{
    public int Id { get; } = id;
    public bool Hostile { get; } = hostile;
    public Vector3 Position { get; internal set; } = position;
    public Vector3 Velocity { get; internal set; } = velocity;
    internal float Life { get; set; } = hostile ? Tuning.HostileShotSeconds : Tuning.CannonShotSeconds;
}

public sealed class Turret
{
    public int Gunner { get; internal set; }
    public Vector3 Aim { get; internal set; } = -Vector3.UnitZ;
    public int Fired { get; internal set; }
    internal bool Firing { get; set; }
    internal float Reload { get; set; }

    public static Vector3 Reach(Vector3 local)
    {
        var flat = new Vector2(local.X, local.Z);
        var pitch = Math.Clamp(MathF.Atan2(local.Y, flat.Length()), Tuning.CannonLowest, Tuning.CannonHighest);
        flat = flat.LengthSquared() > 1e-6f ? Vector2.Normalize(flat) : -Vector2.UnitY;
        return new Vector3(flat.X * MathF.Cos(pitch), MathF.Sin(pitch), flat.Y * MathF.Cos(pitch));
    }

    internal void Leave()
    {
        Gunner = 0;
        Firing = false;
    }
}

public sealed partial class Ship
{
    private readonly List<Hostile> _hostiles = [];
    private readonly List<Shot> _shots = [];
    private int _nextHostileId;
    private int _nextShotId;
    private int _battering;

    public Turret Turret { get; } = new();
    public IReadOnlyList<Hostile> Hostiles => _hostiles;
    public IReadOnlyList<Shot> Shots => _shots;
    public bool Hunted => _hostiles.Any(hostile => hostile.Alive);

    public Hostile? LaunchHostile()
    {
        if (Voyage.Stage != Stage.Travel || Voyage.Remaining < Tuning.HostileLastDistance ||
            _hostiles.Count(hostile => hostile.Alive) >= Tuning.HostileLimit)
        {
            return null;
        }
        var side = _random.Next(2) == 0 ? -1f : 1f;
        var place = Vector3.Normalize(new Vector3(side * Between(0.3f, 0.8f), Between(0.3f, 0.6f), 1f)) * Tuning.HostileArrival;
        var hostile = new Hostile(_nextHostileId++, Voyage.Position + Outward(place)) { Velocity = Voyage.Velocity };
        if (!Hunted)
        {
            _events.Add(new HostileNear());
        }
        _hostiles.Add(hostile);
        return hostile;
    }

    public void SetGunner(int peer)
    {
        if (Turret.Gunner != peer)
        {
            Turret.Leave();
            Turret.Gunner = peer;
        }
    }

    public void AimCannon(int peer, Vector3 direction, bool firing)
    {
        if (peer == 0 || peer != Turret.Gunner || !float.IsFinite(direction.LengthSquared()) || direction.LengthSquared() < 0.01f)
        {
            return;
        }
        Turret.Aim = Vector3.Normalize(direction);
        Turret.Firing = firing;
    }

    public static float Intercept(Vector3 offset, Vector3 velocity, float speed)
    {
        var a = velocity.LengthSquared() - speed * speed;
        var b = Vector3.Dot(offset, velocity);
        var c = offset.LengthSquared();
        var root = b * b - a * c;
        return a >= -0.01f || root < 0f ? MathF.Sqrt(c) / speed : (-b - MathF.Sqrt(root)) / a;
    }

    internal void ReplaceCombat(IEnumerable<Hostile> hostiles, IEnumerable<Shot> shots)
    {
        _hostiles.Clear();
        _hostiles.AddRange(hostiles);
        _shots.Clear();
        _shots.AddRange(shots);
    }

    private void EndCombat()
    {
        _hostiles.Clear();
        _shots.Clear();
        _battering = 0;
    }

    private void Raid()
    {
        var wanted = _crew.Count(member => !member.Down) >= Tuning.HostilePairCrew ? 2 : 1;
        for (var i = 0; i < wanted; i++)
        {
            LaunchHostile();
        }
    }

    private void StepCombat(float delta)
    {
        if (Voyage.Stage != Stage.Travel)
        {
            return;
        }
        StepTurret(delta);
        for (var i = _hostiles.Count - 1; i >= 0; i--)
        {
            var hostile = _hostiles[i];
            if (hostile.Alive)
            {
                Hunt(hostile, delta);
            }
            else
            {
                hostile.Wreck -= delta;
                hostile.Position += hostile.Velocity * delta;
            }
            if (hostile.Wreck <= 0f || (hostile.Patience <= 0f && Vector3.Distance(hostile.Position, Voyage.Position) > Tuning.HostileArrival * 1.2f))
            {
                _hostiles.RemoveAt(i);
            }
        }
        for (var i = _shots.Count - 1; i >= 0; i--)
        {
            var shot = _shots[i];
            var from = shot.Position;
            shot.Position += shot.Velocity * delta;
            shot.Life -= delta;
            if (shot.Life <= 0f || Blocked(from, shot.Position) || (shot.Hostile ? HitHull(from, shot) : HitHostile(from, shot)))
            {
                _shots.RemoveAt(i);
            }
        }
    }

    private void StepTurret(float delta)
    {
        Turret.Reload = MathF.Max(0f, Turret.Reload - delta);
        if (Turret.Gunner == 0 || !Turret.Firing || !Powered || Turret.Reload > 0f)
        {
            return;
        }
        Turret.Reload = Tuning.CannonReload;
        var aim = Turret.Reach(Vector3.Transform(Turret.Aim, Quaternion.Conjugate(Voyage.Attitude)));
        var side = Vector3.Normalize(new Vector3(-aim.Z, 0f, aim.X)) * (Turret.Fired % 2 == 0 ? -Tuning.CannonGauge : Tuning.CannonGauge);
        var muzzle = ShipLayout.Turret - ShipLayout.Pivot + aim * Tuning.CannonLength + side;
        Turret.Fired++;
        Launch(false, Voyage.Position + Outward(muzzle), Voyage.Velocity + Outward(aim) * Tuning.CannonShotSpeed);
    }

    private void Hunt(Hostile hostile, float delta)
    {
        hostile.Patience -= delta;
        hostile.Shift -= delta;
        if (hostile.Shift <= 0f)
        {
            hostile.Shift = Between(4f, 7f);
            var around = Between(0f, MathF.Tau);
            var height = Between(0.2f, 0.75f);
            hostile.Station = Vector3.Normalize(new Vector3(MathF.Cos(around), height, MathF.Sin(around))) * Between(45f, 95f);
        }
        var offset = hostile.Position - Voyage.Position;
        var distance = MathF.Max(offset.Length(), 0.1f);
        var leaving = hostile.Patience <= 0f;
        var path = leaving ? offset / distance * 400f : Outward(hostile.Station) - offset;
        var wanted = Voyage.Velocity + Limit(path * 0.8f, Tuning.HostileSpeed);
        if (distance < Tuning.HostileBerth)
        {
            wanted += offset / distance * (Tuning.HostileSpeed * 2f * (1f - distance / Tuning.HostileBerth));
        }
        hostile.Velocity += Limit(wanted - hostile.Velocity, Tuning.HostileThrust * delta);
        hostile.Position += hostile.Velocity * delta;
        foreach (var rock in Voyage.Course.Near(hostile.Position, Tuning.HostileRadius))
        {
            var gap = hostile.Position - rock.Position;
            var reach = rock.Radius + Tuning.HostileRadius;
            if (gap.LengthSquared() < reach * reach && gap.LengthSquared() > 0.01f)
            {
                hostile.Position = rock.Position + Vector3.Normalize(gap) * reach;
            }
        }
        hostile.Reload -= delta;
        if (leaving || distance > Tuning.HostileRange || hostile.Reload > 0f)
        {
            return;
        }
        hostile.Burst = hostile.Burst > 0 ? hostile.Burst - 1 : Tuning.HostileBurst - 1;
        hostile.Reload = hostile.Burst > 0 ? 0.25f : Tuning.HostileReload * Between(0.8f, 1.2f);
        var target = Voyage.Position + Outward(Vector3.UnitZ * Between(-Tuning.HullReach, Tuning.HullReach)) - hostile.Position;
        var drift = Voyage.Velocity - hostile.Velocity;
        var ahead = target + drift * Intercept(target, drift, Tuning.HostileShotSpeed);
        var error = new Vector3(Between(-1f, 1f), Between(-1f, 1f), Between(-1f, 1f)) * Tuning.HostileSpread;
        Launch(true, hostile.Position, hostile.Velocity + Vector3.Normalize(Vector3.Normalize(ahead) + error) * Tuning.HostileShotSpeed);
    }

    private void Launch(bool hostile, Vector3 place, Vector3 velocity) => _shots.Add(new Shot(_nextShotId++, hostile, place, velocity));

    private bool Blocked(Vector3 from, Vector3 to)
    {
        foreach (var rock in Voyage.Course.Near(to, 5f))
        {
            if (Gap(rock.Position, from, to) < rock.Radius * 0.9f)
            {
                return true;
            }
        }
        return false;
    }

    private bool HitHostile(Vector3 from, Shot shot)
    {
        var hostile = _hostiles.Find(hostile => hostile.Alive && Gap(hostile.Position, from, shot.Position) < Tuning.HostileRadius);
        if (hostile is null)
        {
            return false;
        }
        Pierce(hostile, Tuning.CannonDamage);
        return true;
    }

    private void Pierce(Hostile hostile, float amount)
    {
        hostile.Health = MathF.Max(0f, hostile.Health - amount);
        if (!hostile.Alive)
        {
            _events.Add(new HostileDestroyed());
        }
    }

    private bool HitHull(Vector3 from, Shot shot)
    {
        var local = Voyage.Local(shot.Position);
        var axis = Vector3.UnitZ * Math.Clamp(local.Z, -Tuning.HullReach, Tuning.HullReach);
        if (Gap(axis, Voyage.Local(from), local) > Tuning.HullRadius)
        {
            return false;
        }
        var (room, face, point) = Skin(local + ShipLayout.Pivot);
        if (++_battering % Tuning.HostileHitsPerBreach == 0)
        {
            Strike(new Meteor(room.Id, face, point, 1.5f, 3000f));
            return true;
        }
        Room(room.Id).HullIntegrity = MathF.Max(0f, Room(room.Id).HullIntegrity - 0.03f);
        _events.Add(new HullHit(room.Id, ShipLayout.InwardNormal(face) * 0.15f));
        return true;
    }

    private (RoomDef Room, Face Face, Vector3 Point) Skin(Vector3 contact)
    {
        var (room, face) = ShipLayout.Rooms.Take(ShipLayout.ShipRoomCount)
            .SelectMany(room => room.ExteriorFaces.Select(face => (room, face)))
            .MinBy(pair => Vector3.DistanceSquared(ShipLayout.PointOnFace(pair.room, pair.face, 0.5f, 0.5f), contact));
        return (room, face, ShipLayout.AwayFromGlass(room, face, ShipLayout.PointOnFace(room, face, Between(0.15f, 0.85f), Between(0.2f, 0.7f))));
    }

    private Vector3 Outward(Vector3 local) => Vector3.Transform(local, Voyage.Attitude);

    private static float Gap(Vector3 point, Vector3 from, Vector3 to)
    {
        var path = to - from;
        var share = path.LengthSquared() > 1e-6f ? Math.Clamp(Vector3.Dot(point - from, path) / path.LengthSquared(), 0f, 1f) : 0f;
        return Vector3.Distance(point, from + path * share);
    }
}
