using PocketEmpire.Config;
using PocketEmpire.Events;
using PocketEmpire.Fsm;
using PocketEmpire.Units;

namespace PocketEmpire.Entities;

public class Unit : Entity
{
    private readonly int _baseMovement;

    public string Name { get; }
    public int Attack { get; set; }
    public int Defense { get; }
    public int Range { get; }
    public int SightRange { get; }
    public int Cost { get; }
    public int DefenseModifier { get; set; }
    public string FactionId { get; }
    public UnitType UnitType { get; }
    public MovementType MovementType { get; }
    public UnitState UnitState { get; set; }
    public State? CurrentState { get; set; }
    public Dictionary<StatusEffectConfig, int> ActiveEffects { get; } = new();
    public AbilityType? AbilityType { get; set; }
    public int BlinkRange { get; }
    public UnitRole UnitRole { get; set; }
    public double EffectChance { get; }
    public int RemainingOD { get; private set; }
    public int Xp { get; private set; }
    public int Level { get; private set; }
    public int XpToNextLevel { get; private set; }
    public int MovementBonus { get; set; }

    public int Movement =>
        UnitType is UnitType.Settler or UnitType.Worker
            ? _baseMovement
            : _baseMovement + MovementBonus;

    protected Unit(Builder builder)
        : base(builder.IdValue, builder.QValue, builder.RValue, builder.HpValue, builder.MaxHpValue)
    {
        Name = builder.NameValue;
        Attack = builder.AttackValue;
        Defense = builder.DefenseValue;
        _baseMovement = builder.MovementValue;
        Range = builder.RangeValue;
        SightRange = builder.SightRangeValue;
        Cost = builder.CostValue;
        FactionId = builder.FactionIdValue;
        UnitType = builder.UnitTypeValue;
        MovementType = builder.MovementTypeValue;
        UnitState = builder.UnitStateValue;
        CurrentState = new IdleState();
        RemainingOD = builder.MovementValue;
        AbilityType = builder.AbilityTypeValue;
        BlinkRange = builder.AbilityTypeValue == Units.AbilityType.Teleport ? 3 : 0;
        UnitRole = builder.UnitRoleValue;
        EffectChance = builder.EffectChanceValue;
        Level = builder.LevelValue;
        XpToNextLevel = builder.XpToNextLevelValue;
    }

    public void ResetOD() => RemainingOD = Movement;

    public bool SpendOD(int cost)
    {
        if (RemainingOD < cost) return false;
        RemainingOD -= cost;
        return true;
    }

    public void UpdateAI(PocketEmpire.World.World world)
    {
        CurrentState?.Update(this, world);
    }

    public void ChangeState(State newState, UnitState stateEnum)
    {
        CurrentState?.Exit(this);
        CurrentState = newState;
        UnitState = stateEnum;
        newState.Enter(this);
        GameEventBus.Default.Publish(new GameEvent.UnitStateChanged(this));
    }

    public void ApplyEffect(StatusEffectConfig effect, int duration) =>
        ActiveEffects[effect] = duration;

    public int TickEffects()
    {
        int totalDamage = 0;
        foreach (var entry in ActiveEffects.ToList())
        {
            int damage = entry.Key.TickDamage;
            if (damage > 0)
            {
                TakeDamage(damage);
                totalDamage += damage;
            }

            int remaining = entry.Value - 1;
            if (remaining <= 0)
                ActiveEffects.Remove(entry.Key);
            else
                ActiveEffects[entry.Key] = remaining;
        }
        return totalDamage;
    }

    public bool HasEffect(StatusEffectConfig? effect) =>
        effect is not null && ActiveEffects.ContainsKey(effect);

    public bool HasEffect(string effectName) =>
        ActiveEffects.Keys.Any(e => e.Name == effectName);

    public void AddXp(int amount)
    {
        if (amount <= 0) return;

        Xp += amount;
        while (Xp >= XpToNextLevel)
        {
            Xp -= XpToNextLevel;
            Level++;
            Attack += 1;
            MaxHp += 2;
            Hp = Math.Min(MaxHp, Hp + 2);
            XpToNextLevel = (int)(XpToNextLevel * 1.5);
            GameEventBus.Default.Publish(new GameEvent.UnitLevelUp(this, Level));
        }
    }

    public sealed class Builder
    {
        internal string IdValue { get; }
        internal int QValue { get; }
        internal int RValue { get; }
        internal string FactionIdValue { get; }
        internal string NameValue { get; private set; } = string.Empty;
        internal int HpValue { get; private set; } = 10;
        internal int MaxHpValue { get; private set; } = 10;
        internal int AttackValue { get; private set; } = 2;
        internal int DefenseValue { get; private set; } = 1;
        internal int MovementValue { get; private set; } = 1;
        internal int RangeValue { get; private set; } = 1;
        internal int SightRangeValue { get; private set; }
        internal int CostValue { get; private set; } = 1;
        internal int LevelValue { get; } = 1;
        internal int XpToNextLevelValue { get; } = 100;
        internal UnitType UnitTypeValue { get; private set; }
        internal MovementType MovementTypeValue { get; private set; }
        internal PocketEmpire.Fsm.UnitState UnitStateValue { get; private set; } = PocketEmpire.Fsm.UnitState.Idle;
        internal AbilityType? AbilityTypeValue { get; private set; }
        internal UnitRole UnitRoleValue { get; private set; }
        internal double EffectChanceValue { get; private set; }

        public Builder(string id, int q, int r, string factionId)
        {
            IdValue = id;
            QValue = q;
            RValue = r;
            FactionIdValue = factionId;
        }

        public Builder Name(string name) { NameValue = name; return this; }

        public Builder Hp(int hp)
        {
            HpValue = hp;
            MaxHpValue = hp;
            return this;
        }

        public Builder Attack(int attack) { AttackValue = attack; return this; }
        public Builder Defense(int defense) { DefenseValue = defense; return this; }
        public Builder Movement(int movement) { MovementValue = movement; return this; }
        public Builder Range(int range) { RangeValue = range; return this; }
        public Builder SightRange(int sightRange) { SightRangeValue = sightRange; return this; }
        public Builder Cost(int cost) { CostValue = cost; return this; }
        public Builder UnitState(UnitState unitState) { UnitStateValue = unitState; return this; }
        public Builder UnitType(UnitType unitType) { UnitTypeValue = unitType; return this; }
        public Builder MovementType(MovementType movementType) { MovementTypeValue = movementType; return this; }
        public Builder AbilityType(AbilityType? abilityType) { AbilityTypeValue = abilityType; return this; }
        public Builder UnitRole(UnitRole unitRole) { UnitRoleValue = unitRole; return this; }
        public Builder EffectChance(double effectChance) { EffectChanceValue = effectChance; return this; }

        public Builder Config(UnitStats stats)
        {
            Hp(stats.Hp);
            Attack(stats.Attack);
            Defense(stats.Defense);
            Movement(stats.Movement);
            Range(stats.Range);
            SightRange(stats.Movement + stats.Range + 1);
            Cost(stats.Cost);
            MovementType(stats.MovementType);
            UnitRole(stats.UnitRole);
            EffectChance(stats.EffectChance);
            return this;
        }

        public Unit Build() => new(this);
    }
}
