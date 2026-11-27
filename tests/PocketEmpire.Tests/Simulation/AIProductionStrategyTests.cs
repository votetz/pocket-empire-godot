using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Simulation;
using PocketEmpire.Tech;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Tests.Simulation;

public class AIProductionStrategyTests
{
    private sealed class DummyDiplomacy : IDiplomacyLookup
    {
        public bool IsHostile(int factionA, int factionB) => true;
    }

    public AIProductionStrategyTests()
    {
        var unitsPath = Path.Combine(AppContext.BaseDirectory, "resources", "units.json");
        UnitConfig.LoadFromJson(File.ReadAllText(unitsPath));

        var techPath = Path.Combine(AppContext.BaseDirectory, "resources", "technologies.json");
        TechConfigLoader.LoadFromJson(File.ReadAllText(techPath));
    }

    [Fact]
    public void ChooseProduction_SingleCityTurn5NoSettler_ChoosesSettler()
    {
        var strategy = new AIProductionStrategy(new Random(42));
        var faction = new Faction(1, "F1", 0);
        var city = new City("c1", 2, 2, "Cap", 50, 50, 5, 10, "1", "l1", 3);
        faction.AddCity(city);

        var map = MapGenerator.GenerateRandomMap(10, 10, 1);
        var world = new PocketEmpire.World.World(map, new List<Faction> { faction }, new DummyDiplomacy());

        strategy.ChooseProductionForAI(city, faction, world, currentTurn: 5);

        Assert.Equal(UnitType.Settler, city.CurrentProductionType);
    }

    [Fact]
    public void ChooseProduction_NoScoutEarly_ChoosesScout()
    {
        var strategy = new AIProductionStrategy(new Random(42));
        var faction = new Faction(1, "F1", 0) { Gold = 20 };
        var city = new City("c1", 2, 2, "Cap", 50, 50, 5, 10, "1", "l1", 3);
        faction.AddCity(city);

        var map = MapGenerator.GenerateRandomMap(10, 10, 1);
        var world = new PocketEmpire.World.World(map, new List<Faction> { faction }, new DummyDiplomacy());

        strategy.ChooseProductionForAI(city, faction, world, currentTurn: 1);

        Assert.Equal(UnitType.Scout, city.CurrentProductionType);
    }

    [Fact]
    public void ChooseTech_SelectsFromAvailableTechs()
    {
        var strategy = new AIProductionStrategy(new Random(1));
        var faction = new Faction(1, "F1", 0);
        var tree = new TechTree();

        var chosen = strategy.ChooseTech(faction, tree);

        Assert.Contains(chosen, new[] { "MILITARY_TRAINING", "ARCANE_STUDIES" });
    }
}
