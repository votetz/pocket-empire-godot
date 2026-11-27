using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Pathfinding;
using PocketEmpire.Tiles;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Tests.Pathfinding;

public class PathfinderTests
{
    private sealed class StubDiplomacy : IDiplomacyLookup
    {
        public bool IsHostile(int factionA, int factionB) => false;
    }

    public PathfinderTests()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "resources", "units.json");
        UnitConfig.LoadFromJson(File.ReadAllText(path));
    }

    private static PocketEmpire.World.World CreateWorld(TileType[][] grid)
    {
        int height = grid.Length;
        int width = grid[0].Length;
        var tiles = new Tile[width, height];

        for (int col = 0; col < width; col++)
        {
            for (int row = 0; row < height; row++)
            {
                int q = col - (row - (row & 1)) / 2;
                int r = row;
                tiles[col, row] = TileFactory.Create(q, r, grid[row][col]);
            }
        }

        var map = new Map(width, height, tiles);
        var faction = new Faction(1, "Test", 0xFF0000);
        return new PocketEmpire.World.World(map, new List<Faction> { faction }, new StubDiplomacy());
    }

    private static Unit CreateUnit(PocketEmpire.World.World world, int q, int r, UnitType type)
    {
        var unit = UnitFactory.Create(type, "u1", "Test", q, r, "1");
        world.Factions[0].AddUnit(unit);
        return unit;
    }

    [Fact]
    public void FindPath_ValidGrid_ReturnsPathFromStartToTarget()
    {
        TileType[][] grid =
        {
            new[] { TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass },
            new[] { TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass },
            new[] { TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass },
        };
        var world = CreateWorld(grid);
        var unit = CreateUnit(world, 0, 0, UnitType.Light);

        var path = Pathfinder.FindPath(world, 0, 0, 2, 1, unit);

        Assert.NotEmpty(path);
        Assert.Equal(0, path[0].Q);
        Assert.Equal(0, path[0].R);
        Assert.Equal(2, path[^1].Q);
        Assert.Equal(1, path[^1].R);
    }

    [Fact]
    public void FindPath_LongPath_ReachesTarget()
    {
        TileType[][] grid =
        {
            new[] { TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass },
            new[] { TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass },
            new[] { TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass },
        };
        var world = CreateWorld(grid);
        var unit = CreateUnit(world, 0, 0, UnitType.Archer);

        var path = Pathfinder.FindPath(world, 0, 0, 3, 1, unit);

        Assert.NotEmpty(path);
        Assert.Equal(3, path[^1].Q);
        Assert.Equal(1, path[^1].R);
    }

    [Fact]
    public void FindPath_MountainWall_ReturnsEmpty()
    {
        TileType[][] grid =
        {
            new[] { TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass },
            new[] { TileType.Mountain, TileType.Mountain, TileType.Mountain, TileType.Mountain, TileType.Mountain },
            new[] { TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass, TileType.Grass },
        };
        var world = CreateWorld(grid);
        var unit = CreateUnit(world, 1, 0, UnitType.Light);

        var path = Pathfinder.FindPath(world, 1, 0, 1, 2, unit);

        Assert.Empty(path);
    }

    [Fact]
    public void FindPath_StartOutOfBounds_ReturnsEmpty()
    {
        TileType[][] grid =
        {
            new[] { TileType.Grass, TileType.Grass, TileType.Grass },
            new[] { TileType.Grass, TileType.Grass, TileType.Grass },
        };
        var world = CreateWorld(grid);
        var unit = CreateUnit(world, 0, 0, UnitType.Light);

        Assert.Empty(Pathfinder.FindPath(world, -10, -10, 1, 1, unit));
    }

    [Fact]
    public void FindPath_EndOutOfBounds_ReturnsEmpty()
    {
        TileType[][] grid =
        {
            new[] { TileType.Grass, TileType.Grass, TileType.Grass },
            new[] { TileType.Grass, TileType.Grass, TileType.Grass },
        };
        var world = CreateWorld(grid);
        var unit = CreateUnit(world, 0, 0, UnitType.Light);

        Assert.Empty(Pathfinder.FindPath(world, 0, 0, 100, 100, unit));
    }

    [Fact]
    public void FindPath_BothOutOfBounds_ReturnsEmpty()
    {
        TileType[][] grid =
        {
            new[] { TileType.Grass, TileType.Grass, TileType.Grass },
            new[] { TileType.Grass, TileType.Grass, TileType.Grass },
        };
        var world = CreateWorld(grid);
        var unit = CreateUnit(world, 0, 0, UnitType.Light);

        Assert.Empty(Pathfinder.FindPath(world, -100, -100, 100, 100, unit));
    }

    [Fact]
    public void FindPath_GroundUnitBlockedByShallows_ReturnsEmpty()
    {
        TileType[][] grid =
        {
            new[] { TileType.Grass, TileType.Grass, TileType.Grass },
            new[] { TileType.Shallows, TileType.Shallows, TileType.Shallows },
            new[] { TileType.Grass, TileType.Grass, TileType.Grass },
        };
        var world = CreateWorld(grid);
        var unit = CreateUnit(world, 1, 0, UnitType.Light);

        Assert.Empty(Pathfinder.FindPath(world, 1, 0, 1, 2, unit));
    }

    [Fact]
    public void FindPath_OceanAlwaysBlocks_ReturnsEmpty()
    {
        TileType[][] grid =
        {
            new[] { TileType.Grass, TileType.Grass, TileType.Grass },
            new[] { TileType.Ocean, TileType.Ocean, TileType.Ocean },
            new[] { TileType.Grass, TileType.Grass, TileType.Grass },
        };
        var world = CreateWorld(grid);
        var unit = CreateUnit(world, 1, 0, UnitType.Light);

        Assert.Empty(Pathfinder.FindPath(world, 1, 0, 1, 2, unit));
    }
}
