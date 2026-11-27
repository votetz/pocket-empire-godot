using PocketEmpire.Entities;
using PocketEmpire.Events;

namespace PocketEmpire.Objective;

public sealed class VictoryManager : IDisposable
{
    private const int TurnLimit = 50;
    private const int VpPerCityPerTurn = 1;
    private const int MaxCityVp = 2;
    private const int VpPerKill = 5;
    private const int VpPerCityFounded = 10;
    private const int VpPerTileImproved = 3;

    private readonly Dictionary<string, Faction> _factionsById = new(StringComparer.Ordinal);
    private readonly GameEventBus _eventBus;
    private readonly IDisposable _subscription;

    public bool GameOver { get; private set; }
    public Faction? Winner { get; private set; }

    public VictoryManager(IEnumerable<Faction> factions, GameEventBus? eventBus = null)
    {
        foreach (var faction in factions)
            _factionsById[faction.Id.ToString()] = faction;

        _eventBus = eventBus ?? GameEventBus.Default;
        _subscription = _eventBus.Subscribe(OnEvent);
    }

    private void OnEvent(GameEvent gameEvent)
    {
        if (GameOver) return;

        switch (gameEvent)
        {
            case GameEvent.UnitDied(_, var killer):
                OnUnitKilled(killer);
                break;
            case GameEvent.CityFounded(_, var settler):
                AwardVp(settler.FactionId, VpPerCityFounded);
                break;
            case GameEvent.TileImproved(_, var worker):
                AwardVp(worker.FactionId, VpPerTileImproved);
                break;
            case GameEvent.TurnStarted(_, var faction):
                int cities = Math.Min(faction.CityCount, MaxCityVp);
                faction.AddVictoryPoints(cities * VpPerCityPerTurn);
                break;
        }
    }

    private void OnUnitKilled(Unit? killer)
    {
        if (killer is null) return;
        AwardVp(killer.FactionId, VpPerKill);
    }

    private void AwardVp(string factionId, int points)
    {
        if (_factionsById.TryGetValue(factionId, out var faction))
            faction.AddVictoryPoints(points);
    }

    public void CheckTimerVictory(int turn)
    {
        if (GameOver || turn < TurnLimit) return;

        Faction? best = null;
        int bestVp = -1;
        foreach (var faction in _factionsById.Values)
        {
            if (faction.IsAlive && faction.VictoryPoints > bestVp)
            {
                bestVp = faction.VictoryPoints;
                best = faction;
            }
        }

        if (best is not null)
            EndGame(best, $"Turn limit reached ({TurnLimit})");
    }

    public void CheckEliminationVictory(IEnumerable<Faction> factions)
    {
        if (GameOver) return;

        Faction? alive = null;
        int aliveCount = 0;
        foreach (var faction in factions)
        {
            if (faction.IsAlive)
            {
                alive = faction;
                aliveCount++;
            }
        }

        if (aliveCount <= 1 && alive is not null)
            EndGame(alive, "Last faction standing");
    }

    public List<Faction> GetRankedFactions()
    {
        var alive = _factionsById.Values
            .Where(f => f.IsAlive)
            .OrderByDescending(f => f.VictoryPoints)
            .ToList();

        if (alive.Count > 0)
            return alive;

        return _factionsById.Values
            .OrderByDescending(f => f.VictoryPoints)
            .ToList();
    }

    private void EndGame(Faction winner, string reason)
    {
        GameOver = true;
        Winner = winner;
        _eventBus.Publish(new GameEvent.GameOver(winner, reason, GetRankedFactions()));
    }

    public void Dispose() => _subscription.Dispose();
}
