using Less3.ForceGraph;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class MobNode : ForceNode, IForceNodeStyle, IForceNodeIcon, IForceNodeTitle
	{
		public string label;

		public GameObject mob;

		public int spawnCount;

		public Color NodeBackgroundColor => ColorUtility.TryParseHtmlString("#FD6238", out Color color) ? color : Color.red;

		public Color NodeLabelColor => Color.black;

		public string NodeIcon => ForceNodeIcons.Skull;

		public string NodeTitle => GetTitle();

		private string GetTitle()
		{
			if (spawnCount == 1)
			{
				return string.IsNullOrEmpty(label) ? "Mob" : label;
			}
			return string.IsNullOrEmpty(label) ? string.Format("Mobs ({0})", spawnCount) : string.Format("{0} ({1})", label, spawnCount);
		}
	}
}
