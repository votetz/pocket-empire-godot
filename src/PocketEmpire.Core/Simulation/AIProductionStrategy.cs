using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Tech;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Simulation;

public class AIProductionStrategy
{
    private readonly Random _rng;

    public AIProductionStrategy(Random? rng = null)
    {
        _rng = rng ?? new Random();
    }

    public void ChooseProductionForAI(City city, Faction faction, PocketEmpire.World.World aiWorld, int currentTurn)
    {
        long workerCount = CountUnitsByType(faction, UnitType.Worker);
        long settlerCount = CountUnitsByType(faction, UnitType.Settler);
        long scoutCount = CountUnitsByType(faction, UnitType.Scout);

        long heavyCount = CountUnitsByType(faction, UnitType.Heavy)
            + CountUnitsByType(faction, UnitType.Guardian)
            + CountUnitsByType(faction, UnitType.Knight);
        long lightCount = CountUnitsByType(faction, UnitType.Light);
        long rangedCount = CountUnitsByType(faction, UnitType.Archer)
            + CountUnitsByType(faction, UnitType.Mage)
            + CountUnitsByType(faction, UnitType.Catapult);

        long combatTotal = heavyCount + lightCount + rangedCount;

        if (faction.CityCount == 1 && currentTurn >= 5 && settlerCount == 0)
        {
            city.CurrentProductionType = UnitType.Settler;
            return;
        }

        if (faction.Gold < 5)
        {
            if (_rng.NextDouble() < 0.5)
            {
                city.CurrentProductionType = UnitType.Light;
            }
            else
            {
                UnitType[] cheap = { UnitType.Light, UnitType.Archer, UnitType.Scout };
                city.CurrentProductionType = cheap[_rng.Next(cheap.Length)];
            }
            return;
        }

        if (faction.CityCount < 5 && settlerCount < 2 && combatTotal >= 1 && _rng.NextDouble() < 0.5)
        {
            city.CurrentProductionType = UnitType.Settler;
            return;
        }

        if (workerCount < faction.CityCount && workerCount < 3 && _rng.NextDouble() < 0.15)
        {
            city.CurrentProductionType = UnitType.Worker;
            return;
        }

        if (scoutCount == 0)
        {
            city.CurrentProductionType = UnitType.Scout;
            return;
        }

        Unit? nearest = null;
        int minDist = int.MaxValue;
        foreach (var enemy in aiWorld.GetAllUnits())
        {
            if (enemy.FactionId == faction.Id.ToString() || !enemy.IsAlive) continue;
            int dist = HexUtils.GetDistance(city.Q, city.R, enemy.Q, enemy.R);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = enemy;
            }
        }

        if (nearest is not null && minDist <= 10 && faction.HasTech("CAVALRY") && _rng.NextDouble() < 0.3)
        {
            city.CurrentProductionType = UnitType.Knight;
            return;
        }

        if (nearest is not null && minDist <= 10)
        {
            var mostCommon = FindMostCommonEnemyType(aiWorld, faction);
            if (mostCommon is UnitType commonType)
            {
                var counter = GetCounterUnit(commonType, _rng);
                if (faction.Gold >= UnitConfig.GetConfig(counter).Cost)
                {
                    city.CurrentProductionType = counter;
                    return;
                }
            }
        }

        if (combatTotal == 0)
        {
            city.CurrentProductionType = UnitType.Light;
            return;
        }

        double frontlinePct = (double)heavyCount / combatTotal;
        double lightPct = (double)lightCount / combatTotal;
        double rangedPct = (double)rangedCount / combatTotal;

        double frontlineNeed = Math.Max(0, 0.35 - frontlinePct);
        double lightNeed = Math.Max(0, 0.35 - lightPct);
        double rangedNeed = Math.Max(0, 0.30 - rangedPct);

        double totalNeed = frontlineNeed + lightNeed + rangedNeed;

        if (totalNeed <= 0)
        {
            UnitType[] combat =
            {
                UnitType.Light, UnitType.Archer, UnitType.Heavy,
                UnitType.Mage, UnitType.Catapult, UnitType.Guardian, UnitType.Knight
            };
            city.CurrentProductionType = combat[_rng.Next(combat.Length)];
            return;
        }

        double roll = _rng.NextDouble() * totalNeed;
        if (roll < frontlineNeed)
        {
            city.CurrentProductionType = _rng.Next(2) == 0 ? UnitType.Heavy : UnitType.Guardian;
        }
        else if (roll < frontlineNeed + lightNeed)
        {
            city.CurrentProductionType = UnitType.Light;
        }
        else
        {
            UnitType[] ranged = { UnitType.Archer, UnitType.Mage, UnitType.Catapult };
            city.CurrentProductionType = ranged[_rng.Next(ranged.Length)];
        }
    }

    public UnitType GetCounterUnit(UnitType enemyType, Random rng) => enemyType switch
    {
        UnitType.Heavy or UnitType.Guardian or UnitType.Knight =>
            rng.Next(2) == 0 ? UnitType.Mage : UnitType.Archer,
        UnitType.Light or UnitType.Scout =>
            rng.Next(3) == 0 ? UnitType.Knight : (rng.Next(2) == 0 ? UnitType.Heavy : UnitType.Guardian),
        UnitType.Archer or UnitType.Mage =>
            rng.Next(3) == 0 ? UnitType.Knight : (rng.Next(2) == 0 ? UnitType.Light : UnitType.Scout),
        UnitType.Catapult or UnitType.Settler or UnitType.Worker => UnitType.Light,
        _ => UnitType.Light
    };

    public UnitType? FindMostCommonEnemyType(PocketEmpire.World.World world, Faction faction)
    {
        var counts = new Dictionary<UnitType, int>();
        string myId = faction.Id.ToString();

        foreach (var enemy in world.GetAllUnits())
        {
            if (enemy.FactionId == myId || !enemy.IsAlive) continue;
            if (enemy.UnitType is UnitType.Settler or UnitType.Worker) continue;

            counts[enemy.UnitType] = counts.GetValueOrDefault(enemy.UnitType) + 1;
        }

        if (counts.Count == 0) return null;
        return counts.MaxBy(kv => kv.Value).Key;
    }

    public long CountUnitsByType(Faction faction, UnitType type) =>
        faction.Units.Count(u => u.IsAlive && u.UnitType == type);

    public AbilityType ChooseAbilityType(Random rng)
    {
        var types = Enum.GetValues<AbilityType>();
        return types[rng.Next(types.Length)];
    }

    public string? ChooseTech(Faction faction, TechTree techTree)
    {
        var available = techTree.GetAvailable(faction.ResearchedTechs);
        if (available.Count == 0) return null;
        return available[_rng.Next(available.Count)].Id;
    }
}
