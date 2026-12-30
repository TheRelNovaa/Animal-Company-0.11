using Less3.ForceGraph;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class GenEntry : ForceNode, IForceNodeStyle, IForceNodeTitle, IForceNodeIcon
	{
		[Tooltip("If a graph has multiple entry nodes one will be chosen at random to start the generation based off weight. If an entry node has multiple branches only one will be chosen at random.")]
		public float weight;

		public Color NodeBackgroundColor => new Color(0f, 1f, 0.639f, 1f);

		public Color NodeLabelColor => Color.black;

		public string NodeTitle => "Entry";

		public string NodeIcon => ForceNodeIcons.Enter;
	}
}
