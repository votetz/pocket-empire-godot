namespace PocketEmpire.World;

public static class HexUtils
{
    // east, northeast, northwest, west, southwest, southeast
    public static readonly (int Q, int R)[] Directions =
    {
        (+1, 0), (+1, -1), (0, -1), (-1, 0), (-1, +1), (0, +1)
    };

    public static int GetDistance(int q1, int r1, int q2, int r2)
    {
        int x1 = q1, z1 = r1, y1 = -x1 - z1;
        int x2 = q2, z2 = r2, y2 = -x2 - z2;
        return (Math.Abs(x1 - x2) + Math.Abs(y1 - y2) + Math.Abs(z1 - z2)) / 2;
    }

    public static List<(int Q, int R)> GetNeighbors(int q, int r)
    {
        var neighbors = new List<(int Q, int R)>(6);
        foreach (var (dq, dr) in Directions)
            neighbors.Add((q + dq, r + dr));
        return neighbors;
    }
}
