using PocketEmpire.Config;
using PocketEmpire.Units;

namespace PocketEmpire.Tests.Units;

public class UnitRoleTests
{
    public UnitRoleTests()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "resources", "counters.json");
        RoleConfig.LoadFromJson(File.ReadAllText(path));
    }

    [Fact]
    public void Counters_MatchesCountersJson()
    {
        Assert.True(UnitRole.Assassin.Counters(UnitRole.Sniper));
        Assert.True(UnitRole.Assassin.Counters(UnitRole.Siege));
        Assert.True(UnitRole.Assassin.Counters(UnitRole.Support));
        Assert.True(UnitRole.Sniper.Counters(UnitRole.Tank));
        Assert.True(UnitRole.Tank.Counters(UnitRole.Assault));
        Assert.True(UnitRole.Assault.Counters(UnitRole.Assassin));

        Assert.False(UnitRole.Civilian.Counters(UnitRole.Assault));
        Assert.False(UnitRole.Sniper.Counters(UnitRole.Assassin));
    }

    [Fact]
    public void GetAttackBonus_ReturnsTwoWhenCounteringZeroOtherwise()
    {
        Assert.Equal(2, UnitRole.Tank.GetAttackBonus(UnitRole.Assault));
        Assert.Equal(0, UnitRole.Tank.GetAttackBonus(UnitRole.Sniper));
    }
}
