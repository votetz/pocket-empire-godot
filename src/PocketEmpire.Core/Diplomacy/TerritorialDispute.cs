using PocketEmpire.Entities;
using PocketEmpire.World;

namespace PocketEmpire.Diplomacy;

public class TerritorialDispute : CasusBelli
{
    private const int MinCityDistance = 8;

    public string Id => "TERRITORIAL_DISPUTE";

    public bool Check(Faction aggressor, Faction defender, PocketEmpire.World.World world, int currentTurn)
    {
        foreach (var ca in aggressor.Cities)
        {
            if (!ca.IsAlive) continue;
            foreach (var cb in defender.Cities)
            {
                if (!cb.IsAlive) continue;
                if (HexUtils.GetDistance(ca.Q, ca.R, cb.Q, cb.R) < MinCityDistance)
                    return true;
            }
        }
        return false;
    }
}
