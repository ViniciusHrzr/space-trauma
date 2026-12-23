namespace SpaceTrauma.Sim;

public sealed partial class Ship
{
    public Cargo[] Cargo { get; private set; }
    public int CargoLost => Cargo.Count(cargo => cargo.Lost);
    public int CargoOnDock => Cargo.Count(OnDock);

    public void Carry(Crew member, int id)
    {
        foreach (var held in Cargo.Where(cargo => cargo.Holder == member.Id && cargo.Id != id))
        {
            held.Holder = 0;
        }
        if (!member.Down && Cargo.ElementAtOrDefault(id) is { Holder: 0, Lost: false } wanted && Reaches(member, wanted.Position))
        {
            wanted.Holder = member.Id;
        }
    }

    private bool OnDock(Cargo cargo) => !cargo.Lost && Layout.Room(RoomId.Dock).Contains(cargo.Position, 0.1f);

    private void AbandonCargo()
    {
        foreach (var left in Cargo.Where(OnDock))
        {
            Lose(left);
        }
    }

    private void StepCargo()
    {
        foreach (var cargo in Cargo.Where(cargo => !cargo.Lost))
        {
            if (cargo.Holder != 0 && FindCrew(cargo.Holder) is not { Down: false })
            {
                cargo.Holder = 0;
            }
            if (cargo.Holder == 0 && (Layout.RoomAt(cargo.Position) is not { } room || Swallows(room.Id, cargo.Position, 0.35f)))
            {
                Lose(cargo);
            }
        }
    }

    private static void Lose(Cargo cargo)
    {
        cargo.Lost = true;
        cargo.Holder = 0;
    }
}
