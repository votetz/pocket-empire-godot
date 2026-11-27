using System.Text.Json;

namespace PocketEmpire.Config;

/// <summary>
/// Аналог UnitNamesLoader. Принимает содержимое name_pools.json.
/// </summary>
public static class UnitNamesLoader
{
    private static NamesConfig? _config;
    private static readonly HashSet<string> _usedNames = new(StringComparer.Ordinal);
    private static readonly Random _random = new();

    public static void LoadFromJson(string json)
    {
        _config = JsonSerializer.Deserialize<NamesConfig>(
            json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("name_pools.json is empty");
        _usedNames.Clear();
    }

    public static string GetRandomName()
    {
        if (_config is null) return "Unknown Unit";

        if (_config.FirstNames.Count > 0)
        {
            int idx = _random.Next(_config.FirstNames.Count);
            string name = _config.FirstNames[idx];
            _config.FirstNames.RemoveAt(idx);
            _usedNames.Add(name);
            return name;
        }

        if (_config.Prefixes.Count > 0 && _config.Suffixes.Count > 0)
        {
            for (int attempt = 0; attempt < 100; attempt++)
            {
                string name = _config.Prefixes[_random.Next(_config.Prefixes.Count)]
                    + _config.Suffixes[_random.Next(_config.Suffixes.Count)];
                if (_usedNames.Add(name))
                    return name;
            }
        }

        return "Unknown Unit";
    }

    public static string GetRandomCityName()
    {
        if (_config is null || _config.CityNames.Count == 0)
            return "New City";

        int idx = _random.Next(_config.CityNames.Count);
        string name = _config.CityNames[idx];
        _config.CityNames.RemoveAt(idx);
        _usedNames.Add(name);
        return name;
    }
}
