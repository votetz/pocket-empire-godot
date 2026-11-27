using PocketEmpire.Config;

namespace PocketEmpire.Tiles;

public enum TileType
{
    Grass, Plains, Desert, Savanna, Forest, Jungle, Taiga, Tundra,
    Mountain, Caves, Shallows, Ocean, Swamps, ScorchedEarth
}

public static class TileTypeExtensions
{
    public static char Symbol(this TileType t) => t switch
    {
        TileType.Grass => '.',
        TileType.Plains => '"',
        TileType.Desert => '~',
        TileType.Savanna => ',',
        TileType.Forest => 'f',
        TileType.Jungle => 'J',
        TileType.Taiga => '▲',
        TileType.Tundra => '*',
        TileType.Mountain => '^',
        TileType.Caves => '#',
        TileType.Shallows => '≈',
        TileType.Ocean => '=',
        TileType.Swamps => '§',
        TileType.ScorchedEarth => '&',
        _ => '?'
    };

    public static int MovementCost(this TileType t) => t switch
    {
        TileType.Grass or TileType.Plains or TileType.Desert
            or TileType.Savanna or TileType.ScorchedEarth => 1,
        TileType.Mountain or TileType.Ocean => 3,
        _ => 2
    };

    public static bool BlocksMovement(this TileType t) =>
        t == TileType.Mountain || t == TileType.Ocean;

    public static bool IsWater(this TileType t) =>
        t == TileType.Shallows || t == TileType.Ocean;

    public static int DefendBonus(this TileType t) => TerrainConfig.GetDefendBonus(t);
    public static int AttackModifier(this TileType t) => TerrainConfig.GetAttackModifier(t);
}
