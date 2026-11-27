using PocketEmpire.Config;
using PocketEmpire.Entities;
using PocketEmpire.Tech;
using PocketEmpire.World;

namespace PocketEmpire.Events;

public abstract record GameEvent
{
    public sealed record UnitMoved(Unit Unit, int FromQ, int FromR, int ToQ, int ToR) : GameEvent;
    public sealed record UnitAttacked(Unit Attacker, Unit Defender, int Damage) : GameEvent;
    public sealed record UnitDied(Unit Unit, Unit? Killer) : GameEvent;
    public sealed record UnitHealed(Unit Unit, int Amount) : GameEvent;
    public sealed record GameOver(Faction Winner, string Reason, IReadOnlyList<Faction> RankedFactions) : GameEvent;
    public sealed record TurnStarted(int Turn, Faction Faction) : GameEvent;
    public sealed record CounterAttacked(Unit Attacker, Unit Defender, int Damage) : GameEvent;
    public sealed record UnitSpawned(Unit Unit) : GameEvent;
    public sealed record UnitStateChanged(Unit Unit) : GameEvent;
    public sealed record CityAttacked(Unit Attacker, City City, int Damage) : GameEvent;
    public sealed record CityDestroyed(City City, Unit Attacker) : GameEvent;
    public sealed record CityFounded(City City, Unit Settler) : GameEvent;
    public sealed record TileImproved(Tile Tile, Unit Worker) : GameEvent;
    public sealed record BuildingBuilt(City City, BuildingConfig Building) : GameEvent;
    public sealed record StatusApplied(Unit Unit, StatusEffectConfig Effect, int Duration) : GameEvent;
    public sealed record StatusTick(Unit Unit, StatusEffectConfig Effect, int Damage) : GameEvent;
    public sealed record MageBlinked(Unit Unit, int FromQ, int FromR, int ToQ, int ToR) : GameEvent;
    public sealed record CityCaptured(City City, Unit Captor, string OldFactionId) : GameEvent;
    public sealed record UnitLevelUp(Unit Unit, int Level) : GameEvent;
    public sealed record ResearchCompleted(Faction Faction, TechnologyConfig Tech) : GameEvent;
    public sealed record WarDeclared(Faction Aggressor, Faction Target, string Reason) : GameEvent;
    public sealed record PeaceDeclared(Faction A, Faction B) : GameEvent;
    public sealed record AllianceFormed(Faction A, Faction B) : GameEvent;
    public sealed record ForestFireStarted(int Q, int R) : GameEvent;
    public sealed record ForestFireSpread(int Q, int R) : GameEvent;
    public sealed record ForestFireDamage(Unit Unit, int Damage) : GameEvent;
    public sealed record ForestBurnt(int Q, int R) : GameEvent;
    public sealed record ForestRecovered(int Q, int R) : GameEvent;
}
