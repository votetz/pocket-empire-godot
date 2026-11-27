using PocketEmpire.Entities;

namespace PocketEmpire.Diplomacy;

public class WeakNeighbor : CasusBelli
{
    private const double WeaknessMultiplier = 1.5;

    public string Id => "WEAK_NEIGHBOR";

    public bool Check(Faction aggressor, Faction defender, PocketEmpire.World.World world, int currentTurn)
    {
        int myPower = DiplomacyHelpers.CalculateMilitaryPower(aggressor);
        int enemyPower = DiplomacyHelpers.CalculateMilitaryPower(defender);

        if (myPower < enemyPower * WeaknessMultiplier) return false;
        return defender.CityCount < aggressor.CityCount;
    }
}
