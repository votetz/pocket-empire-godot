using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Tiles;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Tests.Events;

public class EventManagerTests
{
    private sealed class DummyDiplomacy : IDiplomacyLookup
    {
        public bool IsHostile(int factionA, int factionB) => false;
    }

    public EventManagerTests()
    {
        UnitConfig.LoadFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "units.json")));
    }

    [Fact]
    public void EventConfigLoader_LoadsEventsJson()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "events.json"));
        EventConfigLoader.LoadFromJson(json);

        var cfg = EventConfigLoader.GetForestFireConfig();
        Assert.Equal(0.001, cfg.Chance, 5);
        Assert.Equal(0.04, cfg.SpreadChance, 5);
        Assert.Equal(3, cfg.BurnDuration);
        Assert.Equal(10, cfg.RecoverDuration);
        Assert.Equal(1, cfg.DamagePerTurn);
    }

    [Fact]
    public void EventManager_ForestBurnsTurnsScorchedAndRecovers()
    {
        var bus = new GameEventBus();
        var events = new List<GameEvent>();
        using var sub = bus.Subscribe(events.Add);

        var tiles = new Tile[1, 1];
        tiles[0, 0] = TileFactory.Create(0, 0, TileType.Forest);

        var faction = new Faction(1, "F1", 0);
        var unit = UnitFactory.Create(UnitType.Light, "u1", "Scout", 0, 0, "1");
        faction.AddUnit(unit);

        var world = new PocketEmpire.World.World(new Map(1, 1, tiles), new List<Faction> { faction }, new DummyDiplomacy());
        var cfg = new ForestFireConfig
        {
            Chance = 1.0,
            SpreadChance = 0.0,
            BurnDuration = 2,
            RecoverDuration = 2,
            DamagePerTurn = 2
        };

        var manager = new EventManager(world, cfg, bus, new Random(1));

        // Turn 1: fire starts (BurningTurns = 2), ProcessBurning ticks down to 1 -> damages unit twice (start + burning) or check unit HP
        manager.ProcessEvents(faction);
        Assert.Contains(events, e => e is GameEvent.ForestFireStarted);
        Assert.True(unit.Hp < unit.MaxHp);

        // Turn 2: BurningTurns reaches 0 -> ScorchedEarth (and ProcessRecovery ticks RecoverTurns 2 -> 1)
        manager.ProcessEvents(faction);
        Assert.Equal(TileType.ScorchedEarth, tiles[0, 0].Type);
        Assert.Contains(events, e => e is GameEvent.ForestBurnt);

        // Turn 3: RecoverTurns reaches 0 -> Forest recovered
        manager.ProcessEvents(faction);
        Assert.Equal(TileType.Forest, tiles[0, 0].Type);
        Assert.Contains(events, e => e is GameEvent.ForestRecovered);
    }
}
