using UnityEngine;

namespace AnimalCompany
{
	public class ChangeMeshBounds : MonoBehaviour
	{
		[SerializeField]
		private MeshFilter _meshFilter;

		[ContextMenu("ChangeBounds")]
		public void ChangeBounds()
		{
			Mesh mesh = Instantiate(_meshFilter.sharedMesh);
			mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
			_meshFilter.sharedMesh = mesh;
		}
	}
}
