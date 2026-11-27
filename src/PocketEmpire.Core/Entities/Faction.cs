using PocketEmpire.Config;

namespace PocketEmpire.Entities;

public class Faction
{
    public int Id { get; }
    public string Name { get; }
    public int Color { get; }
    public List<Unit> Units { get; } = new();
    public List<City> Cities { get; } = new();
    public bool IsAlive { get; set; } = true;
    public bool IsAI { get; set; }
    public int Gold { get; set; } = 10;
    public int GoldEarnedSinceLastDividend { get; set; }
    public int ActiveWarCount { get; set; }
    public int VictoryPoints { get; set; }
    public HashSet<string> ResearchedTechs { get; set; } = new();
    public string? CurrentResearch { get; set; }
    public int ResearchProgress { get; set; }
    public FactionConfig? Config { get; set; }

    public int UnitCount => Units.Count;
    public int CityCount => Cities.Count(c => c.IsAlive);

    public Faction(int id, string name, int color)
    {
        Id = id;
        Name = name;
        Color = color;
    }

    public bool HasTech(string techId) => ResearchedTechs.Contains(techId);
    public void AddResearchPoints(int points) => ResearchProgress += points;

    public void AddGold(int amount) => Gold += amount;

    public bool SpendGold(int amount)
    {
        if (Gold < amount) return false;
        Gold -= amount;
        return true;
    }

    public void AddVictoryPoints(int points) => VictoryPoints += points;
    public void AddUnit(Unit unit) => Units.Add(unit);
    public void RemoveUnit(Unit unit) => Units.Remove(unit);
    public void AddCity(City city) => Cities.Add(city);
    public void RemoveCity(City city) => Cities.Remove(city);
}
