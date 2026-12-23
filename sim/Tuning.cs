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

    public const float WallConductance = 1300f;
    public const float WallHeatCapacity = 2_000_000f;
    public const float WallHeatLoss = 20_000f;
    public const float BreachHeatLossFactor = 8f;
    public const float HeaterPower = 60_000f;

    public const float LifeSupportRate = 60f;
    public const float LifeSupportReserve = 60_000f;
    public const float CrewOxygenUse = 0.02f;

    public const float FailureThreshold = 0.25f;
    public const float RepairSeconds = 10f;
    public const float WeldSeconds = 9f;
    public const float ReviveSeconds = 6f;
    public const float ShipMass = 200_000f;
    public const float JoltGain = 6f;

    public const float HypoxiaPressure = 16_000f;
    public const float VacuumPressure = 6_000f;
    public const float ColdLimit = 263f;
    public const float HotLimit = 323f;
}
