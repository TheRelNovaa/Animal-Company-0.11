using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class RuleTile : Tile
	{
		[Header("Rule Tile Settings")]
		public RuledTileset ruledTileset;

		[Space]
		public Socket posZSocket;

		public Socket negZSocket;

		public Socket posXSocket;

		public Socket negXSocket;

		public override void RenderTile(Archetype archetype)
		{
			base.RenderTile(archetype);
			bool[] open = new bool[4] { negXSocket.isOpen, negZSocket.isOpen, posXSocket.isOpen, posZSocket.isOpen };
			int closedCount = 0;
			int firstClosed = 0;
			for (int i = 0; i < open.Length; i++)
			{
				if (!open[i])
				{
					if (closedCount == 0)
					{
						firstClosed = i;
					}
					closedCount++;
				}
			}
			int rotation = 0;
			RuledTile prefab = null;
			if (closedCount == 0)
			{
				rotation = UnityEngine.Random.Range(0, 4);
				prefab = ruledTileset.GetRandomTile(TileRuleType.Rule_Open);
			}
			else if (closedCount == 4)
			{
				rotation = UnityEngine.Random.Range(0, 4);
				prefab = ruledTileset.GetRandomTile(TileRuleType.Rule_Closed);
			}
			else if (closedCount == 1)
			{
				prefab = ruledTileset.GetRandomTile(TileRuleType.Rule_I);
				rotation = -firstClosed;
			}
			else if (closedCount == 3)
			{
				int firstOpen = 0;
				for (int i = 0; i < open.Length; i++)
				{
					if (open[i])
					{
						firstOpen = i;
						break;
					}
				}
				rotation = 3 - firstOpen;
				prefab = ruledTileset.GetRandomTile(TileRuleType.Rule_U);
			}
			else if (closedCount == 2)
			{
				if (!open[(firstClosed + 2) % 4])
				{
					prefab = ruledTileset.GetRandomTile(TileRuleType.Rule_II);
					rotation = UnityEngine.Random.Range(0, 2) != 0 ? firstClosed : firstClosed + 2;
				}
				else
				{
					prefab = ruledTileset.GetRandomTile(TileRuleType.Rule_L);
					rotation = firstClosed == 0 && !open[3] ? 1 : -firstClosed;
				}
			}
			if (prefab == null)
			{
				Log.Error(LogChannel.LevelGenerator, "No ruled tile found for rule type: " + closedCount.ToString());
				return;
			}
			RuledTile tile = Instantiate(prefab);
			tile.transform.position = transform.position;
			tile.transform.localRotation = Quaternion.Euler(0f, rotation * 90, 0f) * transform.rotation;
			tile.transform.SetParent(transform.transform, true);
			tile.GetComponent<RuledTile>().RenderTile(archetype, this);
		}
	}
}
