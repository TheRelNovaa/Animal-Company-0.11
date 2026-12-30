using Less3.ForceGraph;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class GenBranch : ForceConnection, IForceConnectionStyle
	{
		[Tooltip("If true mobs can roam across connections.")]
		public bool allowMobRoam = true;

		public string branchTag = "";

		public Color ConnectionColor => GetConnectionColor();

		public bool Dashed => !allowMobRoam;

		public ForceNode GetOtherNode(ForceNode node)
		{
			if (from == node)
			{
				return to;
			}
			return to == node ? from : null;
		}

		private Color GetConnectionColor()
		{
			return from is GenEntry || to is GenEntry ? new Color(0f, 1f, 0.639f, 1f) : Color.white;
		}
	}
}
