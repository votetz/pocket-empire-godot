using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.World;

namespace PocketEmpire.Diplomacy;

public class DiplomacyManager : IDiplomacyLookup
{
    private const int WarCooldown = 10;
    private const int WarReputation = -50;

    private readonly Dictionary<int, Dictionary<int, int>> _reputation = new();
    private readonly Dictionary<string, int> _warCooldowns = new();
    private readonly Dictionary<string, int> _warStartTurn = new();
    private readonly Dictionary<string, Dictionary<int, int>> _citiesAtWarStart = new();
    private readonly GameEventBus _eventBus;

    public DiplomacyManager(GameEventBus? eventBus = null)
    {
        _eventBus = eventBus ?? GameEventBus.Default;
    }

    public void Init(IReadOnlyList<Faction> factions)
    {
        foreach (var a in factions)
        {
            foreach (var b in factions)
            {
                if (a.Id == b.Id) continue;

                int baseRep = (a.Config?.StartingReputation ?? 0) + (b.Config?.StartingReputation ?? 0);
                SetReputation(a.Id, b.Id, baseRep);
            }
        }
    }

    public int GetReputation(int factionA, int factionB)
    {
        if (factionA == factionB) return 100;
        return _reputation.TryGetValue(factionA, out var inner) && inner.TryGetValue(factionB, out int val)
            ? val
            : 0;
    }

    public DiplomaticStatus GetStatus(int factionA, int factionB) =>
        DiplomaticStatusHelper.FromValue(GetReputation(factionA, factionB));

    public bool IsHostile(int factionA, int factionB) =>
        GetStatus(factionA, factionB) == DiplomaticStatus.War;

    public bool IsAllied(int factionA, int factionB)
    {
        var status = GetStatus(factionA, factionB);
        return status is DiplomaticStatus.Allied or DiplomaticStatus.Devoted;
    }

    public void ModifyReputation(int factionA, int factionB, int delta)
    {
        int currentA = GetReputation(factionA, factionB);
        int newVal = Math.Clamp(currentA + delta, -100, 100);
        SetReputation(factionA, factionB, newVal);
        SetReputation(factionB, factionA, newVal);
    }

    public void DeclareWar(Faction aggressor, Faction target, int currentTurn, string reason)
    {
        if (IsHostile(aggressor.Id, target.Id)) return;

        string key = PairKey(aggressor.Id, target.Id);
        if (_warCooldowns.GetValueOrDefault(key) > 0) return;

        ModifyReputation(aggressor.Id, target.Id, WarReputation);
        _warCooldowns[key] = WarCooldown;
        _warStartTurn[key] = currentTurn;
        _citiesAtWarStart[key] = new Dictionary<int, int>
        {
            [aggressor.Id] = aggressor.CityCount,
            [target.Id] = target.CityCount
        };

        aggressor.ActiveWarCount++;
        target.ActiveWarCount++;

        _eventBus.Publish(new GameEvent.WarDeclared(aggressor, target, reason));
    }

    public void MakePeace(Faction a, Faction b)
    {
        if (!IsHostile(a.Id, b.Id)) return;

        string key = PairKey(a.Id, b.Id);
        _warStartTurn.Remove(key);
        _citiesAtWarStart.Remove(key);

        SetReputation(a.Id, b.Id, 0);
        SetReputation(b.Id, a.Id, 0);

        a.ActiveWarCount = Math.Max(0, a.ActiveWarCount - 1);
        b.ActiveWarCount = Math.Max(0, b.ActiveWarCount - 1);

        _eventBus.Publish(new GameEvent.PeaceDeclared(a, b));
    }

    public void TickCooldowns()
    {
        foreach (var key in _warCooldowns.Keys.ToList())
            _warCooldowns[key] = Math.Max(0, _warCooldowns[key] - 1);
    }

    public int GetWarDuration(int factionA, int factionB, int currentTurn)
    {
        string key = PairKey(factionA, factionB);
        return _warStartTurn.TryGetValue(key, out int start) ? currentTurn - start : 0;
    }

    public int GetCitiesLostInWar(int factionA, int factionB, int currentCities)
    {
        string key = PairKey(factionA, factionB);
        if (!_citiesAtWarStart.TryGetValue(key, out var atStart)) return 0;
        int citiesAtStart = atStart.GetValueOrDefault(factionA, currentCities);
        return Math.Max(0, citiesAtStart - currentCities);
    }

    public void FormAlliance(Faction a, Faction b)
    {
        if (IsHostile(a.Id, b.Id)) return;
        SetReputation(a.Id, b.Id, 45);
        SetReputation(b.Id, a.Id, 45);
        _eventBus.Publish(new GameEvent.AllianceFormed(a, b));
    }

    private void SetReputation(int factionA, int factionB, int value)
    {
        if (!_reputation.TryGetValue(factionA, out var inner))
        {
            inner = new Dictionary<int, int>();
            _reputation[factionA] = inner;
        }
        inner[factionB] = value;
    }

    private static string PairKey(int a, int b) =>
        $"{Math.Min(a, b)}-{Math.Max(a, b)}";
}
