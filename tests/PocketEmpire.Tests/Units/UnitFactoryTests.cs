using PocketEmpire.Config;
using PocketEmpire.Units;

namespace PocketEmpire.Tests.Units;

public class UnitFactoryTests
{
    public UnitFactoryTests()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "resources", "units.json");
        UnitConfig.LoadFromJson(File.ReadAllText(path));
    }

    [Fact]
    public void LoadFromJson_LoadsAllTenUnitTypes()
    {
        Assert.Equal(10, UnitConfig.All.Count);
    }

    [Fact]
    public void Create_LightUnit_HasCorrectStats()
    {
        var unit = UnitFactory.Create(UnitType.Light, "u1", "Soldier", 0, 0, "f1");

        Assert.NotNull(unit);
        Assert.Equal(UnitType.Light, unit.UnitType);
        Assert.Equal("Soldier", unit.Name);
        Assert.Equal("f1", unit.FactionId);
        Assert.Equal(0, unit.Q);
        Assert.Equal(0, unit.R);
        // LIGHT: hp=12, attack=3, defense=2, movement=2, range=1
        Assert.Equal(12, unit.MaxHp);
        Assert.Equal(3, unit.Attack);
        Assert.Equal(2, unit.Defense);
        Assert.Equal(2, unit.Movement);
        Assert.Equal(1, unit.Range);
        Assert.Equal(4, unit.SightRange);
        Assert.Equal(UnitRole.Assault, unit.UnitRole);
        Assert.Equal(MovementType.Ground, unit.MovementType);
    }

    [Fact]
    public void Create_ArcherUnit_HasRange2()
    {
        var unit = UnitFactory.Create(UnitType.Archer, "u2", "Archer", 1, 1, "f1");

        Assert.Equal(UnitType.Archer, unit.UnitType);
        // ARCHER: range=2, hp=10, attack=3
        Assert.Equal(2, unit.Range);
        Assert.Equal(10, unit.MaxHp);
        Assert.Equal(3, unit.Attack);
    }

    [Fact]
    public void Create_SettlerUnit_HasZeroAttack()
    {
        var unit = UnitFactory.Create(UnitType.Settler, "u4", "Settler", 5, 5, "f2");

        Assert.Equal(UnitType.Settler, unit.UnitType);
        // SETTLER: attack=0, hp=5
        Assert.Equal(0, unit.Attack);
        Assert.Equal(5, unit.MaxHp);
    }

    [Fact]
    public void Create_ScoutUnit_HasHighMovement()
    {
        var unit = UnitFactory.Create(UnitType.Scout, "u5", "Scout", 0, 0, "f1");

        // SCOUT: movement=4, attack=1
        Assert.Equal(4, unit.Movement);
        Assert.Equal(1, unit.Attack);
    }

    [Fact]
    public void Create_SetsPosition()
    {
        var unit = UnitFactory.Create(UnitType.Heavy, "u6", "Knight", 10, 20, "f3");

        Assert.Equal(10, unit.Q);
        Assert.Equal(20, unit.R);
    }

    [Fact]
    public void Create_MageAndCatapult_LoadSpecialFields()
    {
        var mageStats = UnitConfig.GetConfig(UnitType.Mage);
        Assert.NotNull(mageStats.RoleByAbility);
        Assert.Equal(UnitRole.Assassin, mageStats.RoleByAbility!["TELEPORT"]);
        Assert.Equal(0.3, mageStats.EffectChance, 5);

        var catapult = UnitFactory.Create(UnitType.Catapult, "u7", "Catapult", 2, 3, "f1");
        Assert.Equal(MovementType.Transportable, catapult.MovementType);
        Assert.Equal(UnitRole.Siege, catapult.UnitRole);
        Assert.Equal(3, catapult.Range);
    }
}
