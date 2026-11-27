using PocketEmpire.Tiles;

namespace PocketEmpire.World;

public class Tile
{
    public int Q { get; }
    public int R { get; }
    public TileType Type { get; set; }
    public bool Improved { get; set; }
    public bool Visible { get; set; }
    public bool Explored { get; set; }
    public int BurningTurns { get; set; }
    public int RecoverTurns { get; set; }

    public bool IsBurning => BurningTurns > 0;
    public bool IsScorched => Type == TileType.ScorchedEarth;

    public Tile() { }

    public Tile(int q, int r, TileType type, bool improved = false)
    {
        Q = q;
        R = r;
        Type = type;
        Improved = improved;
    }
}
