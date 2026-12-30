using System.Collections.Generic;

namespace AnimalCompany.GameGen
{
	public class GraphGenerationResult
	{
		public Dictionary<IGenerationNode, NodeGenerationResult> nodeResults = new Dictionary<IGenerationNode, NodeGenerationResult>();

		public List<List<NodeGenerationResult>> nodeResultsByZone = new List<List<NodeGenerationResult>>();

		public List<NavZone> navZones = new List<NavZone>();
	}
}
