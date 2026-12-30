using System.Collections.Generic;
using Less3.ForceGraph;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class SingleRoomArchetype : Archetype, IGenerationNode, IForceNodeIcon, IForceNodeTitle
	{
		public string label;

		[Space]
		public Tile tile;

		public string NodeTitle => string.IsNullOrEmpty(label) ? "Single Room" : label;

		public string NodeIcon => Less3.ForceGraph.ForceNodeIcons.Tile;

		public NodeGenerationResponse Generate(Socket source, Generator generator)
		{
			NodeGenerationResult result = new NodeGenerationResult();
			result.archetype = this;
			Transform parent = new GameObject("[" + NodeTitle + "] Room").transform;
			parent.transform.parent = source.transform;
			parent.transform.localPosition = Vector3.zero;
			parent.transform.localRotation = Quaternion.identity;
			result.parentObject = parent.gameObject;
			Tile newTile = Instantiate(tile, source.transform.position, source.transform.rotation, source.transform);
			Socket entrance = newTile.GetRandomSocket(true);
			newTile.transform.rotation = Quaternion.Inverse(Quaternion.LookRotation(-entrance.transform.forward)) * Quaternion.LookRotation(newTile.transform.forward) * newTile.transform.rotation;
			Vector3 entranceOffset = newTile.transform.position - entrance.transform.position;
			Vector3 sourceOffset = source.transform.position - newTile.transform.position;
			newTile.transform.position += entranceOffset + sourceOffset;
			Bounds tileBounds = newTile.GetWorldBounds();
			bool isValid = ValidateBounds(tileBounds, new List<Bounds>(), generator.bounds, source.lastEvaluatedBounds);
			List<Socket> outerSockets = new List<Socket>();
			if (!isValid)
			{
				DestroyImmediate(newTile.gameObject);
			}
			else
			{
				result.tiles.Add(newTile);
				foreach (Socket socket in newTile.sockets)
				{
					socket.lastEvaluatedBounds = tileBounds;
					if (socket != entrance)
					{
						outerSockets.Add(socket);
					}
				}
			}
			return new NodeGenerationResponse
			{
				success = isValid,
				outerSockets = outerSockets,
				bounds = new List<Bounds> { tileBounds },
				result = result
			};
		}

		private bool ValidateBounds(Bounds newB, List<Bounds> localBounds, List<Bounds> globalBounds, Bounds? ignore)
		{
			foreach (Bounds bounds in localBounds)
			{
				if ((!ignore.HasValue || bounds.center != ignore.Value.center || bounds.extents != ignore.Value.extents) && CustomBoundsCheck(bounds, newB))
				{
					return false;
				}
			}
			foreach (Bounds bounds in globalBounds)
			{
				if ((!ignore.HasValue || bounds.center != ignore.Value.center || bounds.extents != ignore.Value.extents) && CustomBoundsCheck(bounds, newB))
				{
					return false;
				}
			}
			return true;
		}

		private bool CustomBoundsCheck(Bounds a, Bounds b, float error = 0.01f)
		{
			return a.min.x + error <= b.max.x && a.max.x - error >= b.min.x
				&& a.min.y + error <= b.max.y && a.max.y - error >= b.min.y
				&& a.min.z + error <= b.max.z && a.max.z - error >= b.min.z;
		}
	}
}
