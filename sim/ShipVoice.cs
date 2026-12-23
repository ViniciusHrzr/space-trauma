namespace SpaceTrauma.Sim;

public static class ShipVoice
{
    public static string? Speak(SimEvent happening, ShipLayout layout, bool sensorsWorking) => happening switch
    {
        MeteorIncoming e when sensorsWorking => $"Sinto uma pedra vindo. {Name(layout, e.Room)}.",
        MeteorIncoming => null,
        HullBreached e when sensorsWorking => $"Abriram meu casco. {Name(layout, e.Breach.Room)}.",
        HullBreached => "Abriram meu casco. Não sinto onde.",
        BreachSealed e => $"A ferida fechou. {Name(layout, e.Breach.Room)}.",
        PressureLow e when sensorsWorking => $"Estou perdendo o fôlego. {Name(layout, e.Room)}.",
        PressureLow => "Estou perdendo o fôlego. Não sei de onde.",
        SystemFailed { Kind: SystemKind.Reactor } => "Meu coração parou.",
        SystemFailed { Kind: SystemKind.Engine } => "Não consigo mais empurrar. Só deslizo.",
        SystemFailed { Kind: SystemKind.LifeSupport } => "Parei de respirar por vocês.",
        SystemFailed { Kind: SystemKind.Sensors } => "Estou cega.",
        SystemFailed { Kind: SystemKind.Helm } => "Não obedeço mais às mãos de vocês.",
        SystemFailed { Kind: SystemKind.Gravity } e when sensorsWorking => $"Perdi o chão. {Name(layout, e.Room)}.",
        SystemFailed => "Perdi o chão. Não sei onde.",
        SystemRestored { Kind: SystemKind.Reactor } => "Meu coração voltou a bater.",
        SystemRestored { Kind: SystemKind.Sensors } => "Voltei a enxergar.",
        SystemRestored => "Isso doeu menos do que devia.",
        FireStarted e when sensorsWorking => $"Estou queimando. {Name(layout, e.Room)}.",
        FireStarted => "Estou queimando. Não sei onde.",
        FireOut e => $"O fogo morreu. {Name(layout, e.Room)}.",
        ReactorHot => "Meu coração está rápido demais.",
        Meltdown => "Meu coração rasgou o meu lado.",
        PowerTripped => "Fiquei no escuro. Religuem meu coração.",
        PowerRestored => "Acordei de novo.",
        GravityUpset e when sensorsWorking => $"O chão mudou de ideia. {Name(layout, e.Room)}.",
        GravityUpset => "O chão mudou de ideia em algum lugar.",
        DoorJammed => "Minhas portas se mexem sozinhas.",
        ClimateUpset { Cold: true } => "Estou ficando fria.",
        ClimateUpset => "Estou com febre.",
        CreatureNear e when sensorsWorking => $"Algo anda no meu casco. {Name(layout, e.Room)}.",
        CreatureNear => "Algo anda no meu casco. Não sei onde.",
        CreatureEntered e when sensorsWorking => $"Tem algo vivo dentro de mim. {Name(layout, e.Room)}.",
        CreatureEntered => "Tem algo vivo dentro de mim. E não são vocês.",
        CreaturePounds => "Ele quer que eu abra. Não vou abrir.",
        CreatureDied => "Ele parou de se mexer. Ainda está quente.",
        CreatureEjected => "Cuspi aquilo para fora.",
        Departed => "Soltaram minhas amarras. Agora somos só nós.",
        Docked => "Encostei. Sinto outra pele na minha.",
        HelmPassed { Guidance: Guidance.Automatic } => "Eu levo daqui.",
        HelmPassed { Guidance: Guidance.Manual } => "O leme é seu. Eu vou junto.",
        HelmPassed { Guidance: Guidance.Blind } => "Não enxergo o caminho. Sigo reto.",
        TurbulenceMet => "Este lugar me sacode. Segurem em mim.",
        RockAhead => "Pedra grande no meu caminho.",
        CargoDelivered { Count: 0 } => "Chegamos vazios. Eu avisei.",
        CargoDelivered e => $"Entregamos {e.Count}. Eu lembro de cada um que faltou.",
        CrewRevived => "Um de vocês voltou. Eu estava ouvindo.",
        CrewDown => "Um de vocês ficou quieto.",
        _ => null
    };

    private static string Name(ShipLayout layout, RoomId room) => layout.Room(room).Name;
}
