using PocketEmpire.Config;

namespace PocketEmpire.Tests.Config;

public class ConfigLoadersTests
{
    [Fact]
    public void BuildingConfigLoader_LoadsAllEightBuildings()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "buildings.json"));
        BuildingConfigLoader.LoadFromJson(json);

        Assert.Equal(8, BuildingConfigLoader.GetAll().Count);

        var walls = BuildingConfigLoader.GetConfig("Walls");
        Assert.NotNull(walls);
        Assert.Equal(25, walls!.HpBonus);
        Assert.Equal(1, walls.Priority);

        var workshop = BuildingConfigLoader.GetConfig("Workshop");
        Assert.NotNull(workshop);
        Assert.Equal("Forge", workshop!.RequiresBuilding);
        Assert.Equal(1, workshop.ForgeBonus);
    }

    [Fact]
    public void FactionConfigLoader_LoadsFactionsJson()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "factions.json"));
        FactionConfigLoader.LoadFromJson(json);

        Assert.True(FactionConfigLoader.GetAll().Count >= 4);

        var bears = FactionConfigLoader.GetConfig("iron_bears");
        Assert.NotNull(bears);
        Assert.Equal("The Bears", bears!.Name);
        Assert.Equal(1, bears.AtkBonus);
        Assert.Equal(5, bears.HeavyHpBonus);
        Assert.Contains("HEAVY", bears.PreferredUnits);

        var foxes = FactionConfigLoader.GetConfig("ember_foxes");
        Assert.NotNull(foxes);
        Assert.Equal(7.0, foxes!.GoldDividendPercent, 5);
        Assert.Equal(10, foxes.StartingReputation);
    }
}
