using PocketEmpire.Entities;
using PocketEmpire.Tiles;
using PocketEmpire.World;

namespace PocketEmpire.Pathfinding;

public static class Pathfinder
{
    public sealed class Node
    {
        public int Q { get; }
        public int R { get; }
        public double G { get; }
        public double H { get; }
        public double F => G + H;
        public Node? Parent { get; }

        public Node(int q, int r, double g, double h, Node? parent)
        {
            Q = q;
            R = r;
            G = g;
            H = h;
            Parent = parent;
        }
    }

    public static List<Node> FindPath(
        PocketEmpire.World.World world,
        int startQ,
        int startR,
        int targetQ,
        int targetR,
        Unit? unit,
        Faction? faction = null)
    {
        if (faction is null && unit is not null)
            faction = world.Factions.FirstOrDefault(f => f.Id.ToString() == unit.FactionId);

        var openSet = new PriorityQueue<Node, double>();
        var closedSet = new HashSet<(int Q, int R)>();

        var startNode = new Node(startQ, startR, 0, HexUtils.GetDistance(startQ, startR, targetQ, targetR), null);
        openSet.Enqueue(startNode, startNode.F);

        var bestNode = startNode;

        while (openSet.Count > 0)
        {
            var current = openSet.Dequeue();

            if (!closedSet.Add((current.Q, current.R)))
                continue;

            if (current.H < bestNode.H)
                bestNode = current;

            if (current.Q == targetQ && current.R == targetR)
                return BuildPath(current);

            foreach (var (nq, nr) in HexUtils.GetNeighbors(current.Q, current.R))
            {
                if (!world.Map.IsInBounds(nq, nr)) continue;
                if (closedSet.Contains((nq, nr))) continue;

                Tile? tile = world.Map.GetTile(nq, nr);
                if (tile is null) continue;
                if (tile.Type.BlocksMovement()) continue;
                if (!CanEnterTile(unit, tile, faction)) continue;
                if (world.IsTileOccupied(nq, nr, unit)) continue;

                int stepCost = tile.Type.MovementCost();
                double newG = current.G + stepCost;
                double h = HexUtils.GetDistance(nq, nr, targetQ, targetR);
                var next = new Node(nq, nr, newG, h, current);
                openSet.Enqueue(next, next.F);
            }
        }

        return bestNode.H == 0 ? BuildPath(bestNode) : new List<Node>();
    }

    private static bool CanEnterTile(Unit? unit, Tile tile, Faction? faction) =>
        !tile.Type.IsWater();

    private static List<Node> BuildPath(Node end)
    {
        var path = new List<Node>();
        for (var current = end; current is not null; current = current.Parent)
            path.Add(current);
        path.Reverse();
        return path;
    }
}
