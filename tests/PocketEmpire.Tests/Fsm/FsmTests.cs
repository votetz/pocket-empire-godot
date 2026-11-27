using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Fsm;
using PocketEmpire.Tiles;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Tests.Fsm;

public class FsmTests
{
    private sealed class StubDiplomacy : IDiplomacyLookup
    {
        private readonly HashSet<(int, int)> _hostile = new();
        public void SetHostile(int a, int b) { _hostile.Add((a, b)); _hostile.Add((b, a)); }
        public bool IsHostile(int a, int b) => _hostile.Contains((a, b));
    }

    public FsmTests()
    {
        UnitConfig.LoadFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "units.json")));
        RoleConfig.LoadFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "counters.json")));
        StatusEffectConfigLoader.LoadFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "status_effects.json")));
        UnitNamesLoader.LoadFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "name_pools.json")));
    }

    private static PocketEmpire.World.World CreateGrassWorld(int size, List<Faction> factions, IDiplomacyLookup diplomacy)
    {
        var tiles = new Tile[size, size];
        for (int col = 0; col < size; col++)
        {
            for (int row = 0; row < size; row++)
            {
                int q = col - (row - (row & 1)) / 2;
                tiles[col, row] = TileFactory.Create(q, row, TileType.Grass);
            }
        }
        return new PocketEmpire.World.World(new Map(size, size, tiles), factions, diplomacy);
    }

    [Fact]
    public void Settler_IdleThenSettle_FoundsCityAndConsumesSettler()
    {
        var f1 = new Faction(1, "F1", 0);
        var settler = UnitFactory.Create(UnitType.Settler, "s1", "Pioneer", 3, 3, "1");
        f1.AddUnit(settler);
        var world = CreateGrassWorld(10, new List<Faction> { f1 }, new StubDiplomacy());

        settler.UpdateAI(world); // Idle -> Settling
        Assert.Equal(UnitState.Settling, settler.UnitState);

        settler.UpdateAI(world); // Settle on current valid tile
        Assert.Equal(1, f1.CityCount);
        Assert.False(settler.IsAlive);
    }

    [Fact]
    public void Worker_IdleThenWork_ImprovesTileNearCity()
    {
        var f1 = new Faction(1, "F1", 0);
        var city = new City("c1", 2, 2, "Cap", 50, 50, 3, 10, "1", "l1", 2);
        var worker = UnitFactory.Create(UnitType.Worker, "w1", "Builder", 3, 2, "1");
        f1.AddCity(city);
        f1.AddUnit(worker);
        var world = CreateGrassWorld(10, new List<Faction> { f1 }, new StubDiplomacy());

        worker.UpdateAI(world); // Idle -> Working
        Assert.Equal(UnitState.Working, worker.UnitState);

        worker.UpdateAI(world); // Improves current tile (3, 2)
        Assert.True(world.Map.GetTile(3, 2)!.Improved);
    }

    [Fact]
    public void LowHpUnit_IdleToFlee_HealsAdjacentToCityAndReturnsToIdle()
    {
        var f1 = new Faction(1, "F1", 0);
        var city = new City("c1", 2, 2, "Cap", 50, 50, 3, 10, "1", "l1", 2);
        var unit = UnitFactory.Create(UnitType.Light, "u1", "Wounded", 3, 2, "1");
        unit.TakeDamage(unit.MaxHp - 2); // <= 50% HP
        f1.AddCity(city);
        f1.AddUnit(unit);
        var world = CreateGrassWorld(10, new List<Faction> { f1 }, new StubDiplomacy());

        unit.UpdateAI(world); // Idle -> Fleeing
        Assert.Equal(UnitState.Fleeing, unit.UnitState);

        int hpBefore = unit.Hp;
        unit.UpdateAI(world); // Heals +2 next to city
        Assert.True(unit.Hp > hpBefore);
    }

    [Fact]
    public void EntrenchState_SetsAndClearsDefenseModifier()
    {
        var f1 = new Faction(1, "F1", 0);
        var f2 = new Faction(2, "F2", 1);
        var diplomacy = new StubDiplomacy();
        diplomacy.SetHostile(1, 2);

        var guardian = UnitFactory.Create(UnitType.Guardian, "g1", "Guard", 2, 2, "1");
        var ally = UnitFactory.Create(UnitType.Light, "a1", "Ally", 2, 3, "1");
        var enemy = UnitFactory.Create(UnitType.Light, "e1", "Enemy", 9, 2, "2"); // distance 7 (>5, <=15)

        f1.AddUnit(guardian);
        f1.AddUnit(ally);
        f2.AddUnit(enemy);
        var world = CreateGrassWorld(15, new List<Faction> { f1, f2 }, diplomacy);

        guardian.UpdateAI(world); // Idle -> Entrench
        Assert.Equal(UnitState.Entrench, guardian.UnitState);
        Assert.Equal(guardian.Defense / 2, guardian.DefenseModifier);

        guardian.ChangeState(new IdleState(), UnitState.Idle);
        Assert.Equal(0, guardian.DefenseModifier);
    }

    [Fact]
    public void CombatUnit_AttacksAdjacentHostileAndReturnsToIdle()
    {
        var f1 = new Faction(1, "F1", 0);
        var f2 = new Faction(2, "F2", 1);
        var diplomacy = new StubDiplomacy();
        diplomacy.SetHostile(1, 2);

        var attacker = UnitFactory.Create(UnitType.Light, "u1", "Attacker", 2, 2, "1");
        var ally = UnitFactory.Create(UnitType.Light, "u2", "Ally", 2, 3, "1");
        var enemy = UnitFactory.Create(UnitType.Light, "e1", "Enemy", 3, 2, "2");

        f1.AddUnit(attacker);
        f1.AddUnit(ally);
        f2.AddUnit(enemy);
        var world = CreateGrassWorld(10, new List<Faction> { f1, f2 }, diplomacy);

        attacker.UpdateAI(world); // Idle -> Attacking
        Assert.Equal(UnitState.Attacking, attacker.UnitState);

        attacker.UpdateAI(world); // Resolves attack -> Idle
        Assert.True(enemy.Hp < enemy.MaxHp);
        Assert.Equal(UnitState.Idle, attacker.UnitState);
    }
}
