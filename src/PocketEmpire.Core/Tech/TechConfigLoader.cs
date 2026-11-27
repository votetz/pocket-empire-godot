using System.Text.Json;
using System.Text.Json.Serialization;

namespace PocketEmpire.Tech;

public static class TechConfigLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static Dictionary<string, TechnologyConfig> _configs = new();

    public static void LoadFromJson(string json)
    {
        var techs = JsonSerializer.Deserialize<List<TechnologyConfig>>(json, JsonOptions)
            ?? throw new InvalidOperationException("technologies.json is empty");

        var result = new Dictionary<string, TechnologyConfig>(StringComparer.Ordinal);
        foreach (var tech in techs)
            result[tech.Id] = tech;

        _configs = result;
    }

    public static TechnologyConfig? GetConfig(string id) =>
        _configs.TryGetValue(id, out var tech) ? tech : null;

    public static IReadOnlyCollection<TechnologyConfig> GetAll() => _configs.Values;
}
