using Unity.AI.Navigation;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class GeneratorComponent : MonoBehaviour
	{
		[Tooltip("What id do zones generated from this component start at? It's important that there are not 2 of the same zone id's")]
		public int navZoneOffset;

		[SerializeField]
		public List<NavZone> navZoneOutput;

		public GenGraph graph;

		public Socket socket;

		public List<Bounds> bounds;

		public Transform itemOutput;

		public Transform mobOutput;

		private const int MAX_ATTEMPTS = 64;

		private void OnEnable()
		{
			GlobalNavZones.RegisterZones(navZoneOutput);
		}

		private void OnDisable()
		{
			GlobalNavZones.DeregisterZones(navZoneOutput);
		}

		[ContextMenu("Generate")]
		public void Generate()
		{
			TryGenerate();
		}

		public bool TryGenerate()
		{
			if (graph == null || socket == null)
			{
				Log.Error(LogChannel.LevelGenerator, "Graph or socket is null");
				return false;
			}
			for (int i = transform.childCount - 1; i >= 0; i--)
			{
				DestroyImmediate(transform.GetChild(i).gameObject);
			}
			Generator generator = new Generator(graph);
			for (int attempt = 0; attempt < MAX_ATTEMPTS; attempt++)
			{
				if (generator.Generate(socket, bounds, UnityEngine.Random.Range(0, 100000), navZoneOffset, true))
				{
					Log.Debug(LogChannel.LevelGenerator, graph.name + " Generated in " + attempt.ToString() + " iterations");
					navZoneOutput = generator.generationResult.navZones;
					if (itemOutput != null)
					{
						generator.itemsParent.parent = itemOutput;
					}
					if (mobOutput != null)
					{
						generator.mobsParent.parent = mobOutput;
					}
					foreach (NavMeshSurface surface in GetComponents<NavMeshSurface>())
					{
						surface.BuildNavMesh();
					}
					return true;
				}
				for (int i = transform.childCount - 1; i >= 0; i--)
				{
					DestroyImmediate(transform.GetChild(i).gameObject);
				}
			}
			Log.Error(LogChannel.LevelGenerator, string.Format("{0} Failed to generate after {1} attempts...", graph.name, MAX_ATTEMPTS));
			for (int i = transform.childCount - 1; i >= 0; i--)
			{
				DestroyImmediate(transform.GetChild(i).gameObject);
			}
			return false;
		}

		private void OnDrawGizmosSelected()
		{
			if (bounds == null)
			{
				return;
			}
			Gizmos.color = Color.red;
			foreach (Bounds bound in bounds)
			{
				Gizmos.DrawWireCube(bound.center, bound.size);
			}
		}
	}
}
