using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Pathfinding;
using PocketEmpire.World;

namespace PocketEmpire.Fsm;

public class FleeState : State
{
    public void Enter(Unit unit) { }

    public void Update(Unit unit, PocketEmpire.World.World world)
    {
        if (unit.Hp == unit.MaxHp)
        {
            unit.ChangeState(new IdleState(), UnitState.Idle);
            return;
        }

        var nearest = FsmHelpers.FindNearestFriendlyCity(unit, world);
        if (nearest is null) return;

        int dist = HexUtils.GetDistance(unit.Q, unit.R, nearest.Q, nearest.R);
        if (dist <= 1)
        {
            int healAmount = 2 + nearest.GetHealBonus();
            unit.RestoreHp(healAmount);
            GameEventBus.Default.Publish(new GameEvent.UnitHealed(unit, healAmount));
        }
        else if (unit.RemainingOD > 0)
        {
            var path = Pathfinder.FindPath(world, unit.Q, unit.R, nearest.Q, nearest.R, unit);
            if (path.Count > 1)
                FsmHelpers.TryStepTo(unit, path[1].Q, path[1].R, world);
        }
    }

    public void Exit(Unit unit) { }
}
