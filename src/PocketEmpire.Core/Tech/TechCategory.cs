namespace PocketEmpire.Tech;

public enum TechCategory
{
    Military = 0,
    Economic = 1,
    Arcane = 2
}

public static class TechCategoryExtensions
{
    public static int Priority(this TechCategory category) => (int)category;
}
