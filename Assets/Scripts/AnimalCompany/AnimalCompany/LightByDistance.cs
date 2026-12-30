using UnityEngine;

namespace AnimalCompany
{
	public class LightByDistance : MonoBehaviour
	{
		public Vector2 range = new Vector2(1f, 10f);

		public float intensity = 5f;

		public Light lightSource;

		private void Update()
		{
			if (Camera.main == null)
			{
				return;
			}
			float distance = Vector3.Distance(transform.position, Camera.main.transform.position);
			lightSource.intensity = Mathf.Lerp(0f, intensity, Mathf.InverseLerp(range.y, range.x, distance));
			lightSource.enabled = lightSource.intensity != 0f;
		}
	}
}
