using System;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	[Serializable]
	public struct WeightedRoomTile
	{
		public Tile tile;

		public float weight;

		[Tooltip("During generation the weight of a tile is multiplied by the Y value of the curve per the current DEPTH of generation. Depth is a 01 float based on the current node depth compared to the max node depth. It is NOT based on the max graph depth. Clamped to a max value of 1.")]
		public AnimationCurve depthCurve;
	}
}
