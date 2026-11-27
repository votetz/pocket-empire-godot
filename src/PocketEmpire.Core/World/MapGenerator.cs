using System.Diagnostics;
using PocketEmpire.Tiles;

namespace PocketEmpire.World;

public static class MapGenerator
{
    public static Map GenerateRandomMap(int width, int height) =>
        GenerateRandomMap(width, height, Stopwatch.GetTimestamp());

    public static Map GenerateRandomMap(int width, int height, long seed)
    {
        var tiles = new Tile[width, height];
        var elevNoise = new PerlinNoise(unchecked((int)seed));
        var moistNoise = new PerlinNoise(unchecked((int)(seed + 1)));
        var riverNoise = new PerlinNoise(unchecked((int)(seed + 2)));

        const double freq = 0.05;

        for (int col = 0; col < width; col++)
        {
            for (int row = 0; row < height; row++)
            {
                int q = col - (row - (row & 1)) / 2;
                int r = row;

                double elev = (elevNoise.Noise(q * freq, r * freq) + 1) / 2;
                double moist = (moistNoise.Noise(q * freq + 10, r * freq + 10) + 1) / 2;
                double river = (riverNoise.Noise(q * 0.12, r * 0.12) + 1) / 2;

                TileType type = ResolveTile(elev, moist, river);
                tiles[col, row] = TileFactory.Create(q, r, type);
            }
        }

        return new Map(width, height, tiles);
    }

    private static TileType ResolveTile(double elev, double moist, double river)
    {
        if (elev < 0.20 && river > 0.55) return TileType.Shallows;
        if (elev < 0.30) return TileType.Desert;
        if (elev < 0.45)
        {
            return moist < 0.25 ? TileType.Desert
                : moist < 0.5 ? TileType.Plains
                : moist < 0.75 ? TileType.Grass
                : TileType.Forest;
        }
        if (elev < 0.60)
        {
            return moist < 0.3 ? TileType.Plains
                : moist < 0.6 ? TileType.Grass
                : TileType.Forest;
        }
        if (elev < 0.72)
        {
            return moist < 0.4 ? TileType.Forest
                : TileType.Swamps;
        }
        return TileType.Mountain;
    }
}
