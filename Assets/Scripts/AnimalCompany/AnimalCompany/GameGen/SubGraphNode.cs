using System.Collections.Generic;
using Less3.ForceGraph;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class SubGraphNode : Archetype, IGenerationNode, IForceNodeStyle, IForceNodeIcon, IForceNodeTitle
	{
		public GenGraph subGraph;

		public Color NodeBackgroundColor => ColorUtility.TryParseHtmlString("#74D0FD", out Color color) ? color : Color.white;

		public Color NodeLabelColor => Color.black;

		public string NodeIcon => "SubGraphNodeIcon";

		public string NodeTitle => subGraph != null ? subGraph.name : "SubGraph (null)";

		public NodeGenerationResponse Generate(Socket source, Generator generator)
		{
			NodeGenerationResult result = new NodeGenerationResult
			{
				archetype = this
			};
			if (!new Generator(subGraph).GenerateAsSubNode(source, generator))
			{
				return default(NodeGenerationResponse);
			}
			NodeGenerationResponse response = new NodeGenerationResponse
			{
				success = true,
				bounds = new List<Bounds>(),
				outerSockets = new List<Socket>()
			};
			result.parentObject = new GameObject("[" + subGraph.name + "] SubGraph");
			response.result = result;
			return response;
		}
	}
}
