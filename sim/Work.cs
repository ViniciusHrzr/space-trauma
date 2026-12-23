using System.Numerics;

namespace SpaceTrauma.Sim;

public enum WorkKind { None, Weld, Repair, Revive, Extinguish, Burn }

public sealed partial class Ship
{
    public void Work(Crew member, WorkKind kind, int target, float seconds)
    {
        if (member.Down)
        {
            return;
        }
        switch (kind)
        {
            case WorkKind.Weld when _breaches.Find(breach => breach.Id == target) is { } breach && Reaches(member, breach.Position):
                Weld(breach, seconds);
                break;
            case WorkKind.Repair when Systems.ElementAtOrDefault(target) is { } system && Reaches(member, system.Def.Position, Tuning.MachineReach):
                Repair(system, seconds);
                break;
            case WorkKind.Extinguish when _fires.Find(fire => fire.Id == target) is { } fire && Reaches(member, fire.Position):
                Extinguish(fire, seconds);
                break;
            case WorkKind.Burn when _creatures.Find(creature => creature.Id == target) is { } creature && Reaches(member, creature.Position):
                Burn(creature, seconds);
                break;
            case WorkKind.Revive when FindCrew(target) is { Position: { } place } fallen && Reaches(member, place):
                Revive(fallen, seconds);
                break;
        }
    }

    public void Man(IReadOnlyCollection<int> seated)
    {
        SetPilot(Occupant(Voyage.Pilot, seated, Find(SystemKind.Helm).Def.Position));
        SetGunner(Occupant(Turret.Gunner, seated, Layout.GunSeat));
    }

    private int Occupant(int current, IEnumerable<int> seated, Vector3 place)
    {
        var present = seated.Where(id => FindCrew(id) is { Down: false } member && Reaches(member, place)).ToArray();
        return present.Contains(current) ? current : present.FirstOrDefault();
    }

    private static bool Reaches(Crew member, Vector3 place, float reach = Tuning.Reach) =>
        member.Position is { } from && Vector3.Distance(from, place) < reach;
}
