using PocketEmpire.World;
using Xunit;

namespace PocketEmpire.Tests.World;

public class PerlinNoiseTests
{
    [Fact]
    public void Noise_MatchesJavaVersion()
    {
        var p = new PerlinNoise(12345);
        Assert.Equal(0.02126528768000023, p.Noise(3.7, 2.2), 12);
        Assert.Equal(0.146484375, p.Noise(10.5, 20.25), 12);
        Assert.Equal(0.052239050239999085, p.Noise(-4.3, 8.8), 12);
    }

    [Fact]
    public void Noise_AtLatticePoints_IsZero()
    {
        var p = new PerlinNoise(1);
        Assert.Equal(0.0, p.Noise(3, 4), 12);
    }

    [Fact]
    public void Noise_SameSeed_SameResult() =>
        Assert.Equal(new PerlinNoise(99).Noise(1.5, 2.5), new PerlinNoise(99).Noise(1.5, 2.5));
}
