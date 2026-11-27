using PocketEmpire.World;

namespace PocketEmpire.Tests.World;

public class JavaRandomTests
{
    [Fact]
    public void NextInt_SameSeed_ProducesIdenticalSequence()
    {
        var a = new JavaRandom(12345);
        var b = new JavaRandom(12345);

        for (int i = 0; i < 50; i++)
            Assert.Equal(a.NextInt(100), b.NextInt(100));
    }

    [Fact]
    public void NextInt_WithBound_StaysInRange()
    {
        var rng = new JavaRandom(42);
        for (int i = 0; i < 200; i++)
        {
            int val = rng.NextInt(7);
            Assert.InRange(val, 0, 6);
        }
    }

    [Fact]
    public void NextInt_PowerOfTwoBound_StaysInRange()
    {
        var rng = new JavaRandom(99);
        for (int i = 0; i < 200; i++)
        {
            int val = rng.NextInt(256);
            Assert.InRange(val, 0, 255);
        }
    }

    [Fact]
    public void NextInt_NonPositiveBound_Throws()
    {
        var rng = new JavaRandom(1);
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(-5));
    }
}
