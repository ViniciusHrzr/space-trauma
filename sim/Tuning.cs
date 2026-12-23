namespace SpaceTrauma.Sim;

public static class Tuning
{
    public const float GasConstant = 8.314f;
    public const float MolarMass = 0.029f;
    public const float HeatCapacityVolume = 20.8f;
    public const float HeatCapacityPressure = 29.1f;
    public const float StandardPressure = 101325f;
    public const float StandardTemperature = 294f;
    public const float OxygenFraction = 0.21f;
    public const float StandardGravity = 9.81f;

    public const float DoorDischarge = 0.7f;
    public const float BreachDischarge = 0.8f;
    public const float ChokedFactor = 0.685f;
    public const float BreachLeakFraction = 0.08f;
    public const int AtmosphereSubsteps = 4;

    public const float WindScale = 7.5f;
    public const float WindMaximum = 45f;

    public const float WallConductance = 4000f;
    public const float WallHeatCapacity = 2_000_000f;
    public const float WallHeatLoss = 20_000f;
    public const float BreachHeatLossFactor = 8f;
    public const float HeaterPower = 400_000f;

    public const float LifeSupportRate = 60f;
    public const float LifeSupportReserve = 60_000f;
    public const float CrewOxygenUse = 0.02f;

    public const float FaultyClimatePower = 1_200_000f;
    public const float ColdFault = 225f;
    public const float HotFault = 345f;

    public const float FireOxygenPressure = 8_000f;
    public const float FireOxygenUse = 1.5f;
    public const float FirePower = 150_000f;
    public const float FireSpreadSeconds = 14f;
    public const float ExtinguishSeconds = 3f;

    public const float ReactorStableIntegrity = 0.7f;
    public const float MeltdownSeconds = 75f;
    public const float GravityStableIntegrity = 0.6f;
    public const float GravityFlipSeconds = 9f;
    public const float JamSeconds = 24f;
    public const float JamFlipSeconds = 4f;

    public const float RouteLength = 14_000f;
    public const float RouteSwing = 85f;
    public const float GateSpacing = 200f;
    public const float GateRadius = 14f;
    public const float GateReach = 16f;
    public const int NearRocks = 1900;
    public const int FarRocks = 320;
    public const float LargestRock = 78f;
    public const int CloudCount = 4;
    public const float CloudRadius = 260f;

    public const float CruiseSpeed = 25f;
    public const float SpeedSeconds = 0.75f;
    public const float TurnRate = 0.79f;
    public const float RollRate = 1.9f;
    public const float TurnSeconds = 0.21f;
    public const float AutopilotStick = 0.45f;
    public const float LookAhead = 220f;
    public const float ClimbSeconds = 5f;
    public const float ClimbSpeed = 7f;
    public const float DockDistance = 45f;
    public const float DockSpeed = 12f;

    public const float CollisionPause = 1.5f;
    public const float CollisionSpin = 0.05f;

    public const float FeltThrust = 0.05f;
    public const float FeltTurn = 0.35f;
    public const float DriftLimit = 8f;

    public const float CannonShotSpeed = 240f;
    public const float CannonShotSeconds = 2.2f;
    public const float CannonReload = 0.16f;
    public const float CannonDamage = 0.1f;
    public const float CannonLength = 5.4f;
    public const float CannonGauge = 0.75f;
    public const float CannonLowest = -0.16f;
    public const float CannonHighest = 1.48f;

    public const int HostileLimit = 3;
    public const int HostilePairCrew = 4;
    public const float HostileArrival = 380f;
    public const float HostileLastDistance = 900f;
    public const float HostilePatience = 100f;
    public const float HostileSpeed = 45f;
    public const float HostileThrust = 38f;
    public const float HostileBerth = 30f;
    public const float HostileRadius = 3.2f;
    public const float HostileRange = 190f;
    public const float HostileReload = 4.5f;
    public const int HostileBurst = 2;
    public const float HostileSpread = 0.09f;
    public const float HostileShotSpeed = 95f;
    public const float HostileShotSeconds = 3.5f;
    public const int HostileHitsPerBreach = 6;
    public const float HostileWreckSeconds = 1.6f;

    public const float RivetDamage = 0.12f;
    public const float RivetReload = 0.28f;
    public const int RivetClip = 8;
    public const float RivetClipSeconds = 1.4f;
    public const float RivetRange = 30f;
    public const float RivetRecoil = 0.45f;

    public const float FailureThreshold = 0.25f;
    public const float RepairSeconds = 10f;
    public const float WeldSeconds = 9f;
    public const float ReviveSeconds = 6f;
    public const float ShipMass = 200_000f;
    public const float JoltGain = 6f;

    public const float CreatureApproachSeconds = 9f;
    public const float CreatureEmergeSeconds = 1.8f;
    public const float CreatureHoleRadius = 0.4f;
    public const float CreatureLeapRange = 4.2f;
    public const float CreatureLeapSpeed = 8f;
    public const float CreatureLeapSeconds = 1.6f;
    public const float CreatureCrouchSeconds = 0.6f;
    public const float CreatureBiteReach = 1.15f;
    public const float CreatureBiteDamage = 0.22f;
    public const float CreatureBitePush = 5f;
    public const float CreatureBurnSeconds = 5f;
    public const float CreatureFleeSeconds = 8f;
    public const float CreaturePoundSeconds = 8f;
    public const float CreatureGnawSeconds = 12f;
    public const float CreatureGnawRate = 0.05f;
    public const float CreatureCorpseSeconds = 60f;

    public const float Reach = 3.6f;
    public const float MachineReach = Reach + 1f;

    public const float HypoxiaPressure = 16_000f;
    public const float VacuumPressure = 6_000f;
    public const float ColdLimit = 263f;
    public const float HotLimit = 323f;
}
