using System.Text.Json.Serialization;

namespace PocketEmpire.Units;

public class UnitStats
{
    public string Type { get; set; } = string.Empty;
    public int Hp { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Movement { get; set; }
    public int Range { get; set; }
    public int Cost { get; set; }
    public MovementType MovementType { get; set; }

    [JsonPropertyName("role")]
    public UnitRole UnitRole { get; set; }

    public double EffectChance { get; set; }
    public string? RequiredTech { get; set; }
    public Dictionary<string, UnitRole>? RoleByAbility { get; set; }
}
