namespace PocketEmpire.Config;

public class BuildingConfig
{
    public string Name { get; set; } = string.Empty;
    public int ProductionCost { get; set; }
    public int GoldBonus { get; set; }
    public int HpBonus { get; set; }
    public int ProductionBonus { get; set; }
    public int ForgeBonus { get; set; }
    public int AttackBonus { get; set; }
    public int ImprovedTileGoldBonus { get; set; }
    public int HealBonus { get; set; }
    public string? RequiredTech { get; set; }
    public int ResearchBonus { get; set; }
    public int Priority { get; set; }
    public string? RequiresBuilding { get; set; }
}
