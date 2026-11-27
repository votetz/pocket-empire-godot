using System.Globalization;
using PocketEmpire.Config;
using PocketEmpire.Diplomacy;
using PocketEmpire.Entities;
using PocketEmpire.Events;
using PocketEmpire.Tiles;
using PocketEmpire.Units;
using PocketEmpire.World;

namespace PocketEmpire.Simulation;

public class GameSetup
{
    private readonly int _mapWidth;
    private readonly int _mapHeight;
    private readonly Random _rng;

    public Map Map { get; private set; } = null!;
    public PocketEmpire.World.World World { get; private set; } = null!;
    public List<Faction> Factions { get; } = new();
    public Dictionary<int, FogMap> FogMaps { get; } = new();
    public DiplomacyManager DiplomacyManager { get; private set; } = null!;

    public GameSetup(int mapWidth, int mapHeight, Random? rng = null)
    {
        _mapWidth = mapWidth;
        _mapHeight = mapHeight;
        _rng = rng ?? new Random();
    }

    public void Setup(long? seed = null, GameEventBus? eventBus = null)
    {
        Factions.Clear();
        FogMaps.Clear();
        DiplomacyManager = new DiplomacyManager(eventBus);

        const int maxMapAttempts = 10;
        for (int i = 0; i < maxMapAttempts; i++)
        {
            Map = seed.HasValue
                ? MapGenerator.GenerateRandomMap(_mapWidth, _mapHeight, seed.Value + i)
                : MapGenerator.GenerateRandomMap(_mapWidth, _mapHeight);

            if (IsMapPlayable(40)) break;
        }

        CreateFactions();
        DiplomacyManager.Init(Factions);
        World = new PocketEmpire.World.World(Map, Factions, DiplomacyManager);
        CreateFogMaps();
    }

    private bool IsMapPlayable(int minPassablePercent)
    {
        int total = _mapWidth * _mapHeight;
        int passable = 0;
        for (int col = 0; col < _mapWidth; col++)
        {
            for (int row = 0; row < _mapHeight; row++)
            {
                int q = col - (row - (row & 1)) / 2;
                if (IsValidCityTile(q, row)) passable++;
            }
        }
        return (passable * 100) / total >= minPassablePercent;
    }

    private void CreateFactions()
    {
        var allIds = FactionConfigLoader.GetAll()
            .Select(f => f.Id)
            .OrderBy(_ => _rng.Next())
            .Take(3)
            .ToList();

        var positions = GenerateStartPositions(allIds.Count, minDist: 12);

        for (int i = 0; i < allIds.Count; i++)
        {
            var cfg = FactionConfigLoader.GetConfig(allIds[i])!;
            int colorInt = int.Parse(cfg.Color.Replace("#", ""), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            var faction = new Faction(i + 1, cfg.Name, colorInt)
            {
                IsAI = true,
                Config = cfg,
                Gold = 10 + cfg.StartingGold
            };

            CreateInitialUnitsAndCities(faction, (i + 1).ToString(), positions[i].Q, positions[i].R);
            Factions.Add(faction);
        }
    }

    private (int Q, int R)[] GenerateStartPositions(int count, int minDist)
    {
        int centerQ = _mapWidth / 2;
        int centerR = _mapHeight / 2;
        int radius = Math.Min(_mapWidth, _mapHeight) / 3;

        for (int attempt = 0; attempt < 500; attempt++)
        {
            var positions = new (int Q, int R)[count];
            bool valid = true;
            double angleOffset = _rng.NextDouble() * (2 * Math.PI);

            for (int i = 0; i < count; i++)
            {
                bool placed = false;
                double baseAngle = angleOffset + (2 * Math.PI / count) * i;

                for (int tryIdx = 0; tryIdx < 100; tryIdx++)
                {
                    double jitter = _rng.NextDouble() * 0.6 - 0.3;
                    double angle = baseAngle + jitter;
                    int q = centerQ + (int)Math.Round(Math.Cos(angle) * radius);
                    int r = centerR + (int)Math.Round(Math.Sin(angle) * radius);

                    int col = Math.Clamp(q + (r - (r & 1)) / 2, 1, _mapWidth - 2);
                    r = Math.Clamp(r, 1, _mapHeight - 2);
                    q = col - (r - (r & 1)) / 2;

                    if (!IsValidCityTile(q, r) || !HasEnoughExpansionRoom(q, r, 15))
                        continue;

                    bool tooClose = false;
                    for (int j = 0; j < i; j++)
                    {
                        if (HexUtils.GetDistance(q, r, positions[j].Q, positions[j].R) < minDist)
                        {
                            tooClose = true;
                            break;
                        }
                    }

                    if (!tooClose)
                    {
                        positions[i] = (q, r);
                        placed = true;
                        break;
                    }
                }

                if (!placed)
                {
                    valid = false;
                    break;
                }
            }

            if (valid) return positions;
            radius = Math.Max(3, radius - 1);
        }

        return GenerateFallbackPositions(count);
    }

    private bool HasEnoughExpansionRoom(int q, int r, int minTiles)
    {
        int count = 0;
        for (int dq = -7; dq <= 7; dq++)
        {
            for (int dr = Math.Max(-7, -dq - 7); dr <= Math.Min(7, -dq + 7); dr++)
            {
                if (dq == 0 && dr == 0) continue;
                if (IsValidCityTile(q + dq, r + dr)) count++;
            }
        }
        return count >= minTiles;
    }

    private (int Q, int R)[] GenerateFallbackPositions(int count)
    {
        var fallback = new (int Q, int R)[count];
        int centerCol = _mapWidth / 2;
        int centerRow = _mapHeight / 2;
        int spacing = Math.Max(5, Math.Min(_mapWidth, _mapHeight) / (count + 1));

        for (int i = 0; i < count; i++)
        {
            int col = Math.Clamp(centerCol + (int)Math.Round(Math.Cos(2 * Math.PI * i / count) * spacing), 1, _mapWidth - 2);
            int row = Math.Clamp(centerRow + (int)Math.Round(Math.Sin(2 * Math.PI * i / count) * spacing), 1, _mapHeight - 2);
            int q = col - (row - (row & 1)) / 2;
            var pos = FindValidCityTile(q, row);

            if (!HasEnoughExpansionRoom(pos.Q, pos.R, 15))
            {
                bool found = false;
                for (int dq = -10; dq <= 10 && !found; dq++)
                {
                    for (int dr = Math.Max(-10, -dq - 10); dr <= Math.Min(10, -dq + 10); dr++)
                    {
                        if (dq == 0 && dr == 0) continue;
                        int nq = q + dq;
                        int nr = row + dr;
                        if (IsValidCityTile(nq, nr) && HasEnoughExpansionRoom(nq, nr, 15))
                        {
                            pos = (nq, nr);
                            found = true;
                            break;
                        }
                    }
                }
            }

            fallback[i] = pos;
        }
        return fallback;
    }

    private void CreateInitialUnitsAndCities(Faction faction, string factionId, int preferQ, int preferR)
    {
        var cityPos = FindValidCityTile(preferQ, preferR);

        var scout = UnitFactory.Create(UnitType.Scout, $"scout_{factionId}", UnitNamesLoader.GetRandomName(), cityPos.Q, cityPos.R, factionId);
        if (faction.Config is not null && faction.Config.MovementBonus != 0)
            scout.MovementBonus = faction.Config.MovementBonus;
        faction.AddUnit(scout);

        var city = new City($"city{factionId}", cityPos.Q, cityPos.R, $"{faction.Name} Capital", 50, 50, 5, 10, factionId, $"leader{factionId}", 3);
        faction.AddCity(city);
    }

    private (int Q, int R) FindValidCityTile(int preferQ, int preferR)
    {
        if (IsValidCityTile(preferQ, preferR) && HasEnoughExpansionRoom(preferQ, preferR, 15))
            return (preferQ, preferR);

        for (int radius = 1; radius <= 20; radius++)
        {
            for (int dq = -radius; dq <= radius; dq++)
            {
                for (int dr = Math.Max(-radius, -dq - radius); dr <= Math.Min(radius, -dq + radius); dr++)
                {
                    if (dq == 0 && dr == 0) continue;
                    int nq = preferQ + dq;
                    int nr = preferR + dr;
                    if (IsValidCityTile(nq, nr) && HasEnoughExpansionRoom(nq, nr, 15))
                        return (nq, nr);
                }
            }
        }
        return (preferQ, preferR);
    }

    private bool IsValidCityTile(int q, int r)
    {
        if (!Map.IsInBounds(q, r)) return false;
        var tile = Map.GetTile(q, r);
        return tile is not null && !tile.Type.IsWater() && !tile.Type.BlocksMovement();
    }

    private void CreateFogMaps()
    {
        foreach (var faction in Factions)
            FogMaps[faction.Id] = new FogMap(Map);
    }
}
