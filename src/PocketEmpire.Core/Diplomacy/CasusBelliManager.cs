using PocketEmpire.Config;
using PocketEmpire.Entities;

namespace PocketEmpire.Diplomacy;

public class CasusBelliManager
{
    private const int PeacePeriod = 20;
    private const int ReputationThreshold = -30;

    private readonly Dictionary<string, CasusBelli> _reasons = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _cooldowns = new(StringComparer.Ordinal);
    private readonly List<CasusBelli> _orderedReasons = new();

    public CasusBelliManager()
    {
        Register(new BorderIncursion());
        Register(new TerritorialDispute());
        Register(new WeakNeighbor());
        Register(new MilitaryDominance());
    }

    private void Register(CasusBelli cb)
    {
        _reasons[cb.Id] = cb;
        _orderedReasons.Add(cb);
    }

    public CasusBelli? FindReason(
        Faction a,
        Faction b,
        PocketEmpire.World.World world,
        DiplomacyManager dm,
        int currentTurn)
    {
        if (currentTurn < PeacePeriod) return null;
        if (dm.GetReputation(a.Id, b.Id) > ReputationThreshold) return null;

        foreach (var cb in _orderedReasons)
        {
            if (IsOnCooldown(cb.Id, a.Id, b.Id)) continue;
            if (cb.Check(a, b, world, currentTurn)) return cb;
        }
        return null;
    }

    public void OnWarDeclared(string reasonId, Faction a, Faction b, int currentTurn)
    {
        var config = CasusBelliConfigLoader.GetConfig(reasonId);
        int cooldown = config?.Cooldown ?? 10;
        _cooldowns[CooldownKey(a.Id, b.Id, reasonId)] = currentTurn + cooldown;
    }

    private bool IsOnCooldown(string reasonId, int factionA, int factionB) =>
        _cooldowns.ContainsKey(CooldownKey(factionA, factionB, reasonId));

    public void TickCooldowns(int currentTurn)
    {
        foreach (var key in _cooldowns.Where(e => e.Value <= currentTurn).Select(e => e.Key).ToList())
            _cooldowns.Remove(key);
    }

    private static string CooldownKey(int a, int b, string reasonId) =>
        $"{Math.Min(a, b)}-{Math.Max(a, b)}:{reasonId}";
}
