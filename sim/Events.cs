using System.Numerics;

namespace SpaceTrauma.Sim;

public abstract record SimEvent;
public sealed record MeteorIncoming(RoomId Room, float Seconds) : SimEvent;
public sealed record MeteorImpact(RoomId Room, Vector3 Position, Vector3 Jolt, float Energy) : SimEvent;
public sealed record HullBreached(Breach Breach) : SimEvent;
public sealed record BreachSealed(Breach Breach) : SimEvent;
public sealed record SystemFailed(SystemKind Kind, RoomId Room) : SimEvent;
public sealed record SystemRestored(SystemKind Kind, RoomId Room) : SimEvent;
public sealed record PressureLow(RoomId Room) : SimEvent;
public sealed record CrewDown(int CrewId) : SimEvent;
public sealed record CrewRevived(int CrewId) : SimEvent;
public sealed record FireStarted(RoomId Room) : SimEvent;
public sealed record FireOut(RoomId Room) : SimEvent;
public sealed record ReactorHot : SimEvent;
public sealed record Meltdown : SimEvent;
public sealed record PowerTripped : SimEvent;
public sealed record PowerRestored : SimEvent;
public sealed record GravityUpset(RoomId Room) : SimEvent;
public sealed record DoorJammed(int DoorId) : SimEvent;
public sealed record ClimateUpset(bool Cold) : SimEvent;
public sealed record Departed : SimEvent;
public sealed record Docked : SimEvent;
public sealed record RockAhead : SimEvent;
public sealed record CargoDelivered(int Count) : SimEvent;
