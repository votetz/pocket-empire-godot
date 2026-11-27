using PocketEmpire.Entities;

namespace PocketEmpire.Diplomacy;

public class MilitaryDominance : CasusBelli
{
    private const double DominanceMultiplier = 2.0;

    public string Id => "MILITARY_DOMINANCE";

    public bool Check(Faction aggressor, Faction defender, PocketEmpire.World.World world, int currentTurn)
    {
        int myPower = DiplomacyHelpers.CalculateMilitaryPower(aggressor);
        int enemyPower = DiplomacyHelpers.CalculateMilitaryPower(defender);
        return myPower > enemyPower * DominanceMultiplier;
    }
}
