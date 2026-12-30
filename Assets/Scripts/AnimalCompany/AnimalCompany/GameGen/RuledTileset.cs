using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	[CreateAssetMenu(fileName = "RuledTileset", menuName = "GameGen/Ruled Tile Set")]
	public class RuledTileset : ScriptableObject
	{
		[HideArrayElementLabel]
		public List<RuledTile> tiles_Open = new List<RuledTile>();

		[Space]
		[HideArrayElementLabel]
		public List<RuledTile> tiles_I = new List<RuledTile>();

		[Space]
		[HideArrayElementLabel]
		public List<RuledTile> tiles_L = new List<RuledTile>();

		[HideArrayElementLabel]
		[Space]
		public List<RuledTile> tiles_II = new List<RuledTile>();

		[HideArrayElementLabel]
		[Space]
		public List<RuledTile> tiles_U = new List<RuledTile>();

		[Space]
		[HideArrayElementLabel]
		public List<RuledTile> tiles_Closed = new List<RuledTile>();

		public RuledTile GetRandomTile(TileRuleType rule)
		{
			try
			{
				switch (rule)
				{
					case (TileRuleType)0:
						return tiles_Open[UnityEngine.Random.Range(0, tiles_Open.Count)];
					case (TileRuleType)1:
						return tiles_I[UnityEngine.Random.Range(0, tiles_I.Count)];
					case (TileRuleType)2:
						return tiles_L[UnityEngine.Random.Range(0, tiles_L.Count)];
					case (TileRuleType)3:
						return tiles_II[UnityEngine.Random.Range(0, tiles_II.Count)];
					case (TileRuleType)4:
						return tiles_U[UnityEngine.Random.Range(0, tiles_U.Count)];
					case (TileRuleType)5:
						return tiles_Closed[UnityEngine.Random.Range(0, tiles_Closed.Count)];
				}
			}
			catch
			{
				Log.Error(LogChannel.LevelGenerator, "No tiles found for rule type: " + rule.ToString());
			}
			return null;
		}
	}
}
