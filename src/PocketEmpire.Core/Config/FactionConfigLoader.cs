using System.Text.Json;

namespace PocketEmpire.Config;

/// <summary>
/// Аналог FactionConfigLoader. Принимает содержимое factions.json.
/// </summary>
public static class FactionConfigLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static Dictionary<string, FactionConfig> _configs = new(StringComparer.Ordinal);

    public static void LoadFromJson(string json)
    {
        var factions = JsonSerializer.Deserialize<List<FactionConfig>>(json, JsonOptions)
            ?? throw new InvalidOperationException("factions.json is empty");

        var result = new Dictionary<string, FactionConfig>(StringComparer.Ordinal);
        foreach (var faction in factions)
            result[faction.Id] = faction;

        _configs = result;
    }

    public static FactionConfig? GetConfig(string id) =>
        _configs.TryGetValue(id, out var cfg) ? cfg : null;

    public static IReadOnlyCollection<FactionConfig> GetAll() => _configs.Values;
}
