using PocketEmpire.Entities;
using PocketEmpire.World;

namespace PocketEmpire.Diplomacy;

public class BorderIncursion : CasusBelli
{
    private const int IncursionRadius = 5;

    public string Id => "BORDER_INCURSION";

    public bool Check(Faction aggressor, Faction defender, PocketEmpire.World.World world, int currentTurn)
    {
        string defenderId = defender.Id.ToString();
        foreach (var city in aggressor.Cities)
        {
            if (!city.IsAlive) continue;
            foreach (var unit in world.GetAllUnits())
            {
                if (!unit.IsAlive || unit.FactionId != defenderId) continue;
                if (HexUtils.GetDistance(city.Q, city.R, unit.Q, unit.R) <= IncursionRadius)
                    return true;
            }
        }
        return false;
    }
}
