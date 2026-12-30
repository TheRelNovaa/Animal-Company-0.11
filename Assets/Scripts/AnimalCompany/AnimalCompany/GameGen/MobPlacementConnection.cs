using Less3.ForceGraph;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class MobPlacementConnection : ForceConnection, IForceConnectionStyle
	{
		public Color ConnectionColor => ColorUtility.TryParseHtmlString("#FD6238", out Color color) ? color : Color.red;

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
