using PocketEmpire.Config;
using PocketEmpire.Entities;

namespace PocketEmpire.Units;

public static class UnitFactory
{
    public static Unit Create(UnitType type, string id, string name, int q, int r, string factionId)
    {
        UnitStats stats = UnitConfig.GetConfig(type);

        return new Unit.Builder(id, q, r, factionId)
            .Name(name)
            .Config(stats)
            .UnitType(type)
            .Build();
    }
}
