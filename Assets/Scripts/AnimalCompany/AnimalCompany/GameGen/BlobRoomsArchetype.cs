using System.Collections.Generic;
using Less3.ForceGraph;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class BlobRoomsArchetype : Archetype, IGenerationNode, IForceNodeIcon, IForceNodeTitle
	{
		private const int MAX_FAILURES = 50;

		private const int MAX_FAILURES_IN_A_ROW = 6;

		public string label;

		[Space]
		public List<Tileset> tilesets;

		[Header("Generation")]
		[Space]
		public int roomCount;

		[Tooltip("If true the generator will place more tiles close together, creating less long corridors. This REDUCES fail rate by being less strict with bounds checks.")]
		public bool moreBlobby;

		private List<WeightedRoomTile> _weightedTiles;

		public string NodeTitle => string.IsNullOrEmpty(label) ? "Room Blob" : label;

		public string NodeIcon => ForceNodeIcons.Cube;

		public NodeGenerationResponse Generate(Socket source, Generator generator)
		{
			NodeGenerationResult result = new NodeGenerationResult
			{
				archetype = this
			};
			_weightedTiles = new List<WeightedRoomTile>();
			foreach (Tileset tileset in tilesets)
			{
				foreach (WeightedRoomTile weightedTile in tileset.tiles)
				{
					_weightedTiles.Add(weightedTile);
				}
			}
			int roomsToPlace = roomCount;
			List<Socket> openSockets = new List<Socket> { source };
			List<Bounds> localBounds = new List<Bounds>();
			Transform parent = new GameObject("[" + NodeTitle + "] Blob").transform;
			parent.transform.parent = source.transform;
			parent.transform.localPosition = Vector3.zero;
			parent.transform.localRotation = Quaternion.identity;
			result.parentObject = parent.gameObject;
			Tile firstTile = null;
			int failures = 0;
			for (int i = 0; i < roomsToPlace; i++)
			{
				int failuresInARow = 0;
				while (true)
				{
					if (openSockets.Count == 0)
					{
						return new NodeGenerationResponse
						{
							success = false,
							result = result
						};
					}
					Socket socket = openSockets[UnityEngine.Random.Range(0, openSockets.Count)];
					Tile tile = Instantiate(PickTile(), socket.transform.position, socket.transform.rotation, socket.transform);
					Socket entrance = tile.GetRandomSocket(true);
					tile.transform.rotation = Quaternion.Inverse(Quaternion.LookRotation(-entrance.transform.forward)) * Quaternion.LookRotation(tile.transform.forward) * tile.transform.rotation;
					Vector3 entranceOffset = tile.transform.position - entrance.transform.position;
					Vector3 socketOffset = socket.transform.position - tile.transform.position;
					tile.transform.position += entranceOffset + socketOffset;
					Bounds tileBounds = tile.GetWorldBounds();
					if (!ValidateBounds(tileBounds, localBounds, generator.bounds, socket.lastEvaluatedBounds))
					{
						if (failuresInARow + 1 >= MAX_FAILURES_IN_A_ROW || failures + failuresInARow + 1 >= MAX_FAILURES)
						{
							if (generator.graph.strictMode)
							{
								if (tile != firstTile)
								{
									DestroyImmediate(tile.gameObject);
								}
								if (firstTile != null)
								{
									DestroyImmediate(firstTile.gameObject);
								}
							}
							if (!generator.graph.strictMode)
							{
								generator.bounds.AddRange(localBounds);
							}
							return new NodeGenerationResponse
							{
								success = false,
								result = result
							};
						}
						DestroyImmediate(tile.gameObject);
						failuresInARow++;
						continue;
					}
					entrance.name = "Entered from";
					result.tiles.Add(tile);
					if (firstTile == null)
					{
						firstTile = tile;
					}
					localBounds.Add(tileBounds);
					openSockets.Remove(socket);
					failures += failuresInARow;
					foreach (Socket tileSocket in tile.sockets)
					{
						tileSocket.lastEvaluatedBounds = tileBounds;
						if (tileSocket != entrance)
						{
							openSockets.Add(tileSocket);
						}
					}
					break;
				}
			}
			return new NodeGenerationResponse
			{
				success = true,
				outerSockets = GameGenUtil.GetOuterSockets(openSockets),
				bounds = localBounds,
				result = result
			};
		}

		private bool ValidateBounds(Bounds newB, List<Bounds> localBounds, List<Bounds> globalBounds, Bounds ignore)
		{
			foreach (Bounds bounds in localBounds)
			{
				if (bounds != ignore && CustomBoundsCheck(bounds, newB))
				{
					return false;
				}
			}
			foreach (Bounds bounds in globalBounds)
			{
				if (bounds != ignore && CustomBoundsCheck(bounds, newB))
				{
					return false;
				}
			}
			return true;
		}

		private Tile PickTile()
		{
			float totalWeight = 0f;
			foreach (WeightedRoomTile weightedTile in _weightedTiles)
			{
				totalWeight += weightedTile.weight;
			}
			float value = UnityEngine.Random.Range(0f, totalWeight);
			foreach (WeightedRoomTile weightedTile in _weightedTiles)
			{
				if (value < weightedTile.weight)
				{
					return weightedTile.tile;
				}
				value -= weightedTile.weight;
			}
			Debug.LogWarning("Failed to pick a tile correctly with weights. Either IDK how to code or weights are all 0 or something... Returning first tile or null.");
			return _weightedTiles.Count > 0 ? _weightedTiles[0].tile : null;
		}

		private bool CustomBoundsCheck(Bounds a, Bounds b, float error = 0.01f)
		{
			if (!moreBlobby)
			{
				return a.Intersects(b);
			}
			return a.min.x + error <= b.max.x && a.max.x - error >= b.min.x
				&& a.min.y + error <= b.max.y && a.max.y - error >= b.min.y
				&& a.min.z + error <= b.max.z && a.max.z - error >= b.min.z;
		}
	}
}
