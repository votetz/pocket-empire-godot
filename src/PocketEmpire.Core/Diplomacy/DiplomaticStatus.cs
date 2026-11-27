namespace PocketEmpire.Diplomacy;

public enum DiplomaticStatus
{
    War,
    Neutral,
    Allied,
    Devoted
}

public static class DiplomaticStatusHelper
{
    public static DiplomaticStatus FromValue(int value) => value switch
    {
        <= -30 => DiplomaticStatus.War,
        <= 29 => DiplomaticStatus.Neutral,
        <= 69 => DiplomaticStatus.Allied,
        _ => DiplomaticStatus.Devoted
    };
}
