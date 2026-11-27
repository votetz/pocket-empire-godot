using PocketEmpire.Entities;
using PocketEmpire.World;

namespace PocketEmpire.Fsm;

public class EntrenchState : State
{
    public void Enter(Unit unit) =>
        unit.DefenseModifier = unit.Defense / 2;

    public void Update(Unit unit, PocketEmpire.World.World world)
    {
        var nearest = world.FindNearestHostile(unit);
        if (nearest is null)
        {
            unit.ChangeState(new IdleState(), UnitState.Idle);
            return;
        }

        int dist = HexUtils.GetDistance(unit.Q, unit.R, nearest.Q, nearest.R);
        if (dist <= unit.Range)
            unit.ChangeState(new AttackState(), UnitState.Attacking);
        else if (dist <= 5)
            unit.ChangeState(new SkirmishState(), UnitState.Skirmish);
        else if (dist > 8)
            unit.ChangeState(new IdleState(), UnitState.Idle);
    }

    public void Exit(Unit unit) =>
        unit.DefenseModifier = 0;
}
