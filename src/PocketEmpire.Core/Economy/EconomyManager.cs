using PocketEmpire.Entities;
using PocketEmpire.World;

namespace PocketEmpire.Economy;

public class EconomyManager
{
    private const int GoldPerCity = 10;
    private const int GoldPerUnitMaintenance = 2;
    private const int ImprovedTileRadius = 2;

    public void ProcessFactionEconomy(Faction faction, PocketEmpire.World.World world)
    {
        int income = faction.CityCount * GoldPerCity;
        int maintenance = faction.UnitCount * GoldPerUnitMaintenance;

        int improvedTileBonus = CountImprovedTiles(
            world.Map,
            (q, r) => faction.Cities.Any(c => HexUtils.GetDistance(q, r, c.Q, c.R) <= ImprovedTileRadius));

        int buildingBonus = faction.Cities.Sum(c => c.GetGoldBonus());

        int granaryBonus = 0;
        foreach (var city in faction.Cities)
        {
            int tileGoldBonus = city.GetImprovedTileGoldBonus();
            if (tileGoldBonus <= 0) continue;

            int nearCity = CountImprovedTiles(
                world.Map,
                (q, r) => HexUtils.GetDistance(q, r, city.Q, city.R) <= ImprovedTileRadius);
            granaryBonus += nearCity * tileGoldBonus;
        }

        int netProfit = income - maintenance + improvedTileBonus + buildingBonus + granaryBonus;
        faction.AddGold(netProfit);
        if (netProfit > 0)
            faction.GoldEarnedSinceLastDividend += netProfit;
    }

    private static int CountImprovedTiles(Map map, Func<int, int, bool> nearPredicate)
    {
        int count = 0;
        for (int col = 0; col < map.Width; col++)
        {
            for (int row = 0; row < map.Height; row++)
            {
                var tile = map.GetTileOffset(col, row);
                if (tile is null || !tile.Improved) continue;

                int q = col - (row - (row & 1)) / 2;
                int r = row;
                if (nearPredicate(q, r))
                    count++;
            }
        }
        return count;
    }

    public bool CanAffordUnit(Faction faction, int cost) => faction.Gold >= cost;

    public bool PurchaseUnit(Faction faction, int cost)
    {
        if (faction.Gold < cost) return false;
        faction.SpendGold(cost);
        return true;
    }
}
