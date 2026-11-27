using System.Text.Json;

namespace PocketEmpire.Config;

/// <summary>
/// Аналог CasusBelliConfigLoader. Принимает содержимое casus_belli.json.
/// </summary>
public static class CasusBelliConfigLoader
{
    private static Dictionary<string, CasusBelliConfig> _configs = new(StringComparer.Ordinal);

    public static void LoadFromJson(string json)
    {
        var list = JsonSerializer.Deserialize<List<CasusBelliConfig>>(
            json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("casus_belli.json is empty");

        var result = new Dictionary<string, CasusBelliConfig>(StringComparer.Ordinal);
        foreach (var item in list)
            result[item.Id] = item;

        _configs = result;
    }

    public static CasusBelliConfig? GetConfig(string id) =>
        _configs.TryGetValue(id, out var cfg) ? cfg : null;

    public static IReadOnlyCollection<CasusBelliConfig> GetAll() => _configs.Values;
}
