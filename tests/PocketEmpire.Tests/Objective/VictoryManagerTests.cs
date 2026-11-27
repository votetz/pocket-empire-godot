using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Objective;
using PocketEmpire.Tiles;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Tests.Objective;

public class VictoryManagerTests
{
    public VictoryManagerTests()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "resources", "units.json");
        UnitConfig.LoadFromJson(File.ReadAllText(path));
    }

    [Fact]
    public void Events_AwardExpectedVictoryPoints()
    {
        var bus = new GameEventBus();
        var f1 = new Faction(1, "F1", 0);
        var f2 = new Faction(2, "F2", 1);

        var killer = UnitFactory.Create(UnitType.Light, "u1", "Killer", 0, 0, "1");
        var victim = UnitFactory.Create(UnitType.Light, "u2", "Victim", 1, 0, "2");
        var settler = UnitFactory.Create(UnitType.Settler, "u3", "Settler", 2, 0, "1");
        var worker = UnitFactory.Create(UnitType.Worker, "u4", "Worker", 3, 0, "1");
        var city = new City("c1", 2, 0, "City1", 50, 50, 1, 5, "1", "l1", 2);
        f1.AddCity(city);

        using var vm = new VictoryManager(new[] { f1, f2 }, bus);

        bus.Publish(new GameEvent.UnitDied(victim, killer));         // +5
        bus.Publish(new GameEvent.CityFounded(city, settler));       // +10
        bus.Publish(new GameEvent.TileImproved(new Tile(3, 0, TileType.Grass), worker)); // +3
        bus.Publish(new GameEvent.TurnStarted(1, f1));               // +1 (1 city)

        Assert.Equal(19, f1.VictoryPoints);
        Assert.Equal(0, f2.VictoryPoints);
    }

    [Fact]
    public void CheckTimerVictory_AtTurn50_EndsGameWithHighestVpWinner()
    {
        var bus = new GameEventBus();
        var f1 = new Faction(1, "F1", 0) { VictoryPoints = 15 };
        var f2 = new Faction(2, "F2", 1) { VictoryPoints = 40 };

        GameEvent.GameOver? published = null;
        using var sub = bus.Subscribe(e =>
        {
            if (e is GameEvent.GameOver go) published = go;
        });

        using var vm = new VictoryManager(new[] { f1, f2 }, bus);

        vm.CheckTimerVictory(49);
        Assert.False(vm.GameOver);

        vm.CheckTimerVictory(50);
        Assert.True(vm.GameOver);
        Assert.Same(f2, vm.Winner);
        Assert.NotNull(published);
        Assert.Same(f2, published!.Winner);
    }

    [Fact]
    public void CheckEliminationVictory_OneAlive_EndsGame()
    {
        var bus = new GameEventBus();
        var f1 = new Faction(1, "F1", 0) { IsAlive = true };
        var f2 = new Faction(2, "F2", 1) { IsAlive = false };

        using var vm = new VictoryManager(new[] { f1, f2 }, bus);
        vm.CheckEliminationVictory(new[] { f1, f2 });

        Assert.True(vm.GameOver);
        Assert.Same(f1, vm.Winner);
    }
}
