using PocketEmpire.Config;
using PocketEmpire.Diplomacy;
using PocketEmpire.Economy;
using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Fsm;
using PocketEmpire.Objective;
using PocketEmpire.Tech;
using PocketEmpire.World;

namespace PocketEmpire.Simulation;

public sealed class TurnManager : IDisposable
{
    private readonly List<Faction> _factions;
    private readonly PocketEmpire.World.World _world;
    private readonly Dictionary<int, FogMap> _fogMaps;
    private readonly EconomyManager _economyManager = new();
    private readonly VictoryManager _victoryManager;
    private readonly UnitMover _unitMover;
    private readonly AIProductionStrategy _aiProductionStrategy;
    private readonly UnitSpawner _unitSpawner;
    private readonly TechTree _techTree = new();
    private readonly CasusBelliManager _casusBelliManager = new();
    private readonly EventManager _eventManager;
    private readonly GameEventBus _eventBus;
    private readonly Action<Faction>? _playerTurnHandler;

    private int _currentFactionIndex;

    public int CurrentTurn { get; private set; } = 1;
    public DiplomacyManager DiplomacyManager { get; }
    public bool IsWaitingForPlayerInput { get; private set; }

    public Faction CurrentFaction => _factions[_currentFactionIndex];
    public bool IsGameOver => _victoryManager.GameOver;
    public Faction? Winner => _victoryManager.Winner;

    public TurnManager(
        List<Faction> factions,
        PocketEmpire.World.World world,
        Dictionary<int, FogMap> fogMaps,
        DiplomacyManager diplomacyManager,
        GameEventBus? eventBus = null,
        Random? rng = null,
        Action<Faction>? playerTurnHandler = null)
    {
        _factions = factions;
        _world = world;
        _fogMaps = fogMaps;
        DiplomacyManager = diplomacyManager;
        _eventBus = eventBus ?? GameEventBus.Default;
        _playerTurnHandler = playerTurnHandler;

        var random = rng ?? new Random();
        _victoryManager = new VictoryManager(factions, _eventBus);
        _unitMover = new UnitMover(_eventBus);
        _aiProductionStrategy = new AIProductionStrategy(random);
        _unitSpawner = new UnitSpawner(world, fogMaps, _aiProductionStrategy, _eventBus, random);
        _eventManager = new EventManager(world, eventBus: _eventBus, rng: random);
    }

    public void NextTurn()
    {
        if (IsGameOver || IsWaitingForPlayerInput) return;

        var current = _factions[_currentFactionIndex];
        if (!current.IsAlive)
        {
            AdvanceTurnPointer();
            return;
        }

        ProcessFactionEffects(current);
        StartFactionTurn(current);

        if (!current.IsAI && _playerTurnHandler is null)
        {
            IsWaitingForPlayerInput = true;
            return;
        }

        if (!current.IsAI)
            _playerTurnHandler?.Invoke(current);

        FinishFactionTurn(current);
    }

    public void EndPlayerTurn()
    {
        if (!IsWaitingForPlayerInput || IsGameOver) return;

        IsWaitingForPlayerInput = false;
        FinishFactionTurn(_factions[_currentFactionIndex]);
    }

    public List<Faction> GetRankedFactions() => _victoryManager.GetRankedFactions();

    private void StartFactionTurn(Faction faction)
    {
        _eventBus.Publish(new GameEvent.TurnStarted(CurrentTurn, faction));

        _eventManager.ProcessEvents(faction);
        _economyManager.ProcessFactionEconomy(faction, _world);

        if (CurrentTurn % 10 == 0 && faction.Config is not null && faction.Config.GoldDividendPercent > 0)
        {
            int dividend = (int)(faction.GoldEarnedSinceLastDividend * faction.Config.GoldDividendPercent / 100.0);
            if (dividend > 0) faction.AddGold(dividend);
            faction.GoldEarnedSinceLastDividend = 0;
        }

        ProcessResearch(faction);

        PocketEmpire.World.World aiWorld = faction.IsAI && _fogMaps.TryGetValue(faction.Id, out var fog)
            ? new VisibleWorld(_world, fog, faction.Id.ToString())
            : _world;

        foreach (var unit in faction.Units.ToList())
        {
            if (!unit.IsAlive) continue;
            unit.ResetOD();
            unit.Update();

            if (!faction.IsAI) continue;

            unit.UpdateAI(aiWorld);
            if (!unit.IsAlive) continue;

            if (unit.UnitState == UnitState.Fleeing)
            {
                _unitMover.MoveUnitTowardCity(unit, faction, aiWorld);
            }
            else if (unit.Range == 1 && unit.UnitState is not (UnitState.Wander or UnitState.Gathering))
            {
                _unitMover.MoveUnitTowardEnemy(unit, faction, aiWorld);
            }
        }
    }

    private void FinishFactionTurn(Faction faction)
    {
        CleanDeadUnits();
        _victoryManager.CheckEliminationVictory(_factions);
        if (IsGameOver) return;

        foreach (var city in faction.Cities.ToList())
        {
            if (!city.IsAlive) continue;
            city.Update();
            _unitSpawner.TrySpawnUnit(city, faction, CurrentTurn);
        }

        AdvanceTurnPointer();
    }

    private void AdvanceTurnPointer()
    {
        _currentFactionIndex++;
        if (_currentFactionIndex >= _factions.Count)
        {
            _currentFactionIndex = 0;
            CurrentTurn++;
            _victoryManager.CheckTimerVictory(CurrentTurn);
            DiplomacyManager.TickCooldowns();
            _casusBelliManager.TickCooldowns(CurrentTurn);
            EvaluateWarDeclarations();
            EvaluatePeace();
        }
    }

    private void EvaluateWarDeclarations()
    {
        EvaluateReputationDecay();

        foreach (var a in _factions)
        {
            if (!a.IsAlive || !a.IsAI) continue;
            foreach (var b in _factions)
            {
                if (!b.IsAlive || a.Id == b.Id) continue;
                if (DiplomacyManager.IsHostile(a.Id, b.Id)) continue;

                var reason = _casusBelliManager.FindReason(a, b, _world, DiplomacyManager, CurrentTurn);
                if (reason is not null)
                {
                    DiplomacyManager.DeclareWar(a, b, CurrentTurn, reason.Id);
                    _casusBelliManager.OnWarDeclared(reason.Id, a, b, CurrentTurn);
                }
            }
        }
    }

    private void EvaluateReputationDecay()
    {
        foreach (var a in _factions)
        {
            if (!a.IsAlive) continue;
            foreach (var b in _factions)
            {
                if (!b.IsAlive || a.Id == b.Id) continue;
                if (DiplomacyManager.IsHostile(a.Id, b.Id)) continue;

                int delta = 0;
                int factionRepDrain = a.Config?.BorderContactRepDrain ?? 0;

                foreach (var unit in a.Units)
                {
                    if (!unit.IsAlive) continue;
                    foreach (var cb in b.Cities)
                    {
                        if (!cb.IsAlive) continue;
                        int dist = HexUtils.GetDistance(unit.Q, unit.R, cb.Q, cb.R);
                        if (dist <= 5) { delta -= 2 + factionRepDrain; break; }
                        if (dist <= 8) { delta -= 1 + factionRepDrain; break; }
                    }
                }

                foreach (var ca in a.Cities)
                {
                    if (!ca.IsAlive) continue;
                    foreach (var cb in b.Cities)
                    {
                        if (!cb.IsAlive) continue;
                        if (HexUtils.GetDistance(ca.Q, ca.R, cb.Q, cb.R) <= 6)
                            delta -= 3;
                    }
                }

                if (delta != 0)
                    DiplomacyManager.ModifyReputation(a.Id, b.Id, delta);
            }
        }
    }

    private void EvaluatePeace()
    {
        foreach (var a in _factions)
        {
            if (!a.IsAlive || !a.IsAI) continue;
            foreach (var b in _factions)
            {
                if (!b.IsAlive || a.Id == b.Id) continue;
                if (!DiplomacyManager.IsHostile(a.Id, b.Id)) continue;

                int myPower = CalculateMilitaryPower(a);
                int enemyPower = CalculateMilitaryPower(b);
                int warDuration = DiplomacyManager.GetWarDuration(a.Id, b.Id, CurrentTurn);
                int citiesLost = DiplomacyManager.GetCitiesLostInWar(a.Id, b.Id, a.CityCount);
                int reputation = DiplomacyManager.GetReputation(a.Id, b.Id);

                bool armyDestroyed = myPower < enemyPower * 0.2;
                bool lostCities = citiesLost >= 2;
                bool warExhaustion = warDuration > 15 && reputation > -30;

                if (armyDestroyed || lostCities || warExhaustion)
                    DiplomacyManager.MakePeace(a, b);
            }
        }
    }

    private static int CalculateMilitaryPower(Faction faction) =>
        faction.Units.Where(u => u.IsAlive).Sum(u => u.Attack + u.Defense + u.Hp);

    private void CleanDeadUnits()
    {
        foreach (var faction in _factions)
        {
            faction.Units.RemoveAll(u => !u.IsAlive);
            faction.Cities.RemoveAll(c => !c.IsAlive);
            if (faction.CityCount == 0)
                faction.IsAlive = false;
        }
        _world.InvalidateCache();
    }

    private void ProcessFactionEffects(Faction faction)
    {
        foreach (var unit in faction.Units)
        {
            if (!unit.IsAlive) continue;
            var snapshot = unit.ActiveEffects.ToList();
            unit.TickEffects();
            foreach (var entry in snapshot)
            {
                if (entry.Key.TickDamage > 0)
                    _eventBus.Publish(new GameEvent.StatusTick(unit, entry.Key, entry.Key.TickDamage));
            }
        }
    }

    private void ProcessResearch(Faction faction)
    {
        int researchYield = faction.CityCount + faction.Cities.Sum(c => c.GetResearchBonus());
        if (faction.Config is not null)
            researchYield = (int)(researchYield * faction.Config.ResearchMultiplier);

        faction.AddResearchPoints(researchYield);

        if (faction.CurrentResearch is not null)
        {
            var tech = TechConfigLoader.GetConfig(faction.CurrentResearch);
            if (tech is not null && faction.ResearchProgress >= tech.Cost)
            {
                faction.ResearchedTechs.Add(faction.CurrentResearch);
                _eventBus.Publish(new GameEvent.ResearchCompleted(faction, tech));
                faction.CurrentResearch = null;
                faction.ResearchProgress = 0;
            }
        }

        if (faction.IsAI && faction.CurrentResearch is null)
        {
            string? next = _aiProductionStrategy.ChooseTech(faction, _techTree);
            if (next is not null)
            {
                faction.CurrentResearch = next;
                faction.ResearchProgress = 0;
            }
        }
    }

    public void Dispose() => _victoryManager.Dispose();
}
