using PocketEmpire.Entities;
using PocketEmpire.Pathfinding;
using PocketEmpire.World;

namespace PocketEmpire.Fsm;

public class GatheringState : State
{
    private const int GatherRadius = 2;

    public void Enter(Unit unit) { }

    public void Update(Unit unit, PocketEmpire.World.World world)
    {
        if (unit.Hp < unit.MaxHp * 0.5)
        {
            unit.ChangeState(new FleeState(), UnitState.Fleeing);
            return;
        }

        int nearbyAllies = FsmHelpers.CountNearbyAllies(unit, world, GatherRadius);
        if (nearbyAllies >= FsmHelpers.GetGatherThreshold(unit.UnitType))
        {
            var enemy = world.FindNearestEnemy(unit);
            if (enemy is not null)
            {
                int dist = HexUtils.GetDistance(unit.Q, unit.R, enemy.Q, enemy.R);
                if (dist <= unit.Range)
                    unit.ChangeState(new AttackState(), UnitState.Attacking);
                else if (unit.Range > 1)
                    unit.ChangeState(new SkirmishState(), UnitState.Skirmish);
                else
                    unit.ChangeState(new ChaseState(), UnitState.Chase);
            }
            return;
        }

        var target = FindNearestAlly(unit, world);
        if (target is null)
        {
            unit.ChangeState(new WanderState(), UnitState.Wander);
            return;
        }

        int distToAlly = HexUtils.GetDistance(unit.Q, unit.R, target.Q, target.R);
        if (distToAlly <= 1 || unit.RemainingOD <= 0) return;

        var path = Pathfinder.FindPath(world, unit.Q, unit.R, target.Q, target.R, unit);
        for (int i = 1; i < path.Count && unit.RemainingOD > 0; i++)
        {
            if (!FsmHelpers.TryStepTo(unit, path[i].Q, path[i].R, world))
                break;
        }
    }

    private static Unit? FindNearestAlly(Unit unit, PocketEmpire.World.World world) =>
        world.GetAllUnits()
            .Where(u => u != unit && u.IsAlive && u.FactionId == unit.FactionId && FsmHelpers.IsCombatUnit(u.UnitType))
            .MinBy(u => HexUtils.GetDistance(unit.Q, unit.R, u.Q, u.R));

    public void Exit(Unit unit) { }
}
