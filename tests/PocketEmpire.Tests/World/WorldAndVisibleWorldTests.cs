using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Tests.World;

public class WorldAndVisibleWorldTests
{
    private sealed class StubDiplomacy : IDiplomacyLookup
    {
        private readonly HashSet<(int, int)> _hostile = new();
        public void SetHostile(int a, int b)
        {
            _hostile.Add((a, b));
            _hostile.Add((b, a));
        }
        public bool IsHostile(int factionA, int factionB) => _hostile.Contains((factionA, factionB));
    }

    public WorldAndVisibleWorldTests()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "resources", "units.json");
        UnitConfig.LoadFromJson(File.ReadAllText(path));
    }

    [Fact]
    public void World_FindNearestHostileAndForeign_RespectsDiplomacy()
    {
        var map = MapGenerator.GenerateRandomMap(20, 20, 1);
        var diplomacy = new StubDiplomacy();
        diplomacy.SetHostile(1, 2); // faction 3 stays neutral

        var f1 = new Faction(1, "F1", 0);
        var f2 = new Faction(2, "F2", 1);
        var f3 = new Faction(3, "F3", 2);

        var hero = UnitFactory.Create(UnitType.Light, "u1", "Hero", 2, 2, "1");
        var enemy = UnitFactory.Create(UnitType.Light, "u2", "Enemy", 8, 2, "2");
        var neutral = UnitFactory.Create(UnitType.Light, "u3", "Neutral", 3, 2, "3");

        f1.AddUnit(hero);
        f2.AddUnit(enemy);
        f3.AddUnit(neutral);

        var world = new PocketEmpire.World.World(map, new List<Faction> { f1, f2, f3 }, diplomacy);

        Assert.Same(enemy, world.FindNearestHostile(hero));
        Assert.Same(neutral, world.FindNearestForeign(hero));
    }

    [Fact]
    public void World_FindNearestEnemyCity_ReturnsClosestHostileCity()
    {
        var map = MapGenerator.GenerateRandomMap(20, 20, 1);
        var diplomacy = new StubDiplomacy();
        diplomacy.SetHostile(1, 2);

        var f1 = new Faction(1, "F1", 0);
        var f2 = new Faction(2, "F2", 1);

        var u1 = UnitFactory.Create(UnitType.Light, "u1", "Hero", 1, 1, "1");
        var farCity = new City("c1", 12, 12, "Far", 20, 20, 1, 5, "2", "l2", 2);
        var nearCity = new City("c2", 4, 4, "Near", 20, 20, 1, 5, "2", "l2", 2);

        f1.AddUnit(u1);
        f2.AddCity(farCity);
        f2.AddCity(nearCity);

        var world = new PocketEmpire.World.World(map, new List<Faction> { f1, f2 }, diplomacy);

        Assert.Same(nearCity, world.FindNearestEnemyCity(u1));
    }

    [Fact]
    public void World_IsTileOccupied_RespectsSelfParameter()
    {
        var map = MapGenerator.GenerateRandomMap(10, 10, 1);
        var f1 = new Faction(1, "F1", 0);
        var u1 = UnitFactory.Create(UnitType.Light, "u1", "A", 3, 3, "1");
        f1.AddUnit(u1);

        var world = new PocketEmpire.World.World(map, new List<Faction> { f1 }, new StubDiplomacy());

        Assert.True(world.IsTileOccupied(3, 3));
        Assert.False(world.IsTileOccupied(3, 3, u1));
        Assert.False(world.IsTileOccupied(4, 4));
    }

    [Fact]
    public void VisibleWorld_HidesUnexploredEnemyUnitsAndOccupiedTiles()
    {
        var map = MapGenerator.GenerateRandomMap(25, 25, 1);
        var diplomacy = new StubDiplomacy();
        diplomacy.SetHostile(1, 2);

        var f1 = new Faction(1, "F1", 0) { Config = new FactionConfig { SightBonus = 0 } };
        var f2 = new Faction(2, "F2", 1);

        var scout = UnitFactory.Create(UnitType.Light, "u1", "Own", 1, 1, "1"); // sightRange = 4
        var hiddenEnemy = UnitFactory.Create(UnitType.Light, "u2", "Hidden", 15, 15, "2");
        var visibleEnemy = UnitFactory.Create(UnitType.Light, "u3", "Seen", 3, 1, "2");

        f1.AddUnit(scout);
        f2.AddUnit(hiddenEnemy);
        f2.AddUnit(visibleEnemy);

        var fog = new FogMap(map);
        fog.Update(f1);

        var world = new PocketEmpire.World.World(map, new List<Faction> { f1, f2 }, diplomacy);
        var visible = new VisibleWorld(world, fog, "1");

        var units = visible.GetAllUnits();
        Assert.Contains(scout, units);
        Assert.Contains(visibleEnemy, units);
        Assert.DoesNotContain(hiddenEnemy, units);

        Assert.True(visible.IsTileOccupied(3, 1));
        Assert.False(visible.IsTileOccupied(15, 15));
        Assert.Same(visibleEnemy, visible.FindNearestHostile(scout));
    }
}
