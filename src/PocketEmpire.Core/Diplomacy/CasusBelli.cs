using PocketEmpire.Entities;
using PocketEmpire.Units;

namespace PocketEmpire.Diplomacy;

public interface CasusBelli
{
    string Id { get; }
    bool Check(Faction aggressor, Faction defender, PocketEmpire.World.World world, int currentTurn);
}

internal static class DiplomacyHelpers
{
    public static int CalculateMilitaryPower(Faction faction)
    {
        int power = 0;
        foreach (var unit in faction.Units)
        {
            if (!unit.IsAlive) continue;
            if (unit.UnitType is UnitType.Settler or UnitType.Worker) continue;
            power += unit.Attack + unit.Defense + unit.Hp;
        }
        return power;
    }
}
