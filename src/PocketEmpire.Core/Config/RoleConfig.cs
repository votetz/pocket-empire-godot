using System.Text.Json;
using PocketEmpire.Units;

namespace PocketEmpire.Config;

public static class RoleConfig
{
    private static Dictionary<UnitRole, HashSet<UnitRole>> _counters = new();

    public static void LoadFromJson(string json)
    {
        var raw = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(
            json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("counters.json is empty");

        var result = new Dictionary<UnitRole, HashSet<UnitRole>>();
        foreach (var (key, values) in raw)
        {
            if (!Enum.TryParse<UnitRole>(key, ignoreCase: true, out var role))
                continue;

            var targets = new HashSet<UnitRole>();
            foreach (var target in values)
            {
                if (Enum.TryParse<UnitRole>(target, ignoreCase: true, out var targetRole))
                    targets.Add(targetRole);
            }
            result[role] = targets;
        }
        _counters = result;
    }

    public static IReadOnlyDictionary<UnitRole, HashSet<UnitRole>> GetCounters() => _counters;
}
