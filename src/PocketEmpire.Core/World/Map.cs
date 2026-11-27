namespace PocketEmpire.World;

public class Map
{
    private readonly Tile[,] _tiles;

    public int Width { get; }
    public int Height { get; }

    public Map(int width, int height, Tile[,] tiles)
    {
        Width = width;
        Height = height;
        _tiles = tiles;
    }

    public Tile? GetTileOffset(int col, int row)
    {
        if (col < 0 || col >= Width || row < 0 || row >= Height)
            return null;
        return _tiles[col, row];
    }

    public Tile? GetTile(int q, int r)
    {
        int col = q + (r - (r & 1)) / 2;
        int row = r;
        return GetTileOffset(col, row);
    }

    public bool IsInBounds(int q, int r)
    {
        int col = q + (r - (r & 1)) / 2;
        int row = r;
        return col >= 0 && col < Width && row >= 0 && row < Height;
    }
}
