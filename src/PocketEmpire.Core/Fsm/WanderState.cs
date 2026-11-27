using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Tiles;
using PocketEmpire.World;

namespace PocketEmpire.Fsm;

public class WanderState : State
{
    private readonly Random _random;
    private int _wanderTurns;

    public WanderState(Random? random = null)
    {
        _random = random ?? new Random();
    }

    public void Enter(Unit unit) { }

    public void Update(Unit unit, PocketEmpire.World.World world)
    {
        var nearestForeign = world.FindNearestForeign(unit);
        if (nearestForeign is not null)
        {
            int dist = HexUtils.GetDistance(unit.Q, unit.R, nearestForeign.Q, nearestForeign.R);
            if (dist <= unit.Range)
            {
                var nearestHostile = world.FindNearestHostile(unit);
                if (nearestHostile is not null
                    && HexUtils.GetDistance(unit.Q, unit.R, nearestHostile.Q, nearestHostile.R) <= unit.Range)
                {
                    unit.ChangeState(new AttackState(), UnitState.Attacking);
                    return;
                }
            }
            if (dist <= 5 && world.FindNearestHostile(unit) is not null)
            {
                unit.ChangeState(new EntrenchState(), UnitState.Entrench);
                return;
            }
        }

        _wanderTurns++;
        if (_wanderTurns > 6
            && (nearestForeign is null || HexUtils.GetDistance(unit.Q, unit.R, nearestForeign.Q, nearestForeign.R) > 10))
        {
            unit.ChangeState(new IdleState(), UnitState.Idle);
            return;
        }

        if (unit.RemainingOD <= 0) return;

        var dir = HexUtils.Directions[_random.Next(HexUtils.Directions.Length)];
        int targetQ = unit.Q + dir.Q;
        int targetR = unit.R + dir.R;

        if (!world.Map.IsInBounds(targetQ, targetR)) return;
        var tile = world.Map.GetTile(targetQ, targetR);
        if (tile is null) return;

        int cost = tile.Type.MovementCost();
        if (!tile.Type.BlocksMovement() && unit.RemainingOD >= cost)
        {
            int fromQ = unit.Q;
            int fromR = unit.R;
            unit.SpendOD(cost);
            unit.Move(dir.Q, dir.R);
            GameEventBus.Default.Publish(new GameEvent.UnitMoved(unit, fromQ, fromR, unit.Q, unit.R));
        }
    }

    public void Exit(Unit unit) { }
}
