using PocketEmpire.Events;
using PocketEmpire.Tech;

namespace PocketEmpire.Config;

/// <summary>
/// Удобный загрузчик всех 10 JSON-конфигураций из директории ресурсов
/// (для BatchSim, тестов или десктоп-запуска).
/// </summary>
public static class GameConfigLoader
{
    public static void LoadAllFromDirectory(string resourcesDirectory)
    {
        TerrainConfig.LoadFromJson(Read(resourcesDirectory, "terrain.json"));
        UnitConfig.LoadFromJson(Read(resourcesDirectory, "units.json"));
        RoleConfig.LoadFromJson(Read(resourcesDirectory, "counters.json"));
        TechConfigLoader.LoadFromJson(Read(resourcesDirectory, "technologies.json"));
        BuildingConfigLoader.LoadFromJson(Read(resourcesDirectory, "buildings.json"));
        FactionConfigLoader.LoadFromJson(Read(resourcesDirectory, "factions.json"));
        CasusBelliConfigLoader.LoadFromJson(Read(resourcesDirectory, "casus_belli.json"));
        StatusEffectConfigLoader.LoadFromJson(Read(resourcesDirectory, "status_effects.json"));
        UnitNamesLoader.LoadFromJson(Read(resourcesDirectory, "name_pools.json"));
        EventConfigLoader.LoadFromJson(Read(resourcesDirectory, "events.json"));
    }

    private static string Read(string dir, string fileName) =>
        File.ReadAllText(Path.Combine(dir, fileName));
}
