using PocketEmpire.Entities;

namespace PocketEmpire.World;

public class FogMap
{
    private readonly int _width;
    private readonly int _height;
    private readonly Map _map;
    private readonly bool[,] _visible;
    private readonly bool[,] _explored;
    private readonly bool[] _visited;

    public FogMap(Map map)
    {
        _width = map.Width;
        _height = map.Height;
        _map = map;
        _visible = new bool[_width, _height];
        _explored = new bool[_width, _height];
        _visited = new bool[_width * _height];
    }

    public void Update(Faction faction)
    {
        Array.Clear(_visible, 0, _visible.Length);

        foreach (Unit u in faction.Units)
        {
            if (!u.IsAlive) continue;
            int range = u.SightRange + (faction.Config?.SightBonus ?? 0);
            Reveal(u.Q, u.R, range);
        }

        foreach (City c in faction.Cities)
        {
            if (c.IsAlive)
                Reveal(c.Q, c.R, 3);
        }
    }

    private void Reveal(int q, int r, int range)
    {
        Array.Clear(_visited, 0, _visited.Length);

        var queue = new Queue<(int Q, int R, int Dist)>();
        queue.Enqueue((q, r, 0));

        int startCol = ToCol(q, r);
        if (InBoundsOffset(startCol, r))
            _visited[startCol + r * _width] = true;

        while (queue.Count > 0)
        {
            var (cq, cr, dist) = queue.Dequeue();

            int col = ToCol(cq, cr);
            if (InBoundsOffset(col, cr))
            {
                _visible[col, cr] = true;
                _explored[col, cr] = true;
            }

            if (dist >= range) continue;

            foreach (var (dq, dr) in HexUtils.Directions)
            {
                int nq = cq + dq;
                int nr = cr + dr;

                if (!_map.IsInBounds(nq, nr)) continue;

                int ncol = ToCol(nq, nr);
                int flatIndex = ncol + nr * _width;
                if (!_visited[flatIndex])
                {
                    _visited[flatIndex] = true;
                    queue.Enqueue((nq, nr, dist + 1));
                }
            }
        }
    }

    public bool IsVisible(int col, int row) =>
        InBoundsOffset(col, row) && _visible[col, row];

    public bool IsExplored(int col, int row) =>
        InBoundsOffset(col, row) && _explored[col, row];

    public bool IsExploredAxial(int q, int r) =>
        IsExplored(ToCol(q, r), r);

    private static int ToCol(int q, int r) => q + (r - (r & 1)) / 2;

    private bool InBoundsOffset(int col, int row) =>
        col >= 0 && col < _width && row >= 0 && row < _height;
}
