using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Tech;
using PocketEmpire.Tiles;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Simulation;

public class UnitSpawner
{
    private readonly PocketEmpire.World.World _world;
    private readonly Dictionary<int, FogMap> _fogMaps;
    private readonly AIProductionStrategy _aiProductionStrategy;
    private readonly TechTree _techTree = new();
    private readonly GameEventBus _eventBus;
    private readonly Random _rng;
    private int _unitCounter;

    public UnitSpawner(
        PocketEmpire.World.World world,
        Dictionary<int, FogMap> fogMaps,
        AIProductionStrategy aiProductionStrategy,
        GameEventBus? eventBus = null,
        Random? rng = null)
    {
        _world = world;
        _fogMaps = fogMaps;
        _aiProductionStrategy = aiProductionStrategy;
        _eventBus = eventBus ?? GameEventBus.Default;
        _rng = rng ?? new Random();
    }

    public void TrySpawnUnit(City city, Faction faction, int currentTurn)
    {
        var buildingChoice = ChooseBuildingForCity(city, faction);
        if (buildingChoice is not null)
        {
            int buildingCost = buildingChoice.ProductionCost;
            if (faction.Config is not null && buildingChoice.Name == "Walls" && faction.Config.WallCostReductionPercent > 0)
                buildingCost = buildingCost * (100 - faction.Config.WallCostReductionPercent) / 100;

            if (city.AccumulatedProduction >= buildingCost)
            {
                city.AddBuilding(buildingChoice);
                city.AccumulatedProduction -= buildingCost;
                _eventBus.Publish(new GameEvent.BuildingBuilt(city, buildingChoice));
                return;
            }
        }

        int armyCap = CalculateArmyCap(faction);
        bool isCombatSelected = city.CurrentProductionType is not (null or UnitType.Settler or UnitType.Worker);
        if (isCombatSelected)
        {
            int combatCount = faction.Units.Count(u => u.UnitType is not (UnitType.Settler or UnitType.Worker));
            if (combatCount >= armyCap)
                return;
        }

        if (city.CurrentProductionType is null)
        {
            var queued = city.PollNextFromQueue();
            if (queued is UnitType queuedType)
            {
                var queuedStats = UnitConfig.GetConfig(queuedType);
                if (queuedStats.RequiredTech is null || faction.HasTech(queuedStats.RequiredTech))
                    city.CurrentProductionType = queuedType;
            }

            if (city.CurrentProductionType is null)
            {
                if (faction.IsAI && _fogMaps.TryGetValue(faction.Id, out var fogMap))
                {
                    var aiWorld = new VisibleWorld(_world, fogMap, faction.Id.ToString());
                    _aiProductionStrategy.ChooseProductionForAI(city, faction, aiWorld, currentTurn);
                }
                if (city.CurrentProductionType is null) return;
            }
        }

        var prodType = city.CurrentProductionType.Value;
        var unitStats = UnitConfig.GetConfig(prodType);
        if (unitStats.RequiredTech is not null && !faction.HasTech(unitStats.RequiredTech))
        {
            city.CurrentProductionType = null;
            return;
        }

        int cost = ApplyFactionCostReductions(prodType, unitStats.Cost, faction.Config);
        bool isCivilian = prodType is UnitType.Settler or UnitType.Worker;
        bool spawned = false;

        if (city.AccumulatedProduction >= cost && (isCivilian || faction.Gold >= cost))
        {
            var spawn = FindSpawnTile(city, prodType);
            if (spawn is null)
            {
                city.CurrentProductionType = null;
            }
            else
            {
                string unitId = $"{prodType.ToString().ToLowerInvariant()}_{++_unitCounter}";
                var unit = UnitFactory.Create(prodType, unitId, UnitNamesLoader.GetRandomName(), spawn.Value.Q, spawn.Value.R, city.FactionId);

                if (faction.Config is not null && faction.Config.MovementBonus != 0)
                    unit.MovementBonus = faction.Config.MovementBonus;

                if (prodType == UnitType.Heavy && faction.Config is not null && faction.Config.HeavyHpBonus != 0)
                {
                    unit.Hp += faction.Config.HeavyHpBonus;
                    unit.MaxHp += faction.Config.HeavyHpBonus;
                }

                if (prodType == UnitType.Mage)
                {
                    unit.AbilityType = _aiProductionStrategy.ChooseAbilityType(_rng);
                    var mageStats = UnitConfig.GetConfig(UnitType.Mage);
                    string abilityKey = unit.AbilityType.Value.ToString().ToUpperInvariant();
                    if (mageStats.RoleByAbility is not null && mageStats.RoleByAbility.TryGetValue(abilityKey, out var mappedRole))
                        unit.UnitRole = mappedRole;
                }

                int cityAttackBonus = city.GetAttackBonus();
                if (cityAttackBonus > 0)
                    unit.Attack += cityAttackBonus;

                faction.AddUnit(unit);
                faction.SpendGold(cost);
                city.AccumulatedProduction -= cost;
                _world.InvalidateCache();
                _eventBus.Publish(new GameEvent.UnitSpawned(unit));
                spawned = true;
            }
        }

        if (spawned)
        {
            city.CurrentProductionType = null;
            city.AccumulatedProduction = 0;
        }
    }

    private static int ApplyFactionCostReductions(UnitType type, int baseCost, FactionConfig? config)
    {
        if (config is null) return baseCost;
        return type switch
        {
            UnitType.Light => Math.Max(1, baseCost - config.LightUnitCostReduction),
            UnitType.Catapult => Math.Max(1, baseCost - config.CatapultCostReduction),
            UnitType.Mage => Math.Max(1, baseCost - config.MageCostReduction),
            _ => baseCost
        };
    }

    private (int Q, int R)? FindSpawnTile(City city, UnitType unitType) =>
        FindSpawnTileInRadius(city, 1, unitType) ?? FindSpawnTileInRadius(city, 2, unitType);

    private (int Q, int R)? FindSpawnTileInRadius(City city, int radius, UnitType unitType)
    {
        var movementType = UnitConfig.GetConfig(unitType).MovementType;
        for (int dq = -radius; dq <= radius; dq++)
        {
            for (int dr = Math.Max(-radius, -dq - radius); dr <= Math.Min(radius, -dq + radius); dr++)
            {
                if (dq == 0 && dr == 0) continue;
                int nq = city.Q + dq;
                int nr = city.R + dr;

                if (!_world.Map.IsInBounds(nq, nr)) continue;
                var tile = _world.Map.GetTile(nq, nr);
                if (tile is null || _world.IsTileOccupied(nq, nr)) continue;

                var type = tile.Type;
                bool canSpawn = movementType == MovementType.Ground
                    ? !type.IsWater() && !type.BlocksMovement()
                    : !type.BlocksMovement();

                if (canSpawn)
                    return (nq, nr);
            }
        }
        return null;
    }

    private BuildingConfig? ChooseBuildingForCity(City city, Faction faction)
    {
        var researched = faction.ResearchedTechs;
        BuildingConfig? best = null;
        foreach (var building in BuildingConfigLoader.GetAll())
        {
            if (city.HasBuilding(building.Name)) continue;
            if (!_techTree.IsBuildingUnlocked(building.RequiredTech, researched)) continue;
            if (building.RequiresBuilding is not null && !city.HasBuilding(building.RequiresBuilding)) continue;
            if (best is null || building.Priority < best.Priority)
                best = building;
        }
        return best;
    }

    private static int CalculateArmyCap(Faction faction)
    {
        int cities = faction.CityCount;
        int totalBuildings = faction.Cities.Where(c => c.IsAlive).Sum(c => c.Buildings.Count);
        return Math.Max(4, (cities * 5) + (totalBuildings / 3));
    }
}
