using System.Diagnostics;
using PocketEmpire.Config;
using PocketEmpire.Events;
using PocketEmpire.Simulation;

const int defaultGames = 1000;
const int turnsPerGame = 150;

int games = defaultGames;
if (args.Length >= 2 && args[0] == "--games" && int.TryParse(args[1], out int parsed) && parsed > 0)
    games = parsed;

GameConfigLoader.LoadAllFromDirectory(Path.Combine(AppContext.BaseDirectory, "resources"));

var sw = Stopwatch.StartNew();
var stats = new Dictionary<string, int>(StringComparer.Ordinal);

for (int game = 1; game <= games; game++)
{
    var bus = new GameEventBus();
    var setup = new GameSetup(35, 35);
    setup.Setup(eventBus: bus);

    using var tm = new TurnManager(setup.Factions, setup.World, setup.FogMaps, setup.DiplomacyManager, bus);

    for (int i = 0; i < turnsPerGame; i++)
    {
        tm.NextTurn();
        if (tm.IsGameOver) break;
    }

    var ranked = tm.GetRankedFactions();
    var winner = ranked.Count == 0 ? null : ranked[0];
    if (winner is not null)
        stats[winner.Name] = stats.GetValueOrDefault(winner.Name) + 1;
}

sw.Stop();
double elapsedSec = sw.Elapsed.TotalSeconds;
long msPerGame = sw.ElapsedMilliseconds / games;

Console.WriteLine($"Games: {games} | Turns: {turnsPerGame} | Map: 35x35");
Console.WriteLine($"Time: {elapsedSec:F1}s ({msPerGame}ms per game)");

foreach (var entry in stats.OrderByDescending(e => e.Value))
{
    double pct = entry.Value * 100.0 / games;
    Console.WriteLine($"{entry.Key,-16} {entry.Value,4} ({pct:F1}%)");
}
