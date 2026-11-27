using PocketEmpire.Entities;
using PocketEmpire.Pathfinding;
using PocketEmpire.Tiles;
using PocketEmpire.World;

namespace PocketEmpire.Fsm;

public class SkirmishState : State
{
    public void Enter(Unit unit) { }

    public void Update(Unit unit, PocketEmpire.World.World world)
    {
        if (unit.Hp < unit.MaxHp * 0.5)
        {
            unit.ChangeState(new FleeState(), UnitState.Fleeing);
            return;
        }

        var target = world.FindNearestHostile(unit);
        if (target is null)
        {
            unit.ChangeState(new IdleState(), UnitState.Idle);
            return;
        }

        int dist = HexUtils.GetDistance(unit.Q, unit.R, target.Q, target.R);
        int range = unit.Range;

        if (dist <= range)
        {
            FsmHelpers.ResolveCombatOnMap(unit, target, world);

            if (unit.BlinkRange > 0 && unit.RemainingOD > 0)
                FsmHelpers.BlinkAwayFrom(unit, target, world);
            else if (dist < range && unit.RemainingOD > 0)
                RetreatFrom(unit, target, world);
        }
        else
        {
            var path = Pathfinder.FindPath(world, unit.Q, unit.R, target.Q, target.R, unit);
            if (path.Count > 1)
            {
                for (int i = 1; i < path.Count && unit.RemainingOD > 0; i++)
                {
                    var next = path[i];
                    int distAfterStep = HexUtils.GetDistance(next.Q, next.R, target.Q, target.R);
                    if (distAfterStep < range) break;

                    if (!FsmHelpers.TryStepTo(unit, next.Q, next.R, world))
                        break;

                    if (distAfterStep == range) break;
                }

                int newDist = HexUtils.GetDistance(unit.Q, unit.R, target.Q, target.R);
                if (newDist <= range)
                    FsmHelpers.ResolveCombatOnMap(unit, target, world);
            }
        }

        unit.ChangeState(new IdleState(), UnitState.Idle);
    }

    private static void RetreatFrom(Unit unit, Unit target, PocketEmpire.World.World world)
    {
        if (unit.RemainingOD <= 0) return;

        int currentDist = HexUtils.GetDistance(unit.Q, unit.R, target.Q, target.R);
        int bestQ = unit.Q;
        int bestR = unit.R;
        int bestDist = currentDist;
        int bestCost = int.MaxValue;

        foreach (var (dq, dr) in HexUtils.Directions)
        {
            int nq = unit.Q + dq;
            int nr = unit.R + dr;

            if (!world.Map.IsInBounds(nq, nr)) continue;
            var tile = world.Map.GetTile(nq, nr);
            if (tile is null || tile.Type.BlocksMovement()) continue;
            if (world.IsTileOccupied(nq, nr, unit)) continue;

            int cost = tile.Type.MovementCost();
            int newDist = HexUtils.GetDistance(nq, nr, target.Q, target.R);

            if (newDist > bestDist || (newDist == bestDist && cost < bestCost))
            {
                bestDist = newDist;
                bestCost = cost;
                bestQ = nq;
                bestR = nr;
            }
        }

        if ((bestQ != unit.Q || bestR != unit.R) && unit.RemainingOD >= bestCost)
            FsmHelpers.TryStepTo(unit, bestQ, bestR, world);
    }

    public void Exit(Unit unit) { }
}
