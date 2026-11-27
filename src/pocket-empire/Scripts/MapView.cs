using Godot;
using PocketEmpire.Tiles;
using PocketEmpire.World;

namespace PocketEmpire.Godot;

public partial class MapView : TileMapLayer
{
	private const int AtlasSourceId = 0;

	public void RenderMap(Map map)
	{
		Clear();

		for (int row = 0; row < map.Height; row++)
		{
			for (int col = 0; col < map.Width; col++)
			{
				var tile = map.GetTileOffset(col, row);
				if (tile is null) continue;

				SetCell(new Vector2I(col, row), AtlasSourceId, GetAtlasCoords(tile.Type));
			}
		}
	}

	public Tile? GetTileAtLocalMouse(Map map)
	{
		Vector2I cell = LocalToMap(GetLocalMousePosition());
		int col = cell.X;
		int row = cell.Y;
		int q = col - (row - (row & 1)) / 2;
		return map.GetTile(q, row);
	}

	public Vector2 GetMapCenterLocal(Map map) =>
		MapToLocal(new Vector2I(map.Width / 2, map.Height / 2));

	private static Vector2I GetAtlasCoords(TileType type) => type switch
	{
		TileType.Grass => new Vector2I(0, 1),
		TileType.Plains => new Vector2I(1, 1),
		TileType.Desert => new Vector2I(0, 2),
		TileType.Savanna => new Vector2I(0, 3),
		TileType.Forest => new Vector2I(2, 1),
		TileType.Jungle => new Vector2I(1, 0),
		TileType.Taiga => new Vector2I(0, 4),
		TileType.Tundra => new Vector2I(0, 5),
		TileType.Mountain => new Vector2I(3, 1),
		TileType.Caves => new Vector2I(0, 6),
		TileType.Shallows => new Vector2I(5, 0),
		TileType.Ocean => new Vector2I(4, 0),
		TileType.Swamps => new Vector2I(0, 7),
		TileType.ScorchedEarth => new Vector2I(1, 2),
		_ => new Vector2I(0, 1)
	};
}
