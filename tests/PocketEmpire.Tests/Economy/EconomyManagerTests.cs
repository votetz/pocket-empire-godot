using PocketEmpire.Config;
using PocketEmpire.Economy;
using PocketEmpire.Entities;
using PocketEmpire.Tiles;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Tests.Economy;

public class EconomyManagerTests
{
    private sealed class DummyDiplomacy : IDiplomacyLookup
    {
        public bool IsHostile(int factionA, int factionB) => false;
    }

    private readonly EconomyManager _economy = new();

    public EconomyManagerTests()
    {
        UnitConfig.LoadFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "units.json")));
    }

    [Fact]
    public void CanAffordUnit_ExactAmount_ReturnsTrue()
    {
        var faction = new Faction(1, "Red", 0xFF0000) { Gold = 7 };
        Assert.True(_economy.CanAffordUnit(faction, 7));
    }

    [Fact]
    public void CanAffordUnit_MoreThanNeeded_ReturnsTrue()
    {
        var faction = new Faction(1, "Red", 0xFF0000) { Gold = 20 };
        Assert.True(_economy.CanAffordUnit(faction, 7));
    }

    [Fact]
    public void CanAffordUnit_NotEnough_ReturnsFalse()
    {
        var faction = new Faction(1, "Red", 0xFF0000) { Gold = 3 };
        Assert.False(_economy.CanAffordUnit(faction, 7));
    }

    [Fact]
    public void CanAffordUnit_ZeroGold_ReturnsFalse()
    {
        var faction = new Faction(1, "Red", 0xFF0000) { Gold = 0 };
        Assert.False(_economy.CanAffordUnit(faction, 5));
    }

    [Fact]
    public void PurchaseUnit_Success_DeductsGold()
    {
        var faction = new Faction(1, "Red", 0xFF0000) { Gold = 10 };

        bool result = _economy.PurchaseUnit(faction, 7);

        Assert.True(result);
        Assert.Equal(3, faction.Gold);
    }

    [Fact]
    public void PurchaseUnit_NotEnoughGold_LeavesGoldUnchanged()
    {
        var faction = new Faction(1, "Red", 0xFF0000) { Gold = 5 };

        bool result = _economy.PurchaseUnit(faction, 7);

        Assert.False(result);
        Assert.Equal(5, faction.Gold);
    }

    [Fact]
    public void PurchaseUnit_ExactAmount_SetsGoldToZero()
    {
        var faction = new Faction(1, "Red", 0xFF0000) { Gold = 7 };

        bool result = _economy.PurchaseUnit(faction, 7);

        Assert.True(result);
        Assert.Equal(0, faction.Gold);
    }

    [Fact]
    public void ProcessFactionEconomy_ComputesCityUnitTileAndBuildingBonuses()
    {
        var tiles = new Tile[5, 5];
        for (int c = 0; c < 5; c++)
            for (int r = 0; r < 5; r++)
                tiles[c, r] = TileFactory.Create(c - (r - (r & 1)) / 2, r, TileType.Grass);

        var map = new Map(5, 5, tiles);
        map.GetTile(2, 2)!.Improved = true; // within radius 2 of city at (2, 2)

        var faction = new Faction(1, "Red", 0xFF0000) { Gold = 0 };
        var city = new City("c1", 2, 2, "Cap", 50, 50, 3, 10, "1", "l1", 2);
        city.AddBuilding(new BuildingConfig { Name = "Market", GoldBonus = 3 });
        city.AddBuilding(new BuildingConfig { Name = "Granary", ImprovedTileGoldBonus = 2 });
        faction.AddCity(city);
        faction.AddUnit(UnitFactory.Create(UnitType.Light, "u1", "Sold", 2, 2, "1"));

        var world = new PocketEmpire.World.World(map, new List<Faction> { faction }, new DummyDiplomacy());
        _economy.ProcessFactionEconomy(faction, world);

        // 10 (city) - 2 (unit) + 1 (improved tile) + 3 (Market) + 2 (Granary * 1 tile) = 14
        Assert.Equal(14, faction.Gold);
        Assert.Equal(14, faction.GoldEarnedSinceLastDividend);
    }
}
