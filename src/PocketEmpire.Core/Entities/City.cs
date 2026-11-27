using PocketEmpire.Config;
using PocketEmpire.Units;

namespace PocketEmpire.Entities;

public class City : Entity
{
    public string Name { get; }
    public int Population { get; }
    public int MaxPopulation { get; }
    public string FactionId { get; set; }
    public string LeaderId { get; }
    public int Production { get; }
    public int AccumulatedProduction { get; set; }
    public UnitType? CurrentProductionType { get; set; }
    public int BorderRadius { get; } = 3;
    public List<BuildingConfig> Buildings { get; } = new();
    public LinkedList<UnitType> ProductionQueue { get; } = new();

    public City(
        string id,
        int q,
        int r,
        string name,
        int hp,
        int maxHp,
        int population,
        int maxPopulation,
        string factionId,
        string leaderId,
        int production)
        : base(id, q, r, hp, maxHp)
    {
        Name = name;
        Population = population;
        MaxPopulation = maxPopulation;
        FactionId = factionId;
        LeaderId = leaderId;
        Production = production;
    }

    public void AddBuilding(BuildingConfig building)
    {
        Buildings.Add(building);
        if (building.HpBonus > 0)
        {
            MaxHp += building.HpBonus;
            Hp += building.HpBonus;
        }
    }

    public bool HasBuilding(string name) =>
        Buildings.Any(b => b.Name == name);

    public int GetGoldBonus() => Buildings.Sum(b => b.GoldBonus);

    public int GetProductionBonus()
    {
        int forgeCount = Buildings.Count(b => b.Name == "Forge");
        int forgeBonusTotal = forgeCount * Buildings
            .Where(b => b.Name == "Workshop")
            .Sum(b => b.ForgeBonus);
        return Buildings.Sum(b => b.ProductionBonus) + forgeBonusTotal;
    }

    public int GetAttackBonus() => Buildings.Sum(b => b.AttackBonus);
    public int GetImprovedTileGoldBonus() => Buildings.Sum(b => b.ImprovedTileGoldBonus);
    public int GetHealBonus() => Buildings.Sum(b => b.HealBonus);
    public int GetResearchBonus() => Buildings.Sum(b => b.ResearchBonus);
    public int GetEffectiveProduction() => Production + GetProductionBonus();

    public void Capture(string newFactionId)
    {
        FactionId = newFactionId;
        Hp = MaxHp / 2;
        AccumulatedProduction = 0;
        CurrentProductionType = null;
        ProductionQueue.Clear();
    }

    public void EnqueueProduction(UnitType type) => ProductionQueue.AddLast(type);

    public bool RemoveFromQueue(int index)
    {
        if (index < 0 || index >= ProductionQueue.Count) return false;
        var node = ProductionQueue.First;
        for (int i = 0; i < index && node is not null; i++)
            node = node.Next;
        if (node is null) return false;
        ProductionQueue.Remove(node);
        return true;
    }

    public void ClearQueue() => ProductionQueue.Clear();
    public List<UnitType> GetQueueSnapshot() => ProductionQueue.ToList();

    public UnitType? PollNextFromQueue()
    {
        if (ProductionQueue.First is null) return null;
        var first = ProductionQueue.First.Value;
        ProductionQueue.RemoveFirst();
        return first;
    }

    public override void Update()
    {
        if (IsAlive)
            AccumulatedProduction += GetEffectiveProduction();
    }
}
