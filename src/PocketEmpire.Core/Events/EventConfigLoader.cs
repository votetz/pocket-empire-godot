using System.Text.Json;

namespace PocketEmpire.Events;

/// <summary>
/// Аналог EventConfigLoader. Принимает содержимое events.json.
/// </summary>
public static class EventConfigLoader
{
    private sealed class EventsRoot
    {
        public ForestFireConfig? ForestFire { get; set; }
    }

    private static ForestFireConfig _forestFireConfig = ForestFireConfig.CreateFallback();

    public static void LoadFromJson(string json)
    {
        var root = JsonSerializer.Deserialize<EventsRoot>(
            json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        _forestFireConfig = root?.ForestFire ?? ForestFireConfig.CreateFallback();
    }

    public static ForestFireConfig GetForestFireConfig() => _forestFireConfig;
}
