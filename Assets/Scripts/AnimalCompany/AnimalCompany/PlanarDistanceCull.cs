using UnityEngine;

namespace AnimalCompany
{
	[ExecuteAlways]
	public class PlanarDistanceCull : MonoBehaviour
	{
		public MeshRenderer meshRenderer;

		[Tooltip("The renderer will be visible if the SQR distance is less than this.")]
		public float sqrDistanceVisible = 100f;

		private Plane plane;

		private void OnEnable()
		{
			plane = new Plane(transform.forward, transform.position);
		}

		private void Update()
		{
			Camera mainCamera = Camera.main;
			if (mainCamera == null || meshRenderer == null)
			{
				return; // this also runs in the editor, where the scene can be open without the player's camera
			}
			Vector3 closestPoint = plane.ClosestPointOnPlane(mainCamera.transform.position);
			meshRenderer.enabled = (closestPoint - mainCamera.transform.position).sqrMagnitude < sqrDistanceVisible;
		}
	}
}
