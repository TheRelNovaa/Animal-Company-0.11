using System.Linq;
using Less3.ForceGraph;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class GenerationNodeHandle
	{
		public Generator generator;

		public GenGraph graph;

		public IGenerationNode node;

		public int depth;

		public GenBranch sourceBranch;

		public List<GenBranch> remainingBranches = new List<GenBranch>();

		public Socket sourceSocket;

		public Bounds sourceBounds;

		public GenerationNodeHandle(Generator generator, GenGraph graph, IGenerationNode node, int depth, GenBranch sourceBranch, Socket sourceSocket)
		{
			this.generator = generator;
			this.graph = graph;
			this.node = node;
			this.depth = depth;
			this.sourceBranch = sourceBranch;
			this.sourceSocket = sourceSocket;
			foreach (GenBranch branch in graph.GetNodeConnectionsOfType<GenBranch>(node as ForceNode))
			{
				if (branch == sourceBranch)
				{
					continue;
				}
				if (branch.GetOtherNode(node as ForceNode) is GenEntry)
				{
					continue;
				}
				remainingBranches.Add(branch);
			}
		}

		public bool TryGenerate()
		{
			if (depth >= 50)
			{
				Log.Error(LogChannel.LevelGenerator, "MAX DEPTH REACHED. Your graph has a inifinite loop somewhere. Or the graph is just way too big lol.");
				return false;
			}
			NodeGenerationResponse response = node.Generate(sourceSocket, generator);
			if (!response.success)
			{
				if (response.result.parentObject != null)
				{
					Object.DestroyImmediate(response.result.parentObject);
				}
				return false;
			}
			if (response.outerSockets.Count < remainingBranches.Count)
			{
				if (response.result.parentObject != null)
				{
					Object.DestroyImmediate(response.result.parentObject);
				}
				Log.Error(LogChannel.LevelGenerator, "FAILED TO CREATE ENOUGH OUTER SOCKETS");
				return false;
			}
			generator.bounds.AddRange(response.bounds);
			generator.generationResult.nodeResults.Add(node, response.result);
			ForceNode fromNode = sourceBranch.GetOtherNode((ForceNode)node);
			if (sourceBranch.allowMobRoam && fromNode is Archetype fromArchetype)
			{
				List<NodeGenerationResult> zoneResults = generator.generationResult.nodeResultsByZone.First(rList => rList.Any(r => r.archetype == fromArchetype));
				if (zoneResults == null)
				{
					generator.generationResult.nodeResultsByZone.Add(new List<NodeGenerationResult> { response.result });
				}
				else
				{
					zoneResults.Add(response.result);
				}
			}
			else
			{
				generator.generationResult.nodeResultsByZone.Add(new List<NodeGenerationResult> { response.result });
			}
			while (remainingBranches.Count > 0)
			{
				GenBranch branch = remainingBranches.FirstOrDefault(b => !string.IsNullOrEmpty(b.branchTag));
				if (branch == null)
				{
					branch = remainingBranches[0];
				}
				remainingBranches.Remove(branch);
				IGenerationNode nextNode = (branch.to == node as ForceNode ? branch.from : branch.to) as IGenerationNode;
				Socket socket;
				if (!string.IsNullOrEmpty(branch.branchTag))
				{
					socket = response.outerSockets.First(s => s.socketTag == branch.branchTag);
					if (socket == null)
					{
						socket = response.outerSockets[UnityEngine.Random.Range(0, response.outerSockets.Count)];
						Log.Warning(LogChannel.LevelGenerator, "Failed to find socket with tag " + branch.branchTag + ". Using random socket instead. This probably means a gen graph is misconfigured, but isnt breaking.");
					}
				}
				else
				{
					List<Socket> untaggedSockets = response.outerSockets.Where(s => string.IsNullOrEmpty(s.socketTag)).ToList();
					if (untaggedSockets.Count > 0)
					{
						socket = untaggedSockets[UnityEngine.Random.Range(0, untaggedSockets.Count)];
					}
					else
					{
						socket = response.outerSockets[UnityEngine.Random.Range(0, response.outerSockets.Count)];
					}
				}
				response.outerSockets.Remove(socket);
				GenerationNodeHandle nextHandle = new GenerationNodeHandle(generator, graph, nextNode, depth + 1, branch, socket);
				if (!nextHandle.TryGenerate())
				{
					generator.nodeFailures++;
					if (generator.nodeFailures >= generator.maxNodeFailures)
					{
						return !generator.graph.strictMode;
					}
					remainingBranches.Add(branch);
					response.outerSockets.Add(socket);
				}
			}
			return true;
		}
	}
}
