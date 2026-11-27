using PocketEmpire.Entities;
using PocketEmpire.Pathfinding;
using PocketEmpire.Simulation;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Fsm;

public class AttackState : State
{
    public void Enter(Unit unit) { }

    public void Update(Unit unit, PocketEmpire.World.World world)
    {
        if (unit.UnitType == UnitType.Catapult)
        {
            var targetCity = world.FindNearestEnemyCity(unit);
            if (targetCity is not null)
            {
                int cityDist = HexUtils.GetDistance(unit.Q, unit.R, targetCity.Q, targetCity.R);
                if (cityDist <= unit.Range)
                {
                    CombatResolver.ResolveCityAttack(unit, targetCity, world);
                    unit.ChangeState(new IdleState(), UnitState.Idle);
                }
                else
                {
                    MoveToward(unit, targetCity.Q, targetCity.R, world);
                }
                return;
            }
        }

        var enemy = world.FindNearestHostile(unit);
        if (enemy is null)
        {
            unit.ChangeState(new IdleState(), UnitState.Idle);
            return;
        }

        int dist = HexUtils.GetDistance(unit.Q, unit.R, enemy.Q, enemy.R);
        if (dist <= unit.Range)
        {
            FsmHelpers.ResolveCombatOnMap(unit, enemy, world);

            if (unit.BlinkRange > 0 && unit.RemainingOD > 0)
                FsmHelpers.BlinkAwayFrom(unit, enemy, world);

            unit.ChangeState(new IdleState(), UnitState.Idle);
            return;
        }

        if (unit.Range > 1)
            unit.ChangeState(new SkirmishState(), UnitState.Skirmish);
        else
            unit.ChangeState(new ChaseState(), UnitState.Chase);
    }

    private static void MoveToward(Unit unit, int targetQ, int targetR, PocketEmpire.World.World world)
    {
        while (unit.RemainingOD > 0)
        {
            var path = Pathfinder.FindPath(world, unit.Q, unit.R, targetQ, targetR, unit);
            if (path.Count < 2) break;

            var next = path[1];
            if (!FsmHelpers.TryStepTo(unit, next.Q, next.R, world))
                break;

            if (HexUtils.GetDistance(unit.Q, unit.R, targetQ, targetR) <= unit.Range)
                break;
        }
        unit.ChangeState(new IdleState(), UnitState.Idle);
    }

    public void Exit(Unit unit) { }
}
