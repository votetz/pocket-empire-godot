using PocketEmpire.Config;
using PocketEmpire.Diplomacy;
using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Simulation;
using PocketEmpire.Tiles;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Tests.Simulation;

public class SimulationIntegrationTests
{
    public SimulationIntegrationTests()
    {
        GameConfigLoader.LoadAllFromDirectory(Path.Combine(AppContext.BaseDirectory, "resources"));
    }

    private static PocketEmpire.World.World CreateGrassWorld(int size, List<Faction> factions, DiplomacyManager dm)
    {
        var tiles = new Tile[size, size];
        for (int c = 0; c < size; c++)
            for (int r = 0; r < size; r++)
                tiles[c, r] = TileFactory.Create(c - (r - (r & 1)) / 2, r, TileType.Grass);

        return new PocketEmpire.World.World(new Map(size, size, tiles), factions, dm);
    }

    [Fact]
    public void UnitMover_MovesUnitAlongPathAndPublishesEvent()
    {
        var bus = new GameEventBus();
        var movedEvents = new List<GameEvent.UnitMoved>();
        using var sub = bus.Subscribe(e =>
        {
            if (e is GameEvent.UnitMoved m) movedEvents.Add(m);
        });

        var dm = new DiplomacyManager(bus);
        var f1 = new Faction(1, "F1", 0);
        var unit = UnitFactory.Create(UnitType.Scout, "s1", "Scout", 1, 1, "1");
        f1.AddUnit(unit);
        var world = CreateGrassWorld(10, new List<Faction> { f1 }, dm);

        var mover = new UnitMover(bus);
        mover.MoveUnitAlongPath(unit, world, 3, 1, f1);

        Assert.Equal(3, unit.Q);
        Assert.Equal(1, unit.R);
        Assert.NotEmpty(movedEvents);
    }

    [Fact]
    public void UnitSpawner_BuildsWallsWithDiscountThenSpawnsUnit()
    {
        var bus = new GameEventBus();
        var dm = new DiplomacyManager(bus);
        var f1 = new Faction(1, "The Rams", 0)
        {
            Gold = 50,
            Config = FactionConfigLoader.GetConfig("stone_rams")
        };
        var city = new City("c1", 4, 4, "Keep", 50, 50, 3, 10, "1", "l1", 5)
        {
            AccumulatedProduction = 5 // Walls cost 10, stone_rams get 50% discount -> 5
        };
        f1.AddCity(city);

        var world = CreateGrassWorld(10, new List<Faction> { f1 }, dm);
        var fogs = new Dictionary<int, FogMap> { [1] = new FogMap(world.Map) };
        var spawner = new UnitSpawner(world, fogs, new AIProductionStrategy(new Random(1)), bus, new Random(1));

        spawner.TrySpawnUnit(city, f1, currentTurn: 1);
        Assert.True(city.HasBuilding("Walls"));
        Assert.Equal(75, city.MaxHp); // 50 + 25 HP bonus from Walls

        // Now queue a Light unit and accumulate enough production
        city.EnqueueProduction(UnitType.Light);
        city.AccumulatedProduction = 10;
        spawner.TrySpawnUnit(city, f1, currentTurn: 2);

        Assert.Single(f1.Units);
        Assert.Equal(UnitType.Light, f1.Units[0].UnitType);
    }

    [Fact]
    public void TurnManager_NonPlayerMode_PausesForInputThenAdvancesOnEndPlayerTurn()
    {
        var bus = new GameEventBus();
        var setup = new GameSetup(25, 25, new Random(7));
        setup.Setup(seed: 12345, eventBus: bus);
        setup.Factions[0].IsAI = false;

        using var tm = new TurnManager(setup.Factions, setup.World, setup.FogMaps, setup.DiplomacyManager, bus, new Random(7));

        tm.NextTurn();
        Assert.True(tm.IsWaitingForPlayerInput);
        Assert.Equal(setup.Factions[0], tm.CurrentFaction);

        tm.EndPlayerTurn();
        Assert.False(tm.IsWaitingForPlayerInput);
        Assert.Equal(setup.Factions[1], tm.CurrentFaction);
    }

    [Fact]
    public void GameRunner_FullHeadlessAiSimulation_CompletesWithoutErrors()
    {
        var bus = new GameEventBus();
        var setup = new GameSetup(25, 25, new Random(99));
        setup.Setup(seed: 999, eventBus: bus);

        using var runner = new GameRunner(setup, bus, new Random(99));
        runner.Run(maxTurns: 30);

        Assert.True(runner.TurnManager.CurrentTurn > 1);
        Assert.NotEmpty(runner.TurnManager.GetRankedFactions());
    }
}
