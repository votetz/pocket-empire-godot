using System.Text.Json;
using System.Text.Json.Serialization;
using PocketEmpire.Units;

namespace PocketEmpire.Config;

public static class UnitConfig
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static Dictionary<UnitType, UnitStats> _configs = new();

    public static void LoadFromJson(string json)
    {
        var units = JsonSerializer.Deserialize<List<UnitStats>>(json, JsonOptions)
            ?? throw new InvalidOperationException("units.json is empty");

        var result = new Dictionary<UnitType, UnitStats>();
        foreach (var unit in units)
        {
            if (Enum.TryParse<UnitType>(unit.Type, ignoreCase: true, out var unitType))
                result[unitType] = unit;
        }
        _configs = result;
    }

    public static UnitStats GetConfig(UnitType type) =>
        _configs.TryGetValue(type, out var stats)
            ? stats
            : throw new KeyNotFoundException($"UnitConfig for '{type}' not loaded. Call UnitConfig.LoadFromJson first.");

    public static UnitStats? GetConfig(string type) =>
        Enum.TryParse<UnitType>(type, ignoreCase: true, out var unitType) && _configs.TryGetValue(unitType, out var stats)
            ? stats
            : null;

    public static IReadOnlyDictionary<UnitType, UnitStats> All => _configs;
}
