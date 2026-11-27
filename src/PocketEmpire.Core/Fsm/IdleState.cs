using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Fsm;

public class IdleState : State
{
    private const double FleeThreshold = 0.5;
    private const int EntrenchRange = 5;
    private const int WanderRange = 15;
    private const int GatherRadius = 2;

    public void Enter(Unit unit) { }

    public void Update(Unit unit, PocketEmpire.World.World world)
    {
        if (unit.UnitType == UnitType.Settler)
        {
            unit.ChangeState(new SettleState(), UnitState.Settling);
            return;
        }
        if (unit.UnitType == UnitType.Worker)
        {
            unit.ChangeState(new WorkState(), UnitState.Working);
            return;
        }
        if (unit.UnitType == UnitType.Scout)
        {
            unit.ChangeState(new WanderState(), UnitState.Wander);
            return;
        }

        if (unit.Hp < unit.MaxHp)
            HealAtBorder(unit, world);

        if (unit.Hp <= unit.MaxHp * FleeThreshold)
        {
            unit.ChangeState(new FleeState(), UnitState.Fleeing);
            return;
        }

        if (unit.UnitType == UnitType.Catapult && world.FindNearestEnemyCity(unit) is not null)
        {
            unit.ChangeState(new AttackState(), UnitState.Attacking);
            return;
        }

        var foreign = world.FindNearestForeign(unit);
        if (foreign is null)
        {
            unit.ChangeState(new WanderState(), UnitState.Wander);
            return;
        }

        if (FsmHelpers.IsCombatUnit(unit.UnitType))
        {
            int nearbyAllies = FsmHelpers.CountNearbyAllies(unit, world, GatherRadius);
            if (nearbyAllies < FsmHelpers.GetGatherThreshold(unit.UnitType))
            {
                unit.ChangeState(new GatheringState(), UnitState.Gathering);
                return;
            }
        }

        var enemy = world.FindNearestHostile(unit);
        if (enemy is null)
        {
            int distToForeign = HexUtils.GetDistance(unit.Q, unit.R, foreign.Q, foreign.R);
            if (distToForeign > EntrenchRange)
                unit.ChangeState(new WanderState(), UnitState.Wander);
            return;
        }

        int dist = HexUtils.GetDistance(unit.Q, unit.R, enemy.Q, enemy.R);
        if (dist > WanderRange)
        {
            unit.ChangeState(new WanderState(), UnitState.Wander);
            return;
        }
        if (dist > EntrenchRange)
        {
            unit.ChangeState(new EntrenchState(), UnitState.Entrench);
            return;
        }

        if (unit.Range > 1)
            unit.ChangeState(new SkirmishState(), UnitState.Skirmish);
        else
            unit.ChangeState(new AttackState(), UnitState.Attacking);
    }

    private static void HealAtBorder(Unit unit, PocketEmpire.World.World world)
    {
        var faction = FsmHelpers.FindFaction(world, unit.FactionId);
        if (faction is null) return;

        foreach (var city in faction.Cities)
        {
            if (!city.IsAlive) continue;
            int dist = HexUtils.GetDistance(unit.Q, unit.R, city.Q, city.R);
            if (dist <= city.BorderRadius)
            {
                int healAmount = 1 + city.GetHealBonus();
                unit.RestoreHp(healAmount);
                GameEventBus.Default.Publish(new GameEvent.UnitHealed(unit, healAmount));
                return;
            }
        }
    }

    public void Exit(Unit unit) { }
}
