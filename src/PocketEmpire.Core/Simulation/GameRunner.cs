using PocketEmpire.Entities;
using PocketEmpire.Events;

namespace PocketEmpire.Simulation;

/// <summary>
/// Headless-вариант GameRunner без консольного рендера и логгера.
/// </summary>
public sealed class GameRunner : IDisposable
{
    public GameSetup Setup { get; }
    public TurnManager TurnManager { get; }

    public GameRunner(
        GameSetup setup,
        GameEventBus? eventBus = null,
        Random? rng = null,
        Action<Faction>? playerTurnHandler = null)
    {
        Setup = setup;
        TurnManager = new TurnManager(
            setup.Factions,
            setup.World,
            setup.FogMaps,
            setup.DiplomacyManager,
            eventBus,
            rng,
            playerTurnHandler);
    }

    public void Run(int maxTurns = 150, Action<int, Faction>? onTurnCompleted = null)
    {
        for (int i = 0; i < maxTurns; i++)
        {
            var currentFaction = TurnManager.CurrentFaction;
            TurnManager.NextTurn();

            if (Setup.FogMaps.TryGetValue(currentFaction.Id, out var fog))
                fog.Update(currentFaction);

            onTurnCompleted?.Invoke(TurnManager.CurrentTurn, currentFaction);

            if (TurnManager.IsGameOver)
                break;
        }
    }

    public void Dispose() => TurnManager.Dispose();
}
