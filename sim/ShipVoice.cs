namespace SpaceTrauma.Sim;

public static class ShipVoice
{
    public static string? Speak(SimEvent happening, bool sensorsWorking) => happening switch
    {
        MeteorIncoming e when sensorsWorking => $"Sinto uma pedra vindo. {Name(e.Room)}.",
        MeteorIncoming => null,
        HullBreached e when sensorsWorking => $"Abriram meu casco. {Name(e.Breach.Room)}.",
        HullBreached => "Abriram meu casco. Não sinto onde.",
        BreachSealed e => $"A ferida fechou. {Name(e.Breach.Room)}.",
        PressureLow e when sensorsWorking => $"Estou perdendo o fôlego. {Name(e.Room)}.",
        PressureLow => "Estou perdendo o fôlego. Não sei de onde.",
        SystemFailed { Kind: SystemKind.Reactor } => "Meu coração parou.",
        SystemFailed { Kind: SystemKind.Engine } => "Não consigo mais empurrar. Só deslizo.",
        SystemFailed { Kind: SystemKind.LifeSupport } => "Parei de respirar por vocês.",
        SystemFailed { Kind: SystemKind.Sensors } => "Estou cega.",
        SystemFailed { Kind: SystemKind.Helm } => "Não obedeço mais às mãos de vocês.",
        SystemFailed { Kind: SystemKind.Gravity } e when sensorsWorking => $"Perdi o chão. {Name(e.Room)}.",
        SystemFailed => "Perdi o chão. Não sei onde.",
        SystemRestored { Kind: SystemKind.Reactor } => "Meu coração voltou a bater.",
        SystemRestored { Kind: SystemKind.Sensors } => "Voltei a enxergar.",
        SystemRestored => "Isso doeu menos do que devia.",
        CrewRevived => "Um de vocês voltou. Eu estava ouvindo.",
        CrewDown => "Um de vocês ficou quieto.",
        _ => null
    };

    private static string Name(RoomId room) => ShipLayout.Room(room).Name;
}
