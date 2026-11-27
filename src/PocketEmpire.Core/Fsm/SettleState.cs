using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Pathfinding;
using PocketEmpire.Tiles;
using PocketEmpire.World;

namespace PocketEmpire.Fsm;

public class SettleState : State
{
    private const int MinCityDistance = 2;
    private const int StuckThreshold = 5;

    private int _targetQ = -1;
    private int _targetR = -1;
    private int _stuckTurns;

    public void Enter(Unit unit) => _stuckTurns = 0;

    public void Update(Unit unit, PocketEmpire.World.World world)
    {
        if (IsBasicValidSite(unit.Q, unit.R, unit, world))
        {
            Settle(unit, world);
            return;
        }

        if (_targetQ < 0 || !IsBasicValidSite(_targetQ, _targetR, unit, world))
        {
            _targetQ = -1;
            _targetR = -1;
            bool preferExpansion = _stuckTurns < 3;
            var site = FindNearestValidSite(unit, world, preferExpansion);
            if (site is null && preferExpansion)
                site = FindNearestValidSite(unit, world, requireExpansion: false);

            if (site is null)
            {
                MarkStuck(unit);
                return;
            }

            _targetQ = site.Value.Q;
            _targetR = site.Value.R;
        }

        if (unit.RemainingOD <= 0) return;

        var path = Pathfinder.FindPath(world, unit.Q, unit.R, _targetQ, _targetR, unit);
        if (path.Count > 1 && FsmHelpers.TryStepTo(unit, path[1].Q, path[1].R, world))
        {
            _stuckTurns = 0;
        }
        else
        {
            _targetQ = -1;
            _targetR = -1;
            MarkStuck(unit);
        }
    }

    private void MarkStuck(Unit unit)
    {
        _stuckTurns++;
        if (_stuckTurns >= StuckThreshold)
        {
            unit.TakeDamage(unit.Hp + 1);
            GameEventBus.Default.Publish(new GameEvent.UnitDied(unit, null));
        }
    }

    private static void Settle(Unit unit, PocketEmpire.World.World world)
    {
        var faction = FsmHelpers.FindFaction(world, unit.FactionId);
        if (faction is null) return;

        string cityId = "city_" + unit.Id;
        string cityName = UnitNamesLoader.GetRandomCityName();
        var city = new City(cityId, unit.Q, unit.R, cityName, 30, 30, 3, 10, unit.FactionId, unit.Name, 2);

        faction.AddCity(city);
        unit.TakeDamage(unit.Hp + 1);
        GameEventBus.Default.Publish(new GameEvent.UnitDied(unit, null));
        GameEventBus.Default.Publish(new GameEvent.CityFounded(city, unit));
    }

    private static bool IsBasicValidSite(int q, int r, Unit unit, PocketEmpire.World.World world)
    {
        if (!world.Map.IsInBounds(q, r)) return false;
        var tile = world.Map.GetTile(q, r);
        if (tile is null || tile.Type.BlocksMovement()) return false;
        if (world.IsTileOccupied(q, r, unit)) return false;

        foreach (var faction in world.Factions)
        {
            foreach (var city in faction.Cities)
            {
                if (city.IsAlive && HexUtils.GetDistance(q, r, city.Q, city.R) < MinCityDistance)
                    return false;
            }
        }
        return true;
    }

    private static bool HasEnoughExpansionRoom(int centerQ, int centerR, PocketEmpire.World.World world)
    {
        const int radius = 4;
        int passableCount = 0;
        for (int dq = -radius; dq <= radius; dq++)
        {
            for (int dr = Math.Max(-radius, -dq - radius); dr <= Math.Min(radius, -dq + radius); dr++)
            {
                int q = centerQ + dq;
                int r = centerR + dr;
                if (!world.Map.IsInBounds(q, r)) continue;
                var tile = world.Map.GetTile(q, r);
                if (tile is not null && !tile.Type.BlocksMovement())
                    passableCount++;
            }
        }
        return passableCount >= 8;
    }

    private static (int Q, int R)? FindNearestValidSite(Unit unit, PocketEmpire.World.World world, bool requireExpansion)
    {
        int bestQ = -1, bestR = -1, bestDist = int.MaxValue;
        const int radius = 20;

        for (int dq = -radius; dq <= radius; dq++)
        {
            for (int dr = -radius; dr <= radius; dr++)
            {
                int q = unit.Q + dq;
                int r = unit.R + dr;
                if (!IsBasicValidSite(q, r, unit, world)) continue;
                if (requireExpansion && !HasEnoughExpansionRoom(q, r, world)) continue;

                int dist = HexUtils.GetDistance(unit.Q, unit.R, q, r);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestQ = q;
                    bestR = r;
                }
            }
        }
        return bestQ >= 0 ? (bestQ, bestR) : null;
    }

    public void Exit(Unit unit) { }
}
