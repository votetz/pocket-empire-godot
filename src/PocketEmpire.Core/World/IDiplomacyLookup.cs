namespace PocketEmpire.World;

/// <summary>
/// Минимальный контракт проверки враждебности фракций, чтобы World не зависел
/// напрямую от реализации DiplomacyManager.
/// </summary>
public interface IDiplomacyLookup
{
    bool IsHostile(int factionA, int factionB);
}
