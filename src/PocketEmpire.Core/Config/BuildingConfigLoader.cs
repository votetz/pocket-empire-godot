using System.Text.Json;

namespace PocketEmpire.Config;

/// <summary>
/// Аналог BuildingConfigLoader. Принимает содержимое buildings.json.
/// </summary>
public static class BuildingConfigLoader
{
    private static Dictionary<string, BuildingConfig> _configs = new(StringComparer.Ordinal);

    public static void LoadFromJson(string json)
    {
        var buildings = JsonSerializer.Deserialize<List<BuildingConfig>>(
            json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("buildings.json is empty");

        var result = new Dictionary<string, BuildingConfig>(StringComparer.Ordinal);
        foreach (var building in buildings)
            result[building.Name] = building;

        _configs = result;
    }

    public static BuildingConfig? GetConfig(string name) =>
        _configs.TryGetValue(name, out var cfg) ? cfg : null;

    public static IReadOnlyCollection<BuildingConfig> GetAll() => _configs.Values;
}
