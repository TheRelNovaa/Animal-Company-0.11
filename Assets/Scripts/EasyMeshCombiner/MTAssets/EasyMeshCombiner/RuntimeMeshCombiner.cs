using System.Linq;
using UnityEngine.Rendering;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace MTAssets.EasyMeshCombiner
{
	[AddComponentMenu("MT Assets/Easy Mesh Combiner/Runtime Mesh Combiner")]
	public class RuntimeMeshCombiner : MonoBehaviour
	{
		private class GameObjectWithMesh
		{
			public GameObject gameObject;

			public MeshFilter meshFilter;

			public MeshRenderer meshRenderer;

			public GameObjectWithMesh(GameObject gameObject, MeshFilter meshFilter, MeshRenderer meshRenderer)
			{
				this.gameObject = gameObject;
				this.meshFilter = meshFilter;
				this.meshRenderer = meshRenderer;
			}
		}

		private class OriginalGameObjectWithMesh
		{
			public GameObject gameObject;

			public bool originalGoState;

			public MeshRenderer meshRenderer;

			public bool originalMrState;

			public OriginalGameObjectWithMesh(GameObject gameObject, bool originalGoState, MeshRenderer meshRenderer, bool originalMrState)
			{
				this.gameObject = gameObject;
				this.originalGoState = originalGoState;
				this.meshRenderer = meshRenderer;
				this.originalMrState = originalMrState;
			}
		}

		private class SubMeshToCombine
		{
			public Transform transform;

			public MeshFilter meshFilter;

			public MeshRenderer meshRenderer;

			public int subMeshIndex;

			public SubMeshToCombine(Transform transform, MeshFilter meshFilter, MeshRenderer meshRenderer, int subMeshIndex)
			{
				this.transform = transform;
				this.meshFilter = meshFilter;
				this.meshRenderer = meshRenderer;
				this.subMeshIndex = subMeshIndex;
			}
		}

		public enum CombineOnStart
		{
			Disabled = 0,
			OnStart = 1,
			OnAwake = 2
		}

		public enum AfterMerge
		{
			DisableOriginalMeshes = 0,
			DeactiveOriginalGameObjects = 1,
			DoNothing = 2
		}

		private int MAX_VERTICES_FOR_16BITS_MESH = 50000;

		private Vector3 originalPosition = Vector3.zero;

		private Vector3 originalEulerAngles = Vector3.zero;

		private Vector3 originalScale = Vector3.zero;

		private List<OriginalGameObjectWithMesh> originalGameObjectsWithMeshToRestore = new List<OriginalGameObjectWithMesh>();

		private bool targetMeshesMerged;

		[HideInInspector]
		public AfterMerge afterMerge;

		[HideInInspector]
		public bool addMeshColliderAfter = true;

		[HideInInspector]
		public CombineOnStart combineMeshesAtStartUp;

		[HideInInspector]
		public bool combineInChildren;

		[HideInInspector]
		public bool combineInactives;

		[HideInInspector]
		public bool recalculateNormals = true;

		[HideInInspector]
		public bool recalculateTangents = true;

		[HideInInspector]
		public bool optimizeResultingMesh;

		[HideInInspector]
		public List<GameObject> targetMeshes = new List<GameObject>();

		[HideInInspector]
		public bool showDebugLogs = true;

		[HideInInspector]
		public bool garbageCollectorAfterUndo = true;

		public UnityEvent onDoneMerge;

		public UnityEvent onDoneUnmerge;

		private void Awake()
		{
			if (combineMeshesAtStartUp != CombineOnStart.OnAwake)
			{
				return;
			}
			if (showDebugLogs)
			{
				Debug.Log("The merge started in Runtime Combiner \"" + gameObject.name + "\".");
			}
			CombineMeshes();
		}

		private void Start()
		{
			if (combineMeshesAtStartUp != CombineOnStart.OnStart)
			{
				return;
			}
			if (showDebugLogs)
			{
				Debug.Log("The merge started in Runtime Combiner \"" + gameObject.name + "\".");
			}
			CombineMeshes();
		}

		private GameObjectWithMesh[] GetValidatedTargetGameObjects()
		{
			List<Transform> transforms = new List<Transform>();
			for (int i = 0; i < targetMeshes.Count; i++)
			{
				if (targetMeshes[i] == null)
				{
					continue;
				}
				if (combineInChildren)
				{
					foreach (Transform child in targetMeshes[i].GetComponentsInChildren<Transform>(true))
					{
						if (!transforms.Contains(child))
						{
							transforms.Add(child);
						}
					}
				}
				else
				{
					Transform target = targetMeshes[i].GetComponent<Transform>();
					if (!transforms.Contains(target))
					{
						transforms.Add(target);
					}
				}
			}
			List<GameObjectWithMesh> candidates = new List<GameObjectWithMesh>();
			for (int i = 0; i < transforms.Count; i++)
			{
				MeshFilter meshFilter = transforms[i].GetComponent<MeshFilter>();
				MeshRenderer meshRenderer = transforms[i].GetComponent<MeshRenderer>();
				if (meshFilter == null && meshRenderer == null)
				{
					continue;
				}
				if (combineInactives || (meshRenderer.enabled && transforms[i].gameObject.activeSelf && transforms[i].gameObject.activeInHierarchy))
				{
					candidates.Add(new GameObjectWithMesh(transforms[i].gameObject, meshFilter, meshRenderer));
				}
			}
			List<GameObjectWithMesh> valid = new List<GameObjectWithMesh>();
			for (int i = 0; i < candidates.Count; i++)
			{
				GameObjectWithMesh candidate = candidates[i];
				bool canBeMerged = true;
				if (candidate.meshFilter == null)
				{
					LogIgnored("GameObject \"" + candidate.gameObject.name + "\" does not have the Mesh Filter component, so it is not a valid mesh and will be ignored in the merge process.");
					canBeMerged = false;
				}
				if (candidate.meshRenderer == null)
				{
					LogIgnored("GameObject \"" + candidate.gameObject.name + "\" does not have the Mesh Renderer component, so it is not a valid mesh and will be ignored in the merge process.");
					canBeMerged = false;
				}
				if (candidate.meshFilter != null && candidate.meshFilter.sharedMesh == null)
				{
					LogIgnored("GameObject \"" + candidate.gameObject.name + "\" does not have a Mesh in Mesh Filter component, so it is not a valid mesh and will be ignored in the merge process.");
					canBeMerged = false;
				}
				if (candidate.meshFilter != null && candidate.meshRenderer != null && candidate.meshFilter.sharedMesh != null
					&& candidate.meshFilter.sharedMesh.subMeshCount != candidate.meshRenderer.sharedMaterials.Length)
				{
					LogIgnored("The Mesh Renderer component found in GameObject \"" + candidate.gameObject.name + "\" has more or less material needed. The mesh that is in this GameObject has "
						+ candidate.meshFilter.sharedMesh.subMeshCount + " submeshes, but has a number of " + candidate.meshRenderer.sharedMaterials.Length + " materials. This mesh will be ignored during the merge process.");
					canBeMerged = false;
				}
				if (candidate.meshRenderer != null)
				{
					for (int j = 0; j < candidate.meshRenderer.sharedMaterials.Length; j++)
					{
						if (candidate.meshRenderer.sharedMaterials[j] == null)
						{
							LogIgnored("Material " + j + " in Mesh Renderer present in component \"" + candidate.gameObject.name + "\" is null. For the merge process to work well, all materials must be completed. This GameObject will be ignored in the merge process.");
							canBeMerged = false;
						}
					}
				}
				if (candidate.gameObject.GetComponent<CombinedMeshesManager>() != null)
				{
					LogIgnored("GameObject \"" + candidate.gameObject.name + "\" is the result of a previous merge, so it will be ignored by this merge.");
					canBeMerged = false;
				}
				if (canBeMerged)
				{
					valid.Add(candidate);
				}
			}
			return valid.ToArray();

			void LogIgnored(string message)
			{
				if (showDebugLogs)
				{
					Debug.LogError(message);
				}
			}
		}

		public bool CombineMeshes()
		{
			if (targetMeshesMerged)
			{
				if (showDebugLogs)
				{
					Debug.Log("The Runtime Combiner \"" + gameObject.name + "\" meshes are already combined!");
				}
				return true;
			}
			if (gameObject.GetComponent<MeshFilter>() != null || gameObject.GetComponent<MeshRenderer>() != null)
			{
				if (showDebugLogs)
				{
					Debug.LogError("Unable to merge. Apparently the GameObject \"" + gameObject.name + "\" already contains the Mesh Filter and/or Mesh Renderer component. The Runtime Mesh Combiner needs a GameObject that does not contain these two components. Please remove them or place the Runtime Mesh Combiner in a new GameObject and try again.");
				}
				return false;
			}
			// merge at the origin, the transform is put back at the end
			originalPosition = gameObject.transform.position;
			originalEulerAngles = gameObject.transform.eulerAngles;
			originalScale = gameObject.transform.lossyScale;
			gameObject.transform.position = Vector3.zero;
			gameObject.transform.eulerAngles = Vector3.zero;
			gameObject.transform.localScale = Vector3.one;
			GameObjectWithMesh[] targets = GetValidatedTargetGameObjects();
			if (targets.Length == 0)
			{
				if (showDebugLogs)
				{
					Debug.LogError("No valid, meshed GameObjects were found in the target GameObjects list. Therefore the merge was interrupted.");
				}
				return false;
			}
			Dictionary<Material, List<SubMeshToCombine>> subMeshesByMaterial = new Dictionary<Material, List<SubMeshToCombine>>();
			foreach (GameObjectWithMesh target in targets)
			{
				for (int i = 0; i < target.meshFilter.sharedMesh.subMeshCount; i++)
				{
					Material material = target.meshRenderer.sharedMaterials[i];
					SubMeshToCombine subMesh = new SubMeshToCombine(target.gameObject.transform, target.meshFilter, target.meshRenderer, i);
					if (subMeshesByMaterial.ContainsKey(material))
					{
						subMeshesByMaterial[material].Add(subMesh);
					}
					else
					{
						subMeshesByMaterial.Add(material, new List<SubMeshToCombine> { subMesh });
					}
				}
			}
			MeshFilter mergedFilter = gameObject.AddComponent<MeshFilter>();
			MeshRenderer mergedRenderer = gameObject.AddComponent<MeshRenderer>();
			int totalVertices = 0;
			foreach (GameObjectWithMesh target in targets)
			{
				totalVertices += target.meshFilter.sharedMesh.vertexCount;
			}
			IndexFormat indexFormat = totalVertices > MAX_VERTICES_FOR_16BITS_MESH ? IndexFormat.UInt32 : IndexFormat.UInt16;
			// one mesh per material first, then all of them as the submeshes of the final mesh
			List<Mesh> meshesByMaterial = new List<Mesh>();
			foreach (KeyValuePair<Material, List<SubMeshToCombine>> pair in subMeshesByMaterial)
			{
				List<CombineInstance> materialInstances = new List<CombineInstance>();
				foreach (SubMeshToCombine subMesh in pair.Value)
				{
					materialInstances.Add(new CombineInstance
					{
						mesh = subMesh.meshFilter.sharedMesh,
						subMeshIndex = subMesh.subMeshIndex,
						transform = subMesh.transform.localToWorldMatrix
					});
				}
				Mesh materialMesh = new Mesh();
				materialMesh.indexFormat = indexFormat;
				materialMesh.CombineMeshes(materialInstances.ToArray(), true, true);
				meshesByMaterial.Add(materialMesh);
			}
			List<CombineInstance> finalInstances = new List<CombineInstance>();
			foreach (Mesh materialMesh in meshesByMaterial)
			{
				finalInstances.Add(new CombineInstance { mesh = materialMesh, subMeshIndex = 0, transform = Matrix4x4.identity });
			}
			Mesh finalMesh = new Mesh();
			finalMesh.indexFormat = indexFormat;
			finalMesh.name = gameObject.name + " (Temp Merge)";
			finalMesh.CombineMeshes(finalInstances.ToArray(), false);
			finalMesh.RecalculateBounds();
			if (recalculateNormals)
			{
				finalMesh.RecalculateNormals();
			}
			if (recalculateTangents)
			{
				finalMesh.RecalculateTangents();
			}
			if (optimizeResultingMesh)
			{
				finalMesh.Optimize();
			}
			mergedFilter.sharedMesh = finalMesh;
			mergedRenderer.sharedMaterials = new List<Material>(subMeshesByMaterial.Keys).ToArray();
			if (afterMerge == AfterMerge.DeactiveOriginalGameObjects)
			{
				foreach (GameObjectWithMesh target in targets)
				{
					originalGameObjectsWithMeshToRestore.Add(new OriginalGameObjectWithMesh(target.gameObject, target.gameObject.activeSelf, target.meshRenderer, target.meshRenderer.enabled));
					target.gameObject.SetActive(false);
				}
				if (addMeshColliderAfter)
				{
					gameObject.AddComponent<MeshCollider>();
				}
			}
			if (afterMerge == AfterMerge.DisableOriginalMeshes)
			{
				foreach (GameObjectWithMesh target in targets)
				{
					originalGameObjectsWithMeshToRestore.Add(new OriginalGameObjectWithMesh(target.gameObject, target.gameObject.activeSelf, target.meshRenderer, target.meshRenderer.enabled));
					target.meshRenderer.enabled = false;
				}
			}
			gameObject.transform.position = originalPosition;
			gameObject.transform.eulerAngles = originalEulerAngles;
			gameObject.transform.localScale = originalScale;
			if (showDebugLogs)
			{
				Debug.Log("The merge has been successfully completed in Runtime Combiner \"" + gameObject.name + "\"!");
			}
			onDoneMerge?.Invoke();
			targetMeshesMerged = true;
			return true;
		}

		public bool UndoMerge()
		{
			if (!targetMeshesMerged)
			{
				if (showDebugLogs)
				{
					Debug.Log("The Runtime Combiner \"" + gameObject.name + "\" meshes are already uncombined!");
				}
				return true;
			}
			if (afterMerge == AfterMerge.DisableOriginalMeshes)
			{
				foreach (OriginalGameObjectWithMesh original in originalGameObjectsWithMeshToRestore)
				{
					if (original.meshRenderer != null)
					{
						original.meshRenderer.enabled = original.originalMrState;
					}
				}
			}
			if (afterMerge == AfterMerge.DeactiveOriginalGameObjects)
			{
				foreach (OriginalGameObjectWithMesh original in originalGameObjectsWithMeshToRestore)
				{
					if (original.gameObject != null)
					{
						original.gameObject.SetActive(original.originalGoState);
					}
				}
				if (addMeshColliderAfter)
				{
					MeshCollider meshCollider = GetComponent<MeshCollider>();
					if (meshCollider != null)
					{
						Destroy(meshCollider);
					}
				}
			}
			originalGameObjectsWithMeshToRestore.Clear();
			Destroy(GetComponent<MeshRenderer>());
			Destroy(GetComponent<MeshFilter>());
			if (garbageCollectorAfterUndo)
			{
				Resources.UnloadUnusedAssets();
				System.GC.Collect();
			}
			if (showDebugLogs)
			{
				Debug.Log("The Runtime Combiner \"" + gameObject.name + "\" merge was successfully undone!");
			}
			onDoneUnmerge?.Invoke();
			targetMeshesMerged = false;
			return true;
		}

		public bool isTargetMeshesMerged()
		{
			return targetMeshesMerged;
		}
	}
}
