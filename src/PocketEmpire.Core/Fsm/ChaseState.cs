using PocketEmpire.Entities;
using PocketEmpire.Pathfinding;
using PocketEmpire.World;

namespace PocketEmpire.Fsm;

public class ChaseState : State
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
        if (dist <= 1)
        {
            unit.ChangeState(new AttackState(), UnitState.Attacking);
        }
        else if (unit.RemainingOD > 0)
        {
            var path = Pathfinder.FindPath(world, unit.Q, unit.R, target.Q, target.R, unit);
            if (path.Count > 1)
                FsmHelpers.TryStepTo(unit, path[1].Q, path[1].R, world);
        }
    }

    public void Exit(Unit unit) { }
}
