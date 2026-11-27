using PocketEmpire.World;

namespace PocketEmpire.Tiles;

public static class TileFactory
{
    public static Tile Create(int q, int r, TileType type) =>
        new(q, r, type, improved: false);
}
