using UnityEngine;

namespace AnimalCompany
{
	public class HelperApplyMaterial : MonoBehaviour
	{
		public GameObject root;

		public Material[] materials;

		[ContextMenu("Apply Materials")]
		public void ApplyMaterials()
		{
			foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
			{
				renderer.materials = materials;
			}
		}
	}
}
