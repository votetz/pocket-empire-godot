using PocketEmpire.Config;

namespace PocketEmpire.Units;

public enum UnitRole
{
    Assault,
    Tank,
    Assassin,
    Sniper,
    Siege,
    Support,
    Civilian
}

public static class UnitRoleExtensions
{
    public static bool Counters(this UnitRole role, UnitRole other) =>
        RoleConfig.GetCounters().TryGetValue(role, out var targets) && targets.Contains(other);

    public static int GetAttackBonus(this UnitRole role, UnitRole target) =>
        role.Counters(target) ? 2 : 0;
}
