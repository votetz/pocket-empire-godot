using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Pathfinding;
using PocketEmpire.Simulation;
using PocketEmpire.Tiles;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Fsm;

internal static class FsmHelpers
{
    public static void ResolveCombatOnMap(Unit attacker, Unit defender, PocketEmpire.World.World world)
    {
        var attackerFaction = FindFaction(world, attacker.FactionId);
        var defenderFaction = FindFaction(world, defender.FactionId);

        int defTerrainBonus = CombatResolver.CalculateDefenderTerrainBonus(world, defender.Q, defender.R, defenderFaction);
        int atkTerrainMod = CombatResolver.CalculateAttackerTerrainModifier(world, attacker.Q, attacker.R);

        CombatResolver.ResolveCombat(attacker, defender, defTerrainBonus, atkTerrainMod, attackerFaction, defenderFaction);
    }

    public static Faction? FindFaction(PocketEmpire.World.World world, string factionId) =>
        world.Factions.FirstOrDefault(f => f.Id.ToString() == factionId);

    public static City? FindNearestFriendlyCity(Unit unit, PocketEmpire.World.World world)
    {
        City? nearest = null;
        int minDist = int.MaxValue;

        foreach (var faction in world.Factions)
        {
            if (faction.Id.ToString() != unit.FactionId) continue;
            foreach (var city in faction.Cities)
            {
                if (!city.IsAlive) continue;
                int dist = HexUtils.GetDistance(unit.Q, unit.R, city.Q, city.R);
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = city;
                }
            }
        }
        return nearest;
    }

    public static bool TryStepTo(Unit unit, int nextQ, int nextR, PocketEmpire.World.World world)
    {
        var tile = world.Map.GetTile(nextQ, nextR);
        if (tile is null) return false;

        int cost = tile.Type.MovementCost();
        if (unit.RemainingOD < cost || world.IsTileOccupied(nextQ, nextR, unit))
            return false;

        int fromQ = unit.Q;
        int fromR = unit.R;
        unit.SpendOD(cost);
        unit.Q = nextQ;
        unit.R = nextR;
        GameEventBus.Default.Publish(new GameEvent.UnitMoved(unit, fromQ, fromR, unit.Q, unit.R));
        return true;
    }

    public static void BlinkAwayFrom(Unit unit, Unit enemy, PocketEmpire.World.World world)
    {
        int bestQ = unit.Q;
        int bestR = unit.R;
        int bestScore = int.MinValue;

        int range = unit.BlinkRange;
        for (int dq = -range; dq <= range; dq++)
        {
            for (int dr = Math.Max(-range, -dq - range); dr <= Math.Min(range, -dq + range); dr++)
            {
                if (dq == 0 && dr == 0) continue;
                int nq = unit.Q + dq;
                int nr = unit.R + dr;

                if (!world.Map.IsInBounds(nq, nr)) continue;
                var tile = world.Map.GetTile(nq, nr);
                if (tile is null || tile.Type.BlocksMovement()) continue;
                if (world.IsTileOccupied(nq, nr, unit)) continue;

                int distFromEnemy = HexUtils.GetDistance(nq, nr, enemy.Q, enemy.R);
                int distToSelf = HexUtils.GetDistance(nq, nr, unit.Q, unit.R);
                int score = distFromEnemy * 2 - distToSelf;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestQ = nq;
                    bestR = nr;
                }
            }
        }

        if (bestQ != unit.Q || bestR != unit.R)
        {
            int fromQ = unit.Q;
            int fromR = unit.R;
            unit.Q = bestQ;
            unit.R = bestR;
            unit.SpendOD(unit.RemainingOD);
            GameEventBus.Default.Publish(new GameEvent.MageBlinked(unit, fromQ, fromR, bestQ, bestR));
        }
    }

    public static bool IsCombatUnit(UnitType type) => type is
        UnitType.Light or UnitType.Heavy or UnitType.Guardian or
        UnitType.Archer or UnitType.Mage or UnitType.Catapult or UnitType.Knight;

    public static int GetGatherThreshold(UnitType type) => type switch
    {
        UnitType.Heavy or UnitType.Guardian or UnitType.Light => 1,
        UnitType.Archer or UnitType.Mage or UnitType.Catapult => 2,
        _ => 0
    };

    public static int CountNearbyAllies(Unit unit, PocketEmpire.World.World world, int gatherRadius)
    {
        int count = 0;
        foreach (var other in world.GetAllUnits())
        {
            if (other == unit || !other.IsAlive) continue;
            if (other.FactionId != unit.FactionId) continue;
            if (!IsCombatUnit(other.UnitType)) continue;
            if (HexUtils.GetDistance(unit.Q, unit.R, other.Q, other.R) <= gatherRadius)
                count++;
        }
        return count;
    }
}
