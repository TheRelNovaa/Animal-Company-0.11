using Fusion;
using System.Linq;
using Less3.ForceGraph;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class Generator
	{
		public Generator parentGenerator;

		public GenGraph graph;

		public int nodeFailures;

		public int maxNodeFailures;

		public GraphGenerationResult generationResult;

		public List<Bounds> bounds = new List<Bounds>();

		public Transform mobsParent;

		public Transform itemsParent;

		public Transform netObjectsParent;

		public Generator activeGenerator => parentGenerator ?? this;

		public Socket origin { get; private set; }

		public Generator(GenGraph graph)
		{
			this.graph = graph;
			maxNodeFailures = graph.maxNodeFailures;
		}

		public Bounds GetTotalBounds()
		{
			Bounds totalBounds = new Bounds(Vector3.zero, Vector3.zero);
			foreach (Bounds bound in bounds)
			{
				totalBounds.Encapsulate(bound);
			}
			return totalBounds;
		}

		public bool GenerateAsSubNode(Socket origin, Generator mainGenerator)
		{
			if (graph == null)
			{
				return false;
			}
			parentGenerator = mainGenerator;
			this.origin = origin;
			generationResult = new GraphGenerationResult();
			nodeFailures = 0;
			bounds = mainGenerator.bounds;
			return GenerateTiles();
		}

		public bool Generate(Socket origin, List<Bounds> bounds, int seed, int navZoneOffset, bool isMasterClientGen, bool deleteOnFailure = true)
		{
			this.origin = origin;
			generationResult = new GraphGenerationResult();
			this.bounds = bounds == null ? new List<Bounds>() : new List<Bounds>(bounds);
			nodeFailures = 0;
			if (graph == null)
			{
				return false;
			}
			Debug.LogWarning("seed: " + seed);
			UnityEngine.Random.InitState(seed);
			if (GenerateTiles())
			{
				PickSockets();
				CleanupHeirarchy();
				RenderTiles();
				FindObjects();
				SetAllLayers();
				MoveNetObjects();
				CreateNavZones(navZoneOffset);
				if (!isMasterClientGen)
				{
					UnityEngine.Object.Destroy(netObjectsParent);
				}
				else
				{
					PickItems();
					PickMobs();
				}
				return true;
			}
			DeleteOnFailure();
			return false;
		}

		private void DeleteOnFailure()
		{
			foreach (NodeGenerationResult result in generationResult.nodeResults.Values)
			{
				UnityEngine.Object.DestroyImmediate(result.parentObject);
			}
		}

		private bool GenerateTiles()
		{
			List<GenEntry> entries = graph.GetNodesOfType<GenEntry>();
			if (entries.Count == 0)
			{
				return false;
			}
			GenEntry entry = entries[UnityEngine.Random.Range(0, entries.Count)];
			List<GenBranch> branches = graph.GetNodeConnectionsOfType<GenBranch>(entry);
			GenBranch branch = branches[UnityEngine.Random.Range(0, branches.Count)];
			ForceNode node = branch.GetOtherNode(entry);
			origin.lastEvaluatedBounds = new Bounds(Vector3.zero, Vector3.zero);
			nodeFailures = 0;
			while (nodeFailures < maxNodeFailures)
			{
				GenerationNodeHandle handle = new GenerationNodeHandle(activeGenerator, graph, node as IGenerationNode, 0, branch, origin);
				if (handle.TryGenerate())
				{
					return true;
				}
				nodeFailures++;
			}
			return false;
		}

		private bool PickSockets()
		{
			Socket[] sockets = origin.GetComponentsInChildren<Socket>(true);
			HashSet<Socket> connectedSockets = new HashSet<Socket>();
			for (int i = 0; i < sockets.Length; i++)
			{
				for (int j = i + 1; j < sockets.Length; j++)
				{
					if (sockets[i] == sockets[j] || sockets[i].socketType != sockets[j].socketType)
					{
						continue;
					}
					if (Vector3.Distance(sockets[i].transform.position, sockets[j].transform.position) < 0.001f)
					{
						connectedSockets.Add(sockets[i]);
						connectedSockets.Add(sockets[j]);
					}
				}
			}
			foreach (Socket socket in sockets)
			{
				socket.SetOpen(connectedSockets.Contains(socket));
			}
			return true;
		}

		private bool RenderTiles()
		{
			foreach (NodeGenerationResult result in generationResult.nodeResults.Values)
			{
				foreach (Tile tile in result.tiles)
				{
					tile.RenderTile(result.archetype);
				}
			}
			return true;
		}

		private void FindObjects()
		{
			foreach (NodeGenerationResult result in generationResult.nodeResults.Values)
			{
				result.itemPoints = result.parentObject.GetComponentsInChildren<ItemPoint>().ToList();
				foreach (ItemPoint itemPoint in result.itemPoints)
				{
					itemPoint.used = false;
				}
				result.navPoints = result.parentObject.GetComponentsInChildren<NavPoint>().ToList();
			}
		}

		private void MoveNetObjects()
		{
			List<NetworkObject> netObjects = new List<NetworkObject>();
			foreach (NodeGenerationResult result in generationResult.nodeResults.Values)
			{
				netObjects.AddRange(result.parentObject.GetComponentsInChildren<NetworkObject>());
			}
			foreach (NetworkObject netObject in netObjects)
			{
				netObject.transform.SetParent(netObjectsParent, true);
			}
		}

		private void SetAllLayers()
		{
			foreach (NodeGenerationResult result in generationResult.nodeResults.Values)
			{
				foreach (NavPoint navPoint in result.navPoints)
				{
					navPoint.gameObject.layer = 15;
					SphereCollider sphereCollider = navPoint.gameObject.GetComponent<SphereCollider>();
					sphereCollider.isTrigger = true;
					sphereCollider.radius = 0.1f;
				}
			}
			foreach (NodeGenerationResult result in generationResult.nodeResults.Values)
			{
				foreach (Transform child in result.parentObject.GetComponentsInChildren<Transform>(true))
				{
					if (child.gameObject.TryGetComponent(out EnvironmentVolumeComponent environmentVolume))
					{
						environmentVolume.gameObject.layer = 7;
					}
					else if (child.gameObject.TryGetComponent(out KillPlayerTrigger killPlayerTrigger))
					{
						if (child.gameObject.TryGetComponent(out Collider triggerCollider) && !triggerCollider.isTrigger)
						{
							triggerCollider.isTrigger = true;
						}
						killPlayerTrigger.gameObject.layer = 21;
					}
					else if (child.gameObject.TryGetComponent(out Collider collider) && !collider.isTrigger)
					{
						collider.gameObject.layer = 31;
					}
				}
			}
		}

		private void CreateNavZones(int navZoneOffset)
		{
			foreach (List<NodeGenerationResult> zoneResults in generationResult.nodeResultsByZone)
			{
				List<NavPoint> navPoints = new List<NavPoint>();
				foreach (NodeGenerationResult result in zoneResults)
				{
					navPoints.AddRange(result.navPoints);
				}
				NavZone navZone = new NavZone(navPoints.ToArray(), navZoneOffset);
				generationResult.navZones.Add(navZone);
				foreach (NodeGenerationResult result in zoneResults)
				{
					result.navZone = navZone;
				}
				navZoneOffset++;
			}
		}

		private bool PickItems()
		{
			foreach (LootNode lootNode in graph.GetNodesOfType<LootNode>())
			{
				int valueToSpawn = lootNode.value;
				if (valueToSpawn == 0)
				{
					continue;
				}
				List<(int, List<ItemPoint>)> pointsByConnection = new List<(int, List<ItemPoint>)>();
				foreach (LootPlacementConnection connection in graph.GetNodeConnectionsOfType<LootPlacementConnection>(lootNode))
				{
					IGenerationNode node = connection.GetOtherNode(lootNode) as IGenerationNode;
					if (node == null || !generationResult.nodeResults.ContainsKey(node))
					{
						continue;
					}
					List<ItemPoint> itemPoints = generationResult.nodeResults[node].itemPoints;
					if (itemPoints.Count == 0)
					{
						continue;
					}
					itemPoints = itemPoints.Where(p => !p.used).ToList();
					if (itemPoints.Count > 0)
					{
						pointsByConnection.Add((connection.weight, itemPoints));
					}
				}
				int totalConnectionWeight = pointsByConnection.Sum(p => p.Item1);
				List<WeightedItem> weightedItems = new List<WeightedItem>();
				float totalItemWeight = 0f;
				foreach (ItemSet itemSet in lootNode.itemSets)
				{
					foreach (WeightedItem weightedItem in itemSet.items)
					{
						weightedItems.Add(weightedItem);
						totalItemWeight += weightedItem.weight;
					}
				}
				List<WeightedConnectionItemPoints> pointsWeightedByConnection = new List<WeightedConnectionItemPoints>();
				Vector3 centerPosition = Vector3.zero;
				int pointCount = 0;
				foreach ((int connectionWeight, List<ItemPoint> connectionPoints) in pointsByConnection)
				{
					WeightedConnectionItemPoints weightedPoints = new WeightedConnectionItemPoints();
					weightedPoints.connectionWeight = connectionWeight;
					weightedPoints.itemPoints = connectionPoints;
					foreach (ItemPoint itemPoint in connectionPoints)
					{
						centerPosition += itemPoint.GetCenterPosition();
						pointCount++;
					}
					pointsWeightedByConnection.Add(weightedPoints);
				}
				GameObject groupObject = new GameObject(string.Format("LootSpawnGroup_{0}_{1}", lootNode.name, lootNode.value));
				groupObject.transform.parent = itemsParent;
				if (pointCount > 0)
				{
					groupObject.transform.position = centerPosition / pointCount;
				}
				LootSpawnGroup spawnGroup = groupObject.AddComponent<LootSpawnGroup>();
				spawnGroup.pointsWeightedByConnection = pointsWeightedByConnection;
				spawnGroup.totalConnectionWeight = totalConnectionWeight;
				spawnGroup.weightedItems = weightedItems;
				spawnGroup.valueToSpawn = valueToSpawn;
				spawnGroup.totalItemWeight = totalItemWeight;
			}
			return true;
		}

		private bool PickMobs()
		{
			foreach (MobNode mobNode in graph.GetNodesOfType<MobNode>())
			{
				int spawnCount = mobNode.spawnCount;
				if (spawnCount == 0)
				{
					continue;
				}
				List<MobPlacementConnection> connections = graph.GetNodeConnectionsOfType<MobPlacementConnection>(mobNode);
				for (int i = 0; i < spawnCount; i++)
				{
					GameObject mobPrefab = mobNode.mob;
					if (mobPrefab == null)
					{
						continue;
					}
					Shuffle(connections);
					foreach (MobPlacementConnection connection in connections)
					{
						IGenerationNode node = connection.GetOtherNode(mobNode) as IGenerationNode;
						if (node == null || !generationResult.nodeResults.ContainsKey(node))
						{
							continue;
						}
						NodeGenerationResult result = generationResult.nodeResults[node];
						if (result.navPoints.Count == 0)
						{
							continue;
						}
						NavPoint navPoint = result.navZone.GetRandomSpawnablePoint();
						GameObject mob = UnityEngine.Object.Instantiate(mobPrefab);
						mob.transform.position = navPoint.GetSpawnPosition();
						mob.transform.parent = mobsParent;
						if (mob.TryGetComponent(out IGenMobSpawnable spawnable))
						{
							spawnable.GenGraphSetup(result.navZone.zoneID);
						}
						break;
					}
				}
			}
			return true;
		}

		private void Shuffle(IList list)
		{
			System.Random random = new System.Random();
			int n = list.Count;
			while (n > 1)
			{
				int k = random.Next(n);
				n--;
				object value = list[k];
				list[k] = list[n];
				list[n] = value;
			}
		}

		private void CleanupHeirarchy()
		{
			foreach (NodeGenerationResult result in generationResult.nodeResults.Values)
			{
				result.parentObject.transform.parent = origin.transform;
				foreach (Tile tile in result.tiles)
				{
					tile.transform.parent = result.parentObject.transform;
				}
			}
			mobsParent = CreateParent("MOBS");
			itemsParent = CreateParent("ITEMS");
			netObjectsParent = CreateParent("NETOBJECTS");
		}

				private Transform CreateParent(string name)
				{
					GameObject parent = new GameObject();
					parent.name = name;
					parent.transform.parent = origin.transform;
					parent.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
					parent.transform.SetSiblingIndex(0);
					return parent.transform;
				}
	}
}
