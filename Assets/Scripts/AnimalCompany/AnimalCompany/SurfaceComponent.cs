using UnityEngine;

namespace AnimalCompany
{
	[ExecuteInEditMode]
	[AddComponentMenu("Animal Company/Surface")]
	public class SurfaceComponent : MonoBehaviour
	{
		public SurfaceDefinition surfaceDefinition;

		private void OnValidate()
		{
			// empty in the game too
		}

		private void OnEnable()
		{
			ApplySurface();
		}

		private void OnDisable()
		{
			// empty in the game too
		}

		public void ApplySurface()
		{
			if (surfaceDefinition == null)
			{
				return;
			}
			if (surfaceDefinition is SurfaceMaterialDefinition materialDefinition && TryGetComponent(out Renderer renderer))
			{
				renderer.sharedMaterial = materialDefinition.material;
			}
		}

		private void OnDrawGizmos()
		{
			if (!TryGetComponent(out MeshFilter meshFilter))
			{
				return;
			}
			Gizmos.color = surfaceDefinition != null ? surfaceDefinition.debugColor : new Color(1f, 0f, 1f, 0.9f);
			Gizmos.matrix = transform.localToWorldMatrix;
			Gizmos.DrawMesh(meshFilter.sharedMesh, Vector3.zero, Unity.Mathematics.quaternion.identity);
		}
	}
}
