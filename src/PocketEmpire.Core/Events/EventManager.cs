using PocketEmpire.Entities;
using PocketEmpire.Tiles;
using PocketEmpire.World;

namespace PocketEmpire.Events;

public class EventManager
{
    private readonly PocketEmpire.World.World _world;
    private readonly Random _rng;
    private readonly ForestFireConfig _config;
    private readonly GameEventBus _eventBus;

    public EventManager(
        PocketEmpire.World.World world,
        ForestFireConfig? config = null,
        GameEventBus? eventBus = null,
        Random? rng = null)
    {
        _world = world;
        _config = config ?? EventConfigLoader.GetForestFireConfig();
        _eventBus = eventBus ?? GameEventBus.Default;
        _rng = rng ?? new Random();
    }

    public void ProcessEvents(Faction faction)
    {
        var map = _world.Map;
        for (int col = 0; col < map.Width; col++)
        {
            for (int row = 0; row < map.Height; row++)
            {
                var tile = map.GetTileOffset(col, row);
                if (tile is null) continue;

                ProcessForestFire(tile, faction);
                ProcessBurning(tile, faction);
                ProcessRecovery(tile);
            }
        }
    }

    private void ProcessForestFire(Tile tile, Faction faction)
    {
        if (tile.Type != TileType.Forest || tile.IsBurning) return;
        if (_rng.NextDouble() >= _config.Chance) return;

        tile.BurningTurns = _config.BurnDuration;
        _eventBus.Publish(new GameEvent.ForestFireStarted(tile.Q, tile.R));
        ApplyBurnDamage(tile, faction);
        SpreadFire(tile);
    }

    private void ProcessBurning(Tile tile, Faction faction)
    {
        if (!tile.IsBurning) return;

        ApplyBurnDamage(tile, faction);
        SpreadFire(tile);

        tile.BurningTurns--;
        if (tile.BurningTurns == 0)
        {
            tile.Type = TileType.ScorchedEarth;
            tile.RecoverTurns = _config.RecoverDuration;
            _eventBus.Publish(new GameEvent.ForestBurnt(tile.Q, tile.R));
        }
    }

    private void ProcessRecovery(Tile tile)
    {
        if (!tile.IsScorched || tile.RecoverTurns <= 0) return;

        tile.RecoverTurns--;
        if (tile.RecoverTurns == 0)
        {
            tile.Type = TileType.Forest;
            _eventBus.Publish(new GameEvent.ForestRecovered(tile.Q, tile.R));
        }
    }

    private void ApplyBurnDamage(Tile tile, Faction faction)
    {
        foreach (var unit in faction.Units)
        {
            if (!unit.IsAlive) continue;
            if (unit.Q == tile.Q && unit.R == tile.R)
            {
                unit.TakeDamage(_config.DamagePerTurn);
                _eventBus.Publish(new GameEvent.ForestFireDamage(unit, _config.DamagePerTurn));
            }
        }
    }

    private void SpreadFire(Tile tile)
    {
        foreach (var (dq, dr) in HexUtils.Directions)
        {
            int nq = tile.Q + dq;
            int nr = tile.R + dr;
            if (!_world.Map.IsInBounds(nq, nr)) continue;

            var neighbor = _world.Map.GetTile(nq, nr);
            if (neighbor is null || neighbor.Type != TileType.Forest || neighbor.IsBurning) continue;

            if (_rng.NextDouble() < _config.SpreadChance)
            {
                neighbor.BurningTurns = _config.BurnDuration;
                _eventBus.Publish(new GameEvent.ForestFireSpread(nq, nr));
            }
        }
    }
}
