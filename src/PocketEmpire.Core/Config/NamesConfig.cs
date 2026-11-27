using System.Text.Json.Serialization;

namespace PocketEmpire.Config;

public class NamesConfig
{
    [JsonPropertyName("first_names")]
    public List<string> FirstNames { get; set; } = new();

    [JsonPropertyName("prefixes")]
    public List<string> Prefixes { get; set; } = new();

    [JsonPropertyName("suffixes")]
    public List<string> Suffixes { get; set; } = new();

    [JsonPropertyName("city_names")]
    public List<string> CityNames { get; set; } = new();
}
