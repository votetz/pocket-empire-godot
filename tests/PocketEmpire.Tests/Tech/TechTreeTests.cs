using PocketEmpire.Tech;

namespace PocketEmpire.Tests.Tech;

public class TechTreeTests
{
    public TechTreeTests()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "resources", "technologies.json");
        TechConfigLoader.LoadFromJson(File.ReadAllText(path));
    }

    [Fact]
    public void LoadFromJson_LoadsAllTechnologiesAndBonuses()
    {
        Assert.Equal(5, TechConfigLoader.GetAll().Count);

        var elemental = TechConfigLoader.GetConfig("ELEMENTAL_MASTERY");
        Assert.NotNull(elemental);
        Assert.Equal(TechCategory.Arcane, elemental!.Category);
        Assert.Equal(2, elemental.Category.Priority());
        Assert.Equal(1, elemental.MageAtkBonus);
        Assert.Equal(0.2, elemental.MageEffectChanceBonus!.Value, 5);
    }

    [Fact]
    public void GetAvailable_WithNoResearchedTechs_ReturnsRootTechsOnly()
    {
        var tree = new TechTree();
        var availableIds = tree.GetAvailable(new HashSet<string>())
            .Select(t => t.Id)
            .ToHashSet();

        Assert.Equal(new HashSet<string> { "MILITARY_TRAINING", "ARCANE_STUDIES" }, availableIds);
    }

    [Fact]
    public void GetAvailable_AfterMilitaryTraining_UnlocksSiegeAndCavalry()
    {
        var tree = new TechTree();
        var researched = new HashSet<string> { "MILITARY_TRAINING" };

        var availableIds = tree.GetAvailable(researched)
            .Select(t => t.Id)
            .ToHashSet();

        Assert.Contains("SIEGE_ENGINEERING", availableIds);
        Assert.Contains("CAVALRY", availableIds);
        Assert.Contains("ARCANE_STUDIES", availableIds);
        Assert.DoesNotContain("MILITARY_TRAINING", availableIds);
    }

    [Fact]
    public void IsUnitAndBuildingUnlocked_RespectsRequiredTech()
    {
        var tree = new TechTree();
        var empty = new HashSet<string>();
        var withTraining = new HashSet<string> { "MILITARY_TRAINING" };

        Assert.True(tree.IsUnitUnlocked(null, empty));
        Assert.False(tree.IsUnitUnlocked("MILITARY_TRAINING", empty));
        Assert.True(tree.IsUnitUnlocked("MILITARY_TRAINING", withTraining));

        Assert.True(tree.IsBuildingUnlocked(null, empty));
        Assert.False(tree.IsBuildingUnlocked("MILITARY_TRAINING", empty));
        Assert.True(tree.IsBuildingUnlocked("MILITARY_TRAINING", withTraining));
    }
}
