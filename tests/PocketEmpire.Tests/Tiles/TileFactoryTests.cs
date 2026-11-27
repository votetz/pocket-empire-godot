using PocketEmpire.Tiles;

namespace PocketEmpire.Tests.Tiles;

public class TileFactoryTests
{
    [Fact]
    public void Create_SetsCoordinatesTypeAndNotImproved()
    {
        var tile = TileFactory.Create(4, -2, TileType.Forest);

        Assert.Equal(4, tile.Q);
        Assert.Equal(-2, tile.R);
        Assert.Equal(TileType.Forest, tile.Type);
        Assert.False(tile.Improved);
    }

    [Fact]
    public void TileTypeExtensions_MovementAndWaterFlagsMatchSpec()
    {
        Assert.True(TileType.Mountain.BlocksMovement());
        Assert.True(TileType.Ocean.BlocksMovement());
        Assert.False(TileType.Shallows.BlocksMovement());

        Assert.True(TileType.Ocean.IsWater());
        Assert.True(TileType.Shallows.IsWater());
        Assert.False(TileType.Grass.IsWater());

        Assert.Equal(1, TileType.Grass.MovementCost());
        Assert.Equal(2, TileType.Forest.MovementCost());
        Assert.Equal(3, TileType.Mountain.MovementCost());
    }
}
