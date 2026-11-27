using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Fsm;
using PocketEmpire.Tech;
using PocketEmpire.Tiles;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Simulation;

public static class CombatResolver
{
    private static readonly Random Rng = new();

    public static void ResolveCombat(
        Unit attacker,
        Unit defender,
        int terrainBonus,
        int attackerTerrainModifier,
        Faction? attackerFaction,
        Faction? defenderFaction,
        GameEventBus? eventBus = null)
    {
        if (attacker.HasEffect("STUNNED")) return;

        var bus = eventBus ?? GameEventBus.Default;

        var frozen = StatusEffectConfigLoader.GetConfig("FROZEN");
        var burning = StatusEffectConfigLoader.GetConfig("BURNING");
        var poisoned = StatusEffectConfigLoader.GetConfig("POISONED");

        int attackMod = attacker.HasEffect(frozen) ? -1 : 0;
        int defenseMod = 0;
        if (defender.HasEffect(burning)) defenseMod -= 1;
        if (defender.HasEffect(frozen)) defenseMod -= 1;

        int mageAtkBonus = 0;
        double mageEffectChanceBonus = 0.0;
        if (attacker.UnitType == UnitType.Mage && attackerFaction is not null && attackerFaction.HasTech("ELEMENTAL_MASTERY"))
        {
            var tech = TechConfigLoader.GetConfig("ELEMENTAL_MASTERY");
            if (tech is not null)
            {
                mageAtkBonus = tech.MageAtkBonus ?? 0;
                mageEffectChanceBonus = tech.MageEffectChanceBonus ?? 0.0;
            }
        }

        int factionAtkBonus = attackerFaction?.Config?.AtkBonus ?? 0;
        int warBonus = (attackerFaction?.Config?.WarAtkBonusPerWar ?? 0) > 0
            ? attackerFaction!.Config!.WarAtkBonusPerWar * attackerFaction.ActiveWarCount
            : 0;

        int damageToDefender = CalculateDamage(
            attacker.Attack + attackMod + attackerTerrainModifier + mageAtkBonus + factionAtkBonus + warBonus,
            defender.Defense + defender.DefenseModifier + defenseMod + terrainBonus,
            attacker.UnitRole,
            defender.UnitRole);

        defender.TakeDamage(damageToDefender);
        bus.Publish(new GameEvent.UnitAttacked(attacker, defender, damageToDefender));

        double factionEffectChanceBonus = attackerFaction?.Config?.EffectChanceBonus ?? 0.0;
        double effectiveEffectChance = attacker.EffectChance + mageEffectChanceBonus + factionEffectChanceBonus;

        if (attacker.UnitType == UnitType.Mage && defender.IsAlive && attacker.AbilityType is AbilityType ability)
        {
            if (Rng.NextDouble() < effectiveEffectChance)
            {
                StatusEffectConfig? effect = ability switch
                {
                    AbilityType.Fire => burning,
                    AbilityType.Ice => frozen,
                    AbilityType.Poison => poisoned,
                    AbilityType.Teleport => null,
                    _ => null
                };

                if (effect is not null)
                {
                    defender.ApplyEffect(effect, effect.DefaultDuration);
                    bus.Publish(new GameEvent.StatusApplied(defender, effect, effect.DefaultDuration));
                }
            }
        }

        int distance = HexUtils.GetDistance(attacker.Q, attacker.R, defender.Q, defender.R);
        if (defender.IsAlive && defender.Range >= distance)
        {
            int counterAttackMod = defender.HasEffect(frozen) ? -1 : 0;
            int counterDefenseMod = attacker.HasEffect(burning) ? -1 : 0;

            bool isGuardianCounter = defender.UnitType == UnitType.Guardian;
            bool isEntrenched = isGuardianCounter && defender.UnitState == UnitState.Entrench;
            int factionEntrench = isEntrenched ? (defenderFaction?.Config?.EntrenchBonus ?? 0) : 0;
            int guardianAttackBonus = isGuardianCounter ? (isEntrenched ? 2 + factionEntrench : 1) : 0;
            double guardianStunChance = isGuardianCounter ? (isEntrenched ? 0.22 : 0.15) : 0.0;

            int damageToAttacker = CalculateDamage(
                defender.Attack + counterAttackMod + guardianAttackBonus,
                attacker.Defense + attacker.DefenseModifier + counterDefenseMod,
                defender.UnitRole,
                attacker.UnitRole);

            attacker.TakeDamage(damageToAttacker);
            bus.Publish(new GameEvent.CounterAttacked(attacker, defender, damageToAttacker));

            if (isGuardianCounter && attacker.IsAlive && Rng.NextDouble() < guardianStunChance)
            {
                var stunned = StatusEffectConfigLoader.GetConfig("STUNNED");
                if (stunned is not null)
                {
                    attacker.ApplyEffect(stunned, stunned.DefaultDuration);
                    bus.Publish(new GameEvent.StatusApplied(attacker, stunned, stunned.DefaultDuration));
                }
            }
        }

        if (!defender.IsAlive)
        {
            attacker.AddXp(defender.Cost / 2);
            bus.Publish(new GameEvent.UnitDied(defender, attacker));
        }

        if (!attacker.IsAlive)
        {
            defender.AddXp(attacker.Cost / 2);
            bus.Publish(new GameEvent.UnitDied(attacker, defender));
        }
    }

    public static void ResolveCityAttack(Unit attacker, City city, PocketEmpire.World.World world, GameEventBus? eventBus = null)
    {
        var bus = eventBus ?? GameEventBus.Default;
        int damageToCity = CalculateDamage(attacker.Attack, 0, attacker.UnitRole, null);

        if (city.Hp <= damageToCity)
        {
            if (ShouldCapture(attacker, world))
            {
                string oldFactionId = city.FactionId;
                city.Capture(attacker.FactionId);

                foreach (var faction in world.Factions)
                {
                    string fid = faction.Id.ToString();
                    if (fid == oldFactionId) faction.RemoveCity(city);
                    if (fid == attacker.FactionId) faction.AddCity(city);
                }

                bus.Publish(new GameEvent.CityCaptured(city, attacker, oldFactionId));
            }
            else
            {
                city.TakeDamage(damageToCity);
                foreach (var faction in world.Factions)
                {
                    if (faction.Id.ToString() == city.FactionId)
                        faction.RemoveCity(city);
                }
                bus.Publish(new GameEvent.CityDestroyed(city, attacker));
            }
        }
        else
        {
            city.TakeDamage(damageToCity);
            bus.Publish(new GameEvent.CityAttacked(attacker, city, damageToCity));
        }
    }

    private static bool ShouldCapture(Unit attacker, PocketEmpire.World.World world)
    {
        var faction = world.Factions.FirstOrDefault(f => f.Id.ToString() == attacker.FactionId);
        return faction is null || faction.CityCount < 4;
    }

    public static int CalculateDamage(int attack, int defense, UnitRole? attackerRole, UnitRole? targetRole)
    {
        int bonus = attackerRole.HasValue && targetRole.HasValue
            ? attackerRole.Value.GetAttackBonus(targetRole.Value)
            : 0;
        int damage = attack + bonus - defense / 2;
        return Math.Max(1, damage);
    }

    public static int CalculateDefenderTerrainBonus(PocketEmpire.World.World world, int q, int r, Faction? defenderFaction)
    {
        var tile = world.Map.GetTile(q, r);
        if (tile is null) return 0;

        int bonus = tile.Type.DefendBonus();
        if (tile.Type == TileType.Forest && defenderFaction?.Config is not null && defenderFaction.Config.ForestDefBonus != 0)
            bonus += defenderFaction.Config.ForestDefBonus;

        return bonus;
    }

    public static int CalculateAttackerTerrainModifier(PocketEmpire.World.World world, int q, int r) =>
        world.Map.GetTile(q, r)?.Type.AttackModifier() ?? 0;
}
