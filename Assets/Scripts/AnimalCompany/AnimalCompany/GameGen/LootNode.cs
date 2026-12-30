using System.Collections.Generic;
using Less3.ForceGraph;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class LootNode : ForceNode, IForceNodeStyle, IForceNodeIcon, IForceNodeTitle
	{
		public int value;

		public List<ItemSet> itemSets = new List<ItemSet>();

		public Color NodeBackgroundColor => ColorUtility.TryParseHtmlString("#FFDB5C", out Color color) ? color : Color.red;

		public Color NodeLabelColor => Color.black;

		public string NodeIcon => ForceNodeIcons.Sparkle;

		public string NodeTitle => string.Format("${0}", value);
	}
}
