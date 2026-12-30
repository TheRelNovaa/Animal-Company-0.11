using UnityEngine;

namespace AnimalCompany
{
	[CreateAssetMenu(fileName = "SurfaceDefinition", menuName = "Surface")]
	public class SurfaceDefinition : ScriptableObject
	{
		[Header("Movement")]
		public float friction = 0.95f;

		[Space]
		[Header("Feedback")]
		public RandomSFX footstepSFX;

		[Tooltip("Damage dealt to the player when their hands touch the surface. Damage is applied once per touch.")]
		[Header("Touch Effects")]
		[Space]
		public int damageOnPlayerTouch;

		public bool vfxOnTouch;

		public NetworkVFXType touchVFX;

		[Header("Debug")]
		[Space]
		public Color debugColor = new Color(1f, 1f, 0.5f, 0.2f);

		private void OnValidate()
		{
			SurfaceEditorManager.UpdateSurfaceComponents();
		}
	}
}
