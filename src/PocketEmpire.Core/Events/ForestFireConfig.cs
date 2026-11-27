namespace PocketEmpire.Events;

public class ForestFireConfig
{
    public double Chance { get; set; }
    public double SpreadChance { get; set; }
    public int BurnDuration { get; set; }
    public int RecoverDuration { get; set; }
    public int DamagePerTurn { get; set; }

    public static ForestFireConfig CreateFallback() => new()
    {
        Chance = 0.05,
        SpreadChance = 0.3,
        BurnDuration = 7,
        RecoverDuration = 20,
        DamagePerTurn = 3
    };
}
