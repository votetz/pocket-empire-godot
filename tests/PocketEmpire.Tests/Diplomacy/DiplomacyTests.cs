using PocketEmpire.Config;
using PocketEmpire.Diplomacy;
using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Tiles;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Tests.Diplomacy;

public class DiplomacyTests
{
    public DiplomacyTests()
    {
        UnitConfig.LoadFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "units.json")));
        CasusBelliConfigLoader.LoadFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "casus_belli.json")));
    }

    private static PocketEmpire.World.World CreateGrassWorld(int size, List<Faction> factions, DiplomacyManager dm)
    {
        var tiles = new Tile[size, size];
        for (int c = 0; c < size; c++)
            for (int r = 0; r < size; r++)
                tiles[c, r] = TileFactory.Create(c - (r - (r & 1)) / 2, r, TileType.Grass);

        return new PocketEmpire.World.World(new Map(size, size, tiles), factions, dm);
    }

    [Theory]
    [InlineData(-100, DiplomaticStatus.War)]
    [InlineData(-30, DiplomaticStatus.War)]
    [InlineData(-29, DiplomaticStatus.Neutral)]
    [InlineData(0, DiplomaticStatus.Neutral)]
    [InlineData(29, DiplomaticStatus.Neutral)]
    [InlineData(30, DiplomaticStatus.Allied)]
    [InlineData(69, DiplomaticStatus.Allied)]
    [InlineData(70, DiplomaticStatus.Devoted)]
    [InlineData(100, DiplomaticStatus.Devoted)]
    public void DiplomaticStatus_FromValue_MapsExpectedTier(int rep, DiplomaticStatus expected)
    {
        Assert.Equal(expected, DiplomaticStatusHelper.FromValue(rep));
    }

    [Fact]
    public void DiplomacyManager_WarPeaceAlliance_LifecycleAndEvents()
    {
        var bus = new GameEventBus();
        var events = new List<GameEvent>();
        using var sub = bus.Subscribe(events.Add);

        var dm = new DiplomacyManager(bus);
        var f1 = new Faction(1, "F1", 0);
        var f2 = new Faction(2, "F2", 1);
        f1.AddCity(new City("c1", 1, 1, "C1", 50, 50, 3, 10, "1", "l1", 2));
        f1.AddCity(new City("c2", 2, 2, "C2", 50, 50, 3, 10, "1", "l1", 2));
        f2.AddCity(new City("c3", 10, 10, "C3", 50, 50, 3, 10, "2", "l2", 2));

        dm.Init(new[] { f1, f2 });
        Assert.Equal(DiplomaticStatus.Neutral, dm.GetStatus(1, 2));

        dm.DeclareWar(f1, f2, currentTurn: 25, reason: "BORDER_INCURSION");
        Assert.True(dm.IsHostile(1, 2));
        Assert.Equal(1, f1.ActiveWarCount);
        Assert.Equal(1, f2.ActiveWarCount);
        Assert.Equal(5, dm.GetWarDuration(1, 2, currentTurn: 30));
        Assert.Equal(1, dm.GetCitiesLostInWar(1, 2, currentCities: 1));
        Assert.Contains(events, e => e is GameEvent.WarDeclared);

        dm.MakePeace(f1, f2);
        Assert.False(dm.IsHostile(1, 2));
        Assert.Equal(0, f1.ActiveWarCount);
        Assert.Equal(0, dm.GetReputation(1, 2));
        Assert.Contains(events, e => e is GameEvent.PeaceDeclared);

        dm.FormAlliance(f1, f2);
        Assert.True(dm.IsAllied(1, 2));
        Assert.Equal(45, dm.GetReputation(1, 2));
        Assert.Contains(events, e => e is GameEvent.AllianceFormed);
    }

    [Fact]
    public void CasusBelliManager_RespectsPeacePeriodReputationAndCooldowns()
    {
        var dm = new DiplomacyManager();
        var f1 = new Faction(1, "F1", 0);
        var f2 = new Faction(2, "F2", 1);
        f1.AddCity(new City("c1", 5, 5, "C1", 50, 50, 3, 10, "1", "l1", 2));
        f2.AddUnit(UnitFactory.Create(UnitType.Light, "u2", "Intruder", 6, 5, "2")); // within radius 5

        dm.Init(new[] { f1, f2 });
        var world = CreateGrassWorld(15, new List<Faction> { f1, f2 }, dm);
        var cbManager = new CasusBelliManager();

        // Turn < 20 -> null
        dm.ModifyReputation(1, 2, -40);
        Assert.Null(cbManager.FindReason(f1, f2, world, dm, currentTurn: 19));

        // Turn >= 20 and rep <= -30 -> BORDER_INCURSION
        var reason = cbManager.FindReason(f1, f2, world, dm, currentTurn: 20);
        Assert.NotNull(reason);
        Assert.Equal("BORDER_INCURSION", reason!.Id);

        // Cooldown from casus_belli.json for BORDER_INCURSION is 5 turns
        cbManager.OnWarDeclared(reason.Id, f1, f2, currentTurn: 20);
        Assert.Null(cbManager.FindReason(f1, f2, world, dm, currentTurn: 24));

        cbManager.TickCooldowns(currentTurn: 25);
        Assert.Equal("BORDER_INCURSION", cbManager.FindReason(f1, f2, world, dm, currentTurn: 25)?.Id);
    }

    [Fact]
    public void IndividualCasusBelliChecks_MatchJavaRules()
    {
        var dm = new DiplomacyManager();
        var f1 = new Faction(1, "F1", 0);
        var f2 = new Faction(2, "F2", 1);
        f1.AddCity(new City("c1", 2, 2, "C1", 50, 50, 3, 10, "1", "l1", 2));
        f1.AddCity(new City("c2", 3, 2, "C2", 50, 50, 3, 10, "1", "l1", 2));
        f2.AddCity(new City("c3", 5, 2, "C3", 50, 50, 3, 10, "2", "l2", 2));

        f1.AddUnit(UnitFactory.Create(UnitType.Heavy, "h1", "H1", 2, 2, "1"));
        f1.AddUnit(UnitFactory.Create(UnitType.Heavy, "h2", "H2", 3, 2, "1"));
        f2.AddUnit(UnitFactory.Create(UnitType.Light, "l1", "L1", 5, 2, "2"));

        var world = CreateGrassWorld(15, new List<Faction> { f1, f2 }, dm);

        Assert.True(new TerritorialDispute().Check(f1, f2, world, 20));
        Assert.True(new MilitaryDominance().Check(f1, f2, world, 20));
        Assert.True(new WeakNeighbor().Check(f1, f2, world, 20));
    }
}
