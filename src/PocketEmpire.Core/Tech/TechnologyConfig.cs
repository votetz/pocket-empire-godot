namespace PocketEmpire.Tech;

public class TechnologyConfig
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Cost { get; set; }
    public List<string> Prerequisites { get; set; } = new();
    public List<string> Unlocks { get; set; } = new();
    public TechCategory Category { get; set; }
    public int? MageAtkBonus { get; set; }
    public double? MageEffectChanceBonus { get; set; }
}
