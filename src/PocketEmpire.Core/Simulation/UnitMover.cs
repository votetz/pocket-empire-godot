using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Pathfinding;
using PocketEmpire.Tiles;
using PocketEmpire.World;

namespace PocketEmpire.Simulation;

public class UnitMover
{
    private readonly GameEventBus _eventBus;

    public UnitMover(GameEventBus? eventBus = null)
    {
        _eventBus = eventBus ?? GameEventBus.Default;
    }

    public void MoveUnitAlongPath(Unit unit, PocketEmpire.World.World world, int targetQ, int targetR, Faction faction)
    {
        if (unit.BlinkRange > 0)
        {
            BlinkToward(unit, world, targetQ, targetR);
            return;
        }

        while (unit.RemainingOD > 0)
        {
            var path = Pathfinder.FindPath(world, unit.Q, unit.R, targetQ, targetR, unit, faction);
            if (path.Count <= 1) break;

            var next = path[1];
            var tile = world.Map.GetTile(next.Q, next.R);
            if (tile is null) break;

            int cost = tile.Type.MovementCost();
            if (unit.RemainingOD < cost) break;

            int fromQ = unit.Q;
            int fromR = unit.R;
            unit.SpendOD(cost);
            unit.Move(next.Q - fromQ, next.R - fromR);
            _eventBus.Publish(new GameEvent.UnitMoved(unit, fromQ, fromR, unit.Q, unit.R));
        }
    }

    private void BlinkToward(Unit unit, PocketEmpire.World.World world, int targetQ, int targetR)
    {
        if (unit.RemainingOD <= 0) return;

        int bestQ = unit.Q;
        int bestR = unit.R;
        int bestDist = HexUtils.GetDistance(unit.Q, unit.R, targetQ, targetR);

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

                int dist = HexUtils.GetDistance(nq, nr, targetQ, targetR);
                if (dist < bestDist)
                {
                    bestDist = dist;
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
            _eventBus.Publish(new GameEvent.MageBlinked(unit, fromQ, fromR, bestQ, bestR));
        }
    }

    public void MoveUnitTowardEnemy(Unit unit, Faction faction, PocketEmpire.World.World aiWorld)
    {
        var target = aiWorld.FindNearestEnemy(unit);
        if (target is null) return;
        MoveUnitAlongPath(unit, aiWorld, target.Q, target.R, faction);
    }

    public void MoveUnitTowardCity(Unit unit, Faction faction, PocketEmpire.World.World aiWorld)
    {
        City? target = null;
        int minDist = int.MaxValue;

        foreach (var city in faction.Cities)
        {
            if (!city.IsAlive) continue;
            int dist = HexUtils.GetDistance(unit.Q, unit.R, city.Q, city.R);
            if (dist < minDist)
            {
                minDist = dist;
                target = city;
            }
        }

        if (target is null || minDist <= 1) return;
        MoveUnitAlongPath(unit, aiWorld, target.Q, target.R, faction);
    }
}
