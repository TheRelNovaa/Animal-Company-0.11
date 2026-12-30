using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	[CreateAssetMenu(fileName = "RoomTileset", menuName = "GameGen/Tile Set", order = 1)]
	public class Tileset : ScriptableObject
	{
		public List<WeightedRoomTile> tiles = new List<WeightedRoomTile> { new WeightedRoomTile { weight = 1f, depthCurve = AnimationCurve.Constant(0f, 1f, 1f) } };
	}
}
