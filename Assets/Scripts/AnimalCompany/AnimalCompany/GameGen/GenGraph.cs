using System;
using System.Collections.Generic;
using Less3.ForceGraph;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	[CreateAssetMenu(fileName = "GenGraph", menuName = "GameGen/Gen Graph")]
	public class GenGraph : ForceGraph
	{
		[Space]
		[Tooltip("If true, any generation failure will throw away the generation and start over.")]
		[Header("Generation")]
		public bool strictMode = true;

		[Tooltip("The total number of times nodes can fail before the generation is considered a failure. Cumulative. Each node type has its own internal failure metrics for per tile failures.")]
		public int maxNodeFailures = 10;

		[HideInInspector]
		public GenGraphTestResponse testResponse;

		public List<ForceConnection> GetNodeConnections(ForceNode node)
		{
			List<ForceConnection> result = new List<ForceConnection>();
			foreach (ForceConnection connection in connections)
			{
				if (connection.from == node || connection.to == node)
				{
					result.Add(connection);
				}
			}
			return result;
		}

		public List<T> GetConnectionsOfType<T>() where T : ForceConnection
		{
			List<T> result = new List<T>();
			foreach (ForceConnection connection in connections)
			{
				if (connection is T)
				{
					result.Add(connection as T);
				}
			}
			return result;
		}

		public List<T> GetNodeConnectionsOfType<T>(ForceNode node) where T : ForceConnection
		{
			List<T> result = new List<T>();
			foreach (ForceConnection connection in GetNodeConnections(node))
			{
				if (connection is T)
				{
					result.Add(connection as T);
				}
			}
			return result;
		}

		public List<T> GetNodesOfType<T>() where T : ForceNode
		{
			List<T> result = new List<T>();
			foreach (ForceNode node in nodes)
			{
				if (node is T)
				{
					result.Add(node as T);
				}
			}
			return result;
		}

		public override List<(string, Type)> GraphNodeTypes()
		{
			return new List<(string, Type)>
			{
				("Entry", typeof(GenEntry)),
				("Room Blob", typeof(BlobRoomsArchetype)),
				("Single Room", typeof(SingleRoomArchetype)),
				("Mob", typeof(MobNode)),
				("Loot", typeof(LootNode)),
				("Sub Graph", typeof(SubGraphNode))
			};
		}

		public override Dictionary<Type, List<(string, Type)>> GraphConnectionTypes()
		{
			return new Dictionary<Type, List<(string, Type)>>
			{
				{
					typeof(GenEntry),
					new List<(string, Type)>
					{
						("Gen Branch", typeof(GenBranch))
					}
				},
				{
					typeof(BlobRoomsArchetype),
					new List<(string, Type)>
					{
						("Gen Branch", typeof(GenBranch)),
						("Mob Placement", typeof(MobPlacementConnection)),
						("Loot Placement", typeof(LootPlacementConnection))
					}
				},
				{
					typeof(SingleRoomArchetype),
					new List<(string, Type)>
					{
						("Gen Branch", typeof(GenBranch)),
						("Mob Placement", typeof(MobPlacementConnection)),
						("Loot Placement", typeof(LootPlacementConnection))
					}
				},
				{
					typeof(MobNode),
					new List<(string, Type)>
					{
						("Mob Placement", typeof(MobPlacementConnection))
					}
				},
				{
					typeof(LootNode),
					new List<(string, Type)>
					{
						("Loot Placement", typeof(LootPlacementConnection))
					}
				},
				{
					typeof(SubGraphNode),
					new List<(string, Type)>
					{
						("Gen Branch", typeof(GenBranch))
					}
				}
			};
		}

		public override bool ValidateConnectionRequest(ForceNode from, ForceNode to, Type connectionType)
		{
			if (!base.ValidateConnectionRequest(from, to, connectionType))
			{
				return false;
			}
			if (connectionType == typeof(GenBranch))
			{
				return (from is GenEntry || from is Archetype || from is SubGraphNode) && (to is GenEntry || to is Archetype || to is SubGraphNode);
			}
			if (connectionType == typeof(MobPlacementConnection))
			{
				return (to is MobNode && from is Archetype) || (from is MobNode && to is Archetype);
			}
			if (connectionType == typeof(LootPlacementConnection))
			{
				return (to is LootNode && from is Archetype) || (from is LootNode && to is Archetype);
			}
			Debug.LogWarning("Unhandled connection type: " + connectionType + " Unable to validate.");
			return false;
		}
	}
}
