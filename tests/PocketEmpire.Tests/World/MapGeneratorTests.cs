using PocketEmpire.World;
using Xunit;

namespace PocketEmpire.Tests.World;

public class MapGeneratorTests
{
    private static readonly string[] Expected =
    {
        "Grass,Grass,Grass,Grass,Grass,Grass,Grass,Desert,Desert,Desert",
        "Grass,Grass,Grass,Grass,Grass,Grass,Desert,Desert,Desert,Desert",
        "Grass,Plains,Plains,Grass,Grass,Grass,Desert,Desert,Desert,Desert",
        "Plains,Plains,Plains,Plains,Grass,Grass,Desert,Desert,Desert,Desert",
        "Plains,Plains,Plains,Plains,Plains,Grass,Desert,Desert,Desert,Desert",
        "Plains,Plains,Plains,Plains,Plains,Desert,Desert,Desert,Desert,Shallows",
    };

    [Fact]
    public void Generate_Seed12345_MatchesJavaVersion()
    {
        var map = MapGenerator.GenerateRandomMap(10, 6, 12345);
        for (int row = 0; row < 6; row++)
        {
            var line = string.Join(",", Enumerable.Range(0, 10)
                .Select(col => map.GetTileOffset(col, row)!.Type.ToString()));
            Assert.Equal(Expected[row], line);
        }
    }

    [Fact]
    public void Generate_SameSeed_SameMap()
    {
        var a = MapGenerator.GenerateRandomMap(20, 20, 777);
        var b = MapGenerator.GenerateRandomMap(20, 20, 777);
        for (int c = 0; c < 20; c++)
            for (int r = 0; r < 20; r++)
                Assert.Equal(a.GetTileOffset(c, r)!.Type, b.GetTileOffset(c, r)!.Type);
    }

    [Fact]
    public void GetTile_AxialAndOffsetCoordsAgree()
    {
        var map = MapGenerator.GenerateRandomMap(15, 12, 5);
        for (int col = 0; col < 15; col++)
        {
            for (int row = 0; row < 12; row++)
            {
                var tile = map.GetTileOffset(col, row)!;
                Assert.True(map.IsInBounds(tile.Q, tile.R));
                Assert.Same(tile, map.GetTile(tile.Q, tile.R));
            }
        }
    }

    [Fact]
    public void OutOfBounds_ReturnsNull()
    {
        var map = MapGenerator.GenerateRandomMap(5, 5, 1);
        Assert.Null(map.GetTileOffset(-1, 0));
        Assert.Null(map.GetTileOffset(5, 0));
        Assert.Null(map.GetTileOffset(0, 5));
        Assert.False(map.IsInBounds(100, 100));
    }
}
