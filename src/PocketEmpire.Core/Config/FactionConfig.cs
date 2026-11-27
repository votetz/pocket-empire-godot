namespace PocketEmpire.Config;

public class FactionConfig
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Theme { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public int AtkBonus { get; set; }
    public int MovementBonus { get; set; }
    public int EntrenchBonus { get; set; }
    public double EffectChanceBonus { get; set; }
    public int ForestDefBonus { get; set; }
    public int HeavyHpBonus { get; set; }
    public int SightBonus { get; set; }

    public int LightUnitCostReduction { get; set; }
    public int CatapultCostReduction { get; set; }
    public int MageCostReduction { get; set; }
    public double ResearchMultiplier { get; set; }
    public int WallCostReductionPercent { get; set; }

    public int StartingReputation { get; set; }
    public int StartingGold { get; set; }
    public int BorderContactRepDrain { get; set; }
    public int BetrayalThreshold { get; set; }

    public int WarAtkBonusPerWar { get; set; }
    public double GoldDividendPercent { get; set; }

    public List<string> PreferredUnits { get; set; } = new();
    public string AiPersonality { get; set; } = string.Empty;
}
