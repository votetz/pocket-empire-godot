using PocketEmpire.Entities;

namespace PocketEmpire.World;

public class VisibleWorld : World
{
    private readonly FogMap _fogMap;
    private readonly string _factionId;

    public VisibleWorld(World world, FogMap fogMap, string factionId)
        : base(world.Map, world.Factions, world.Diplomacy)
    {
        _fogMap = fogMap;
        _factionId = factionId;
    }

    public override IReadOnlyList<Unit> GetAllUnits()
    {
        var units = new List<Unit>();
        foreach (var faction in Factions)
        {
            foreach (var u in faction.Units)
            {
                if (!u.IsAlive) continue;
                if (u.FactionId == _factionId || _fogMap.IsExploredAxial(u.Q, u.R))
                    units.Add(u);
            }
        }
        return units;
    }

    public override bool IsTileOccupied(int q, int r) =>
        _fogMap.IsExploredAxial(q, r) && base.IsTileOccupied(q, r);

    public override bool IsTileOccupied(int q, int r, Unit? self) =>
        _fogMap.IsExploredAxial(q, r) && base.IsTileOccupied(q, r, self);
}
