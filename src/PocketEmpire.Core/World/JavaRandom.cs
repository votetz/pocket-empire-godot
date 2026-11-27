namespace PocketEmpire.World;

public class JavaRandom
{
    private const long Multiplier = 0x5DEECE66DL;
    private const long Addend = 0xBL;
    private const long Mask = (1L << 48) - 1;
    private const double DoubleUnit = 1.0 / (1L << 53);

    private long _seed;

    public JavaRandom(long seed)
    {
        SetSeed(seed);
    }

    public void SetSeed(long seed)
    {
        _seed = (seed ^ Multiplier) & Mask;
    }

    protected int Next(int bits)
    {
        _seed = (_seed * Multiplier + Addend) & Mask;
        return (int)((ulong)_seed >> (48 - bits));
    }

    public int NextInt() => Next(32);

    public int NextInt(int bound)
    {
        if (bound <= 0)
            throw new ArgumentOutOfRangeException(nameof(bound), "bound must be positive");

        int r = Next(31);
        int m = bound - 1;
        if ((bound & m) == 0)
        {
            r = (int)((bound * (long)r) >> 31);
        }
        else
        {
            for (int u = r; u - (r = u % bound) + m < 0; u = Next(31))
            {
            }
        }
        return r;
    }

    public double NextDouble() =>
        (((long)Next(26) << 27) + Next(27)) * DoubleUnit;
}
