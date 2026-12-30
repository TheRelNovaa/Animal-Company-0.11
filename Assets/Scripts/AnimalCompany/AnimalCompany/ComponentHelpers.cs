using UnityEngine;

namespace AnimalCompany
{
	public class ComponentHelpers : MonoBehaviour
	{
		[ContextMenu("SetMeshColliderConvex")]
		public void SetMeshColliderConvex()
		{
			foreach (MeshCollider meshCollider in GetComponentsInChildren<MeshCollider>())
			{
				if (meshCollider != null)
				{
					meshCollider.convex = true;
				}
			}
		}
	}
}
