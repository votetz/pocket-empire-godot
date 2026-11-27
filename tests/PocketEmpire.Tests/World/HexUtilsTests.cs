using PocketEmpire.World;

namespace PocketEmpire.Tests.World;

public class HexUtilsTests
{
    [Fact]
    public void GetDistance_SameHex_ReturnsZero()
    {
        Assert.Equal(0, HexUtils.GetDistance(0, 0, 0, 0));
        Assert.Equal(0, HexUtils.GetDistance(5, 3, 5, 3));
    }

    [Fact]
    public void GetDistance_Adjacent_ReturnsOne()
    {
        Assert.Equal(1, HexUtils.GetDistance(0, 0, 1, 0));   // east
        Assert.Equal(1, HexUtils.GetDistance(0, 0, 1, -1));  // northeast
        Assert.Equal(1, HexUtils.GetDistance(0, 0, 0, -1));  // northwest
        Assert.Equal(1, HexUtils.GetDistance(0, 0, -1, 0));  // west
        Assert.Equal(1, HexUtils.GetDistance(0, 0, -1, 1));  // southwest
        Assert.Equal(1, HexUtils.GetDistance(0, 0, 0, 1));   // southeast
    }

    [Fact]
    public void GetDistance_TwoSteps_ReturnsTwo()
    {
        Assert.Equal(2, HexUtils.GetDistance(2, 0, 0, 2));
    }

    [Fact]
    public void GetDistance_NegativeCoords_ReturnsExpected()
    {
        Assert.Equal(1, HexUtils.GetDistance(-1, -1, 0, -1));
        Assert.Equal(3, HexUtils.GetDistance(-3, 2, -1, 3));
    }

    [Fact]
    public void GetDistance_IsSymmetric()
    {
        Assert.Equal(
            HexUtils.GetDistance(1, 2, 4, 5),
            HexUtils.GetDistance(4, 5, 1, 2));
    }

    [Fact]
    public void GetNeighbors_ReturnsSix()
    {
        Assert.Equal(6, HexUtils.GetNeighbors(0, 0).Count);
    }

    [Fact]
    public void GetNeighbors_ContainsExpectedDirections()
    {
        var neighbors = HexUtils.GetNeighbors(3, 4);
        (int Q, int R)[] expected =
        {
            (4, 4), (4, 3), (3, 3), (2, 4), (2, 5), (3, 5)
        };

        foreach (var e in expected)
            Assert.Contains(e, neighbors);
    }
}
