using PocketEmpire.Entities;

namespace PocketEmpire.World;

public class World
{
    private List<Unit>? _cachedAllUnits;

    public Map Map { get; }
    public List<Faction> Factions { get; }
    public IDiplomacyLookup Diplomacy { get; }

    public World(Map map, List<Faction> factions, IDiplomacyLookup diplomacy)
    {
        Map = map;
        Factions = factions;
        Diplomacy = diplomacy;
    }

    public void InvalidateCache() => _cachedAllUnits = null;

    public virtual IReadOnlyList<Unit> GetAllUnits()
    {
        if (_cachedAllUnits is null)
        {
            var units = new List<Unit>();
            foreach (var faction in Factions)
                units.AddRange(faction.Units);
            _cachedAllUnits = units;
        }
        return _cachedAllUnits;
    }

    public virtual Unit? FindNearestHostile(Unit unit)
    {
        if (!int.TryParse(unit.FactionId, out int myFactionId))
            return null;

        return FindNearestUnit(unit, u =>
            int.TryParse(u.FactionId, out int otherId) && Diplomacy.IsHostile(myFactionId, otherId));
    }

    public virtual Unit? FindNearestForeign(Unit unit) =>
        FindNearestUnit(unit, _ => true);

    public virtual Unit? FindNearestEnemy(Unit unit) =>
        FindNearestHostile(unit);

    public virtual City? FindNearestEnemyCity(Unit unit)
    {
        if (!int.TryParse(unit.FactionId, out int myFactionId))
            return null;

        City? nearest = null;
        int minDist = int.MaxValue;

        foreach (var faction in Factions)
        {
            if (faction.Id.ToString() == unit.FactionId) continue;
            if (!Diplomacy.IsHostile(myFactionId, faction.Id)) continue;

            foreach (var city in faction.Cities)
            {
                if (!city.IsAlive) continue;
                int dist = HexUtils.GetDistance(unit.Q, unit.R, city.Q, city.R);
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = city;
                }
            }
        }
        return nearest;
    }

    public virtual bool IsTileOccupied(int q, int r) =>
        IsTileOccupied(q, r, self: null);

    public virtual bool IsTileOccupied(int q, int r, Unit? self)
    {
        foreach (var u in GetAllUnits())
        {
            if (u != self && u.IsAlive && u.Q == q && u.R == r)
                return true;
        }
        return false;
    }

    private Unit? FindNearestUnit(Unit origin, Func<Unit, bool> predicate)
    {
        Unit? nearest = null;
        int minDist = int.MaxValue;

        foreach (var u in GetAllUnits())
        {
            if (u == origin || !u.IsAlive) continue;
            if (u.FactionId == origin.FactionId) continue;
            if (!predicate(u)) continue;

            int dist = HexUtils.GetDistance(origin.Q, origin.R, u.Q, u.R);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = u;
            }
        }
        return nearest;
    }
}
