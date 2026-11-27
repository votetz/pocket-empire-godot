using System.Text.Json;
using PocketEmpire.Tiles;

namespace PocketEmpire.Config;

public class TerrainBonus
{
    public int DefendBonus { get; set; }
    public int AttackModifier { get; set; }
}

public static class TerrainConfig
{
    private static Dictionary<TileType, TerrainBonus> _bonuses = new();

    public static void LoadFromJson(string json)
    {
        var raw = JsonSerializer.Deserialize<Dictionary<string, TerrainBonus>>(
            json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("terrain.json is empty");

        var result = new Dictionary<TileType, TerrainBonus>();
        foreach (var (key, value) in raw)
        {
            // "SCORCHED_EARTH" -> "SCORCHEDEARTH" -> TileType.ScorchedEarth
            if (Enum.TryParse<TileType>(key.Replace("_", ""), ignoreCase: true, out var type))
                result[type] = value;
        }
        _bonuses = result;
    }

    public static int GetDefendBonus(TileType t) =>
        _bonuses.TryGetValue(t, out var b) ? b.DefendBonus : 0;

    public static int GetAttackModifier(TileType t) =>
        _bonuses.TryGetValue(t, out var b) ? b.AttackModifier : 0;
}
