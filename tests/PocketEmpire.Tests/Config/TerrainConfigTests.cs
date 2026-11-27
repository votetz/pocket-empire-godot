using PocketEmpire.Config;
using PocketEmpire.Tiles;

namespace PocketEmpire.Tests.Config;

public class TerrainConfigTests
{
    [Fact]
    public void LoadFromJson_ReadsBonusesForTileTypes()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "resources", "terrain.json");
        var json = File.ReadAllText(path);

        TerrainConfig.LoadFromJson(json);

        Assert.Equal(1, TileType.Forest.DefendBonus());
        Assert.Equal(2, TileType.Caves.DefendBonus());
        Assert.Equal(-1, TileType.Swamps.AttackModifier());
        Assert.Equal(0, TileType.ScorchedEarth.DefendBonus());
    }
}
