using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Simulation;
using PocketEmpire.Units;

namespace PocketEmpire.Tests.Simulation;

public class CombatResolverTests
{
    public CombatResolverTests()
    {
        UnitConfig.LoadFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "units.json")));
        RoleConfig.LoadFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "counters.json")));
        StatusEffectConfigLoader.LoadFromJson(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "resources", "status_effects.json")));
    }

    [Fact]
    public void CalculateDamage_Formula()
    {
        // attack - (defense / 2), min 1 -> 10 - (6 / 2) = 7
        Assert.Equal(7, CombatResolver.CalculateDamage(10, 6, null, null));
    }

    [Fact]
    public void CalculateDamage_ZeroDefense()
    {
        Assert.Equal(8, CombatResolver.CalculateDamage(8, 0, null, null));
    }

    [Fact]
    public void CalculateDamage_DefenseExceedsAttack_ReturnsMinOne()
    {
        Assert.Equal(1, CombatResolver.CalculateDamage(3, 10, null, null));
    }

    [Fact]
    public void CalculateDamage_EqualValues()
    {
        Assert.Equal(3, CombatResolver.CalculateDamage(5, 5, null, null));
    }

    [Fact]
    public void CalculateDamage_HighDefense_ReturnsMinOne()
    {
        Assert.Equal(1, CombatResolver.CalculateDamage(1, 100, null, null));
    }

    [Fact]
    public void CalculateDamage_LowDefense_IntegerDivision()
    {
        Assert.Equal(1, CombatResolver.CalculateDamage(1, 1, null, null));
    }

    [Fact]
    public void ResolveCombat_DamagesDefenderAndTriggersCounterAttack()
    {
        var bus = new GameEventBus();
        var events = new List<GameEvent>();
        using var sub = bus.Subscribe(events.Add);

        var attacker = UnitFactory.Create(UnitType.Light, "u1", "Attacker", 0, 0, "1");
        var defender = UnitFactory.Create(UnitType.Light, "u2", "Defender", 1, 0, "2");
        var f1 = new Faction(1, "F1", 0);
        var f2 = new Faction(2, "F2", 1);

        CombatResolver.ResolveCombat(attacker, defender, 0, 0, f1, f2, bus);

        Assert.True(defender.Hp < defender.MaxHp);
        Assert.True(attacker.Hp < attacker.MaxHp);
        Assert.Contains(events, e => e is GameEvent.UnitAttacked);
        Assert.Contains(events, e => e is GameEvent.CounterAttacked);
    }
}
