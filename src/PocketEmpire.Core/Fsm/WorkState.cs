using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Pathfinding;
using PocketEmpire.Tiles;
using PocketEmpire.World;

namespace PocketEmpire.Fsm;

public class WorkState : State
{
    private int _targetQ = -1;
    private int _targetR = -1;

    public void Enter(Unit unit) { }

    public void Update(Unit unit, PocketEmpire.World.World world)
    {
        var nearestCity = FsmHelpers.FindNearestFriendlyCity(unit, world);
        if (nearestCity is null)
        {
            unit.ChangeState(new IdleState(), UnitState.Idle);
            return;
        }

        if (IsOnWorkableTile(unit, world))
        {
            var currentTile = world.Map.GetTile(unit.Q, unit.R)!;
            currentTile.Improved = true;
            GameEventBus.Default.Publish(new GameEvent.TileImproved(currentTile, unit));
            FindNewTarget(unit, nearestCity, world);
        }

        if (_targetQ < 0 || !IsWorkableTile(_targetQ, _targetR, world))
        {
            FindNewTarget(unit, nearestCity, world);
            if (_targetQ < 0)
            {
                unit.ChangeState(new IdleState(), UnitState.Idle);
                return;
            }
        }

        if (unit.RemainingOD <= 0) return;

        var path = Pathfinder.FindPath(world, unit.Q, unit.R, _targetQ, _targetR, unit);
        if (path.Count > 1)
        {
            var next = path[1];
            FsmHelpers.TryStepTo(unit, next.Q, next.R, world);
        }
    }

    private void FindNewTarget(Unit unit, City nearestCity, PocketEmpire.World.World world)
    {
        _targetQ = -1;
        _targetR = -1;
        int bestDist = int.MaxValue;

        foreach (var (dq, dr) in HexUtils.Directions)
        {
            int nq = nearestCity.Q + dq;
            int nr = nearestCity.R + dr;
            if (!IsWorkableTile(nq, nr, world)) continue;

            int dist = HexUtils.GetDistance(unit.Q, unit.R, nq, nr);
            if (dist < bestDist)
            {
                bestDist = dist;
                _targetQ = nq;
                _targetR = nr;
            }
        }
    }

    private static bool IsWorkableTile(int q, int r, PocketEmpire.World.World world)
    {
        if (!world.Map.IsInBounds(q, r)) return false;
        var tile = world.Map.GetTile(q, r);
        if (tile is null || tile.Type.BlocksMovement() || tile.Improved) return false;
        return !world.IsTileOccupied(q, r);
    }

    private static bool IsOnWorkableTile(Unit unit, PocketEmpire.World.World world)
    {
        var tile = world.Map.GetTile(unit.Q, unit.R);
        return tile is not null && !tile.Type.BlocksMovement() && !tile.Improved;
    }

    public void Exit(Unit unit) { }
}
