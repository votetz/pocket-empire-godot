namespace PocketEmpire.Tech;

public class TechTree
{
    public bool IsAvailable(string techId, IReadOnlySet<string> researchedTechs)
    {
        var tech = TechConfigLoader.GetConfig(techId);
        if (tech is null) return false;
        return tech.Prerequisites.All(researchedTechs.Contains);
    }

    public List<TechnologyConfig> GetAvailable(IReadOnlySet<string> researchedTechs) =>
        TechConfigLoader.GetAll()
            .Where(tech => !researchedTechs.Contains(tech.Id))
            .Where(tech => IsAvailable(tech.Id, researchedTechs))
            .ToList();

    public bool IsUnitUnlocked(string? requiredTech, IReadOnlySet<string> researchedTechs) =>
        requiredTech is null || researchedTechs.Contains(requiredTech);

    public bool IsBuildingUnlocked(string? requiredTech, IReadOnlySet<string> researchedTechs) =>
        requiredTech is null || researchedTechs.Contains(requiredTech);
}
