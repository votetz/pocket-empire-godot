using System.Text.Json;

namespace PocketEmpire.Config;

/// <summary>
/// Аналог StatusEffectConfigLoader. Принимает содержимое status_effects.json.
/// </summary>
public static class StatusEffectConfigLoader
{
    private static Dictionary<string, StatusEffectConfig> _configs = new(StringComparer.Ordinal);

    public static void LoadFromJson(string json)
    {
        var effects = JsonSerializer.Deserialize<List<StatusEffectConfig>>(
            json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("status_effects.json is empty");

        var result = new Dictionary<string, StatusEffectConfig>(StringComparer.Ordinal);
        foreach (var effect in effects)
            result[effect.Name] = effect;

        _configs = result;
    }

    public static StatusEffectConfig? GetConfig(string name) =>
        _configs.TryGetValue(name, out var effect) ? effect : null;

    public static IReadOnlyCollection<StatusEffectConfig> GetAll() => _configs.Values;
}
