using Less3.ForceGraph;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class LootPlacementConnection : ForceConnection, IForceConnectionStyle
	{
		[Tooltip("When placing items, a node evaultes all its connection for every item and places into a node randomly based on the connection weights.")]
		public int weight;

		public Color ConnectionColor => ColorUtility.TryParseHtmlString("#FFDB5C", out Color color) ? color : Color.red;

		public bool Dashed => false;

		public ForceNode GetOtherNode(ForceNode node)
		{
			if (from == node)
			{
				return to;
			}
			return to == node ? from : null;
		}
	}
}
