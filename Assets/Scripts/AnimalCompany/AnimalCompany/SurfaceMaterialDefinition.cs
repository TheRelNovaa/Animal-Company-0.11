using UnityEngine;

namespace AnimalCompany
{
	[CreateAssetMenu(fileName = "SurfaceDefinition", menuName = "Surface + Material")]
	public class SurfaceMaterialDefinition : SurfaceDefinition
	{
		[Header("Surface Material Settings")]
		[Space(10f)]
		public Material material;

		private void OnValidate()
		{
			SurfaceEditorManager.UpdateSurfaceComponents();
		}
	}
}
